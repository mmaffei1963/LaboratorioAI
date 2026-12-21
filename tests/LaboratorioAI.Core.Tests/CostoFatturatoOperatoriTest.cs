using LaboratorioAI.Core.Direzione;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 21/12/2026: «Costo e fatturato per operatore» (MotoreCostoFatturatoOperatori). Importi inventati.

public class CostoFatturatoOperatoriTest
{
    private static readonly DateTime Dal = new(2025, 1, 1), Al = new(2025, 12, 31);

    private static readonly VoceAzwOperatore[] Voci =
    [
        new("CAR", "Carloni Andrea", false, "Personale"),
        new("MAR", "Marco Sertori", false, "Personale"),
        new("CHI", "Chiara Prioli", false, "Personale"),
        new("FED", "Federica Volponi", false, "Personale"),
        new("COM", "Compensi a terzi", false, "Personale"),
        new("RV", "Rimborsi viaggio", false, "Produzione"),
        new("AGG", "Aggiornamento e formazione", false, "Formazione"),
        new("AUT", "spese automezzi", false, "Generali"),
        new("LAB", "Materiali consumo laboratorio", false, "Produzione"),
        new("626", "Consulenza 626", true, "Ricavo"),
        new("ANA", "Analisi", true, "Ricavo"),
    ];

    private static OperatoreConfigurato O(int id, string nome, string tipo, string? voce, string? commesse, string? note = null) =>
        new(id, nome, tipo, voce, MotoreCostoFatturatoOperatori.Commesse(commesse), note);

    private static readonly OperatoreConfigurato[] Operatori =
    [
        O(1, "Carloni Andrea", TipiOperatoreCosti.Commerciale, "CAR", "CARAND"),
        O(2, "Sertori Marco", TipiOperatoreCosti.Socio, "MAR", "MARCO"),
        O(3, "Prioli Chiara", TipiOperatoreCosti.Laboratorio, "CHI", "CHIARA"),
        O(4, "Fatturato laboratorio", TipiOperatoreCosti.Laboratorio, null, "MIRKO;PRE"),
        O(5, "Volponi Federica", TipiOperatoreCosti.Struttura, "FED", null),
    ];

    private static RigaContabileOperatore R(string centro, string voce, string commessa, decimal importo, string? descr = null, int mese = 3) =>
        new(new DateTime(2025, mese, 10), centro, voce, commessa, "C1", descr, importo);

    private static RisultatoCostoFatturatoOperatori Calcola(IReadOnlyList<RigaContabileOperatore> righe, bool competenza = false,
        IReadOnlyList<RicavoCommercialeOperatore>? ricaviComm = null, IReadOnlyList<AltriDatiOperatore>? altri = null,
        IReadOnlyDictionary<string, DateTime>? prime = null, bool annoIntero = true) =>
        MotoreCostoFatturatoOperatori.Calcola(Dal, annoIntero ? Al : new DateTime(2025, 6, 30), annoIntero, competenza, Operatori, Voci, righe,
            ricaviComm ?? [], altri ?? [], prime ?? new Dictionary<string, DateTime> { ["CAR"] = new(2017, 1, 1), ["MAR"] = new(2017, 1, 1), ["CHI"] = new(2017, 1, 1), ["FED"] = new(2017, 1, 1) });

    [Fact]
    public void Commerciale_FissoEProvvigioniSeparate_RicavoSoloDaiClienti()
    {
        var r = Calcola([
            R("05", "CAR", "", -1000m, "Stipendi gennaio 2025"),
            R("05", "CAR", "", -200m, "Stipendi febbraio premi e incentivi"),
            R("05", "CAR", "", -50m, "Stiepndi Agosto premi e incentibi"),
            R("05", "RV", "CARAND", -30m),
            R("05", "626", "CARAND", 999m),   // commessa del commerciale sulle righe di fattura: NON è suo ricavo
        ], ricaviComm: [new(1, "codice venditore", "05", "626", 500m, 2)], altri: [new(1, 123m, null)]);
        var c = r.Operatori.Single(o => o.Id == 1);
        Assert.Equal(1000m, c.Personale);
        Assert.Equal(250m, c.Provvigioni);
        Assert.Equal(30m, c.Rimborsi);
        Assert.Equal(1280m, c.Costo);
        Assert.Equal(500m, c.Fatturato);
        Assert.Equal(123m, c.ProvvigioniMaturate);   // solo confronto: non entra nel costo
        Assert.Equal(500m - 1280m, c.Differenza);
        Assert.Contains(r.RicaviNonAttribuiti, x => x.Importo == 999m && x.Descrizione.Contains("commerciale"));
    }

    [Fact]
    public void Socio_CostoAzw_ConAvviso_ECompetenzaSoloAnnoIntero()
    {
        var righe = new[] { R("05", "MAR", "MARCO", -800m), R("05", "626", "MARCO", 2000m), R("05", "AGG", "MARCO", -40m) };
        var altri = new[] { new AltriDatiOperatore(2, null, 1500m) };

        var azw = Calcola(righe, altri: altri).Operatori.Single(o => o.Id == 2);
        Assert.Equal(800m, azw.Personale);
        Assert.Equal(40m, azw.AltreSpese);
        Assert.Equal(840m, azw.Costo);
        Assert.Equal(2000m, azw.Fatturato);
        Assert.Equal(2000m / 840m, azw.Rapporto!.Value, 2);
        Assert.Contains(azw.Avvisi, a => a.Contains("Compensi soci"));

        var comp = Calcola(righe, competenza: true, altri: altri).Operatori.Single(o => o.Id == 2);
        Assert.True(comp.UsaCompetenza);
        Assert.Equal(1540m, comp.Costo);   // competenza al posto della voce personale + altre spese
        Assert.Equal(840m, comp.CostoAzw);

        var parziale = Calcola(righe, competenza: true, altri: altri, annoIntero: false);
        Assert.False(parziale.Competenza);
        Assert.Equal(840m, parziale.Operatori.Single(o => o.Id == 2).Costo);
        Assert.Contains(parziale.Avvisi, a => a.Contains("anno intero"));
    }

    [Fact]
    public void Laboratorio_AreaInteraEFatturatoDelleCommesse()
    {
        var r = Calcola([
            R("04", "CHI", "", -700m),
            R("04", "LAB", "", -300m),         // materiali: area sì, persona no, non attribuito no
            R("04", "ANA", "MIRKO", 1500m),
            R("04", "ANA", "PRE", 200m),
            R("04", "ANA", "", 100m),          // senza commessa: area sì, non attribuito sì
            R("03", "AGG", "MIRKO", -60m),     // spesa con la commessa del «Fatturato laboratorio»: non sua, non attribuita
        ]);
        Assert.Equal(700m, r.Laboratorio.CostoPersone);
        Assert.Equal(1700m, r.Laboratorio.FatturatoCommesse);
        Assert.Equal(1000m, r.Laboratorio.CostoArea);
        Assert.Equal(1800m, r.Laboratorio.FatturatoArea);
        Assert.Equal(800m, r.Laboratorio.DifferenzaArea);
        Assert.DoesNotContain(r.Principali, o => o.Tipo == TipiOperatoreCosti.Laboratorio);
        var fl = r.Operatori.Single(o => o.Id == 4);
        Assert.Equal(0m, fl.Costo);
        Assert.Equal(0, fl.RigheCosto);
        Assert.Equal(60m, r.CostiNonAttribuiti.Single(x => x.Codice == "AGG").Importo);
        Assert.Single(r.RicaviNonAttribuiti);
    }

    [Fact]
    public void NonAttribuiti_SoloPersonaleRimborsiFormazioneAutomezzi()
    {
        var r = Calcola([
            R("FOR", "COM", "", -100m), R("FOR", "COM", "", -50m), R("03", "AUT", "", -80m), R("05", "RV", "XYZ", -10m),
            R("03", "LAB", "", -999m), R("03", "FED", "", -400m), R("FOR", "626", "", 300m), R("05", "626", "SCONOSC", 20m),
        ]);
        Assert.Equal(new[] { "COM", "AUT", "RV" }, r.CostiNonAttribuiti.Select(x => x.Codice).ToArray());
        Assert.Equal(150m, r.CostiNonAttribuiti.Single(x => x.Codice == "COM").Importo);
        Assert.Equal(2, r.CostiNonAttribuiti.Single(x => x.Codice == "COM").Righe);
        Assert.Equal(400m, r.Struttura.Single().Costo);
        Assert.Contains(r.RicaviNonAttribuiti, x => x.Codice == "FOR" && x.Descrizione == "senza commessa");
        Assert.Contains(r.RicaviNonAttribuiti, x => x.Descrizione.Contains("SCONOSC"));
    }

    [Fact]
    public void Avviso_CostoCheParteDopoLInizio_ENota()
    {
        var ops = new[] { O(9, "Zatterin Ludovico", TipiOperatoreCosti.Commerciale, "ZAT", "LUDO;ZATT", "Ha iniziato ad agosto 2025.") };
        var r = MotoreCostoFatturatoOperatori.Calcola(Dal, Al, true, false, ops, Voci, [], [], [],
            new Dictionary<string, DateTime> { ["ZAT"] = new(2025, 8, 1) });
        var z = r.Operatori.Single();
        Assert.Contains(z.Avvisi, a => a.Contains("08/2025"));
        Assert.Contains(z.Avvisi, a => a == "Ha iniziato ad agosto 2025.");
    }

    [Fact]
    public void Controlla_DoppioniECodiciInesistenti()
    {
        var ops = new[] { O(1, "A", TipiOperatoreCosti.Consulente, "CAR", "X1"), O(2, "B", TipiOperatoreCosti.Consulente, "CAR", "x1;Y9") };
        var avvisi = MotoreCostoFatturatoOperatori.Controlla(ops, new HashSet<string>(["CAR"], StringComparer.OrdinalIgnoreCase),
            new HashSet<string>(["X1"], StringComparer.OrdinalIgnoreCase));
        Assert.Contains(avvisi, a => a.Contains("voce CAR"));
        Assert.Contains(avvisi, a => a.Contains("commessa X1"));
        Assert.Contains(avvisi, a => a.Contains("Y9"));
    }

    [Theory]
    [InlineData(" ludo; ZATT ,ludo", "LUDO;ZATT")]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void TestoCommesse(string? dato, string? atteso) => Assert.Equal(atteso, MotoreCostoFatturatoOperatori.TestoCommesse(dato));

    [Fact]
    public void Periodo_FinoAFineMese()
    {
        var (dal, al, intero) = MotoreCostoFatturatoOperatori.Periodo(2024, 2);
        Assert.Equal(new DateTime(2024, 1, 1), dal);
        Assert.Equal(new DateTime(2024, 2, 29), al);
        Assert.False(intero);
        Assert.True(MotoreCostoFatturatoOperatori.Periodo(2025, null).AnnoIntero);
    }

    [Fact]
    public void Iniziali_SenzaDoppioni_TipiValidi()
    {
        var l = MotoreCostoFatturatoOperatori.Iniziali;
        Assert.All(l, i => Assert.True(TipiOperatoreCosti.Valido(i.Tipo)));
        var voci = l.Where(i => i.Voce is not null).Select(i => i.Voce!).ToList();
        Assert.Equal(voci.Count, voci.Distinct().Count());
        var commesse = l.SelectMany(i => MotoreCostoFatturatoOperatori.Commesse(i.Commesse)).ToList();
        Assert.Equal(commesse.Count, commesse.Distinct().Count());
        Assert.Contains(l, i => i.Nome == "Carloni Andrea" && i.Tipo == TipiOperatoreCosti.Commerciale && i.Commesse == "CARAND");
        Assert.Equal(new[] { "Migani Silvia", "Volponi Federica" }, l.Where(i => i.Tipo == TipiOperatoreCosti.Struttura).Select(i => i.Nome).Order().ToArray());
    }
}

// 21/12/2026: Rendimento commerciali, provvigioni in busta paga non contate due volte.
public class RendimentoCommercialiProvvigioniTest
{
    [Fact]
    public void ConCalcolo_ValgonoLeCalcolate_LaBustaSiToglieDalloStipendio()
    {
        var (stip, provv) = MotoreRendimentoCommerciali.SenzaDoppioni(1000m, 200m, 150m, calcoloPresente: true);
        Assert.Equal(800m, stip);
        Assert.Equal(150m, provv);
        Assert.Equal(950m, stip + provv);   // prima: 1000 + 150
    }

    [Fact]
    public void SenzaCalcolo_ValgonoQuelleInBusta_TotaleUguale()
    {
        var (stip, provv) = MotoreRendimentoCommerciali.SenzaDoppioni(1000m, 200m, 0m, calcoloPresente: false);
        Assert.Equal(800m, stip);
        Assert.Equal(200m, provv);
        Assert.Equal(1000m, stip + provv);
    }
}
