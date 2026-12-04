namespace LaboratorioAI.Core.Modelli;

// Sezione «Qualità» – strumenti (04/12/2026). Definizione: claude/definizione-qualita-strumenti.md.
// Tutti i dati vengono da ArcLab in SOLA LETTURA.

/// <summary>Attività di ArcLab che riguardano gli strumenti (piani di intervento).</summary>
public static class AttivitaStrumenti
{
    public const int Manutenzione = 6;
    public const int ControlloFunzionamento = 7;
    public const int Pulizia = 24;
    public const int TaraturaPrimaria = 25;
    public const int TaraturaOrdinaria = 26;

    public static readonly int[] Tutte = { Manutenzione, ControlloFunzionamento, Pulizia, TaraturaPrimaria, TaraturaOrdinaria };

    public static bool EUnaTaratura(int? idAttivita) => idAttivita is TaraturaPrimaria or TaraturaOrdinaria;
}

/// <summary>Stato di un piano o di uno strumento rispetto alle scadenze (dal peggiore al migliore, per ordinare).</summary>
public enum StatoScadenza
{
    Scaduto = 0,
    MaiEseguito = 1,
    InScadenza = 2,
    InRegola = 3,
    SenzaScadenza = 4,   // piano a ore, a campioni o variabile: nessuna data calcolabile
    SenzaPiano = 5
}

/// <summary>Riga dell'elenco strumenti (un'apparecchiatura di ArcLab).</summary>
public record StrumentoElenco
{
    public int IdApparecchio { get; init; }
    public int? IdStrumento { get; init; }
    public string Nome { get; init; } = "";
    public string? CodiceStrumento { get; init; }
    public string? Denominazione { get; init; }
    public string? Modello { get; init; }
    public string? Seriale { get; init; }
    public string? Costruttore { get; init; }
    public string? Fornitore { get; init; }
    public string? Collocazione { get; init; }
    public DateTime? DataEsercizio { get; init; }
    public DateTime? DataRicevimento { get; init; }
    public DateTime? DataCollaudo { get; init; }
    /// <summary>Numero delle istruzioni (Strumenti.narchivio, «N. Istruzioni» nell'elenco di Access).</summary>
    public int? NumeroIstruzioni { get; init; }
    public bool NonInUso { get; init; }
    public GruppoStrumento Gruppo { get; init; }
    public int PianiAttivi { get; init; }
    /// <summary>Piani attivi (per gli elenchi stampabili); con le decodifiche solo se chieste.</summary>
    public IReadOnlyList<PianoStrumento> Piani { get; init; } = Array.Empty<PianoStrumento>();
    public StatoScadenza Stato { get; init; }
    /// <summary>Prima scadenza tra i piani attivi a giorni (anche passata).</summary>
    public DateTime? ProssimaScadenza { get; init; }
    public string? PianoProssimaScadenza { get; init; }
    /// <summary>Ultima taratura (attività 25/26) eseguita.</summary>
    public DateTime? UltimaTaratura { get; init; }
}

/// <summary>Piano di intervento attivo o non attivo di un'apparecchiatura.</summary>
public record PianoStrumento
{
    public int IdPianoInt { get; init; }
    public int IdApparecchio { get; init; }
    public string? CodPiano { get; init; }
    public string? NomePiano { get; init; }
    public int? IdAttivita { get; init; }
    public string? Attivita { get; init; }
    public double? LimiteInferiore { get; init; }
    public double? LimiteSuperiore { get; init; }
    public double? ValoreTeorico { get; init; }
    public double? ValoreImpostato { get; init; }
    public string? Unita { get; init; }
    public double? IncertezzaMaxAmmessa { get; init; }
    public double? Uf { get; init; }
    public int? FreqGiorni { get; init; }
    public int? FreqOre { get; init; }
    public int? FreqCampioni { get; init; }
    public string? FreqVaria { get; init; }
    public string? AzioneCorrettiva { get; init; }
    public string? ParteInteressata { get; init; }
    public string? Procedura { get; init; }
    public string? ProceduraRevisione { get; init; }
    public string? ProceduraLink { get; init; }
    public string? Responsabili { get; init; }
    public bool Attivo { get; init; }
    public DateTime? UltimaEsecuzione { get; init; }
    public int NumeroInterventi { get; init; }

    public DateTime? Scadenza => FreqGiorni is int g && g > 0 && UltimaEsecuzione is DateTime u ? u.Date.AddDays(g) : null;

    public string Frequenza => FreqGiorni is int g && g > 0 ? FormatoFrequenza.Giorni(g)
        : FreqOre is int o && o > 0 ? $"ogni {o} ore di uso"
        : FreqCampioni is int c && c > 0 ? $"ogni {c} campioni"
        : !string.IsNullOrWhiteSpace(FreqVaria) ? FreqVaria!.Trim()
        : "—";
}

/// <summary>Intervento eseguito (scheda di intervento di ArcLab).</summary>
public record InterventoStrumento
{
    public int IdSchedaInt { get; init; }
    public int IdPianoInt { get; init; }
    public string? NomePiano { get; init; }
    public string? Attivita { get; init; }
    public DateTime? Data { get; init; }
    public string? Operatore { get; init; }
    public double? ValoreMisurato { get; init; }
    public bool? Conforme { get; init; }
    public double? FattoreCorrezione { get; init; }
    public DateTime? DataRientro { get; init; }
    public string? Note { get; init; }
    public string? Link { get; init; }
}

/// <summary>Metodo o procedura di prova che usa lo strumento (ProcMetodoAppar).</summary>
public record MetodoStrumento
{
    public int IdMetodoProcedura { get; init; }
    public string? Sigla { get; init; }
    public string? Metodo { get; init; }
    public string? CodiceRevisione { get; init; }
    public DateTime? DataRevisione { get; init; }
    public bool? Attivo { get; init; }
}

/// <summary>Apparecchiatura collegata (campo Associato «… Cod: n» in un verso o nell'altro).</summary>
public record CollegamentoStrumento(int IdApparecchio, string Nome, string? Seriale, bool NonInUso, string Verso);

/// <summary>Dati anagrafici completi di un'apparecchiatura.</summary>
public record AnagraficaStrumento
{
    public int IdApparecchio { get; init; }
    public int? IdStrumento { get; init; }
    public string Nome { get; init; } = "";
    public string? CodiceStrumento { get; init; }
    public string? Denominazione { get; init; }
    public string? Modello { get; init; }
    public string? Seriale { get; init; }
    public string? Costruttore { get; init; }
    public string? Fornitore { get; init; }
    public string? Assistenza { get; init; }
    public string? Collocazione { get; init; }
    public string? StatoAcquisto { get; init; }
    public DateTime? DataRicevimento { get; init; }
    public DateTime? DataCollaudo { get; init; }
    public DateTime? DataEsercizio { get; init; }
    public bool NonInUso { get; init; }
    public string? IstruzioniUso { get; init; }
    public string? Utilizzo { get; init; }
    public int? NumeroArchivio { get; init; }
    public string? Associato1 { get; init; }
    public string? Associato2 { get; init; }
}

/// <summary>Scheda strumento: tutto quello che ArcLab sa di un'apparecchiatura. Le sezioni non lette restano vuote
/// e il motivo va in <see cref="Avvisi"/> (una sezione che non si legge non blocca la scheda).</summary>
public record SchedaStrumento
{
    public AnagraficaStrumento Anagrafica { get; init; } = new();
    public GruppoStrumento Gruppo { get; init; }
    public IReadOnlyList<PianoStrumento> Piani { get; init; } = Array.Empty<PianoStrumento>();
    public IReadOnlyList<InterventoStrumento> Interventi { get; init; } = Array.Empty<InterventoStrumento>();
    public IReadOnlyList<MetodoStrumento> Metodi { get; init; } = Array.Empty<MetodoStrumento>();
    public IReadOnlyList<CollegamentoStrumento> Collegamenti { get; init; } = Array.Empty<CollegamentoStrumento>();
    public IReadOnlyList<string> Avvisi { get; init; } = Array.Empty<string>();
}

public static class FormatoFrequenza
{
    public static string Giorni(int g) => g switch
    {
        1 => "ogni giorno",
        7 => "ogni settimana",
        14 => "ogni 2 settimane",
        30 or 31 => "ogni mese",
        60 or 61 => "ogni 2 mesi",
        90 or 91 or 92 => "ogni 3 mesi",
        180 or 182 or 183 => "ogni 6 mesi",
        365 or 366 => "ogni anno",
        730 => "ogni 2 anni",
        1080 or 1095 => "ogni 3 anni",
        _ => $"ogni {g} giorni"
    };
}

/// <summary>Regole pure per lo stato delle scadenze (nessun accesso ai dati).</summary>
public static class MotoreScadenzeStrumenti
{
    public const int GiorniPreavviso = 30;

    public static StatoScadenza StatoPiano(PianoStrumento p, DateTime oggi, int preavviso = GiorniPreavviso)
    {
        if (p.FreqGiorni is not int g || g <= 0) return StatoScadenza.SenzaScadenza;
        if (p.UltimaEsecuzione is null) return StatoScadenza.MaiEseguito;
        var s = p.Scadenza!.Value;
        if (s < oggi.Date) return StatoScadenza.Scaduto;
        if (s <= oggi.Date.AddDays(preavviso)) return StatoScadenza.InScadenza;
        return StatoScadenza.InRegola;
    }

    /// <summary>Stato di uno strumento: il peggiore tra i suoi piani attivi; senza piani attivi «senza piano».</summary>
    public static StatoScadenza StatoStrumento(IEnumerable<PianoStrumento> piani, DateTime oggi, int preavviso = GiorniPreavviso)
    {
        var attivi = piani.Where(p => p.Attivo).ToList();
        if (attivi.Count == 0) return StatoScadenza.SenzaPiano;
        return attivi.Select(p => StatoPiano(p, oggi, preavviso)).Min();
    }

    public static string Etichetta(StatoScadenza s) => s switch
    {
        StatoScadenza.Scaduto => "Scaduto",
        StatoScadenza.MaiEseguito => "Mai eseguito",
        StatoScadenza.InScadenza => "In scadenza",
        StatoScadenza.InRegola => "In regola",
        StatoScadenza.SenzaScadenza => "Senza scadenza a data",
        _ => "Senza piano"
    };

    /// <summary>Classe CSS del bollino di stato.</summary>
    public static string Classe(StatoScadenza s) => s switch
    {
        StatoScadenza.Scaduto or StatoScadenza.MaiEseguito => "stato-rosso",
        StatoScadenza.InScadenza => "stato-giallo",
        StatoScadenza.InRegola => "stato-verde",
        _ => "stato-grigio"
    };

    /// <summary>Codice dell'apparecchiatura collegata in un campo Associato di ArcLab («… Cod: 153»), o null.</summary>
    public static int? CodiceAssociato(string? associato)
    {
        if (string.IsNullOrWhiteSpace(associato)) return null;
        var i = associato.IndexOf("Cod:", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        var cifre = new string(associato[(i + 4)..].TrimStart().TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(cifre, out var n) ? n : null;
    }
}
