using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.Modelli;

/// <summary>
/// 28/12/2026: nome breve dei file delle Ricette nutrizionali, es. «Ricetta_PIZZA_BASE_ALIMENTA_PRODUZIONI_20261228.pdf».
/// Solo lettere e cifre senza accenti, con «_» al posto degli altri caratteri. Il committente perde la forma
/// societaria (S.R.L., S.P.A. …) e non si ripete se è già nel nome. Lunghezza massima 80 caratteri, estensione compresa:
/// si accorcia prima la denominazione, tagliando tra una parola e l'altra.
/// </summary>
public static class NomeFileRicetta
{
    public const int LunghezzaMassima = 80;

    /// <summary>Spazio minimo lasciato al committente quando il nome è lungo.</summary>
    private const int CommittenteMassimo = 25;

    private static readonly Regex FormaSocietaria = new(
        @"[\s,.\-]*\b(s\.?\s?r\.?\s?l\.?(\s?s\.?)?|s\.?\s?p\.?\s?a\.?|s\.?\s?n\.?\s?c\.?|s\.?\s?a\.?\s?s\.?|s\.?\s?s\.?|soc(\.|ietà|ieta)?\s*coop(\.|erativa)?(\s*a\s*r\.?\s*l\.?)?|s\.?\s?c\.?\s?a\.?\s?r\.?\s?l\.?)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <param name="prefisso">Es. «Ricetta», «Nutrition_Facts».</param>
    /// <param name="data">Data da aggiungere in fondo (yyyyMMdd); null = nessuna data.</param>
    /// <param name="estensione">Senza punto, es. «pdf».</param>
    public static string Componi(string prefisso, string? denominazione, string? committente, DateOnly? data, string estensione)
    {
        var den = Pulisci(denominazione);
        var comm = Pulisci(TogliFormaSocietaria(committente));
        // Niente ripetizioni: il committente si salta se il nome lo contiene già (o viceversa).
        if (comm.Length > 0 && den.Length > 0 &&
            (den.Contains(comm, StringComparison.OrdinalIgnoreCase) || comm.Contains(den, StringComparison.OrdinalIgnoreCase)))
            comm = "";

        var coda = (data is DateOnly d ? "_" + d.ToString("yyyyMMdd", CultureInfo.InvariantCulture) : "") + "." + estensione;
        var spazio = LunghezzaMassima - prefisso.Length - coda.Length;   // per denominazione e committente, «_» compresi

        if (den.Length + comm.Length + (den.Length > 0 ? 1 : 0) + (comm.Length > 0 ? 1 : 0) > spazio)
        {
            var maxComm = comm.Length == 0 ? 0 : Math.Min(comm.Length, CommittenteMassimo);
            den = Tronca(den, spazio - 1 - (maxComm > 0 ? maxComm + 1 : 0));
            if (comm.Length > 0)
                comm = Tronca(comm, spazio - 1 - (den.Length > 0 ? den.Length + 1 : 0));
        }

        var parti = new[] { prefisso, den, comm }.Where(p => p.Length > 0);
        return string.Join("_", parti) + coda;
    }

    /// <summary>Lettere e cifre senza accenti; il resto diventa «_», senza «_» doppi o ai bordi.</summary>
    public static string Pulisci(string? testo)
    {
        if (string.IsNullOrWhiteSpace(testo)) return "";
        var sb = new StringBuilder(testo.Length);
        foreach (var c in testo.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            var ok = c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9';
            if (ok) sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != '_') sb.Append('_');
        }
        return sb.ToString().Trim('_');
    }

    private static string TogliFormaSocietaria(string? committente) =>
        string.IsNullOrWhiteSpace(committente) ? "" : FormaSocietaria.Replace(committente.Trim(), "");

    /// <summary>Accorcia a <paramref name="max"/> caratteri, tagliando tra due parole quando possibile.</summary>
    private static string Tronca(string s, int max)
    {
        if (max <= 0) return "";
        if (s.Length <= max) return s;
        if (s[max] == '_') return s[..max];
        var taglio = s.LastIndexOf('_', max - 1);
        return (taglio >= max / 2 ? s[..taglio] : s[..max]).Trim('_');
    }
}
