using System.Security.Cryptography;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using LaboratorioAI.Core.Qualita;
using A = DocumentFormat.OpenXml.Drawing;
using M = DocumentFormat.OpenXml.Math;
using V = DocumentFormat.OpenXml.Vml;

namespace LaboratorioAI.Documenti.Qualita;

/// <summary>
/// Lettura di una procedura di prova dal .docx (07/12/2026, definizione-qualita-procedure-prova.md).
/// Il file si apre in sola lettura su una copia in memoria. Estrae le righe dell'intestazione e i blocchi
/// del corpo (paragrafi, elenchi, tabelle, didascalie delle caselle di testo, immagini); il riconoscimento
/// delle sezioni è in <see cref="MotoreProcedureProva"/>.
/// </summary>
public static class LettoreProceduraProva
{
    /// <summary>Legge una PP.</summary>
    public static DocumentoPpLetto Leggi(byte[] docx, string? nomeFile)
    {
        var impronta = Convert.ToHexString(SHA256.HashData(docx));
        // Copia in memoria modificabile: serve solo a sciogliere gli smart tag, non si salva mai.
        using var flusso = new MemoryStream();
        flusso.Write(docx);
        flusso.Position = 0;
        using var doc = WordprocessingDocument.Open(flusso, true, new OpenSettings { AutoSave = false });
        var principale = doc.MainDocumentPart ?? throw new InvalidOperationException("Il file non contiene un documento Word.");
        if (principale.Document is not null) SciogliSmartTag(principale.Document);
        foreach (var h in principale.HeaderParts) if (h.Header is not null) SciogliSmartTag(h.Header);

        var lettura = new Lettura(principale);
        var righe = RigheIntestazione(principale);
        var blocchi = new List<BloccoPp>();
        foreach (var el in principale.Document?.Body?.ChildElements ?? Enumerable.Empty<OpenXmlElement>())
            lettura.Blocchi(el, blocchi);

        return new DocumentoPpLetto(MotoreProcedureProva.Analizza(righe, blocchi, nomeFile), lettura.Immagini, impronta);
    }

    // I vecchi Word hanno gli «smart tag» (w:smartTag, es. «36°C», «10 ml»): l'SDK non li conosce e li legge
    // come elementi sconosciuti, con dentro run sconosciuti, così il loro testo andrebbe perso. Si sostituisce
    // ogni smart tag con i suoi run, riletti come run veri. Dal più interno al più esterno.
    private static void SciogliSmartTag(OpenXmlElement radice)
    {
        var tag = radice.Descendants<OpenXmlUnknownElement>().Where(e => e.LocalName == "smartTag").Reverse().ToList();
        foreach (var st in tag)
        {
            var genitore = st.Parent;
            if (genitore is null) continue;
            foreach (var figlio in st.ChildElements.ToList())
            {
                if (figlio.LocalName == "smartTagPr") continue;
                OpenXmlElement nuovo = figlio is OpenXmlUnknownElement { LocalName: "r" } ? new Run(figlio.OuterXml) : figlio.CloneNode(true);
                genitore.InsertBefore(nuovo, st);
            }
            st.Remove();
        }
    }

    // L'intestazione buona è quella che contiene il codice PP; se non c'è, la più lunga.
    private static List<string> RigheIntestazione(MainDocumentPart principale)
    {
        var candidate = principale.HeaderParts
            .Select(h => h.Header?.Descendants<Paragraph>()
                .Where(p => !SottoDaSaltare(p))
                .Select(p => TestoSemplice(p))
                .Where(t => t.Trim().Length > 0)
                .ToList() ?? [])
            .ToList();
        return candidate.FirstOrDefault(r => r.Any(x => x.Replace(" ", "").Contains("PP0", StringComparison.OrdinalIgnoreCase)))
               ?? candidate.OrderByDescending(r => r.Count).FirstOrDefault()
               ?? [];
    }

    // Le alternative «Fallback» ripetono il contenuto delle «Choice»; il testo delle caselle si legge a parte.
    private static bool SottoDaSaltare(OpenXmlElement e) =>
        e.Ancestors().Any(a => a is AlternateContentFallback || a.LocalName == "txbxContent");

    private static string TestoSemplice(OpenXmlElement e)
    {
        var sb = new StringBuilder();
        foreach (var d in e.Descendants())
        {
            if (SottoDaSaltare(d) && !SottoDaSaltare(e)) continue;
            if (d is Text t) sb.Append(t.Text);
            else if (d is M.Text mt) sb.Append(mt.Text);
            else if (d is TabChar) sb.Append(' ');
        }
        return sb.ToString();
    }

    private sealed class Lettura(MainDocumentPart principale)
    {
        private readonly Dictionary<string, int> _numeroPerRel = new();
        public List<ImmaginePp> Immagini { get; } = [];

        public void Blocchi(OpenXmlElement el, List<BloccoPp> esito)
        {
            switch (el)
            {
                case Paragraph p:
                    Paragrafo(p, esito);
                    break;
                case Table t:
                    esito.Add(Tabella(t));
                    break;
                case SdtBlock sdt:
                    foreach (var figlio in sdt.SdtContentBlock?.ChildElements ?? Enumerable.Empty<OpenXmlElement>())
                        Blocchi(figlio, esito);
                    break;
            }
        }

        private void Paragrafo(Paragraph p, List<BloccoPp> esito)
        {
            var (html, testo, grassetto) = Contenuto(p);
            var numerato = p.ParagraphProperties?.NumberingProperties is not null;
            esito.Add(new BloccoPp(numerato ? FormaBloccoPp.Elenco : FormaBloccoPp.Paragrafo, testo, html, numerato, grassetto));

            // Testo delle caselle di testo (didascalie delle figure), una volta sola.
            foreach (var casella in p.Descendants().Where(d => d.LocalName == "txbxContent" && !d.Ancestors().Any(a => a is AlternateContentFallback || a.LocalName == "txbxContent")))
                foreach (var pc in casella.Elements<Paragraph>())
                {
                    var (h, t, _) = Contenuto(pc);
                    if (t.Trim().Length > 0) esito.Add(new BloccoPp(FormaBloccoPp.Didascalia, t, h, false, false));
                }
        }

        private BloccoPp Tabella(Table t)
        {
            var html = new StringBuilder("<table class=\"pp-tabella\">");
            var testo = new StringBuilder();
            foreach (var riga in t.Elements<TableRow>())
            {
                html.Append("<tr>");
                var celle = new List<string>();
                foreach (var cella in riga.Elements<TableCell>())
                {
                    var span = cella.TableCellProperties?.GridSpan?.Val?.Value ?? 1;
                    var parti = new List<string>();
                    var testi = new List<string>();
                    foreach (var p in cella.Elements<Paragraph>())
                    {
                        var (h, tx, _) = Contenuto(p);
                        if (h.Length > 0) parti.Add(h);
                        if (tx.Trim().Length > 0) testi.Add(tx.Trim());
                    }
                    foreach (var interna in cella.Elements<Table>())
                    {
                        var b = Tabella(interna);
                        parti.Add(b.Html);
                        testi.Add(b.Testo);
                    }
                    html.Append(span > 1 ? $"<td colspan=\"{span}\">" : "<td>").Append(string.Join("<br>", parti)).Append("</td>");
                    celle.Add(string.Join(" ", testi));
                }
                html.Append("</tr>");
                testo.AppendLine(string.Join(" | ", celle));
            }
            html.Append("</table>");
            return new BloccoPp(FormaBloccoPp.Tabella, testo.ToString().TrimEnd(), html.ToString(), false, false);
        }

        // HTML del paragrafo (grassetto, corsivo, apice, pedice, immagini), testo semplice, «tutto in grassetto».
        private (string Html, string Testo, bool Grassetto) Contenuto(Paragraph p)
        {
            var html = new StringBuilder();
            var testo = new StringBuilder();
            var pezziConTesto = 0;
            var pezziInGrassetto = 0;
            var dentroCasella = p.Ancestors().Any(a => a.LocalName == "txbxContent");

            foreach (var d in p.Descendants())
            {
                if (!dentroCasella && SottoDaSaltare(d)) continue;
                if (dentroCasella && d.Ancestors().TakeWhile(a => a != p).Any(a => a is AlternateContentFallback || a.LocalName == "txbxContent")) continue;

                switch (d)
                {
                    case Text t when t.Text.Length > 0:
                    {
                        var rp = (t.Parent as Run)?.RunProperties;
                        var b = Attivo(rp?.Bold);
                        var i = Attivo(rp?.Italic);
                        var va = rp?.VerticalTextAlignment?.Val?.Value;
                        var pezzo = MotoreProcedureProva.Html(t.Text);
                        if (va == VerticalPositionValues.Superscript) pezzo = $"<sup>{pezzo}</sup>";
                        else if (va == VerticalPositionValues.Subscript) pezzo = $"<sub>{pezzo}</sub>";
                        if (i) pezzo = $"<i>{pezzo}</i>";
                        if (b) pezzo = $"<b>{pezzo}</b>";
                        html.Append(pezzo);
                        testo.Append(t.Text);
                        if (t.Text.Trim().Length > 0) { pezziConTesto++; if (b) pezziInGrassetto++; }
                        break;
                    }
                    case M.Text mt:
                        html.Append(MotoreProcedureProva.Html(mt.Text));
                        testo.Append(mt.Text);
                        if (mt.Text.Trim().Length > 0) pezziConTesto++;
                        break;
                    case TabChar:
                        html.Append(' ');
                        testo.Append(' ');
                        break;
                    case Break:
                        html.Append("<br>");
                        testo.Append('\n');
                        break;
                    case A.Blip blip when blip.Embed?.Value is string rel:
                        Immagine(rel, html);
                        break;
                    case V.ImageData img when img.RelationshipId?.Value is string rel:
                        Immagine(rel, html);
                        break;
                }
            }
            return (html.ToString().Trim(), testo.ToString(), pezziConTesto > 0 && pezziInGrassetto == pezziConTesto);
        }

        private static bool Attivo(OnOffType? v) => v is not null && (v.Val is null || v.Val.Value);

        private void Immagine(string rel, StringBuilder html)
        {
            if (!_numeroPerRel.TryGetValue(rel, out var numero))
            {
                if (!principale.TryGetPartById(rel, out var p) || p is not ImagePart parte) return;
                using var s = parte.GetStream();
                using var ms = new MemoryStream();
                s.CopyTo(ms);
                numero = Immagini.Count + 1;
                Immagini.Add(new ImmaginePp(numero, parte.ContentType, ms.ToArray()));
                _numeroPerRel[rel] = numero;
            }
            html.Append($"<img src=\"pp-img:{numero}\" alt=\"Figura\">");
        }
    }
}
