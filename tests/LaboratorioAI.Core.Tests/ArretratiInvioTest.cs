using LaboratorioAI.Core.LaboratoriEsterni;
using LaboratorioAI.Core.Modelli;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>Arretrati dell'invio campioni ai laboratori esterni (19/12/2026).</summary>
public class ArretratiInvioTest
{
    private static readonly DateTime Dal = new(2026, 12, 18);

    private static ProvaDaInviare P(int campione, int prova, DateTime? analisi) =>
        new() { IdCampione = campione, IdProva = prova, NumeroCampione = $"{campione}/01", DataAnalisi = analisi };

    [Fact]
    public void InizioRicerca_ConArretrati_VaIndietroDi90Giorni()
    {
        Assert.Equal(new DateTime(2026, 9, 19), ArretratiInvio.InizioRicerca(Dal.AddHours(10), true));
        Assert.Equal(Dal, ArretratiInvio.InizioRicerca(Dal.AddHours(10), false));
    }

    [Fact]
    public void EArretrata_SoloPrimaDelPeriodo()
    {
        Assert.True(ArretratiInvio.EArretrata(P(1, 1, Dal.AddDays(-1)), Dal));
        Assert.False(ArretratiInvio.EArretrata(P(1, 1, Dal.AddHours(23)), Dal));   // stesso giorno: nel periodo
        Assert.False(ArretratiInvio.EArretrata(P(1, 1, null), Dal));
    }

    [Fact]
    public void Filtra_TogliSoloLeArretrateGiaInviate()
    {
        var prove = new[]
        {
            P(1, 10, Dal),                 // nel periodo, già inviata: resta (la pagina la segna «già inviato»)
            P(2, 20, Dal.AddDays(-30)),    // arretrata mai inviata: resta
            P(2, 21, Dal.AddDays(-30)),    // arretrata già inviata: via
            P(3, 30, Dal.AddDays(-5)),     // arretrata già inviata: via (campione intero)
        };
        var gia = new HashSet<int> { 10, 21, 30 };

        var r = ArretratiInvio.Filtra(prove, Dal, gia);

        Assert.Equal(new[] { 10, 20 }, r.Select(p => p.IdProva));
        Assert.Equal(1, ArretratiInvio.CampioniArretrati(r, Dal));
    }

    // ── Segnati a mano (19/12/2026) ──

    [Fact]
    public void ErroreDataInvio_VuotaFuturaOPrimaDellaRicezione()
    {
        var oggi = new DateTime(2026, 12, 19, 17, 0, 0);
        var ricezione = new DateTime(2026, 12, 2);
        Assert.NotNull(ArretratiInvio.ErroreDataInvio(null, oggi, ricezione));
        Assert.Contains("futuro", ArretratiInvio.ErroreDataInvio(oggi.AddDays(1), oggi, ricezione));
        Assert.Contains("02/12/2026", ArretratiInvio.ErroreDataInvio(ricezione.AddDays(-1), oggi, ricezione));
        Assert.Null(ArretratiInvio.ErroreDataInvio(oggi.Date, oggi, ricezione));       // oggi va bene
        Assert.Null(ArretratiInvio.ErroreDataInvio(ricezione, oggi, ricezione));       // stesso giorno della ricezione
        Assert.Null(ArretratiInvio.ErroreDataInvio(ricezione, oggi, null));
    }

    [Fact]
    public void ErroreAnnullamento_SoloSegnatureAManoConMotivo()
    {
        Assert.Contains("e-mail", ArretratiInvio.ErroreAnnullamento(false, false, "sbagliato"));
        Assert.Contains("già annullata", ArretratiInvio.ErroreAnnullamento(true, true, "sbagliato"));
        Assert.Contains("motivo", ArretratiInvio.ErroreAnnullamento(true, false, "   "));
        Assert.Null(ArretratiInvio.ErroreAnnullamento(true, false, "campione sbagliato"));
    }

    [Fact]
    public void Filtra_DopoAnnullamento_LArretratoTorna()
    {
        // Le segnature annullate non entrano tra le «già inviate» (lo fa la query): l'arretrato torna visibile.
        var prove = new[] { P(7, 70, Dal.AddDays(-3)) };
        Assert.Empty(ArretratiInvio.Filtra(prove, Dal, new HashSet<int> { 70 }));
        Assert.Single(ArretratiInvio.Filtra(prove, Dal, new HashSet<int>()));
    }

    [Fact]
    public void CampioniArretrati_ContaIlCampioneUnaVolta()
    {
        var prove = new[] { P(5, 1, Dal.AddDays(-2)), P(5, 2, Dal.AddDays(-2)), P(6, 3, Dal.AddDays(1)) };
        Assert.Equal(1, ArretratiInvio.CampioniArretrati(prove, Dal));
    }
}
