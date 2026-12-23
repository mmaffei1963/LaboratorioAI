namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>Stato del ciclo annuale ArcLab (tabella Prestazioni).</summary>
public enum StatoCiclo
{
    /// <summary>Aperto, data prevista non più vecchia di 12 mesi.</summary>
    DaFare,
    /// <summary>Chiuso in ArcLab (data fine), fattura non ancora fatta.</summary>
    ChiusoDaFatturare,
    /// <summary>Data fattura presente.</summary>
    Fatturato,
    /// <summary>Aperto ma con la data prevista di più di 12 mesi fa: probabilmente va chiuso o sistemato in ArcLab.</summary>
    DaVerificare
}

/// <summary>Tipo di attività del programma.</summary>
public enum TipoAttivita : byte { Sopralluogo = 1, RiunionePeriodica = 2, ProvaEvacuazione = 3, Altro = 9 }

/// <summary>Stato di un'attività del programma.</summary>
public enum StatoAttivita : byte { DaFare = 0, Svolta = 1, Annullata = 2 }

/// <summary>Cosa prevede il contratto del cliente per un servizio (scritto dal consulente).</summary>
public sealed record ImpostazioniServizio(int Sopralluoghi, bool Riunione, bool ProvaEvacuazione);

/// <summary>Attività già presente (solo quello che serve per decidere cosa manca).</summary>
public sealed record AttivitaEsistente(TipoAttivita Tipo, StatoAttivita Stato, int? Mese = null, string? Descrizione = null, int? IdInsediamento = null);

/// <summary>Attività da creare.</summary>
public sealed record AttivitaNuova(TipoAttivita Tipo, int? Mese, string? Descrizione = null, int? IdInsediamento = null);

/// <summary>
/// 22/12/2026 — «Programma attività» di «Clienti per servizio» (richiesta di Lara Ergascov con Laura Bonci, approvata da Mirko;
/// docs/definizioni/definizione-clienti-per-servizio.md §11). Motore puro.
/// <list type="bullet">
/// <item>Data prevista del ciclo ArcLab = inizio + durata della commessa (365 se manca), come lo scadenzario Access.</item>
/// <item>Stato del ciclo da ArcLab: da fare, chiuso da fatturare, fatturato; aperto da più di 12 mesi = «da verificare in ArcLab» (non in rosso).</item>
/// <item>«Crea il programma dell'anno»: solo le attività che mancano; sopralluoghi = numero scritto a mano (DurataPres non si usa: sono i tamponi compresi, 23/12/2026);
/// riunione periodica e prova di evacuazione solo se comprese nel contratto.</item>
/// <item>In rosso = attività «da fare» con il mese passato.</item>
/// </list>
/// </summary>
public static class ProgrammaAttivita
{
    public const int GiorniDurataPredefinita = 365;
    public const int MesiDaVerificare = 12;
    public const int MassimoSopralluoghi = 12;

    public static DateTime DataPrevista(DateTime inizio, int? durataGiorni) =>
        inizio.Date.AddDays(durataGiorni is > 0 ? durataGiorni.Value : GiorniDurataPredefinita);

    public static StatoCiclo Stato(DateTime? dataFine, DateTime? dataFattura, DateTime dataPrevista, DateTime oggi) =>
        dataFattura is not null ? StatoCiclo.Fatturato
        : dataFine is not null ? StatoCiclo.ChiusoDaFatturare
        : dataPrevista.Date < oggi.Date.AddMonths(-MesiDaVerificare) ? StatoCiclo.DaVerificare
        : StatoCiclo.DaFare;

    public static string Nome(StatoCiclo s) => s switch
    {
        StatoCiclo.DaFare => "da fare",
        StatoCiclo.ChiusoDaFatturare => "chiuso, da fatturare",
        StatoCiclo.Fatturato => "fatturato",
        _ => "da verificare in ArcLab"
    };

    public static string Nome(TipoAttivita t) => t switch
    {
        TipoAttivita.Sopralluogo => "Sopralluogo",
        TipoAttivita.RiunionePeriodica => "Riunione periodica",
        TipoAttivita.ProvaEvacuazione => "Prova di evacuazione",
        _ => "Altro"
    };

    public static string Nome(StatoAttivita s) => s switch
    {
        StatoAttivita.DaFare => "da fare",
        StatoAttivita.Svolta => "svolta",
        _ => "annullata"
    };

    /// <summary>Il ciclo ArcLab da fare è in ritardo: il mese della data prevista è passato (ma non è «da verificare»).</summary>
    public static bool CicloInRitardo(StatoCiclo stato, DateTime dataPrevista, DateTime oggi) =>
        stato == StatoCiclo.DaFare && new DateTime(dataPrevista.Year, dataPrevista.Month, 1).AddMonths(1) <= oggi.Date;

    /// <summary>In rosso: attività da fare con il mese passato (senza mese: con l'anno passato).</summary>
    public static bool InRitardo(int anno, int? mese, StatoAttivita stato, DateTime oggi)
    {
        if (stato != StatoAttivita.DaFare) return false;
        var fine = mese is >= 1 and <= 12 ? new DateTime(anno, mese.Value, 1).AddMonths(1) : new DateTime(anno + 1, 1, 1);
        return fine <= oggi.Date;
    }

    /// <summary>Mesi di N sopralluoghi distribuiti nell'anno a partire dal mese base (es. 2 da marzo = marzo e settembre).
    /// Senza mese base: nessun mese.</summary>
    public static IReadOnlyList<int?> MesiSopralluoghi(int n, int? meseBase)
    {
        if (n <= 0) return Array.Empty<int?>();
        if (meseBase is not (>= 1 and <= 12)) return Enumerable.Repeat<int?>(null, n).ToList();
        return Enumerable.Range(0, n).Select(i => (int?)((meseBase.Value - 1 + i * 12 / n) % 12 + 1)).ToList();
    }

    /// <summary>
    /// «Crea il programma dell'anno»: le attività che mancano rispetto al contratto. Un'attività annullata conta come presente
    /// (è una scelta del consulente: rilanciando il comando non torna).
    /// </summary>
    public static List<AttivitaNuova> DaCreare(ImpostazioniServizio imp, IEnumerable<AttivitaEsistente> esistenti, int? meseBase)
    {
        var conta = esistenti.GroupBy(e => e.Tipo).ToDictionary(g => g.Key, g => g.Count());
        int Quante(TipoAttivita t) => conta.GetValueOrDefault(t);
        var nuove = new List<AttivitaNuova>();
        var n = Math.Clamp(imp.Sopralluoghi, 0, MassimoSopralluoghi);
        var mesi = MesiSopralluoghi(n, meseBase);
        for (var i = Quante(TipoAttivita.Sopralluogo); i < n; i++) nuove.Add(new AttivitaNuova(TipoAttivita.Sopralluogo, mesi[i]));
        if (imp.Riunione && Quante(TipoAttivita.RiunionePeriodica) == 0) nuove.Add(new AttivitaNuova(TipoAttivita.RiunionePeriodica, meseBase));
        if (imp.ProvaEvacuazione && Quante(TipoAttivita.ProvaEvacuazione) == 0) nuove.Add(new AttivitaNuova(TipoAttivita.ProvaEvacuazione, meseBase));
        return nuove;
    }

    /// <summary>
    /// «Copia il programma dell'anno precedente»: le attività non annullate dell'anno prima diventano «da fare» nell'anno scelto,
    /// con lo stesso mese; per ogni tipo solo quelle che mancano (se nell'anno scelto ce ne sono già, quelle restano).
    /// </summary>
    public static List<AttivitaNuova> DaCopiare(IEnumerable<AttivitaEsistente> annoPrima, IEnumerable<AttivitaEsistente> annoScelto)
    {
        var presenti = annoScelto.GroupBy(e => e.Tipo).ToDictionary(g => g.Key, g => g.Count());
        var nuove = new List<AttivitaNuova>();
        foreach (var g in annoPrima.Where(a => a.Stato != StatoAttivita.Annullata).GroupBy(a => a.Tipo))
            nuove.AddRange(g.OrderBy(a => a.Mese ?? 13).Skip(presenti.GetValueOrDefault(g.Key))
                .Select(a => new AttivitaNuova(a.Tipo, a.Mese, a.Descrizione, a.IdInsediamento)));
        return nuove;
    }

    /// <summary>Ruoli dei contatti scritti in LaboratorioAI.</summary>
    public static readonly IReadOnlyList<string> Ruoli = new[]
    {
        "Datore di lavoro", "RLS", "Referente", "ASPP", "Preposto", "Addetto emergenze", "Medico competente", "Altro"
    };
}
