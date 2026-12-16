using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Ricerche → «Codice cliente portale» (16/12/2026): trovare il codice di un cliente che telefona, mandarglielo all'email
/// registrata in ArcLab e, se serve, ripristinare le credenziali originali. ArcLab in sola lettura; la password non si vede mai.
/// </summary>
[RichiedePermesso(Permessi.ClientiCodicePortale)]
public class CodicePortaleController : Controller
{
    private readonly ServizioCodicePortale _servizio;

    public CodicePortaleController(ServizioCodicePortale servizio) => _servizio = servizio;

    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();
    private string? Agente => Request.Headers.UserAgent.FirstOrDefault();

    [HttpGet("/CodicePortale")]
    public IActionResult Index() => View();

    [HttpGet("api/codice-portale/cerca")]
    public async Task<IActionResult> Cerca(string? q, CancellationToken ct) => Ok(await _servizio.CercaAsync(q, ct));

    [HttpGet("api/codice-portale/{id:int}")]
    public async Task<IActionResult> Scheda(int id, CancellationToken ct) =>
        await _servizio.SchedaAsync(id, ct) is { } s ? Ok(s) : NotFound(new { messaggio = "Cliente non trovato in ArcLab." });

    [HttpPost("api/codice-portale/{id:int}/invia")]
    public async Task<IActionResult> Invia(int id, CancellationToken ct)
    {
        var (ok, messaggio) = await _servizio.InviaCodiceAsync(id, ct);
        return ok ? Ok(new { messaggio }) : BadRequest(new { messaggio });
    }

    [HttpPost("api/codice-portale/{id:int}/ripristina")]
    public async Task<IActionResult> Ripristina(int id, CancellationToken ct)
    {
        var (ok, messaggio) = await _servizio.RipristinaAsync(id, Ip, Agente, ct);
        return ok ? Ok(new { messaggio }) : BadRequest(new { messaggio });
    }
}
