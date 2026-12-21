using LaboratorioAI.Core.Modelli;

namespace LaboratorioAI.Core.Servizi;

/// <summary>Controlli deterministici anti-errore su una taratura di bilancia.</summary>
public interface IServizioControlliBilancia
{
    RisultatoControlliTaratura Controlla(DatiBilancia dati, RisultatoBilancia risultato);
}

/// <inheritdoc cref="IServizioControlliBilancia" />
public class ServizioControlliBilancia : IServizioControlliBilancia
{
    public RisultatoControlliTaratura Controlla(DatiBilancia d, RisultatoBilancia r)
    {
        var anomalie = new List<AnomaliaTaratura>();
        var ci = System.Globalization.CultureInfo.GetCultureInfo("it-IT");
        string F(double v) => v.ToString("0.######", ci);

        if (d.UnitaFormato <= 0)
            anomalie.Add(new AnomaliaTaratura { Livello = LivelloAnomalia.Errore, Messaggio = "Unità di formato (risoluzione) non impostata." });

        if (d.Ripetibilita.Count < 5)
            anomalie.Add(new AnomaliaTaratura { Livello = LivelloAnomalia.Avviso, Messaggio = $"Ripetibilità con {d.Ripetibilita.Count} letture (previste 5)." });

        if (d.Eccentricita.Letture.Count < 4)
            anomalie.Add(new AnomaliaTaratura { Livello = LivelloAnomalia.Avviso, Messaggio = "Prova di eccentricità con meno di 4 posizioni." });

        if (!r.EccentricitaConforme)
            anomalie.Add(new AnomaliaTaratura { Livello = LivelloAnomalia.Avviso, Messaggio = $"Eccentricità non superata: {r.EsitoEccentricita.Dettaglio} (criterio: {r.EsitoEccentricita.Criterio})." });
        if (!r.RipetibilitaConforme)
            anomalie.Add(new AnomaliaTaratura { Livello = LivelloAnomalia.Avviso, Messaggio = $"Ripetibilità non superata: {r.EsitoRipetibilita.Dettaglio} (criterio: {r.EsitoRipetibilita.Criterio})." });

        anomalie.AddRange(Coerenza(d));

        // Carichi di linearità entro la portata e ordinati.
        foreach (var p in d.Linearita)
        {
            if (p.CaricoNominale > d.Portata + 1e-9)
                anomalie.Add(new AnomaliaTaratura
                {
                    Livello = LivelloAnomalia.Errore,
                    Messaggio = $"Carico {F(p.CaricoNominale)} g oltre la portata {F(d.Portata)} g."
                });
            if (p.CaricoNominale > 0 && Math.Abs(p.Lettura - p.ValoreConvenzionale) > 10 * d.UnitaFormato + 0.01 * p.CaricoNominale)
            {
                anomalie.Add(new AnomaliaTaratura
                {
                    Livello = LivelloAnomalia.Errore, Punto = F(p.CaricoNominale) + " g",
                    Messaggio = $"Errore d'indicazione {F(p.Lettura - p.ValoreConvenzionale)} g anomalo: verificare lettura/valore massa."
                });
            }
        }

        return new RisultatoControlliTaratura { Anomalie = anomalie };
    }

    /// <summary>
    /// 21/12/2026: avvisi di coerenza dei dati (non cambiano il giudizio), mostrati subito nella scheda:
    /// - divisione d incoerente con la portata (troppe o troppo poche divisioni) o con le letture
    ///   (es. B26-014..021: d = 0,0001 g rimasta dal vecchio valore predefinito, letture al grammo);
    /// - carico dell'eccentricità o della ripetibilità molto diverso dalle letture (es. B26-002: carico 2000 g, letture 1000 g);
    /// - variazione di temperatura oltre ±2 °C (IO 4-05 §5.1.1: la taratura va ripetuta).
    /// </summary>
    public static IReadOnlyList<AnomaliaTaratura> Coerenza(DatiBilancia d)
    {
        var avvisi = new List<AnomaliaTaratura>();
        var ci = System.Globalization.CultureInfo.GetCultureInfo("it-IT");
        string F(double v) => v.ToString("0.######", ci);
        void Avviso(string m) => avvisi.Add(new AnomaliaTaratura { Livello = LivelloAnomalia.Avviso, Messaggio = m });

        double uf = d.UnitaFormato;
        if (uf > 0 && d.Portata > 0)
        {
            double divisioni = d.Portata / uf;
            if (divisioni > 10_000_000)
                Avviso($"La divisione d = {F(uf)} g sembra troppo piccola per una portata di {F(d.Portata)} g ({divisioni:N0} divisioni): controlla d sul display della bilancia.");
            else if (divisioni < 100)
                Avviso($"La divisione d = {F(uf)} g sembra troppo grande per una portata di {F(d.Portata)} g (solo {divisioni:N0} divisioni): controlla d.");
        }

        var letture = d.Eccentricita.Letture
            .Concat(d.Ripetibilita)
            .Concat(d.Linearita.Where(p => p.CaricoNominale > 0).Select(p => p.Lettura))
            .Where(x => x != 0).ToList();
        if (uf > 0 && letture.Count >= 3)
        {
            int decD = CriteriBilancia.Decimali(uf);
            int decLetture = letture.Max(CriteriBilancia.Decimali);
            if (decD - decLetture >= 2)
                Avviso($"Le letture hanno al massimo {decLetture} decimali, ma d = {F(uf)} g ne ha {decD}: controlla la divisione d (forse è {F(Math.Pow(10, -decLetture))} g o più).");
            else if (decLetture > decD)
                Avviso($"Alcune letture hanno più decimali della divisione d = {F(uf)} g: controlla d o le letture.");
        }

        void Carico(string prova, double carico, IReadOnlyList<double> lett)
        {
            var valide = lett.Where(x => x != 0).ToList();
            if (carico <= 0 || valide.Count == 0) return;
            double media = valide.Average();
            if (Math.Abs(media - carico) > 0.05 * carico)
                Avviso($"{prova}: il carico indicato è {F(carico)} g ma le letture valgono circa {F(Math.Round(media, 4))} g. Controlla il carico o le letture.");
        }
        Carico("Eccentricità", d.Eccentricita.CaricoNominale, d.Eccentricita.Letture);
        Carico("Ripetibilità", d.RipetibilitaCaricoNominale, d.Ripetibilita);

        if (d.MaxVariazioneTemperatura > CriteriBilancia.VariazioneTemperaturaMassima)
            Avviso($"Variazione di temperatura {F(d.MaxVariazioneTemperatura)} °C: oltre ±{F(CriteriBilancia.VariazioneTemperaturaMassima)} °C la taratura va ripetuta (IO 4-05).");

        return avvisi;
    }
}
