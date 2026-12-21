using System.Globalization;
using ClosedXML.Excel;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Direzione;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.Direzione;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>Modello della pagina «Quote dei controlli».</summary>
public sealed record ModelloQuoteControlli(List<RigaQuotaControllo> Righe, string? Cerca, string? Tipo, bool PuoGestire);

/// <summary>Modello della scheda di un controllo: storico delle quote e laboratori per la correzione.</summary>
public sealed record ModelloQuotaControllo(int IdControllo, List<Core.Entita.QuotaEsternaControllo> Storico,
    List<MotoreQuoteEsterne.LaboratorioArcLab> Laboratori, bool PuoGestire);

/// <summary>Modello della pagina «Laboratori e fornitori».</summary>
public sealed record ModelloLaboratoriFornitori(List<Core.Entita.LaboratorioEsternoFornitore> Abbinamenti,
    List<MotoreQuoteEsterne.LaboratorioArcLab> Laboratori, List<MotoreQuoteEsterne.FornitoreEst> Fornitori, bool PuoGestire);

/// <summary>
/// 21/12/2026 (Mirko): «Analisi interne ed esterne: valori reali» (menu Direzione).
/// Definizione: docs/definizioni/definizione-analisi-interne-esterne.md
/// Il Consuntivo per area non cambia: questa pagina divide i ricavi di analisi con la quota esterna dei controlli.
/// </summary>
[RichiedePermesso(Permessi.DirezioneConsulta)]
[Route("Direzione/AnalisiInterneEsterne")]
public class AnalisiInterneEsterneController : Controller
{
    private readonly ServizioAnalisiInterneEsterne _servizio;
    private readonly IServizioAudit _audit;
    private readonly IContestoUtente _utente;

    public AnalisiInterneEsterneController(ServizioAnalisiInterneEsterne servizio, IServizioAudit audit, IContestoUtente utente)
    {
        _servizio = servizio; _audit = audit; _utente = utente;
    }

    private bool PuoGestire => _utente.HaPermesso(Permessi.DirezioneGestisci);
    private string NomeUtente => _utente.NomeCompleto ?? "Utente";

    private static (DateTime Dal, DateTime Al) Periodo(DateTime? dal, DateTime? al)
    {
        var (d, a) = ServizioConsuntivi.PeriodoPredefinito(DateTime.Today);
        var dd = (dal ?? d).Date; var aa = (al ?? a).Date;
        return aa < dd ? (aa, dd) : (dd, aa);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(DateTime? dal, DateTime? al, CancellationToken ct)
    {
        var (d, a) = Periodo(dal, al);
        return View("~/Views/Direzione/AnalisiInterneEsterne.cshtml", await _servizio.ModelloAsync(d, a, PuoGestire, ct));
    }

    [HttpPost("Ricalcola"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.DirezioneGestisci)]
    public async Task<IActionResult> Ricalcola(string? ritorno, CancellationToken ct)
    {
        var esito = await _servizio.RicalcolaQuoteAsync(NomeUtente, null, ct);
        TempData["Messaggio"] = "Ricalcolo fatto. " + esito;
        return Redirect(Url.IsLocalUrl(ritorno) ? ritorno! : "/Direzione/AnalisiInterneEsterne/Quote");
    }

    // ── Quote dei controlli ──

    [HttpGet("Quote")]
    public async Task<IActionResult> Quote(string? cerca, string? tipo, CancellationToken ct) =>
        View("~/Views/Direzione/QuoteControlli.cshtml", new ModelloQuoteControlli(await _servizio.QuoteInVigoreAsync(cerca, tipo, ct), cerca, tipo, PuoGestire));

    [HttpGet("Quote/{id:int}")]
    public async Task<IActionResult> Quota(int id, CancellationToken ct)
    {
        var storico = await _servizio.StoricoAsync(id, ct);
        if (storico.Count == 0) return NotFound();
        return View("~/Views/Direzione/QuotaControllo.cshtml",
            new ModelloQuotaControllo(id, storico, PuoGestire ? await _servizio.LaboratoriArcLabAsync(ct) : [], PuoGestire));
    }

    [HttpPost("Quote/{id:int}/Correggi"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.DirezioneGestisci)]
    public async Task<IActionResult> Correggi(int id, int[]? lab, string[]? percentuale, DateTime validaDal, string? motivo, CancellationToken ct)
    {
        var righe = new List<(int, decimal)>();
        lab ??= []; percentuale ??= [];
        for (var i = 0; i < Math.Min(lab.Length, percentuale.Length); i++)
        {
            var testo = (percentuale[i] ?? "").Trim().Replace(',', '.');
            if (lab[i] == 0 || testo.Length == 0) continue;
            if (!decimal.TryParse(testo, NumberStyles.Number, CultureInfo.InvariantCulture, out var p))
            {
                TempData["Messaggio"] = $"Percentuale non valida: «{percentuale[i]}».";
                return Redirect($"/Direzione/AnalisiInterneEsterne/Quote/{id}");
            }
            righe.Add((lab[i], p));
        }
        var errore = await _servizio.CorreggiAsync(id, righe, validaDal, motivo, NomeUtente, ct);
        TempData["Messaggio"] = errore ?? "Correzione salvata.";
        return Redirect($"/Direzione/AnalisiInterneEsterne/Quote/{id}");
    }

    [HttpPost("Quote/{id:int}/Togli"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.DirezioneGestisci)]
    public async Task<IActionResult> Togli(int id, string? motivo, CancellationToken ct)
    {
        var errore = await _servizio.TogliCorrezioneAsync(id, motivo, NomeUtente, ct);
        TempData["Messaggio"] = errore ?? "Correzione tolta: da oggi vale di nuovo la quota calcolata.";
        return Redirect($"/Direzione/AnalisiInterneEsterne/Quote/{id}");
    }

    // ── Laboratori e fornitori ──

    [HttpGet("Fornitori")]
    public async Task<IActionResult> Fornitori(CancellationToken ct) =>
        View("~/Views/Direzione/LaboratoriFornitori.cshtml", new ModelloLaboratoriFornitori(
            await _servizio.AbbinamentiAsync(ct), await _servizio.LaboratoriArcLabAsync(ct), await _servizio.FornitoriEstAsync(ct), PuoGestire));

    [HttpPost("Fornitori/Salva"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.DirezioneGestisci)]
    public async Task<IActionResult> SalvaFornitore(int id, int? idLab, string? codice, bool daVerificare, string? vociAzw, string? note, bool attivo, CancellationToken ct)
    {
        var errore = await _servizio.SalvaAbbinamentoAsync(id, idLab, codice, daVerificare, vociAzw, note, attivo, NomeUtente, ct);
        TempData["Messaggio"] = errore ?? "Abbinamento salvato.";
        return Redirect("/Direzione/AnalisiInterneEsterne/Fornitori");
    }

    // ── Excel ──

    [HttpGet("Esporta")]
    public async Task<IActionResult> Esporta(DateTime? dal, DateTime? al, CancellationToken ct)
    {
        var (d, a) = Periodo(dal, al);
        var r = await _servizio.CalcolaAsync(d, a, ct);
        await _audit.RegistraAsync(AreaFunzionale.Direzione, "direzione.analisiinterneesterne.esporta", EsitoOperazione.Successo,
            dettaglio: new { dal = d.ToString("yyyy-MM-dd"), al = a.ToString("yyyy-MM-dd") }, ct: ct);
        using var libro = new XLWorkbook();
        Excel(libro, r);
        using var ms = new MemoryStream();
        libro.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"AnalisiInterneEsterne_{d:yyyyMMdd}_{a:yyyyMMdd}.xlsx");
    }

    private const string FormatoEuro = "#,##0.00;[Red]-#,##0.00";
    private const string FormatoPerc = "0.0%";

    private static string NomeMese(int anno, int mese) => new DateTime(anno, mese, 1).ToString("MMM yyyy", CultureInfo.GetCultureInfo("it-IT"));

    private static void Excel(XLWorkbook libro, RisultatoAnalisiInterneEsterne r)
    {
        static decimal Perc(decimal a, decimal b) => b == 0m ? 0m : a / b;
        static void Titolo(IXLWorksheet ws, string testo, RisultatoAnalisiInterneEsterne r)
        {
            ws.Cell(1, 1).Value = $"{testo} dal {r.Dal:dd/MM/yyyy} al {r.Al:dd/MM/yyyy}";
            ws.Cell(1, 1).Style.Font.Bold = true; ws.Cell(1, 1).Style.Font.FontSize = 13;
        }
        static void Intestazione(IXLWorksheet ws, int riga, params string[] colonne)
        {
            for (var i = 0; i < colonne.Length; i++) ws.Cell(riga, i + 1).Value = colonne[i];
            ws.Row(riga).Style.Font.Bold = true;
        }

        // Riepilogo
        var ws = libro.AddWorksheet("Riepilogo");
        Titolo(ws, "Analisi interne ed esterne: valori reali", r);
        ws.Cell(2, 1).Value = $"Righe di fattura stimate (senza certificati né nome di laboratorio): {r.PesoStimato:0.0%}; attribuite dal nome del laboratorio: {r.PesoDaNome:0.0%} del fatturato delle voci di analisi.";
        Intestazione(ws, 4, "", "Interne (reali)", "Esterne (reali)", "Totale", "Interne (oggi)", "Esterne (oggi)");
        void Riga(int n, string etichetta, decimal i, decimal e, decimal io, decimal eo, string formato = FormatoEuro)
        {
            ws.Cell(n, 1).Value = etichetta;
            ws.Cell(n, 2).Value = i; ws.Cell(n, 3).Value = e; ws.Cell(n, 4).Value = i + e; ws.Cell(n, 5).Value = io; ws.Cell(n, 6).Value = eo;
            ws.Range(n, 2, n, 6).Style.NumberFormat.Format = formato;
        }
        Riga(5, "Ricavi", r.RicaviInterni, r.RicaviEsterni, r.RicaviInterniOggi, r.RicaviEsterniOggi);
        Riga(6, "Costi", r.CostiInterni, r.CostiEsterni, r.CostiInterni, r.CostiEsterni);
        Riga(7, "Margine", r.MargineInterne, r.MargineEsterne, r.MargineInterneOggi, r.MargineEsterneOggi);
        ws.Cell(8, 1).Value = "Margine %";
        ws.Cell(8, 2).Value = Perc(r.MargineInterne, r.RicaviInterni); ws.Cell(8, 3).Value = Perc(r.MargineEsterne, r.RicaviEsterni);
        ws.Cell(8, 4).Value = Perc(r.MargineInterne + r.MargineEsterne, r.Ricavi);
        ws.Cell(8, 5).Value = Perc(r.MargineInterneOggi, r.RicaviInterniOggi); ws.Cell(8, 6).Value = Perc(r.MargineEsterneOggi, r.RicaviEsterniOggi);
        ws.Range(8, 2, 8, 6).Style.NumberFormat.Format = FormatoPerc;
        ws.Cell(9, 1).Value = "Quota sui ricavi";
        ws.Cell(9, 2).Value = Perc(r.RicaviInterni, r.Ricavi); ws.Cell(9, 3).Value = Perc(r.RicaviEsterni, r.Ricavi);
        ws.Cell(9, 5).Value = Perc(r.RicaviInterniOggi, r.Ricavi); ws.Cell(9, 6).Value = Perc(r.RicaviEsterniOggi, r.Ricavi);
        ws.Range(9, 2, 9, 6).Style.NumberFormat.Format = FormatoPerc;
        ws.Cell(11, 1).Value = "Costi interni = costi dell'area Laboratorio senza la voce EST. Costi esterni = fatture dei laboratori (voce EST).";
        ws.Cell(12, 1).Value = "«Oggi» = divisione per voce: ANE esterne, le altre voci di analisi interne.";
        ws.Columns().AdjustToContents();

        // Per voce
        ws = libro.AddWorksheet("Per voce");
        Titolo(ws, "Ricavi di analisi per voce", r);
        Intestazione(ws, 3, "Voce", "Descrizione", "Esterna oggi", "Ricavi", "Quota esterna", "Ricavi interni", "Ricavi esterni", "Stimato", "Righe di fattura", "Regola", "Dal nome del laboratorio");
        var n = 4;
        foreach (var v in r.Voci)
        {
            ws.Cell(n, 1).Value = v.Voce; ws.Cell(n, 2).Value = v.Descrizione; ws.Cell(n, 3).Value = v.EsternaOggi ? "sì" : "";
            ws.Cell(n, 4).Value = v.Ricavi; ws.Cell(n, 5).Value = v.Quota; ws.Cell(n, 6).Value = v.RicaviInterni; ws.Cell(n, 7).Value = v.RicaviEsterni;
            ws.Cell(n, 8).Value = v.PesoStimato; ws.Cell(n, 9).Value = v.RigheFattura;
            if (v.TuttaDi is not null) ws.Cell(n, 10).Value = "Tutta esterna: " + v.TuttaDi;
            ws.Cell(n, 11).Value = v.PesoDaNome;
            n++;
        }
        ws.Range(4, 4, n, 4).Style.NumberFormat.Format = FormatoEuro; ws.Range(4, 6, n, 7).Style.NumberFormat.Format = FormatoEuro;
        ws.Range(4, 5, n, 5).Style.NumberFormat.Format = FormatoPerc; ws.Range(4, 8, n, 8).Style.NumberFormat.Format = FormatoPerc; ws.Range(4, 11, n, 11).Style.NumberFormat.Format = FormatoPerc;
        ws.Columns().AdjustToContents();

        // Per laboratorio
        ws = libro.AddWorksheet("Per laboratorio");
        Titolo(ws, "Analisi esterne per laboratorio", r);
        Intestazione(ws, 3, "Laboratorio", "Fornitori AZW", "Ricavi attribuiti", "Costi (fatture EST)", "Margine", "Margine %", "Costo atteso (listino laboratorio)",
            "Prove esterne", "Prove senza costo nel listino", "Avvisi");
        n = 4;
        foreach (var g in r.Gruppi)
        {
            ws.Cell(n, 1).Value = g.Nome; ws.Cell(n, 2).Value = string.Join("; ", g.Fornitori);
            ws.Cell(n, 3).Value = g.Ricavi; ws.Cell(n, 4).Value = g.Costi; ws.Cell(n, 5).Value = g.Margine; ws.Cell(n, 6).Value = Perc(g.Margine, g.Ricavi);
            ws.Cell(n, 7).Value = g.Atteso; ws.Cell(n, 8).Value = g.Prove; ws.Cell(n, 9).Value = g.ProveSenzaCosto; ws.Cell(n, 10).Value = string.Join(" ", g.Avvisi);
            n++;
        }
        ws.Range(4, 3, n, 5).Style.NumberFormat.Format = FormatoEuro; ws.Range(4, 7, n, 7).Style.NumberFormat.Format = FormatoEuro;
        ws.Range(4, 6, n, 6).Style.NumberFormat.Format = FormatoPerc;
        ws.Columns(1, 9).AdjustToContents();

        // Laboratori per mese
        ws = libro.AddWorksheet("Laboratori per mese");
        Titolo(ws, "Fatture dei laboratori e costo atteso per mese", r);
        ws.Cell(2, 1).Value = "Fatture: data di registrazione in AZW. Costo atteso: campioni accettati nel mese × costo del metodo nel listino del laboratorio (LabEstMetodo).";
        Intestazione(ws, 4, "Laboratorio", "Mese", "Fatture", "Costo atteso", "Differenza", "Prove", "Prove senza costo");
        n = 5;
        foreach (var g in r.Gruppi)
            foreach (var m in g.Mesi)
            {
                ws.Cell(n, 1).Value = g.Nome; ws.Cell(n, 2).Value = NomeMese(m.Anno, m.Mese);
                ws.Cell(n, 3).Value = m.Fatture; ws.Cell(n, 4).Value = m.Atteso; ws.Cell(n, 5).Value = m.Fatture - m.Atteso;
                ws.Cell(n, 6).Value = m.Prove; ws.Cell(n, 7).Value = m.ProveSenzaCosto;
                n++;
            }
        ws.Range(5, 3, n, 5).Style.NumberFormat.Format = FormatoEuro;
        ws.Columns().AdjustToContents();
    }
}
