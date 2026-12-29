using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using LaboratorioAI.Core.LaboratoriEsterni;
using LaboratorioAI.Dati.RefertiEsterni;
using MimeKit;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>
/// 29/12/2026: referti dei laboratori esterni, tappa 1. Solo dati INVENTATI (nessun dato di clienti o laboratori veri):
/// domini fittizi, PDF minimi creati qui, buste .p7m firmate con un certificato generato al momento.
/// </summary>
public class RefertiEsterniTest
{
    private static readonly byte[] PdfFinto = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF\n");
    private static readonly byte[] AltroPdfFinto = Encoding.ASCII.GetBytes("%PDF-1.7\n% altro\n%%EOF\n");

    // ── Riconoscimento del laboratorio dal mittente ──

    private static readonly (int, string?)[] Laboratori =
    [
        (1, "lab-alfa.example; @lab-alfa-referti.example"),
        (2, "lab-beta.example ; noreply@portale-lims.example"),
        (3, "portale-lims.example"),
        (4, null)
    ];

    [Theory]
    [InlineData("Referti Alfa <referti@lab-alfa.example>", 1)]
    [InlineData("qualcuno@MAIL.LAB-ALFA.EXAMPLE", 1)]              // sottodominio, maiuscole
    [InlineData("x@lab-alfa-referti.example", 1)]                  // voce scritta con la @ davanti
    [InlineData("noreply@portale-lims.example", 2)]                // indirizzo preciso vince sul dominio
    [InlineData("altro@portale-lims.example", 3)]
    [InlineData("chi@lab-alfa.example.truffa.example", null)]      // non è un sottodominio di lab-alfa.example
    [InlineData("chi@altrolab-alfa.example", null)]                // il dominio deve coincidere, non solo finire uguale
    [InlineData("senza-chiocciola", null)]
    [InlineData("", null)]
    public void Riconosce_il_laboratorio_dal_mittente(string mittente, int? atteso)
    {
        Assert.Equal(atteso, MittentiLaboratori.Riconosci(mittente, Laboratori));
    }

    [Fact]
    public void Stesso_dominio_su_due_laboratori_nessuno_vince()
    {
        var doppi = new (int, string?)[] { (1, "lab-gamma.example"), (2, "lab-gamma.example") };
        Assert.Null(MittentiLaboratori.Riconosci("a@lab-gamma.example", doppi));
    }

    [Fact]
    public void Voci_pulite_e_voci_non_valide()
    {
        Assert.Equal(new[] { "lab-alfa.example", "x@y.example" }, MittentiLaboratori.Voci(" @Lab-Alfa.example ; x@Y.example;lab-alfa.example "));
        Assert.Equal(new[] { "nonundominio", "a@@b.example" }, MittentiLaboratori.VociNonValide("nonundominio; ok.example; a@@b.example"));
        Assert.Empty(MittentiLaboratori.VociNonValide(null));
    }

    // ── Lettura delle email (MIME / .eml) ──

    private static byte[] Eml(Action<MimeMessage, BodyBuilder> prepara, bool conMessageId = true)
    {
        var m = new MimeMessage();
        m.From.Add(new MailboxAddress("Laboratorio Alfa", "referti@lab-alfa.example"));
        m.To.Add(new MailboxAddress("Casella prova", "casella@destinatario.example"));
        m.Subject = "Rapporto di prova inventato";
        m.Date = new DateTimeOffset(2026, 12, 20, 10, 30, 0, TimeSpan.FromHours(1));
        if (conMessageId) m.MessageId = "prova-123@lab-alfa.example"; else m.Headers.Remove(HeaderId.MessageId);
        var b = new BodyBuilder { TextBody = "In allegato il rapporto del campione 9999/01 (dato inventato)." };
        prepara(m, b);
        m.Body = b.ToMessageBody();
        if (!conMessageId) m.Headers.Remove(HeaderId.MessageId);
        using var ms = new MemoryStream();
        m.WriteTo(ms);
        return ms.ToArray();
    }

    private static byte[] Firma(byte[] contenuto)
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=Firma di prova", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var cms = new SignedCms(new ContentInfo(contenuto), detached: false);
        cms.ComputeSignature(new CmsSigner(cert));
        return cms.Encode();
    }

    [Fact]
    public void Legge_intestazione_testo_e_pdf_allegato()
    {
        var e = LettoreEmail.Leggi(Eml((_, b) =>
        {
            b.Attachments.Add("RdP_0001.pdf", PdfFinto, new ContentType("application", "pdf"));
            b.Attachments.Add("risultati.xlsx", new byte[] { 1, 2, 3 });
        }));
        Assert.Equal("prova-123@lab-alfa.example", e.InternetMessageId);
        Assert.Equal("referti@lab-alfa.example", e.Mittente);
        Assert.Equal("Rapporto di prova inventato", e.Oggetto);
        Assert.Equal(new DateTime(2026, 12, 20, 9, 30, 0, DateTimeKind.Utc), e.DataUtc);
        Assert.Contains("9999/01", e.Testo);
        var pdf = Assert.Single(e.Pdf);
        Assert.Equal("RdP_0001.pdf", pdf.NomeFile);
        Assert.Equal(PdfFinto, pdf.Pdf);
        Assert.False(pdf.FirmatoP7m);
        Assert.Equal(new[] { "risultati.xlsx" }, e.AltriAllegati);
    }

    [Fact]
    public void Estrae_il_pdf_dalla_busta_p7m_anche_in_base64_e_doppia()
    {
        var busta = Firma(PdfFinto);
        var doppia = Firma(Firma(AltroPdfFinto));
        var base64 = Encoding.ASCII.GetBytes(Convert.ToBase64String(busta, Base64FormattingOptions.InsertLineBreaks));
        var e = LettoreEmail.Leggi(Eml((_, b) =>
        {
            b.Attachments.Add("RdP_0002.pdf.p7m", busta, new ContentType("application", "pkcs7-mime"));
            b.Attachments.Add("RdP_0003.pdf.p7m.p7m", doppia);
            b.Attachments.Add("RdP_0004.pdf.p7m", base64);
        }));
        Assert.Equal(3, e.Pdf.Count);
        Assert.All(e.Pdf, p => Assert.True(p.FirmatoP7m));
        Assert.Equal(new[] { "RdP_0002.pdf", "RdP_0003.pdf", "RdP_0004.pdf" }, e.Pdf.Select(p => p.NomeFile));
        Assert.Equal(PdfFinto, e.Pdf[0].Pdf);
        Assert.Equal(AltroPdfFinto, e.Pdf[1].Pdf);
        Assert.Equal(PdfFinto, e.Pdf[2].Pdf);
    }

    [Fact]
    public void Pdf_dentro_un_email_inoltrata_come_allegato()
    {
        var interna = new MimeMessage();
        interna.From.Add(new MailboxAddress("", "referti@lab-alfa.example"));
        interna.Subject = "originale";
        var bi = new BodyBuilder { TextBody = "originale" };
        bi.Attachments.Add("RdP_0005.pdf", PdfFinto, new ContentType("application", "pdf"));
        interna.Body = bi.ToMessageBody();

        var e = LettoreEmail.Leggi(Eml((_, b) => b.Attachments.Add(new MessagePart { Message = interna })));
        Assert.Equal("RdP_0005.pdf", Assert.Single(e.Pdf).NomeFile);
    }

    [Fact]
    public void Allegato_p7m_senza_pdf_dentro_va_negli_avvisi()
    {
        var e = LettoreEmail.Leggi(Eml((_, b) => b.Attachments.Add("strano.p7m", Encoding.ASCII.GetBytes("questo non è un pdf"))));
        Assert.Empty(e.Pdf);
        Assert.Contains("strano.p7m", e.AltriAllegati);
        Assert.Single(e.Avvisi);
    }

    [Fact]
    public void Senza_message_id_si_usa_l_impronta_e_la_stessa_email_da_lo_stesso_id()
    {
        var dati = Eml((_, _) => { }, conMessageId: false);
        var a = LettoreEmail.Leggi(dati);
        var b = LettoreEmail.Leggi(dati.ToArray());
        Assert.StartsWith("sha256:", a.InternetMessageId);
        Assert.Equal(a.InternetMessageId, b.InternetMessageId);
        Assert.Equal(64, LettoreEmail.Impronta(dati).Length);
    }

    [Fact]
    public void Pdf_con_qualche_byte_prima_dell_intestazione()
    {
        var conPrefisso = new byte[] { 0x0D, 0x0A, 0x20 }.Concat(PdfFinto).ToArray();
        Assert.Equal(PdfFinto, LettoreEmail.EstraiPdf(conPrefisso, out var firmato));
        Assert.False(firmato);
        Assert.Null(LettoreEmail.EstraiPdf(Encoding.ASCII.GetBytes("niente pdf qui, solo testo"), out _));
    }
}
