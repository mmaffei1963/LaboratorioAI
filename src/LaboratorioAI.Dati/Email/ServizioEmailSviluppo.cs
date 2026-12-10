using LaboratorioAI.Core.Servizi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LaboratorioAI.Dati.Email;

/// <summary>
/// Regola delle prove (10/12/2026): «Le prove non devono mai mandare email vere».
/// Si usa al posto di <see cref="ServizioEmailSmtp"/> in ogni ambiente che non è Production (Web app e Portale, vedi Program.cs).
/// Con <c>EmailSviluppo:DeviaTutteA</c> impostato, ogni email (approvazioni, offerte, richieste ai laboratori esterni,
/// portale…) va solo a quell'indirizzo, con i destinatari originali in cima al testo e senza copie (Cc).
/// Se l'impostazione manca, l'email non parte e resta solo una riga nel log.
/// </summary>
public sealed class ServizioEmailSviluppo : IServizioEmail
{
    public const string ChiaveIndirizzo = "EmailSviluppo:DeviaTutteA";

    private readonly IServizioEmail _vero;
    private readonly IConfiguration _config;
    private readonly ILogger<ServizioEmailSviluppo> _log;

    public ServizioEmailSviluppo(IServizioEmail vero, IConfiguration config, ILogger<ServizioEmailSviluppo> log)
    {
        _vero = vero;
        _config = config;
        _log = log;
    }

    public Task InviaAsync(IEnumerable<string> destinatari, string oggetto, string corpoHtml, CancellationToken ct = default) =>
        InviaConAllegatiAsync(destinatari, oggetto, corpoHtml, Array.Empty<AllegatoEmail>(), ct);

    public async Task<string?> InviaConAllegatiAsync(IEnumerable<string> destinatari, string oggetto, string corpoHtml,
        IEnumerable<AllegatoEmail> allegati, CancellationToken ct = default, IEnumerable<string>? rispondiA = null,
        IEnumerable<string>? copia = null)
    {
        var dest = destinatari.ToList();
        var cc = copia?.ToList();
        var prova = _config[ChiaveIndirizzo];
        var e = DeviazioneEmail.Devia(dest, cc, oggetto, corpoHtml, prova);

        if (e is null)
        {
            _log.LogWarning("Email NON inviata (ambiente di prova senza {Chiave}). Destinatari: {Destinatari}; copia: {Copia}; oggetto: {Oggetto}",
                ChiaveIndirizzo, string.Join(", ", dest), string.Join(", ", cc ?? new List<string>()), oggetto);
            return null;
        }

        _log.LogInformation("Email di prova deviata a {Prova} (destinatari originali: {Destinatari})", prova, string.Join(", ", dest));
        return await _vero.InviaConAllegatiAsync(e.Destinatari, e.Oggetto, e.CorpoHtml, allegati, ct, rispondiA, copia: null);
    }
}
