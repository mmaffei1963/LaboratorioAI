using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using LaboratorioAI.Core.Qualita;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Matrice dei rischi per metodo (05/12/2026, claude/definizione-qualita-matrice-rischi.md): legge il vecchio file Excel
/// Mod. Q03_A (.xlsm o .xlsx). Un foglio è una scheda se nella colonna B (righe 4–20) ci sono gli aspetti della matrice.
/// Righe: tipo in C, dimensioni del contesto in D–O (intestazioni in riga 3), descrizione in P, dettaglio in Q, P in R,
/// G in S, azioni in V. Area PT in Z4–AJ4; indicazioni RdP sotto «INDICAZIONI» (colonna Z, verificato in AJ);
/// valutazione sotto «VALUTAZIONE COMPLESSIVA»; data in Aggiornamenti!C2; aree PT nel foglio PIANIFICAZIONE.
/// Legge i valori salvati da Excel, non ricalcola le formule.
/// </summary>
public class ImportatoreMatriceRischiExcel
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    private static string Txt(IXLCell c)
    {
        var v = c.HasFormula ? c.CachedValue : c.Value;
        if (v.IsBlank) return "";
        if (v.IsText) return v.GetText().Trim();
        if (v.IsNumber) return v.GetNumber().ToString(It).Trim();
        if (v.IsDateTime) return v.GetDateTime().ToString("dd/MM/yyyy");
        return v.ToString(It).Trim();
    }

    private static int? Int(IXLCell c)
    {
        var v = c.HasFormula ? c.CachedValue : c.Value;
        if (v.IsNumber) return (int)Math.Round(v.GetNumber());
        if (v.IsText && int.TryParse(v.GetText().Trim(), NumberStyles.Integer, It, out var n)) return n;
        return null;
    }

    private static string Riga(string s) => Regex.Replace(s, @"\s+", " ").Trim();
    private static string? Vuoto(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public MatriceImportata Leggi(Stream file)
    {
        using var libro = new XLWorkbook(file);
        var avvisi = new List<string>();
        var schede = new List<SchedaImportata>();
        foreach (var ws in libro.Worksheets)
        {
            var righe = new List<(int Riga, AspettoRischio Aspetto)>();
            for (var r = 4; r <= 20; r++)
                if (MotoreMatriceRischi.AspettoDaTesto(Txt(ws.Cell(r, 2))) is AspettoRischio a) righe.Add((r, a));
            if (righe.Count == 0) continue;
            if (righe.GroupBy(x => x.Aspetto).Any(g => g.Count() > 1)) avvisi.Add($"Foglio «{ws.Name}»: un aspetto è ripetuto.");

            var voci = new List<VoceImportata>();
            var ordine = 0;
            foreach (var (r, a) in righe)
            {
                var contesto = new List<string>();
                for (var c = 4; c <= 15; c++)
                {
                    var t = Txt(ws.Cell(r, c));
                    if (t.Length > 0) contesto.Add($"{Riga(Txt(ws.Cell(3, c)))}: {t}");
                }
                var p = Int(ws.Cell(r, 18));
                var g = Int(ws.Cell(r, 19));
                if (p is null || g is null) avvisi.Add($"Foglio «{ws.Name}», riga {r}: probabilità o gravità mancante.");
                voci.Add(new VoceImportata(a, ++ordine, Txt(ws.Cell(r, 3)).StartsWith("opportun", StringComparison.OrdinalIgnoreCase),
                    contesto.Count > 0 ? string.Join("; ", contesto) : null, Vuoto(Txt(ws.Cell(r, 16))), Vuoto(Txt(ws.Cell(r, 17))),
                    p ?? 0, g ?? 1, Vuoto(Txt(ws.Cell(r, 22)))));
            }

            // Indicazioni da riportare sul RdP: righe sotto «INDICAZIONI» in colonna Z (26), «SI» in AJ (36) = verificata.
            var diciture = new List<DicituraImportata>();
            for (var r = 5; r <= 20; r++)
            {
                if (!Txt(ws.Cell(r, 26)).Equals("INDICAZIONI", StringComparison.OrdinalIgnoreCase)) continue;
                for (var k = r + 1; k <= r + 20; k++)
                {
                    var t = Txt(ws.Cell(k, 26));
                    if (t.Length == 0) break;
                    diciture.Add(new DicituraImportata(t, Txt(ws.Cell(k, 36)).Equals("SI", StringComparison.OrdinalIgnoreCase)));
                }
                break;
            }

            // Valutazione complessiva: la cella sotto l'intestazione.
            string? valutazione = null;
            foreach (var c in ws.Range(14, 1, 45, 30).CellsUsed())
                if (Riga(Txt(c)).Equals("VALUTAZIONE COMPLESSIVA", StringComparison.OrdinalIgnoreCase))
                {
                    valutazione = Vuoto(Txt(ws.Cell(c.Address.RowNumber + 1, c.Address.ColumnNumber)));
                    break;
                }

            var metodo = Riga(Txt(ws.Cell(1, 17)));
            if (metodo.Length == 0) avvisi.Add($"Foglio «{ws.Name}»: manca il metodo (cella Q1).");
            schede.Add(new SchedaImportata(ws.Name.Trim(), metodo.Length > 0 ? metodo : ws.Name.Trim(),
                Vuoto(Txt(ws.Cell(4, 26))), Vuoto(Txt(ws.Cell(4, 27))), Vuoto(Txt(ws.Cell(4, 28))),
                Vuoto(Txt(ws.Cell(4, 29))), Vuoto(Txt(ws.Cell(4, 30))), Vuoto(Txt(ws.Cell(4, 31))), Vuoto(Txt(ws.Cell(4, 32))),
                Vuoto(Txt(ws.Cell(4, 33))), Vuoto(Txt(ws.Cell(4, 34))), Vuoto(Txt(ws.Cell(4, 35))), Int(ws.Cell(4, 36)),
                valutazione, voci, diciture));
        }

        // Data dell'ultimo aggiornamento.
        DateTime? data = null;
        if (libro.Worksheets.TryGetWorksheet("Aggiornamenti", out var agg))
        {
            var c = agg.Cell(2, 3);
            var v = c.HasFormula ? c.CachedValue : c.Value;
            if (v.IsDateTime) data = v.GetDateTime().Date;
            else if (v.IsNumber) data = DateTime.FromOADate(v.GetNumber()).Date;
            else if (v.IsText && DateTime.TryParse(v.GetText(), It, DateTimeStyles.None, out var d)) data = d.Date;
        }
        if (data is null) avvisi.Add("Data di aggiornamento non trovata (foglio Aggiornamenti, C2): uso la data di oggi.");

        // Aree di competenza PT (foglio PIANIFICAZIONE): numero in A, procedimento in B, metodi in C (anche su più righe), frequenza in D, note in E.
        var aree = new List<AreaImportata>();
        if (libro.Worksheets.TryGetWorksheet("PIANIFICAZIONE", out var pian))
        {
            var ultima = pian.LastRowUsed()?.RowNumber() ?? 0;
            var inizio = 0;
            for (var r = 1; r <= Math.Min(ultima, 20) && inizio == 0; r++)
                if (Txt(pian.Cell(r, 1)).StartsWith("Aree di competenza", StringComparison.OrdinalIgnoreCase)) inizio = r + 1;
            (int Numero, string Proc, List<string> Metodi, string? Freq, string? Note)? cur = null;
            void Chiudi()
            {
                if (cur is { } x) aree.Add(new AreaImportata(x.Numero, x.Proc, x.Metodi.Count > 0 ? string.Join("\n", x.Metodi) : null, x.Freq, x.Note));
                cur = null;
            }
            for (var r = inizio; inizio > 0 && r <= ultima; r++)
            {
                var metodo = Riga(Txt(pian.Cell(r, 3)));
                if (Int(pian.Cell(r, 1)) is int n)
                {
                    Chiudi();
                    cur = (n, Riga(Txt(pian.Cell(r, 2))), new List<string>(), Vuoto(Txt(pian.Cell(r, 4))), Vuoto(Txt(pian.Cell(r, 5))));
                }
                if (cur is { } c && metodo.Length > 0)
                {
                    // Un metodo spezzato su due righe (es. «Escherichia coli beta-glucuronidasi» + «positiva - ISO 16649-3») si riunisce.
                    if (c.Metodi.Count > 0 && char.IsLower(metodo[0])) c.Metodi[^1] += " " + metodo;
                    else c.Metodi.Add(metodo);
                }
            }
            Chiudi();
        }
        return new MatriceImportata(data, schede, aree, avvisi);
    }
}
