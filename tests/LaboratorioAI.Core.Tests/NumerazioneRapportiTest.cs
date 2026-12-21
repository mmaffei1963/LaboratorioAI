using LaboratorioAI.Core.Servizi;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>21/12/2026: numero del rapporto di taratura assegnato sempre dal programma.</summary>
public class NumerazioneRapportiTest
{
    private static readonly DateOnly D26 = new(2026, 12, 21);

    [Fact]
    public void Primo_numero_dell_anno()
    {
        Assert.Equal("B26-001", NumerazioneRapporti.Prossimo(NumerazioneRapporti.Bilance, D26, []));
        Assert.Equal("26-001", NumerazioneRapporti.Prossimo(NumerazioneRapporti.Termometri, D26, []));
        Assert.Equal("I27-001", NumerazioneRapporti.Prossimo(NumerazioneRapporti.Incubatori, new DateOnly(2027, 1, 2), ["I26-038"]));
    }

    [Fact]
    public void Prende_il_piu_alto_piu_uno_anche_con_buchi()
    {
        Assert.Equal("M26-006", NumerazioneRapporti.Prossimo(NumerazioneRapporti.Mappatura, D26, ["M26-001", "M26-005", "M26-003"]));
    }

    [Fact]
    public void Ignora_altri_anni_altri_moduli_e_formati_strani()
    {
        var esistenti = new string?[] { "B25-099", "I26-050", "26-040", "B26-abc", null, " B26-004 " };
        Assert.Equal("B26-005", NumerazioneRapporti.Prossimo(NumerazioneRapporti.Bilance, D26, esistenti));
        // termometri: «B26-…» e «I26-…» non sono termometri
        Assert.Equal("26-041", NumerazioneRapporti.Prossimo(NumerazioneRapporti.Termometri, D26, esistenti));
    }

    [Fact]
    public void Oltre_999_continua()
    {
        Assert.Equal("26-1000", NumerazioneRapporti.Prossimo("", D26, ["26-999"]));
        Assert.Equal("26-1001", NumerazioneRapporti.Prossimo("", D26, ["26-1000", "26-999"]));
    }

    [Fact]
    public void Numero_gia_assegnato_non_cambia_nemmeno_se_cambia_l_anno()
    {
        Assert.Equal("B26-014", NumerazioneRapporti.Numero("B26-014", NumerazioneRapporti.Bilance, new DateOnly(2027, 1, 5), ["B27-003"]));
        Assert.Equal("B27-004", NumerazioneRapporti.Numero(null, NumerazioneRapporti.Bilance, new DateOnly(2027, 1, 5), ["B27-003"]));
        Assert.Equal("B27-004", NumerazioneRapporti.Numero("  ", NumerazioneRapporti.Bilance, new DateOnly(2027, 1, 5), ["B27-003"]));
    }
}
