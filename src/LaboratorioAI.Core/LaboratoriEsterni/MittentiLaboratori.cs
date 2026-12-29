namespace LaboratorioAI.Core.LaboratoriEsterni;

/// <summary>
/// 29/12/2026 (referti esterni): riconosce da quale laboratorio esterno arriva un'email, dal mittente.
/// Per ogni laboratorio si scrivono domini («eptanord.it», vale anche per «mail.eptanord.it») o indirizzi precisi
/// («noreply@portale-lims.it»), separati da punto e virgola. Un indirizzo preciso vince su un dominio;
/// tra due domini vince il più lungo (il più specifico). Se due laboratori hanno la stessa voce, nessuno vince.
/// </summary>
public static class MittentiLaboratori
{
    /// <summary>Voci pulite di un elenco: minuscole, senza spazi, «@» iniziale e punti ai bordi; doppioni tolti.</summary>
    public static IReadOnlyList<string> Voci(string? elenco)
    {
        if (string.IsNullOrWhiteSpace(elenco)) return Array.Empty<string>();
        return elenco.Split(new[] { ';', ',', '\n', '\r', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(v => v.Trim().ToLowerInvariant().TrimStart('@').Trim('.'))
            .Where(v => v.Length > 0)
            .Distinct()
            .ToList();
    }

    /// <summary>Voci non valide (né un dominio né un indirizzo), per avvisare chi le scrive.</summary>
    public static IReadOnlyList<string> VociNonValide(string? elenco) =>
        Voci(elenco).Where(v => !VoceValida(v)).ToList();

    private static bool VoceValida(string v)
    {
        var dominio = v.Contains('@') ? v[(v.IndexOf('@') + 1)..] : v;
        if (v.Count(c => c == '@') > 1 || v.StartsWith('@')) return false;
        return dominio.Contains('.') && dominio.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-')
               && !dominio.StartsWith('.') && !dominio.Contains("..");
    }

    /// <summary>Indirizzo email del mittente, pulito (minuscolo, senza nome e senza &lt;&gt;).</summary>
    public static string PulisciIndirizzo(string? mittente)
    {
        if (string.IsNullOrWhiteSpace(mittente)) return "";
        var s = mittente.Trim();
        var a = s.LastIndexOf('<'); var b = s.LastIndexOf('>');
        if (a >= 0 && b > a) s = s[(a + 1)..b];
        return s.Trim().Trim('"', '\'').ToLowerInvariant();
    }

    /// <summary>Dominio dell'indirizzo («mario@eptanord.it» → «eptanord.it»), vuoto se manca.</summary>
    public static string Dominio(string? mittente)
    {
        var s = PulisciIndirizzo(mittente);
        var i = s.LastIndexOf('@');
        return i >= 0 ? s[(i + 1)..] : "";
    }

    /// <summary>
    /// Laboratorio del mittente tra quelli indicati (Id laboratorio ArcLab → elenco dei domini/indirizzi).
    /// Null se nessuno corrisponde o se la corrispondenza migliore è di due laboratori diversi.
    /// </summary>
    public static int? Riconosci(string? mittente, IEnumerable<(int IdLaboratorio, string? Elenco)> laboratori)
    {
        var indirizzo = PulisciIndirizzo(mittente);
        var dominio = Dominio(indirizzo);
        if (dominio.Length == 0) return null;

        var candidati = new List<(int Id, int Punteggio)>();
        foreach (var (id, elenco) in laboratori)
        {
            foreach (var v in Voci(elenco))
            {
                int punteggio;
                if (v.Contains('@')) punteggio = v == indirizzo ? 10_000 : -1;
                else if (dominio == v || dominio.EndsWith("." + v, StringComparison.Ordinal)) punteggio = v.Length;
                else punteggio = -1;
                if (punteggio >= 0) candidati.Add((id, punteggio));
            }
        }
        if (candidati.Count == 0) return null;
        var migliore = candidati.Max(c => c.Punteggio);
        var vincitori = candidati.Where(c => c.Punteggio == migliore).Select(c => c.Id).Distinct().ToList();
        return vincitori.Count == 1 ? vincitori[0] : null;
    }
}
