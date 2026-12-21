using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// 21/12/2026 (definizione-rapporti-taratura-emessi.md): storico, PDF, correzione e «già consegnato prima dell'archivio»
/// dei rapporti di taratura emessi, comuni ai quattro moduli. L'emissione sta nel controller di ogni modulo
/// (api/{modulo}/{id}/emetti), perché il PDF lo genera il modulo.
/// </summary>
[RichiedeUnoDeiPermessi(Permessi.TaraturaEsegui, Permessi.IncubatoriEsegui, Permessi.MappaturaEsegui, Permessi.BilanceEsegui)]
public class RapportiEmessiController : Controller
{
    private readonly ServizioRapportiEmessi _rapporti;
    private readonly IContestoUtente _utente;

    public RapportiEmessiController(ServizioRapportiEmessi rapporti, IContestoUtente utente)
    {
        _rapporti = rapporti; _utente = utente;
    }

    private IActionResult? Vietato(string modulo)
    {
        if (!ModuliRapportiTaratura.Esiste(modulo)) return NotFound(new { messaggio = "Modulo sconosciuto." });
        var permesso = ServizioRapportiEmessi.PermessoModulo(modulo);
        return permesso is not null && _utente.HaPermesso(permesso) ? null : StatusCode(403, new { messaggio = "Permesso mancante." });
    }

    [HttpGet("api/rapporti-emessi/{modulo}/{idTaratura:int}")]
    public async Task<IActionResult> Storico(string modulo, int idTaratura, CancellationToken ct)
    {
        if (Vietato(modulo) is IActionResult v) return v;
        var righe = await _rapporti.RigheAsync(modulo, idTaratura, ct);
        var stato = MotoreRapportiEmessi.Stato(righe);
        return Json(new
        {
            bloccata = stato.Bloccata, maiEmesso = stato.MaiEmesso,
            correzioneAperta = stato.CorrezioneAperta is not null,
            revisioneAperta = stato.CorrezioneAperta?.Revisione,
            descrizione = MotoreRapportiEmessi.Descrizione(stato),
            revisioni = righe.OrderByDescending(r => r.Revisione).Select(r => new
            {
                r.IdRapportoEmesso, r.Revisione, r.NumeroRapporto, r.Motivo, r.Conforme, r.EmessoDa,
                stato = r.Stato.ToString(), primaDellArchivio = r.PrimaDellArchivio, haPdf = r.HashPdf is not null,
                data = r.DataEmissione?.ToLocalTime().ToString("dd/MM/yyyy HH:mm")
            })
        });
    }

    [HttpGet("api/rapporti-emessi/pdf/{idRapportoEmesso:int}")]
    public async Task<IActionResult> Pdf(int idRapportoEmesso, CancellationToken ct)
    {
        var r = await _rapporti.PdfAsync(idRapportoEmesso, ct);
        if (r is null) return NotFound(new { messaggio = "PDF non trovato." });
        if (Vietato(r.Modulo) is IActionResult v) return v;
        return File(r.PdfContenuto!, "application/pdf", r.NomeFile ?? $"Rapporto_{r.NumeroRapporto}_rev{r.Revisione}.pdf");
    }

    [HttpPost("api/rapporti-emessi/{modulo}/{idTaratura:int}/correggi")]
    public async Task<IActionResult> Correggi(string modulo, int idTaratura, [FromBody] RichiestaCorrezioneRapporto? req, CancellationToken ct)
    {
        if (Vietato(modulo) is IActionResult v) return v;
        var e = await _rapporti.CorreggiAsync(modulo, idTaratura, req?.Motivo, ct);
        return e.Ok ? Json(new { messaggio = $"Correzione aperta (rev. {e.Riga!.Revisione}): modifica la taratura, salvala ed emetti la nuova revisione." })
                    : BadRequest(new { messaggio = e.Errore });
    }

    [HttpPost("api/rapporti-emessi/{modulo}/{idTaratura:int}/annulla-correzione")]
    public async Task<IActionResult> AnnullaCorrezione(string modulo, int idTaratura, CancellationToken ct)
    {
        if (Vietato(modulo) is IActionResult v) return v;
        var e = await _rapporti.AnnullaCorrezioneAsync(modulo, idTaratura, ct);
        return e.Ok ? Json(new { messaggio = "Correzione annullata: vale di nuovo la revisione emessa." }) : BadRequest(new { messaggio = e.Errore });
    }

    [HttpPost("api/rapporti-emessi/{modulo}/{idTaratura:int}/gia-consegnato")]
    public async Task<IActionResult> GiaConsegnato(string modulo, int idTaratura, [FromBody] RichiestaRapportoPrecedente? req, CancellationToken ct)
    {
        if (Vietato(modulo) is IActionResult v) return v;
        var numero = await _rapporti.NumeroRapportoAsync(modulo, idTaratura, ct);   // dal database, non dal browser
        var e = await _rapporti.RegistraPrecedenteAsync(modulo, idTaratura, numero ?? "", req?.DataConsegna, req?.Nota, ct);
        return e.Ok ? Json(new { messaggio = "Registrata la rev. 0 emessa prima dell'archivio. Ora puoi correggere con una nuova revisione." })
                    : BadRequest(new { messaggio = e.Errore });
    }
}

public record RichiestaCorrezioneRapporto(string? Motivo);
public record RichiestaRapportoPrecedente(DateOnly? DataConsegna, string? Nota);
