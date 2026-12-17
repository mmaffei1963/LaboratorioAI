using LaboratorioAI.Web.Servizi;
using LaboratorioAI.Core.Provvigioni;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Dati.Provvigioni;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// 21/10/2026: pulsante «Aggiorna AZW» nella barra in alto (dal 17/12/2026 l'importazione gira in background: ImportazioneAzwInBackground), per tutti gli utenti autenticati (nessun permesso
/// dedicato: basta l'accesso all'applicazione, regola di autorizzazione predefinita). AZW è letto SOLO in lettura
/// (copia temporanea del file); stessa regola delle pagine personali: al massimo un'importazione ogni 15 minuti
/// e una sola alla volta. Dopo un'importazione riuscita si sincronizzano le convenzioni, come negli altri moduli.
/// </summary>
public class AzwController : Controller
{
    private static readonly TimeSpan Intervallo = TimeSpan.FromMinutes(15);

    /// <summary>Data e ora dell'ultima importazione riuscita (per il suggerimento sul pulsante).</summary>
    /// <summary>
    /// Data e ora dell'ultima importazione riuscita (per il suggerimento sul pulsante); dal 17/12/2026 anche se ce n'è una in corso
    /// e l'esito dell'ultima lanciata dal pulsante.
    /// </summary>
    [HttpGet("api/azw/stato")]
    public async Task<IActionResult> Stato([FromServices] ContestoLaboratorioAI db, [FromServices] ImportazioneAzwInBackground fondo, CancellationToken ct)
    {
        var ultima = await UltimaRiuscitaAsync(db, ct);
        var e = fondo.Stato.UltimoEsito;
        return Json(new
        {
            UltimoAggiornamento = ultima,
            MinutiIntervallo = (int)Intervallo.TotalMinutes,
            InCorso = fondo.InCorso,
            AvviataAlle = fondo.Stato.AvviataUtc is DateTime a ? DateTime.SpecifyKind(a, DateTimeKind.Utc) : (DateTime?)null,
            UltimoEsito = e is null ? null : new
            {
                Avviata = DateTime.SpecifyKind(e.AvviataUtc, DateTimeKind.Utc), Fine = DateTime.SpecifyKind(e.FineUtc, DateTimeKind.Utc),
                e.Riuscita, e.Messaggio
            }
        });
    }

    private static async Task<DateTime?> UltimaRiuscitaAsync(ContestoLaboratorioAI db, CancellationToken ct) =>
        await db.ImportazioniAzw.AsNoTracking().Where(i => i.Riuscita).OrderByDescending(i => i.DataOra)
            .Select(i => (DateTime?)i.DataOra).FirstOrDefaultAsync(ct) is DateTime u ? DateTime.SpecifyKind(u, DateTimeKind.Utc) : null;

    /// <summary>17/12/2026: avvia l'importazione in background e risponde subito; l'esito si legge da «stato».</summary>
    [HttpPost("api/azw/aggiorna")]
    public async Task<IActionResult> Aggiorna([FromServices] ContestoLaboratorioAI db, [FromServices] ImportazioneAzwInBackground fondo,
        [FromServices] IContestoUtente utente, [FromServices] IServizioAudit audit, CancellationToken ct)
    {
        var ultima = await UltimaRiuscitaAsync(db, ct);
        var decisione = RegoleAvvioImportazioneAzw.Decidi(DateTime.UtcNow, ultima, Intervallo, fondo.InCorso);
        if (decisione == DecisioneAvvioAzw.Recente)
            return Json(new { Avviata = false, InCorso = false, Messaggio = $"Dati già aggiornati alle {ultima!.Value.ToLocalTime():HH:mm} del {ultima.Value.ToLocalTime():dd/MM}: riprova più tardi." });
        if (decisione == DecisioneAvvioAzw.GiaInCorso || !fondo.Avvia(utente.NomeCompleto ?? utente.Email))
            return Json(new { Avviata = false, InCorso = true, Messaggio = "C'è già un aggiornamento in corso: l'esito comparirà qui quando finisce." });
        await audit.RegistraAsync(AreaFunzionale.Amministrazione, "azw.aggiorna", EsitoOperazione.Successo, dettaglio: new { msg = "avviata in background" }, ct: ct);
        return Json(new { Avviata = true, InCorso = true, Messaggio = "Aggiornamento da AZW avviato." });
    }
}
