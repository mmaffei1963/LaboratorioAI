namespace LaboratorioAI.Core.ClientiPortale;

/// <summary>
/// 17/12/2026 (osservazione di Selene): associazioni e A.S.D. non hanno la partita IVA e in ArcLab hanno «99999999999»;
/// hanno solo il codice fiscale. Qui la regola per riconoscere una P.IVA segnaposto e il codice fiscale da mostrare.
/// 17/12/2026 (risposta di refertazione): sul portale Palomar la password iniziale è esattamente il valore del campo P.IVA di
/// ArcLab, anche «99999999999» o «SM…». Invio sospeso solo se il campo è vuoto.
/// </summary>
public static class PartitaIvaSegnaposto
{
    public const string Avviso = "P.IVA assente: verifica con refertazione quale password usa sul portale.";

    public const string InvioSospeso =
        "Il campo P.IVA in ArcLab è vuoto: l'invio automatico è sospeso perché non sappiamo quale password usa sul portale Palomar. " +
        "Verifica con refertazione.";

    /// <summary>Vero se il campo P.IVA di ArcLab è vuoto (solo spazi compresi): l'unico caso in cui l'invio resta spento.</summary>
    public static bool Vuota(string? partitaIva) => string.IsNullOrWhiteSpace(partitaIva);

    /// <summary>
    /// Password iniziale da scrivere per esteso (email e scheda): il valore esatto del campo P.IVA quando è un segnaposto
    /// (tutte 9, tutte 0, estera, con lettere, non di 11 cifre); null quando è una P.IVA normale (si scrive «la partita IVA»)
    /// o quando il campo è vuoto.
    /// </summary>
    public static string? PasswordDaMostrare(string? partitaIva) =>
        Vuota(partitaIva) || !E(partitaIva) ? null : partitaIva!.Trim();

    /// <summary>
    /// Vero se la P.IVA manca o è un segnaposto: tutte 9, tutte 0, o non di 11 cifre (spazi, punti e trattini tolti).
    /// Anche le P.IVA estere (SM…, DE…) contano come segnaposto: la regola è quella decisa da Mirko il 17/12/2026.
    /// </summary>
    public static bool E(string? partitaIva)
    {
        var p = new string((partitaIva ?? "").Where(ch => !char.IsWhiteSpace(ch) && ch is not '.' and not '-').ToArray());
        if (p.Length != 11 || !p.All(char.IsAsciiDigit)) return true;
        return p.All(ch => ch == '9') || p.All(ch => ch == '0');
    }

    /// <summary>Codice fiscale da mostrare: quello di ArcLab, altrimenti quello dell'anagrafica AZW (in ArcLab è quasi sempre vuoto).</summary>
    public static string? CodiceFiscale(string? arcLab, string? azw) =>
        Pulito(arcLab) ?? Pulito(azw);

    private static string? Pulito(string? cf)
    {
        var t = (cf ?? "").Trim().ToUpperInvariant();
        return t.Length == 0 || t.All(ch => ch == '9') || t.All(ch => ch == '0') ? null : t;
    }
}
