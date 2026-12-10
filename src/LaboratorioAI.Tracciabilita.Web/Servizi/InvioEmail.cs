using System.Net;
using System.Net.Mail;

namespace LaboratorioAI.Tracciabilita.Web.Servizi;

public sealed record EsitoInvio(bool Riuscito, string? Errore);

/// <summary>Invio di una e-mail. Chi chiama non sa quale servizio c'è dietro.</summary>
public interface IInvioEmail
{
    Task<EsitoInvio> InviaAsync(string destinatario, string oggetto, string corpoHtml, string? nomeMittente, string? rispondiA, CancellationToken ct);
}

/// <summary>
/// Posta in uscita via SMTP (Brevo: smtp-relay.brevo.com, porta 587). Impostazioni nella sezione «Posta» di appsettings:
/// Host, Porta, Utente, MittenteEmail, MittenteNome. La password SMTP sta nei segreti utente (mai nel codice):
/// <c>dotnet user-secrets set "Posta:Password" "…"</c>. Il mittente deve essere un indirizzo verificato.
/// </summary>
public sealed class InvioEmailSmtp : IInvioEmail
{
    private readonly IConfiguration _cfg;
    private readonly ILogger<InvioEmailSmtp> _log;

    public InvioEmailSmtp(IConfiguration cfg, ILogger<InvioEmailSmtp> log)
    {
        _cfg = cfg; _log = log;
    }

    public async Task<EsitoInvio> InviaAsync(string destinatario, string oggetto, string corpoHtml, string? nomeMittente, string? rispondiA, CancellationToken ct)
    {
        var host = _cfg["Posta:Host"];
        var utente = _cfg["Posta:Utente"];
        var password = _cfg["Posta:Password"];
        var mittente = _cfg["Posta:MittenteEmail"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(utente) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(mittente))
            return new EsitoInvio(false, "L'invio e-mail non è ancora configurato (server, utente, password o indirizzo mittente mancanti).");
        var porta = int.TryParse(_cfg["Posta:Porta"], out var p) ? p : 587;

        try
        {
            using var messaggio = new MailMessage
            {
                From = new MailAddress(mittente, string.IsNullOrWhiteSpace(nomeMittente) ? (_cfg["Posta:MittenteNome"] ?? "Tracciato") : nomeMittente),
                Subject = oggetto, Body = corpoHtml, IsBodyHtml = true
            };
            messaggio.To.Add(destinatario);
            if (!string.IsNullOrWhiteSpace(rispondiA)) messaggio.ReplyToList.Add(rispondiA);

            using var client = new SmtpClient(host, porta)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(utente, password),
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 20000
            };
            await client.SendMailAsync(messaggio, ct);
            return new EsitoInvio(true, null);
        }
        catch (SmtpException e)
        {
            _log.LogWarning(e, "Invio e-mail rifiutato dal server ({Stato})", e.StatusCode);
            return new EsitoInvio(false, e.StatusCode is SmtpStatusCode.MailboxUnavailable or SmtpStatusCode.ClientNotPermitted or SmtpStatusCode.GeneralFailure
                ? "Il server di posta ha rifiutato l'invio: controlla utente, password SMTP e mittente verificato."
                : $"Invio non riuscito ({e.StatusCode}).");
        }
        catch (Exception e) when (e is InvalidOperationException or FormatException or TaskCanceledException or OperationCanceledException)
        {
            _log.LogWarning(e, "Invio e-mail non riuscito");
            return new EsitoInvio(false, "Non riesco a inviare l'e-mail: controlla gli indirizzi e riprova.");
        }
    }
}

/// <summary>
/// Regola delle prove (10/12/2026): «Le prove non devono mai mandare email vere». Si usa al posto di <see cref="InvioEmailSmtp"/>
/// in ogni ambiente che non è Production (vedi Program.cs). Con <c>Posta:DeviaTutteA</c> impostato, ogni e-mail va solo a
/// quell'indirizzo, con il destinatario vero in cima al testo. Se l'impostazione manca, l'e-mail non parte: resta una riga
/// nel log e chi ha chiesto l'invio vede il motivo.
/// </summary>
public sealed class InvioEmailSviluppo : IInvioEmail
{
    public const string ChiaveIndirizzo = "Posta:DeviaTutteA";

    private readonly InvioEmailSmtp _vero;
    private readonly IConfiguration _cfg;
    private readonly ILogger<InvioEmailSviluppo> _log;

    public InvioEmailSviluppo(InvioEmailSmtp vero, IConfiguration cfg, ILogger<InvioEmailSviluppo> log)
    {
        _vero = vero; _cfg = cfg; _log = log;
    }

    public Task<EsitoInvio> InviaAsync(string destinatario, string oggetto, string corpoHtml, string? nomeMittente, string? rispondiA, CancellationToken ct)
    {
        var e = LaboratorioAI.Tracciabilita.Core.Motori.DeviazionePosta.Devia(destinatario, oggetto, corpoHtml, _cfg[ChiaveIndirizzo]);
        if (e is null)
        {
            _log.LogWarning("E-mail NON inviata (ambiente di prova senza {Chiave}). Destinatario: {Destinatario}; oggetto: {Oggetto}",
                ChiaveIndirizzo, destinatario, oggetto);
            return Task.FromResult(new EsitoInvio(false, "Ambiente di prova: l'e-mail non è partita (manca l'indirizzo di prova Posta:DeviaTutteA)."));
        }
        _log.LogInformation("E-mail di prova deviata a {Prova} (destinatario originale: {Destinatario})", e.Destinatario, destinatario);
        return _vero.InviaAsync(e.Destinatario, e.Oggetto, e.CorpoHtml, nomeMittente, rispondiA, ct);
    }
}
