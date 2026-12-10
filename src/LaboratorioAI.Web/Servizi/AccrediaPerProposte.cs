using LaboratorioAI.Core.Accreditamenti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>Elenco prove ACCREDIA di un laboratorio esterno monitorato, per i metodi nuovi delle proposte.</summary>
public sealed record ElencoAccrediaLab(
    int IdLabEsternoArcLab, int IdAccreditamento, string NomeLaboratorio, StatoAccreditamentoAccredia? Stato,
    int? IdRevisione, int? NumeroRevisione, DateTime? DataEmissione, string[]? Righe, IReadOnlyList<ProvaSospesaLabEsterno> ProveSospese)
{
    public bool Sospeso => Stato == StatoAccreditamentoAccredia.Sospeso;
}

/// <summary>
/// 09/12/2026 (definizione-proposta-controlli-preventivi.md §2, decisione 4): «accreditato presso il laboratorio» per un
/// metodo nuovo in subappalto si ricava SOLO dall'elenco prove ACCREDIA di quel laboratorio esterno (revisione confermata in
/// Laboratori esterni), mai dall'accreditamento MARE.A. I metodi interni nuovi sono sempre «da validare, non accreditati»
/// (decisione 3). Solo lettura del nostro database.
/// </summary>
public static class AccrediaPerProposte
{
    /// <summary>Elenco dei laboratori indicati (chiave = ID laboratorio ArcLab); quelli non monitorati non compaiono.</summary>
    public static async Task<Dictionary<int, ElencoAccrediaLab>> ElenchiAsync(ContestoLaboratorioAI ctx, IEnumerable<int> idLab, CancellationToken ct)
    {
        var ids = idLab.Distinct().ToList();
        if (ids.Count == 0) return new();
        var acc = await ctx.AccreditamentiEsterni.AsNoTracking()
            .Where(a => ids.Contains(a.IdLabEsternoArcLab) && a.Attivo).ToListAsync(ct);
        var idAcc = acc.Select(a => a.IdAccreditamento).ToList();
        var revisioni = await ctx.RevisioniAccreditamentoEsterno.AsNoTracking()
            .Where(r => idAcc.Contains(r.IdAccreditamento) && r.Confermata).ToListAsync(ct);
        var sospese = await ctx.ProveSospeseLabEsterni.AsNoTracking()
            .Where(s => idAcc.Contains(s.IdAccreditamento) && s.DataFineSospensione == null).ToListAsync(ct);
        return acc.ToDictionary(a => a.IdLabEsternoArcLab, a =>
        {
            var rev = revisioni.FirstOrDefault(r => r.IdAccreditamento == a.IdAccreditamento && r.NumeroRevisione == a.UltimaRevisioneConfermata);
            return new ElencoAccrediaLab(a.IdLabEsternoArcLab, a.IdAccreditamento, a.NomeLaboratorio, a.StatoAccredia,
                rev?.IdRevisione, rev?.NumeroRevisione, rev?.DataEmissione, MotoreRigheAccredia.Normalizza(rev?.TestoEstratto),
                sospese.Where(s => s.IdAccreditamento == a.IdAccreditamento).ToList());
        });
    }

    /// <summary>Prove sospese del laboratorio con la stessa norma (stessi numeri della norma, es. 6579 e 1 di ISO 6579-1).</summary>
    public static IReadOnlyList<ProvaSospesaLabEsterno> SospeseConNorma(ElencoAccrediaLab? e, string? norma)
    {
        if (e is null || string.IsNullOrWhiteSpace(norma)) return [];
        var numeri = NumeriNorma(norma);
        if (numeri.Count == 0) return [];
        return e.ProveSospese.Where(s => NumeriNorma(s.Norma) is { Count: > 0 } n && n.All(numeri.Contains)).ToList();
    }

    /// <summary>Parole della norma che contengono cifre, senza l'anno (es. «UNI EN ISO 6579-1:2020» → 6579, 1).</summary>
    private static HashSet<string> NumeriNorma(string? norma) =>
        MotoreRigheAccredia.Token((norma ?? "").Split(':')[0]).Where(t => t.Any(char.IsDigit)).ToHashSet();

    /// <summary>
    /// Avvisi di una riga «metodo nuovo» esterno: laboratorio non monitorato o senza elenco confermato, laboratorio sospeso,
    /// norma tra le prove sospese, riga scelta su una revisione che non è più quella confermata («da riverificare»).
    /// </summary>
    public static List<string> Avvisi(PropostaRigaMetodo r, ElencoAccrediaLab? e)
    {
        var avvisi = new List<string>();
        if (!r.MetodoNuovo) return avvisi;
        if (r.IdLabEsternoArcLab is null)
        {
            avvisi.Add("metodo interno da validare, non accreditato");
            return avvisi;
        }
        if (e is null) { avvisi.Add("laboratorio non monitorato in Laboratori esterni: accreditamento non verificabile"); return avvisi; }
        if (e.Sospeso) avvisi.Add("laboratorio con accreditamento sospeso (ACCREDIA)");
        if (SospeseConNorma(e, r.RifBiblio).Count > 0) avvisi.Add("norma tra le prove sospese del laboratorio");
        if (r.AccreditatoLab && r.IdRevisioneAccredia != e.IdRevisione)
            avvisi.Add($"da riverificare: c'è una revisione nuova dell'elenco prove (rev. {e.NumeroRevisione})");
        return avvisi;
    }
}
