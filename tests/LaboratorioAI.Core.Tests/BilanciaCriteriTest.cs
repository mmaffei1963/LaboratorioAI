using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.Servizi;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>
/// 21/12/2026: esito di ogni prova, giudizio complessivo (conforme solo se lo sono tutte e tre), criterio di ripetibilità
/// (scarto tipo ≤ 2 divisioni), avvisi di coerenza (divisione d, carichi, temperatura) e riga dei ripiani della mappatura.
/// </summary>
public class BilanciaCriteriTest
{
    // Dati veri della B26-014 (bilancia da 15 kg, letture al grammo) con la d che era rimasta a 0,0001 g.
    private static DatiBilancia B26014(double d) => new()
    {
        Portata = 15000, UnitaFormato = d, CoefficienteSensibilitaTermica = 2e-6, MaxIncertezzaAmmessa = 2,
        TemperaturaTaratura = 21, TemperaturaUtilizzo = 22,
        Eccentricita = new ProvaEccentricita { CaricoNominale = 5000, ValoreConvenzionale = 5000.0056, Letture = [5004, 5002, 5006, 5006, 5002] },
        Ripetibilita = [5004, 5004, 5004, 5004, 5004],
        Linearita =
        [
            new() { CaricoNominale = 0, ValoreConvenzionale = 0, Lettura = 0 },
            new() { CaricoNominale = 1000, ValoreConvenzionale = 999.9969, Lettura = 1000, IncertezzaMassa = 0.00075, MpeMassa = 0.0005 },
            new() { CaricoNominale = 2000, ValoreConvenzionale = 2000.0031, Lettura = 2002, IncertezzaMassa = 0.00145, MpeMassa = 0.001 },
            new() { CaricoNominale = 3000, ValoreConvenzionale = 3000, Lettura = 3002, IncertezzaMassa = 0.0022, MpeMassa = 0.0015 },
            new() { CaricoNominale = 5000, ValoreConvenzionale = 5000.0056, Lettura = 5004, IncertezzaMassa = 0.00365, MpeMassa = 0.0025 },
        ]
    };

    [Fact]
    public void B26014_eccentricita_non_conforme_rende_non_conforme_il_giudizio()
    {
        // Il difetto: l'incertezza era nel limite e il giudizio diceva «conforme» con l'eccentricità fuori.
        var r = new ServizioBilancia().Calcola(B26014(0.0001));
        Assert.False(r.EccentricitaConforme);
        Assert.True(r.LinearitaConforme);
        Assert.False(r.Conforme);
        Assert.Contains("15 divisioni", r.EsitoEccentricita.Criterio);
    }

    [Fact]
    public void B26014_con_d_corretta_e_conforme()
    {
        var r = new ServizioBilancia().Calcola(B26014(1));
        Assert.True(r.EccentricitaConforme);
        Assert.True(r.RipetibilitaConforme);
        Assert.True(r.LinearitaConforme);
        Assert.True(r.Conforme);
    }

    [Fact]
    public void Ripetibilita_scarto_tipo_entro_due_divisioni()
    {
        // Esempio EURAMET: s = 0,000114 g = 1,14 divisioni → conforme.
        var r = new ServizioBilancia().Calcola(SetRiferimentoBilancia.Caso());
        Assert.True(r.RipetibilitaConforme);
        Assert.True(r.Conforme);

        // Letture più disperse: s ≈ 0,00045 g > 0,0002 g → non conforme, e il giudizio complessivo pure.
        var d = SetRiferimentoBilancia.Caso() with { Ripetibilita = [100.0000, 100.0010, 100.0002, 100.0008, 100.0004] };
        var r2 = new ServizioBilancia().Calcola(d);
        Assert.False(r2.RipetibilitaConforme);
        Assert.True(r2.EccentricitaConforme);
        Assert.True(r2.LinearitaConforme);
        Assert.False(r2.Conforme);
        Assert.Contains("2 divisioni", r2.EsitoRipetibilita.Criterio);
    }

    [Fact]
    public void Prove_incomplete_non_sono_conformi()
    {
        var caso = SetRiferimentoBilancia.Caso();
        var meno = caso with
        {
            Ripetibilita = [100.0006, 100.0003, 100.0005],
            Linearita = caso.Linearita.Take(4).ToList(),
            Eccentricita = caso.Eccentricita with { Letture = [100.0006, 100.0004, 100.0005, 100.0007] }
        };
        var r = new ServizioBilancia().Calcola(meno);
        Assert.False(r.EccentricitaConforme);
        Assert.False(r.RipetibilitaConforme);
        Assert.False(r.LinearitaConforme);
        Assert.Contains("servono 5", r.EsitoRipetibilita.Dettaglio);
        Assert.False(r.Conforme);
    }

    [Fact]
    public void Eccentricita_quindici_divisioni_esatte_e_conforme()
    {
        var caso = SetRiferimentoBilancia.Caso();
        var d = caso with { Eccentricita = caso.Eccentricita with { Letture = [100.0000, 100.0015, 100.0000, 100.0000, 100.0000] } };
        Assert.True(new ServizioBilancia().Calcola(d).EccentricitaConforme);
        var d2 = caso with { Eccentricita = caso.Eccentricita with { Letture = [100.0000, 100.0016, 100.0000, 100.0000, 100.0000] } };
        Assert.False(new ServizioBilancia().Calcola(d2).EccentricitaConforme);
    }

    [Fact]
    public void Avviso_divisione_incoerente_con_portata_e_letture()
    {
        var avvisi = ServizioControlliBilancia.Coerenza(B26014(0.0001)).Select(a => a.Messaggio).ToList();
        Assert.Contains(avvisi, m => m.Contains("troppo piccola"));
        Assert.Contains(avvisi, m => m.Contains("decimali"));
        Assert.Empty(ServizioControlliBilancia.Coerenza(B26014(1)));
        // Bilancia analitica dell'esempio EURAMET: nessun avviso.
        Assert.Empty(ServizioControlliBilancia.Coerenza(SetRiferimentoBilancia.Caso()));
    }

    [Fact]
    public void Avviso_carico_diverso_dalle_letture_e_temperatura()
    {
        // B26-002: carico dell'eccentricità 2000 g, letture circa 1000 g.
        var d = B26014(1) with
        {
            Eccentricita = new ProvaEccentricita { CaricoNominale = 2000, ValoreConvenzionale = 2000.0031, Letture = [1000, 1000, 1000, 1000, 1001] },
            RipetibilitaCaricoNominale = 5000, MaxVariazioneTemperatura = 2.5
        };
        var avvisi = ServizioControlliBilancia.Coerenza(d).Select(a => a.Messaggio).ToList();
        Assert.Contains(avvisi, m => m.StartsWith("Eccentricità: il carico indicato è 2000"));
        Assert.DoesNotContain(avvisi, m => m.StartsWith("Ripetibilità:"));
        Assert.Contains(avvisi, m => m.Contains("va ripetuta"));
    }

    [Theory]
    [InlineData(0.0001, 4)]
    [InlineData(5004, 0)]
    [InlineData(100.0006, 4)]
    [InlineData(0.5, 1)]
    [InlineData(15000.0003, 4)]
    public void Decimali(double v, int attesi) => Assert.Equal(attesi, CriteriBilancia.Decimali(v));

    [Fact]
    public void Mappatura_testo_ripiani()
    {
        var tutti = new RisultatoMappatura { Ripiani = [new RipianoMappatura { Posizione = "A", Conforme = true }] };
        Assert.True(tutti.RipianiTuttiEntro);
        Assert.Equal("Tutti i ripiani entro l'intervallo ammesso.", tutti.TestoRipiani);
        var fuori = new RisultatoMappatura
        {
            Ripiani = [new RipianoMappatura { Posizione = "A", Conforme = false }, new RipianoMappatura { Posizione = "B", Conforme = true },
                       new RipianoMappatura { Posizione = "C", Conforme = false }]
        };
        Assert.Equal("Ripiani fuori intervallo: A, C.", fuori.TestoRipiani);
    }
}
