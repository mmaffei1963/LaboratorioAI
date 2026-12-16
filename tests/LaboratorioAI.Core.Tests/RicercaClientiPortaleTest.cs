using LaboratorioAI.Core.ClientiPortale;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 16/12/2026: Ricerche → «Codice cliente portale», ricerca flessibile.
public class RicercaClientiPortaleTest
{
    private static ClientePortaleArcLab C(int id, string nome, bool attivo = true, string? piva = null, string? cf = null, string? codice = null,
        params SedePortale[] sedi) => new(id, codice ?? "C" + id, nome, piva, cf, attivo, null, sedi);

    private static SedePortale S(string? nome, string? indirizzo, string? comune, bool attiva = true) => new(1, nome, indirizzo, null, comune, null, attiva);

    private static readonly IReadOnlyList<RicercaClientiPortale.Voce> Indice = RicercaClientiPortale.Indicizza(new[]
    {
        C(1, "RAGANELLI SRL", piva: "02345678901", sedi: S("Hotel Bellavista", "Viale Trieste 12", "Pesaro")),
        C(2, "Ragazzi & C. S.N.C.", sedi: S("Bar Centrale", "Via Roma 1", "Rimini")),
        C(3, "Caffè Città di Forlì s.a.s.", cf: "RSSMRA80A01H294X", sedi: S("Caffè", "Piazza Saffi 3", "Forlì")),
        C(4, "RAGANELLI MARIO", attivo: false, sedi: S("Casa", "Via Pesaro 4", "Cattolica")),
        C(5, "Società Agricola Rossi S.S.", codice: "10457"),
    });

    private static int[] Cerca(string q) => RicercaClientiPortale.Cerca(Indice, q).Select(c => c.IdCliente).ToArray();

    [Fact] public void ParoleParzialiSuNomeEComuneDellaSede() => Assert.Equal(new[] { 1, 4 }, Cerca("rag pesar"));

    [Fact] public void OrdineDiversoStessoRisultato() => Assert.Equal(Cerca("rag pesar"), Cerca("PESAR rag"));

    [Fact] public void TutteLeParoleDevonoEsserci() => Assert.Empty(Cerca("raganelli rimini"));

    [Fact]
    public void PrimaChiHaLaParolaNelNomeEPiuAllInizio()
    {
        var i = RicercaClientiPortale.Indicizza(new[]
        {
            C(1, "Condominio Via Raggi", sedi: S(null, null, "Pesaro")),
            C(2, "Bar Centrale", sedi: S("Ragno d'oro", null, "Pesaro")),
            C(3, "Raganelli", sedi: S(null, null, "Pesaro")),
        });
        Assert.Equal(new[] { 3, 1, 2 }, RicercaClientiPortale.Cerca(i, "rag pesar").Select(c => c.IdCliente).ToArray());
    }

    [Fact] public void PrimaIClientiAttivi() => Assert.Equal(1, Cerca("raganelli")[0]);

    [Theory]
    [InlineData("raganelli srl")]
    [InlineData("raganelli s.r.l.")]
    [InlineData("Raganelli S.R.L")]
    [InlineData("s. r. l. raganelli")]
    public void FormeSocietarieIgnorate(string q) => Assert.Contains(1, Cerca(q));

    [Fact] public void SncECommercialeIgnorati() => Assert.Equal(new[] { 2 }, Cerca("ragazzi & c. snc"));

    [Theory]
    [InlineData("caffe citta forli")]
    [InlineData("CAFFÈ CITTÀ FORLÌ")]
    [InlineData("forli' caffe'")]
    public void AccentiEApostrofiIgnorati(string q) => Assert.Equal(new[] { 3 }, Cerca(q));

    [Fact] public void IndirizzoDellaSede() => Assert.Equal(new[] { 3 }, Cerca("piazza saffi"));

    [Fact] public void PartitaIvaCodiceFiscaleECodiceCliente()
    {
        Assert.Equal(new[] { 1 }, Cerca("02345678901"));
        Assert.Equal(new[] { 1 }, Cerca("2345678"));
        Assert.Equal(new[] { 3 }, Cerca("rssmra80a01h294x"));
        Assert.Equal(new[] { 5 }, Cerca("10457"));
    }

    [Fact] public void SocietaAgricolaSemplice() => Assert.Equal(new[] { 5 }, Cerca("soc. agricola rossi s.s."));

    [Theory]
    [InlineData("")]
    [InlineData("ra")]
    [InlineData("r.a")]
    [InlineData("srl")]
    public void TestoTroppoCortoONessunaParolaUtile(string q) => Assert.Empty(Cerca(q));

    [Fact]
    public void MassimoVentiRisultati()
    {
        var molti = RicercaClientiPortale.Indicizza(Enumerable.Range(1, 50).Select(i => C(i, $"Bar Mario {i}")));
        Assert.Equal(20, RicercaClientiPortale.Cerca(molti, "bar mario").Count);
    }

    [Fact]
    public void NormalizzazioneEParole()
    {
        Assert.Equal("caffe citta di forli s a s", RicercaClientiPortale.Normalizza("Caffè Città di Forlì s.a.s."));
        Assert.Equal(new[] { "caffe", "citta", "forli" }, RicercaClientiPortale.Parole("Caffè Città di Forlì s.a.s."));
        Assert.Equal(new[] { "lli", "bianchi" }, RicercaClientiPortale.Parole("F.lli Bianchi snc"));
        Assert.Equal(new[] { "rossi" }, RicercaClientiPortale.Parole("Rossi & C. s.n.c."));
        Assert.Equal(new[] { "bagno", "7" }, RicercaClientiPortale.Parole("Bagno 7 s.r.l."));
    }

    [Theory]
    [InlineData("mario.rossi@dominio.it", "m***@dominio.it")]
    [InlineData("a@b.it", "a***@b.it")]
    [InlineData("senza-chiocciola", "***")]
    public void EmailMascherata(string email, string atteso) => Assert.Equal(atteso, RicercaClientiPortale.MascheraEmail(email));

    [Fact]
    public void TestoEmailPalomar()
    {
        var t = EmailCodicePortale.Testo("Rossi & Figli", "7429", "https://marea.palomar.srl/portale", "refertazione@mare-a.com");
        Assert.Contains("https://marea.palomar.srl/portale", t);
        Assert.Contains("<strong>7429</strong>", t);
        Assert.Contains("Password: la partita IVA della vostra azienda. Se l'avete cambiata e non la ricordate, chiedete il ripristino a", t);
        Assert.Contains("mailto:refertazione@mare-a.com", t);
        Assert.Contains("Se non avete chiesto voi questo messaggio, potete ignorarlo.", t);
        Assert.DoesNotContain("chiamateci", t);
        Assert.Contains("Rossi &amp; Figli", t);
    }
}
