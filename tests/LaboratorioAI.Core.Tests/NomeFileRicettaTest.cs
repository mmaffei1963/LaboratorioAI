using LaboratorioAI.Core.Modelli;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>28/12/2026: nome breve dei file delle Ricette nutrizionali.</summary>
public class NomeFileRicettaTest
{
    private static readonly DateOnly Data = new(2026, 12, 28);

    [Fact]
    public void Nome_breve_con_cliente_senza_forma_societaria()
    {
        var nome = NomeFileRicetta.Componi("Ricetta", "Piadina evol", "ALIMENTA PRODUZIONI S.R.L.", Data, "pdf");
        Assert.Equal("Ricetta_Piadina_evol_ALIMENTA_PRODUZIONI_20261228.pdf", nome);
    }

    [Fact]
    public void Denominazione_lunghissima_accorciata_tra_due_parole()
    {
        var nome = NomeFileRicetta.Componi("Ricetta",
            "PIZZA BASE MARKET BASKET PA R6 FROZEN TO AMBIENT L23463 8 SERVING PER CONTAINER 1/4 CRUST (50G)",
            "ALIMENTA PRODUZIONI S.R.L.", Data, "pdf");
        Assert.Equal("Ricetta_PIZZA_BASE_MARKET_BASKET_PA_R6_FROZEN_ALIMENTA_PRODUZIONI_20261228.pdf", nome);
        Assert.True(nome.Length <= NomeFileRicetta.LunghezzaMassima);
    }

    [Theory]
    [InlineData("Torta della nonna", "Pasticceria Rossi S.n.c.")]
    [InlineData("Ñoquis à la crème brûlée con «virgolette» / barre \\ e : due punti ? * | < >", "Società Cooperativa Agricola Soc. Coop. a r.l.")]
    [InlineData("X", "Un committente dal nome davvero molto ma molto lungo che non finisce mai S.p.A.")]
    public void Mai_oltre_80_caratteri_e_solo_caratteri_validi(string den, string comm)
    {
        var nome = NomeFileRicetta.Componi("Ricetta", den, comm, Data, "pdf");
        Assert.True(nome.Length <= NomeFileRicetta.LunghezzaMassima, nome);
        Assert.Matches("^[A-Za-z0-9_]+\\.pdf$", nome);
        Assert.DoesNotContain("__", nome);
    }

    [Fact]
    public void Accenti_tolti()
    {
        Assert.Equal("Crema_pasticcera_gia_cotta", NomeFileRicetta.Pulisci("Crema pasticcera già cotta!"));
    }

    [Fact]
    public void Cliente_non_ripetuto_se_gia_nel_nome()
    {
        var nome = NomeFileRicetta.Componi("Ricetta", "Pane Rossi integrale", "ROSSI SRL", Data, "pdf");
        Assert.Equal("Ricetta_Pane_Rossi_integrale_20261228.pdf", nome);
    }

    [Fact]
    public void Senza_cliente_e_senza_data()
    {
        Assert.Equal("Nutrition_Facts_Pizza.rtf", NomeFileRicetta.Componi("Nutrition_Facts", "Pizza", null, null, "rtf"));
    }
}
