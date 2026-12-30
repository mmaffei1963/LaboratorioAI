using ClosedXML.Excel;
using LaboratorioAI.Core.LaboratoriEsterni;

namespace LaboratorioAI.Documenti;

/// <summary>
/// 30/12/2026: Excel della ricerca negli invii ai laboratori esterni, con quello che si vede nella pagina con i filtri:
/// campione, cliente, sede, laboratorio, prove, data di invio, stato (più la data di analisi, utile per da inviare e arretrati).
/// </summary>
public static class EsportatoreStoricoInviiEsterni
{
    public static string NomeFile(DateTime ora) => $"MAREA_Invii_laboratori_esterni_{ora:yyyyMMdd_HHmm}.xlsx";

    public static byte[] Genera(IReadOnlyList<RigaStoricoInvio> righe, string filtri)
    {
        using var cartella = new XLWorkbook();
        var foglio = cartella.Worksheets.Add("Invii");
        const int colonne = 8;
        var riga = StileFoglio.Titolo(foglio, "Campioni inviati ai laboratori esterni",
            $"{filtri} — {righe.Count} righe, {righe.Select(r => r.IdCampione).Distinct().Count()} campioni", colonne);

        string[] intest = { "Campione", "Cliente", "Sede", "Laboratorio", "Prove", "Data di invio", "Stato", "Data analisi" };
        for (var i = 0; i < intest.Length; i++) foglio.Cell(riga, i + 1).Value = intest[i];
        StileFoglio.Intestazione(foglio, riga, colonne, StileFoglio.Rosso);

        var prima = riga + 1;
        var r = prima;
        foreach (var x in righe)
        {
            foglio.Cell(r, 1).Value = x.NumeroCampione;
            foglio.Cell(r, 2).Value = x.Cliente;
            foglio.Cell(r, 3).Value = x.Sede;
            foglio.Cell(r, 4).Value = x.Laboratorio;
            foglio.Cell(r, 5).Value = string.Join("; ", x.Prove);
            if (x.DataInvio is DateTime di)
            {
                // I segnati a mano hanno solo il giorno.
                var soloGiorno = x.Stato is StatoInvioCampione.SegnatoAMano or StatoInvioCampione.SegnaturaAnnullata;
                foglio.Cell(r, 6).Value = soloGiorno ? di.Date : di;
                foglio.Cell(r, 6).Style.DateFormat.Format = soloGiorno ? "dd/mm/yyyy" : "dd/mm/yyyy hh:mm";
            }
            foglio.Cell(r, 7).Value = StoricoInviiCampioni.Etichetta(x.Stato);
            if (x.DataAnalisi is DateTime da) { foglio.Cell(r, 8).Value = da.Date; foglio.Cell(r, 8).Style.DateFormat.Format = "dd/mm/yyyy"; }
            r++;
        }
        StileFoglio.Rifinisci(foglio, prima, Math.Max(prima, r - 1), colonne);
        foglio.Column(5).Width = Math.Min(foglio.Column(5).Width, 70);
        foglio.Column(5).Style.Alignment.WrapText = true;

        using var flusso = new MemoryStream();
        cartella.SaveAs(flusso);
        return flusso.ToArray();
    }
}
