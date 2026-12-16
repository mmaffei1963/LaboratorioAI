using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.ClientiPortale;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using Microsoft.Extensions.Caching.Memory;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Ricerche → «Codice cliente portale» (16/12/2026): quando un cliente telefona e chiede il codice per entrare nel portale.
/// ArcLab in sola lettura (letto ogni 10 minuti). Ogni apertura della scheda (= visualizzazione del codice) e ogni invio vanno
/// nell'audit. L'email segue la deviazione di prova fuori dalla produzione.
/// 16/12/2026 (sera): il portale dei clienti è quello Palomar: indirizzo e Rispondi-a in appsettings (sezione CodicePortale);
/// tolti stato della password e ripristino, che riguardano il portale di LaboratorioAI (il ripristino lì resta nella parte operatore).
/// </summary>
public sealed class ServizioCodicePortale
{
    private static readonly TimeSpan Durata = TimeSpan.FromMinutes(10);
    private const string Chiave = "codice-portale|indice";

    private readonly IRepositoryClientiPortale _arclab;
    private readonly IMemoryCache _cache;
    private readonly IServizioAudit _audit;
    private readonly IServizioEmail _email;
    private readonly IConfiguration _config;

    public ServizioCodicePortale(IRepositoryClientiPortale arclab, IMemoryCache cache, IServizioAudit audit, IServizioEmail email, IConfiguration config)
    {
        _arclab = arclab; _cache = cache; _audit = audit; _email = email; _config = config;
    }

    /// <summary>Indirizzo del portale clienti Palomar (appsettings CodicePortale:UrlPortale); null se manca.</summary>
    public string? UrlPortale => _config["CodicePortale:UrlPortale"] is { Length: > 0 } u ? u.Trim() : null;

    /// <summary>Indirizzo per le risposte e per le richieste di ripristino (appsettings CodicePortale:RispondiA); null se manca.</summary>
    public string? RispondiA => _config["CodicePortale:RispondiA"] is { Length: > 0 } r ? r.Trim() : null;

    private async Task<IReadOnlyList<RicercaClientiPortale.Voce>> IndiceAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(Chiave, out IReadOnlyList<RicercaClientiPortale.Voce>? i) && i is not null) return i;
        i = RicercaClientiPortale.Indicizza(await _arclab.TuttiAsync(ct));
        _cache.Set(Chiave, i, Durata);
        return i;
    }

    /// <summary>Suggerimento: senza codice cliente (il codice si vede solo aprendo la scheda, che va nell'audit).</summary>
    public sealed record Suggerimento(int IdCliente, string RagioneSociale, string? PartitaIva, bool Attivo, string? Comuni);

    public async Task<IReadOnlyList<Suggerimento>> CercaAsync(string? testo, CancellationToken ct) =>
        RicercaClientiPortale.Cerca(await IndiceAsync(ct), testo)
            .Select(c => new Suggerimento(c.IdCliente, c.RagioneSociale, c.PartitaIva, c.Attivo,
                string.Join(", ", c.Sedi.Where(s => s.Attiva && s.Comune is not null).Select(s => s.Comune!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(3))))
            .ToList();

    public sealed record Scheda(int IdCliente, string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? CodiceFiscale, bool Attivo,
        IReadOnlyList<SedePortale> SediAttive, string? Avviso, IReadOnlyList<string> EmailMascherate, string? UrlPortale, string? RispondiA);

    private static IReadOnlyList<string> EmailUtili(ClientePortaleArcLab c) => MotoreClientiPerServizio.EmailUtilizzabili(new[] { c.Email });

    private async Task<ClientePortaleArcLab?> ClienteAsync(int id, CancellationToken ct) =>
        (await IndiceAsync(ct)).FirstOrDefault(v => v.Cliente.IdCliente == id)?.Cliente;

    /// <summary>Scheda del cliente: mostra il codice, quindi ogni apertura va nell'audit.</summary>
    public async Task<Scheda?> SchedaAsync(int id, CancellationToken ct)
    {
        var c = await ClienteAsync(id, ct);
        if (c is null) return null;
        string? avviso = c.CodiceCliente is null ? "Il cliente non ha il codice cliente in ArcLab."
            : c.PartitaIva is null ? "Il cliente non ha la partita IVA in ArcLab: la password iniziale del portale è la partita IVA."
            : null;
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.codiceportale.visualizzato", EsitoOperazione.Successo, "ClienteArcLab",
            id.ToString(), new { c.CodiceCliente, c.RagioneSociale }, ct);
        return new Scheda(c.IdCliente, c.CodiceCliente, c.RagioneSociale, c.PartitaIva, c.CodiceFiscale, c.Attivo,
            c.Sedi.Where(s => s.Attiva).ToList(), avviso, EmailUtili(c).Select(RicercaClientiPortale.MascheraEmail).ToList(), UrlPortale, RispondiA);
    }

    /// <summary>Invia il codice all'email del cliente in ArcLab (non PEC). Restituisce il messaggio per la pagina.</summary>
    public async Task<(bool Ok, string Messaggio)> InviaCodiceAsync(int id, CancellationToken ct)
    {
        var c = await ClienteAsync(id, ct);
        if (c is null) return (false, "Cliente non trovato.");
        if (c.CodiceCliente is null) return (false, "Il cliente non ha il codice cliente in ArcLab.");
        var email = EmailUtili(c);
        if (email.Count == 0) return (false, "Il cliente non ha un'email valida (non PEC) in ArcLab: aggiornala in ArcLab, poi riprova.");
        if (UrlPortale is not { } url || RispondiA is not { } rispondiA)
            return (false, "Manca l'impostazione CodicePortale:UrlPortale o CodicePortale:RispondiA: avvisa chi gestisce il programma.");
        var mascherate = email.Select(RicercaClientiPortale.MascheraEmail).ToList();
        try
        {
            await _email.InviaConAllegatiAsync(email, EmailCodicePortale.Oggetto, EmailCodicePortale.Testo(c.RagioneSociale, c.CodiceCliente, url, rispondiA),
                Array.Empty<AllegatoEmail>(), ct, new[] { rispondiA });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.codiceportale.invio", EsitoOperazione.Errore, "ClienteArcLab", id.ToString(),
                new { c.CodiceCliente, Destinatari = mascherate, Errore = ex.Message }, ct);
            return (false, "Invio non riuscito: " + ex.Message);
        }
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.codiceportale.invio", EsitoOperazione.Successo, "ClienteArcLab", id.ToString(),
            new { c.CodiceCliente, Destinatari = mascherate }, ct);
        return (true, $"Codice inviato a {string.Join(", ", mascherate)}.");
    }
}
