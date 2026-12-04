using ClosedXML.Excel;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Web.Autorizzazione;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Sezione «Qualità» – strumenti (04/12/2026, fase 1 di claude/definizione-qualita-strumenti.md): elenco degli strumenti
/// e scheda strumento, letti da ArcLab in SOLA LETTURA; nella scheda anche i rapporti di taratura fatti in LaboratorioAI.
/// Stampa e PDF della scheda e dell'elenco dal browser (stili di stampa nella pagina).
/// </summary>
[RichiedePermesso(Permessi.QualitaConsulta)]
public class QualitaController : Controller
{
    private readonly IRepositoryQualitaStrumenti _repo;
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;

    public QualitaController(IRepositoryQualitaStrumenti repo, ContestoLaboratorioAI ctx, IContestoUtente utente, IServizioAudit audit)
    {
        _repo = repo; _ctx = ctx; _utente = utente; _audit = audit;
    }

    [HttpGet("Qualita/Strumenti")]
    public async Task<IActionResult> Strumenti(bool tutti, CancellationToken ct)
    {
        ViewData["Titolo"] = "Elenco strumenti";
        var elenco = await _repo.ElencoAsync(tutti, DateTime.Today, ct);
        return View(new ModelloElencoStrumenti(elenco, tutti, DateTime.Today));
    }

    [HttpGet("Qualita/Strumenti/Excel")]
    public async Task<IActionResult> StrumentiExcel(bool tutti, CancellationToken ct)
    {
        var elenco = await _repo.ElencoAsync(tutti, DateTime.Today, ct);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Strumenti");
        string[] intest = { "Cod. ArcLab", "Strumento", "Codice strumento", "Denominazione", "Gruppo", "Costruttore", "Modello", "Seriale",
            "Fornitore", "Collocazione", "In servizio dal", "In uso", "Piani attivi", "Stato", "Prossima scadenza", "Piano", "Ultima taratura" };
        for (var c = 0; c < intest.Length; c++) ws.Cell(1, c + 1).Value = intest[c];
        var r = 2;
        foreach (var s in elenco)
        {
            object?[] v = { s.IdApparecchio, s.Nome, s.CodiceStrumento, s.Denominazione, ClassificatoreStrumento.Etichetta(s.Gruppo),
                s.Costruttore, s.Modello, s.Seriale, s.Fornitore, s.Collocazione, s.DataEsercizio, s.NonInUso ? "no" : "sì",
                s.PianiAttivi, MotoreScadenzeStrumenti.Etichetta(s.Stato), s.ProssimaScadenza, s.PianoProssimaScadenza, s.UltimaTaratura };
            for (var c = 0; c < v.Length; c++)
            {
                var cella = ws.Cell(r, c + 1);
                switch (v[c])
                {
                    case null: break;
                    case DateTime d: cella.Value = d; cella.Style.DateFormat.Format = "dd/mm/yyyy"; break;
                    case int n: cella.Value = n; break;
                    default: cella.Value = v[c]!.ToString(); break;
                }
            }
            var colore = s.Stato switch
            {
                StatoScadenza.Scaduto or StatoScadenza.MaiEseguito => XLColor.FromHtml("#F8CBAD"),
                StatoScadenza.InScadenza => XLColor.FromHtml("#FFE699"),
                _ => (XLColor?)null
            };
            if (colore is not null) ws.Cell(r, 14).Style.Fill.BackgroundColor = colore;
            r++;
        }
        var intestazione = ws.Range(1, 1, 1, intest.Length);
        intestazione.Style.Font.Bold = true;
        intestazione.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
        intestazione.Style.Font.FontColor = XLColor.White;
        ws.SheetView.FreezeRows(1);
        ws.RangeUsed()?.SetAutoFilter();
        ws.Columns().AdjustToContents(1, Math.Min(r, 300));
        foreach (var col in ws.ColumnsUsed()) if (col.Width > 45) col.Width = 45;

        await _audit.RegistraAsync(AreaFunzionale.Qualita, "qualita.strumenti.esporta", EsitoOperazione.Successo,
            "Strumenti", null, new { Tutti = tutti, Righe = elenco.Count }, ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Elenco_strumenti_{DateTime.Today:yyyyMMdd}.xlsx");
    }

    [HttpGet("Qualita/Strumento/{id:int}")]
    public async Task<IActionResult> Strumento(int id, CancellationToken ct)
    {
        var scheda = await _repo.SchedaAsync(id, ct);
        if (scheda is null) return NotFound();
        ViewData["Titolo"] = "Scheda strumento · " + scheda.Anagrafica.Nome;
        var rapporti = await RapportiLabAiAsync(scheda.Anagrafica, ct);
        return View(new ModelloSchedaStrumento(scheda, rapporti, DateTime.Today));
    }

    /// <summary>
    /// Rapporti di taratura fatti in LaboratorioAI per questo strumento interno. Incubatori, mappature e bilance
    /// salvano lo strumento ArcLab (IdStrumento); i termometri l'etichetta scelta dall'elenco «Nome - IdApparecchio».
    /// </summary>
    private async Task<IReadOnlyList<RapportoLabAi>> RapportiLabAiAsync(AnagraficaStrumento a, CancellationToken ct)
    {
        var lista = new List<RapportoLabAi>();
        var etichetta = $"{a.Nome} - {a.IdApparecchio}";
        lista.AddRange((await _ctx.Tarature.AsNoTracking()
                .Where(t => t.Attivo && t.IdClienteArcLab == null
                    && (t.StrumentoIdentificazione == etichetta || t.StrumentoIdentificazione == a.Nome))
                .Select(t => new { t.IdTaratura, t.NumeroRapporto, t.DataTaratura, t.DataScadenza }).ToListAsync(ct))
            .Select(t => new RapportoLabAi("Taratura termometro", t.NumeroRapporto, t.DataTaratura, t.DataScadenza,
                $"/api/taratura/{t.IdTaratura}/rapporto", _utente.HaPermesso(Permessi.TaraturaEsegui), "/Taratura")));
        if (a.IdStrumento is int ids)
        {
            lista.AddRange((await _ctx.TaratureIncubatori.AsNoTracking()
                    .Where(t => t.Attivo && t.ApparecchiaturaInterna && t.ApparecchiaturaIdStrumentoArcLab == ids)
                    .Select(t => new { t.IdTaratura, t.NumeroRapporto, t.DataTaratura, t.DataScadenza }).ToListAsync(ct))
                .Select(t => new RapportoLabAi("Taratura incubatore", t.NumeroRapporto, t.DataTaratura, t.DataScadenza,
                    $"/api/incubatori/{t.IdTaratura}/rapporto", _utente.HaPermesso(Permessi.IncubatoriEsegui), "/Incubatori")));
            lista.AddRange((await _ctx.Mappature.AsNoTracking()
                    .Where(t => t.Attivo && t.ApparecchiaturaInterna && t.ApparecchiaturaIdStrumentoArcLab == ids)
                    .Select(t => new { t.IdMappatura, t.NumeroRapporto, t.DataMappatura, t.DataScadenza }).ToListAsync(ct))
                .Select(t => new RapportoLabAi("Mappatura", t.NumeroRapporto, t.DataMappatura, t.DataScadenza,
                    $"/api/mappatura/{t.IdMappatura}/rapporto", _utente.HaPermesso(Permessi.MappaturaEsegui), "/Mappatura")));
            lista.AddRange((await _ctx.TaratureBilance.AsNoTracking()
                    .Where(t => t.Attivo && t.BilanciaInterna && t.BilanciaIdStrumentoArcLab == ids)
                    .Select(t => new { t.IdTaratura, t.NumeroRapporto, t.DataTaratura, t.DataScadenza }).ToListAsync(ct))
                .Select(t => new RapportoLabAi("Taratura bilancia", t.NumeroRapporto, t.DataTaratura, t.DataScadenza,
                    $"/api/bilance/{t.IdTaratura}/rapporto", _utente.HaPermesso(Permessi.BilanceEsegui), "/Bilance")));
        }
        return lista.OrderByDescending(x => x.Data).ToList();
    }
}

public sealed record ModelloElencoStrumenti(IReadOnlyList<StrumentoElenco> Elenco, bool Tutti, DateTime Oggi);

/// <summary>Rapporto di taratura/mappatura fatto in LaboratorioAI (si scarica con una POST all'API del modulo).</summary>
public sealed record RapportoLabAi(string Tipo, string? Numero, DateTime Data, DateTime? Scadenza, string UrlRapporto, bool PuoScaricare, string UrlModulo);

public sealed record ModelloSchedaStrumento(SchedaStrumento Scheda, IReadOnlyList<RapportoLabAi> Rapporti, DateTime Oggi);
