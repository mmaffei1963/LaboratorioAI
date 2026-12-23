using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// 22/12/2026 — Clienti per servizio → scheda «Programma attività» (Lara Ergascov con Laura Bonci, approvato da Mirko;
/// docs/definizioni/definizione-clienti-per-servizio.md §11). Cicli ArcLab in sola lettura (copia notturna), attività,
/// impostazioni del contratto, numero lavoratori e contatti in LaboratorioAI. Nessuna cancellazione.
/// </summary>
[RichiedePermesso(Permessi.ClientiPerServizio)]
public class ProgrammaAttivitaController : Controller
{
    private readonly ServizioProgrammaAttivita _servizio;

    public ProgrammaAttivitaController(ServizioProgrammaAttivita servizio) => _servizio = servizio;

    private static ServizioProgrammaAttivita.Filtri Filtri(int? anno, int? mesi, string? servizi, string? consulente, string? responsabile,
        string? testo, int? idCliente, string? stato, int? mese, string? sede) =>
        new(anno ?? DateTime.Today.Year, MotoreClientiPerServizio.PeriodoValido(mesi),
            (servizi ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            consulente, responsabile, testo, idCliente, stato, mese is >= 0 and <= 12 ? mese : null, sede);   // 23/12/2026: sede

    [HttpGet("api/clienti-servizio/programma")]
    public async Task<IActionResult> Elenco(int? anno, int? mesi, string? servizi, string? consulente, string? responsabile, string? testo,
        int? idCliente, string? stato, int? mese, string? sede, CancellationToken ct)
    {
        var e = await _servizio.ElencoAsync(Filtri(anno, mesi, servizi, consulente, responsabile, testo, idCliente, stato, mese, sede), ct);
        return Json(new
        {
            e.Anno, e.Righe, e.DaVerificare, e.Responsabili, e.Consulenti, e.Contatori, e.Dal, e.CicliLetti,
            consulentiRiferimento = e.ConsulentiRiferimento.Select(x => new { codice = x.Codice, nome = x.Nome }),   // 23/12/2026
            anni = MesiLavorazione.Anni(DateTime.Today),
            tipi = Enum.GetValues<TipoAttivita>().Select(t => new { id = (int)t, nome = ProgrammaAttivita.Nome(t) }),
            stati = Enum.GetValues<StatoAttivita>().Select(s => new { id = (int)s, nome = ProgrammaAttivita.Nome(s) })
        });
    }

    [HttpPost("api/clienti-servizio/programma/attivita")]
    public async Task<IActionResult> SalvaAttivita(int? id, [FromBody] ServizioProgrammaAttivita.DatiAttivita d, CancellationToken ct)
    {
        try { return await _servizio.SalvaAttivitaAsync(id, d, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true }); }
        catch (KeyNotFoundException) { return NotFound(new { messaggio = "Attività non trovata." }); }
    }

    [HttpPost("api/clienti-servizio/programma/impostazioni")]
    public async Task<IActionResult> SalvaImpostazioni([FromBody] ServizioProgrammaAttivita.DatiImpostazioni d, CancellationToken ct) =>
        await _servizio.SalvaImpostazioniAsync(d, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    [HttpPost("api/clienti-servizio/programma/crea")]
    public async Task<IActionResult> Crea(int? anno, int? mesi, string? servizi, string? consulente, string? responsabile, string? testo,
        int? idCliente, string? stato, int? mese, string? sede, int? idInsediamento, CancellationToken ct)
    {
        // 23/12/2026: idInsediamento = solo la riga di quella sede (pulsante nel dettaglio).
        var (create, righe) = await _servizio.CreaProgrammaAsync(Filtri(anno, mesi, servizi, consulente, responsabile, testo, idCliente, stato, mese, sede), ct,
            idInsediamento);
        return Json(new { create, righe });
    }

    [HttpGet("api/clienti-servizio/programma/cliente/{idCliente:int}")]
    public async Task<IActionResult> Scheda(int idCliente, CancellationToken ct) =>
        await _servizio.SchedaAsync(idCliente, ct) is { } s ? Json(s) : NotFound(new { messaggio = "Cliente non trovato." });

    // 23/12/2026: numero dei lavoratori per sede.
    public sealed record RichiestaLavoratori(int IdInsediamento, int? Numero);

    [HttpPost("api/clienti-servizio/programma/cliente/{idCliente:int}/lavoratori")]
    public async Task<IActionResult> Lavoratori(int idCliente, [FromBody] RichiestaLavoratori req, CancellationToken ct) =>
        await _servizio.SalvaLavoratoriAsync(idCliente, req.IdInsediamento, req.Numero, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    [HttpPost("api/clienti-servizio/programma/contatti")]
    public async Task<IActionResult> SalvaContatto(int? id, [FromBody] ServizioProgrammaAttivita.DatiContatto d, CancellationToken ct)
    {
        try { return await _servizio.SalvaContattoAsync(id, d, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true }); }
        catch (KeyNotFoundException) { return NotFound(new { messaggio = "Contatto non trovato." }); }
    }

    [HttpPost("api/clienti-servizio/programma/contatti/{id:int}/attivo")]
    public async Task<IActionResult> AttivaContatto(int id, bool attivo, CancellationToken ct) =>
        await _servizio.AttivaContattoAsync(id, attivo, ct) ? Json(new { ok = true }) : NotFound(new { messaggio = "Contatto non trovato." });

    [HttpGet("/ClientiPerServizio/CicliDaVerificare")]
    public async Task<IActionResult> CicliDaVerificare(CancellationToken ct)
    {
        var (file, _) = await _servizio.CicliDaVerificareExcelAsync(ct);
        return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Cicli_ArcLab_da_verificare.xlsx");
    }
}
