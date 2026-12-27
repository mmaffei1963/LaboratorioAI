using LaboratorioAI.Core.PubblicazionePortale;
using LaboratorioAI.Core.Offerte;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Documenti;
using LaboratorioAI.Portale.Autenticazione;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Portale.Controllers;

/// <summary>
/// Offerte (17/11/2026): l'offerta di laboratorio del cliente costruita dalle sue commesse ArcLab attive, a video e in PDF.
/// Il cliente vede solo la propria; l'operatore sceglie il cliente.
/// </summary>
[ApiController]
[Route("api/offerte")]
[RichiedeSessione]
[SezionePortale(SezioniPortale.Offerte)]   // 20/12/2026: Pubblicazione nel portale
public class OfferteController : ControllerBase
{
    private readonly ServizioOfferteClienti _servizio;
    private readonly IContestoSessione _sessione;
    private readonly IWebHostEnvironment _ambiente;
    private readonly IFonteLaboratoriPerCliente _laboratori;

    public OfferteController(ServizioOfferteClienti servizio, IContestoSessione sessione, IWebHostEnvironment ambiente,
        IFonteLaboratoriPerCliente laboratori)
    {
        _servizio = servizio;
        _sessione = sessione;
        _ambiente = ambiente;
        _laboratori = laboratori;
    }

    /// <summary>Per le sessioni cliente sempre il cliente della sessione; l'operatore deve indicarne uno.</summary>
    private int? ClienteDaUsare(int? richiesto) => _sessione.Operatore ? richiesto : _sessione.IdCliente;

    [HttpGet]
    public async Task<IActionResult> Offerta(int? idCliente, CancellationToken ct)
    {
        if (ClienteDaUsare(idCliente) is not int id)
            return BadRequest(new { messaggio = "Scegli un cliente per vedere la sua offerta." });
        var o = await _servizio.OffertaAsync(id, ct);
        if (o is null) return NotFound(new { messaggio = "Cliente non trovato." });
        // 10/12/2026: testi dei laboratori esterni dall'unico punto (nota § con la Frase di ArcLab, niente nomi).
        var lab = await _laboratori.CaricaAsync(ct);
        var dett = GeneratoreOffertaCliente.Dettaglio(o, lab);

        return Ok(new
        {
            Cliente = o.Cliente.RagioneSociale,
            GenerataIl = o.GenerataIl.ToString("dd/MM/yyyy"),
            Testi = new
            {
                TestiOffertaCliente.Oggetto,
                TestiOffertaCliente.IndirizzoCondizioni,
                TestiOffertaCliente.Presentazione,
                TestiOffertaCliente.TitoloAllegato,
                TestiOffertaCliente.TitoloDettaglio,
                NotaSubappalto = GeneratoreOffertaCliente.NotaSubappalto(dett.NumeroLaboratori),
                Condizioni = TestiOffertaCliente.Condizioni.Select(c => new { c.Titolo, c.Paragrafi })
            },
            Righe = o.Righe.Select(r => new
            {
                r.IdControllo,
                Incarico = GeneratoreOffertaCliente.Incarico(o, r, lab),
                r.Prezzo,
                DataIncarico = r.DataIncarico?.ToString("dd/MM/yyyy"),
                UltimaModifica = r.UltimaModifica?.ToString("dd/MM/yyyy"),
                r.EtichettaModifica,
                r.Insediamenti
            }),
            Dettagli = new { dett.Controlli, dett.Frasi }
        });
    }

    [HttpGet("pdf")]
    public async Task<IActionResult> Pdf(int? idCliente, [FromServices] LaboratorioAI.Portale.Servizi.ServizioRegistroScarichi registro, CancellationToken ct)
    {
        if (ClienteDaUsare(idCliente) is not int id)
            return BadRequest(new { messaggio = "Scegli un cliente per scaricare la sua offerta." });
        var o = await _servizio.OffertaAsync(id, ct);
        if (o is null) return NotFound(new { messaggio = "Cliente non trovato." });
        var pdf = GeneratoreOffertaCliente.GeneraPdf(o, Path.Combine(_ambiente.WebRootPath, "images", "preventivo"), await _laboratori.CaricaAsync(ct));
        // 27/12/2026: registrato prima della consegna (registro degli scarichi).
        return await registro.ConsegnaAsync(LaboratorioAI.Core.Entita.TipiScaricoPortale.Offerta, $"offerta del cliente {id}", id, pdf,
            "application/pdf", GeneratoreOffertaCliente.NomeFile(o), ct);
    }
}
