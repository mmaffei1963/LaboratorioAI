using System.Globalization;

namespace LaboratorioAI.Core.Servizi;

/// <summary>
/// 21/12/2026: criteri di accettazione della taratura bilance, in un solo punto. Li usano il calcolo
/// (<see cref="ServizioBilancia"/>), i controlli, il rapporto e la pagina «Procedura», così non possono andare in disaccordo.
/// Fonte: IO 4-05 rev. 9 (eccentricità ≤ 15 uf, 5 posizioni, 5 pesate, 5 carichi di linearità, temperatura ±2 °C,
/// incertezza ≤ % della massa minima). La IO non ha un criterio per la ripetibilità: Mirko ha scelto
/// «scarto tipo delle letture ≤ 2 divisioni» (21/12/2026).
/// </summary>
public static class CriteriBilancia
{
    /// <summary>Eccentricità: scostamento massimo dalla posizione centrale non superiore a 15 divisioni (IO 4-05 §6.3).</summary>
    public const double DivisioniEccentricita = 15;
    /// <summary>Ripetibilità: scarto tipo delle letture non superiore a 2 divisioni (scelta del 21/12/2026).</summary>
    public const double DivisioniRipetibilita = 2;
    /// <summary>Posizioni dell'eccentricità (centro + 4), pesate di ripetibilità, punti di linearità (zero + 4 carichi).</summary>
    public const int PosizioniEccentricita = 5;
    public const int LettureRipetibilita = 5;
    public const int PuntiLinearita = 5;
    /// <summary>Variazione di temperatura ammessa durante la taratura (IO 4-05 §5.1.1): oltre, la taratura va ripetuta.</summary>
    public const double VariazioneTemperaturaMassima = 2;
    /// <summary>Percentuale predefinita del carico minimo per l'incertezza massima (strumenti interni).</summary>
    public const double PercentualePredefinita = 2;

    // Criteri scritti a parole (21/12/2026): il font del rapporto PDF non ha i simboli ≤ e →.
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private static string N(double v) => v.ToString("0.######", It);

    public static string CriterioEccentricita(double uf) =>
        $"scostamento massimo dalla posizione centrale entro {N(DivisioniEccentricita)} divisioni ({N(DivisioniEccentricita * uf)} g)";

    public static string CriterioRipetibilita(double uf) =>
        $"scarto tipo delle {LettureRipetibilita} letture entro {N(DivisioniRipetibilita)} divisioni ({N(DivisioniRipetibilita * uf)} g)";

    public static string CriterioLinearita(double percentuale, double caricoMinimo, double limite) =>
        $"incertezza estesa massima U inferiore al {N(percentuale)}% del carico minimo di linearità ({N(caricoMinimo)} g, limite {N(limite)} g)";

    /// <summary>
    /// Numero di decimali «significativi» di un valore (0,0001 → 4; 5004 → 0; 100,0006 → 4). Serve ai controlli di coerenza
    /// tra divisione d e letture. Massimo 7.
    /// </summary>
    public static int Decimali(double v)
    {
        v = Math.Abs(v);
        for (int k = 0; k <= 7; k++)
        {
            double s = v * Math.Pow(10, k);
            if (Math.Abs(s - Math.Round(s)) < 1e-9 * Math.Max(1, s)) return k;
        }
        return 7;
    }
}
