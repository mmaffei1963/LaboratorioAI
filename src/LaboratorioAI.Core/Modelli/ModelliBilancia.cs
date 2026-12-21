namespace LaboratorioAI.Core.Modelli;

/// <summary>Prova di eccentricità: letture nelle posizioni con un carico centrale.</summary>
public record ProvaEccentricita
{
    public double CaricoNominale { get; init; }
    /// <summary>Valore convenzionale del carico usato per la prova.</summary>
    public double ValoreConvenzionale { get; init; }
    public IReadOnlyList<double> Letture { get; init; } = new List<double>();
}

/// <summary>Punto della prova di linearità/errore d'indicazione.</summary>
public record PuntoLinearita
{
    public double CaricoNominale { get; init; }
    /// <summary>Valore convenzionale del carico (dalla pesiera/combinazione).</summary>
    public double ValoreConvenzionale { get; init; }
    /// <summary>Lettura della bilancia.</summary>
    public double Lettura { get; init; }
    /// <summary>Incertezza tipo sul valore di massa u(mc) [g].</summary>
    public double IncertezzaMassa { get; init; }
    /// <summary>Errore massimo ammesso mpe della massa [g].</summary>
    public double MpeMassa { get; init; }
}

/// <summary>Dati per la taratura di una bilancia (Modulo 45, EURAMET cg-18).</summary>
public record DatiBilancia
{
    public double Portata { get; init; }
    /// <summary>Unità di formato / risoluzione (g).</summary>
    public double UnitaFormato { get; init; }
    public double CoefficienteSensibilitaTermica { get; init; }
    /// <summary>
    /// Massima incertezza estesa ammessa, in % del carico minimo della prova di linearità (16/11/2026; prima era
    /// confrontata come grammi). Strumenti interni: 2%; bilance dei clienti: 2-5% secondo l'autocontrollo, senza dati 3%.
    /// </summary>
    public double MaxIncertezzaAmmessa { get; init; } = 2;

    public double TemperaturaTaratura { get; init; }
    public double TemperaturaUtilizzo { get; init; }

    public required ProvaEccentricita Eccentricita { get; init; }
    public IReadOnlyList<double> Ripetibilita { get; init; } = new List<double>();
    /// <summary>21/12/2026: massa impiegata nella ripetibilità (nominale e valore convenzionale, g; 0 = non indicata).</summary>
    public double RipetibilitaCaricoNominale { get; init; }
    public double RipetibilitaValoreConvenzionale { get; init; }
    /// <summary>21/12/2026: variazione di temperatura durante la taratura (°C), per l'avviso oltre ±2 °C.</summary>
    public double MaxVariazioneTemperatura { get; init; }
    public required IReadOnlyList<PuntoLinearita> Linearita { get; init; }
}

/// <summary>21/12/2026: esito di una singola prova (eccentricità, ripetibilità, linearità) con il criterio usato.</summary>
public record EsitoProvaBilancia
{
    public bool Conforme { get; init; }
    /// <summary>Criterio di accettazione, in parole (es. «scarto tipo delle 5 letture ≤ 2 divisioni (0,0002 g)»).</summary>
    public string Criterio { get; init; } = "";
    /// <summary>Valore trovato o motivo (es. «scostamento 0,0002 g» oppure «servono 5 letture: ne hai 3»).</summary>
    public string Dettaglio { get; init; } = "";
}

/// <summary>Esito di un punto del budget d'incertezza (per carico).</summary>
public record RisultatoPuntoBilancia
{
    public double CaricoNominale { get; init; }
    public double ValoreConvenzionale { get; init; }
    public double Lettura { get; init; }
    public double Errore { get; init; }
    public double IncertezzaTipoErrore { get; init; }   // u(E)
    public double FattoreCopertura { get; init; }        // k
    public double IncertezzaEstesa { get; init; }        // U(E)
    public double IncertezzaEstesaUso { get; init; }     // U d'uso
    public double GradiLibertaEffettivi { get; init; }
}

/// <summary>Esito completo della taratura di una bilancia.</summary>
public record RisultatoBilancia
{
    // Eccentricità
    public double EccentricitaScostamentoMax { get; init; }
    public double EccentricitaMedia { get; init; }
    public bool EccentricitaConforme { get; init; }

    // Ripetibilità
    public double RipetibilitaScartoTipo { get; init; }   // urep
    public double RipetibilitaComposta { get; init; }     // uripComb

    public IReadOnlyList<RisultatoPuntoBilancia> Punti { get; init; } = new List<RisultatoPuntoBilancia>();

    public double IncertezzaEstesaMax { get; init; }
    public double IncertezzaEstesaUsoMax { get; init; }
    /// <summary>16/11/2026: carico nominale minimo (diverso da zero) della prova di linearità (g).</summary>
    public double CaricoMinimoLinearita { get; init; }
    /// <summary>16/11/2026: percentuale ammessa usata per il giudizio.</summary>
    public double PercentualeAmmessa { get; init; }
    /// <summary>16/11/2026: incertezza massima ammessa in grammi = % × carico minimo della linearità.</summary>
    public double LimiteIncertezza { get; init; }
    /// <summary>21/12/2026: ripetibilità entro il criterio (scarto tipo ≤ 2 divisioni, 5 letture).</summary>
    public bool RipetibilitaConforme { get; init; }
    /// <summary>21/12/2026: linearità entro il criterio (U massima &lt; % del carico minimo, almeno 5 punti).</summary>
    public bool LinearitaConforme { get; init; }

    public EsitoProvaBilancia EsitoEccentricita { get; init; } = new();
    public EsitoProvaBilancia EsitoRipetibilita { get; init; } = new();
    public EsitoProvaBilancia EsitoLinearita { get; init; } = new();

    /// <summary>
    /// Giudizio complessivo. 21/12/2026: conforme SOLO se tutte e tre le prove sono conformi (prima contava solo
    /// l'incertezza: una taratura con eccentricità non conforme risultava «conforme», es. B26-014).
    /// </summary>
    public bool Conforme { get; init; }
}
