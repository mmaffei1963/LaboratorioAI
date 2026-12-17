using LaboratorioAI.Core.ClientiPerServizio;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 16/12/2026: filtro «Cliente» di Clienti per servizio con il motore di «Codice cliente portale».
public class RicercaClientiServizioTest
{
    private static ClienteServizi C(int id, string nome, string? piva = null, params SedeCliente[] sedi) => new(id, "C" + id, nome, piva, null, sedi);
    private static SedeCliente S(string? nome, string? indirizzo, string? citta, string? prov = null) => new(id++, nome, indirizzo, null, citta, prov, null);
    private static int id = 1;

    private static readonly ClienteServizi[] Clienti =
    {
        C(1, "RAGANELLI S.R.L.", "02345678901", S("Hotel Bellavista", "Viale Trieste 12", "Pesaro", "PU")),
        C(2, "Hotel Mare di Rossi & C. snc", null, S("Albergo", "Via Roma 1", "Rimini", "RN")),
        C(3, "Caffè Città s.a.s.", null, S("Bar", "Piazza Saffi 3", "Forlì", "FC")),
        C(4, "Bianchi Mario", null),
    };

    private static int[] Filtra(string q) => Clienti.Where(RicercaClientiServizio.Filtro(q)!).Select(c => c.IdClienteArcLab).ToArray();

    [Fact] public void TestoTrovaAncheIlNomeDellaSede() => Assert.Equal(new[] { 1, 2 }, Filtra("hotel"));

    [Fact] public void ParoleParzialiInQualunqueOrdine() => Assert.Equal(new[] { 1 }, Filtra("pesar rag"));

    [Fact] public void FormeSocietarieEAccenti()
    {
        Assert.Equal(new[] { 2 }, Filtra("rossi & c. s.n.c."));
        Assert.Equal(new[] { 3 }, Filtra("CAFFE' citta forli"));
    }

    [Fact] public void IndirizzoProvinciaPivaCodice()
    {
        Assert.Equal(new[] { 3 }, Filtra("piazza saffi"));
        Assert.Equal(new[] { 2 }, Filtra("rn"));
        Assert.Equal(new[] { 1 }, Filtra("2345678"));
        Assert.Equal(new[] { 4 }, Filtra("c4"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("srl")]
    public void SenzaParoleUtiliNonFiltra(string q) => Assert.Null(RicercaClientiServizio.Filtro(q));

    [Fact]
    public void SuggerimentiDopoTreCaratteriMassimoVentiPrimaNelNome()
    {
        Assert.Empty(RicercaClientiServizio.Suggerimenti(Clienti, "ho"));
        Assert.Equal(new[] { 2, 1 }, RicercaClientiServizio.Suggerimenti(Clienti, "hotel").Select(c => c.IdClienteArcLab).ToArray());
        var molti = Enumerable.Range(100, 50).Select(i => C(i, $"Bar Mario {i}")).ToList();
        Assert.Equal(20, RicercaClientiServizio.Suggerimenti(molti, "bar mario").Count);
    }

    // 17/12/2026: associazioni e A.S.D. con P.IVA «99999999999»: si trovano anche per codice fiscale.
    [Fact]
    public void TrovaAncheIlCodiceFiscale()
    {
        var asd = new ClienteServizi(50, "C50", "A.S.D. Nuoto Riccione", "99999999999", null, Array.Empty<SedeCliente>(), "91012345678");
        var altro = new ClienteServizi(51, "C51", "Palestra Uno", "02345678901", null, Array.Empty<SedeCliente>(), "02345678901");
        var tutti = new[] { asd, altro };
        Assert.Equal(new[] { 50 }, tutti.Where(RicercaClientiServizio.Filtro("91012345678")!).Select(c => c.IdClienteArcLab));
        Assert.Equal(50, Assert.Single(RicercaClientiServizio.Suggerimenti(tutti, "910123")).IdClienteArcLab);
    }
}
