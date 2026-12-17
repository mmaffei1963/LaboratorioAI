using LaboratorioAI.Core.Provvigioni;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 17/12/2026: import notturno affidabile senza IIS: 03:05, recupero all'avvio, attesa del file AZW fermo.
public class RegoleImportazioneNotturnaTest
{
    private static readonly TimeSpan Ora = new(3, 5, 0);
    private static DateTime G(int giorno, int h, int m, int s = 0) => new(2026, 12, giorno, h, m, s);

    [Theory]
    [InlineData(null, 3, 5)]
    [InlineData("", 3, 5)]
    [InlineData("boh", 3, 5)]
    [InlineData("03:30", 3, 30)]
    [InlineData("3:10", 3, 10)]
    [InlineData("25:00", 3, 5)]
    public void OraDallImpostazione(string? valore, int h, int m) => Assert.Equal(new TimeSpan(h, m, 0), RegoleImportazioneNotturna.Ora(valore));

    [Fact]
    public void ProssimaEsecuzione()
    {
        Assert.Equal(G(17, 3, 5), RegoleImportazioneNotturna.ProssimaEsecuzione(G(17, 3, 0), Ora));   // l'agente ACCREDIA sveglia l'app alle 03:00
        Assert.Equal(G(18, 3, 5), RegoleImportazioneNotturna.ProssimaEsecuzione(G(17, 3, 5), Ora));
        Assert.Equal(G(18, 3, 5), RegoleImportazioneNotturna.ProssimaEsecuzione(G(17, 7, 47), Ora));
    }

    [Fact] public void RecuperoQuandoLImportDiOggiManca() =>
        Assert.True(RegoleImportazioneNotturna.ServeRecupero(G(17, 7, 47), Ora, G(16, 16, 49)));   // il caso del 17/12

    [Fact] public void RecuperoMaiImportato() => Assert.True(RegoleImportazioneNotturna.ServeRecupero(G(17, 7, 47), Ora, null));

    [Fact] public void NienteRecuperoSeFattoDopoLOraDiOggi()
    {
        Assert.False(RegoleImportazioneNotturna.ServeRecupero(G(17, 7, 47), Ora, G(17, 3, 7)));   // notturno riuscito
        Assert.False(RegoleImportazioneNotturna.ServeRecupero(G(17, 9, 0), Ora, G(17, 8, 1)));    // pulsante dopo le 03:05
    }

    [Fact] public void NienteRecuperoPrimaDellOra() =>
        Assert.False(RegoleImportazioneNotturna.ServeRecupero(G(17, 3, 0), Ora, G(16, 16, 49)));  // ci pensa l'import delle 03:05

    [Fact]
    public void FileFermo()
    {
        var adesso = new DateTime(2026, 12, 17, 2, 5, 30, DateTimeKind.Utc);
        var quiete = TimeSpan.FromMinutes(1);
        Assert.False(RegoleImportazioneNotturna.FileFermo(adesso, adesso.AddSeconds(-9), quiete));   // Copia.bat finito alle 03:05:21 (11/12)
        Assert.True(RegoleImportazioneNotturna.FileFermo(adesso, adesso.AddMinutes(-3), quiete));
        Assert.True(RegoleImportazioneNotturna.FileFermo(adesso, null, quiete));
    }
}
