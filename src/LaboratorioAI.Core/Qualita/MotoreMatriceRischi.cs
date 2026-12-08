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

// ── Fase 2 (06/12/2026): dettaglio e probabilità proposti dai dati di ArcLab, PT e prove in doppio ─────────────────────

/// <summary>Soglie della probabilità proposta (claude/definizione-qualita-matrice-rischi.md §4).</summary>
public sealed record SoglieMatriceRischi
{
    public int FrequenzaP1 { get; init; } = 30;
    public int FrequenzaP2 { get; init; } = 10;
    public int AnalisiP2 { get; init; } = 5000;
    public int AnalisiP3 { get; init; } = 15000;
    public int AnniCircuiti { get; init; } = 4;
    public int AnniDoppi { get; init; } = 3;
    public int MinimoProveDoppio { get; init; } = 10;
    public double DoppiP2 { get; init; } = 0.05;
    public double DoppiP3 { get; init; } = 0.10;
    public int AnniContaminati { get; init; } = 3;
    public static SoglieMatriceRischi Predefinite { get; } = new();
}

/// <summary>Prove eseguite di un metodo ArcLab in un trimestre.</summary>
public sealed record ConteggioProveTrimestre(int IdMetodo, string? NomeParametro, string? RifBiblio, int Anno, int Trimestre, int N);

/// <summary>Proposta per una riga della matrice.</summary>
public sealed record PropostaVoceRischio(AspettoRischio Aspetto, string Dettaglio, int Probabilita, object Dati);

public static class CalcoliMatriceRischi
{
    private static readonly System.Globalization.CultureInfo It = System.Globalization.CultureInfo.GetCultureInfo("it-IT");
    private static string N(int n) => n.ToString("#,0", It);
    private static string Pct(double x) => x.ToString("0.#%", It);

    /// <summary>Anno di riferimento del riesame: l'anno solare della data del riesame (gennaio–marzo: l'anno prima).</summary>
    public static int AnnoRiferimento(DateTime dataRiesame) => dataRiesame.Month <= 3 ? dataRiesame.Year - 1 : dataRiesame.Year;

    /// <summary>Fine del periodo dei conteggi: 31/12 dell'anno di riferimento o la data del riesame se precede.</summary>
    public static DateTime FinePeriodo(DateTime dataRiesame)
    {
        var fineAnno = new DateTime(AnnoRiferimento(dataRiesame), 12, 31);
        return dataRiesame.Date < fineAnno ? dataRiesame.Date : fineAnno;
    }

    /// <summary>Frequenza: minimo e massimo per trimestre nell'anno di riferimento, solo trimestri conclusi (il trimestre in corso è escluso dal minimo).</summary>
    public static PropostaVoceRischio Frequenza(IEnumerable<ConteggioProveTrimestre> conteggi, DateTime dataRiesame, SoglieMatriceRischi s)
    {
        var anno = AnnoRiferimento(dataRiesame);
        var fine = FinePeriodo(dataRiesame);
        var perTrim = Enumerable.Range(1, 4).Select(q => (Q: q, N: conteggi.Where(c => c.Anno == anno && c.Trimestre == q).Sum(c => c.N),
            Concluso: new DateTime(anno, q * 3, 1).AddMonths(1).AddDays(-1) <= fine)).ToList();
        var conclusi = perTrim.Where(t => t.Concluso).ToList();
        if (conclusi.Count == 0)
            return new(AspettoRischio.FrequenzaEsecuzione, $"Nel {anno} non c'è ancora un trimestre concluso: frequenza non valutabile.", 2, new { anno, perTrim });
        var min = conclusi.OrderBy(t => t.N).First();
        var max = conclusi.OrderByDescending(t => t.N).First();
        var p = min.N >= s.FrequenzaP1 ? 1 : min.N >= s.FrequenzaP2 ? 2 : 3;
        var nota = conclusi.Count < 4 ? $" (trimestri conclusi al {fine:dd/MM/yyyy}: {conclusi.Count})" : "";
        var testo = $"Nel {anno}{nota} la minima frequenza in un trimestre è stata di {N(min.N)} determinazioni ({min.Q}° trimestre), " +
                    $"la massima di {N(max.N)} ({max.Q}° trimestre).";
        return new(AspettoRischio.FrequenzaEsecuzione, testo, p,
            new { anno, fine, trimestri = perTrim.Select(t => new { t.Q, t.N, t.Concluso }), min = min.N, max = max.N });
    }

    /// <summary>Numero di analisi nell'anno di riferimento (fino alla data del riesame).</summary>
    public static PropostaVoceRischio AnalisiAnno(IEnumerable<ConteggioProveTrimestre> conteggi, DateTime dataRiesame, SoglieMatriceRischi s)
    {
        var anno = AnnoRiferimento(dataRiesame);
        var fine = FinePeriodo(dataRiesame);
        var n = conteggi.Where(c => c.Anno == anno).Sum(c => c.N);
        var p = n > s.AnalisiP3 ? 3 : n >= s.AnalisiP2 ? 2 : 1;
        var al = fine.Month == 12 && fine.Day == 31 ? "" : $" (al {fine:dd/MM/yyyy})";
        return new(AspettoRischio.AnalisiAnno, $"Nel {anno}{al} l'analisi è stata eseguita {N(n)} volte.", p, new { anno, fine, n });
    }

    private static string Circuito(ProvaPt p) => $"{p.Data:dd/MM/yyyy}{(string.IsNullOrWhiteSpace(p.Circuito) ? "" : " " + p.Circuito!.Trim())}";

    /// <summary>Circuiti interlaboratorio (PT esterni del metodo): storico e ultimi N anni; la probabilità si basa sugli ultimi N anni.</summary>
    public static PropostaVoceRischio Circuiti(IReadOnlyList<ProvaPt> esterne, DateTime dataRiesame, SoglieMatriceRischi s)
    {
        var valide = esterne.Where(p => p.Z is not null && p.Data is not null && p.Data <= dataRiesame.Date.AddDays(1)).OrderBy(p => p.Data).ToList();
        if (valide.Count == 0)
            return new(AspettoRischio.CircuitiInterlaboratorio, "Nessun circuito interlaboratorio con z-score registrato per il metodo.", 2, new { prove = 0 });
        static int Circuiti(IEnumerable<ProvaPt> x) => x.Select(p => $"{p.Data:yyyyMMdd}|{(p.Circuito ?? "").Trim().ToUpperInvariant()}").Distinct().Count();
        var dal = dataRiesame.Date.AddYears(-s.AnniCircuiti);
        var recenti = valide.Where(p => p.Data >= dal).ToList();
        var anniStorico = valide[^1].Data!.Value.Year - valide[0].Data!.Value.Year + 1;
        var ultima = valide[^1];
        var testo = $"Storico: {N(valide.Count)} prove relative a {Circuiti(valide)} circuiti dal {valide[0].Data:yyyy} ({anniStorico} anni). ";
        int p;
        if (recenti.Count == 0)
        {
            testo += $"Negli ultimi {s.AnniCircuiti} anni nessun circuito. ";
            p = 2;
        }
        else
        {
            var warn = recenti.Where(x => MotorePt.Esito(x.Z!.Value) == EsitoPt.Warn).ToList();
            var fail = recenti.Where(x => MotorePt.Esito(x.Z!.Value) == EsitoPt.Fail).ToList();
            testo += $"Negli ultimi {s.AnniCircuiti} anni (dal {dal:dd/MM/yyyy}) {N(recenti.Count)} prove su {Circuiti(recenti)} circuiti: ";
            if (warn.Count == 0 && fail.Count == 0) testo += "nessuno z-score ≥ 2. ";
            else
            {
                var parti = new List<string>();
                if (warn.Count > 0) parti.Add($"{warn.Count} z-score tra 2 e 3 ({string.Join("; ", warn.Select(x => $"{Circuito(x)} z = {x.Z!.Value.ToString("0.##", It)}"))})");
                if (fail.Count > 0) parti.Add($"{fail.Count} z-score ≥ 3 ({string.Join("; ", fail.Select(x => $"{Circuito(x)} z = {x.Z!.Value.ToString("0.##", It)}"))})");
                testo += string.Join(", ", parti) + ". ";
            }
            p = fail.Count > 0 ? 3 : (warn.Count >= 2 || (double)warn.Count / recenti.Count > 0.10) ? 2 : 1;
        }
        testo += $"Ultimo circuito: {Circuito(ultima)}.";
        // 08/12/2026: metodi qualitativi, sensibilità e specificità sui circuiti degli ultimi N anni; sotto il 100% probabilità
        // almeno 2; «n.d.» non cambia la probabilità.
        ContiQualitativo? q = null;
        if (recenti.Count > 0 && recenti.Any(x => x.Qualitativo))
        {
            q = MotoreQualitativi.Calcola(recenti);
            testo += " " + MotoreQualitativi.TestoMatrice(q, "nei circuiti esterni del periodo");
            if (q.Bassa) p = Math.Max(p, 2);
        }
        return new(AspettoRischio.CircuitiInterlaboratorio, testo, p,
            new { prove = valide.Count, circuiti = Circuiti(valide), recenti = recenti.Count, dal, ultimo = ultima.Data,
                  qualitativo = q is null ? null : new { q.Vp, q.Fn, q.Vn, q.Fp, q.Sensibilita, q.Specificita } });
    }

    /// <summary>Prove in doppio (ripetibilità micro, chimici, MPN) negli ultimi N anni; il χ² delle diluizioni è riportato come informazione.</summary>
    public static PropostaVoceRischio Doppi(IReadOnlyList<ProvaDoppio> prove, DateTime dataRiesame, SoglieMatriceRischi s)
    {
        var dal = dataRiesame.Date.AddYears(-s.AnniDoppi);
        var nel = prove.Where(p => p.Data is DateTime d && d >= dal && d <= dataRiesame.Date.AddDays(1)).ToList();
        var rip = nel.Where(p => p.Tipo != TipoDoppio.Diluizioni && p.Esito != EsitoDoppio.NonCalcolabile).ToList();
        var dil = nel.Where(p => p.Tipo == TipoDoppio.Diluizioni && p.Esito != EsitoDoppio.NonCalcolabile).ToList();
        var fuori = rip.Count(p => p.Esito == EsitoDoppio.Fuori);
        var att = rip.Count(p => p.Esito == EsitoDoppio.Attenzione);
        string testo;
        int pr;
        if (rip.Count == 0)
        {
            testo = $"Negli ultimi {s.AnniDoppi} anni (dal {dal:dd/MM/yyyy}) nessuna prova in doppio valutabile.";
            pr = 2;
        }
        else
        {
            var quota = (double)fuori / rip.Count;
            testo = $"Su {N(rip.Count)} prove in doppio negli ultimi {s.AnniDoppi} anni (dal {dal:dd/MM/yyyy}) " +
                    (fuori == 0 ? "nessun superamento del limite di ripetibilità" : (fuori == 1 ? "1 superamento" : $"{fuori} superamenti") + $" del limite di ripetibilità ({Pct(quota)})") +
                    (att > 0 ? $", {att} {(att == 1 ? "prova" : "prove")} oltre il limite di attenzione" : "") + ".";
            pr = rip.Count < s.MinimoProveDoppio ? 2 : quota > s.DoppiP3 ? 3 : quota > s.DoppiP2 ? 2 : 1;
            if (rip.Count < s.MinimoProveDoppio) testo += $" Numero di prove inferiore a {s.MinimoProveDoppio}.";
        }
        if (dil.Count > 0)
        {
            var fd = dil.Count(p => p.Esito == EsitoDoppio.Fuori);
            testo += $" Congruità della diluizione seriale (χ²): {N(dil.Count)} prove, " + (fd == 0 ? "nessuna oltre 3,842." : $"{fd} {(fd == 1 ? "prova" : "prove")} oltre 3,842 ({Pct((double)fd / dil.Count)}).");
        }
        return new(AspettoRischio.ProveDoppio, testo, pr, new { dal, prove = rip.Count, fuori, attenzione = att, diluizioni = dil.Count });
    }

    /// <summary>
    /// Campioni artificialmente contaminati (PT interni del metodo) negli ultimi N anni. Non soddisfacente: |z| ≥ 3 oppure,
    /// senza z-score e solo nei metodi qualitativi, valore trovato diverso dall'atteso. Nei qualitativi si aggiungono sensibilità
    /// e specificità (08/12/2026): sotto il 100% probabilità almeno 2.
    /// </summary>
    public static PropostaVoceRischio Contaminati(IReadOnlyList<ProvaPt> interne, DateTime dataRiesame, SoglieMatriceRischi s)
    {
        var dal = dataRiesame.Date.AddYears(-s.AnniContaminati);
        var nel = interne.Where(p => p.Data is DateTime d && d >= dal && d <= dataRiesame.Date.AddDays(1)).ToList();
        if (nel.Count == 0)
            return new(AspettoRischio.CampioniContaminati, $"Negli ultimi {s.AnniContaminati} anni (dal {dal:dd/MM/yyyy}) nessuna prova su campioni contaminati registrata.", 2, new { dal, prove = 0 });
        // 08/12/2026: prima lo z; trovato ≠ atteso solo se lo z manca e il metodo è qualitativo.
        static bool Ko(ProvaPt p) => p.Z is double z ? MotorePt.Esito(z) == EsitoPt.Fail
            : p.Qualitativo && p.Trovato is double t && p.Atteso is double a && Math.Abs(t - a) > 1e-9;
        var ko = nel.Where(Ko).ToList();
        var testo = $"Su {N(nel.Count)} prove su campioni artificialmente contaminati negli ultimi {s.AnniContaminati} anni (dal {dal:dd/MM/yyyy}) " +
                    (ko.Count == 0 ? "nessun esito non soddisfacente." : $"{ko.Count} {(ko.Count == 1 ? "esito non soddisfacente" : "esiti non soddisfacenti")} ({string.Join("; ", ko.Select(x => $"{x.Data:dd/MM/yyyy}"))}).");
        var p = ko.Count == 0 ? 1 : ko.Count == 1 && (double)ko.Count / nel.Count <= 0.10 ? 2 : 3;
        ContiQualitativo? q = null;
        if (nel.Any(x => x.Qualitativo))
        {
            q = MotoreQualitativi.Calcola(nel);
            testo += " " + MotoreQualitativi.TestoMatrice(q, "tra i campioni contaminati del periodo");
            if (q.Bassa) p = Math.Max(p, 2);
        }
        return new(AspettoRischio.CampioniContaminati, testo, p, new { dal, prove = nel.Count, nonSoddisfacenti = ko.Count,
            qualitativo = q is null ? null : new { q.Vp, q.Fn, q.Vn, q.Fp, q.Sensibilita, q.Specificita } });
    }

    /// <summary>NC da clienti (numero inserito a mano).</summary>
    public static PropostaVoceRischio NcClienti(int nc, DateTime dataRiesame)
    {
        var anno = AnnoRiferimento(dataRiesame);
        var testo = nc == 0 ? $"Nel {anno} non sono state registrate NC da cliente per questo metodo."
            : $"Nel {anno} sono state registrate {nc} NC da cliente per questo metodo.";
        return new(AspettoRischio.NcClienti, testo, nc == 0 ? 1 : nc == 1 ? 2 : 3, new { anno, nc });
    }

    // ── Abbinamento scheda ↔ metodi ArcLab ──────────────────────────────────────────────────────────────────────────
    private static string Alnum(string? s) => new string((s ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    /// <summary>
    /// Metodi ArcLab proposti per una scheda: il riferimento normativo del metodo deve comparire nel testo della scheda; tra questi
    /// si preferiscono quelli il cui parametro coincide con il nome della scheda (senza la parte tra parentesi, es. «LIEVITI»),
    /// poi con la parte del testo prima del trattino, poi quelli il cui parametro compare nel nome o nel testo.
    /// </summary>
    public static IReadOnlyList<int> MetodiProposti(string nomeScheda, string metodoScheda, IEnumerable<(int IdMetodo, string? Parametro, string? RifBiblio)> metodi)
    {
        var testo = Alnum(metodoScheda);
        var nome = Alnum(System.Text.RegularExpressions.Regex.Replace(nomeScheda, @"\(.*?(\)|$)", ""));
        var parti = System.Text.RegularExpressions.Regex.Split(metodoScheda, @"\s+-\s*|\s*-\s+");
        var parScheda = Alnum(parti.Length > 1 ? parti[0] : metodoScheda);
        var conNorma = metodi.Where(m =>
        {
            var rif = Alnum(System.Text.RegularExpressions.Regex.Replace(m.RifBiblio ?? "", "#.*?#", ""));
            return rif.Length >= 4 && testo.Contains(rif);
        }).ToList();
        foreach (var regola in new Func<string, bool>[]
                 {
                     p => p == nome,
                     p => p == parScheda,
                     p => p.Length > 0 && (nome.Contains(p) || p.Contains(nome) && nome.Length >= 4),
                     p => p.Length > 0 && testo.Contains(p)
                 })
        {
            var trovati = conNorma.Where(m => regola(Alnum(m.Parametro))).Select(m => m.IdMetodo).ToList();
            if (trovati.Count > 0) return trovati;
        }
        return conNorma.Select(m => m.IdMetodo).ToList();
    }
}

// ── Fase 3 (06/12/2026): proposta AI della valutazione complessiva e avviso «da rivedere» ───────────────────────────

/// <summary>Una riga della scheda come entra nella richiesta all'AI.</summary>
public sealed record RigaPerValutazione(AspettoRischio Aspetto, bool Opportunita, string? Dettaglio, int Probabilita, int Gravita, string? Azioni);

public static class ValutazioneMatriceAi
{
    /// <summary>Istruzioni di sistema (fisse: in cache per le richieste in serie).</summary>
    public const string Sistema = """
        Sei il responsabile qualità di MARE.A, laboratorio di prova accreditato ACCREDIA secondo ISO/IEC 17025:2018.
        Scrivi la «Valutazione complessiva» di una scheda della matrice dei rischi legati ai metodi (Mod. Q03_A).
        Regole:
        - italiano, registro tecnico da documento di sistema qualità, un solo paragrafo di 3–7 frasi, niente titoli né elenchi;
        - usa SOLO i dati forniti: non inventare numeri, date, circuiti, azioni o procedure;
        - cita esplicitamente le righe con PxG da 3 a 4 (zona ALARP) e da 6 a 9 (zona inaccettabile), riportando gli esiti che le
          motivano (es. z-score fuori, superamenti del limite di ripetibilità, esiti non soddisfacenti) e le azioni indicate nella riga;
        - se circuiti interlaboratorio, prove in doppio o campioni contaminati riportano esiti non soddisfacenti o discutibili, NON
          scrivere che i controlli sono sempre stati positivi o simili: descrivi la situazione reale;
        - le righe trascurabili (PxG 1–2) si riassumono in una frase, senza elencarle tutte;
        - chiudi con un giudizio coerente con il PxG massimo: 1–2 rischio sotto controllo, monitoraggio triennale; 3–4 rischio al
          limite dell'accettabilità, monitoraggio annuale ed eventuali azioni di miglioramento; 6–9 rischio inaccettabile, azioni
          correttive urgenti e monitoraggio trimestrale;
        - la valutazione dell'anno precedente serve solo come modello di stile e lunghezza: i contenuti devono seguire i dati attuali.
        Rispondi solo con il testo della valutazione.
        """;

    public static string Messaggio(string metodo, string? matrice, string? reparto, IEnumerable<RigaPerValutazione> righe,
        string? decisioneAreaPt, int? areaPt, int ncClienti, string? valutazionePrecedente)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Metodo: {metodo}");
        sb.AppendLine($"Matrice: {matrice} · Reparto: {reparto}");
        sb.AppendLine();
        sb.AppendLine("Righe della matrice (aspetto | tipo | dettaglio | P | G | PxG | livello | azioni):");
        var max = 0;
        foreach (var r in righe)
        {
            var pxg = MotoreMatriceRischi.PxG(r.Probabilita, r.Gravita);
            max = Math.Max(max, pxg);
            sb.AppendLine($"- {MotoreMatriceRischi.Nome(r.Aspetto)} | {(r.Opportunita ? "opportunità" : "rischio")} | {Pulisci(r.Dettaglio)} | " +
                          $"{r.Probabilita} | {r.Gravita} | {pxg} | {MotoreMatriceRischi.NomeLivello(MotoreMatriceRischi.Livello(pxg))} | {Pulisci(r.Azioni)}");
        }
        sb.AppendLine($"PxG massimo: {max} ({MotoreMatriceRischi.NomeLivello(MotoreMatriceRischi.Livello(max))})");
        sb.AppendLine($"NC da clienti nell'anno: {ncClienti}");
        if (areaPt is not null || !string.IsNullOrWhiteSpace(decisioneAreaPt))
            sb.AppendLine($"Area di competenza PT: {areaPt} – decisione: {Pulisci(decisioneAreaPt)}");
        sb.AppendLine();
        sb.AppendLine("Valutazione dell'anno precedente (solo modello di stile):");
        sb.AppendLine(string.IsNullOrWhiteSpace(valutazionePrecedente) ? "(nessuna)" : valutazionePrecedente.Trim());
        return sb.ToString();
    }

    private static string Pulisci(string? s) => string.IsNullOrWhiteSpace(s) ? "—" : System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ").Trim();

    /// <summary>
    /// Valutazione da rivedere: è ancora identica a quella della revisione precedente ma almeno una probabilità è cambiata
    /// (o la proposta dai dati è diversa dalla P attuale).
    /// </summary>
    public static bool DaRivedere(string? valutazione, string? valutazionePrecedente,
        IEnumerable<(AspettoRischio Aspetto, int Probabilita, int? Proposta)> attuali, IReadOnlyDictionary<AspettoRischio, int> precedenti)
    {
        static string N(string? s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", @"\s+", " ").Trim();
        if (N(valutazione) != N(valutazionePrecedente)) return false;
        return attuali.Any(a => (precedenti.TryGetValue(a.Aspetto, out var p) && p != a.Probabilita) || (a.Proposta is int q && q != a.Probabilita));
    }
}
