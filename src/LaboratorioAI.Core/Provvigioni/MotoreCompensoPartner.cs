using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.Provvigioni;

/// <summary>Cliente del partner (ANACF.CODVET). <paramref name="PrimaAttivita"/>: prima fattura AZW o prima commessa ArcLab.</summary>
public sealed record ClientePartner(string Codice, string? RagioneSociale, DateOnly? PrimaAttivita);

/// <summary>Fattura del cliente: imponibile di tutti i servizi (NettoTotale) e totale IVA compresa.</summary>
public sealed record FatturaPartner(string Chiave, string CodiceCliente, string Numero, DateOnly Data, decimal Netto, decimal Lordo, bool LordoStimato);

/// <summary>Incasso (IVA compresa) di una fattura; negativo = storno o rimborso.</summary>
public sealed record IncassoPartner(string ChiaveFattura, DateOnly Data, decimal ImportoLordo);

/// <summary>Nota di credito del cliente, imponibile positivo.</summary>
public sealed record NotaPartner(string CodiceCliente, string Riferimento, DateOnly Data, decimal Netto);

/// <summary>Eccezione attiva di un cliente.</summary>
public sealed record EccezionePartner(string CodiceCliente, TipoEccezioneCompenso Tipo, DateOnly? DataDal, string Motivo);

public sealed record ParametriCompensoPartner(DateOnly Dal, DateOnly Al, BaseCompensoPartner Base, decimal Percentuale, DateOnly InizioCollaborazione);

public sealed record IncassoNelPeriodo(DateOnly Data, decimal ImportoLordo, decimal Imponibile);

public sealed record RigaFatturaCompenso(
    string Chiave, string Numero, DateOnly Data, decimal Netto, decimal Lordo, bool LordoStimato, bool NelPeriodo,
    IReadOnlyList<IncassoNelPeriodo> Incassi, decimal RiscossoImponibile, decimal DaIncassareImponibile, bool Conta);

public sealed record RigaClienteCompenso(
    string Codice, string? RagioneSociale, TipoEccezioneCompenso? Eccezione, DateOnly? DataDal, string? MotivoEccezione,
    bool PresentePrima, bool AvvisoPresentePrima,
    decimal Fatturato, decimal NoteCredito, decimal Riscosso, decimal DaIncassare, decimal Base, decimal Compenso,
    IReadOnlyList<RigaFatturaCompenso> Fatture, IReadOnlyList<NotaPartner> Note, IReadOnlyList<string> Avvisi)
{
    public bool Escluso => Eccezione == TipoEccezioneCompenso.Escluso;
}

public sealed record RisultatoCompensoPartner(
    ParametriCompensoPartner Parametri, IReadOnlyList<RigaClienteCompenso> Clienti,
    decimal Fatturato, decimal NoteCredito, decimal Riscosso, decimal DaIncassare, decimal Base, decimal Compenso,
    IReadOnlyList<string> Avvisi);

/// <summary>Esito del controllo del periodo rispetto ai pagamenti registrati.</summary>
public enum StatoPeriodoCompenso { Libero, GiaPagato, Sovrapposto }

public sealed record VerificaPeriodoCompenso(StatoPeriodoCompenso Stato, PagamentoCompensoPartner? Pagamento, DateOnly? ProssimoInizio);

/// <summary>
/// 21/12/2026 (definizione-compenso-hse.md): compenso a un partner (HSE) sui clienti con il suo codice venditore. Funzione pura.
/// - Base RISCOSSO: incassi con data nel periodo (qualunque sia la data della fattura), riportati a imponibile
///   (incasso × imponibile ÷ totale della fattura). Incasso parziale: conta la parte incassata; insoluti: zero (colonna
///   «da incassare» solo informativa); storni e rimborsi riducono. Le note di credito non si tolgono (riducono già l'incassato).
/// - Base FATTURATO: imponibile delle fatture del periodo meno note di credito del periodo.
/// - Imponibile di tutti i servizi del cliente (decisione del 21/12/2026), IVA esclusa.
/// - Eccezioni: escluso (resta in elenco a zero), incluso dal (fatture, incassi e note solo di fatture/note da quella data),
///   incluso confermato. Avviso «già presente prima di HSE» se la prima attività è prima dell'inizio della collaborazione e il
///   cliente non ha eccezioni.
/// - Compenso per cliente = base × percentuale, arrotondato al centesimo; il totale è la somma dei clienti.
/// </summary>
public static class MotoreCompensoPartner
{
    private static decimal Cent(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);

    public static string? ParametriNonValidi(ParametriCompensoPartner p) =>
        p.Al < p.Dal ? "La data finale è prima di quella iniziale."
        : p.Percentuale < 0 || p.Percentuale > 100 ? "La percentuale deve essere fra 0 e 100."
        : null;

    /// <summary>Quota imponibile di un importo IVA compresa della fattura.</summary>
    public static decimal Imponibile(decimal importoLordo, FatturaPartner f) =>
        f.Lordo == 0 ? 0 : Cent(importoLordo * f.Netto / f.Lordo);

    public static RisultatoCompensoPartner Calcola(ParametriCompensoPartner p, IEnumerable<ClientePartner> clienti,
        IEnumerable<FatturaPartner> fatture, IEnumerable<IncassoPartner> incassi, IEnumerable<NotaPartner> note,
        IEnumerable<EccezionePartner> eccezioni)
    {
        var fattPerCliente = fatture.ToLookup(f => f.CodiceCliente, StringComparer.Ordinal);
        var incPerFattura = incassi.ToLookup(i => i.ChiaveFattura, StringComparer.Ordinal);
        var notePerCliente = note.ToLookup(n => n.CodiceCliente, StringComparer.Ordinal);
        var ecc = eccezioni.GroupBy(e => e.CodiceCliente, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        bool NelPeriodo(DateOnly d) => d >= p.Dal && d <= p.Al;

        var righe = new List<RigaClienteCompenso>();
        foreach (var c in clienti)
        {
            ecc.TryGetValue(c.Codice, out var e);
            var dal = e?.Tipo == TipoEccezioneCompenso.InclusoDal ? e.DataDal : null;
            var presentePrima = c.PrimaAttivita is DateOnly pa && pa < p.InizioCollaborazione;
            var avvisi = new List<string>();
            var righeFatture = new List<RigaFatturaCompenso>();

            foreach (var f in fattPerCliente[c.Codice].OrderBy(f => f.Data).ThenBy(f => f.Numero, StringComparer.Ordinal))
            {
                var tutti = incPerFattura[f.Chiave].ToList();
                var delPeriodo = tutti.Where(i => NelPeriodo(i.Data)).OrderBy(i => i.Data)
                    .Select(i => new IncassoNelPeriodo(i.Data, i.ImportoLordo, Imponibile(i.ImportoLordo, f))).ToList();
                var nelPeriodo = NelPeriodo(f.Data);
                if (!nelPeriodo && delPeriodo.Count == 0) continue;
                var conta = e?.Tipo != TipoEccezioneCompenso.Escluso && (dal is null || f.Data >= dal);
                var residuoLordo = Math.Max(0, f.Lordo - tutti.Sum(i => i.ImportoLordo));
                righeFatture.Add(new RigaFatturaCompenso(f.Chiave, f.Numero, f.Data, f.Netto, f.Lordo, f.LordoStimato, nelPeriodo,
                    delPeriodo, delPeriodo.Sum(i => i.Imponibile), nelPeriodo ? Imponibile(residuoLordo, f) : 0, conta));
                if (f.LordoStimato && conta) avvisi.Add($"Fattura {f.Numero}: totale IVA compresa stimato (imponibile × 1,22), la quota incassata è approssimata.");
                if (f.Lordo == 0 && delPeriodo.Count > 0) avvisi.Add($"Fattura {f.Numero}: totale zero, incassi non riportabili a imponibile.");
            }

            var noteCliente = notePerCliente[c.Codice].Where(n => NelPeriodo(n.Data) && (dal is null || n.Data >= dal)).OrderBy(n => n.Data).ToList();
            var escluso = e?.Tipo == TipoEccezioneCompenso.Escluso;
            var contate = righeFatture.Where(r => r.Conta).ToList();
            var fatturato = contate.Where(r => r.NelPeriodo).Sum(r => r.Netto);
            var noteTot = escluso ? 0 : noteCliente.Sum(n => n.Netto);
            var riscosso = contate.Sum(r => r.RiscossoImponibile);
            var daIncassare = contate.Sum(r => r.DaIncassareImponibile);
            var baseCliente = escluso ? 0 : p.Base == BaseCompensoPartner.Riscosso ? riscosso : fatturato - noteTot;
            righe.Add(new RigaClienteCompenso(c.Codice, c.RagioneSociale, e?.Tipo, dal, e?.Motivo, presentePrima, presentePrima && e is null,
                escluso ? 0 : fatturato, noteTot, escluso ? 0 : riscosso, escluso ? 0 : daIncassare, baseCliente,
                Cent(baseCliente * p.Percentuale / 100m), righeFatture, noteCliente, avvisi.Distinct().ToList()));
        }

        righe = righe.OrderByDescending(r => r.Base).ThenBy(r => r.RagioneSociale, StringComparer.OrdinalIgnoreCase).ToList();
        var avvisiGenerali = new List<string>();
        var prima = righe.Count(r => r.AvvisoPresentePrima);
        if (prima > 0) avvisiGenerali.Add($"{prima} clienti erano già presenti prima di HSE: decidi se escluderli, includerli da una data o confermarli.");
        return new RisultatoCompensoPartner(p, righe, righe.Sum(r => r.Fatturato), righe.Sum(r => r.NoteCredito), righe.Sum(r => r.Riscosso),
            righe.Sum(r => r.DaIncassare), righe.Sum(r => r.Base), righe.Sum(r => r.Compenso), avvisiGenerali);
    }

    /// <summary>
    /// Il periodo scelto rispetto ai pagamenti non annullati: già pagato (contenuto in un pagamento), sovrapposto in parte
    /// (non si registra), oppure libero. Restituisce anche il giorno dopo l'ultimo periodo pagato.
    /// </summary>
    public static VerificaPeriodoCompenso VerificaPeriodo(IEnumerable<PagamentoCompensoPartner> pagamenti, DateOnly dal, DateOnly al)
    {
        var validi = pagamenti.Where(x => !x.Annullato).OrderBy(x => x.DataDal).ToList();
        DateOnly? prossimo = validi.Count == 0 ? null : validi.Max(x => x.DataAl).AddDays(1);
        var contenitore = validi.FirstOrDefault(x => x.DataDal <= dal && x.DataAl >= al);
        if (contenitore is not null) return new(StatoPeriodoCompenso.GiaPagato, contenitore, prossimo);
        var sovrapposto = validi.FirstOrDefault(x => x.DataDal <= al && x.DataAl >= dal);
        return sovrapposto is not null
            ? new(StatoPeriodoCompenso.Sovrapposto, sovrapposto, prossimo)
            : new(StatoPeriodoCompenso.Libero, null, prossimo);
    }

    /// <summary>Messaggio se l'eccezione non è valida; null se va bene.</summary>
    public static string? EccezioneNonValida(TipoEccezioneCompenso tipo, DateOnly? dataDal, string? motivo) =>
        !Enum.IsDefined(tipo) ? "Scegli il tipo di eccezione."
        : tipo == TipoEccezioneCompenso.InclusoDal && dataDal is null ? "Con «incluso dal» indica la data."
        : string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length < 5 ? "Scrivi il motivo (almeno 5 caratteri)."
        : null;
}
