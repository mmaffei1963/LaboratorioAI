using LaboratorioAI.Core.LaboratoriEsterni;
using LaboratorioAI.Core.Modelli;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>Ricerca negli invii ai laboratori esterni per cliente e periodo (30/12/2026).</summary>
public class StoricoInviiCampioniTest
{
    private static readonly DateTime Oggi = new(2026, 12, 30);
    private static readonly DateTime Dal = new(2026, 11, 30);
    private static readonly HashSet<(int, int)> Nessuna = new();

    private static ProvaCampioneEsterno D(int campione, int prova, int lab = 1, int? cliente = 10, string nomeCliente = "I.C.I. SRL",
        string? nomeProva = null, DateTime? analisi = null) => new()
    {
        IdCampione = campione, IdProva = prova, NumeroCampione = $"{campione}/1", IdCliente = cliente, Cliente = nomeCliente,
        Sede = "Sede - Cattolica", Prova = nomeProva ?? $"Prova {prova}", IdLabEsterno = lab, LabEsterno = $"Lab {lab}", DataAnalisi = analisi
    };

    private static ProvaInviata I(int invio, int campione, int prova, DateTime data, bool riuscito = true, bool mano = false, bool annullato = false) =>
        new(invio, 1, "Lab 1", data, riuscito, mano, annullato, campione, prova, $"{campione}/1");

    [Theory]
    [InlineData(true, false, false, StatoInvioCampione.Inviato)]
    [InlineData(false, false, false, StatoInvioCampione.NonRiuscito)]
    [InlineData(true, true, false, StatoInvioCampione.SegnatoAMano)]
    [InlineData(true, true, true, StatoInvioCampione.SegnaturaAnnullata)]
    public void StatoRegistrato(bool riuscito, bool mano, bool annullato, StatoInvioCampione atteso) =>
        Assert.Equal(atteso, StoricoInviiCampioni.StatoRegistrato(riuscito, mano, annullato));

    [Fact]
    public void StatoInAttesa_ArretratoPrimaDiIeri()
    {
        Assert.Equal(StatoInvioCampione.DaInviare, StoricoInviiCampioni.StatoInAttesa(Oggi.AddDays(-1), Oggi));
        Assert.Equal(StatoInvioCampione.DaInviare, StoricoInviiCampioni.StatoInAttesa(Oggi, Oggi));
        Assert.Equal(StatoInvioCampione.Arretrato, StoricoInviiCampioni.StatoInAttesa(Oggi.AddDays(-2), Oggi));
    }

    [Fact]
    public void Componi_UnaRigaPerCampioneEInvio_ConLeProveDiQuellInvio()
    {
        var inviate = new[] { I(1, 100, 1, Oggi.AddDays(-5).AddHours(10)), I(1, 100, 2, Oggi.AddDays(-5).AddHours(10)), I(2, 100, 3, Oggi.AddDays(-3)) };
        var dettagli = new[] { D(100, 1), D(100, 2), D(100, 3) };
        var r = StoricoInviiCampioni.Componi(inviate, dettagli, [], Nessuna, Dal, Oggi, Oggi, null);
        Assert.Equal(2, r.Count);
        Assert.Equal(2, r[0].IdInvio);                 // prima il più recente
        Assert.Equal(new[] { "Prova 1", "Prova 2" }, r[1].Prove);
        Assert.Equal("I.C.I. SRL", r[1].Cliente);
    }

    [Fact]
    public void Componi_PeriodoSullaDataDiInvio_ESullaDataAnalisiPerQuelliInAttesa()
    {
        var inviate = new[] { I(1, 100, 1, Dal.AddDays(-1)), I(2, 101, 2, Dal) };
        var attesa = new[] { D(200, 5, analisi: Dal.AddDays(-1)), D(201, 6, analisi: Oggi) };
        var r = StoricoInviiCampioni.Componi(inviate, [D(100, 1), D(101, 2)], attesa, Nessuna, Dal, Oggi, Oggi, null);
        Assert.Equal(new[] { "201/1", "101/1" }, r.Select(x => x.NumeroCampione));
    }

    [Fact]
    public void Componi_InAttesa_EscludeLeProveGiaInviateAQuelLaboratorio()
    {
        var attesa = new[] { D(200, 5, analisi: Oggi), D(200, 6, analisi: Oggi), D(201, 7, lab: 2, analisi: Oggi) };
        var gia = new HashSet<(int, int)> { (5, 1), (6, 1), (7, 1) };   // la 7 è stata inviata a un altro laboratorio
        var r = StoricoInviiCampioni.Componi([], [], attesa, gia, Dal, Oggi, Oggi, null);
        Assert.Single(r);
        Assert.Equal(201, r[0].IdCampione);
        Assert.Equal(StatoInvioCampione.DaInviare, r[0].Stato);
    }

    [Fact]
    public void Componi_PrimaArretratiPoiDaInviarePoiInviati()
    {
        var attesa = new[] { D(200, 5, analisi: Oggi), D(201, 6, analisi: Oggi.AddDays(-10)) };
        var r = StoricoInviiCampioni.Componi([I(1, 100, 1, Oggi)], [D(100, 1)], attesa, Nessuna, Dal, Oggi, Oggi, null);
        Assert.Equal(new[] { StatoInvioCampione.Arretrato, StatoInvioCampione.DaInviare, StatoInvioCampione.Inviato }, r.Select(x => x.Stato));
    }

    [Theory]
    [InlineData(null, 4)]
    [InlineData("inviati", 1)]
    [InlineData("mano", 2)]
    [InlineData("dafare", 1)]
    [InlineData("arretrati", 0)]
    public void Componi_FiltroStato(string? stato, int attese)
    {
        var inviate = new[] { I(1, 100, 1, Oggi), I(2, 101, 2, Oggi, mano: true), I(3, 102, 3, Oggi, mano: true, annullato: true) };
        var r = StoricoInviiCampioni.Componi(inviate, [], [D(200, 5, analisi: Oggi)], Nessuna, Dal, Oggi, Oggi, stato);
        Assert.Equal(attese, r.Count);
    }

    [Fact]
    public void Componi_FiltroCliente_ValePerInviatiEInAttesa()
    {
        var dettagli = new[] { D(100, 1, cliente: 10), D(101, 2, cliente: 20, nomeCliente: "ALTRO") };
        var attesa = new[] { D(200, 5, cliente: 10, analisi: Oggi), D(201, 6, cliente: 20, nomeCliente: "ALTRO", analisi: Oggi) };
        var r = StoricoInviiCampioni.Componi([I(1, 100, 1, Oggi), I(2, 101, 2, Oggi)], dettagli, attesa, Nessuna, Dal, Oggi, Oggi, null,
            x => x.IdCliente == 10);
        Assert.Equal(new[] { 200, 100 }, r.Select(x => x.IdCampione));
    }
}
