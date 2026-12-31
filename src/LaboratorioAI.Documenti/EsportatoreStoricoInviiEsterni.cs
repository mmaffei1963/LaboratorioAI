using ClosedXML.Excel;
using LaboratorioAI.Core.LaboratoriEsterni;

namespace LaboratorioAI.Documenti;

/// <summary>
/// 30/12/2026: Excel della ricerca negli invii ai laboratori esterni, con quello che si vede nella pagina con i filtri:
/// campione, cliente, sede, laboratorio, prove, data di invio, stato (più la data di analisi, utile per da inviare e arretrati).
/// 31/12/2026: anche la descrizione del campione.
/// </summary>
public static class EsportatoreStoricoInviiEsterni
{
    public static string NomeFile(DateTime ora) => $"MAREA_Invii_laboratori_esterni_{ora:yyyyMMdd_HHmm}.xlsx";

    public static byte[] Genera(IReadOnlyList<RigaStoricoInvio> righe, string filtri)
    {
        using var cartella = new XLWorkbook();
        var foglio = cartella.Worksheets.Add("Invii");
        const int colonne = 9;   // 31/12/2026: più la descrizione del campione
        var riga = StileFoglio.Titolo(foglio, "Campioni inviati ai laboratori esterni",
            $"{filtri} — {righe.Count} righe, {righe.Select(r => r.IdCampione).Distinct().Count()} campioni", colonne);

        string[] intest = { "Campione", "Descrizione", "Cliente", "Sede", "Laboratorio", "Prove", "Data di invio", "Stato", "Data analisi" };
        for (var i = 0; i < intest.Length; i++) foglio.Cell(riga, i + 1).Value = intest[i];
        StileFoglio.Intestazione(foglio, riga, colonne, StileFoglio.Rosso);

        var prima = riga + 1;
        var r = prima;
        foreach (var x in righe)
        {
            foglio.Cell(r, 1).Value = x.NumeroCampione;
            foglio.Cell(r, 2).Value = x.Denominazione;
            foglio.Cell(r, 3).Value = x.Cliente;
            foglio.Cell(r, 4).Value = x.Sede;
            foglio.Cell(r, 5).Value = x.Laboratorio;
            foglio.Cell(r, 6).Value = string.Join("; ", x.Prove);
            if (x.DataInvio is DateTime di)
            {
                // I segnati a mano hanno solo il giorno.
                var soloGiorno = x.Stato is StatoInvioCampione.SegnatoAMano or StatoInvioCampione.SegnaturaAnnullata;
                foglio.Cell(r, 7).Value = soloGiorno ? di.Date : di;
                foglio.Cell(r, 7).Style.DateFormat.Format = soloGiorno ? "dd/mm/yyyy" : "dd/mm/yyyy hh:mm";
            }
            foglio.Cell(r, 8).Value = StoricoInviiCampioni.Etichetta(x.Stato);
            if (x.DataAnalisi is DateTime da) { foglio.Cell(r, 9).Value = da.Date; foglio.Cell(r, 9).Style.DateFormat.Format = "dd/mm/yyyy"; }
            r++;
        }
        StileFoglio.Rifinisci(foglio, prima, Math.Max(prima, r - 1), colonne);
        foreach (var col in new[] { 2, 6 })
        {
            foglio.Column(col).Width = Math.Min(foglio.Column(col).Width, 60);
            foglio.Column(col).Style.Alignment.WrapText = true;
        }

        using var flusso = new MemoryStream();
        cartella.SaveAs(flusso);
        return flusso.ToArray();
    }
}
