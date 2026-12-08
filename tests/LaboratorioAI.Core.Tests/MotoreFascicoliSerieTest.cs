using LaboratorioAI.Core.Qualita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>Fascicoli metodo in serie (08/12/2026): periodi per metodo, elenco dei metodi, prove eseguite per periodo.</summary>
public class MotoreFascicoliSerieTest
{
    private static readonly DateTime Oggi = new(2026, 12, 8);
    private static readonly PeriodoFascicolo Quattro = MotoreFascicoliSerie.UltimiAnni(4, Oggi);

    private static readonly ProvaPt[] Accreditati =
    {
        new() { IdMetodo = 10, NomeParametro = "(Acqua) pH", RifBiblio = "EN ISO 10523:2012", CodMetodo = "C664", DataRevisione = new DateTime(2013, 1, 1) },
        new() { IdMetodo = 11, NomeParametro = "(Acqua) pH", RifBiblio = "EN ISO 10523:2012", CodMetodo = "C671", DataRevisione = new DateTime(2015, 1, 1) },
        new() { IdMetodo = 20, NomeParametro = "Salmonella spp.", RifBiblio = "AFNOR BRD 07/11-12/05", CodMetodo = "M 703" },
        new() { IdMetodo = 30, NomeParametro = "(Superfici) Enterobacteriaceae", RifBiblio = "AFNOR 3M 01/06-09/97", CodMetodo = "M 710" },
    };

    [Fact]
    public void UltimiAnni_come_il_fascicolo_metodo()
    {
        Assert.Equal(new DateTime(2022, 12, 9), Quattro.Dal);
        Assert.Equal(Oggi, Quattro.Al);
        Assert.Equal(new DateTime(2016, 12, 9), MotoreFascicoliSerie.UltimiAnni(10, Oggi).Dal);
    }

    [Theory]
    [InlineData("", null, null, "")]
    [InlineData("10", null, null, "10")]
    [InlineData("7", null, null, "")]          // anni non previsti = predefinito
    [InlineData("date", null, null, "")]       // date a mano senza date = predefinito
    [InlineData("date", "2020-01-01", null, "date")]
    [InlineData(null, null, null, "")]
    public void Scelta_dalla_tendina(string? codice, string? dal, string? al, string atteso)
    {
        var s = MotoreFascicoliSerie.Scelta(codice, dal is null ? null : DateTime.Parse(dal), al is null ? null : DateTime.Parse(al));
        Assert.Equal(atteso, s.Codice);
    }

    [Fact]
    public void Periodo_predefinito_anni_e_date_a_mano()
    {
        Assert.Equal(Quattro, MotoreFascicoliSerie.Periodo(new SceltaPeriodo(), Quattro, Oggi));
        Assert.Equal(Quattro, MotoreFascicoliSerie.Periodo(null, Quattro, Oggi));
        Assert.Equal(new DateTime(2016, 12, 9), MotoreFascicoliSerie.Periodo(new SceltaPeriodo(10), Quattro, Oggi).Dal);
        // Solo «dal» a mano: «al» dal predefinito.
        var p = MotoreFascicoliSerie.Periodo(new SceltaPeriodo(null, new DateTime(2018, 1, 1)), Quattro, Oggi);
        Assert.Equal(new PeriodoFascicolo(new DateTime(2018, 1, 1), Oggi), p);
        // Date invertite: si scambiano.
        var inv = MotoreFascicoliSerie.Periodo(new SceltaPeriodo(null, new DateTime(2025, 1, 1), new DateTime(2024, 1, 1)), Quattro, Oggi);
        Assert.Equal(new PeriodoFascicolo(new DateTime(2024, 1, 1), new DateTime(2025, 1, 1)), inv);
    }

    [Fact]
    public void Unione_dei_periodi()
    {
        var u = MotoreFascicoliSerie.Unione(new[] { new PeriodoFascicolo(new DateTime(2020, 1, 1), new DateTime(2024, 1, 1)), Quattro });
        Assert.Equal(new PeriodoFascicolo(new DateTime(2020, 1, 1), Oggi), u);
    }

    private static ProvaPt Pt(int metodo, DateTime data, bool esterno, int idQm)
    {
        var m = Accreditati.First(x => x.IdMetodo == metodo);
        return new ProvaPt { IdQm = idQm, IdMetodo = metodo, NomeParametro = m.NomeParametro, RifBiblio = m.RifBiblio, Data = data, Esterno = esterno, Z = 0.5 };
    }

    [Fact]
    public void Elenco_revisioni_unite_matrice_reparto_pp_e_ultimo_pt()
    {
        var pt = new[]
        {
            Pt(10, new DateTime(2015, 5, 1), true, 1),     // fuori dal periodo, ma vale per l'ultimo PT se è il più recente
            Pt(11, new DateTime(2025, 3, 20), true, 2),
            Pt(11, new DateTime(2026, 6, 1), false, 3),    // interno più recente
            Pt(20, new DateTime(2024, 1, 1), true, 4),
        };
        var doppi = new[]
        {
            new ProvaDoppio { Tipo = TipoDoppio.Chimici, IdMetodo = 11, NomeParametro = "(Acqua) pH", RifBiblio = "EN ISO 10523:2012", DataInizioProva = new DateTime(2025, 1, 1) },
            new ProvaDoppio { Tipo = TipoDoppio.Diluizioni, IdMetodo = 30, NomeParametro = "(Superfici) Enterobacteriaceae", RifBiblio = "AFNOR 3M 01/06-09/97", DataFineProva = new DateTime(2025, 1, 1) },
        };
        var pp = new Dictionary<string, (string Codice, string? Reparto)> { [MotorePt.ChiaveMetodo("(Acqua) pH", "EN ISO 10523:2012")] = ("PP07-35", "Chimica") };

        var tutti = MotoreFascicoliSerie.Elenco(Accreditati, pt, doppi, null, Quattro, Quattro, Quattro, pp);
        Assert.Equal(3, tutti.Count);
        var ph = tutti.Single(m => m.Parametro == "(Acqua) pH");
        Assert.Equal(new[] { 10, 11 }, ph.IdMetodi);
        Assert.Equal("C664 / C671 · EN ISO 10523:2012", ph.Riferimento);
        Assert.Equal("Acque", ph.Matrice);
        Assert.Equal("Chimica", ph.Reparto);
        Assert.Equal("PP07-35", ph.Pp);
        Assert.Equal(new DateTime(2026, 6, 1), ph.UltimoPt);
        Assert.False(ph.UltimoPtEsterno);
        Assert.Equal(2, ph.Pt);
        Assert.Equal(1, ph.Doppi);

        var salm = tutti.Single(m => m.Parametro == "Salmonella spp.");
        Assert.Equal("Alimenti", salm.Matrice);
        Assert.Equal("Microbiologia", salm.Reparto);
        Assert.Null(salm.Pp);

        var sup = tutti.Single(m => m.Matrice == "Superfici");
        Assert.Null(sup.UltimoPt);
        Assert.Equal(1, sup.Diluizioni);

        // Solo esterni: l'ultimo PT del pH è quello esterno del 2025.
        var esterni = MotoreFascicoliSerie.Elenco(Accreditati, pt, doppi, true, Quattro, Quattro, Quattro, pp).Single(m => m.Parametro == "(Acqua) pH");
        Assert.Equal(new DateTime(2025, 3, 20), esterni.UltimoPt);
        Assert.True(esterni.UltimoPtEsterno);
        Assert.Equal(1, esterni.Pt);
    }

    [Fact]
    public void Prove_eseguite_sommate_sul_periodo_del_metodo()
    {
        var giorni = new[]
        {
            new ProveEseguiteGiorno { IdMetodo = 10, IdOperatore = 1, Operatore = "Rossi Anna", Giorno = new DateTime(2023, 1, 10), N = 5 },
            new ProveEseguiteGiorno { IdMetodo = 11, IdOperatore = 1, Operatore = "Rossi Anna", Giorno = new DateTime(2026, 1, 10), N = 3 },
            new ProveEseguiteGiorno { IdMetodo = 11, IdOperatore = 2, Operatore = "Bianchi Luca", Giorno = new DateTime(2020, 1, 10), N = 9 },  // fuori periodo
            new ProveEseguiteGiorno { IdMetodo = 20, IdOperatore = 1, Operatore = "Rossi Anna", Giorno = new DateTime(2026, 1, 10), N = 7 },     // altro metodo
        };
        var r = MotoreFascicoliSerie.ProveEseguite(giorni, new[] { 10, 11 }, Quattro);
        var rossi = Assert.Single(r);
        Assert.Equal(8, rossi.N);
    }
}
