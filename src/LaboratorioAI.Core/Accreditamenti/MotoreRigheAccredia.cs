using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.Accreditamenti;

/// <summary>Una riga dell'elenco prove ACCREDIA trovata dalla ricerca, con quanto somiglia al testo cercato (0-1).</summary>
public sealed record RigaAccrediaTrovata(string Riga, double Punteggio);

/// <summary>
/// Righe dell'elenco prove ACCREDIA di un laboratorio (testo estratto dal PDF della revisione confermata).
/// Spostato qui il 09/12/2026 dalla Verifica metodi (ServizioVerificaMetodiEsterni), che lo usa ancora per il suggerimento,
/// per riusarlo nei metodi nuovi di Proposta controlli (definizione-proposta-controlli-preventivi.md §2).
/// Il confronto è solo un aiuto a trovare la riga: chi propone la sceglie guardandola, non decide il programma.
/// </summary>
public static class MotoreRigheAccredia
{
    /// <summary>Righe ripulite (spazi collassati, righe vuote scartate), con il testo originale.</summary>
    public static string[]? Normalizza(string? testo)
    {
        if (string.IsNullOrWhiteSpace(testo)) return null;
        var righe = testo.Split('\n')
            .Select(r => Regex.Replace(r.Trim(), @"\s+", " "))
            .Where(r => r.Length > 0)
            .ToArray();
        return righe.Length > 0 ? righe : null;
    }

    /// <summary>«Parole» in maiuscolo (lettere/cifre, almeno 2 caratteri), senza doppioni.</summary>
    public static List<string> Token(string? testo) =>
        string.IsNullOrWhiteSpace(testo) ? new List<string>()
        : Regex.Matches(testo.ToUpperInvariant(), "[A-Z0-9]+")
            .Select(m => m.Value)
            .Where(t => t.Length >= 2)
            .Distinct()
            .ToList();

    /// <summary>
    /// Punteggio di una riga: quota delle parole del riferimento normativo presenti nella riga; se c'è il parametro e
    /// almeno una parola della norma, 75% norma e 25% parametro (parole del parametro di almeno 3 caratteri).
    /// </summary>
    public static double Punteggio(string riga, IReadOnlyList<string> tokenNorma, IReadOnlyList<string> tokenParametro)
    {
        if (tokenNorma.Count == 0) return 0;
        var r = riga.ToUpperInvariant();
        var trovati = tokenNorma.Count(t => r.Contains(t, StringComparison.Ordinal));
        var punteggio = (double)trovati / tokenNorma.Count;
        if (tokenParametro.Count > 0 && trovati > 0)
        {
            var trovatiPar = tokenParametro.Count(t => r.Contains(t, StringComparison.Ordinal));
            punteggio = 0.75 * punteggio + 0.25 * trovatiPar / tokenParametro.Count;
        }
        return punteggio;
    }

    /// <summary>La riga più simile (suggerimento della Verifica metodi), o null se nessuna parola della norma compare.</summary>
    public static (string? Riga, double? Punteggio) Migliore(string? norma, string? parametro, string[]? righe)
    {
        if (string.IsNullOrWhiteSpace(norma) || righe is null) return (null, null);
        var tn = Token(norma);
        if (tn.Count == 0) return (null, null);
        var tp = Token(parametro).Where(t => t.Length >= 3).ToList();
        string? migliore = null;
        var max = 0.0;
        foreach (var riga in righe)
        {
            var p = Punteggio(riga, tn, tp);
            if (p > max) { max = p; migliore = riga; }
        }
        return max > 0 ? (migliore, max) : (null, 0);
    }

    /// <summary>
    /// Ricerca libera per i metodi nuovi: le righe che contengono più parole di norma e parametro, le migliori prima.
    /// Se manca la norma si cerca con il solo parametro.
    /// </summary>
    public static IReadOnlyList<RigaAccrediaTrovata> Cerca(string? norma, string? parametro, string[]? righe, int massimo = 15)
    {
        if (righe is null) return [];
        var tn = Token(norma);
        var tp = Token(parametro).Where(t => t.Length >= 3).ToList();
        if (tn.Count == 0) { tn = tp; tp = []; }
        if (tn.Count == 0) return [];
        // La norma scritta per intero (senza anno e spazi, es. «ISO11290-1») passa davanti: le parole da sola cifra come
        // «-1» non contano nel punteggio, così 11290-1 e 11290-2 altrimenti risulterebbero uguali.
        var normaCompatta = Compatta((norma ?? "").Split(':')[0]);
        return righe.Select(r => new RigaAccrediaTrovata(r, Punteggio(r, tn, tp)))
            .Where(x => x.Punteggio > 0)
            .OrderByDescending(x => normaCompatta.Length >= 4 && Compatta(x.Riga).Contains(normaCompatta, StringComparison.Ordinal))
            .ThenByDescending(x => x.Punteggio).ThenBy(x => x.Riga.Length)
            .Take(massimo).ToList();
    }

    private static string Compatta(string s) => Regex.Replace(s.ToUpperInvariant(), @"\s+", "");

    /// <summary>Vero se la riga indicata è proprio una riga dell'elenco (stesso testo dopo la pulizia degli spazi).</summary>
    public static bool ContieneRiga(string[]? righe, string? riga)
    {
        if (righe is null || string.IsNullOrWhiteSpace(riga)) return false;
        var pulita = Regex.Replace(riga.Trim(), @"\s+", " ");
        return righe.Contains(pulita, StringComparer.Ordinal);
    }
}
