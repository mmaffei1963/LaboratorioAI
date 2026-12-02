using System.Globalization;
using LaboratorioAI.Core.Entita;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace LaboratorioAI.Documenti;

/// <summary>
/// Richieste di analisi ai laboratori esterni (02/12/2026). Due PDF dalla stessa richiesta, su carta intestata come le
/// offerte: la richiesta di esecuzione analisi per il laboratorio esterno (sullo schema della «richiesta analisi lab ext»
/// di ArcLab, ma con più campioni, parametri anche liberi e il riferimento all'offerta del laboratorio) e la richiesta di
/// inserimento commessa per chi la inserisce in ArcLab.
/// </summary>
public static class GeneratoreRichiestaAnalisiEsterna
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private static readonly Unit LarghezzaLoghi = Unit.FromCentimeter(17);

    /// <summary>Chi firma la richiesta al laboratorio.</summary>
    public const string Firma = "Il Direttore del Laboratorio\nBiol. Dott. Mirko Maffei";

    public static string NomeFileLaboratorio(RichiestaAnalisiEsterna r) =>
        $"Richiesta_analisi_{Pulisci(r.NomeLaboratorio)}_{r.Numero}_{r.Anno}.pdf";

    public static string NomeFileCommessa(RichiestaAnalisiEsterna r) =>
        $"Richiesta_commessa_{r.Numero}_{r.Anno}.pdf";

    private static string Pulisci(string s) => new(s.Select(c => char.IsLetterOrDigit(c) ? c : '_').Take(40).ToArray());

    // ── Richiesta per il laboratorio esterno ────────────────────────

    public static byte[] PdfLaboratorio(RichiestaAnalisiEsterna r, string cartellaImmagini)
    {
        var (doc, sec) = Documento($"Richiesta esecuzione analisi n. {r.NumeroCompleto}", cartellaImmagini);

        var dest = sec.AddParagraph();
        dest.Format.LeftIndent = Unit.FromCentimeter(9);
        dest.Format.SpaceAfter = "0.6cm";
        dest.AddFormattedText("Spettabile ", TextFormat.NotBold);
        dest.AddFormattedText(r.NomeLaboratorio, TextFormat.Bold);
        foreach (var riga in Righe(r.IndirizzoLaboratorio)) { dest.AddLineBreak(); dest.AddText(riga); }

        sec.AddParagraph($"Cattolica, {r.DataRichiesta.ToString("dd MMMM yyyy", It)}").Format.SpaceAfter = "0.3cm";

        var ogg = sec.AddParagraph();
        ogg.AddFormattedText("Oggetto: richiesta esecuzione analisi", TextFormat.Bold);
        ogg.AddText($" – nostro riferimento n. {r.NumeroCompleto}");
        if (!string.IsNullOrWhiteSpace(r.OffertaLaboratorio)) ogg.AddText($" – Vs. offerta {r.OffertaLaboratorio}");
        ogg.Format.SpaceAfter = "0.4cm";

        if (r.MostraCliente && !string.IsNullOrWhiteSpace(r.Cliente))
        {
            var cli = sec.AddParagraph();
            cli.Format.Borders.Width = 0.5;
            cli.Format.Borders.Color = new Color(0xFF999999);
            cli.Format.Borders.Distance = 4;
            cli.Format.SpaceAfter = "0.4cm";
            cli.AddFormattedText("Cliente: ", TextFormat.Bold); cli.AddText(r.Cliente!);
            if (!string.IsNullOrWhiteSpace(r.Insediamento)) { cli.AddLineBreak(); cli.AddFormattedText("Insediamento: ", TextFormat.Bold); cli.AddText(r.Insediamento!); }
            if (!string.IsNullOrWhiteSpace(r.IndirizzoInsediamento)) { cli.AddLineBreak(); cli.AddText(r.IndirizzoInsediamento!); }
        }

        var intro = sec.AddParagraph(r.Campioni.Count == 1
            ? "con la presente Vi chiediamo l'esecuzione delle seguenti prove sul campione:"
            : "con la presente Vi chiediamo l'esecuzione delle seguenti prove sui campioni:");
        intro.Format.SpaceAfter = "0.2cm";
        TabellaCampioni(sec, r);
        TabellaParametri(sec, r);

        if (!string.IsNullOrWhiteSpace(r.Note))
        {
            var n = sec.AddParagraph();
            n.Format.SpaceBefore = "0.3cm";
            n.AddFormattedText("Note: ", TextFormat.Bold);
            n.AddText(r.Note!);
        }

        var consegna = sec.AddParagraph(
            $"La consegna dei risultati dovrà avvenire entro {r.GiorniConsegna} giorni lavorativi all'indirizzo e-mail " +
            $"{(string.IsNullOrWhiteSpace(r.EmailRisultati) ? "refertazione@mare-a.com" : r.EmailRisultati)}, indicando il nostro riferimento " +
            $"n. {r.NumeroCompleto} e i nostri codici campione. Se non vi fosse possibile rispettare i tempi, Vi invitiamo a segnalarcelo " +
            "con le relative motivazioni, prendendo contatto con il nostro laboratorio. Grazie.");
        consegna.Format.SpaceBefore = "0.4cm";
        consegna.Format.SpaceAfter = "0.6cm";

        sec.AddParagraph("Cordiali saluti").Format.SpaceAfter = "0.6cm";
        var firma = sec.AddParagraph();
        firma.Format.LeftIndent = Unit.FromCentimeter(10);
        firma.Format.Alignment = ParagraphAlignment.Center;
        var righeFirma = Firma.Split('\n');
        firma.AddText(righeFirma[0]);
        foreach (var x in righeFirma.Skip(1)) { firma.AddLineBreak(); firma.AddText(x); }

        return Rendi(doc);
    }

    // ── Richiesta di inserimento commessa ───────────────────────────

    public static byte[] PdfCommessa(RichiestaAnalisiEsterna r, string cartellaImmagini)
    {
        var (doc, sec) = Documento($"Richiesta inserimento commessa n. {r.NumeroCompleto}", cartellaImmagini);

        var t = sec.AddParagraph("RICHIESTA DI INSERIMENTO COMMESSA");
        t.Format.Font.Bold = true;
        t.Format.Font.Size = 12;
        t.Format.SpaceAfter = "0.1cm";
        var sotto = sec.AddParagraph($"Analisi affidate a laboratorio esterno – n. {r.NumeroCompleto} del {r.DataRichiesta:dd/MM/yyyy}" +
                                     (string.IsNullOrWhiteSpace(r.NomeUtente) ? "" : $" – richiesta da {r.NomeUtente}"));
        sotto.Format.Font.Size = 8.5;
        sotto.Format.SpaceAfter = "0.4cm";

        var tab = Tabella(sec, (4.5, ""), (12.5, ""), intestazione: false);
        void Riga(string etichetta, string? valore)
        {
            var row = tab.AddRow();
            row.Cells[0].AddParagraph(etichetta).Format.Font.Bold = true;
            row.Cells[1].AddParagraph(string.IsNullOrWhiteSpace(valore) ? "—" : valore!);
        }
        Riga("Cliente", r.Cliente + (r.IdClienteArcLab is int id ? $" (ID ArcLab {id})" : ""));
        Riga("Insediamento", string.Join(" – ", new[] { r.Insediamento, r.IndirizzoInsediamento }.Where(s => !string.IsNullOrWhiteSpace(s))));
        Riga("Laboratorio esterno", r.NomeLaboratorio);
        Riga("Offerta del laboratorio", r.OffertaLaboratorio);
        Riga("Consegna risultati", $"entro {r.GiorniConsegna} giorni lavorativi");
        sec.AddParagraph().Format.SpaceAfter = "0.3cm";

        TabellaCampioni(sec, r);
        TabellaParametri(sec, r, conCatalogo: true);

        if (!string.IsNullOrWhiteSpace(r.NoteCommessa))
        {
            var n = sec.AddParagraph();
            n.Format.SpaceBefore = "0.4cm";
            n.Format.Shading.Color = new Color(0xFFFFF3D6);
            n.AddFormattedText("Note per la commessa: ", TextFormat.Bold);
            n.AddText(r.NoteCommessa!);
        }
        if (!string.IsNullOrWhiteSpace(r.Note))
        {
            var n = sec.AddParagraph();
            n.Format.SpaceBefore = "0.2cm";
            n.AddFormattedText("Note inviate al laboratorio: ", TextFormat.Bold);
            n.AddText(r.Note!);
        }
        var piede = sec.AddParagraph("I parametri senza «ID metodo» non sono nel catalogo di ArcLab: il metodo va creato prima di inserire la commessa.");
        piede.Format.Font.Size = 7.5;
        piede.Format.SpaceBefore = "0.4cm";
        return Rendi(doc);
    }

    // ── Parti comuni ────────────────────────────────────────────────

    private static void TabellaCampioni(Section sec, RichiestaAnalisiEsterna r)
    {
        if (r.Campioni.Count == 0) return;
        var t = Tabella(sec, (2.6, "Ns. codice"), (11.4, "Denominazione campione"), (3.0, "Ricevuto il"));
        foreach (var c in r.Campioni.OrderBy(c => c.Ordine))
        {
            var row = t.AddRow();
            row.Cells[0].AddParagraph(c.Protocollo ?? "—").Format.Font.Bold = true;
            row.Cells[1].AddParagraph(c.Denominazione);
            row.Cells[2].AddParagraph(c.DataRicevimento?.ToString("dd/MM/yyyy", It) ?? "—");
        }
        sec.AddParagraph().Format.SpaceAfter = "0.25cm";
    }

    private static void TabellaParametri(Section sec, RichiestaAnalisiEsterna r, bool conCatalogo = false)
    {
        var t = conCatalogo
            ? Tabella(sec, (6.5, "Parametro"), (6.5, "Metodo"), (1.8, "ID metodo"), (2.2, "Note"))
            : Tabella(sec, (7.0, "Parametro"), (6.5, "Metodo"), (3.5, "Note"));
        foreach (var p in r.Parametri.OrderBy(p => p.Ordine))
        {
            var row = t.AddRow();
            row.Cells[0].AddParagraph(p.Parametro);
            var met = row.Cells[1].AddParagraph(p.Metodo ?? "—");
            met.Format.Font.Size = 8;
            if (conCatalogo)
            {
                row.Cells[2].AddParagraph(p.IdMetodoArcLab?.ToString(It) ?? "nuovo");
                row.Cells[3].AddParagraph(p.Note ?? "").Format.Font.Size = 8;
            }
            else row.Cells[2].AddParagraph(p.Note ?? "").Format.Font.Size = 8;
        }
    }

    private static (Document, Section) Documento(string titolo, string cartellaImmagini)
    {
        FontResolverLabAI.Registra();
        var doc = new Document();
        doc.Info.Title = titolo;
        var normale = doc.Styles["Normal"]!;
        normale.Font.Name = "Montserrat";
        normale.Font.Size = 9.5;
        var sec = doc.AddSection();
        sec.PageSetup.PageFormat = PageFormat.A4;
        sec.PageSetup.TopMargin = Unit.FromCentimeter(3.4);
        sec.PageSetup.BottomMargin = Unit.FromCentimeter(2.6);
        sec.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        sec.PageSetup.RightMargin = Unit.FromCentimeter(2);
        sec.PageSetup.HeaderDistance = Unit.FromCentimeter(0.6);
        sec.PageSetup.FooterDistance = Unit.FromCentimeter(0.6);
        var testa = Path.Combine(cartellaImmagini, "logo_header.png");
        if (File.Exists(testa)) { var img = sec.Headers.Primary.AddImage(testa); img.Width = LarghezzaLoghi; img.LockAspectRatio = true; }
        var piede = Path.Combine(cartellaImmagini, "logo_footer.png");
        if (File.Exists(piede)) { var img = sec.Footers.Primary.AddImage(piede); img.Width = LarghezzaLoghi; img.LockAspectRatio = true; }
        return (doc, sec);
    }

    private static Table Tabella(Section sec, params (double Cm, string Intestazione)[] colonne) => Tabella(sec, colonne, true);

    private static Table Tabella(Section sec, (double Cm, string Intestazione) a, (double Cm, string Intestazione) b, bool intestazione) =>
        Tabella(sec, new[] { a, b }, intestazione);

    private static Table Tabella(Section sec, (double Cm, string Intestazione)[] colonne, bool intestazione)
    {
        var t = sec.AddTable();
        t.Borders.Width = 0.5;
        t.Borders.Color = new Color(0xFFBBBBBB);
        t.Format.Font.Size = 8.5;
        t.TopPadding = 1.5;
        t.BottomPadding = 1.5;
        foreach (var (cm, _) in colonne) t.AddColumn(Unit.FromCentimeter(cm));
        if (intestazione)
        {
            var hr = t.AddRow();
            hr.HeadingFormat = true;
            hr.Format.Font.Bold = true;
            hr.Shading.Color = new Color(0xFFF3F3F3);
            for (var i = 0; i < colonne.Length; i++) hr.Cells[i].AddParagraph(colonne[i].Intestazione);
        }
        return t;
    }

    private static IEnumerable<string> Righe(string? testo) =>
        (testo ?? "").Replace("\r", "").Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0);

    private static byte[] Rendi(Document doc)
    {
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();
        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }
}
