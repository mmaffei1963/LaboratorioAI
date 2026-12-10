using System.Net;

namespace LaboratorioAI.Core.Servizi;

/// <summary>Email pronta per l'invio dopo la deviazione all'indirizzo di prova.</summary>
public sealed record EmailDeviata(IReadOnlyList<string> Destinatari, string Oggetto, string CorpoHtml);

/// <summary>
/// Regola delle prove (10/12/2026): fuori dalla produzione nessuna email deve arrivare a destinatari veri.
/// Tutte le email vanno a un solo indirizzo di prova; i destinatari originali (A e Cc) sono scritti in cima al testo.
/// Motore puro: lo usa <c>ServizioEmailSviluppo</c> in LaboratorioAI.Dati.
/// </summary>
public static class DeviazioneEmail
{
    public const string PrefissoOggetto = "[PROVA] ";

    /// <summary>
    /// Restituisce l'email da inviare all'indirizzo di prova, oppure <c>null</c> se l'indirizzo di prova non è impostato:
    /// in quel caso l'email non deve partire.
    /// </summary>
    public static EmailDeviata? Devia(IEnumerable<string> destinatari, IEnumerable<string>? copia,
        string oggetto, string corpoHtml, string? indirizzoProva)
    {
        if (string.IsNullOrWhiteSpace(indirizzoProva)) return null;

        static List<string> Pulisci(IEnumerable<string>? x) =>
            (x ?? Array.Empty<string>()).Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var a = Pulisci(destinatari);
        var cc = Pulisci(copia);

        var testa =
            "<div style=\"border:2px solid #c0392b;background:#fdecea;padding:8px 12px;margin-bottom:12px;font-family:Arial,sans-serif;font-size:13px\">" +
            "<b>EMAIL DI PROVA (ambiente di sviluppo): non è stata inviata ai destinatari veri.</b><br>" +
            "Destinatari originali: " + Elenco(a) +
            (cc.Count > 0 ? "<br>In copia: " + Elenco(cc) : "") +
            "</div>";

        var nuovoOggetto = (oggetto ?? "").StartsWith(PrefissoOggetto, StringComparison.Ordinal)
            ? oggetto! : PrefissoOggetto + oggetto;

        return new EmailDeviata(new[] { indirizzoProva.Trim() }, nuovoOggetto, testa + (corpoHtml ?? ""));
    }

    private static string Elenco(List<string> x) =>
        x.Count == 0 ? "(nessuno)" : string.Join(", ", x.Select(WebUtility.HtmlEncode));
}
