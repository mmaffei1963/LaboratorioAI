using LaboratorioAI.Core.ClientiPortale;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 17/12/2026: P.IVA segnaposto (associazioni e A.S.D.) e codice fiscale da mostrare.
public class PartitaIvaSegnapostoTest
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("99999999999")]
    [InlineData("00000000000")]
    [InlineData("9999999999")]       // 10 cifre
    [InlineData("SM12345")]          // estera: conta come segnaposto (regola del 17/12/2026)
    [InlineData("DE123456789")]
    [InlineData("0234567890A")]
    public void Segnaposto(string? piva) => Assert.True(PartitaIvaSegnaposto.E(piva));

    [Theory]
    [InlineData("02345678901")]
    [InlineData(" 02345678901 ")]
    [InlineData("023 456 789 01")]
    [InlineData("99999999990")]
    public void PartitaIvaVera(string piva) => Assert.False(PartitaIvaSegnaposto.E(piva));

    [Fact]
    public void CodiceFiscalePrimaArcLabPoiAzw()
    {
        Assert.Equal("RSSMRA80A01H294X", PartitaIvaSegnaposto.CodiceFiscale(" rssmra80a01h294x ", "91012345678"));
        Assert.Equal("91012345678", PartitaIvaSegnaposto.CodiceFiscale(null, "91012345678"));
        Assert.Equal("91012345678", PartitaIvaSegnaposto.CodiceFiscale("99999999999", "91012345678"));
        Assert.Null(PartitaIvaSegnaposto.CodiceFiscale("", " "));
    }

    // 17/12/2026 (risposta di refertazione): la password Palomar è il valore esatto del campo P.IVA.
    [Theory]
    [InlineData("99999999999", "99999999999")]
    [InlineData("00000000000", "00000000000")]
    [InlineData(" SM12345 ", "SM12345")]
    [InlineData("DE123456789", "DE123456789")]
    [InlineData("0234567890", "0234567890")]
    [InlineData("02345678901", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void PasswordDaMostrare(string? piva, string? attesa) => Assert.Equal(attesa, PartitaIvaSegnaposto.PasswordDaMostrare(piva));

    [Theory]
    [InlineData(null, true)]
    [InlineData("  ", true)]
    [InlineData("99999999999", false)]
    [InlineData("SM12345", false)]
    public void InvioSpentoSoloSeVuota(string? piva, bool vuota) => Assert.Equal(vuota, PartitaIvaSegnaposto.Vuota(piva));

    private const string Ripristino = ". Se l'avete cambiata e non la ricordate, chiedete il ripristino a";

    [Fact]
    public void EmailConPartitaIvaNormale()
    {
        var t = EmailCodicePortale.Testo("Hotel", "7429", "https://marea.palomar.srl/portale", "refertazione@mare-a.com", "02345678901");
        Assert.Contains("Password: la partita IVA della vostra azienda" + Ripristino, t);
        Assert.DoesNotContain("02345678901", t);
    }

    [Theory]
    [InlineData("99999999999")]
    [InlineData("SM12345")]
    public void EmailConValoreEsatto(string piva)
    {
        var t = EmailCodicePortale.Testo("A.S.D. Nuoto", "7430", "https://marea.palomar.srl/portale", "refertazione@mare-a.com", piva);
        Assert.Contains($"Password: <strong>{piva}</strong>" + Ripristino, t);
        Assert.DoesNotContain("partita IVA della vostra azienda", t);
    }
}
