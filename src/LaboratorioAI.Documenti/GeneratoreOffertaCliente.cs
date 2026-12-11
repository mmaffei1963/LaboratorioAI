using System.Globalization;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.Offerte;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace LaboratorioAI.Documenti;

/// <summary>
/// PDF dell'offerta di laboratorio del portale clienti (17/11/2026), con la stessa carta intestata e lo stesso stile
/// delle offerte (GeneratoreOffertaPreventivo): oggetto e presentazione, ALL.1, dettaglio incarico con le prove in
/// subappalto (§) come nell'allegato tecnico degli Ordini di accettazione, condizioni.
/// </summary>
public static class GeneratoreOffertaCliente
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private static readonly Unit LarghezzaLoghi = Unit.FromCentimeter(17);

    /// <summary>Nota sulle prove in subappalto, la stessa delle offerte (per il portale a video).</summary>
    public static string NotaSubappalto(int numeroLaboratori) => TestiOfferta.NotaSubappalto(numeroLaboratori);

    /// <summary>Riga di metodo come la vede il cliente.</summary>
    public sealed record MetodoPerCliente(string Denominazione, string Metodo, string Accr);
    /// <summary>Controllo con i suoi metodi come lo vede il cliente.</summary>
    public sealed record ControlloPerCliente(int IdControllo, string Titolo, IReadOnlyList<MetodoPerCliente> Metodi);
    /// <summary>Dettaglio dell'offerta per il cliente: controlli, metodi e note § dei laboratori esterni.</summary>
    public sealed record DettaglioPerCliente(IReadOnlyList<ControlloPerCliente> Controlli, IReadOnlyList<string> Frasi, int NumeroLaboratori);

    /// <summary>
    /// 10/12/2026: unico punto che compone i testi del dettaglio per il cliente, usato sia dal PDF sia dalla pagina
    /// del portale. Nomi dei laboratori esterni tolti da titoli e metodi; nota § con la Frase di ArcLab.
    /// </summary>
    /// <summary>
    /// 10/12/2026: nome dell'incarico per il cliente (tabella prezzi, PDF e portale): senza nome del laboratorio e, se il
    /// controllo ha prove in subappalto, senza parole di accreditamento.
    /// </summary>
    /// <remarks>11/12/2026 (Mirko): titolo confermato del controllo se l'incarico ha ancora il nome di ArcLab.</remarks>
    public static string Incarico(OffertaCliente o, RigaOffertaCliente r, LaboratoriEsterniPerCliente lab) =>
        lab.TitoloControllo(r.IdControllo, r.Incarico, o.Dettagli.Any(d => d.IdControllo == r.IdControllo && d.Metodi.Any(m => m.IdLabEsterno is not null))) ?? "—";

    public static DettaglioPerCliente Dettaglio(OffertaCliente o, LaboratoriEsterniPerCliente lab)
    {
        var numeroLab = new Dictionary<int, int>();
        var frasi = new List<string>();
        foreach (var m in o.Dettagli.SelectMany(d => d.Metodi))
        {
            if (m.IdLabEsterno is not int id || numeroLab.ContainsKey(id)) continue;
            numeroLab[id] = numeroLab.Count + 1;
            frasi.Add(lab.Nota(id, m.LabEsternoFrase));
        }
        var totale = numeroLab.Count;
        var controlli = o.Dettagli.Select(d => new ControlloPerCliente(d.IdControllo,
            lab.TitoloControllo(d.IdControllo, d.Titolo, d.Metodi.Any(x => x.IdLabEsterno is not null)) ?? d.IdControllo.ToString(It),   // 11/12/2026
            d.Metodi.Select(m => new MetodoPerCliente(
                lab.Pulisci(m.DettagliMetodo, m.IdLabEsterno is not null) ?? lab.Pulisci(m.Descrizione, m.IdLabEsterno is not null)
                    ?? lab.Pulisci(m.DenominazioneRiga, m.IdLabEsterno is not null) ?? "—",
                lab.Pulisci(m.RifBiblio, m.IdLabEsterno is not null) ?? "—",
                m.IdLabEsterno is int id ? RegolaLaboratorioSubappalto.Simbolo(totale, numeroLab[id]) : (m.Accreditato ? "Sì" : "—"))).ToList())).ToList();
        return new DettaglioPerCliente(controlli,
            frasi.Select((f, i) => $"{RegolaLaboratorioSubappalto.Simbolo(totale, i + 1)} {f}").ToList(), totale);
    }

    public static string NomeFile(OffertaCliente o)
    {
        var cli = new string((o.Cliente.RagioneSociale ?? "Cliente").Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
        return $"Offerta_laboratorio_{cli}_{o.GenerataIl:yyyyMMdd}.pdf";
    }

    public static byte[] GeneraPdf(OffertaCliente o, string cartellaImmagini, LaboratoriEsterniPerCliente lab)
    {
        FontResolverLabAI.Registra();
        var renderer = new PdfDocumentRenderer { Document = Costruisci(o, cartellaImmagini, lab) };
        renderer.RenderDocument();
        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private static Document Costruisci(OffertaCliente o, string cartellaImmagini, LaboratoriEsterniPerCliente lab)
    {
        var doc = new Document();
        doc.Info.Title = "Offerta analisi di laboratorio";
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

        var logoHeader = Path.Combine(cartellaImmagini, "logo_header.png");
        if (File.Exists(logoHeader)) { var img = sec.Headers.Primary.AddImage(logoHeader); img.Width = LarghezzaLoghi; img.LockAspectRatio = true; }
        var logoFooter = Path.Combine(cartellaImmagini, "logo_footer.png");
        if (File.Exists(logoFooter)) { var img = sec.Footers.Primary.AddImage(logoFooter); img.Width = LarghezzaLoghi; img.LockAspectRatio = true; }
        var pagine = sec.Footers.Primary.AddParagraph();
        pagine.Format.Alignment = ParagraphAlignment.Center;
        pagine.Format.Font.Size = 7;
        pagine.AddText($"Offerta analisi di laboratorio – situazione al {o.GenerataIl:dd/MM/yyyy} – Pagina ");
        pagine.AddPageField();
        pagine.AddText(" di ");
        pagine.AddNumPagesField();

        // Destinatario
        var c = o.Cliente;
        var dest = sec.AddParagraph();
        dest.Format.Alignment = ParagraphAlignment.Right;
        dest.Format.SpaceAfter = "0.5cm";
        dest.AddFormattedText("Spett.le " + (c.RagioneSociale ?? ""), TextFormat.Bold);
        var indirizzo = string.Join(" ", new[] { c.Cap, c.Citta, string.IsNullOrWhiteSpace(c.Provincia) ? null : $"({c.Provincia})" }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (!string.IsNullOrWhiteSpace(c.Indirizzo)) { dest.AddLineBreak(); dest.AddText(c.Indirizzo!); }
        if (indirizzo.Length > 0) { dest.AddLineBreak(); dest.AddText(indirizzo); }
        if (!string.IsNullOrWhiteSpace(c.PartitaIva)) { dest.AddLineBreak(); dest.AddText("P.IVA " + c.PartitaIva); }

        var data = sec.AddParagraph($"Cattolica, {o.GenerataIl:dd/MM/yyyy}");
        data.Format.SpaceAfter = "0.4cm";

        var ogg = sec.AddParagraph(TestiOffertaCliente.Oggetto);
        ogg.Format.Font.Bold = true;
        ogg.Format.SpaceAfter = "0.3cm";
        foreach (var p in TestiOffertaCliente.Presentazione)
        {
            var par = sec.AddParagraph(p);
            par.Format.SpaceAfter = "0.15cm";
        }

        // ALL.1
        Titolo(sec, TestiOffertaCliente.TitoloAllegato);
        if (o.Righe.Count == 0)
            sec.AddParagraph("Nessun incarico di analisi attivo.");
        else
        {
            var t = Tabella(sec, (1.7, "Cod."), (8.0, "Incarico"), (2.2, "Costo"), (2.5, "Data incarico"), (2.6, "Ult. modifica"));
            foreach (var r in o.Righe)
            {
                var row = t.AddRow();
                row.Cells[0].AddParagraph(r.IdControllo.ToString(It));
                row.Cells[1].AddParagraph(Incarico(o, r, lab));
                var costo = row.Cells[2].AddParagraph(r.Prezzo.ToString("N2", It) + " €");
                costo.Format.Alignment = ParagraphAlignment.Right;
                row.Cells[3].AddParagraph(r.DataIncarico?.ToString("dd/MM/yyyy", It) ?? "—");
                var mod = row.Cells[4].AddParagraph(r.UltimaModifica?.ToString("dd/MM/yyyy", It) ?? "—");
                if (!string.IsNullOrWhiteSpace(r.EtichettaModifica))
                {
                    mod.AddLineBreak();
                    mod.AddFormattedText(r.EtichettaModifica!, new Font { Size = 7, Italic = true });
                }
            }
            var nota = sec.AddParagraph("Prezzi IVA esclusa.");
            nota.Format.Font.Size = 7.5;
            nota.Format.SpaceBefore = "0.1cm";
        }

        // Dettaglio incarico
        Titolo(sec, TestiOffertaCliente.TitoloDettaglio);
        var dett = Dettaglio(o, lab);   // 10/12/2026: stessi testi della pagina del portale
        foreach (var d in dett.Controlli)
        {
            var h = sec.AddParagraph(d.Titolo);
            h.Format.Font.Bold = true;
            h.Format.SpaceBefore = "0.3cm";
            h.Format.SpaceAfter = "0";
            h.Format.KeepWithNext = true;
            CodiceControlloPdf.Aggiungi(sec, Core.TitoliCliente.TitoliNeiDocumenti.Codice(d.IdControllo));   // 11/12/2026 (Mirko)
            if (d.Metodi.Count == 0) { sec.AddParagraph("Nessuna prova associata."); continue; }
            var t = Tabella(sec, (6.5, "Denominazione"), (9.0, "Metodo"), (1.5, "Accr."));
            foreach (var m in d.Metodi)
            {
                var row = t.AddRow();
                row.Cells[0].AddParagraph(m.Denominazione);
                var met = row.Cells[1].AddParagraph(m.Metodo);
                met.Format.Font.Size = 8;
                row.Cells[2].AddParagraph(m.Accr);
            }
        }
        foreach (var f in dett.Frasi)
        {
            var p = sec.AddParagraph(f);
            p.Format.Font.Size = 7.5;
            p.Format.SpaceBefore = "0.1cm";
        }
        if (dett.NumeroLaboratori > 0)
        {
            var avviso = sec.AddParagraph(TestiOfferta.NotaSubappalto(dett.NumeroLaboratori));
            avviso.Format.Font.Bold = true;
            avviso.Format.Shading.Color = new Color(0xFFFFF3D6);
            avviso.Format.SpaceBefore = "0.3cm";
            avviso.Format.SpaceAfter = "0.3cm";
        }

        // Condizioni
        foreach (var (titolo, paragrafi) in TestiOffertaCliente.Condizioni)
        {
            var h = sec.AddParagraph(titolo);
            h.Format.Font.Bold = true;
            h.Format.SpaceBefore = "0.35cm";
            h.Format.SpaceAfter = "0.1cm";
            h.Format.KeepWithNext = true;
            foreach (var p in paragrafi)
            {
                var par = sec.AddParagraph();
                par.Format.SpaceAfter = "0.1cm";
                var url = TestiOffertaCliente.IndirizzoCondizioni;
                var i = p.IndexOf(url, StringComparison.Ordinal);
                if (i < 0) { par.AddText(p); continue; }
                // Indirizzo delle Condizioni come collegamento cliccabile.
                par.AddText(p[..i]);
                var link = par.AddHyperlink(url, HyperlinkType.Web);
                link.AddFormattedText(url, new Font { Color = new Color(0xFF1F4E9E), Underline = Underline.Single });
                par.AddText(p[(i + url.Length)..]);
            }
        }

        return doc;
    }

    private static void Titolo(Section sec, string testo)
    {
        var h = sec.AddParagraph(testo);
        h.Format.Font.Bold = true;
        h.Format.Font.Size = 11;
        h.Format.SpaceBefore = "0.6cm";
        h.Format.SpaceAfter = "0.2cm";
        h.Format.Shading.Color = new Color(0xFFEEEEEE);
        h.Format.KeepWithNext = true;
    }

    private static Table Tabella(Section sec, params (double Cm, string Intestazione)[] colonne)
    {
        var t = sec.AddTable();
        t.Borders.Width = 0.5;
        t.Borders.Color = new Color(0xFFBBBBBB);
        t.Format.Font.Size = 8.5;
        foreach (var (cm, _) in colonne) t.AddColumn(Unit.FromCentimeter(cm));
        var hr = t.AddRow();
        hr.HeadingFormat = true;
        hr.Format.Font.Bold = true;
        hr.Shading.Color = new Color(0xFFF3F3F3);
        for (var i = 0; i < colonne.Length; i++) hr.Cells[i].AddParagraph(colonne[i].Intestazione);
        return t;
    }
}
