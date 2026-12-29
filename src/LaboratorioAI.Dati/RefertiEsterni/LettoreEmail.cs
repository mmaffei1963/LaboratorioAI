using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Text;
using System.Text.RegularExpressions;
using MimeKit;

namespace LaboratorioAI.Dati.RefertiEsterni;

// 29/12/2026 (referti esterni, tappa 1): lettura delle email dei laboratori esterni.
// Formati: MIME (.eml, ed è anche il formato che darà Microsoft Graph) e Outlook .msg (cartella di prova, caricamento a mano).
// Allegati PDF anche dentro le buste firmate .p7m e dentro le email inoltrate come allegato.

/// <summary>Un allegato PDF trovato nell'email.</summary>
public sealed record AllegatoPdf(string NomeFile, byte[] Pdf, bool FirmatoP7m);

/// <summary>Email letta: dati di intestazione, testo e allegati PDF.</summary>
public sealed record EmailLetta(
    string InternetMessageId,
    string Mittente,
    string? Oggetto,
    DateTime DataUtc,
    string Testo,
    IReadOnlyList<AllegatoPdf> Pdf,
    IReadOnlyList<string> AltriAllegati,
    IReadOnlyList<string> Avvisi);

public static class LettoreEmail
{
    /// <summary>Estensioni lette dalla cartella di prova e dal caricamento a mano.</summary>
    public static readonly string[] Estensioni = [".eml", ".msg"];

    /// <summary>SHA-256 in esadecimale maiuscolo (64 caratteri).</summary>
    public static string Impronta(byte[] dati) => Convert.ToHexString(SHA256.HashData(dati));

    /// <summary>Legge un'email dai byte del file; il formato si riconosce dal contenuto (.msg = file composto OLE).</summary>
    public static EmailLetta Leggi(byte[] contenuto)
    {
        var msg = contenuto.Length > 8 && contenuto[0] == 0xD0 && contenuto[1] == 0xCF && contenuto[2] == 0x11 && contenuto[3] == 0xE0;
        return msg ? LeggiMsg(contenuto) : LeggiMime(contenuto);
    }

    // ── MIME (.eml / Graph) ──
    public static EmailLetta LeggiMime(byte[] contenuto)
    {
        using var flusso = new MemoryStream(contenuto);
        var m = MimeMessage.Load(flusso);
        var pdf = new List<AllegatoPdf>();
        var altri = new List<string>();
        var avvisi = new List<string>();
        RaccogliAllegati(m, pdf, altri, avvisi, 0);

        var mittente = m.From.Mailboxes.FirstOrDefault()?.Address ?? m.Sender?.Address ?? "";
        var testo = m.TextBody ?? DaHtml(m.HtmlBody);
        var data = m.Date == DateTimeOffset.MinValue ? DateTime.UtcNow : m.Date.UtcDateTime;
        return new EmailLetta(IdMessaggio(m.MessageId, contenuto), mittente, m.Subject, data, testo ?? "", pdf, altri, avvisi);
    }

    private static void RaccogliAllegati(MimeMessage m, List<AllegatoPdf> pdf, List<string> altri, List<string> avvisi, int livello)
    {
        foreach (var parte in m.BodyParts)
        {
            if (parte is MessagePart inoltrata && inoltrata.Message is not null && livello < 3)
            {
                RaccogliAllegati(inoltrata.Message, pdf, altri, avvisi, livello + 1);   // email inoltrata come allegato
                continue;
            }
            if (parte is not MimePart p) continue;
            var nome = p.FileName ?? p.ContentType.Name ?? "";
            var tipo = p.ContentType.MimeType.ToLowerInvariant();
            var candidato = tipo is "application/pdf" or "application/pkcs7-mime" or "application/x-pkcs7-mime"
                || nome.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || nome.EndsWith(".p7m", StringComparison.OrdinalIgnoreCase);
            if (!candidato)
            {
                if (p.IsAttachment && nome.Length > 0) altri.Add(nome);
                continue;
            }
            using var ms = new MemoryStream();
            p.Content?.DecodeTo(ms);
            AggiungiPdf(nome.Length > 0 ? nome : "allegato.pdf", ms.ToArray(), pdf, altri, avvisi);
        }
    }

    // ── Outlook .msg ──
    public static EmailLetta LeggiMsg(byte[] contenuto)
    {
        using var flusso = new MemoryStream(contenuto);
        using var m = new MsgReader.Outlook.Storage.Message(flusso);
        var pdf = new List<AllegatoPdf>();
        var altri = new List<string>();
        var avvisi = new List<string>();
        RaccogliAllegatiMsg(m, pdf, altri, avvisi, 0);

        // Il mittente vero sta nelle intestazioni di trasporto; Sender.Email può essere un indirizzo interno di Exchange.
        var mittente = m.Headers?.From?.Address;
        if (string.IsNullOrWhiteSpace(mittente) || !mittente.Contains('@')) mittente = m.Sender?.Email;
        if (string.IsNullOrWhiteSpace(mittente) || !mittente.Contains('@')) mittente = m.SenderRepresenting?.Email ?? "";
        var data = (m.SentOn ?? m.ReceivedOn)?.UtcDateTime ?? DateTime.UtcNow;
        var testo = m.BodyText ?? DaHtml(m.BodyHtml) ?? "";
        return new EmailLetta(IdMessaggio(m.Headers?.MessageId, contenuto),
            mittente, m.Subject, data, testo, pdf, altri, avvisi);
    }

    private static void RaccogliAllegatiMsg(MsgReader.Outlook.Storage.Message m, List<AllegatoPdf> pdf, List<string> altri,
        List<string> avvisi, int livello)
    {
        foreach (var a in m.Attachments)
        {
            if (a is MsgReader.Outlook.Storage.Message inoltrata && livello < 3)
            {
                RaccogliAllegatiMsg(inoltrata, pdf, altri, avvisi, livello + 1);
                continue;
            }
            if (a is not MsgReader.Outlook.Storage.Attachment allegato || allegato.Data is null) continue;
            var nome = allegato.FileName ?? "";
            if (nome.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || nome.EndsWith(".p7m", StringComparison.OrdinalIgnoreCase))
                AggiungiPdf(nome, allegato.Data, pdf, altri, avvisi);
            else if (!allegato.IsInline && nome.Length > 0)
                altri.Add(nome);
        }
    }

    // ── Comuni ──
    private static void AggiungiPdf(string nome, byte[] dati, List<AllegatoPdf> pdf, List<string> altri, List<string> avvisi)
    {
        var estratto = EstraiPdf(dati, out var firmato);
        if (estratto is null)
        {
            altri.Add(nome);
            avvisi.Add($"«{nome}»: non contiene un PDF leggibile.");
            return;
        }
        var nomePdf = firmato && nome.EndsWith(".p7m", StringComparison.OrdinalIgnoreCase) ? nome[..^4] : nome;
        while (firmato && nomePdf.EndsWith(".p7m", StringComparison.OrdinalIgnoreCase)) nomePdf = nomePdf[..^4];
        if (!nomePdf.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) nomePdf += ".pdf";
        pdf.Add(new AllegatoPdf(nomePdf, estratto, firmato));
    }

    /// <summary>
    /// Il PDF contenuto nei dati: così com'è, oppure estratto da una o più buste firmate .p7m (CAdES, anche in base64).
    /// Null se non c'è un PDF. La firma non viene verificata: serve solo il documento.
    /// </summary>
    public static byte[]? EstraiPdf(byte[] dati, out bool firmato)
    {
        firmato = false;
        for (var giro = 0; giro < 4; giro++)
        {
            if (InizioPdf(dati) == 0) return dati;
            // Prima la busta: dentro un .p7m l'intestazione «%PDF-» compare già nei primi byte della busta stessa.
            var busta = AproBusta(dati);
            if (busta is null && InizioPdf(dati) is int i) return dati[i..];   // PDF con qualche byte prima dell'intestazione
            busta ??= AproBusta(DaBase64(dati));
            if (busta is null) return null;
            dati = busta;
            firmato = true;
        }
        return null;
    }

    private static int? InizioPdf(byte[] d)
    {
        var limite = Math.Min(d.Length - 5, 1024);
        for (var i = 0; i <= limite; i++)
            if (d[i] == '%' && d[i + 1] == 'P' && d[i + 2] == 'D' && d[i + 3] == 'F' && d[i + 4] == '-') return i;
        return null;
    }

    private static byte[]? AproBusta(byte[]? d)
    {
        if (d is null || d.Length < 16) return null;
        try
        {
            var cms = new SignedCms();
            cms.Decode(d);
            return cms.ContentInfo.Content;
        }
        catch (CryptographicException) { return null; }
    }

    private static byte[]? DaBase64(byte[] d)
    {
        try
        {
            var testo = Encoding.ASCII.GetString(d);
            testo = Regex.Replace(testo, "-----(BEGIN|END)[^-]*-----", "");
            testo = Regex.Replace(testo, @"\s", "");
            return testo.Length < 16 ? null : Convert.FromBase64String(testo);
        }
        catch (FormatException) { return null; }
    }

    /// <summary>Message-ID senza &lt;&gt;; se manca, uno sintetico dall'impronta del file (stessa email = stesso id).</summary>
    private static string IdMessaggio(string? messageId, byte[] contenuto)
    {
        var id = (messageId ?? "").Trim().Trim('<', '>').Trim();
        return id.Length > 0 ? (id.Length > 400 ? id[..400] : id) : "sha256:" + Impronta(contenuto);
    }

    private static string? DaHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;
        var t = Regex.Replace(html, @"<(script|style)[^>]*>.*?</\1>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"<br\s*/?>|</p>|</div>|</tr>", "\n", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, "<[^>]+>", " ");
        t = System.Net.WebUtility.HtmlDecode(t);
        return Regex.Replace(t, @"[ \t]+", " ").Trim();
    }
}
