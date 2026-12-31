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
        string? nomeProva = null, DateTime? analisi = null, bool inAttesa = true, string? descrizione = null) => new()
    {
        InAttesa = inAttesa, DenominazioneCampione = descrizione,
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

    // ── 31/12/2026 ──

    [Fact]
    public void Componi_EsitatoSenzaInvio_ComeIl11811()
    {
        // Prova esitata e campione certificato, mai registrata come inviata: prima spariva dalla ricerca.
        var esterne = new[] { D(361727, 679811, lab: 5, nomeProva: "Ceneri insolubili in HCl", analisi: new DateTime(2026, 12, 14), inAttesa: false) };
        var r = StoricoInviiCampioni.Componi([], [], esterne, Nessuna, new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), Oggi, null);
        Assert.Single(r);
        Assert.Equal(StatoInvioCampione.EsitatoSenzaInvio, r[0].Stato);
        Assert.Equal("Esitato, invio non registrato", StoricoInviiCampioni.Etichetta(r[0].Stato));
        Assert.Single(StoricoInviiCampioni.Componi([], [], esterne, Nessuna, Dal, Oggi, Oggi, "senzainvio"));
        Assert.Empty(StoricoInviiCampioni.Componi([], [], esterne, Nessuna, Dal, Oggi, Oggi, "dafare"));
        // Se l'invio è registrato (anche fuori periodo) non compare come «senza invio».
        Assert.Empty(StoricoInviiCampioni.Componi([], [], esterne, new HashSet<(int, int)> { (679811, 5) }, Dal, Oggi, Oggi, null));
    }

    [Fact]
    public void Componi_StessoCampione_InAttesaEDEsitato_DueRighe()
    {
        var esterne = new[] { D(200, 5, analisi: Oggi, inAttesa: true), D(200, 6, analisi: Oggi, inAttesa: false) };
        var r = StoricoInviiCampioni.Componi([], [], esterne, Nessuna, Dal, Oggi, Oggi, null);
        Assert.Equal(new[] { StatoInvioCampione.DaInviare, StatoInvioCampione.EsitatoSenzaInvio }, r.Select(x => x.Stato));
    }

    [Theory]
    [InlineData("11811", "11811/01", "x", true)]
    [InlineData("11811", "11811/2", "x", true)]
    [InlineData("11811", "118110/01", "x", false)]
    [InlineData("11811", "1181/01", "x", false)]
    [InlineData("11811/01", "11811/01", "x", true)]
    [InlineData("11811/1", "11811/01", "x", true)]
    [InlineData(" 11811 / 01 ", "11811/01", "x", true)]
    [InlineData("11811/02", "11811/01", "x", false)]
    [InlineData("c6/214", "11811/01", "vongole sgusciate surgelate iqf  - l c6/214  - l.f  ul.26307km", true)]
    [InlineData("C6 214", "11811/01", "vongole sgusciate surgelate iqf  - l c6/214", true)]
    [InlineData("sgusciate vongole", "11811/01", "Vongole sgusciate", true)]
    [InlineData("c6/215", "11811/01", "vongole - l c6/214", false)]
    [InlineData("vongole", "11811/01", null, false)]
    public void FiltroCampione(string testo, string numero, string? descrizione, bool atteso) =>
        Assert.Equal(atteso, StoricoInviiCampioni.FiltroCampione(testo)!(numero, descrizione));

    [Fact]
    public void FiltroCampione_VuotoNonFiltra() => Assert.Null(StoricoInviiCampioni.FiltroCampione("  "));

    [Fact]
    public void Componi_FiltroCampione_SuInviatiEInAttesa()
    {
        var dettagli = new[] { D(100, 1, descrizione: "vongole - l c6/214") };
        var esterne = new[] { D(200, 5, analisi: Oggi, descrizione: "cozze") };
        var r = StoricoInviiCampioni.Componi([I(1, 100, 1, Oggi)], dettagli, esterne, Nessuna, Dal, Oggi, Oggi, null, campione: "c6/214");
        Assert.Equal(100, Assert.Single(r).IdCampione);
        Assert.Equal("vongole - l c6/214", r[0].Denominazione);
        Assert.Equal(200, Assert.Single(StoricoInviiCampioni.Componi([I(1, 100, 1, Oggi)], dettagli, esterne, Nessuna, Dal, Oggi, Oggi, null, campione: "200")).IdCampione);
    }
}
