using ClosedXML.Excel;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Dati.Qualita;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Fascicoli metodo in serie (08/12/2026, docs/definizioni/definizione-qualita-fascicoli-in-serie.md): si scelgono molti metodi
/// accreditati, ognuno con i suoi periodi, e si ottiene una pagina sola da stampare in PDF dal browser: copertina con la tabella
/// riassuntiva, poi il fascicolo di ogni metodo identico al Fascicolo metodo (vista condivisa _Contenuto). Excel della copertina.
/// I dati di ArcLab (SOLA LETTURA) si leggono una volta sola per tutti i metodi; i fascicoli si calcolano con
/// <see cref="MotoreFascicoloMetodo"/>. «Ricorda queste impostazioni» salva i periodi (permesso qualita.gestisci).
/// </summary>
[RichiedePermesso(Permessi.QualitaConsulta)]
public class FascicoliSerieController : Controller
{
    private readonly IRepositoryPt _pt;
    private readonly IRepositoryDoppi _doppi;
    private readonly IRepositoryProveOperatore _prove;
    private readonly IServizioAudit _audit;
    private readonly IContestoUtente _utente;
    private readonly ContestoLaboratorioAI _ctx;
    private readonly LinkProcedureProva _linkPp;
    private readonly ServizioFascicoliSerie _serie;

    public FascicoliSerieController(IRepositoryPt pt, IRepositoryDoppi doppi, IRepositoryProveOperatore prove, IServizioAudit audit,
        IContestoUtente utente, ContestoLaboratorioAI ctx, LinkProcedureProva linkPp, ServizioFascicoliSerie serie)
    {
        _pt = pt; _doppi = doppi; _prove = prove; _audit = audit; _utente = utente; _ctx = ctx; _linkPp = linkPp; _serie = serie;
    }

    private bool PuoRicordare => _utente.HaPermesso(Permessi.QualitaGestisci);

    /// <summary>Dati inviati dal modulo della pagina.</summary>
    public sealed class FormSerie
    {
        public int PtAnni { get; set; } = 4;
        public int DoppiAnni { get; set; } = 4;
        public int DiluizioniAnni { get; set; } = 4;
        public string? Tipo { get; set; }
        public string? Azione { get; set; }
        public List<RigaForm> Metodi { get; set; } = new();
    }

    /// <summary>Una riga del modulo: metodo, spunta e scelte dei periodi («", "4".."10", "date").</summary>
    public sealed class RigaForm
    {
        public string Chiave { get; set; } = "";
        public bool Scelto { get; set; }
        public string? Pt { get; set; }
        public DateTime? PtDal { get; set; }
        public DateTime? PtAl { get; set; }
        public string? Dp { get; set; }
        public DateTime? DpDal { get; set; }
        public DateTime? DpAl { get; set; }
        public string? Dl { get; set; }
        public DateTime? DlDal { get; set; }
        public DateTime? DlAl { get; set; }
    }

    private static string TipoValido(string? t) => t is "esterni" or "interni" ? t : "tutti";
    private static bool? Esterni(string tipo) => tipo switch { "esterni" => true, "interni" => false, _ => null };
    private static int AnniValidi(int a) => MotoreFascicoliSerie.AnniPossibili.Contains(a) ? a : 4;

    /// <summary>Operatori esclusi (impostazione Qualita.PT.OperatoriEsclusi), come Fascicolo metodo.</summary>
    private async Task<HashSet<string>> EsclusiAsync(CancellationToken ct)
    {
        var conf = await _ctx.Configurazioni.AsNoTracking().FirstOrDefaultAsync(c => c.Chiave == PtController.ChiaveOperatoriEsclusi, ct);
        return (string.IsNullOrWhiteSpace(conf?.Valore) ? PtController.OperatoriEsclusiPredefiniti : conf!.Valore!)
            .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(MotoreFascicoloOperatore.NormalizzaNome).ToHashSet();
    }

    /// <summary>Prove in doppio (micro, chimici, MPN con G) nel periodo e diluizioni nel loro periodo.</summary>
    private async Task<List<ProvaDoppio>> DoppiAsync(PeriodoFascicolo doppi, PeriodoFascicolo diluizioni, CancellationToken ct)
    {
        var l = new List<ProvaDoppio>();
        foreach (var t in new[] { TipoDoppio.Micro, TipoDoppio.Chimici, TipoDoppio.Mpn })
            l.AddRange((await _doppi.ProveAsync(t, doppi.Dal, doppi.Al, ct)).Where(p => t != TipoDoppio.Mpn || p.G is not null));
        l.AddRange(await _doppi.ProveAsync(TipoDoppio.Diluizioni, diluizioni.Dal, diluizioni.Al, ct));
        return l;
    }

    // ── Pagina di scelta ──────────────────────────────────────────────────────────────────────────

    [HttpGet("Qualita/FascicoliSerie")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Titolo"] = "Fascicoli metodo in serie";
        var oggi = DateTime.Today;
        var pred = await _serie.PredefinitiAsync(ct);
        var impostazioni = await _serie.ImpostazioniAsync(ct);
        var pPt = MotoreFascicoliSerie.UltimiAnni(AnniValidi(pred.PtAnni), oggi);
        var pDp = MotoreFascicoliSerie.UltimiAnni(AnniValidi(pred.DoppiAnni), oggi);
        var pDl = MotoreFascicoliSerie.UltimiAnni(AnniValidi(pred.DiluizioniAnni), oggi);

        var metodi = await _pt.MetodiAccreditatiAsync(ct);
        // Tutto lo storico dei PT, per l'ultimo PT «di sempre».
        var pt = await _pt.ProveAsync(new DateTime(1990, 1, 1), null, false, ct);
        var doppi = await DoppiAsync(pDp, pDl, ct);
        var pp = await _linkPp.PpPerChiaveAsync(ct);
        var elenco = MotoreFascicoliSerie.Elenco(metodi, pt, doppi, Esterni(TipoValido(pred.Tipo)), pPt, pDp, pDl,
            pp.ToDictionary(kv => kv.Key, kv => (kv.Value.Codice, kv.Value.Reparto)));
        var righe = elenco.Select(m =>
        {
            impostazioni.TryGetValue(m.Chiave, out var i);
            var (sPt, sDp, sDl) = ServizioFascicoliSerie.Scelte(i);
            return new RigaSerie(m, i?.Scelto ?? false, sPt, sDp, sDl);
        }).ToList();
        return View(new ModelloFascicoliSerie(pred with { Tipo = TipoValido(pred.Tipo) }, righe, PuoRicordare, oggi));
    }

    // ── Prepara / Excel / Ricorda ────────────────────────────────────────────────────────────────

    [HttpPost("Qualita/FascicoliSerie"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(FormSerie form, CancellationToken ct)
    {
        var tipo = TipoValido(form.Tipo);
        var pred = new PredefinitiFascicoliSerie(AnniValidi(form.PtAnni), AnniValidi(form.DoppiAnni), AnniValidi(form.DiluizioniAnni), tipo);
        var righe = form.Metodi.Where(r => !string.IsNullOrWhiteSpace(r.Chiave)).ToList();

        if (form.Azione == "ricorda")
        {
            if (!PuoRicordare)
            {
                TempData["Errore"] = "Per ricordare le impostazioni serve il permesso «Qualità – gestisci».";
                return RedirectToAction(nameof(Index));
            }
            var metodi = righe.Select(r => new ImpostazioneMetodoSerie(r.Chiave, r.Scelto, MotoreFascicoliSerie.Scelta(r.Pt, r.PtDal, r.PtAl),
                MotoreFascicoliSerie.Scelta(r.Dp, r.DpDal, r.DpAl), MotoreFascicoliSerie.Scelta(r.Dl, r.DlDal, r.DlAl))).ToList();
            var n = await _serie.SalvaAsync(pred, metodi, _utente.IdUtente, _utente.NomeCompleto ?? _utente.Email, ct);
            await _audit.RegistraAsync(AreaFunzionale.Qualita, "qualita.fascicoliserie.ricorda", EsitoOperazione.Successo, "FascicoliSerie", null,
                new { Predefiniti = pred, Scelti = metodi.Count(m => m.Scelto), Cambiati = n,
                      Diversi = metodi.Where(m => !m.Pt.Predefinito || !m.Doppi.Predefinito || !m.Diluizioni.Predefinito)
                          .Select(m => new { m.Chiave, Pt = m.Pt.Codice, Doppi = m.Doppi.Codice, Diluizioni = m.Diluizioni.Codice }) }, ct);
            TempData["Messaggio"] = $"Impostazioni ricordate ({n} metodi aggiornati, {metodi.Count(m => m.Scelto)} spuntati).";
            return RedirectToAction(nameof(Index));
        }

        var scelti = righe.Where(r => r.Scelto).ToList();
        if (scelti.Count == 0)
        {
            TempData["Errore"] = "Spunta almeno un metodo.";
            return RedirectToAction(nameof(Index));
        }

        var serie = await CalcolaAsync(scelti, pred, ct);
        var dettaglio = serie.Fascicoli.Select(v => new
        {
            v.Fascicolo.Chiave, PeriodoPt = v.PeriodoPt.Descrizione, PeriodoDoppi = v.PeriodoDoppi.Descrizione, PeriodoDiluizioni = v.PeriodoDiluizioni.Descrizione
        }).ToList();

        if (form.Azione == "excel")
        {
            await _audit.RegistraAsync(AreaFunzionale.Qualita, "qualita.fascicoliserie.esporta", EsitoOperazione.Successo, "FascicoliSerie", null,
                new { Tipo = tipo, Metodi = dettaglio }, ct);
            return Excel(serie);
        }

        await _audit.RegistraAsync(AreaFunzionale.Qualita, "qualita.fascicoliserie.genera", EsitoOperazione.Successo, "FascicoliSerie", null,
            new { Tipo = tipo, Metodi = dettaglio }, ct);
        ViewData["Titolo"] = "Fascicoli metodo in serie";
        return View("Serie", serie);
    }

    /// <summary>Calcola i fascicoli dei metodi scelti leggendo i dati una volta sola, sul periodo che li contiene tutti.</summary>
    private async Task<ModelloSerie> CalcolaAsync(List<RigaForm> scelti, PredefinitiFascicoliSerie pred, CancellationToken ct)
    {
        var oggi = DateTime.Today;
        var predPt = MotoreFascicoliSerie.UltimiAnni(pred.PtAnni, oggi);
        var predDp = MotoreFascicoliSerie.UltimiAnni(pred.DoppiAnni, oggi);
        var predDl = MotoreFascicoliSerie.UltimiAnni(pred.DiluizioniAnni, oggi);
        var periodi = scelti.Select(r => (Riga: r,
            Pt: MotoreFascicoliSerie.Periodo(MotoreFascicoliSerie.Scelta(r.Pt, r.PtDal, r.PtAl), predPt, oggi),
            Dp: MotoreFascicoliSerie.Periodo(MotoreFascicoliSerie.Scelta(r.Dp, r.DpDal, r.DpAl), predDp, oggi),
            Dl: MotoreFascicoliSerie.Periodo(MotoreFascicoliSerie.Scelta(r.Dl, r.DlDal, r.DlAl), predDl, oggi))).ToList();

        var metodi = await _pt.MetodiAccreditatiAsync(ct);
        var uPt = MotoreFascicoliSerie.Unione(periodi.Select(p => p.Pt));
        var uDp = MotoreFascicoliSerie.Unione(periodi.Select(p => p.Dp));
        var uDl = MotoreFascicoliSerie.Unione(periodi.Select(p => p.Dl));
        var uTutto = MotoreFascicoliSerie.Unione(new[] { uPt, uDp, uDl });
        var pt = await _pt.ProveAsync(uPt.Dal, null, false, ct);
        var doppi = await DoppiAsync(uDp, uDl, ct);
        var chiaviScelte = scelti.Select(r => r.Chiave).ToHashSet();
        var idMetodi = metodi.Where(m => chiaviScelte.Contains(MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio)))
            .Select(m => m.IdMetodo).Distinct().ToList();
        var giorni = await _prove.ProveEseguitePerGiornoAsync(idMetodi, uTutto.Dal, uTutto.Al, ct);
        var esclusi = await EsclusiAsync(ct);
        var pp = await _linkPp.PpPerChiaveAsync(ct);
        var tipo = pred.Tipo;

        var calcolati = new List<(FascicoloMetodo Fa, PeriodoFascicolo Unico, PeriodoFascicolo Pt, PeriodoFascicolo Dp, PeriodoFascicolo Dl)>();
        foreach (var p in periodi)
        {
            var ids = metodi.Where(m => MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio) == p.Riga.Chiave).Select(m => m.IdMetodo).ToHashSet();
            // Periodo unico del metodo (prove eseguite, link al fascicolo operatore): quello che contiene le tre sezioni.
            var unico = MotoreFascicoliSerie.Unione(new[] { p.Pt, p.Dp, p.Dl });
            var eseguite = MotoreFascicoliSerie.ProveEseguite(giorni, ids, unico);
            var fa = MotoreFascicoloMetodo.Calcola(p.Riga.Chiave, p.Pt, p.Dp, p.Dl, Esterni(tipo), null, metodi, pt, doppi, eseguite, oggi, esclusi);
            if (fa is not null) calcolati.Add((fa, unico, p.Pt, p.Dp, p.Dl));
        }
        calcolati = calcolati.OrderBy(c => c.Fa.Parametro, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(c => c.Fa.Riferimento, StringComparer.CurrentCultureIgnoreCase).ToList();
        var fascicoli = calcolati.Select((c, i) =>
        {
            InfoPpFascicolo? info = pp.TryGetValue(c.Fa.Chiave, out var x) ? new InfoPpFascicolo(x.Codice, x.Parametro, x.Revisione, x.DataRevisione) : null;
            return new VistaFascicoloMetodo(c.Fa, info, c.Unico, c.Pt, c.Dp, c.Dl, tipo, null, null, $"f{i + 1}-", i + 1, calcolati.Count);
        }).ToList();
        return new ModelloSerie(fascicoli, tipo, DateTime.Now, _utente.NomeCompleto ?? _utente.Email ?? "");
    }

    /// <summary>Excel con la tabella della copertina.</summary>
    private FileContentResult Excel(ModelloSerie serie)
    {
        using var wb = new XLWorkbook();
        var titolo = $"Fascicoli metodo in serie – {serie.Fascicoli.Count} metodi – {DescrizioneTipo(serie.Tipo)} – prodotto il {serie.Data:dd/MM/yyyy HH:mm} da {serie.Chi} – dati ArcLab";
        FascicoloOperatoreController.Foglio(wb, "Riepilogo", titolo,
            new[] { "N.", "Parametro", "Metodo", "PP", "Periodo PT", "Periodo prove in doppio", "Periodo χ² diluizioni",
                "PT", "PT dubbi", "PT insoddisfacenti", "Classe PT", "Prove in doppio", "Doppi attenzione", "Doppi fuori limite", "Classe doppi",
                "χ² diluizioni", "χ² oltre 3,842", "Classe χ²", "Sensibilità (qualitativi)", "Specificità (qualitativi)", "NC (fuori / insoddisfacenti)", "Nota" },
            serie.Fascicoli.Select(v =>
            {
                var fa = v.Fascicolo;
                return new object?[] { v.Numero, fa.Parametro, fa.Riferimento, v.Pp?.Descrizione ?? "nessuna PP collegata",
                    v.PeriodoPt.Descrizione, v.PeriodoDoppi.Descrizione, v.PeriodoDiluizioni.Descrizione,
                    fa.Pt.Totale, fa.Pt.Attenzione, fa.Pt.Fuori, Classe(fa.Pt), fa.Doppi.Totale, fa.Doppi.Attenzione, fa.Doppi.Fuori, Classe(fa.Doppi),
                    fa.Diluizioni.Totale, fa.Diluizioni.Fuori, Classe(fa.Diluizioni),
                    fa.Qualitativi is { } q1 ? MotoreQualitativi.Percento(q1.Sensibilita) : null, fa.Qualitativi is { } q2 ? MotoreQualitativi.Percento(q2.Specificita) : null,
                    ModelloSerie.Nc(fa), ModelloSerie.Nota(fa) };
            }).ToList(),
            serie.Fascicoli.Select(v => ModelloSerie.Nc(v.Fascicolo) > 0 || v.Fascicolo.Qualitativi?.Bassa == true ? "#F8CBAD" : ModelloSerie.SenzaControlli(v.Fascicolo) ? "#FFE699" : null).ToList());
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Fascicoli_metodo_riepilogo_{DateTime.Today:yyyyMMdd}.xlsx");
    }

    private static string? Classe(ContiFascicolo c) => c.Totale == 0 ? null : c.Classe;

    /// <summary>Descrizione del tipo di PT.</summary>
    public static string DescrizioneTipo(string tipo) => tipo switch { "esterni" => "solo PT esterni", "interni" => "solo PT interni", _ => "PT esterni e interni" };
}

/// <summary>Una riga della pagina di scelta: il metodo e le impostazioni ricordate.</summary>
public sealed record RigaSerie(MetodoSerie Metodo, bool Scelto, SceltaPeriodo Pt, SceltaPeriodo Doppi, SceltaPeriodo Diluizioni)
{
    /// <summary>Almeno un periodo diverso dal predefinito.</summary>
    public bool Diverso => !Pt.Predefinito || !Doppi.Predefinito || !Diluizioni.Predefinito;
}

public sealed record ModelloFascicoliSerie(PredefinitiFascicoliSerie Predefiniti, IReadOnlyList<RigaSerie> Righe, bool PuoRicordare, DateTime Oggi);

/// <summary>Risultato: i fascicoli dei metodi scelti, con chi li ha prodotti e quando.</summary>
public sealed record ModelloSerie(IReadOnlyList<VistaFascicoloMetodo> Fascicoli, string Tipo, DateTime Data, string Chi)
{
    /// <summary>Numero di esiti fuori / insoddisfacenti nelle tre sezioni.</summary>
    public static int Nc(FascicoloMetodo fa) => fa.Pt.Fuori + fa.Doppi.Fuori + fa.Diluizioni.Fuori;
    /// <summary>Nessun controllo in nessuna sezione.</summary>
    public static bool SenzaControlli(FascicoloMetodo fa) => fa.Pt.Totale + fa.Doppi.Totale + fa.Diluizioni.Totale == 0;
    /// <summary>Nota della riga: nessun controllo, o nessun PT (prove in doppio e χ² non ci sono per tutti i metodi).</summary>
    public static string? Nota(FascicoloMetodo fa) =>
        SenzaControlli(fa) ? "nessun controllo nel periodo" : fa.Pt.Totale == 0 ? "nessun PT nel periodo" : null;
}
