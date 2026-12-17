using LaboratorioAI.Core.Provvigioni;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 17/12/2026: import AZW dal pulsante in background, una sola alla volta.
public class StatoImportazioneAzwTest
{
    private static readonly DateTime Adesso = new(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Quindici = TimeSpan.FromMinutes(15);

    [Fact] public void MaiImportatoSiAvvia() => Assert.Equal(DecisioneAvvioAzw.Avvia, RegoleAvvioImportazioneAzw.Decidi(Adesso, null, Quindici, false));
    [Fact] public void UltimaVecchiaSiAvvia() => Assert.Equal(DecisioneAvvioAzw.Avvia, RegoleAvvioImportazioneAzw.Decidi(Adesso, Adesso.AddMinutes(-16), Quindici, false));
    [Fact] public void UltimaRecenteNo() => Assert.Equal(DecisioneAvvioAzw.Recente, RegoleAvvioImportazioneAzw.Decidi(Adesso, Adesso.AddMinutes(-5), Quindici, false));
    [Fact] public void InCorsoVinceSuTutto() => Assert.Equal(DecisioneAvvioAzw.GiaInCorso, RegoleAvvioImportazioneAzw.Decidi(Adesso, Adesso.AddMinutes(-5), Quindici, true));

    [Fact]
    public void UnaSolaAllaVolta()
    {
        var s = new StatoImportazioneAzw();
        Assert.True(s.ProvaAInIniziare(Adesso, "Mirko"));
        Assert.True(s.InCorso);
        Assert.False(s.ProvaAInIniziare(Adesso.AddSeconds(5), "Selene"));
        Assert.Equal("Mirko", s.AvviataDa);

        s.Termina(Adesso.AddMinutes(2), true, "Dati aggiornati");
        Assert.False(s.InCorso);
        Assert.Null(s.AvviataUtc);
        Assert.Equal(new EsitoImportazioneAzw(Adesso, Adesso.AddMinutes(2), true, "Dati aggiornati", "Mirko"), s.UltimoEsito);
        Assert.True(s.ProvaAInIniziare(Adesso.AddMinutes(3), "Selene"));
    }

    [Fact]
    public void InParalleloNeParteUnaSola()
    {
        var s = new StatoImportazioneAzw();
        var partite = 0;
        Parallel.For(0, 200, i => { if (s.ProvaAInIniziare(Adesso, "x" + i)) Interlocked.Increment(ref partite); });
        Assert.Equal(1, partite);
    }
}
