using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.Qualita;

// Matrice dei rischi per metodo (05/12/2026, claude/definizione-qualita-matrice-rischi.md): regole del Mod. Q03_A.

/// <summary>Aspetti (righe) della matrice, come nel file Excel.</summary>
public enum AspettoRischio
{
    FrequenzaEsecuzione = 1,
    ComplessitaProva = 2,
    ComplessitaStrumentale = 3,
    CircuitiInterlaboratorio = 4,
    ProveDoppio = 5,
    CampioniContaminati = 6,
    NcClienti = 7,
    LimitiCogenti = 8,
    Patogeno = 9,
    AnalisiAnno = 10,
    Incertezza = 11
}

public enum StatoRevisioneMatrice { Bozza = 0, Approvata = 1, Annullata = 2 }

/// <summary>Livelli della legenda: 1–2 trascurabile, 3–4 ALARP, 6–9 inaccettabile.</summary>
public enum LivelloRischio { Nessuno = 0, Trascurabile = 1, Alarp = 2, Inaccettabile = 3 }

public static class MotoreMatriceRischi
{
    public static string Nome(AspettoRischio a) => a switch
    {
        AspettoRischio.FrequenzaEsecuzione => "Frequenza esecuzione prova",
        AspettoRischio.ComplessitaProva => "Complessità tecnica della prova",
        AspettoRischio.ComplessitaStrumentale => "Complessità tecnica strumentale",
        AspettoRischio.CircuitiInterlaboratorio => "Valutazione circuiti interlaboratorio",
        AspettoRischio.ProveDoppio => "Valutazione prove in doppio",
        AspettoRischio.CampioniContaminati => "Valutazione prove su campioni artificialmente contaminati",
        AspettoRischio.NcClienti => "NC da clienti",
        AspettoRischio.LimitiCogenti => "Presenza di limiti normativi cogenti per il parametro",
        AspettoRischio.Patogeno => "Il parametro ricercato è un patogeno",
        AspettoRischio.AnalisiAnno => "N analisi per anno per metodo",
        AspettoRischio.Incertezza => "Valutazione incertezza",
        _ => a.ToString()
    };

    /// <summary>Riconosce l'aspetto dal testo della colonna «Aspetto/Processo» del file Excel. Null se non è una riga di rischio.</summary>
    public static AspettoRischio? AspettoDaTesto(string? testo)
    {
        if (string.IsNullOrWhiteSpace(testo)) return null;
        var t = Regex.Replace(testo.ToUpperInvariant().Replace("'", " ").Replace("’", " "), @"\s+", " ").Trim();
        if (t.StartsWith("FREQUENZA")) return AspettoRischio.FrequenzaEsecuzione;
        if (t.Contains("COMPLESSIT") && t.Contains("STRUMENT")) return AspettoRischio.ComplessitaStrumentale;
        if (t.Contains("COMPLESSIT")) return AspettoRischio.ComplessitaProva;
        if (t.Contains("INTERLABORATORIO")) return AspettoRischio.CircuitiInterlaboratorio;
        if (t.Contains("CONTAMINATI")) return AspettoRischio.CampioniContaminati;
        if (t.Contains("DOPPIO")) return AspettoRischio.ProveDoppio;
        if (t.StartsWith("NC ")) return AspettoRischio.NcClienti;
        if (t.Contains("LIMITI NORMATIVI")) return AspettoRischio.LimitiCogenti;
        if (t.Contains("PATOGENO")) return AspettoRischio.Patogeno;
        if (t.Contains("ANALISI PER ANNO")) return AspettoRischio.AnalisiAnno;
        if (t.Contains("INCERTEZZA")) return AspettoRischio.Incertezza;
        return null;
    }

    public static int PxG(int probabilita, int gravita) => Math.Max(0, probabilita) * Math.Max(0, gravita);

    public static LivelloRischio Livello(int pxg) => pxg switch
    {
        <= 0 => LivelloRischio.Nessuno,
        <= 2 => LivelloRischio.Trascurabile,
        <= 4 => LivelloRischio.Alarp,
        _ => LivelloRischio.Inaccettabile
    };

    public static string NomeLivello(LivelloRischio l) => l switch
    {
        LivelloRischio.Trascurabile => "Trascurabile",
        LivelloRischio.Alarp => "ALARP",
        LivelloRischio.Inaccettabile => "Inaccettabile",
        _ => "—"
    };

    /// <summary>Colore di sfondo della legenda (verde, giallo, rosso).</summary>
    public static string Colore(LivelloRischio l) => l switch
    {
        LivelloRischio.Trascurabile => "#22A447",
        LivelloRischio.Alarp => "#FFE600",
        LivelloRischio.Inaccettabile => "#E02424",
        _ => "#E5E7EB"
    };

    public static string ColoreTesto(LivelloRischio l) => l is LivelloRischio.Trascurabile or LivelloRischio.Inaccettabile ? "#FFFFFF" : "#111111";

    /// <summary>Legenda del Mod. Q03_A: livello, valori, significato, azioni, priorità.</summary>
    public static readonly IReadOnlyList<(LivelloRischio Livello, string Valori, string Significato, string Azioni, string Priorita)> Legenda = new[]
    {
        (LivelloRischio.Inaccettabile, "6 – 9", "Sono considerati inaccettabili e pertanto richiedono un intervento entro l'anno.",
            "Monitoraggio trimestrale altrimenti azioni correttive urgenti. Vengono adottati, ove opportuni, indicatori di controllo nel Report Monitoraggio Processi.", "Alta"),
        (LivelloRischio.Alarp, "3 – 4", "Al limite dell'accettabilità (il più basso ragionevolmente praticabile): intervento entro l'anno e/o monitoraggio.",
            "Monitoraggio annuale ed eventuali azioni correttive o opportunità di miglioramento da valutare.", "Media"),
        (LivelloRischio.Trascurabile, "1 – 2", "Livello di attenzione: intervento ove possibile in tempi medio-lunghi.", "Monitoraggio triennale.", "Nessuna"),
    };

    public static string NomeProbabilita(int p) => p switch
    {
        0 => "Non applicabile", 1 => "Assai improbabile", 2 => "Poco probabile", 3 => "Probabile", _ => ""
    };

    public static string NomeGravita(int g) => g switch
    {
        1 => "Non influenza il business, la qualità del servizio",
        2 => "Se ripetuto e significativo potrebbe comportare un reclamo e ripercussioni sul business",
        3 => "Impatto diretto sul business e sulla qualità del servizio",
        _ => ""
    };

    public static string NomeStato(StatoRevisioneMatrice s) => s switch
    {
        StatoRevisioneMatrice.Bozza => "Bozza", StatoRevisioneMatrice.Approvata => "Approvata", _ => "Annullata"
    };
}

// Dati letti dal vecchio file Excel (import).
public sealed record VoceImportata(AspettoRischio Aspetto, int Ordine, bool Opportunita, string? Contesto, string? Descrizione,
    string? Dettaglio, int Probabilita, int Gravita, string? Azioni);

public sealed record DicituraImportata(string Testo, bool Verificata);

public sealed record SchedaImportata(string Codice, string Metodo, string? Matrice, string? Reparto, string? Settore,
    string? Riferibilita, string? Stabilita, string? RichiesteClienti, string? DisponibilitaPt, string? IdoneitaPt,
    string? Documentazione, string? Decisione, int? NumeroAreaCompetenza, string? ValutazioneComplessiva,
    List<VoceImportata> Voci, List<DicituraImportata> Diciture);

public sealed record AreaImportata(int Numero, string Procedimento, string? Metodi, string? Frequenza, string? Note);

public sealed record MatriceImportata(DateTime? DataAggiornamento, List<SchedaImportata> Schede, List<AreaImportata> Aree, List<string> Avvisi);
