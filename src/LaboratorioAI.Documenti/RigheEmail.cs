namespace LaboratorioAI.Documenti;

/// <summary>
/// 29/12/2026: indirizzi email in una cella stretta (recapiti degli insediamenti nell'Ordine di accettazione).
/// Un indirizzo per riga, senza spezzarlo a metà (prima si andava a capo dopo un «.» e usciva «simone.maione@cbre. com»).
/// Solo un indirizzo più lungo della riga si divide, e soltanto dopo la «@».
/// </summary>
public static class RigheEmail
{
    private static readonly char[] Separatori = { ';', ',', ' ', '\t', '\r', '\n' };

    public static IReadOnlyList<string> Righe(string? testo, int caratteriPerRiga)
    {
        if (string.IsNullOrWhiteSpace(testo)) return Array.Empty<string>();
        var righe = new List<string>();
        foreach (var indirizzo in testo.Split(Separatori, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var chiocciola = indirizzo.IndexOf('@');
            if (indirizzo.Length > caratteriPerRiga && chiocciola > 0 && chiocciola < indirizzo.Length - 1)
            {
                righe.Add(indirizzo[..(chiocciola + 1)]);
                righe.Add(indirizzo[(chiocciola + 1)..]);
            }
            else righe.Add(indirizzo);
        }
        return righe;
    }
}
