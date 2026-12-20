using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.PubblicazionePortale;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Dati.Portale;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Impostazioni → «Pubblicazione nel portale» (20/12/2026, definizione-pubblicazione-portale.md): per ogni sezione del
/// portale clienti spenta / solo clienti di prova / accesa per tutti; per gli Ordini di accettazione il modo automatico o
/// manuale. Ogni cambio nell'audit. Il portale applica lo stato entro 30 secondi.
/// </summary>
[RichiedePermesso(Permessi.PortalePubblicazione)]
public class PubblicazionePortaleController : Controller
{
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IServizioAudit _audit;
    private readonly IContestoUtente _utente;

    public PubblicazionePortaleController(ContestoLaboratorioAI ctx, IServizioAudit audit, IContestoUtente utente)
    {
        _ctx = ctx; _audit = audit; _utente = utente;
    }

    private string Chi
    {
        get { var n = _utente.NomeCompleto ?? _utente.Email ?? "?"; return n.Length > 100 ? n[..100] : n; }
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Titolo"] = "Pubblicazione nel portale";
        var sezioni = await _ctx.SezioniPortale.AsNoTracking().Include(s => s.ClientiProva).ToListAsync(ct);
        var ordinate = SezioniPortale.Tutte.Select(c => sezioni.FirstOrDefault(s => s.Codice == c)).Where(s => s is not null).Select(s => s!).ToList();
        return View(ordinate);
    }

    [HttpGet("api/pubblicazione-portale/clienti/cerca")]
    public async Task<IActionResult> CercaClienti(string? q, [FromServices] ServizioClientiTarature clienti, CancellationToken ct) =>
        Json((await clienti.CercaAsync(q, ct)).Select(c => new { c.Id, c.Nome, c.Codice, c.Attivo, c.Comuni }));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Stato(string codice, StatoSezionePortale stato, CancellationToken ct)
    {
        var s = await _ctx.SezioniPortale.FirstOrDefaultAsync(x => x.Codice == codice, ct);
        if (s is null || !Enum.IsDefined(stato)) { TempData["Errore"] = "Sezione o stato non validi."; return RedirectToAction(nameof(Index)); }
        if (s.Stato == stato) return RedirectToAction(nameof(Index));
        var prima = s.Stato;
        s.Stato = stato;
        s.ModificatoDa = Chi;
        s.DataModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        ServizioSezioniPortale.Svuota();
        await _audit.RegistraAsync(AreaFunzionale.Portale, "portale.sezione.stato", EsitoOperazione.Successo,
            tipoEntita: "SezionePortale", idEntita: codice,
            dettaglio: new { Sezione = SezioniPortale.Nome(codice), Prima = prima.ToString(), Dopo = stato.ToString() }, ct: ct);
        TempData["Messaggio"] = $"{SezioniPortale.Nome(codice)}: {MotorePubblicazionePortale.NomeStato(stato).ToLowerInvariant()}. Nel portale vale entro 30 secondi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ModoOrdini(bool manuale, CancellationToken ct)
    {
        var s = await _ctx.SezioniPortale.FirstOrDefaultAsync(x => x.Codice == SezioniPortale.Ordini, ct);
        if (s is null || s.OrdiniManuali == manuale) return RedirectToAction(nameof(Index));
        s.OrdiniManuali = manuale;
        s.ModificatoDa = Chi;
        s.DataModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        ServizioSezioniPortale.Svuota();
        await _audit.RegistraAsync(AreaFunzionale.Portale, "portale.ordini.modo", EsitoOperazione.Successo,
            tipoEntita: "SezionePortale", idEntita: SezioniPortale.Ordini,
            dettaglio: new { Prima = manuale ? "automatica" : "manuale", Dopo = manuale ? "manuale" : "automatica" }, ct: ct);
        TempData["Messaggio"] = manuale
            ? "Ordini di accettazione in modo manuale: il cliente vede solo gli Ordini pubblicati (Ordini di Accettazione → «Pubblica»)."
            : "Ordini di accettazione in modo automatico: il cliente vede tutti i suoi lotti, come prima.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AggiungiCliente(string codice, int idCliente, string? ragioneSociale, CancellationToken ct)
    {
        var s = await _ctx.SezioniPortale.FirstOrDefaultAsync(x => x.Codice == codice, ct);
        if (s is null || idCliente <= 0) { TempData["Errore"] = "Scegli il cliente dall'elenco che compare scrivendo."; return RedirectToAction(nameof(Index)); }
        if (await _ctx.ClientiProvaPortale.AnyAsync(c => c.IdSezionePortale == s.IdSezionePortale && c.IdClienteArcLab == idCliente && c.Attivo, ct))
        {
            TempData["Errore"] = "Il cliente è già nell'elenco di prova di questa sezione.";
            return RedirectToAction(nameof(Index));
        }
        var nome = string.IsNullOrWhiteSpace(ragioneSociale) ? $"Cliente {idCliente}" : ragioneSociale.Trim();
        if (nome.Length > 300) nome = nome[..300];
        var r = new ClientePortaleProva
        {
            IdSezionePortale = s.IdSezionePortale, IdClienteArcLab = idCliente, RagioneSociale = nome,
            AggiuntoDa = Chi, DataAggiunta = DateTime.UtcNow
        };
        _ctx.ClientiProvaPortale.Add(r);
        await _ctx.SaveChangesAsync(ct);
        ServizioSezioniPortale.Svuota();
        await _audit.RegistraAsync(AreaFunzionale.Portale, "portale.prova.aggiunto", EsitoOperazione.Successo,
            tipoEntita: "SezionePortale", idEntita: codice,
            dettaglio: new { Sezione = SezioniPortale.Nome(codice), IdClienteArcLab = idCliente, Cliente = nome }, ct: ct);
        TempData["Messaggio"] = $"{nome} aggiunto ai clienti di prova di «{SezioniPortale.Nome(codice)}».";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TogliCliente(int id, CancellationToken ct)
    {
        var r = await _ctx.ClientiProvaPortale.Include(c => c.Sezione).FirstOrDefaultAsync(c => c.IdClienteProvaPortale == id && c.Attivo, ct);
        if (r is null) return RedirectToAction(nameof(Index));
        r.Attivo = false;
        r.RimossoDa = Chi;
        r.DataRimozione = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        ServizioSezioniPortale.Svuota();
        await _audit.RegistraAsync(AreaFunzionale.Portale, "portale.prova.tolto", EsitoOperazione.Successo,
            tipoEntita: "SezionePortale", idEntita: r.Sezione!.Codice,
            dettaglio: new { Sezione = SezioniPortale.Nome(r.Sezione.Codice), r.IdClienteArcLab, Cliente = r.RagioneSociale }, ct: ct);
        TempData["Messaggio"] = $"{r.RagioneSociale} tolto dai clienti di prova di «{SezioniPortale.Nome(r.Sezione.Codice)}».";
        return RedirectToAction(nameof(Index));
    }
}
