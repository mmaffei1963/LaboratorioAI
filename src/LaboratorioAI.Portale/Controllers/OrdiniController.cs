using LaboratorioAI.Core.PubblicazionePortale;
using LaboratorioAI.Portale.Autenticazione;
using LaboratorioAI.Portale.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Portale.Controllers;

/// <summary>
/// Ordini di accettazione (18/11/2026): lotti ricevuti del cliente e PDF dell'Ordine. Il cliente vede solo i suoi lotti
/// (vincolo dalla sessione, anche sul PDF); l'operatore sceglie il cliente.
/// </summary>
[ApiController]
[Route("api/ordini")]
[RichiedeSessione]
[SezionePortale(SezioniPortale.Ordini)]   // 20/12/2026: Pubblicazione nel portale
public class OrdiniController : ControllerBase
{
    private readonly ServizioOrdiniPortale _servizio;
    private readonly IContestoSessione _sessione;

    public OrdiniController(ServizioOrdiniPortale servizio, IContestoSessione sessione)
    {
        _servizio = servizio;
        _sessione = sessione;
    }

    private int? ClienteDaUsare(int? richiesto) => _sessione.Operatore ? richiesto : _sessione.IdCliente;

    [HttpGet]
    public async Task<IActionResult> Lotti(int? idCliente, DateTime? dal, DateTime? al, int? idInsediamento, string? lotto, CancellationToken ct)
    {
        if (ClienteDaUsare(idCliente) is not int id)
            return BadRequest(new { messaggio = "Scegli un cliente per vedere i suoi Ordini di accettazione." });
        var lotti = await _servizio.LottiAsync(id, dal, al, idInsediamento, lotto, ct);
        return Ok(lotti.Select(l => new
        {
            l.IdLotto, l.CodLotto, DataRicezione = l.DataRicezione?.ToString("dd/MM/yyyy"), l.Insediamento, l.InsediamentoCitta,
            l.NumeroCampioni, l.Pronto
        }));
    }

    [HttpGet("{idLotto:int}/pdf")]
    public async Task<IActionResult> Pdf(int idLotto, int? idCliente, [FromServices] ServizioRegistroScarichi registro, CancellationToken ct)
    {
        // Il cliente: sempre e solo i propri lotti. L'operatore: il cliente scelto, se indicato.
        var cliente = ClienteDaUsare(idCliente);
        var (documento, errore) = await _servizio.DocumentoAsync(idLotto, cliente, ct);
        if (documento is null)
        {
            await registro.RifiutoAsync(Core.Entita.TipiScaricoPortale.Ordine, $"lotto {idLotto}", cliente, errore ?? "non disponibile", ct);
            return NotFound(new { messaggio = errore });
        }
        // 27/12/2026: registrato prima della consegna (registro degli scarichi).
        return await registro.ConsegnaAsync(Core.Entita.TipiScaricoPortale.Ordine, $"lotto {idLotto}", cliente, documento.Contenuto,
            "application/pdf", documento.NomeFile, ct);
    }
}
