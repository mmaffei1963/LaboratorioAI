using LaboratorioAI.Core.Qualita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>Metodi qualitativi: sensibilità e specificità come il report Access CQest (EL 18), 08/12/2026.</summary>
public class MotoreQualitativiTest
{
    private static int _id;
    private static ProvaPt P(double? t, double? a, double? z, bool esterno = false, DateTime? data = null, string? commenti = null) => new()
    {
        IdQm = ++_id, IdMetodo = 1, NomeParametro = "Salmonella spp. (ricerca) 1 U.C. (da 250 g)", RifBiblio = "AFNOR BRD 07/11-12/05",
        CodMetodo = "M 703", Qualitativo = true, Esterno = esterno, Trovato = t, Atteso = a, Z = z, Data = data ?? new DateTime(2025, 2, 25), Commenti = commenti
    };

    [Fact]
    public void Come_Access_Salmonella_38_30()
    {
        var prove = Enumerable.Range(0, 38).Select(_ => P(1, 1, 0)).Concat(Enumerable.Range(0, 30).Select(_ => P(0, 0, 0))).ToList();
        var c = MotoreQualitativi.Calcola(prove);
        Assert.Equal((38, 0, 30, 0), (c.Vp, c.Fn, c.Vn, c.Fp));
        Assert.Equal(100, c.Sensibilita);
        Assert.Equal(100, c.Specificita);
        Assert.False(c.Bassa);
        Assert.Equal("S 100% / Sp 100%", c.Breve);
    }

    [Fact]
    public void Falsi_negativi_e_positivi_dallo_z()
    {
        var c = MotoreQualitativi.Calcola(new[] { P(1, 1, 0), P(1, 1, 0), P(1, 1, 0), P(0, 1, -4), P(0, 0, 0), P(1, 0, 4) });
        Assert.Equal((3, 1, 1, 1), (c.Vp, c.Fn, c.Vn, c.Fp));
        Assert.Equal(75, c.Sensibilita);
        Assert.Equal(50, c.Specificita);
        Assert.True(c.SensibilitaBassa);
        Assert.True(c.SpecificitaBassa);
        Assert.Equal("75%", MotoreQualitativi.Percento(c.Sensibilita));
        Assert.Equal("97,4%", MotoreQualitativi.Percento(100.0 * 37 / 38));
    }

    [Fact]
    public void Denominatore_zero_nd()
    {
        var c = MotoreQualitativi.Calcola(new[] { P(0, 0, 0), P(0, 0, 0) });
        Assert.Null(c.Sensibilita);
        Assert.Equal(100, c.Specificita);
        Assert.False(c.Bassa);
        Assert.Equal("S n.d. / Sp 100%", c.Breve);
        Assert.True(MotoreQualitativi.Calcola(Array.Empty<ProvaPt>()).Vuoto);
    }

    [Fact]
    public void Trovato_diverso_da_atteso_con_z_zero_non_contato_ma_in_nota()
    {
        var strana = P(1, 10, 0, data: new DateTime(2015, 7, 9));
        var falsoNeg = P(0, 1, 0, data: new DateTime(2004, 9, 5), commenti: "risultato falso negativo");
        var c = MotoreQualitativi.Calcola(new[] { P(1, 1, 0), strana, falsoNeg });
        Assert.Equal((1, 0, 0, 0), (c.Vp, c.Fn, c.Vn, c.Fp));
        Assert.Equal(new[] { falsoNeg, strana }, c.Incoerenti);
    }

    [Fact]
    public void Matrice_circuiti_sensibilita_nd_spiegata_e_probabilita_invariata()
    {
        var oggi = new DateTime(2026, 12, 8);
        var esterne = new[] { P(0, 0, 0, true, new DateTime(2025, 1, 27)), P(0, 0, 0, true, new DateTime(2025, 1, 27)), P(0, 0, 0, true, new DateTime(2025, 1, 27)) };
        var v = CalcoliMatriceRischi.Circuiti(esterne, oggi, SoglieMatriceRischi.Predefinite);
        Assert.Equal(1, v.Probabilita);
        Assert.Contains("Nessun campione positivo nei circuiti esterni del periodo: sensibilità non valutabile.", v.Dettaglio);
        Assert.Contains("specificità 100%", v.Dettaglio);
    }

    [Fact]
    public void Matrice_contaminati_sensibilita_bassa_probabilita_almeno_2()
    {
        var oggi = new DateTime(2026, 12, 8);
        // Un falso negativo con z = −4: |z| ≥ 3 è già insoddisfacente; con 1 su 20 la probabilità sarebbe 2, resta almeno 2.
        var interne = Enumerable.Range(0, 19).Select(_ => P(1, 1, 0)).Append(P(0, 1, -4)).ToList();
        var v = CalcoliMatriceRischi.Contaminati(interne, oggi, SoglieMatriceRischi.Predefinite);
        Assert.True(v.Probabilita >= 2);
        Assert.Contains("sensibilità 95%", v.Dettaglio);
        Assert.Contains("probabilità almeno 2", v.Dettaglio);

        // Tutto corretto: probabilità 1, nessun negativo → specificità non valutabile spiegata.
        var ok = CalcoliMatriceRischi.Contaminati(Enumerable.Range(0, 10).Select(_ => P(1, 1, 0)).ToList(), oggi, SoglieMatriceRischi.Predefinite);
        Assert.Equal(1, ok.Probabilita);
        Assert.Contains("Nessun campione negativo tra i campioni contaminati del periodo: specificità non valutabile.", ok.Dettaglio);
    }

    [Fact]
    public void Matrice_quantitativo_senza_righe_qualitative()
    {
        var oggi = new DateTime(2026, 12, 8);
        var v = CalcoliMatriceRischi.Contaminati(new[] { P(10, 12, null) with { Qualitativo = false } }, oggi, SoglieMatriceRischi.Predefinite);
        Assert.DoesNotContain("qualitativo", v.Dettaglio);
        Assert.Contains("nessun esito non soddisfacente", v.Dettaglio);   // quantitativo senza z: non conta come non soddisfacente
    }
}
