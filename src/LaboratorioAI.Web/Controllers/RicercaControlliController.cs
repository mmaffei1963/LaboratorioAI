using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// 21/12/2026 (definizione-ricerca-controlli-parametri.md): ricerca dei controlli ArcLab attivi anche dai parametri,
/// comune a Preventivi, Preventivi consulenza e Proposta controlli.
/// </summary>
[RichiedeUnoDeiPermessi(Permessi.PreventiviGestione, Permessi.PreventiviConsulenza, Permessi.ControlliProponi)]
public class RicercaControlliController : Controller
{
    private readonly ServizioRicercaControlli _ricerca;
    public RicercaControlliController(ServizioRicercaControlli ricerca) => _ricerca = ricerca;

    [HttpGet("api/controlli-ricerca")]
    public async Task<IActionResult> Cerca(string? q, int? massimo, CancellationToken ct) =>
        Json(await _ricerca.CercaAsync(q, Math.Clamp(massimo ?? 30, 1, 100), ct));
}
