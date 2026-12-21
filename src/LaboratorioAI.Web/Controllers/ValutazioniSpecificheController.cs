using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// 21/12/2026 — Clienti per servizio → scheda «Valutazioni specifiche» (richiesta di Selene;
/// docs/definizioni/definizione-valutazioni-specifiche.md). Stesso permesso della pagina. ArcLab e AZW in sola lettura.
/// </summary>
[RichiedePermesso(Permessi.ClientiPerServizio)]
public class ValutazioniSpecificheController : Controller
{
    private readonly ServizioValutazioniSpecifiche _servizio;

    public ValutazioniSpecificheController(ServizioValutazioniSpecifiche servizio) => _servizio = servizio;

    // Elenco grande (800 clienti × 17 tipi): i campi vuoti non si mandano.
    private static readonly JsonSerializerOptions SenzaVuoti = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private static int Mesi(int? mesi) => MotoreClientiPerServizio.PeriodoValido(mesi);

    [HttpGet("api/clienti-servizio/valutazioni")]
    public async Task<IActionResult> Elenco(int? mesi, string? consulente, string? testo, int? idTipo, int? anno, string? stato, int? idCliente, CancellationToken ct)
    {
        var e = await _servizio.ElencoAsync(new ServizioValutazioniSpecifiche.Filtri(Mesi(mesi), consulente, testo, idTipo, anno, stato, idCliente), ct);
        return new JsonResult(new
        {
            clienti = e.Clienti,
            riepilogo = new
            {
                anni = e.Riepilogo.Anni,
                tipi = e.Riepilogo.Tipi,
                conteggi = e.Riepilogo.Conteggi
            },
            tipi = e.Tipi,
            consulenti = e.Consulenti,
            dal = e.Dal,
            stati = new[]
            {
                ValutazioniSpecifiche.StatoScaduta, ValutazioniSpecifiche.StatoQuestAnno, ValutazioniSpecifiche.StatoInRegola,
                ValutazioniSpecifiche.StatoSenzaData, ValutazioniSpecifiche.StatoSenzaPeriodicita, ValutazioniSpecifiche.StatoNonDovuta
            }
        }, SenzaVuoti);
    }

    [HttpPost("api/clienti-servizio/valutazioni/salva")]
    public async Task<IActionResult> Salva([FromBody] ServizioValutazioniSpecifiche.DatiValutazione d, CancellationToken ct) =>
        await _servizio.SalvaAsync(d, "clienti.valutazioni.modifica", ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    public sealed record RichiestaDvr(int IdCliente, List<int>? IdTipi);

    /// <summary>Azione rapida: le valutazioni spuntate sono «comprese nel DVR».</summary>
    [HttpPost("api/clienti-servizio/valutazioni/dvr")]
    public async Task<IActionResult> CompreseNelDvr([FromBody] RichiestaDvr req, CancellationToken ct)
    {
        var (n, err) = await _servizio.CompreseNelDvrAsync(req.IdCliente, req.IdTipi ?? new(), ct);
        return err is not null ? BadRequest(new { messaggio = err }) : Json(new { modificate = n });
    }

    // ── Tipi ──
    [HttpGet("api/clienti-servizio/valutazioni/tipi")]
    public async Task<IActionResult> Tipi(CancellationToken ct) => Json(await _servizio.TipiAsync(ct));

    [HttpPost("api/clienti-servizio/valutazioni/tipi")]
    public async Task<IActionResult> SalvaTipo(int? id, [FromBody] ServizioValutazioniSpecifiche.DatiTipo d, CancellationToken ct)
    {
        try
        {
            return await _servizio.SalvaTipoAsync(id, d, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });
        }
        catch (KeyNotFoundException) { return NotFound(new { messaggio = "Tipo non trovato." }); }
    }

    [HttpPost("api/clienti-servizio/valutazioni/tipi/{id:int}/attivo")]
    public async Task<IActionResult> AttivaTipo(int id, bool attivo, CancellationToken ct) =>
        await _servizio.AttivaTipoAsync(id, attivo, ct) ? Json(new { ok = true }) : NotFound(new { messaggio = "Tipo non trovato." });

    // ── Excel da compilare e import con anteprima ──
    [HttpGet("/ClientiPerServizio/ValutazioniExcel")]
    public async Task<IActionResult> Excel(int? mesi, string? consulente, string? testo, int? idCliente, CancellationToken ct)
    {
        var file = await _servizio.ExcelDaCompilareAsync(Mesi(mesi), consulente, ct, testo, idCliente);
        var chi = string.IsNullOrWhiteSpace(consulente) ? "tutti" : string.Concat(consulente.Split(Path.GetInvalidFileNameChars())).Replace(' ', '_');
        return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Valutazioni_da_compilare_{chi}_{DateTime.Today:yyyyMMdd}.xlsx");
    }

    [HttpPost("api/clienti-servizio/valutazioni/anteprima")]
    [RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> Anteprima(IFormFile? file, int? mesi, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { messaggio = "Scegli il file Excel compilato." });
        await using var s = file.OpenReadStream();
        using var ms = new MemoryStream();
        await s.CopyToAsync(ms, ct);
        ms.Position = 0;
        var e = await _servizio.AnteprimaAsync(ms, Mesi(mesi), ct);
        return Json(new { modifiche = e.Modifiche, errori = e.Errori });
    }

    [HttpPost("api/clienti-servizio/valutazioni/importa")]
    public async Task<IActionResult> Importa([FromBody] List<ValutazioniSpecifiche.ModificaImport>? modifiche, int? mesi, CancellationToken ct)
    {
        if (modifiche is null || modifiche.Count == 0) return BadRequest(new { messaggio = "Nessuna modifica da salvare." });
        var (n, errori) = await _servizio.ImportaAsync(modifiche, Mesi(mesi), ct);
        return Json(new { salvate = n, errori });
    }
}
