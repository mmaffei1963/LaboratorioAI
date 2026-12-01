using LaboratorioAI.Tracciabilita.Core.Enumerazioni;
using LaboratorioAI.Tracciabilita.Core.Motori;
using LaboratorioAI.Tracciabilita.Dati;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Tracciabilita.Web.Models;

/// <summary>Una riga della scheda di rintracciabilità: un lotto di ingresso usato per un ingrediente.</summary>
public class RigaSchedaRintracciabilita
{
    public string Articolo { get; set; } = "";
    public string Fornitore { get; set; } = "";
    public string Lotto { get; set; } = "";
    public DateOnly? Scadenza { get; set; }
    /// <summary>La bolla di questa fornitura, con tipo, data e numero.</summary>
    public string? Documento { get; set; }
    public DateOnly? ImpiegatoDal { get; set; }
}

/// <summary>Un ingrediente della ricetta con i lotti usati.</summary>
public class GruppoSchedaRintracciabilita
{
    public string Ingrediente { get; set; } = "";
    public List<RigaSchedaRintracciabilita> Righe { get; set; } = new();
}

/// <summary>Scheda stampabile (una pagina A4): prodotto, giorno di produzione, lotto prodotto e lotti di ingresso usati.</summary>
public class ModelloSchedaRintracciabilita
{
    public string Azienda { get; set; } = "";
    public string Sede { get; set; } = "";
    public string Prodotto { get; set; } = "";
    public DateOnly Giorno { get; set; }
    public string? LottoProduzione { get; set; }
    public string? Quantita { get; set; }
    public string? Note { get; set; }
    public bool Annullata { get; set; }
    public DateTime Stampata { get; set; } = DateTime.Now;
    public List<GruppoSchedaRintracciabilita> Gruppi { get; set; } = new();
}

public static class SchedaRintracciabilitaAiuti
{
    /// <summary>Testo del documento di arrivo, come nella scheda del vecchio programma: «Bolla del 05/10/26 N°2300».</summary>
    public static string? TestoDocumento(string? tipo, string? numero, DateOnly? data)
    {
        var parti = new List<string>();
        if (!string.IsNullOrWhiteSpace(tipo)) parti.Add(tipo.Trim());
        if (data is { } d) parti.Add("del " + d.ToString("dd/MM/yy"));
        if (!string.IsNullOrWhiteSpace(numero)) parti.Add("N°" + numero.Trim());
        return parti.Count == 0 ? null : string.Join(" ", parti);
    }

    /// <summary>
    /// Le forniture (bolle) di ogni lotto con la data in cui ognuna è stata impegnata. Gli impegni importati dal vecchio programma
    /// si abbinano alle bolle in ordine di data (vedi <see cref="AbbinamentoImpegni"/>).
    /// </summary>
    public static async Task<List<FornituraConImpegno>> FornitureConImpegnoAsync(
        this ContestoTracciabilita db, IReadOnlyCollection<int> idLotti, CancellationToken ct)
    {
        var forniture = await db.Accettazioni.AsNoTracking()
            .Where(a => !a.Annullata && a.IdLotto != null && idLotti.Contains(a.IdLotto.Value))
            .Select(a => new { a.IdAccettazione, IdLotto = a.IdLotto!.Value, a.DataArrivo, a.TipoDocumento, a.NumeroDocumento, a.DataDocumento, a.Quantita, a.UnitaMisura })
            .ToListAsync(ct);
        var usi = await db.LottiInUso.AsNoTracking().Where(u => idLotti.Contains(u.IdLotto))
            .Select(u => new { u.IdLottoInUso, u.IdLotto, u.IdAccettazione, u.Inizio }).ToListAsync(ct);
        var impegni = usi.Select(u => new ImpegnoDelLotto(u.IdLottoInUso, u.IdLotto, u.IdAccettazione, DateOnly.FromDateTime(u.Inizio.ToLocalTime()))).ToList();
        var abbinati = AbbinamentoImpegni.Abbina(forniture.Select(f => new FornituraDelLotto(f.IdAccettazione, f.IdLotto, f.DataArrivo)), impegni);

        var primaData = new Dictionary<int, DateOnly>();
        foreach (var imp in impegni)
        {
            if (!abbinati.TryGetValue(imp.IdLottoInUso, out var ia) || ia is not { } idf) continue;
            if (!primaData.TryGetValue(idf, out var gia) || imp.Data < gia) primaData[idf] = imp.Data;
        }
        // Gli arrivi importati dal vecchio programma non hanno un LottoInUso: la data del loro impegno è quella del
        // movimento «Storico importato», che l'importazione ha scritto uno per ogni accettazione.
        var idForniture = forniture.Select(f => f.IdAccettazione).ToList();
        var storico = await db.MovimentiLotto.AsNoTracking()
            .Where(mv => idLotti.Contains(mv.IdLotto) && mv.IdAccettazione != null && idForniture.Contains(mv.IdAccettazione.Value)
                         && mv.Tipo == TipoMovimento.Rettifica && mv.Nota != null && mv.Nota.StartsWith("Storico importato"))
            .Select(mv => new { IdAccettazione = mv.IdAccettazione!.Value, mv.DataMovimento }).ToListAsync(ct);
        foreach (var st in storico)
        {
            var d = DateOnly.FromDateTime(st.DataMovimento);
            if (!primaData.TryGetValue(st.IdAccettazione, out var gia2) || d < gia2) primaData[st.IdAccettazione] = d;
        }
        return forniture.OrderBy(f => f.IdLotto).ThenBy(f => f.DataArrivo).ThenBy(f => f.IdAccettazione)
            .Select(f => new FornituraConImpegno(f.IdAccettazione, f.IdLotto, f.DataArrivo,
                TestoDocumento(f.TipoDocumento, f.NumeroDocumento, f.DataDocumento), f.Quantita, f.UnitaMisura,
                primaData.TryGetValue(f.IdAccettazione, out var quando) ? (DateOnly?)quando : null))
            .ToList();
    }

    /// <summary>Per la scheda di un giorno: di ogni lotto, le forniture già impegnate entro quel giorno, ciascuna con la sua data.</summary>
    public static async Task<Dictionary<int, List<FornituraImpiegata>>> ForniturePerLottoAsync(
        this ContestoTracciabilita db, IReadOnlyCollection<int> idLotti, DateOnly giorno, CancellationToken ct)
    {
        var tutte = await db.FornitureConImpegnoAsync(idLotti, ct);
        return tutte.Where(f => f.ImpegnoDal != null && f.ImpegnoDal.Value <= giorno)
            .GroupBy(f => f.IdLotto)
            .ToDictionary(g => g.Key, g => g.OrderBy(f => f.ImpegnoDal).ThenBy(f => f.DataArrivo)
                .Select(f => new FornituraImpiegata(f.Documento, f.ImpegnoDal!.Value)).ToList());
    }
}

/// <summary>Una fornitura (bolla) con la data del suo impegno, se già impegnata.</summary>
public sealed record FornituraConImpegno(int IdAccettazione, int IdLotto, DateOnly DataArrivo, string? Documento, decimal Quantita, string UnitaMisura, DateOnly? ImpegnoDal);

/// <summary>Una fornitura impiegata in un giorno: bolla e data di impegno.</summary>
public sealed record FornituraImpiegata(string? Documento, DateOnly ImpiegataDal);
