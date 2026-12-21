using ClosedXML.Excel;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Direzione;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.Direzione;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Web.Autorizzazione;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// 21/12/2026 (Mirko): «Costo e fatturato per operatore» (menu Direzione). Consultazione con direzione.consulta, modifica
/// delle corrispondenze con direzione.gestisci. Legge solo il database di LabAI (AZW è importato ogni notte, in sola lettura).
/// Definizione: docs/definizioni/definizione-costo-fatturato-operatori.md.
/// </summary>
[RichiedePermesso(Permessi.DirezioneConsulta)]
public class CostoFatturatoOperatoriController : Controller
{
    private readonly ServizioCostoFatturatoOperatori _servizio;
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;

    public CostoFatturatoOperatoriController(ServizioCostoFatturatoOperatori servizio, ContestoLaboratorioAI ctx, IContestoUtente utente, IServizioAudit audit)
    {
        _servizio = servizio; _ctx = ctx; _utente = utente; _audit = audit;
    }

    [HttpGet("/Direzione/Operatori")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Titolo"] = "Costo e fatturato per operatore";
        ViewData["PuoModificare"] = _utente.HaPermesso(Permessi.DirezioneGestisci);
        await _audit.RegistraAsync(AreaFunzionale.Direzione, "direzione.operatori.consulta", EsitoOperazione.Successo, ct: ct);
        return View("~/Views/Direzione/Operatori.cshtml");
    }

    public sealed record Filtri(int? Anno, int? Mese, string? Centro, bool Competenza = false);

    [HttpGet("/api/direzione/operatori")]
    public async Task<IActionResult> Dati([FromQuery] Filtri f, CancellationToken ct)
    {
        var anni = await _servizio.AnniAsync(ct);
        var anno = f.Anno ?? (anni.Count > 0 ? anni[0] : DateTime.Today.Year);
        var r = await _servizio.CalcolaAsync(anno, f.Mese, f.Centro, f.Competenza, ct);
        var centri = await _ctx.CentriCostoAzw.AsNoTracking().OrderBy(c => c.Codice).Select(c => new { c.Codice, c.Descrizione }).ToListAsync(ct);
        var ultima = await _ctx.ImportazioniAzw.AsNoTracking().Where(i => i.Riuscita).OrderByDescending(i => i.DataOra)
            .Select(i => (DateTime?)i.DataOra).FirstOrDefaultAsync(ct);
        return Json(new
        {
            anni, anno, mese = r.Al.Month, centri, centro = f.Centro, competenza = r.Competenza, annoIntero = r.AnnoIntero,
            importazione = ultima is DateTime u ? DateTime.SpecifyKind(u, DateTimeKind.Utc) : (DateTime?)null,
            principali = r.Principali.Select(Vista), laboratorio = r.PersoneLaboratorio.Select(Vista), struttura = r.Struttura.Select(Vista),
            bloccoLaboratorio = new
            {
                r.Laboratorio.CostoPersone, r.Laboratorio.CostoArea, r.Laboratorio.FatturatoCommesse, r.Laboratorio.FatturatoArea,
                r.Laboratorio.DifferenzaArea, r.Laboratorio.RapportoArea, r.Laboratorio.RapportoCommesseSuPersone
            },
            costiNonAttribuiti = r.CostiNonAttribuiti, ricaviNonAttribuiti = r.RicaviNonAttribuiti, avvisi = r.Avvisi
        });
    }

    private static object Vista(RisultatoOperatoreCosti o) => new
    {
        o.Id, o.Nome, o.Tipo, o.Voce, o.Commesse, o.Personale, o.Provvigioni, o.Rimborsi, o.AltreSpese, o.CostoAzw, o.CostoCompetenza,
        o.UsaCompetenza, o.Costo, o.Fatturato, o.Differenza, o.Rapporto, o.ProvvigioniMaturate, o.RigheCosto, o.RigheRicavo, o.Avvisi,
        dettaglio = o.Dettaglio
    };

    [HttpGet("/api/direzione/operatori/excel")]
    public async Task<IActionResult> Excel([FromQuery] Filtri f, CancellationToken ct)
    {
        var anni = await _servizio.AnniAsync(ct);
        var anno = f.Anno ?? (anni.Count > 0 ? anni[0] : DateTime.Today.Year);
        var r = await _servizio.CalcolaAsync(anno, f.Mese, f.Centro, f.Competenza, ct);
        var periodo = $"dal {r.Dal:dd/MM/yyyy} al {r.Al:dd/MM/yyyy}" + (string.IsNullOrWhiteSpace(f.Centro) ? ", tutte le aree" : $", area {f.Centro}")
            + (r.Competenza ? ", costo di competenza per soci e percentuale" : "");

        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Elenco");
        ws.Cell(1, 1).Value = "Costo e fatturato per operatore — " + periodo;
        ws.Cell(1, 1).Style.Font.Bold = true;
        var riga = 3;
        string[] intest = ["Operatore", "Tipo", "Voce", "Commesse", "Personale (fisso)", "Provvigioni in busta", "Rimborsi", "Altre spese",
            "Costo AZW", "Costo di competenza", "Costo usato", "Fatturato", "Differenza", "Ricavi / costo", "Provvigioni maturate (confronto)", "Avvisi"];

        void Sezione(string titolo, IEnumerable<RisultatoOperatoreCosti> elenco, bool conRapporto)
        {
            ws.Cell(riga, 1).Value = titolo; ws.Cell(riga, 1).Style.Font.Bold = true; riga++;
            for (var i = 0; i < intest.Length; i++) { ws.Cell(riga, i + 1).Value = intest[i]; ws.Cell(riga, i + 1).Style.Font.Bold = true; }
            riga++;
            foreach (var o in elenco)
            {
                ws.Cell(riga, 1).Value = o.Nome; ws.Cell(riga, 2).Value = o.Tipo; ws.Cell(riga, 3).Value = o.Voce ?? ""; ws.Cell(riga, 4).Value = o.Commesse;
                ws.Cell(riga, 5).Value = o.Personale; ws.Cell(riga, 6).Value = o.Provvigioni; ws.Cell(riga, 7).Value = o.Rimborsi; ws.Cell(riga, 8).Value = o.AltreSpese;
                ws.Cell(riga, 9).Value = o.CostoAzw;
                if (o.CostoCompetenza is decimal cc) ws.Cell(riga, 10).Value = cc;
                ws.Cell(riga, 11).Value = o.Costo; ws.Cell(riga, 12).Value = o.Fatturato;
                if (conRapporto)
                {
                    ws.Cell(riga, 13).Value = o.Differenza;
                    if (o.Rapporto is decimal rr) ws.Cell(riga, 14).Value = rr;
                }
                if (o.ProvvigioniMaturate is decimal pm) ws.Cell(riga, 15).Value = pm;
                ws.Cell(riga, 16).Value = string.Join(" ", o.Avvisi);
                riga++;
            }
            riga++;
        }

        Sezione("Operatori", r.Principali, true);
        Sezione("Laboratorio (persone: solo costo; il confronto è per l'area)", r.PersoneLaboratorio, false);
        var b = r.Laboratorio;
        foreach (var (t, v) in new (string, decimal?)[]
                 {
                     ("Laboratorio — costo delle persone", b.CostoPersone), ("Laboratorio — fatturato delle commesse di laboratorio", b.FatturatoCommesse),
                     ("Laboratorio — fatturato commesse / costo persone", b.RapportoCommesseSuPersone),
                     ("Area 04 — costo complessivo (tutte le voci)", b.CostoArea), ("Area 04 — fatturato complessivo", b.FatturatoArea),
                     ("Area 04 — differenza", b.DifferenzaArea), ("Area 04 — ricavi / costo", b.RapportoArea)
                 })
        {
            ws.Cell(riga, 1).Value = t;
            if (v is decimal d) ws.Cell(riga, 11).Value = d;
            riga++;
        }
        riga++;
        Sezione("Struttura (solo costo)", r.Struttura, false);

        ws.Cell(riga, 1).Value = "Costi non attribuiti (per voce)"; ws.Cell(riga, 1).Style.Font.Bold = true; riga++;
        foreach (var n in r.CostiNonAttribuiti) { ws.Cell(riga, 1).Value = n.Codice; ws.Cell(riga, 2).Value = n.Descrizione; ws.Cell(riga, 3).Value = n.Righe; ws.Cell(riga, 11).Value = n.Importo; riga++; }
        riga++;
        ws.Cell(riga, 1).Value = "Ricavi non attribuiti (per area e commessa)"; ws.Cell(riga, 1).Style.Font.Bold = true; riga++;
        foreach (var n in r.RicaviNonAttribuiti) { ws.Cell(riga, 1).Value = n.Codice; ws.Cell(riga, 2).Value = n.Descrizione; ws.Cell(riga, 3).Value = n.Righe; ws.Cell(riga, 12).Value = n.Importo; riga++; }
        if (r.Avvisi.Count > 0)
        {
            riga++;
            ws.Cell(riga, 1).Value = "Avvisi"; ws.Cell(riga, 1).Style.Font.Bold = true; riga++;
            foreach (var a in r.Avvisi) { ws.Cell(riga, 1).Value = a; riga++; }
        }
        ws.Range(3, 5, riga, 15).Style.NumberFormat.Format = "#,##0.00";
        ws.Columns(1, 15).AdjustToContents(8, 45);

        var wd = wb.AddWorksheet("Dettaglio");
        string[] intD = ["Operatore", "Tipo", "Colonna", "Voce", "Descrizione voce", "Conto / origine", "Area", "Righe", "Importo"];
        for (var i = 0; i < intD.Length; i++) { wd.Cell(1, i + 1).Value = intD[i]; wd.Cell(1, i + 1).Style.Font.Bold = true; }
        var rd = 2;
        foreach (var o in r.Operatori)
            foreach (var d in o.Dettaglio)
            {
                wd.Cell(rd, 1).Value = o.Nome; wd.Cell(rd, 2).Value = o.Tipo; wd.Cell(rd, 3).Value = d.Colonna; wd.Cell(rd, 4).Value = d.Voce;
                wd.Cell(rd, 5).Value = d.DescrizioneVoce ?? ""; wd.Cell(rd, 6).Value = d.Conto; wd.Cell(rd, 7).Value = d.Centro;
                wd.Cell(rd, 8).Value = d.Righe; wd.Cell(rd, 9).Value = d.Importo;
                rd++;
            }
        wd.Column(9).Style.NumberFormat.Format = "#,##0.00";
        wd.Columns(1, 9).AdjustToContents(8, 45);

        await _audit.RegistraAsync(AreaFunzionale.Direzione, "direzione.operatori.excel", EsitoOperazione.Successo,
            dettaglio: new { anno, mese = r.Al.Month, f.Centro, r.Competenza }, ct: ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"CostoFatturatoOperatori_{anno}_{r.Al.Month:00}.xlsx");
    }

    // ── Corrispondenze (modifica: direzione.gestisci) ──

    [HttpGet("/api/direzione/operatori/corrispondenze")]
    public async Task<IActionResult> Corrispondenze(CancellationToken ct)
    {
        var operatori = await _servizio.OperatoriAsync(true, ct);
        var vociPersonale = await _ctx.ClassificazioniVoci.AsNoTracking().Where(v => !v.Ricavo && v.Macrocategoria == MotoreCostoFatturatoOperatori.MacrocategoriaPersonale)
            .OrderBy(v => v.CodiceVoce).Select(v => new { codice = v.CodiceVoce, descrizione = v.Descrizione }).ToListAsync(ct);
        var commesse = await _ctx.CommesseAzw.AsNoTracking().OrderBy(c => c.Codice).Select(c => new { codice = c.Codice, descrizione = c.Descrizione }).ToListAsync(ct);
        return Json(new
        {
            operatori = operatori.Select(o => new { o.IdOperatoreCosti, o.Nome, o.Tipo, o.VoceCostoAzw, o.CommesseAzw, o.Note, o.Attivo, o.NomeUtenteModifica,
                DataUltimaModifica = DateTime.SpecifyKind(o.DataUltimaModifica, DateTimeKind.Utc) }),
            tipi = TipiOperatoreCosti.Tutti, vociPersonale, commesse,
            puoModificare = _utente.HaPermesso(Permessi.DirezioneGestisci)
        });
    }

    [HttpPost("/api/direzione/operatori/corrispondenze")]
    [RichiedePermesso(Permessi.DirezioneGestisci)]
    public async Task<IActionResult> Salva([FromBody] ServizioCostoFatturatoOperatori.DatiOperatore d, CancellationToken ct)
    {
        try
        {
            var (errore, prima, dopo) = await _servizio.SalvaAsync(d, _utente.NomeCompleto ?? _utente.Email, ct);
            if (errore is not null) return BadRequest(new { messaggio = errore });
            await _audit.RegistraAsync(AreaFunzionale.Direzione, "direzione.operatoricosti.salva", EsitoOperazione.Successo, "OperatoreCosti",
                dopo!.IdOperatoreCosti.ToString(), new { Prima = prima, Dopo = ServizioCostoFatturatoOperatori.Istantanea(dopo) }, ct);
            return Json(new { messaggio = "Salvato.", id = dopo.IdOperatoreCosti });
        }
        catch (KeyNotFoundException) { return NotFound(new { messaggio = "Persona non trovata." }); }
        catch (DbUpdateException) { return BadRequest(new { messaggio = "Salvataggio non riuscito: la voce è già di un'altra persona attiva." }); }
    }
}
