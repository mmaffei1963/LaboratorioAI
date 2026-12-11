using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.TitoliCliente;

/// <summary>Titolo confermato di un controllo, come lo usano i documenti per il cliente (11/12/2026).</summary>
/// <param name="TitoloArcLabAllaConferma">Titolo ArcLab quando è stato confermato: serve a capire se l'operatore ha
/// cambiato la descrizione nel documento.</param>
public sealed record TitoloConfermatoCliente(int IdControllo, string Titolo, string? TitoloArcLabAllaConferma);

/// <summary>
/// Regole dei titoli e del codice nei documenti per il cliente (Mirko, 11/12/2026; analisi-titoli-cliente-controlli.md §5.2
/// e §8): il titolo resta scritto com'è (niente maiuscolo) e il codice va a parte, sempre nella forma «Cod. NNNN».
/// </summary>
public static class TitoliNeiDocumenti
{
    /// <summary>Prefisso in grassetto delle intestazioni delle analisi in preventivo e contratto.</summary>
    public const string PrefissoAnalisi = "Analisi di laboratorio – ";

    /// <summary>«Cod. 3532».</summary>
    public static string Codice(int idControllo) => $"Cod. {idControllo}";

    /// <summary>
    /// Riga del codice sotto un'intestazione: controllo ArcLab «Cod. 3532», gruppo di controlli «Cod. 3532, 3600»; vuota
    /// se non c'è un controllo ArcLab.
    /// </summary>
    /// <remarks>11/12/2026 (Mirko): un controllo non ancora in ArcLab (proposta «P0012», controllo libero «L00001») nei
    /// documenti per il cliente non ha codice; in un gruppo si citano solo i codici ArcLab. Le pagine interne li mostrano.</remarks>
    public static string RigaCodice(string? idControlliOrigine, int? idControllo)
    {
        if (!string.IsNullOrWhiteSpace(idControlliOrigine))
        {
            // Separati da «-» (es. «123-456» oppure «123-L00002»): restano solo i numeri dei controlli ArcLab.
            var codici = idControlliOrigine.Split(['-', ',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(c => c.All(char.IsDigit)).Distinct().ToList();
            return codici.Count > 0 ? "Cod. " + string.Join(", ", codici) : "";
        }
        return idControllo is int id ? Codice(id) : "";
    }

    /// <summary>Uguali a meno di maiuscole e spazi (per capire se la descrizione è ancora quella di ArcLab).</summary>
    public static bool StessoTesto(string? a, string? b) =>
        a is not null && b is not null && string.Equals(Normalizza(a), Normalizza(b), StringComparison.OrdinalIgnoreCase);

    private static string Normalizza(string s) => Regex.Replace(s, @"\s+", " ").Trim();
}
