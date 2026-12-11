using MigraDoc.DocumentObjectModel;

namespace LaboratorioAI.Documenti;

/// <summary>
/// 11/12/2026 (Mirko): riga piccola grigia «Cod. NNNN» sotto l'intestazione di un controllo nei PDF per il cliente
/// (preventivo, offerta laboratorio, ordine di accettazione). Nel Word la stessa riga è <see cref="CodiceControlloWord"/>.
/// </summary>
internal static class CodiceControlloPdf
{
    public static void Aggiungi(Section sec, string codice)
    {
        var p = sec.AddParagraph(codice);
        p.Format.Font.Size = 8;
        p.Format.Font.Color = new Color(0xFF6B6B6B);
        p.Format.SpaceBefore = "0.05cm";
        p.Format.SpaceAfter = "0.1cm";
        p.Format.KeepWithNext = true;
    }
}

/// <summary>
/// 11/12/2026 (Mirko): la stessa riga «Cod. NNNN» nei Word per il cliente (preventivo, ordine dei privati, contratto):
/// un paragrafo piccolo, colorato di grigio.
/// </summary>
internal static class CodiceControlloWord
{
    public const string Grigio = "6B6B6B";

    /// <summary>Colora di grigio il testo del paragrafo (il colore va prima della dimensione, come vuole Word).</summary>
    public static DocumentFormat.OpenXml.Wordprocessing.Paragraph Grigia(DocumentFormat.OpenXml.Wordprocessing.Paragraph p)
    {
        foreach (var run in p.Descendants<DocumentFormat.OpenXml.Wordprocessing.Run>())
        {
            var rPr = run.RunProperties ?? run.PrependChild(new DocumentFormat.OpenXml.Wordprocessing.RunProperties());
            var colore = new DocumentFormat.OpenXml.Wordprocessing.Color { Val = Grigio };
            if (rPr.GetFirstChild<DocumentFormat.OpenXml.Wordprocessing.FontSize>() is { } dim) rPr.InsertBefore(colore, dim);
            else rPr.Append(colore);
        }
        return p;
    }
}
