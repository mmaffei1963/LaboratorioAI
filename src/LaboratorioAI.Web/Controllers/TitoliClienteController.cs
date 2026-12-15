using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.TitoliCliente;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Commerciale → Titoli per il cliente (10/12/2026, docs/definizioni/analisi-titoli-cliente-controlli.md): glossario dei parametri
/// e delle matrici, proposte di titolo (regole + AI a lotti), conferme. In ArcLab non si scrive nulla; nessuna cancellazione.
/// </summary>
[RichiedePermesso(Permessi.TitoliClienteControlli)]
public class TitoliClienteController : Controller
{
    private readonly ServizioTitoliCliente _servizio;
    private readonly IWebHostEnvironment _ambiente;

    public TitoliClienteController(ServizioTitoliCliente servizio, IWebHostEnvironment ambiente)
    {
        _servizio = servizio; _ambiente = ambiente;
    }

    [HttpGet("/TitoliCliente")]
    public IActionResult Index()
    {
        ViewData["Prova"] = !_ambiente.IsProduction();
        return View();
    }

    /// <summary>Data UTC letta dal database (Kind non specificato) marcata come UTC: nel JSON esce con «Z» (14/12/2026).</summary>
    private static DateTime? Utc(DateTime? d) => d is DateTime x ? DateTime.SpecifyKind(x, DateTimeKind.Utc) : null;

    private static object Esiti(IEnumerable<EsitoVerifica> esiti) =>
        esiti.Select(e => new { errore = e.Gravita == GravitaVerifica.Errore, messaggio = e.Messaggio });

    // ── Titoli ──
    [HttpGet("api/titoli-cliente/titoli")]
    public async Task<IActionResult> Titoli(bool rileggi, CancellationToken ct)
    {
        var righe = await _servizio.ElencoAsync(rileggi, ct);
        return Json(righe.Select(r => new
        {
            r.IdControllo, r.TitoloArcLab, r.Campioni2Anni, r.MatriceArcLab, r.Matrice, r.Stato, r.Motivi, r.TitoloProposto, r.Stile, r.Origine,
            Esiti = Esiti(r.Esiti), r.Confermabile, r.TitoloConfermato, r.ConfermatoDa, DataConferma = Utc(r.DataConferma), r.MancaGlossario, r.TitoloAlCliente,
            r.Parametri,   // 14/12/2026: parametri accanto al titolo
            r.MatriceCambiata, r.TitoloPrecedente   // 15/12/2026: filtro «Matrice cambiata» e titoli riproposti
        }));
    }

    public sealed record RichiestaIds(List<int>? Ids);
    public sealed record RichiestaTitolo(string? Titolo);

    [HttpPost("api/titoli-cliente/conferma")]
    public async Task<IActionResult> Conferma([FromBody] RichiestaIds req, CancellationToken ct)
    {
        var ids = req.Ids ?? [];
        if (ids.Count == 0) return BadRequest(new { messaggio = "Nessun controllo selezionato." });
        var e = await _servizio.ConfermaAsync(ids, ct);
        return Json(new { riusciti = e.Riusciti, errori = e.Errori });
    }

    // 15/12/2026: «Riproponi i selezionati» (titoli confermati con la matrice cambiata).
    [HttpPost("api/titoli-cliente/riproponi")]
    public async Task<IActionResult> Riproponi([FromBody] RichiestaIds req, CancellationToken ct)
    {
        var ids = req.Ids ?? [];
        if (ids.Count == 0) return BadRequest(new { messaggio = "Nessun controllo selezionato." });
        var e = await _servizio.RiproponiAsync(ids, ct);
        return Json(new { riusciti = e.Riusciti, errori = e.Errori });
    }

    [HttpPost("api/titoli-cliente/{id:int}/verifica")]
    public async Task<IActionResult> Verifica(int id, [FromBody] RichiestaTitolo req, CancellationToken ct) =>
        Json(Esiti(await _servizio.VerificaAsync(id, req.Titolo ?? "", ct)));

    [HttpPost("api/titoli-cliente/{id:int}/modifica")]
    public async Task<IActionResult> Modifica(int id, [FromBody] RichiestaTitolo req, CancellationToken ct)
    {
        var (ok, esiti) = await _servizio.ModificaEConfermaAsync(id, req.Titolo ?? "", ct);
        return ok ? Json(new { ok, esiti = Esiti(esiti) }) : BadRequest(new { messaggio = "Il titolo non passa i controlli: correggilo.", esiti = Esiti(esiti) });
    }

    [HttpPost("api/titoli-cliente/{id:int}/automatico")]
    public async Task<IActionResult> Automatico(int id, CancellationToken ct) =>
        await _servizio.RiportaAutomaticoAsync(id, ct) ? Json(new { ok = true }) : NotFound(new { messaggio = "Nessun titolo da riportare all'automatico." });

    // ── Glossario ──
    [HttpGet("api/titoli-cliente/glossario/parametri")]
    public async Task<IActionResult> GlossarioParametri(int piuUsati, CancellationToken ct) =>
        Json(await _servizio.GlossarioParametriAsync(piuUsati, ct));

    [HttpPost("api/titoli-cliente/glossario/parametri")]
    public async Task<IActionResult> ConfermaParametri([FromBody] List<ServizioTitoliCliente.VoceParametroDaSalvare>? voci, CancellationToken ct)
    {
        if (voci is null || voci.Count == 0) return BadRequest(new { messaggio = "Nessuna voce da confermare." });
        var e = await _servizio.ConfermaParametriAsync(voci, ct);
        return Json(new { riusciti = e.Riusciti, errori = e.Errori });
    }

    [HttpGet("api/titoli-cliente/glossario/matrici")]
    public async Task<IActionResult> GlossarioMatrici(int piuUsati, CancellationToken ct) =>
        Json(await _servizio.GlossarioMatriciAsync(piuUsati, ct));

    [HttpPost("api/titoli-cliente/glossario/matrici")]
    public async Task<IActionResult> ConfermaMatrici([FromBody] List<ServizioTitoliCliente.VoceMatriceDaSalvare>? voci, CancellationToken ct)
    {
        if (voci is null || voci.Count == 0) return BadRequest(new { messaggio = "Nessuna voce da confermare." });
        var e = await _servizio.ConfermaMatriciAsync(voci, ct);
        return Json(new { riusciti = e.Riusciti, errori = e.Errori });
    }

    [HttpPost("api/titoli-cliente/glossario/matrici/{id:int}/disattiva")]
    public async Task<IActionResult> DisattivaMatrice(int id, CancellationToken ct) =>
        await _servizio.DisattivaMatriceAsync(id, ct) ? Json(new { ok = true }) : NotFound(new { messaggio = "Voce non trovata." });

    // ── Invii all'AI ──
    private static TipoGenerazioneTitoli? Tipo(string? tipo) => tipo switch
    {
        "glossario" => TipoGenerazioneTitoli.Glossario, "titoli" => TipoGenerazioneTitoli.Titoli, _ => null
    };

    [HttpGet("api/titoli-cliente/stima")]
    public async Task<IActionResult> Stima(string? tipo, int piuUsati, CancellationToken ct)
    {
        if (Tipo(tipo) is not { } t) return BadRequest(new { messaggio = "Tipo non valido." });
        return Json(await _servizio.StimaAsync(t, piuUsati, ct));
    }

    public sealed record RichiestaAvvio(string? Tipo, int PiuUsati);

    [HttpPost("api/titoli-cliente/avvia")]
    public async Task<IActionResult> Avvia([FromBody] RichiestaAvvio req, CancellationToken ct)
    {
        if (Tipo(req.Tipo) is not { } t) return BadRequest(new { messaggio = "Tipo non valido." });
        try
        {
            var g = await _servizio.AvviaAsync(t, req.PiuUsati, ct);
            return Json(new { g.IdGenerazione, g.Esito });
        }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException)
        {
            return BadRequest(new { messaggio = ex.Message });
        }
    }

    [HttpGet("api/titoli-cliente/invii")]
    public async Task<IActionResult> Invii(CancellationToken ct) => Json((await _servizio.InviiAsync(ct)).Select(g => new
    {
        g.IdGenerazione, Tipo = g.Tipo == TipoGenerazioneTitoli.Glossario ? "Glossario" : "Titoli", g.Modello,
        Stato = g.Stato switch { StatoGenerazioneTitoli.InCorso => "In corso", StatoGenerazioneTitoli.Completata => "Completata", StatoGenerazioneTitoli.Annullata => "Annullata", _ => "Errore" },
        g.NumeroControlli, g.NumeroRichieste, g.NumeroRiusciti, g.NumeroScartati, g.CostoStimatoUsd, g.CostoUsd, g.Esito, g.NomeUtente,
        // 14/12/2026: nel database le date sono UTC; con «Z» il browser le mostra in ora italiana (prima 20:59 invece di 21:59)
        DataInvio = Utc(g.DataInvio), DataFine = Utc(g.DataFine),
        // 14/12/2026: «Rileggi risposte» per gli invii completati di cui Anthropic conserva ancora le risposte
        Rileggibile = g.Stato is (StatoGenerazioneTitoli.Completata or StatoGenerazioneTitoli.Errore) && g.IdLottoAnthropic != null
                      && g.DataInvio >= DateTime.UtcNow.AddDays(-ServizioTitoliCliente.GiorniRisposteRileggibili)
    }));

    [HttpPost("api/titoli-cliente/invii/{id:int}/controlla")]
    public async Task<IActionResult> Controlla(int id, [FromServices] LaboratorioAI.Dati.LaboratorioAI.ContestoLaboratorioAI ctx, CancellationToken ct)
    {
        var g = await ctx.GenerazioniTitoli.FindAsync([id], ct);
        if (g is null) return NotFound(new { messaggio = "Invio non trovato." });
        try { await _servizio.ControllaAsync(g, ct); }
        // 15/12/2026: qualsiasi errore torna come messaggio leggibile (prima un errore di salvataggio dava 500 e la pagina «Errore»)
        catch (Exception ex) when (ex is not OperationCanceledException) { return BadRequest(new { messaggio = g.Esito ?? ex.Message }); }
        return Json(new { g.Esito });
    }

    /// <summary>14/12/2026: rilegge le risposte già pagate di un invio completato e salva le proposte mancanti (nessun nuovo invio).</summary>
    [HttpPost("api/titoli-cliente/invii/{id:int}/rileggi")]
    public async Task<IActionResult> Rileggi(int id, [FromServices] LaboratorioAI.Dati.LaboratorioAI.ContestoLaboratorioAI ctx, CancellationToken ct)
    {
        var g = await ctx.GenerazioniTitoli.FindAsync([id], ct);
        if (g is null) return NotFound(new { messaggio = "Invio non trovato." });
        try { return Json(new { esito = await _servizio.RileggiAsync(g, ct) }); }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException) { return BadRequest(new { messaggio = ex.Message }); }
    }
}
