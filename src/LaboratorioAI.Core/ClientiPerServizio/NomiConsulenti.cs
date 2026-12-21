using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>
/// 19/12/2026 (Mirko): nomi da mostrare delle commesse AZW (consulenti), uguali in «Clienti per servizio» e in
/// «Ricerca documenti AZW». AZW resta in sola lettura: i nomi stanno nella tabella clienti.NomiConsulenti. Motore puro.
/// </summary>
public static class NomiConsulenti
{
    /// <summary>Testo della cella quando il servizio ha solo commesse di non consulenti (commerciali, campionatori, laboratorio).</summary>
    public const string NessunConsulente = "nessun consulente";

    private static string Chiave(string codice) => codice.Trim().ToUpperInvariant();

    /// <summary>Nomi delle commesse: quello da mostrare se compilato (riga attiva), se no quello di AZW.</summary>
    public static Dictionary<string, string?> Applica(IReadOnlyDictionary<string, string?> nomiAzw, IEnumerable<NomeConsulente> tabella)
    {
        var r = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in nomiAzw) r[Chiave(k)] = v;
        foreach (var n in tabella.Where(n => n.Attivo && !string.IsNullOrWhiteSpace(n.NomeDaMostrare)))
            r[Chiave(n.CodiceCommessaAzw)] = n.NomeDaMostrare!.Trim();
        return r;
    }

    /// <summary>Codici delle commesse segnate «non è un consulente» (righe attive).</summary>
    public static HashSet<string> NonConsulenti(IEnumerable<NomeConsulente> tabella) =>
        tabella.Where(n => n.Attivo && n.NonConsulente).Select(n => Chiave(n.CodiceCommessaAzw)).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Nome da salvare: spazi tolti, vuoto = null (vale il nome AZW), al massimo 100 caratteri.</summary>
    public static string? NomePulito(string? nome)
    {
        var n = string.Join(' ', (nome ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return n.Length == 0 ? null : n.Length > 100 ? n[..100] : n;
    }

    // ── Nomi iniziali, inseriti una sola volta alla pubblicazione (elenco dato da Mirko il 19/12/2026) ──
    public sealed record Iniziale(string Codice, string Nome, bool NonConsulente = false);

    public static readonly IReadOnlyList<Iniziale> Iniziali = new Iniziale[]
    {
        new("BACCHI", "Bacchiani Matteo"),
        new("BERTOZ", "Bertozzi Davide"),
        new("BONLA", "Bonci Laura"),
        new("DANIEL", "Vaccarini Daniele"),
        new("LARA", "Ergascov Lara"),
        new("GIANLU", "Remedia Gianluca"),
        new("REMEDI", "Remedia Gianluca"),
        new("GIULIA", "Giulini Giuliana"),
        new("MARCO", "Sertori Marco"),
        new("MIRKO", "Maffei Mirko"),
        new("PIVEZ", "Pivetta Elena"),
        new("SIMONC", "Simoncelli Giulia (1995)"),                 // 21/12/2026: AZW ha anche GSIMON (2001)
        new("STEFAN", "Scaramucci Stefano"),
        new("TAMBUR", "Tamburini Selene"),
        new("VALERI", "De Angelis Valerio"),
        new("DARIA", "CSM Chioggia"),
        new("LUDO", "Zatterin Ludovico", NonConsulente: true),     // commerciale
        new("ZATT", "Zatterin Ludovico", NonConsulente: true),     // commerciale
        new("ANDREA", "Massi Andrea", NonConsulente: true),        // 21/12/2026 (Mirko): è Massi, non Carloni; non è un consulente
        new("BUSCAG", "Buscaglia Matteo", NonConsulente: true),    // campionatore
        new("CHIARA", "Prioli Chiara", NonConsulente: true),       // laboratorio
        new("PRE", "", NonConsulente: true),                       // prelievo campioni laboratorio: resta il nome AZW
        // 21/12/2026 (Mirko, «Costo e fatturato per operatore»): commesse usate in AZW che non avevano un nome.
        new("GSIMON", "Simoncelli Giulia (2001)"),
        new("CARAND", "Carloni Andrea", NonConsulente: true),      // commerciale
        new("GIOELE", "Guidi Gioele"),
        new("SABRIN", "Mussoni Sabrina"),
        new("SCHERP", "Scherpiani Lorenzo"),
    };

    /// <summary>
    /// 21/12/2026 (Mirko): nomi iniziali sbagliati da correggere una sola volta in produzione. Si cambiano solo se la riga
    /// ha ancora il nome di prima (se qualcuno l'ha già cambiata dalla scheda «Consulenti», non si tocca).
    /// </summary>
    public sealed record Correzione(string Codice, string NomePrima, string NomeDopo);

    public static readonly IReadOnlyList<Correzione> Correzioni = new Correzione[]
    {
        new("ANDREA", "Carloni Andrea", "Massi Andrea"),
        new("SIMONC", "Simoncelli Giulia", "Simoncelli Giulia (1995)"),
    };

    /// <summary>Righe da correggere: attive, con il codice della correzione e ancora con il nome di prima.</summary>
    public static List<(NomeConsulente Riga, Correzione Correzione)> DaCorreggere(IEnumerable<NomeConsulente> tabella) =>
        tabella.Where(n => n.Attivo)
            .Select(n => (Riga: n, Correzione: Correzioni.FirstOrDefault(c => Chiave(c.Codice) == Chiave(n.CodiceCommessaAzw))))
            .Where(x => x.Correzione is not null && string.Equals((x.Riga.NomeDaMostrare ?? "").Trim(), x.Correzione.NomePrima, StringComparison.OrdinalIgnoreCase))
            .Select(x => (x.Riga, x.Correzione!)).ToList();

    /// <summary>Nomi iniziali da inserire: solo le commesse che non hanno ancora una riga (attiva o no).</summary>
    public static List<Iniziale> DaInserire(IEnumerable<string> codiciPresenti)
    {
        var presenti = codiciPresenti.Select(Chiave).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Iniziali.Where(i => !presenti.Contains(Chiave(i.Codice))).ToList();
    }
}
