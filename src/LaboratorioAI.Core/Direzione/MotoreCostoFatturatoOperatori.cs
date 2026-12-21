using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.Direzione;

// 21/12/2026 (Mirko): «Costo e fatturato per operatore» (menu Direzione). Definizione:
// docs/definizioni/definizione-costo-fatturato-operatori.md. Motore puro: nessun accesso ai dati.

/// <summary>Tipi di operatore della tabella dir.OperatoriCosti.</summary>
public static class TipiOperatoreCosti
{
    /// <summary>Dipendente o collaboratore con fatturato proprio (commessa delle righe di fattura).</summary>
    public const string Consulente = "Consulente";
    /// <summary>Socio: costo AZW = sue fatture; il compenso di competenza è in Compensi soci.</summary>
    public const string Socio = "Socio";
    /// <summary>Consulente a percentuale: costo AZW = acconti; quanto spetta è in Spettanze.</summary>
    public const string Percentuale = "Percentuale";
    /// <summary>Commerciale: fisso + provvigioni; ricavo = clienti con il suo codice venditore e commesse ArcLab di cui è riferimento.</summary>
    public const string Commerciale = "Commerciale";
    /// <summary>Laboratorio: a parte; si confronta l'area intera, non la persona.</summary>
    public const string Laboratorio = "Laboratorio";
    /// <summary>Struttura (amministrazione): solo costo.</summary>
    public const string Struttura = "Struttura";

    public static readonly IReadOnlyList<string> Tutti = [Consulente, Socio, Percentuale, Commerciale, Laboratorio, Struttura];

    public static bool Valido(string? tipo) => tipo is not null && Tutti.Contains(tipo);

    /// <summary>Tipi che stanno nell'elenco principale (con differenza e rapporto per persona).</summary>
    public static bool InElencoPrincipale(string tipo) => tipo is not (Laboratorio or Struttura);
}

/// <summary>Colonne del costo e del ricavo (anche nel dettaglio).</summary>
public static class ColonneCostoOperatore
{
    public const string Personale = "Personale";
    public const string Provvigioni = "Provvigioni";
    public const string Rimborsi = "Rimborsi";
    public const string AltreSpese = "Altre spese";
    public const string Fatturato = "Fatturato";
}

/// <summary>Una riga della contabilità analitica AZW (dir.RegistrazioniAnalitiche). Importo con segno: ricavi positivi, costi negativi.</summary>
public sealed record RigaContabileOperatore(DateTime Data, string Centro, string Voce, string Commessa, string Conto, string? Descrizione, decimal Importo);

/// <summary>Voce AZW con la classificazione (ricavo o costo, macrocategoria).</summary>
public sealed record VoceAzwOperatore(string Codice, string? Descrizione, bool Ricavo, string Macrocategoria);

/// <summary>Operatore della tabella (solo righe attive).</summary>
public sealed record OperatoreConfigurato(int Id, string Nome, string Tipo, string? Voce, IReadOnlyList<string> Commesse, string? Note);

/// <summary>Ricavo attribuito a un commerciale (fatturato dei clienti per origine, centro e voce).</summary>
public sealed record RicavoCommercialeOperatore(int IdOperatore, string Origine, string Centro, string Voce, decimal Importo, int Righe);

/// <summary>Dati che vengono da altri moduli: provvigioni maturate (solo confronto) e costo di competenza (soci, percentuale).</summary>
public sealed record AltriDatiOperatore(int IdOperatore, decimal? ProvvigioniMaturate, decimal? CostoCompetenza, string? Avviso = null);

/// <summary>Riga del dettaglio, raggruppata per colonna, voce, conto e centro.</summary>
public sealed record RigaDettaglioOperatore(string Colonna, string Voce, string? DescrizioneVoce, string Conto, string Centro, int Righe, decimal Importo);

/// <summary>Una riga «non attribuito»: costi per voce, ricavi per centro e commessa.</summary>
public sealed record RigaNonAttribuita(string Codice, string Descrizione, int Righe, decimal Importo);

public sealed record RisultatoOperatoreCosti(
    int Id, string Nome, string Tipo, string? Voce, string Commesse,
    decimal Personale, decimal Provvigioni, decimal Rimborsi, decimal AltreSpese,
    decimal? CostoCompetenza, bool UsaCompetenza, decimal Fatturato, decimal? ProvvigioniMaturate,
    int RigheCosto, int RigheRicavo, IReadOnlyList<string> Avvisi, IReadOnlyList<RigaDettaglioOperatore> Dettaglio)
{
    /// <summary>Costo come risulta in AZW.</summary>
    public decimal CostoAzw => Personale + Provvigioni + Rimborsi + AltreSpese;
    /// <summary>Costo usato nei confronti: di competenza (al posto della voce personale) se scelto e disponibile, se no quello AZW.</summary>
    public decimal Costo => UsaCompetenza && CostoCompetenza is decimal c ? c + Rimborsi + AltreSpese : CostoAzw;
    public decimal Differenza => Fatturato - Costo;
    /// <summary>Euro di fatturato per ogni euro di costo; null se il costo è zero o negativo.</summary>
    public decimal? Rapporto => Costo > 0 ? Math.Round(Fatturato / Costo, 2) : null;
}

/// <summary>Laboratorio: costo delle persone e dell'area intera (centro 04) contro il fatturato delle commesse di laboratorio e dell'area.</summary>
public sealed record BloccoLaboratorio(decimal CostoPersone, decimal CostoArea, decimal FatturatoCommesse, decimal FatturatoArea)
{
    public decimal DifferenzaArea => FatturatoArea - CostoArea;
    public decimal? RapportoArea => CostoArea > 0 ? Math.Round(FatturatoArea / CostoArea, 2) : null;
    public decimal? RapportoCommesseSuPersone => CostoPersone > 0 ? Math.Round(FatturatoCommesse / CostoPersone, 2) : null;
}

public sealed record RisultatoCostoFatturatoOperatori(
    DateTime Dal, DateTime Al, bool AnnoIntero, bool Competenza,
    IReadOnlyList<RisultatoOperatoreCosti> Operatori,
    BloccoLaboratorio Laboratorio,
    IReadOnlyList<RigaNonAttribuita> CostiNonAttribuiti,
    IReadOnlyList<RigaNonAttribuita> RicaviNonAttribuiti,
    IReadOnlyList<string> Avvisi)
{
    public IEnumerable<RisultatoOperatoreCosti> Principali => Operatori.Where(o => TipiOperatoreCosti.InElencoPrincipale(o.Tipo));
    public IEnumerable<RisultatoOperatoreCosti> PersoneLaboratorio => Operatori.Where(o => o.Tipo == TipiOperatoreCosti.Laboratorio);
    public IEnumerable<RisultatoOperatoreCosti> Struttura => Operatori.Where(o => o.Tipo == TipiOperatoreCosti.Struttura);
}

public static class MotoreCostoFatturatoOperatori
{
    /// <summary>Centro di costo AZW del laboratorio.</summary>
    public const string CentroLaboratorio = "04";
    /// <summary>Voce AZW dei rimborsi viaggio.</summary>
    public const string VoceRimborsi = "RV";
    /// <summary>Voci che non sono «Personale» ma vanno fra i costi non attribuiti se non hanno una persona (rimborsi, formazione, automezzi).</summary>
    public static readonly IReadOnlyList<string> VociNonAttribuiteExtra = [VoceRimborsi, "AGG", "AUT"];
    public const string MacrocategoriaPersonale = "Personale";

    /// <summary>Provvigioni pagate in busta paga: le righe «… premi e incentivi» (anche scritte «incentibi»).</summary>
    private static readonly Regex Incentivi = new(@"incentiv|incentib", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static bool RigaProvvigioni(string? descrizione) => descrizione is not null && Incentivi.IsMatch(descrizione);

    /// <summary>Periodo: dal 1° gennaio alla fine del mese scelto (12 = anno intero).</summary>
    public static (DateTime Dal, DateTime Al, bool AnnoIntero) Periodo(int anno, int? meseFine)
    {
        var m = Math.Clamp(meseFine ?? 12, 1, 12);
        return (new DateTime(anno, 1, 1), new DateTime(anno, m, DateTime.DaysInMonth(anno, m)), m == 12);
    }

    /// <summary>Commesse scritte nella tabella («LUDO; zatt») → codici puliti, maiuscoli, senza doppioni.</summary>
    public static List<string> Commesse(string? testo) =>
        (testo ?? "").Split([';', ',', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Select(c => c.Trim().ToUpperInvariant()).Where(c => c.Length > 0).Distinct().ToList();

    /// <summary>Testo da salvare per le commesse: codici separati da «;».</summary>
    public static string? TestoCommesse(string? testo) => Commesse(testo) is { Count: > 0 } l ? string.Join(";", l) : null;

    /// <summary>
    /// Controlli della tabella: voci e commesse usate da più persone attive, codici che non esistono in AZW.
    /// Servono come avvisi (la pagina calcola lo stesso: vince la prima persona in ordine di nome).
    /// </summary>
    public static List<string> Controlla(IReadOnlyList<OperatoreConfigurato> operatori, ISet<string> vociAzw, ISet<string> commesseAzw)
    {
        var avvisi = new List<string>();
        foreach (var g in operatori.Where(o => o.Voce is not null).GroupBy(o => o.Voce!, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            avvisi.Add($"La voce {g.Key} è assegnata a più persone ({string.Join(", ", g.Select(o => o.Nome))}): conta solo per {g.OrderBy(o => o.Nome).First().Nome}.");
        foreach (var g in operatori.SelectMany(o => o.Commesse.Select(c => (c, o))).GroupBy(x => x.c, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1))
            avvisi.Add($"La commessa {g.Key} è assegnata a più persone ({string.Join(", ", g.Select(x => x.o.Nome))}): conta solo per {g.OrderBy(x => x.o.Nome).First().o.Nome}.");
        foreach (var o in operatori)
        {
            if (o.Voce is not null && !vociAzw.Contains(o.Voce)) avvisi.Add($"{o.Nome}: la voce {o.Voce} non esiste in AZW.");
            foreach (var c in o.Commesse.Where(c => !commesseAzw.Contains(c))) avvisi.Add($"{o.Nome}: la commessa {c} non esiste in AZW.");
        }
        return avvisi;
    }

    /// <param name="righe">Righe della contabilità analitica nel periodo (già filtrate per area, se scelta).</param>
    /// <param name="primaRegistrazioneVoce">Prima data in assoluto di ogni voce di costo (per l'avviso «costo solo da …»).</param>
    /// <param name="competenza">Usare il costo di competenza (solo se il periodo è un anno intero).</param>
    public static RisultatoCostoFatturatoOperatori Calcola(
        DateTime dal, DateTime al, bool annoIntero, bool competenza,
        IReadOnlyList<OperatoreConfigurato> operatori,
        IReadOnlyList<VoceAzwOperatore> voci,
        IReadOnlyList<RigaContabileOperatore> righe,
        IReadOnlyList<RicavoCommercialeOperatore> ricaviCommerciali,
        IReadOnlyList<AltriDatiOperatore> altriDati,
        IReadOnlyDictionary<string, DateTime> primaRegistrazioneVoce,
        IEnumerable<string>? avvisiGenerali = null)
    {
        var usaCompetenza = competenza && annoIntero;
        var vociPerCodice = voci.GroupBy(v => v.Codice, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        bool Ricavo(string voce) => vociPerCodice.TryGetValue(voce, out var v) && v.Ricavo;
        string? Descr(string voce) => vociPerCodice.TryGetValue(voce, out var v) ? v.Descrizione : null;

        // Chi possiede ogni voce e ogni commessa (in caso di doppioni vince il primo per nome: lo dice un avviso).
        var ordinati = operatori.OrderBy(o => o.Nome, StringComparer.CurrentCultureIgnoreCase).ThenBy(o => o.Id).ToList();
        var perVoce = new Dictionary<string, OperatoreConfigurato>(StringComparer.OrdinalIgnoreCase);
        var perCommessa = new Dictionary<string, OperatoreConfigurato>(StringComparer.OrdinalIgnoreCase);
        foreach (var o in ordinati)
        {
            if (o.Voce is not null) perVoce.TryAdd(o.Voce, o);
            foreach (var c in o.Commesse) perCommessa.TryAdd(c, o);
        }

        var dettagli = operatori.ToDictionary(o => o.Id, _ => new List<(string Colonna, RigaContabileOperatore R, decimal Valore)>());
        var costiNonAttribuiti = new List<RigaContabileOperatore>();
        var ricaviNonAttribuiti = new List<RigaContabileOperatore>();
        decimal costoArea = 0, fatturatoArea = 0;

        foreach (var r in righe)
        {
            var commessa = (r.Commessa ?? "").Trim().ToUpperInvariant();
            if (Ricavo(r.Voce))
            {
                if (r.Centro == CentroLaboratorio) fatturatoArea += r.Importo;
                // Il ricavo dei commerciali non viene dalla commessa delle righe di fattura (lo calcola il servizio per cliente).
                if (commessa.Length > 0 && perCommessa.TryGetValue(commessa, out var oc) && oc.Tipo != TipiOperatoreCosti.Commerciale)
                    dettagli[oc.Id].Add((ColonneCostoOperatore.Fatturato, r, r.Importo));
                else ricaviNonAttribuiti.Add(r);
                continue;
            }

            var costo = -r.Importo;
            if (r.Centro == CentroLaboratorio) costoArea += costo;
            if (perVoce.TryGetValue(r.Voce, out var ov))
            {
                var colonna = ov.Tipo == TipiOperatoreCosti.Commerciale && RigaProvvigioni(r.Descrizione)
                    ? ColonneCostoOperatore.Provvigioni : ColonneCostoOperatore.Personale;
                dettagli[ov.Id].Add((colonna, r, costo));
            }
            // 21/12/2026 (Mirko): chi non ha una voce di costo (es. «Fatturato laboratorio») ha solo righe di ricavo: le spese
            // registrate con le sue commesse (es. formazione con commessa MIRKO) non sono sue e vanno fra i non attribuiti.
            else if (commessa.Length > 0 && perCommessa.TryGetValue(commessa, out var oc) && oc.Voce is not null)
                dettagli[oc.Id].Add((r.Voce.Equals(VoceRimborsi, StringComparison.OrdinalIgnoreCase) ? ColonneCostoOperatore.Rimborsi : ColonneCostoOperatore.AltreSpese, r, costo));
            else if (vociPerCodice.TryGetValue(r.Voce, out var v) && v.Macrocategoria == MacrocategoriaPersonale
                     || VociNonAttribuiteExtra.Contains(r.Voce, StringComparer.OrdinalIgnoreCase))
                costiNonAttribuiti.Add(r);
        }

        var altri = altriDati.GroupBy(a => a.IdOperatore).ToDictionary(g => g.Key, g => g.First());
        var risultati = new List<RisultatoOperatoreCosti>();
        foreach (var o in operatori)
        {
            var d = dettagli[o.Id];
            decimal Somma(string col) => d.Where(x => x.Colonna == col).Sum(x => x.Valore);
            var ricaviComm = o.Tipo == TipiOperatoreCosti.Commerciale ? ricaviCommerciali.Where(x => x.IdOperatore == o.Id).ToList() : [];
            altri.TryGetValue(o.Id, out var extra);

            var dettaglio = d.GroupBy(x => (x.Colonna, x.R.Voce, x.R.Conto, x.R.Centro))
                .Select(g => new RigaDettaglioOperatore(g.Key.Colonna, g.Key.Voce, Descr(g.Key.Voce), g.Key.Conto, g.Key.Centro, g.Count(), g.Sum(x => x.Valore)))
                .Concat(ricaviComm.GroupBy(x => (x.Origine, x.Voce, x.Centro))
                    .Select(g => new RigaDettaglioOperatore(ColonneCostoOperatore.Fatturato, g.Key.Voce, Descr(g.Key.Voce), g.Key.Origine, g.Key.Centro, g.Sum(x => x.Righe), g.Sum(x => x.Importo))))
                .OrderBy(x => OrdineColonna(x.Colonna)).ThenBy(x => x.Voce).ThenBy(x => x.Conto).ThenBy(x => x.Centro).ToList();

            var avvisi = new List<string>();
            switch (o.Tipo)
            {
                case TipiOperatoreCosti.Socio:
                    avvisi.Add("Socio: il costo AZW sono le sue fatture; il compenso di competenza è in Compensi soci.");
                    break;
                case TipiOperatoreCosti.Percentuale:
                    avvisi.Add("Consulente a percentuale: il costo AZW sono gli acconti fatturati; quanto gli spetta è in Spettanze.");
                    break;
                case TipiOperatoreCosti.Commerciale:
                    avvisi.Add("Commerciale: le provvigioni sono le righe «premi e incentivi» della busta paga (già nel costo AZW, non si sommano di nuovo).");
                    break;
            }
            if (o.Voce is not null)
            {
                if (primaRegistrazioneVoce.TryGetValue(o.Voce, out var prima) && prima > dal)
                    avvisi.Add($"Il costo della voce {o.Voce} in AZW parte da {prima:MM/yyyy}: prima è zero.");
                else if (!primaRegistrazioneVoce.ContainsKey(o.Voce))
                    avvisi.Add($"Nessuna registrazione della voce {o.Voce} in AZW.");
            }
            if (usaCompetenza && o.Tipo is TipiOperatoreCosti.Socio or TipiOperatoreCosti.Percentuale && extra?.CostoCompetenza is null)
                avvisi.Add("Costo di competenza non disponibile per quest'anno: si usa il costo AZW.");
            if (extra?.Avviso is string a) avvisi.Add(a);
            if (!string.IsNullOrWhiteSpace(o.Note)) avvisi.Add(o.Note.Trim());

            risultati.Add(new RisultatoOperatoreCosti(o.Id, o.Nome, o.Tipo, o.Voce, string.Join(";", o.Commesse),
                Somma(ColonneCostoOperatore.Personale), Somma(ColonneCostoOperatore.Provvigioni), Somma(ColonneCostoOperatore.Rimborsi), Somma(ColonneCostoOperatore.AltreSpese),
                extra?.CostoCompetenza, usaCompetenza && o.Tipo is TipiOperatoreCosti.Socio or TipiOperatoreCosti.Percentuale,
                Somma(ColonneCostoOperatore.Fatturato) + ricaviComm.Sum(x => x.Importo),
                o.Tipo == TipiOperatoreCosti.Commerciale ? extra?.ProvvigioniMaturate : null,
                d.Count(x => x.Colonna != ColonneCostoOperatore.Fatturato),
                d.Count(x => x.Colonna == ColonneCostoOperatore.Fatturato) + ricaviComm.Sum(x => x.Righe),
                avvisi, dettaglio));
        }

        var lab = risultati.Where(o => o.Tipo == TipiOperatoreCosti.Laboratorio).ToList();
        var blocco = new BloccoLaboratorio(lab.Sum(o => o.Costo), costoArea, lab.Sum(o => o.Fatturato), fatturatoArea);

        var costiNA = costiNonAttribuiti.GroupBy(r => r.Voce, StringComparer.OrdinalIgnoreCase)
            .Select(g => new RigaNonAttribuita(g.Key, Descr(g.Key) ?? g.Key, g.Count(), -g.Sum(r => r.Importo)))
            .OrderByDescending(x => x.Righe).ThenBy(x => x.Codice).ToList();
        var ricaviNA = ricaviNonAttribuiti.GroupBy(r => (r.Centro, Commessa: (r.Commessa ?? "").Trim().ToUpperInvariant()))
            .Select(g => new RigaNonAttribuita(g.Key.Centro, g.Key.Commessa.Length == 0 ? "senza commessa"
                    : perCommessa.TryGetValue(g.Key.Commessa, out var oc) && oc.Tipo == TipiOperatoreCosti.Commerciale
                        ? $"commessa {g.Key.Commessa} (commerciale: il suo ricavo si conta per cliente)" : $"commessa {g.Key.Commessa} senza persona",
                g.Count(), g.Sum(r => r.Importo)))
            .OrderBy(x => x.Codice).ThenByDescending(x => x.Righe).ToList();

        var avvisiTot = (avvisiGenerali ?? []).ToList();
        if (competenza && !annoIntero) avvisiTot.Add("Il costo di competenza si usa solo per l'anno intero: qui vale il costo AZW.");
        return new RisultatoCostoFatturatoOperatori(dal, al, annoIntero, usaCompetenza,
            risultati.OrderBy(o => Array.IndexOf(TipiOperatoreCosti.Tutti.ToArray(), o.Tipo)).ThenBy(o => o.Nome, StringComparer.CurrentCultureIgnoreCase).ToList(),
            blocco, costiNA, ricaviNA, avvisiTot);
    }

    private static int OrdineColonna(string c) => c switch
    {
        ColonneCostoOperatore.Personale => 0,
        ColonneCostoOperatore.Provvigioni => 1,
        ColonneCostoOperatore.Rimborsi => 2,
        ColonneCostoOperatore.AltreSpese => 3,
        _ => 4
    };

    // ── Corrispondenze iniziali (21/12/2026, dall'analisi delle voci e commesse AZW 2025, confermate da Mirko) ──
    public sealed record Iniziale(string Nome, string Tipo, string? Voce, string? Commesse, string? Note = null);

    public static readonly IReadOnlyList<Iniziale> Iniziali =
    [
        new("Sertori Marco", TipiOperatoreCosti.Socio, "MAR", "MARCO"),
        new("Maffei Mirko", TipiOperatoreCosti.Socio, "MIR", null),
        new("Scaramucci Stefano", TipiOperatoreCosti.Socio, "STE", "STEFAN"),
        new("Giulini Giuliana", TipiOperatoreCosti.Socio, "GIU", "GIULIA"),
        new("Vaccarini Daniele", TipiOperatoreCosti.Socio, "DAN", "DANIEL"),
        new("Bacchiani Matteo", TipiOperatoreCosti.Percentuale, "BAC", "BACCHI"),
        new("De Angelis Valerio", TipiOperatoreCosti.Percentuale, "VAL", "VALERI"),
        new("Remedia Gianluca", TipiOperatoreCosti.Percentuale, "REM", "REMEDI;GIANLU"),
        new("Carloni Andrea", TipiOperatoreCosti.Commerciale, "CAR", "CARAND"),
        new("Zatterin Ludovico", TipiOperatoreCosti.Commerciale, "ZAT", "LUDO;ZATT", "Ha iniziato ad agosto 2025."),
        new("Bertozzi Davide", TipiOperatoreCosti.Consulente, "BER", "BERTOZ"),
        new("Bonci Laura", TipiOperatoreCosti.Consulente, "BLA", "BONLA"),
        new("Ergascov Lara", TipiOperatoreCosti.Consulente, "LAR", "LARA"),
        new("Pivetta Elena", TipiOperatoreCosti.Consulente, "PIV", "PIVEZ"),
        new("Tamburini Selene", TipiOperatoreCosti.Consulente, "TAM", "TAMBUR"),
        new("Mussoni Sabrina", TipiOperatoreCosti.Consulente, "SAB", "SABRIN"),
        new("Scherpiani Lorenzo", TipiOperatoreCosti.Consulente, "SCH", "SCHERP"),
        new("Guidi Gioele", TipiOperatoreCosti.Consulente, "GUI", "GIOELE"),
        new("Prioli Chiara", TipiOperatoreCosti.Laboratorio, "CHI", "CHIARA"),
        new("Simoncelli Giulia (1995)", TipiOperatoreCosti.Laboratorio, "SIM", "SIMONC"),
        new("Simoncelli Giulia (2001)", TipiOperatoreCosti.Laboratorio, "SI2", "GSIMON"),
        new("Teodorani Angelica", TipiOperatoreCosti.Laboratorio, "TEO", null),
        new("Buscaglia Matteo", TipiOperatoreCosti.Laboratorio, "BUS", "BUSCAG"),
        new("Fatturato laboratorio", TipiOperatoreCosti.Laboratorio, null, "MIRKO;PRE;DARIA", "Commesse del laboratorio senza una persona: solo fatturato."),
        new("Volponi Federica", TipiOperatoreCosti.Struttura, "FED", null),
        new("Migani Silvia", TipiOperatoreCosti.Struttura, "SIL", null),
    ];
}
