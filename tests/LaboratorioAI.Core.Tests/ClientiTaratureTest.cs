using LaboratorioAI.Core.ClientiPortale;
using LaboratorioAI.Core.Tarature;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 18/12/2026: casella «Cliente» dei moduli di taratura e collegamento una tantum delle tarature salvate solo col nome.
public class ClientiTaratureTest
{
    private static SedePortale S(int id, string? nome, string? comune, bool inUso = true) => new(id, nome, null, null, comune, null, inUso);
    private static ClientePortaleArcLab C(int id, string nome, bool attivo = true, params SedePortale[] sedi) =>
        new(id, "C" + id, nome, "0234567890" + (id % 10), null, attivo, null, sedi);

    private static readonly ClientePortaleArcLab Kalura = C(1, "KALURA S.R.L.  ", true, S(11, "HOTEL LA PIOPPA", "BOLOGNA"), S(12, "HOTEL VALDENZA", "CAPRARA"));

    [Fact]
    public void NomeSedeComeNelModulo()
    {
        Assert.Equal("HOTEL LA PIOPPA - BOLOGNA", ClientiTarature.NomeSede(S(1, " HOTEL LA PIOPPA  ", "BOLOGNA ")));
        Assert.Equal("HOTEL", ClientiTarature.NomeSede(S(1, "HOTEL", null)));
    }

    [Fact]
    public void SedeTrovataDalNomeDellaStruttura()
    {
        var s = Assert.Single(ClientiTarature.SediTrovate(Kalura, "pioppa"));
        Assert.Equal(11, s.IdInsediamento);
        Assert.Equal(new[] { 11 }, ClientiTarature.SediTrovate(Kalura, "kalura bologna").Select(x => x.IdInsediamento));
    }

    [Fact]
    public void CercandoIlClienteNonSiProponeUnaSede() => Assert.Empty(ClientiTarature.SediTrovate(Kalura, "kalura srl"));

    [Fact]
    public void LaRicercaTrovaLaSedeConParoleInAltroOrdine()
    {
        var indice = RicercaClientiPortale.Indicizza(new[] { Kalura, C(2, "ROSSI MARIO", true, S(21, "BAR SPORT", "RIMINI")) });
        Assert.Equal(1, Assert.Single(RicercaClientiPortale.Cerca(indice, "pioppa hotel")).IdCliente);
    }

    [Fact]
    public void CollegaUnSoloClienteTogliendoGliSpazi()
    {
        var c = ClientiTarature.Collega("kalura srl", new[] { Kalura });
        Assert.Equal(ClientiTarature.EsitoCollegamento.NessunCliente, c.Esito);   // senza punti: non è lo stesso nome
        c = ClientiTarature.Collega(" Kalura S.R.L. ", new[] { Kalura, C(2, "ALTRO") });
        Assert.Equal(ClientiTarature.EsitoCollegamento.Collegato, c.Esito);
        Assert.Equal(1, c.IdCliente);
        Assert.Null(c.IdInsediamento);                                             // due sedi in uso: sede non univoca
    }

    [Fact]
    public void OmonimiNonSiCollegano()
    {
        var c = ClientiTarature.Collega("HOTEL LEONI S.R.L.", new[] { C(1, "HOTEL LEONI S.R.L.  "), C(2, "hotel leoni s.r.l.", false) });
        Assert.Equal(ClientiTarature.EsitoCollegamento.PiuClienti, c.Esito);
        Assert.Equal(2, c.Candidati);
        Assert.Null(c.IdCliente);
    }

    [Fact]
    public void SedeSoloSeUnivoca()
    {
        Assert.Equal(31, ClientiTarature.Collega("A", new[] { C(3, "A", true, S(31, "X", null), S(32, "Y", null, inUso: false)) }).IdInsediamento);
        Assert.Equal(41, ClientiTarature.Collega("B", new[] { C(4, "B", true, S(41, "X", null, inUso: false)) }).IdInsediamento);
        Assert.Null(ClientiTarature.Collega("D", new[] { C(5, "D", true, S(51, "X", null, false), S(52, "Y", null, false)) }).IdInsediamento);
        Assert.Null(ClientiTarature.Collega("E", new[] { C(6, "E") }).IdInsediamento);
    }

    [Fact]
    public void NomeVuotoONonTrovato()
    {
        Assert.Equal(ClientiTarature.EsitoCollegamento.NessunCliente, ClientiTarature.Collega("  ", new[] { Kalura }).Esito);
        Assert.Equal(ClientiTarature.EsitoCollegamento.NessunCliente, ClientiTarature.Collega("Sconosciuto", new[] { Kalura }).Esito);
    }

    [Fact]
    public void APariteePrimaIlNomePiuCorto()
    {
        var indice = RicercaClientiPortale.Indicizza(new[] { C(1, "RICCIONE ARGENTO di Carla & C. s.a.s."), C(2, "RICCIONE BEVANDE S.R.L."), C(3, "RICCIONE S.R.L.  ") });
        Assert.Equal(3, RicercaClientiPortale.Cerca(indice, "riccione srl")[0].IdCliente);
    }
}
