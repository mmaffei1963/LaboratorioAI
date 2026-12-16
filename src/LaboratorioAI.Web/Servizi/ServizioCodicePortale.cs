using System.Net;
using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.ClientiPortale;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.Extensions.Caching.Memory;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Ricerche → «Codice cliente portale» (16/12/2026): quando un cliente telefona e chiede il codice per entrare nel portale.
/// ArcLab in sola lettura (letto ogni 10 minuti). Ogni apertura della scheda (= visualizzazione del codice), ogni invio e ogni
/// ripristino vanno nell'audit. La password non si mostra mai; l'email segue la deviazione di prova fuori dalla produzione.
/// </summary>
public sealed class ServizioCodicePortale
{
    private static readonly TimeSpan Durata = TimeSpan.FromMinutes(10);
    private const string Chiave = "codice-portale|indice";
    public const string TelefonoMarea = "0541 830442";

    private readonly IRepositoryClientiPortale _arclab;
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IMemoryCache _cache;
    private readonly IServizioAudit _audit;
    private readonly IServizioEmail _email;
    private readonly IContestoUtente _utente;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _ambiente;

    public ServizioCodicePortale(IRepositoryClientiPortale arclab, ContestoLaboratorioAI ctx, IMemoryCache cache, IServizioAudit audit,
        IServizioEmail email, IContestoUtente utente, IConfiguration config, IWebHostEnvironment ambiente)
    {
        _arclab = arclab; _ctx = ctx; _cache = cache; _audit = audit; _email = email; _utente = utente; _config = config; _ambiente = ambiente;
    }

    /// <summary>Indirizzo pubblico del portale (stessa impostazione delle Condizioni: Condizioni:UrlPortale).</summary>
    public string UrlPortale => (_config["Condizioni:UrlPortale"] is { Length: > 0 } u ? u
        : _ambiente.IsDevelopment() ? "http://localhost:5081" : "https://portale.mare-a.com").TrimEnd('/');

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
        IReadOnlyList<SedePortale> SediAttive, bool Abilitato, string? MotivoNonAbilitato, bool PasswordPersonale, DateTime? PasswordDal,
        IReadOnlyList<string> EmailMascherate, string UrlPortale);

    private static IReadOnlyList<string> EmailUtili(ClientePortaleArcLab c) => MotoreClientiPerServizio.EmailUtilizzabili(new[] { c.Email });

    private async Task<ClientePortaleArcLab?> ClienteAsync(int id, CancellationToken ct) =>
        (await IndiceAsync(ct)).FirstOrDefault(v => v.Cliente.IdCliente == id)?.Cliente;

    /// <summary>Scheda del cliente: mostra il codice, quindi ogni apertura va nell'audit.</summary>
    public async Task<Scheda?> SchedaAsync(int id, CancellationToken ct)
    {
        var c = await ClienteAsync(id, ct);
        if (c is null) return null;
        var dal = await RipristinoCredenzialiPortale.PasswordPersonaleDalAsync(_ctx, id, ct);
        string? motivo = c.CodiceCliente is null ? "Il cliente non ha il codice cliente in ArcLab: non può entrare nel portale."
            : c.PartitaIva is null && dal is null ? "Il cliente non ha la partita IVA in ArcLab né una password personale: non può entrare nel portale."
            : !c.Attivo ? "Attenzione: il cliente non è attivo in ArcLab, ma il portale lo lascia entrare lo stesso."
            : null;
        var abilitato = c.CodiceCliente is not null && (c.PartitaIva is not null || dal is not null);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.codiceportale.visualizzato", EsitoOperazione.Successo, "ClienteArcLab",
            id.ToString(), new { c.CodiceCliente, c.RagioneSociale }, ct);
        return new Scheda(c.IdCliente, c.CodiceCliente, c.RagioneSociale, c.PartitaIva, c.CodiceFiscale, c.Attivo,
            c.Sedi.Where(s => s.Attiva).ToList(), abilitato, motivo, dal is not null, dal,
            EmailUtili(c).Select(RicercaClientiPortale.MascheraEmail).ToList(), UrlPortale);
    }

    /// <summary>Invia il codice all'email del cliente in ArcLab (non PEC). Restituisce il messaggio per la pagina.</summary>
    public async Task<(bool Ok, string Messaggio)> InviaCodiceAsync(int id, CancellationToken ct)
    {
        var c = await ClienteAsync(id, ct);
        if (c is null) return (false, "Cliente non trovato.");
        if (c.CodiceCliente is null) return (false, "Il cliente non ha il codice cliente in ArcLab.");
        var email = EmailUtili(c);
        if (email.Count == 0) return (false, "Il cliente non ha un'email valida (non PEC) in ArcLab: aggiornala in ArcLab, poi riprova.");
        var personale = await RipristinoCredenzialiPortale.PasswordPersonaleDalAsync(_ctx, id, ct) is not null;
        var mascherate = email.Select(RicercaClientiPortale.MascheraEmail).ToList();
        try
        {
            await _email.InviaAsync(email, "MARE.A – codice cliente per il portale", Testo(c, personale), ct);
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

    /// <summary>Testo breve dell'email: codice cliente, indirizzo del portale e istruzioni. Mai password né partita IVA.</summary>
    public string Testo(ClientePortaleArcLab c, bool passwordPersonale)
    {
        var h = (string? s) => WebUtility.HtmlEncode(s ?? "");
        var password = passwordPersonale
            ? "la password personale che avete scelto"
            : "la partita IVA della vostra azienda";
        return $"""
            <p>Gentile cliente {h(c.RagioneSociale)},</p>
            <p>ecco come entrare nel portale clienti di MARE.A, dove trovate rapporti di prova e documenti:</p>
            <ul>
              <li>Indirizzo: <a href="{h(UrlPortale)}">{h(UrlPortale)}</a></li>
              <li>Codice cliente: <strong>{h(c.CodiceCliente)}</strong></li>
              <li>Password: {password}</li>
            </ul>
            <p>Se non riuscite a entrare chiamateci al {TelefonoMarea}. Se non avete chiesto voi questo messaggio, potete ignorarlo.</p>
            <p>MARE.A srl</p>
            """;
    }

    public async Task<(bool Ok, string Messaggio)> RipristinaAsync(int id, string? ip, string? ua, CancellationToken ct)
    {
        var c = await ClienteAsync(id, ct);
        if (c is null) return (false, "Cliente non trovato.");
        var operatore = _utente.NomeCompleto ?? _utente.Email;
        var fatto = await RipristinoCredenzialiPortale.EseguiAsync(_ctx, id, c.CodiceCliente, ip, ua, operatore + " (LaboratorioAI)", ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.codiceportale.ripristino", fatto ? EsitoOperazione.Successo : EsitoOperazione.Errore,
            "ClienteArcLab", id.ToString(), new { c.CodiceCliente, Ripristinato = fatto }, ct);
        return fatto
            ? (true, "Credenziali originali ripristinate: il cliente entra di nuovo con il codice cliente e la partita IVA.")
            : (false, "Il cliente entra già con la partita IVA: non c'è niente da ripristinare.");
    }
}
