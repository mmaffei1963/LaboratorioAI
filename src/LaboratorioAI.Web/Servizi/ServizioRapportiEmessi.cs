using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>Esito di un'operazione sui rapporti emessi (messaggio d'errore oppure riga interessata).</summary>
public record EsitoRapportoEmesso(string? Errore, RapportoEmesso? Riga = null)
{
    public bool Ok => Errore is null;
}

/// <summary>
/// 21/12/2026 (definizione-rapporti-taratura-emessi.md): emissione dei rapporti di taratura con PDF fisso nel database e
/// revisioni, comune a termometri, incubatori, mappatura e bilance. Le regole stanno in <see cref="MotoreRapportiEmessi"/>.
/// - Emetti: prima emissione (rev. 0) o completamento della correzione aperta (rev. n), con «sostituisce…» e motivo;
/// - Correggi: apre la rev. n+1 con motivo e rende di nuovo modificabile la taratura;
/// - Annulla correzione: la correzione aperta per errore diventa «Annullata» (niente cancellazioni);
/// - Già consegnato prima dell'archivio: rev. 0 senza PDF, con la data di consegna, solo se non c'è nessun rapporto.
/// </summary>
public class ServizioRapportiEmessi
{
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;

    public ServizioRapportiEmessi(ContestoLaboratorioAI ctx, IContestoUtente utente, IServizioAudit audit)
    {
        _ctx = ctx; _utente = utente; _audit = audit;
    }

    /// <summary>Permesso «esegui» del modulo (serve per emettere e correggere).</summary>
    public static string? PermessoModulo(string modulo) => modulo switch
    {
        ModuliRapportiTaratura.Termometri => Permessi.TaraturaEsegui,
        ModuliRapportiTaratura.Incubatori => Permessi.IncubatoriEsegui,
        ModuliRapportiTaratura.Mappatura => Permessi.MappaturaEsegui,
        ModuliRapportiTaratura.Bilance => Permessi.BilanceEsegui,
        _ => null
    };

    /// <summary>Area dell'audit del modulo.</summary>
    private static AreaFunzionale Area(string modulo) => modulo switch
    {
        ModuliRapportiTaratura.Incubatori => AreaFunzionale.Incubatori,
        ModuliRapportiTaratura.Mappatura => AreaFunzionale.Mappatura,
        ModuliRapportiTaratura.Bilance => AreaFunzionale.Bilance,
        _ => AreaFunzionale.Taratura
    };

    private string Operatore => string.IsNullOrWhiteSpace(_utente.NomeCompleto) ? "(sconosciuto)" : _utente.NomeCompleto!;

    /// <summary>Righe della taratura senza il PDF (leggero), per stato e storico.</summary>
    public async Task<List<RapportoEmesso>> RigheAsync(string modulo, int idTaratura, CancellationToken ct) =>
        await _ctx.RapportiEmessi.AsNoTracking()
            .Where(r => r.Modulo == modulo && r.IdTaratura == idTaratura)
            .OrderBy(r => r.Revisione)
            .Select(r => new RapportoEmesso
            {
                IdRapportoEmesso = r.IdRapportoEmesso, Modulo = r.Modulo, IdTaratura = r.IdTaratura, NumeroRapporto = r.NumeroRapporto,
                Revisione = r.Revisione, IdRapportoSostituito = r.IdRapportoSostituito, Motivo = r.Motivo, Stato = r.Stato,
                Conforme = r.Conforme, NomeFile = r.NomeFile, HashPdf = r.HashPdf, ImprontaDati = r.ImprontaDati,
                EmessoDa = r.EmessoDa, IdUtente = r.IdUtente, DataEmissione = r.DataEmissione
            })
            .ToListAsync(ct);

    public async Task<StatoRapportiTaratura> StatoAsync(string modulo, int idTaratura, CancellationToken ct) =>
        MotoreRapportiEmessi.Stato(await RigheAsync(modulo, idTaratura, ct));

    /// <summary>Messaggio se la taratura non si può modificare (rapporto emesso e nessuna correzione aperta); null se si può.</summary>
    public async Task<string?> BloccoModificaAsync(string modulo, int idTaratura, CancellationToken ct)
    {
        var s = await StatoAsync(modulo, idTaratura, ct);
        return s.Bloccata
            ? $"Il rapporto è già emesso (rev. {s.UltimoEmesso!.Revisione}): la taratura non si può più modificare. Per correggerla usa «Correggi (nuova revisione)»."
            : null;
    }

    /// <summary>
    /// Emette il rapporto: calcola revisione e «sostituisce», fa generare il PDF con quei dati e lo salva.
    /// <paramref name="genera"/> riceve i dati di emissione e restituisce PDF e nome del file.
    /// </summary>
    public async Task<EsitoRapportoEmesso> EmettiAsync(string modulo, int idTaratura, string numeroRapporto, bool? conforme,
        string improntaDati, Func<DatiEmissioneRapporto, (byte[] Pdf, string NomeFile)> genera, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(numeroRapporto)) return new("La taratura non ha il numero di rapporto: salvala prima.");
        var stato = await StatoAsync(modulo, idTaratura, ct);
        if (MotoreRapportiEmessi.NonEmettibile(stato) is string no) return new(no);

        var ora = DateTime.UtcNow;
        var emissione = MotoreRapportiEmessi.ProssimaEmissione(stato, numeroRapporto, ora);
        var (pdf, nome) = genera(emissione);

        RapportoEmesso riga;
        if (stato.CorrezioneAperta is { } aperta)
            riga = await _ctx.RapportiEmessi.FirstAsync(r => r.IdRapportoEmesso == aperta.IdRapportoEmesso, ct);
        else
        {
            riga = new RapportoEmesso { Modulo = modulo, IdTaratura = idTaratura, Revisione = emissione.Revisione };
            _ctx.RapportiEmessi.Add(riga);
        }
        riga.NumeroRapporto = numeroRapporto;
        riga.Stato = StatoRapportoEmesso.Emesso;
        riga.Conforme = conforme;
        riga.PdfContenuto = pdf;
        riga.NomeFile = nome;
        riga.HashPdf = MotoreRapportiEmessi.Sha256(pdf);
        riga.ImprontaDati = improntaDati;
        riga.EmessoDa = Operatore;
        riga.IdUtente = _utente.IdUtente;
        riga.DataEmissione = ora;
        riga.IdRapportoSostituito = stato.CorrezioneAperta is not null ? stato.UltimoEmesso?.IdRapportoEmesso : null;
        await _ctx.SaveChangesAsync(ct);

        await _audit.RegistraAsync(Area(modulo), emissione.Revisione == 0 ? "rapporti.emesso" : "rapporti.revisione.emessa",
            EsitoOperazione.Successo, tipoEntita: "RapportoEmesso", idEntita: riga.IdRapportoEmesso.ToString(),
            dettaglio: new { modulo, idTaratura, numeroRapporto, riga.Revisione, riga.Conforme, riga.HashPdf }, ct: ct);
        return new(null, riga);
    }

    /// <summary>Apre una correzione (nuova revisione) con motivo: la taratura torna modificabile.</summary>
    public async Task<EsitoRapportoEmesso> CorreggiAsync(string modulo, int idTaratura, string? motivo, CancellationToken ct)
    {
        if (MotoreRapportiEmessi.MotivoNonValido(motivo) is string m) return new(m);
        var stato = await StatoAsync(modulo, idTaratura, ct);
        if (MotoreRapportiEmessi.NonCorreggibile(stato) is string no) return new(no);

        var ultimaRevisione = await _ctx.RapportiEmessi.Where(r => r.Modulo == modulo && r.IdTaratura == idTaratura)
            .MaxAsync(r => r.Revisione, ct);   // anche le annullate: il numero non si riusa (indice unico)
        var riga = new RapportoEmesso
        {
            Modulo = modulo, IdTaratura = idTaratura, NumeroRapporto = stato.UltimoEmesso!.NumeroRapporto,
            Revisione = ultimaRevisione + 1, Motivo = motivo!.Trim(), Stato = StatoRapportoEmesso.CorrezioneInCorso,
            IdRapportoSostituito = stato.UltimoEmesso.IdRapportoEmesso
        };
        _ctx.RapportiEmessi.Add(riga);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(Area(modulo), "rapporti.correzione.aperta", EsitoOperazione.Successo,
            tipoEntita: "RapportoEmesso", idEntita: riga.IdRapportoEmesso.ToString(),
            dettaglio: new { modulo, idTaratura, riga.NumeroRapporto, riga.Revisione, Motivo = riga.Motivo, Da = Operatore }, ct: ct);
        return new(null, riga);
    }

    /// <summary>Annulla la correzione aperta per errore (Stato = Annullata): la taratura torna bloccata sulla revisione emessa.</summary>
    public async Task<EsitoRapportoEmesso> AnnullaCorrezioneAsync(string modulo, int idTaratura, CancellationToken ct)
    {
        var stato = await StatoAsync(modulo, idTaratura, ct);
        if (stato.CorrezioneAperta is null) return new("Non c'è nessuna correzione aperta.");
        var riga = await _ctx.RapportiEmessi.FirstAsync(r => r.IdRapportoEmesso == stato.CorrezioneAperta.IdRapportoEmesso, ct);
        riga.Stato = StatoRapportoEmesso.Annullata;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(Area(modulo), "rapporti.correzione.annullata", EsitoOperazione.Successo,
            tipoEntita: "RapportoEmesso", idEntita: riga.IdRapportoEmesso.ToString(),
            dettaglio: new { modulo, idTaratura, riga.NumeroRapporto, riga.Revisione }, ct: ct);
        return new(null, riga);
    }

    /// <summary>
    /// «Rev. 0 emessa prima dell'archivio» (rapporto già consegnato prima del 21/12/2026, senza PDF salvato).
    /// Solo se la taratura non ha ancora nessun rapporto. Dopo si corregge con una nuova revisione.
    /// </summary>
    public async Task<EsitoRapportoEmesso> RegistraPrecedenteAsync(string modulo, int idTaratura, string numeroRapporto,
        DateOnly? dataConsegna, string? nota, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(numeroRapporto)) return new("La taratura non ha il numero di rapporto.");
        if (dataConsegna is null) return new("Indica la data in cui il rapporto è stato consegnato.");
        if (dataConsegna > DateOnly.FromDateTime(DateTime.Today)) return new("La data di consegna non può essere nel futuro.");
        var stato = await StatoAsync(modulo, idTaratura, ct);
        if (MotoreRapportiEmessi.NonRegistrabilePrecedente(stato) is string no) return new(no);

        var riga = new RapportoEmesso
        {
            Modulo = modulo, IdTaratura = idTaratura, NumeroRapporto = numeroRapporto, Revisione = 0,
            Stato = StatoRapportoEmesso.Emesso,
            Motivo = "Emesso prima dell'archivio" + (string.IsNullOrWhiteSpace(nota) ? "" : ": " + nota.Trim()),
            EmessoDa = Operatore, IdUtente = _utente.IdUtente,
            DataEmissione = dataConsegna.Value.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Local).ToUniversalTime()
        };
        _ctx.RapportiEmessi.Add(riga);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(Area(modulo), "rapporti.precedente.registrato", EsitoOperazione.Successo,
            tipoEntita: "RapportoEmesso", idEntita: riga.IdRapportoEmesso.ToString(),
            dettaglio: new { modulo, idTaratura, numeroRapporto, DataConsegna = dataConsegna, riga.Motivo }, ct: ct);
        return new(null, riga);
    }

    /// <summary>Numero di rapporto salvato sulla taratura del modulo (null se la taratura non c'è).</summary>
    public async Task<string?> NumeroRapportoAsync(string modulo, int idTaratura, CancellationToken ct) => modulo switch
    {
        ModuliRapportiTaratura.Termometri => await _ctx.Tarature.Where(t => t.IdTaratura == idTaratura).Select(t => t.NumeroRapporto).FirstOrDefaultAsync(ct),
        ModuliRapportiTaratura.Incubatori => await _ctx.TaratureIncubatori.Where(t => t.IdTaratura == idTaratura).Select(t => t.NumeroRapporto).FirstOrDefaultAsync(ct),
        ModuliRapportiTaratura.Mappatura => await _ctx.Mappature.Where(t => t.IdMappatura == idTaratura).Select(t => t.NumeroRapporto).FirstOrDefaultAsync(ct),
        ModuliRapportiTaratura.Bilance => await _ctx.TaratureBilance.Where(t => t.IdTaratura == idTaratura).Select(t => t.NumeroRapporto).FirstOrDefaultAsync(ct),
        _ => null
    };

    /// <summary>PDF di una revisione emessa (null se non c'è).</summary>
    public async Task<RapportoEmesso?> PdfAsync(int idRapportoEmesso, CancellationToken ct) =>
        await _ctx.RapportiEmessi.AsNoTracking()
            .FirstOrDefaultAsync(r => r.IdRapportoEmesso == idRapportoEmesso && r.PdfContenuto != null, ct);
}
