using System.Globalization;
using System.Text;

namespace LaboratorioAI.Core.ClientiPortale;

// 16/12/2026: Ricerche → «Codice cliente portale». Ricerca flessibile dei clienti ArcLab (motore puro, senza accesso ai dati).

public sealed record SedePortale(int IdInsediamento, string? Nome, string? Indirizzo, string? Cap, string? Comune, string? Provincia, bool Attiva);

public sealed record ClientePortaleArcLab(int IdCliente, string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? CodiceFiscale,
    bool Attivo, string? Email, IReadOnlyList<SedePortale> Sedi);

public static class RicercaClientiPortale
{
    public const int LunghezzaMinima = 3;
    public const int RisultatiMassimi = 20;

    /// <summary>Forme societarie e parole vuote ignorate nella ricerca (già senza punti né accenti).</summary>
    private static readonly HashSet<string> Ignorate = new(StringComparer.Ordinal)
    {
        "srl", "srls", "snc", "sas", "spa", "sapa", "scarl", "scrl", "scpa", "ss", "sc", "sa", "coop", "societa", "soc",
        "di", "e", "c", "ec", "del", "della", "dei", "unipersonale", "semplificata", "ditta"
    };

    /// <summary>Minuscolo, senza accenti; ogni carattere che non è lettera o cifra diventa spazio.</summary>
    public static string Normalizza(string? testo)
    {
        if (string.IsNullOrWhiteSpace(testo)) return "";
        var d = testo.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var ch in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Parole del testo da cercare, normalizzate, senza forme societarie. Le sigle con i punti si uniscono prima
    /// («s.r.l.» → «srl», «S.N.C.» → «snc»), così si riconoscono e si tolgono.
    /// </summary>
    public static IReadOnlyList<string> Parole(string? testo)
    {
        var unito = UnisciSigle(testo ?? "");
        return Normalizza(unito).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(p => !Ignorate.Contains(p)).ToList();
    }

    /// <summary>Toglie i punti tra lettere singole: «s.r.l.» → «srl», «s. n. c.» → «snc».</summary>
    private static string UnisciSigle(string testo)
    {
        var sb = new StringBuilder(testo.Length);
        for (var i = 0; i < testo.Length; i++)
        {
            var ch = testo[i];
            if ((ch == '.' || ch == ' ') && i > 0 && i + 1 < testo.Length)
            {
                // salta punto/spazio se è tra due lettere singole di una sigla (x.y)
                var prima = testo[i - 1];
                var j = i + 1;
                while (j < testo.Length && (testo[j] == ' ' || testo[j] == '.')) j++;
                var singolaPrima = char.IsLetter(prima) && (i < 2 || !char.IsLetterOrDigit(testo[i - 2]));
                var singolaDopo = j < testo.Length && char.IsLetter(testo[j]) && (j + 1 >= testo.Length || !char.IsLetterOrDigit(testo[j + 1]));
                if (singolaPrima && singolaDopo && testo.AsSpan(i, j - i).Contains('.')) { i = j - 1; continue; }
            }
            sb.Append(ch);
        }
        return sb.ToString();
    }

    /// <summary>Testo in cui si cerca: ragione sociale, codici, P.IVA, codice fiscale, nomi, indirizzi e comuni delle sedi.</summary>
    public static string TestoRicerca(ClientePortaleArcLab c) =>
        " " + string.Join(' ', Parole(string.Join(' ', new[] { c.RagioneSociale, c.CodiceCliente, c.PartitaIva, c.CodiceFiscale }
            .Concat(c.Sedi.SelectMany(s => new[] { s.Nome, s.Indirizzo, s.Comune, s.Provincia, s.Cap }))
            .Where(x => !string.IsNullOrWhiteSpace(x))))) + " ";

    /// <summary>Un indice in memoria: cliente + testo normalizzato di tutto e della sola ragione sociale.</summary>
    public sealed record Voce(ClientePortaleArcLab Cliente, string Testo, string Nome);

    public static IReadOnlyList<Voce> Indicizza(IEnumerable<ClientePortaleArcLab> clienti) =>
        clienti.Select(c => new Voce(c, TestoRicerca(c), " " + string.Join(' ', Parole(c.RagioneSociale)) + " ")).ToList();

    /// <summary>
    /// Ogni parola cercata deve comparire (anche come inizio o pezzo di una parola) in un qualunque ordine. Prima i clienti
    /// attivi, poi quelli in cui le parole iniziano una parola della ragione sociale (prima chi le ha più all'inizio del nome),
    /// poi di sedi e codici, poi per ragione sociale. Massimo <paramref name="massimo"/>.
    /// </summary>
    public static IReadOnlyList<ClientePortaleArcLab> Cerca(IReadOnlyList<Voce> indice, string? testo, int massimo = RisultatiMassimi)
    {
        var grezzo = Normalizza(testo).Replace(" ", "");
        if (grezzo.Length < LunghezzaMinima) return Array.Empty<ClientePortaleArcLab>();
        var parole = Parole(testo);
        if (parole.Count == 0) return Array.Empty<ClientePortaleArcLab>();
        return indice
            .Where(v => parole.All(p => v.Testo.Contains(p, StringComparison.Ordinal)))
            .Select(v => (v.Cliente, NelNome: parole.Count(p => v.Nome.Contains(" " + p, StringComparison.Ordinal)),
                Posizione: parole.Sum(p => v.Nome.IndexOf(" " + p, StringComparison.Ordinal) is var k and >= 0 ? k : 1000),
                Inizi: parole.Count(p => v.Testo.Contains(" " + p, StringComparison.Ordinal))))
            .OrderByDescending(x => x.Cliente.Attivo)
            .ThenByDescending(x => x.NelNome)
            .ThenBy(x => x.Posizione)
            .ThenByDescending(x => x.Inizi)
            .ThenBy(x => x.Cliente.RagioneSociale, StringComparer.CurrentCultureIgnoreCase)
            .Take(massimo)
            .Select(x => x.Cliente)
            .ToList();
    }

    /// <summary>«mario.rossi@dominio.it» → «m***@dominio.it».</summary>
    public static string MascheraEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0) return "***";
        return email[0] + "***" + email[at..];
    }
}
