using System.Globalization;

namespace LaboratorioAI.Core.Modelli;

/// <summary>
/// 29/12/2026 (Condizioni Generali Rev. 19, art. 3.2): avviso facoltativo nell'Ordine di accettazione quando entrano in
/// vigore nuove Condizioni. Si accende in Impostazioni documenti con revisione, data di entrata in vigore e ultimo giorno
/// in cui compare. Calcolo puro, senza accesso ai dati.
/// </summary>
public static class AvvisoCondizioni
{
    public const string ChiaveAttivo = "OrdineAccettazione.AvvisoCondizioni.Attivo";
    public const string ChiaveRevisione = "OrdineAccettazione.AvvisoCondizioni.Revisione";
    public const string ChiaveDal = "OrdineAccettazione.AvvisoCondizioni.Dal";
    public const string ChiaveFino = "OrdineAccettazione.AvvisoCondizioni.Fino";

    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private static readonly string[] Formati = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" };

    /// <summary>Testo dell'avviso, o null se è spento, incompleto o se <paramref name="oggi"/> è dopo l'ultimo giorno.</summary>
    public static string? Testo(string? attivo, string? revisione, string? dal, string? fino, DateOnly oggi)
    {
        if (!Acceso(attivo)) return null;
        var rev = revisione?.Trim();
        if (string.IsNullOrEmpty(rev) || Data(dal) is not DateOnly inizio || Data(fino) is not DateOnly fine) return null;
        if (oggi > fine) return null;
        return $"Dal {inizio.ToString("dd/MM/yyyy", It)} sono in vigore le Condizioni Generali Rev. {rev} pubblicate su " +
               "www.mare-a.com/condizioni; entro 30 giorni il Cliente può recedere scrivendo a refertazione@mare-a.com.";
    }

    public static bool Acceso(string? valore) =>
        valore?.Trim().ToLowerInvariant() is "sì" or "si" or "s" or "true" or "1" or "attivo" or "acceso";

    public static DateOnly? Data(string? testo) =>
        DateOnly.TryParseExact(testo?.Trim(), Formati, It, DateTimeStyles.None, out var d) ? d : null;
}
