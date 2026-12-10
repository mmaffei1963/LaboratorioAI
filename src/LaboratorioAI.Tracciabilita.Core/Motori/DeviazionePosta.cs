using System.Net;

namespace LaboratorioAI.Tracciabilita.Core.Motori;

/// <summary>E-mail pronta per l'invio dopo la deviazione all'indirizzo di prova.</summary>
public sealed record PostaDeviata(string Destinatario, string Oggetto, string CorpoHtml);

/// <summary>
/// Regola delle prove (10/12/2026): «Le prove non devono mai mandare email vere». Fuori dalla produzione ogni e-mail di
/// Tracciato va solo all'indirizzo di prova, con il destinatario vero scritto in cima al testo. Motore puro: lo usa
/// <c>InvioEmailSviluppo</c> in Tracciabilita.Web. Stessa regola di LaboratorioAI (DeviazioneEmail), tenuta separata
/// perché Tracciato non dipende dai progetti di Laboratorio AI.
/// </summary>
public static class DeviazionePosta
{
    public const string PrefissoOggetto = "[PROVA] ";

    /// <summary>
    /// Restituisce l'e-mail da inviare all'indirizzo di prova, oppure <c>null</c> se l'indirizzo di prova non è impostato:
    /// in quel caso l'e-mail non deve partire.
    /// </summary>
    public static PostaDeviata? Devia(string destinatario, string oggetto, string corpoHtml, string? indirizzoProva)
    {
        if (string.IsNullOrWhiteSpace(indirizzoProva)) return null;

        var testa =
            "<div style=\"border:2px solid #c0392b;background:#fdecea;padding:8px 12px;margin-bottom:12px;font-family:Arial,sans-serif;font-size:13px\">" +
            "<b>E-MAIL DI PROVA (ambiente di sviluppo): non è stata inviata al destinatario vero.</b><br>" +
            "Destinatario originale: " + (string.IsNullOrWhiteSpace(destinatario) ? "(nessuno)" : WebUtility.HtmlEncode(destinatario.Trim())) +
            "</div>";

        var nuovoOggetto = (oggetto ?? "").StartsWith(PrefissoOggetto, StringComparison.Ordinal) ? oggetto! : PrefissoOggetto + oggetto;
        return new PostaDeviata(indirizzoProva.Trim(), nuovoOggetto, testa + (corpoHtml ?? ""));
    }
}
