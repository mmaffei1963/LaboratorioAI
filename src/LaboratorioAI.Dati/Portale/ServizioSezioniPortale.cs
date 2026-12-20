using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.PubblicazionePortale;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LaboratorioAI.Dati.Portale;

/// <summary>
/// 20/12/2026: stato delle sezioni del portale clienti («Pubblicazione nel portale», definizione-pubblicazione-portale.md).
/// Lo usano il portale (chi vede cosa) e LaboratorioAI (modo degli Ordini). Lettura con una memoria di 30 secondi:
/// un cambio fatto in LaboratorioAI vale nel portale entro mezzo minuto. Se le tabelle non ci sono ancora (portale
/// pubblicato prima della migrazione) tutto resta come prima della pagina: sezioni accese per tutti, Ordini automatici.
/// </summary>
public class ServizioSezioniPortale
{
    private static readonly TimeSpan Durata = TimeSpan.FromSeconds(30);
    private static readonly object Blocco = new();
    private static (DateTime Letto, IReadOnlyDictionary<string, StatoSezioneLetto> Stati)? _memoria;

    private readonly ContestoLaboratorioAI _ctx;
    private readonly ILogger<ServizioSezioniPortale> _log;

    public ServizioSezioniPortale(ContestoLaboratorioAI ctx, ILogger<ServizioSezioniPortale> log)
    {
        _ctx = ctx; _log = log;
    }

    /// <summary>Da chiamare dopo un cambio, per rileggere subito (vale nel processo che fa il cambio).</summary>
    public static void Svuota()
    {
        lock (Blocco) _memoria = null;
    }

    public async Task<IReadOnlyDictionary<string, StatoSezioneLetto>> StatiAsync(CancellationToken ct = default)
    {
        lock (Blocco)
            if (_memoria is { } m && DateTime.UtcNow - m.Letto < Durata) return m.Stati;

        IReadOnlyDictionary<string, StatoSezioneLetto> stati;
        try
        {
            var sezioni = await _ctx.SezioniPortale.AsNoTracking().ToListAsync(ct);
            var prova = await _ctx.ClientiProvaPortale.AsNoTracking().Where(c => c.Attivo)
                .Select(c => new { c.IdSezionePortale, c.IdClienteArcLab }).ToListAsync(ct);
            stati = sezioni.ToDictionary(s => s.Codice, s => new StatoSezioneLetto(s.Codice, s.Stato, s.OrdiniManuali,
                prova.Where(p => p.IdSezionePortale == s.IdSezionePortale).Select(p => p.IdClienteArcLab).ToHashSet()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Tabelle mancanti o database non raggiungibile: comportamento di prima (nessuna sezione nascosta).
            _log.LogWarning(ex, "Stato delle sezioni del portale non leggibile: uso «accese per tutti, Ordini automatici».");
            stati = new Dictionary<string, StatoSezioneLetto>();
        }
        lock (Blocco) _memoria = (DateTime.UtcNow, stati);
        return stati;
    }

    public async Task<StatoSezioneLetto?> StatoAsync(string codice, CancellationToken ct = default) =>
        (await StatiAsync(ct)).TryGetValue(codice, out var s) ? s : null;

    /// <summary>Il cliente (o l'operatore) vede la sezione?</summary>
    public async Task<bool> VisibileAsync(string codice, int? idCliente, bool operatore, CancellationToken ct = default) =>
        MotorePubblicazionePortale.Visibile(await StatoAsync(codice, ct), idCliente, operatore);

    /// <summary>Ordini di accettazione in modo manuale (ogni Ordine compare solo dopo «Pubblica»).</summary>
    public async Task<bool> OrdiniManualiAsync(CancellationToken ct = default) =>
        (await StatoAsync(SezioniPortale.Ordini, ct))?.OrdiniManuali == true;
}
