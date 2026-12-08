using LaboratorioAI.Core.Qualita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>Fascicolo operatore (07/12/2026): filtri, raggruppamento per metodo, esiti e classi.</summary>
public class MotoreFascicoloOperatoreTest
{
    private static readonly DateTime Dal = new(2026, 1, 1), Al = new(2026, 12, 31);
    private const int Op = 7;

    // Due revisioni accreditate dello stesso metodo (stesso parametro e riferimento, codici diversi) e un altro metodo.
    private static readonly ProvaPt[] Accreditati =
    {
        new() { IdMetodo = 10, NomeParametro = "pH", RifBiblio = "UNI EN ISO 10523:2012", CodMetodo = "C664", DataRevisione = new DateTime(2020, 1, 1) },
        new() { IdMetodo = 11, NomeParametro = "pH", RifBiblio = " UNI EN ISO  10523:2012 ", CodMetodo = "C671", DataRevisione = new DateTime(2024, 1, 1) },
        new() { IdMetodo = 20, NomeParametro = "Conducibilità", RifBiblio = "UNI EN 27888:1995 #c:\\doc.pdf#", CodMetodo = "C700" },
    };

    private static ProvaPt Pt(int metodo, DateTime data, double? z, bool esterno = true, int op = Op, double? trovato = null, double? atteso = null)
    {
        var m = Accreditati.FirstOrDefault(x => x.IdMetodo == metodo);
        return new ProvaPt { IdQm = data.DayOfYear, IdMetodo = metodo, NomeParametro = m?.NomeParametro ?? "Altro", RifBiblio = m?.RifBiblio ?? "X",
            Data = data, Z = z, Esterno = esterno, IdOperatore = op, Trovato = trovato, Atteso = atteso };
    }

    private static ProvaDoppio Chimico(int metodo, DateTime data, double v1, double v2, double? r = 1.0, int op = Op)
    {
        var m = Accreditati.FirstOrDefault(x => x.IdMetodo == metodo);
        return new ProvaDoppio { Tipo = TipoDoppio.Chimici, IdMetodo = metodo, NomeParametro = m?.NomeParametro ?? "Altro", RifBiblio = m?.RifBiblio ?? "X",
            DataInizioProva = data, V1 = v1, V2 = v2, Precisione = r, IdOperatore = op };
    }

    private static FascicoloOperatore Calcola(IEnumerable<ProvaPt>? pt = null, IEnumerable<ProvaDoppio>? doppi = null,
        IEnumerable<ProveEseguiteMetodo>? eseguite = null, bool? esterni = null, string? chiave = null) =>
        MotoreFascicoloOperatore.Calcola(Op, Dal, Al, esterni, chiave, Accreditati, pt ?? Array.Empty<ProvaPt>(),
            doppi ?? Array.Empty<ProvaDoppio>(), eseguite ?? Array.Empty<ProveEseguiteMetodo>());

    [Fact]
    public void EsitoPt_ZScore_E_QualitativiSenzaZ()
    {
        Assert.Equal(EsitoControllo.Ok, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, 2.0)));
        Assert.Equal(EsitoControllo.Attenzione, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, -2.5)));
        Assert.Equal(EsitoControllo.Fuori, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, 3.0)));
        // 08/12/2026: prima lo z (anche nei qualitativi: z = 0 con trovato ≠ atteso resta OK, come Access).
        Assert.Equal(EsitoControllo.Ok, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, 0, false, trovato: 0, atteso: 1) with { Qualitativo = true }));
        Assert.Equal(EsitoControllo.Fuori, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, -4, true, trovato: 0, atteso: 1) with { Qualitativo = true }));
        // Senza z, solo nei qualitativi (esterni e interni): trovato diverso da atteso = insoddisfacente.
        Assert.Equal(EsitoControllo.Fuori, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, null, false, trovato: 0, atteso: 1) with { Qualitativo = true }));
        Assert.Equal(EsitoControllo.Fuori, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, null, true, trovato: 0, atteso: 1) with { Qualitativo = true }));
        Assert.Equal(EsitoControllo.Ok, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, null, false, trovato: 1, atteso: 1) with { Qualitativo = true }));
        // Quantitativi senza z: non valutabili, anche interni.
        Assert.Equal(EsitoControllo.NonValutabile, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, null, false, trovato: 0, atteso: 1)));
        Assert.Equal(EsitoControllo.NonValutabile, MotoreFascicoloOperatore.EsitoDiPt(Pt(10, Dal, null, true, trovato: 0, atteso: 1)));
    }

    [Fact]
    public void RevisioniDelloStessoMetodo_UnaRiga()
    {
        var f = Calcola(pt: new[] { Pt(10, new DateTime(2026, 2, 1), 0.5), Pt(11, new DateTime(2026, 3, 1), 1.0) });
        var r = Assert.Single(f.Righe);
        Assert.Equal(2, r.Pt.Totale);
        Assert.Equal("C664 / C671 · UNI EN ISO 10523:2012", r.Metodo);
    }

    [Fact]
    public void FiltraOperatorePeriodoTipoENonAccreditati()
    {
        var f = Calcola(pt: new[]
        {
            Pt(10, new DateTime(2026, 5, 1), 0.1),
            Pt(10, new DateTime(2026, 12, 31, 15, 0, 0), 0.1),          // ultimo giorno compreso
            Pt(10, new DateTime(2025, 12, 31), 0.1),                    // prima del periodo
            Pt(10, new DateTime(2026, 5, 1), 0.1, op: 99),              // altro operatore
            Pt(99, new DateTime(2026, 5, 1), 0.1),                      // metodo non accreditato
            Pt(10, new DateTime(2026, 6, 1), 0.1, esterno: false),
        }, esterni: true);
        Assert.Equal(2, f.Pt.Totale);
        Assert.Equal(2, f.PtEsterni.Totale);
        Assert.Equal(0, f.PtInterni.Totale);
    }

    [Fact]
    public void ClasseSulPeriodoSenzaRecupero_ConOkDopoUltimoFail()
    {
        var prove = new List<ProvaPt> { Pt(20, new DateTime(2026, 1, 10), 3.5) };
        for (var i = 1; i <= 4; i++) prove.Add(Pt(20, new DateTime(2026, 2, i), 0.5));
        var r = Assert.Single(Calcola(pt: prove).Righe);
        Assert.Equal("C", r.Pt.Classe);          // 1 FAIL su 5 = 20%: resta C
        Assert.Equal(4, r.OkDopoUltimoFail);
        Assert.True(r.HaNc);
        Assert.Equal("Conducibilità", r.Parametro);
        Assert.Equal("C700 · UNI EN 27888:1995", r.Metodo); // senza il link #...#
    }

    [Fact]
    public void Doppi_EsitiEIdMetodiPerIlDettaglio()
    {
        var f = Calcola(doppi: new[]
        {
            Chimico(10, new DateTime(2026, 3, 1), 7.0, 7.1),            // entro
            Chimico(11, new DateTime(2026, 3, 2), 7.0, 7.5),            // attenzione (0,5 > 0,3084)
            Chimico(11, new DateTime(2026, 3, 3), 7.0, 8.5),            // fuori
            Chimico(10, new DateTime(2026, 3, 4), 7.0, 8.5, r: null),   // senza limite
            new ProvaDoppio { Tipo = TipoDoppio.Diluizioni, IdMetodo = 10, NomeParametro = "pH", RifBiblio = "UNI EN ISO 10523:2012",
                DataFineProva = new DateTime(2026, 3, 5), V1 = 100, V2 = 100, V3 = 20, V4 = 20, IdOperatore = Op },
        });
        var r = Assert.Single(f.Righe);
        Assert.Equal(new ContiFascicolo(4, 1, 1, 1, 1), r.Doppi);
        var t = Assert.Single(r.DoppiPerTipo);
        Assert.Equal(new[] { 10, 11 }, t.IdMetodi);
        Assert.Equal(1, r.Diluizioni.Totale);
        Assert.Equal(new[] { 10 }, r.IdMetodiDiluizioni);
        Assert.Equal(2, f.DoppiNc.Count(p => p.Tipo == TipoDoppio.Chimici));
    }

    [Fact]
    public void MetodoEseguitoSenzaControlli_Evidenziato()
    {
        var f = Calcola(eseguite: new[]
        {
            new ProveEseguiteMetodo { IdMetodo = 20, NomeParametro = "Conducibilità", RifBiblio = Accreditati[2].RifBiblio, N = 12 },
            new ProveEseguiteMetodo { IdMetodo = 99, NomeParametro = "Altro", RifBiblio = "X", N = 50 }, // non accreditato
        });
        var r = Assert.Single(f.Righe);
        Assert.Equal(12, r.ProveEseguite);
        Assert.True(r.SenzaControlli);
    }

    [Fact]
    public void FiltroPerMetodo_EOperatoriInServizio()
    {
        var chiave = MotorePt.ChiaveMetodo("Conducibilità", "UNI EN 27888:1995 #c:\\doc.pdf#");
        var f = Calcola(pt: new[] { Pt(10, new DateTime(2026, 2, 1), 0.5), Pt(20, new DateTime(2026, 2, 1), 0.5) }, chiave: chiave);
        Assert.Equal("Conducibilità", Assert.Single(f.Righe).Parametro);

        var esclusi = new HashSet<string> { "pesaresi martina" };
        var oggi = new DateTime(2026, 12, 7);
        Assert.False(MotoreFascicoloOperatore.InServizio("Pesaresi  Martina", null, oggi, esclusi));
        Assert.False(MotoreFascicoloOperatore.InServizio("Rossi Anna", new DateTime(2026, 1, 1), oggi, esclusi));
        Assert.True(MotoreFascicoloOperatore.InServizio("Rossi Anna", null, oggi, esclusi));
        Assert.Equal(2, MotoreFascicoloOperatore.MetodiPerFiltro(Accreditati).Count);
    }
}
