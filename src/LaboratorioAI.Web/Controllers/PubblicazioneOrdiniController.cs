using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// 20/12/2026 (Mirko): Ordini di accettazione nel portale in modo manuale (definizione-pubblicazione-portale.md).
/// Pubblica / ripubblica / ritira (permesso ordini.pubblica); controllo «modificato dopo la pubblicazione», storico e PDF
/// delle versioni anche per chi gestisce gli Ordini.
/// </summary>
public class PubblicazioneOrdiniController : Controller
{
    /// <summary>Lotti al massimo per chiamata nella pubblicazione di tutti i lotti pronti (la pagina li manda a blocchi).</summary>
    public const int MassimoBlocco = 10;

    private readonly ServizioPubblicazioneOrdini _servizio;

    public PubblicazioneOrdiniController(ServizioPubblicazioneOrdini servizio) => _servizio = servizio;

    public record RichiestaLotti(List<int>? IdLotti);
    public record RichiestaRitiro(string? Motivo);

    [HttpPost("api/ordini-accettazione/portale/modificati")]
    [RichiedeUnoDeiPermessi(Permessi.OrdiniAccettazioneGestione, Permessi.OrdiniPubblica)]
    public async Task<IActionResult> Modificati([FromBody] RichiestaLotti req, CancellationToken ct) =>
        Json(await _servizio.ModificatiAsync(req.IdLotti ?? new(), ct));

    [HttpGet("api/ordini-accettazione/{idLotto:int}/portale")]
    [RichiedeUnoDeiPermessi(Permessi.OrdiniAccettazioneGestione, Permessi.OrdiniPubblica)]
    public async Task<IActionResult> Storico(int idLotto, CancellationToken ct) =>
        Json((await _servizio.StoricoAsync(idLotto, ct)).Select(v => new
        {
            id = v.IdPubblicazioneOrdine, v.Versione, v.CodLotto, v.NumeroCampioni,
            data = DateTime.SpecifyKind(v.DataPubblicazione, DateTimeKind.Utc), da = v.PubblicatoDa,
            v.Ritirato, dataRitiro = v.DataRitiro is DateTime d ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : (DateTime?)null,
            v.RitiratoDa, v.MotivoRitiro
        }));

    /// <summary>PDF fisso di una versione pubblicata, aperto nel browser.</summary>
    [HttpGet("api/ordini-accettazione/portale/versioni/{id:int}/pdf")]
    [RichiedeUnoDeiPermessi(Permessi.OrdiniAccettazioneGestione, Permessi.OrdiniPubblica)]
    public async Task<IActionResult> Pdf(int id, [FromServices] LaboratorioAI.Dati.LaboratorioAI.ContestoLaboratorioAI ctx, CancellationToken ct)
    {
        var v = await ctx.PubblicazioniOrdiniPortale.FindAsync(new object[] { id }, ct);
        if (v is null || !System.IO.File.Exists(v.PercorsoFile)) return NotFound("PDF non trovato nella cartella degli Ordini pubblicati.");
        Response.Headers.ContentDisposition = $"inline; filename=\"{v.NomeFile}\"";
        return File(await System.IO.File.ReadAllBytesAsync(v.PercorsoFile, ct), "application/pdf");
    }

    [HttpPost("api/ordini-accettazione/{idLotto:int}/pubblica")]
    [RichiedePermesso(Permessi.OrdiniPubblica)]
    public async Task<IActionResult> Pubblica(int idLotto, CancellationToken ct)
    {
        var e = await _servizio.PubblicaAsync(idLotto, ancheSeUguale: true, ct);
        if (e.Errore is not null) return BadRequest(new { messaggio = e.Errore });
        return Json(new { messaggio = $"Lotto {e.Riga!.CodLotto}: pubblicato nel portale (versione {e.Riga.Versione})." });
    }

    [HttpPost("api/ordini-accettazione/{idLotto:int}/ritira")]
    [RichiedePermesso(Permessi.OrdiniPubblica)]
    public async Task<IActionResult> Ritira(int idLotto, [FromBody] RichiestaRitiro req, CancellationToken ct)
    {
        var e = await _servizio.RitiraAsync(idLotto, req.Motivo, ct);
        if (e.Errore is not null) return BadRequest(new { messaggio = e.Errore });
        return Json(new { messaggio = $"Lotto {e.Riga!.CodLotto}: ritirato dal portale." });
    }

    /// <summary>Lotti pronti del periodo che il cliente oggi non vede, per «Pubblica tutti i lotti pronti».</summary>
    [HttpGet("api/ordini-accettazione/portale/da-pubblicare")]
    [RichiedePermesso(Permessi.OrdiniPubblica)]
    public async Task<IActionResult> DaPubblicare([FromQuery] DateTime? dal, [FromQuery] DateTime? al, CancellationToken ct)
    {
        if (dal is null) return BadRequest(new { messaggio = "Indica la data «dal»." });
        var fine = al ?? DateTime.Today;
        if (fine > DateTime.Today) fine = DateTime.Today;
        var lotti = await _servizio.DaPubblicareAsync(dal.Value, fine, ct);
        return Json(new
        {
            cartella = await _servizio.CartellaAsync(ct),
            lotti = lotti.Select(l => new { l.IdLotto, l.CodLotto, l.Cliente })
        });
    }

    /// <summary>Pubblica un blocco di lotti (al massimo 10). I lotti già visibili con gli stessi dati si saltano.</summary>
    [HttpPost("api/ordini-accettazione/portale/pubblica-blocco")]
    [RichiedePermesso(Permessi.OrdiniPubblica)]
    public async Task<IActionResult> PubblicaBlocco([FromBody] RichiestaLotti req, CancellationToken ct)
    {
        var ids = (req.IdLotti ?? new()).Distinct().Take(MassimoBlocco).ToList();
        var esiti = new List<object>();
        foreach (var id in ids)
        {
            try
            {
                var e = await _servizio.PubblicaAsync(id, ancheSeUguale: false, ct);
                esiti.Add(new { idLotto = id, ok = e.Errore is null, saltato = e.NessunCambio, messaggio = e.Errore });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                esiti.Add(new { idLotto = id, ok = false, saltato = false, messaggio = $"Lotto {id}: errore ({ex.Message})" });
            }
        }
        return Json(esiti);
    }
}
