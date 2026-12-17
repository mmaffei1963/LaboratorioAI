using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.ClientiPortale;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Ricerche → «Codice cliente portale» (16/12/2026): quando un cliente telefona e chiede il codice per entrare nel portale.
/// ArcLab in sola lettura (letto ogni 10 minuti). Ogni apertura della scheda (= visualizzazione del codice) e ogni invio vanno
/// nell'audit. L'email segue la deviazione di prova fuori dalla produzione.
/// 16/12/2026 (sera): il portale dei clienti è quello Palomar: indirizzo e Rispondi-a in appsettings (sezione CodicePortale);
/// tolti stato della password e ripristino, che riguardano il portale di LaboratorioAI (il ripristino lì resta nella parte operatore).
/// 17/12/2026: clienti con P.IVA segnaposto (associazioni, A.S.D.: «99999999999», tutte 0, non di 11 cifre): si mostra il C.F.
/// (ArcLab, altrimenti anagrafica AZW). Poi (risposta di refertazione): la password Palomar è il valore esatto del campo P.IVA,
/// quindi la scheda e l'email lo scrivono per esteso; avviso e invio sospeso restano solo se il campo P.IVA è vuoto.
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
    private readonly ContestoLaboratorioAI _ctx;

    public ServizioCodicePortale(IRepositoryClientiPortale arclab, IMemoryCache cache, IServizioAudit audit, IServizioEmail email, IConfiguration config,
        ContestoLaboratorioAI ctx)
    {
        _arclab = arclab; _cache = cache; _audit = audit; _email = email; _config = config; _ctx = ctx;
    }

    /// <summary>Indirizzo del portale clienti Palomar (appsettings CodicePortale:UrlPortale); null se manca.</summary>
    public string? UrlPortale => _config["CodicePortale:UrlPortale"] is { Length: > 0 } u ? u.Trim() : null;

    /// <summary>Indirizzo per le risposte e per le richieste di ripristino (appsettings CodicePortale:RispondiA); null se manca.</summary>
    public string? RispondiA => _config["CodicePortale:RispondiA"] is { Length: > 0 } r ? r.Trim() : null;

    private async Task<IReadOnlyList<RicercaClientiPortale.Voce>> IndiceAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(Chiave, out IReadOnlyList<RicercaClientiPortale.Voce>? i) && i is not null) return i;
        // 17/12/2026: il C.F. in ArcLab è quasi sempre vuoto: se manca si prende dall'anagrafica AZW (copia notturna, stesso codice cliente).
        var cfAzw = (await _ctx.AzwClienti.AsNoTracking().Where(c => c.CodiceFiscale != null && c.CodiceFiscale != "")
                .Select(c => new { c.CodiceCliente, c.CodiceFiscale }).ToListAsync(ct))
            .GroupBy(c => c.CodiceCliente.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().CodiceFiscale, StringComparer.OrdinalIgnoreCase);
        var clienti = (await _arclab.TuttiAsync(ct)).Select(c => c with
        {
            CodiceFiscale = PartitaIvaSegnaposto.CodiceFiscale(c.CodiceFiscale,
                c.CodiceCliente is { } cod && cfAzw.TryGetValue(cod.Trim(), out var x) ? x : null)
        });
        i = RicercaClientiPortale.Indicizza(clienti);
        _cache.Set(Chiave, i, Durata);
        return i;
    }

    /// <summary>Suggerimento: senza codice cliente (il codice si vede solo aprendo la scheda, che va nell'audit).</summary>
    public sealed record Suggerimento(int IdCliente, string RagioneSociale, string? PartitaIva, bool Attivo, string? Comuni,
        string? CodiceFiscale, bool PartitaIvaAssente);

    public async Task<IReadOnlyList<Suggerimento>> CercaAsync(string? testo, CancellationToken ct) =>
        RicercaClientiPortale.Cerca(await IndiceAsync(ct), testo)
            .Select(c => new Suggerimento(c.IdCliente, c.RagioneSociale, c.PartitaIva, c.Attivo,
                string.Join(", ", c.Sedi.Where(s => s.Attiva && s.Comune is not null).Select(s => s.Comune!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(3)),
                c.CodiceFiscale, PartitaIvaSegnaposto.E(c.PartitaIva)))
            .ToList();

    public sealed record Scheda(int IdCliente, string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? CodiceFiscale, bool Attivo,
        IReadOnlyList<SedePortale> SediAttive, string? Avviso, IReadOnlyList<string> EmailMascherate, string? UrlPortale, string? RispondiA,
        bool PartitaIvaAssente, string? InvioSospeso, string? PasswordIniziale);

    private static IReadOnlyList<string> EmailUtili(ClientePortaleArcLab c) => MotoreClientiPerServizio.EmailUtilizzabili(new[] { c.Email });

    private async Task<ClientePortaleArcLab?> ClienteAsync(int id, CancellationToken ct) =>
        (await IndiceAsync(ct)).FirstOrDefault(v => v.Cliente.IdCliente == id)?.Cliente;

    /// <summary>Scheda del cliente: mostra il codice, quindi ogni apertura va nell'audit.</summary>
    public async Task<Scheda?> SchedaAsync(int id, CancellationToken ct)
    {
        var c = await ClienteAsync(id, ct);
        if (c is null) return null;
        var pivaAssente = PartitaIvaSegnaposto.E(c.PartitaIva);
        var pivaVuota = PartitaIvaSegnaposto.Vuota(c.PartitaIva);
        var avvisi = new List<string>();
        if (c.CodiceCliente is null) avvisi.Add("Il cliente non ha il codice cliente in ArcLab.");
        if (pivaVuota) avvisi.Add(PartitaIvaSegnaposto.Avviso);
        var avviso = avvisi.Count == 0 ? null : string.Join(" ", avvisi);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.codiceportale.visualizzato", EsitoOperazione.Successo, "ClienteArcLab",
            id.ToString(), new { c.CodiceCliente, c.RagioneSociale }, ct);
        return new Scheda(c.IdCliente, c.CodiceCliente, c.RagioneSociale, c.PartitaIva, c.CodiceFiscale, c.Attivo,
            c.Sedi.Where(s => s.Attiva).ToList(), avviso, EmailUtili(c).Select(RicercaClientiPortale.MascheraEmail).ToList(), UrlPortale, RispondiA,
            pivaAssente, pivaVuota ? PartitaIvaSegnaposto.InvioSospeso : null, PartitaIvaSegnaposto.PasswordDaMostrare(c.PartitaIva));
    }

    /// <summary>Invia il codice all'email del cliente in ArcLab (non PEC). Restituisce il messaggio per la pagina.</summary>
    public async Task<(bool Ok, string Messaggio)> InviaCodiceAsync(int id, CancellationToken ct)
    {
        var c = await ClienteAsync(id, ct);
        if (c is null) return (false, "Cliente non trovato.");
        if (c.CodiceCliente is null) return (false, "Il cliente non ha il codice cliente in ArcLab.");
        // 17/12/2026: invio spento solo se il campo P.IVA è vuoto (per i segnaposto la password è il valore del campo).
        if (PartitaIvaSegnaposto.Vuota(c.PartitaIva)) return (false, PartitaIvaSegnaposto.InvioSospeso);
        var email = EmailUtili(c);
        if (email.Count == 0) return (false, "Il cliente non ha un'email valida (non PEC) in ArcLab: aggiornala in ArcLab, poi riprova.");
        if (UrlPortale is not { } url || RispondiA is not { } rispondiA)
            return (false, "Manca l'impostazione CodicePortale:UrlPortale o CodicePortale:RispondiA: avvisa chi gestisce il programma.");
        var mascherate = email.Select(RicercaClientiPortale.MascheraEmail).ToList();
        try
        {
            await _email.InviaConAllegatiAsync(email, EmailCodicePortale.Oggetto, EmailCodicePortale.Testo(c.RagioneSociale, c.CodiceCliente, url, rispondiA, c.PartitaIva),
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
