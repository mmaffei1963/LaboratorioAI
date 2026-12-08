using LaboratorioAI.Core.Qualita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>Fascicolo metodo (08/12/2026): revisioni unite, periodi per sezione, filtro operatore, ripartizione, carte.</summary>
public class MotoreFascicoloMetodoTest
{
    private static readonly DateTime Oggi = new(2026, 12, 8);
    private static readonly PeriodoFascicolo Quattro = new(new DateTime(2022, 12, 9), Oggi);
    private const string ChiavePh = "ph|uni en iso 10523:2012";

    // Due revisioni accreditate dello stesso metodo e un altro metodo.
    private static readonly ProvaPt[] Accreditati =
    {
        new() { IdMetodo = 11, NomeParametro = "pH", RifBiblio = " UNI EN ISO  10523:2012 ", CodMetodo = "C671", CodiceRevisione = "4", DataRevisione = new DateTime(2024, 1, 1) },
        new() { IdMetodo = 10, NomeParametro = "pH", RifBiblio = "UNI EN ISO 10523:2012", CodMetodo = "C664", CodiceRevisione = "3", DataRevisione = new DateTime(2020, 1, 1) },
        new() { IdMetodo = 20, NomeParametro = "Conducibilità", RifBiblio = "UNI EN 27888:1995", CodMetodo = "C700" },
    };

    private static ProvaPt Pt(int metodo, DateTime data, double? z, int op, bool esterno = true, string nome = "", DateTime? fine = null)
    {
        var m = Accreditati.First(x => x.IdMetodo == metodo);
        return new ProvaPt { IdQm = data.DayOfYear + op * 1000, IdMetodo = metodo, NomeParametro = m.NomeParametro, RifBiblio = m.RifBiblio,
            Data = data, Z = z, Esterno = esterno, IdOperatore = op, Operatore = nome == "" ? $"Operatore {op}" : nome, FineServizioOperatore = fine };
    }

    private static ProvaDoppio Chimico(int metodo, DateTime data, double v1, double v2, int op, int idProva = 0)
    {
        var m = Accreditati.First(x => x.IdMetodo == metodo);
        return new ProvaDoppio { Tipo = TipoDoppio.Chimici, IdProva = idProva, IdMetodo = metodo, NomeParametro = m.NomeParametro, RifBiblio = m.RifBiblio,
            DataInizioProva = data, V1 = v1, V2 = v2, Precisione = 1.0, IdOperatore = op, Operatore = $"Operatore {op}" };
    }

    private static FascicoloMetodo Calcola(IEnumerable<ProvaPt>? pt = null, IEnumerable<ProvaDoppio>? doppi = null,
        IEnumerable<ProveEseguiteOperatore>? eseguite = null, PeriodoFascicolo? periodoPt = null, PeriodoFascicolo? periodoDoppi = null,
        bool? esterni = null, int? operatore = null, ISet<string>? esclusi = null) =>
        MotoreFascicoloMetodo.Calcola(ChiavePh, periodoPt ?? Quattro, periodoDoppi ?? Quattro, Quattro, esterni, operatore, Accreditati,
            pt ?? Array.Empty<ProvaPt>(), doppi ?? Array.Empty<ProvaDoppio>(), eseguite ?? Array.Empty<ProveEseguiteOperatore>(),
            Oggi, esclusi ?? new HashSet<string>())!;

    [Fact]
    public void Revisioni_unite_in_ordine_e_metodo_non_accreditato_null()
    {
        var f = Calcola();
        Assert.Equal(new[] { 10, 11 }, f.IdMetodi);
        Assert.Equal("C664 rev. 3 del 01/01/2020", f.Revisioni[0].Descrizione);
        Assert.Equal("pH", f.Parametro);
        Assert.Equal("C671 / C664 · UNI EN ISO 10523:2012".Split(" · ")[1], f.Riferimento.Split(" · ")[1]);
        Assert.Null(MotoreFascicoloMetodo.Calcola("x|y", Quattro, Quattro, Quattro, null, null, Accreditati, Array.Empty<ProvaPt>(),
            Array.Empty<ProvaDoppio>(), Array.Empty<ProveEseguiteOperatore>(), Oggi, new HashSet<string>()));
    }

    [Fact]
    public void ChiaveDaIdMetodo_porta_alla_stessa_chiave_per_ogni_revisione()
    {
        Assert.Equal(ChiavePh, MotoreFascicoloMetodo.ChiaveDaIdMetodo(10, Accreditati));
        Assert.Equal(ChiavePh, MotoreFascicoloMetodo.ChiaveDaIdMetodo(11, Accreditati));
        Assert.Null(MotoreFascicoloMetodo.ChiaveDaIdMetodo(99, Accreditati));
    }

    [Fact]
    public void Pt_di_tutte_le_revisioni_nel_periodo_e_altri_metodi_esclusi()
    {
        var f = Calcola(pt: new[]
        {
            Pt(10, new DateTime(2023, 3, 1), 0.5, 1),
            Pt(11, new DateTime(2025, 3, 1), 3.2, 2),
            Pt(11, new DateTime(2026, 3, 1), 2.4, 1, esterno: false),
            Pt(11, new DateTime(2021, 3, 1), 0.1, 1),   // fuori periodo
            Pt(20, new DateTime(2025, 3, 1), 0.1, 1),   // altro metodo
        });
        Assert.Equal(3, f.Pt.Totale);
        Assert.Equal(2, f.PtEsterni.Totale);
        Assert.Equal(1, f.PtInterni.Totale);
        Assert.Equal(1, f.Pt.Fuori);
        Assert.Equal(1, f.Pt.Attenzione);
        Assert.Equal("C", f.Pt.Classe);
        Assert.Equal(new DateTime(2023, 3, 1), f.ProvePt[0].Data);
    }

    [Fact]
    public void Periodo_diverso_per_sezione()
    {
        var pt = new[] { Pt(11, new DateTime(2023, 3, 1), 0.5, 1), Pt(11, new DateTime(2026, 3, 1), 0.5, 1) };
        var doppi = new[] { Chimico(11, new DateTime(2023, 3, 1), 1, 1.2, 1), Chimico(11, new DateTime(2026, 3, 1), 1, 1.2, 1) };
        var f = Calcola(pt, doppi, periodoPt: new PeriodoFascicolo(new DateTime(2026, 1, 1), Oggi));
        Assert.Equal(1, f.Pt.Totale);
        Assert.Equal(2, f.Doppi.Totale);
    }

    [Fact]
    public void Tipo_di_pt_e_operatore_filtrano_le_sezioni_ma_non_l_elenco_degli_operatori()
    {
        var pt = new[] { Pt(11, new DateTime(2025, 3, 1), 0.5, 1), Pt(11, new DateTime(2025, 4, 1), 3.5, 2), Pt(11, new DateTime(2025, 5, 1), 0.5, 2, esterno: false) };
        var soloEsterni = Calcola(pt, esterni: true);
        Assert.Equal(2, soloEsterni.Pt.Totale);

        var op2 = Calcola(pt, operatore: 2);
        Assert.Equal(2, op2.Pt.Totale);
        Assert.Equal(1, op2.Pt.Fuori);
        Assert.Single(op2.Operatori);
        Assert.Equal(2, op2.OperatoriDisponibili.Count);
    }

    [Fact]
    public void Ripartizione_per_operatore_con_prove_eseguite_non_in_servizio_ed_esclusi()
    {
        var pt = new[]
        {
            Pt(11, new DateTime(2025, 3, 1), 3.5, 1, nome: "Rossi Anna"),
            Pt(11, new DateTime(2025, 3, 2), 0.2, 2, nome: "Bianchi Luca", fine: new DateTime(2024, 6, 30)),
            Pt(11, new DateTime(2025, 3, 3), 0.2, 4, nome: "Pesaresi  Martina"),
        };
        var eseguite = new[]
        {
            new ProveEseguiteOperatore { IdOperatore = 1, Operatore = "Rossi Anna", N = 120 },
            new ProveEseguiteOperatore { IdOperatore = 3, Operatore = "Verdi Carla", N = 40 },
        };
        var f = Calcola(pt, doppi: new[] { Chimico(11, new DateTime(2025, 5, 1), 1, 3, 1) }, eseguite: eseguite,
            esclusi: new HashSet<string> { "pesaresi martina" });

        // Totali del metodo: contano anche gli esclusi.
        Assert.Equal(3, f.Pt.Totale);
        // Ripartizione: prima chi ha NC, poi in ordine di nome; esclusi fuori.
        Assert.Equal(new[] { "Rossi Anna", "Bianchi Luca", "Verdi Carla" }, f.Operatori.Select(o => o.Nome));
        var rossi = f.Operatori[0];
        Assert.True(rossi.HaNc);
        Assert.Equal(120, rossi.ProveEseguite);
        Assert.Equal(1, rossi.Doppi.Fuori);
        Assert.False(f.Operatori[1].InServizio);
        Assert.True(f.Operatori[2].SenzaControlli);
    }

    [Fact]
    public void Una_carta_per_tipo_e_revisione_in_ordine_di_tempo()
    {
        var doppi = new[]
        {
            Chimico(11, new DateTime(2025, 6, 1), 1, 1.1, 1, idProva: 3),
            Chimico(10, new DateTime(2023, 6, 1), 1, 1.1, 1, idProva: 1),
            Chimico(11, new DateTime(2025, 1, 1), 1, 1.1, 1, idProva: 2),
        };
        var f = Calcola(doppi: doppi);
        Assert.Equal(2, f.Carte.Count);
        Assert.Equal(10, f.Carte[0].IdMetodo);
        Assert.Equal(new[] { 2, 3 }, f.Carte[1].Punti.Select(p => p.IdProva));
        Assert.Equal(new[] { 10, 11 }, f.DoppiPerTipo.Single().IdMetodi);
    }

    [Fact]
    public void Periodo_comprende_gli_estremi()
    {
        var p = new PeriodoFascicolo(new DateTime(2026, 1, 1), new DateTime(2026, 1, 31));
        Assert.True(p.Contiene(new DateTime(2026, 1, 31, 18, 0, 0)));
        Assert.True(p.Contiene(new DateTime(2026, 1, 1)));
        Assert.False(p.Contiene(new DateTime(2026, 2, 1)));
        Assert.False(p.Contiene(null));
    }
}
