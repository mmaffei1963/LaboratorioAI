using System.Globalization;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Provvigioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Dati.Provvigioni;
using LaboratorioAI.Web.Autorizzazione;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

public sealed record ModelloDocenzeOrarie(IReadOnlyList<ConsulentePercentuale> Consulenti, ElencoDocenzeOrarie? Elenco, int Anno,
    DocenzaOrariaConsulente? InModifica);

/// <summary>
/// 19/12/2026 (Mirko): docenze a ore dei corsi pubblici (corsi senza commessa). Permesso separato «spettanze.docenze»:
/// chi lo ha vede solo questa pagina (docenze, ore, tariffa), non compensi, contratti o riepiloghi delle spettanze.
/// Nessuna cancellazione: si annulla con motivo. Tutto nell'audit.
/// </summary>
[RichiedePermesso(Permessi.SpettanzeDocenze)]
public class DocenzeOrarieController : Controller
{
    private readonly ContestoLaboratorioAI _db;
    private readonly ServizioDocenzeOrarie _servizio;
    private readonly IServizioAudit _audit;
    private readonly IContestoUtente _utente;

    public DocenzeOrarieController(ContestoLaboratorioAI db, ServizioDocenzeOrarie servizio, IServizioAudit audit, IContestoUtente utente)
    {
        _db = db; _servizio = servizio; _audit = audit; _utente = utente;
    }

    private string Operatore => _utente.NomeCompleto ?? _utente.Email ?? "?";

    // numeri come testo: «3», «2,5» o «2.5» indipendentemente dalla lingua del server
    private static decimal? Numero(string? s) => decimal.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Number,
        CultureInfo.InvariantCulture, out var v) ? v : null;

    [HttpGet("/DocenzeOrarie")]
    public async Task<IActionResult> Index(int? id, int? anno, int? modifica, CancellationToken ct)
    {
        ViewData["Titolo"] = "Docenze a ore";
        await ServizioSpettanzeConsulenti.PopolaAsync(_db, ct);
        var consulenti = await _db.ConsulentiPercentuale.AsNoTracking().Where(c => c.Attivo).OrderBy(c => c.Nome).ToListAsync(ct);
        var a = anno ?? DateTime.Today.Year;
        var scelto = consulenti.FirstOrDefault(c => c.IdConsulentePercentuale == id) ?? consulenti.FirstOrDefault();
        var elenco = scelto is null ? null : await _servizio.ElencoAsync(scelto.IdConsulentePercentuale, a, ct);
        var inModifica = modifica is int m ? elenco?.Docenze.FirstOrDefault(d => d.IdDocenzaOraria == m && !d.Annullata) : null;
        return View(new ModelloDocenzeOrarie(consulenti, elenco, a, inModifica));
    }

    [HttpPost("/DocenzeOrarie/Salva")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salva(int? idDocenzaOraria, int idConsulentePercentuale, DateTime data, string? corso, string? tipo,
        string? ore, string? tariffa, string? note, CancellationToken ct)
    {
        var oreN = Numero(ore);
        var tariffaN = string.IsNullOrWhiteSpace(tariffa) ? null : Numero(tariffa);
        string? err = oreN is null ? "Ore: scrivi un numero (es. 4 o 2,5)."
            : !string.IsNullOrWhiteSpace(tariffa) && tariffaN is null ? "Tariffa: scrivi un numero (es. 35) o lasciala vuota per quella del contratto." : null;
        EsitoDocenzaOraria? esito = null;
        if (err is null)
        {
            esito = await _servizio.SalvaAsync(idDocenzaOraria, new DatiDocenzaOraria(idConsulentePercentuale, data, corso, tipo, oreN!.Value, tariffaN, note), Operatore, ct);
            err = esito.Errore;
        }
        if (err is null && esito?.Riga is { } r)
        {
            await _audit.RegistraAsync(AreaFunzionale.Provvigioni, idDocenzaOraria is null ? "spettanze.docenza.nuova" : "spettanze.docenza.modifica",
                EsitoOperazione.Successo, tipoEntita: "DocenzaOrariaConsulente", idEntita: r.IdDocenzaOraria.ToString(),
                dettaglio: new
                {
                    r.IdConsulentePercentuale, Prima = esito.Prima,
                    Dopo = new { r.Data, r.Corso, r.Tipo, r.Ore, r.Tariffa, r.Note },
                    TariffaContratto = esito.TariffaContratto,
                    TariffaDiversaDalContratto = MotoreDocenzeOrarie.TariffaDiversa(r.Tariffa, esito.TariffaContratto)
                }, ct: ct);
            TempData["Messaggio"] = idDocenzaOraria is null ? "Docenza aggiunta." : "Docenza modificata.";
            return RedirectToAction(nameof(Index), new { id = idConsulentePercentuale, anno = r.Data.Year });
        }
        TempData["Errore"] = err;
        return RedirectToAction(nameof(Index), new { id = idConsulentePercentuale, anno = data.Year, modifica = idDocenzaOraria });
    }

    [HttpPost("/DocenzeOrarie/Annulla")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annulla(int idDocenzaOraria, string? motivo, int idConsulentePercentuale, int anno, CancellationToken ct)
    {
        var esito = await _servizio.AnnullaAsync(idDocenzaOraria, motivo, Operatore, ct);
        if (esito.Errore is null && esito.Riga is { } r)
            await _audit.RegistraAsync(AreaFunzionale.Provvigioni, "spettanze.docenza.annullata", EsitoOperazione.Successo,
                tipoEntita: "DocenzaOrariaConsulente", idEntita: r.IdDocenzaOraria.ToString(),
                dettaglio: new { r.IdConsulentePercentuale, r.Data, r.Corso, r.Tipo, r.Ore, r.Tariffa, Motivo = r.MotivoAnnullamento }, ct: ct);
        TempData[esito.Errore is null ? "Messaggio" : "Errore"] = esito.Errore ?? "Docenza annullata.";
        return RedirectToAction(nameof(Index), new { id = idConsulentePercentuale, anno });
    }
}
