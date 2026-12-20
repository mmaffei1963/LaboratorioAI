using System.Security.Cryptography;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.PubblicazionePortale;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Documenti;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 20/12/2026 (Mirko): Ordini di accettazione nel portale in modo manuale (definizione-pubblicazione-portale.md).
/// «Pubblica» genera il PDF dell'Ordine (lo stesso del portale: revisione delle Condizioni in vigore alla data di
/// ricezione), lo salva su disco come versione fissa e registra chi e quando. Ripubblicare = nuova versione; «Ritira»
/// con motivo toglie l'Ordine dal portale. ArcLab in sola lettura.
/// </summary>
public class ServizioPubblicazioneOrdini
{
    public const string ChiaveCartella = "Portale.CartellaOrdiniPubblicati";
    private const string ChiaveRevisione = "Preventivi.RevisioneCondizioni";
    private const string RevisioneDefault = "Mod. Com. 05 Rev. 19";
    private const string ChiaveModuloOA = "OrdineAccettazione.ModuloRevisione";
    private const string ModuloDefault = "Mod. Acc. 01 Rev. 0 del 16/09/2026";
    /// <summary>Lotti controllati al massimo in una volta per «modificato dopo la pubblicazione».</summary>
    public const int MassimoControllo = 300;

    public sealed record Esito(PubblicazioneOrdinePortale? Riga, string? Errore, bool NessunCambio = false);

    private readonly ContestoLaboratorioAI _ctx;
    private readonly IRepositoryOrdineAccettazione _repo;
    private readonly IGeneratoreOrdineAccettazione _generatore;
    private readonly IRepositoryAnagrafiche _anagrafiche;
    private readonly IFonteLaboratoriPerCliente _laboratori;
    private readonly IWebHostEnvironment _ambiente;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;

    public ServizioPubblicazioneOrdini(ContestoLaboratorioAI ctx, IRepositoryOrdineAccettazione repo, IGeneratoreOrdineAccettazione generatore,
        IRepositoryAnagrafiche anagrafiche, IFonteLaboratoriPerCliente laboratori, IWebHostEnvironment ambiente, IContestoUtente utente,
        IServizioAudit audit)
    {
        _ctx = ctx; _repo = repo; _generatore = generatore; _anagrafiche = anagrafiche; _laboratori = laboratori;
        _ambiente = ambiente; _utente = utente; _audit = audit;
    }

    private string Chi => Tronca(_utente.NomeCompleto ?? _utente.Email, 100) ?? "?";

    /// <summary>Stato nel portale dei lotti indicati (versione corrente e numero di versioni).</summary>
    public async Task<Dictionary<int, StatoPubblicazioneLotto>> StatiAsync(IReadOnlyCollection<int> idLotti, CancellationToken ct)
    {
        var ids = idLotti.Distinct().ToList();
        if (ids.Count == 0) return new();
        var righe = await _ctx.PubblicazioniOrdiniPortale.AsNoTracking().Where(p => ids.Contains(p.IdLotto)).ToListAsync(ct);
        return righe.GroupBy(r => r.IdLotto).ToDictionary(g => g.Key, g => MotorePubblicazionePortale.Stato(g));
    }

    public async Task<List<PubblicazioneOrdinePortale>> StoricoAsync(int idLotto, CancellationToken ct) =>
        await _ctx.PubblicazioniOrdiniPortale.AsNoTracking().Where(p => p.IdLotto == idLotto)
            .OrderByDescending(p => p.Versione).ToListAsync(ct);

    /// <summary>Lotti pubblicati (visibili) i cui dati in ArcLab sono cambiati dopo la pubblicazione.</summary>
    public async Task<List<int>> ModificatiAsync(IReadOnlyCollection<int> idLotti, CancellationToken ct)
    {
        var stati = await StatiAsync(idLotti.Take(MassimoControllo).ToList(), ct);
        var modificati = new List<int>();
        foreach (var (idLotto, stato) in stati.Where(s => s.Value.Visibile))
        {
            var ordine = await _repo.LeggiPerLottoAsync(idLotto, ct);
            var impronta = ordine is null ? "" : MotorePubblicazionePortale.ImprontaDati(ordine);
            if (MotorePubblicazionePortale.ModificatoDopo(stato, impronta)) modificati.Add(idLotto);
        }
        return modificati;
    }

    /// <summary>Lotti pronti ricevuti nel periodo che il cliente oggi non vede (mai pubblicati o ritirati).</summary>
    public async Task<List<LottoCandidato>> DaPubblicareAsync(DateTime dal, DateTime al, CancellationToken ct)
    {
        var lotti = (await _repo.LottiRicevutiAsync(dal.Date, al.Date.AddDays(1), new FiltroLotti(), ct)).Where(l => l.Pronto).ToList();
        var stati = await StatiAsync(lotti.Select(l => l.IdLotto).ToList(), ct);
        return lotti.Where(l => !(stati.TryGetValue(l.IdLotto, out var s) && s.Visibile)).OrderBy(l => l.DataRicezione).ToList();
    }

    /// <summary>
    /// Pubblica (o ripubblica) l'Ordine del lotto: nuova versione con il PDF fisso. Se la versione visibile ha già gli stessi
    /// dati e <paramref name="ancheSeUguale"/> è falso, non fa nulla (serve alla pubblicazione di tutti i lotti pronti).
    /// </summary>
    public async Task<Esito> PubblicaAsync(int idLotto, bool ancheSeUguale, CancellationToken ct)
    {
        var ordine = await _repo.LeggiPerLottoAsync(idLotto, ct);
        if (ordine is null) return new(null, $"Lotto {idLotto}: non trovato o senza campioni in ArcLab.");
        if (GeneratoreOrdineAccettazione.EPrivato(ordine))
            return new(null, $"Lotto {ordine.CodLotto}: è di un cliente privato, l'Ordine non va nel portale.");
        if (!ordine.Pronto)
            return new(null, $"Lotto {ordine.CodLotto}: {ordine.CampioniSenzaParametri} campione/i senza parametri caricati. Non si pubblica.");

        var cartella = await CartellaAsync(ct);
        if (cartella is null)
            return new(null, "Manca la cartella dei PDF pubblicati: impostala in Impostazioni documenti («Cartella dei PDF degli Ordini di Accettazione pubblicati nel portale»).");

        var impronta = MotorePubblicazionePortale.ImprontaDati(ordine);   // prima di applicare le impostazioni
        var versioni = await _ctx.PubblicazioniOrdiniPortale.Where(p => p.IdLotto == idLotto).ToListAsync(ct);
        var stato = MotorePubblicazionePortale.Stato(versioni);
        if (!ancheSeUguale && stato.Visibile && !MotorePubblicazionePortale.ModificatoDopo(stato, impronta))
            return new(stato.Corrente, null, NessunCambio: true);

        ordine.RevisioneCondizioni = await RevisioneAllaDataAsync(ordine.DataRicezione ?? DateTime.Today, ct);
        ordine.RiferimentoModulo = await ConfigAsync(ChiaveModuloOA, ModuloDefault, ct);
        var insediamenti = ordine.IdClienteArcLab is int idc
            ? await _anagrafiche.InsediamentiConEmailAsync(idc, ct)
            : Array.Empty<InsediamentoContatto>();
        var pdf = _generatore.GeneraPdf(ordine, _ambiente.WebRootPath, insediamenti, await _laboratori.CaricaAsync(ct));

        var versione = MotorePubblicazionePortale.ProssimaVersione(versioni.Select(v => v.Versione));
        var nomePortale = _generatore.NomeFile(ordine, "pdf");
        var data = ordine.DataRicezione ?? DateTime.Today;
        var dir = Path.Combine(cartella, data.ToString("yyyy"), data.ToString("MM"));
        Directory.CreateDirectory(dir);
        var percorso = Path.Combine(dir, $"{Path.GetFileNameWithoutExtension(nomePortale)}_L{idLotto}_v{versione}.pdf");
        // Mai sovrascrivere una versione già salvata.
        await using (var f = new FileStream(percorso, FileMode.CreateNew, FileAccess.Write))
            await f.WriteAsync(pdf, ct);

        var riga = new PubblicazioneOrdinePortale
        {
            IdLotto = idLotto,
            Versione = versione,
            CodLotto = Tronca(ordine.CodLotto, 20) ?? "",
            IdClienteArcLab = ordine.IdClienteArcLab,
            Cliente = Tronca(ordine.ClienteRagioneSociale, 300),
            DataRicezione = ordine.DataRicezione?.Date,
            NumeroCampioni = ordine.Campioni.Count,
            ImprontaDati = impronta,
            HashPdf = Convert.ToHexString(SHA256.HashData(pdf)),
            PercorsoFile = percorso,
            NomeFile = nomePortale,
            PubblicatoDa = Chi,
            DataPubblicazione = DateTime.UtcNow
        };
        _ctx.PubblicazioniOrdiniPortale.Add(riga);
        await _ctx.SaveChangesAsync(ct);

        await _audit.RegistraAsync(AreaFunzionale.Portale, versione == 1 ? "portale.ordine.pubblicato" : "portale.ordine.ripubblicato",
            EsitoOperazione.Successo, tipoEntita: "Lotto", idEntita: idLotto.ToString(),
            dettaglio: new
            {
                ordine.CodLotto, Versione = versione, Cliente = riga.Cliente,
                Prima = stato.Corrente is null ? null : new { stato.Corrente.Versione, stato.Corrente.Ritirato },
                ModificatoDopoLaPubblicazione = MotorePubblicazionePortale.ModificatoDopo(stato, impronta),
                riga.HashPdf
            }, ct: ct);
        return new(riga, null);
    }

    /// <summary>Ritira dal portale la versione corrente (resta nello storico).</summary>
    public async Task<Esito> RitiraAsync(int idLotto, string? motivo, CancellationToken ct)
    {
        if (MotorePubblicazionePortale.MotivoRitiroNonValido(motivo) is { } errore) return new(null, errore);
        var versioni = await _ctx.PubblicazioniOrdiniPortale.Where(p => p.IdLotto == idLotto).ToListAsync(ct);
        var stato = MotorePubblicazionePortale.Stato(versioni);
        if (!stato.Visibile) return new(null, "L'Ordine di questo lotto non è pubblicato nel portale.");
        var r = stato.Corrente!;
        r.Ritirato = true;
        r.RitiratoDa = Chi;
        r.DataRitiro = DateTime.UtcNow;
        r.MotivoRitiro = Tronca(motivo, 500);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Portale, "portale.ordine.ritirato", EsitoOperazione.Successo,
            tipoEntita: "Lotto", idEntita: idLotto.ToString(),
            dettaglio: new { r.CodLotto, r.Versione, r.Cliente, Motivo = r.MotivoRitiro }, ct: ct);
        return new(r, null);
    }

    /// <summary>Cartella dei PDF pubblicati; in sviluppo, se vuota, App_Data/OrdiniPortale. Null = non impostata (produzione).</summary>
    public async Task<string?> CartellaAsync(CancellationToken ct)
    {
        var c = await ConfigAsync(ChiaveCartella, "", ct);
        if (!string.IsNullOrWhiteSpace(c)) return c.Trim();
        return _ambiente.IsProduction() ? null : Path.Combine(_ambiente.ContentRootPath, "App_Data", "OrdiniPortale");
    }

    /// <summary>Revisione pubblicata delle Condizioni in vigore alla data (come il portale); se non registrata, quella delle impostazioni.</summary>
    private async Task<string> RevisioneAllaDataAsync(DateTime data, CancellationToken ct)
    {
        var codice = await _ctx.RevisioniCondizioni.AsNoTracking()
            .Where(r => r.Attivo && r.Stato == StatoRevisioneCondizioni.Pubblicata && r.DataEntrataVigore != null && r.DataEntrataVigore <= data)
            .OrderByDescending(r => r.DataEntrataVigore).ThenByDescending(r => r.NumeroRevisione)
            .Select(r => r.Codice).FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(codice) ? await ConfigAsync(ChiaveRevisione, RevisioneDefault, ct) : codice;
    }

    private async Task<string> ConfigAsync(string chiave, string predefinito, CancellationToken ct)
    {
        var valore = await _ctx.Configurazioni.AsNoTracking().Where(x => x.Chiave == chiave).Select(x => x.Valore).FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(valore) ? predefinito : valore;
    }

    private static string? Tronca(string? s, int max) =>
        string.IsNullOrWhiteSpace(s) ? null : (s.Trim().Length > max ? s.Trim()[..max] : s.Trim());
}
