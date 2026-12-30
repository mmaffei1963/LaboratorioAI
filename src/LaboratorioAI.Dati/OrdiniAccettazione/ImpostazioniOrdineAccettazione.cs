using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Dati.OrdiniAccettazione;

/// <summary>
/// 29/12/2026: impostazioni dell'Ordine di accettazione lette nello stesso modo dal portale, dalla pubblicazione nel portale
/// e dall'anteprima di LaboratorioAI (30/12/2026: anche l'anteprima segue la regola del portale).
/// - Revisione delle Condizioni: quella pubblicata in «Condizioni e firme» in vigore alla data di ricezione del lotto;
///   se non ce n'è, l'impostazione «Preventivi.RevisioneCondizioni» (Impostazioni documenti).
/// - Riferimento del modulo (Mod. Acc. 01) e avviso facoltativo sulle nuove Condizioni (art. 3.2).
/// </summary>
public static class ImpostazioniOrdineAccettazione
{
    public const string ChiaveRevisione = "Preventivi.RevisioneCondizioni";
    public const string RevisioneDefault = "Mod. Com. 05 Rev. 19";
    public const string ChiaveModulo = "OrdineAccettazione.ModuloRevisione";
    public const string ModuloDefault = "Mod. Acc. 01 Rev. 0 del 16/09/2026";

    public static async Task ApplicaAsync(ContestoLaboratorioAI ctx, OrdineAccettazione ordine, CancellationToken ct)
    {
        ordine.RevisioneCondizioni = await RevisioneAllaDataAsync(ctx, ordine.DataRicezione ?? DateTime.Today, ct);
        ordine.RiferimentoModulo = await ConfigAsync(ctx, ChiaveModulo, ModuloDefault, ct);
        ordine.AvvisoCondizioni = await AvvisoAsync(ctx, DateOnly.FromDateTime(DateTime.Today), ct);
    }

    /// <summary>Revisione pubblicata delle Condizioni in vigore alla data; se non registrata, quella delle impostazioni.</summary>
    public static async Task<string> RevisioneAllaDataAsync(ContestoLaboratorioAI ctx, DateTime data, CancellationToken ct)
    {
        var codice = await ctx.RevisioniCondizioni.AsNoTracking()
            .Where(r => r.Attivo && r.Stato == StatoRevisioneCondizioni.Pubblicata && r.DataEntrataVigore != null && r.DataEntrataVigore <= data)
            .OrderByDescending(r => r.DataEntrataVigore).ThenByDescending(r => r.NumeroRevisione)
            .Select(r => r.Codice).FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(codice) ? await ConfigAsync(ctx, ChiaveRevisione, RevisioneDefault, ct) : codice;
    }

    public static async Task<string?> AvvisoAsync(ContestoLaboratorioAI ctx, DateOnly oggi, CancellationToken ct)
    {
        var chiavi = new List<string> { AvvisoCondizioni.ChiaveAttivo, AvvisoCondizioni.ChiaveRevisione, AvvisoCondizioni.ChiaveDal, AvvisoCondizioni.ChiaveFino };
        var v = await ctx.Configurazioni.AsNoTracking().Where(c => chiavi.Contains(c.Chiave)).ToDictionaryAsync(c => c.Chiave, c => c.Valore, ct);
        string? V(string k) => v.TryGetValue(k, out var x) ? x : null;
        return AvvisoCondizioni.Testo(V(AvvisoCondizioni.ChiaveAttivo), V(AvvisoCondizioni.ChiaveRevisione),
            V(AvvisoCondizioni.ChiaveDal), V(AvvisoCondizioni.ChiaveFino), oggi);
    }

    private static async Task<string> ConfigAsync(ContestoLaboratorioAI ctx, string chiave, string predefinito, CancellationToken ct)
    {
        var valore = await ctx.Configurazioni.AsNoTracking().Where(x => x.Chiave == chiave).Select(x => x.Valore).FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(valore) ? predefinito : valore;
    }
}
