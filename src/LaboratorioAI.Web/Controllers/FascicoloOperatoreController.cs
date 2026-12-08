using ClosedXML.Excel;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Web.Autorizzazione;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Fascicolo operatore (07/12/2026, docs/definizioni/definizione-qualita-fascicolo-operatore.md): per un operatore e un
/// periodo, PT esterni/interni, prove in doppio e χ² delle diluizioni sui metodi accreditati, per la valutazione periodica
/// del personale (ISO/IEC 17025 §6.2). Dati di ArcLab in SOLA LETTURA; calcoli in <see cref="MotoreFascicoloOperatore"/>.
/// </summary>
[RichiedePermesso(Permessi.QualitaConsulta)]
public class FascicoloOperatoreController : Controller
{
    private readonly IRepositoryPt _pt;
    private readonly IRepositoryDoppi _doppi;
    private readonly IRepositoryProveOperatore _prove;
    private readonly IServizioAudit _audit;
    private readonly ContestoLaboratorioAI _ctx;

    public FascicoloOperatoreController(IRepositoryPt pt, IRepositoryDoppi doppi, IRepositoryProveOperatore prove, IServizioAudit audit, ContestoLaboratorioAI ctx)
    {
        _pt = pt; _doppi = doppi; _prove = prove; _audit = audit; _ctx = ctx;
    }

    /// <summary>Filtri. Periodo predefinito: ultimi 12 mesi fino a oggi; PT predefinito «tutti».</summary>
    public sealed record FiltriFascicolo(int? Operatore, DateTime Dal, DateTime Al, string Tipo, string? Metodo)
    {
        public bool? Esterni => Tipo switch { "esterni" => true, "interni" => false, _ => null };
        public string DescrizioneTipo => Tipo switch { "esterni" => "solo PT esterni", "interni" => "solo PT interni", _ => "PT esterni e interni" };
        public string Descrizione => $"dal {Dal:dd/MM/yyyy} al {Al:dd/MM/yyyy} · {DescrizioneTipo} · metodi accreditati con procedura attiva";
    }

    private static FiltriFascicolo Filtri(int? operatore, DateTime? dal, DateTime? al, string? tipo, string? metodo)
    {
        var a = al?.Date ?? DateTime.Today;
        var d = dal?.Date ?? a.AddYears(-1).AddDays(1);
        if (d > a) (d, a) = (a, d);
        return new FiltriFascicolo(operatore, d, a, tipo is "esterni" or "interni" ? tipo : "tutti", string.IsNullOrWhiteSpace(metodo) ? null : metodo);
    }

    private async Task<ModelloFascicoloOperatore> CaricaAsync(FiltriFascicolo f, CancellationToken ct)
    {
        var metodi = await _pt.MetodiAccreditatiAsync(ct);
        // Operatori in servizio (come PT e Prove in doppio): chi ha eseguito prove o PT nel periodo, senza fine servizio
        // e non elencato nell'impostazione Qualita.PT.OperatoriEsclusi.
        var conf = await _ctx.Configurazioni.AsNoTracking().FirstOrDefaultAsync(c => c.Chiave == PtController.ChiaveOperatoriEsclusi, ct);
        var esclusi = (string.IsNullOrWhiteSpace(conf?.Valore) ? PtController.OperatoriEsclusiPredefiniti : conf!.Valore!)
            .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(MotoreFascicoloOperatore.NormalizzaNome).ToHashSet();
        var pt = await _pt.ProveAsync(f.Dal, null, false, ct);
        var candidati = (await _prove.OperatoriAsync(f.Dal, f.Al, ct))
            .Concat(pt.Where(p => p.IdOperatore is not null && p.Data <= f.Al.AddDays(1))
                .Select(p => new OperatoreArcLab { IdOperatore = p.IdOperatore!.Value, Operatore = p.Operatore, FineServizioOperatore = p.FineServizioOperatore }))
            .GroupBy(o => o.IdOperatore).Select(g => g.First()).ToList();
        var oggi = DateTime.Today;
        var operatori = candidati.Where(o => MotoreFascicoloOperatore.InServizio(o.Operatore, o.FineServizioOperatore, oggi, esclusi))
            .Select(o => (Id: o.IdOperatore, Nome: o.Operatore ?? ""))
            .OrderBy(o => o.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
        // Il link dalle sintesi può portare un operatore non più in elenco: lo si mostra comunque.
        if (f.Operatore is int idSel && operatori.All(o => o.Id != idSel) && candidati.FirstOrDefault(o => o.IdOperatore == idSel) is { } fuori)
            operatori.Add((fuori.IdOperatore, (fuori.Operatore ?? "") + " (non in servizio)"));

        FascicoloOperatore? fascicolo = null;
        if (f.Operatore is int id)
        {
            var doppi = new List<ProvaDoppio>();
            foreach (var t in new[] { TipoDoppio.Micro, TipoDoppio.Chimici, TipoDoppio.Mpn, TipoDoppio.Diluizioni })
                // MPN: come il report Access e la pagina Prove in doppio, solo le prove con G calcolabile.
                doppi.AddRange((await _doppi.ProveAsync(t, f.Dal, f.Al, ct)).Where(p => t != TipoDoppio.Mpn || p.G is not null));
            var eseguite = await _prove.ProveEseguiteAsync(id, f.Dal, f.Al, ct);
            fascicolo = MotoreFascicoloOperatore.Calcola(id, f.Dal, f.Al, f.Esterni, f.Metodo, metodi, pt, doppi, eseguite);
        }
        return new ModelloFascicoloOperatore(f, operatori, MotoreFascicoloOperatore.MetodiPerFiltro(metodi), fascicolo,
            operatori.FirstOrDefault(o => o.Id == f.Operatore).Nome ?? "");
    }

    [HttpGet("Qualita/FascicoloOperatore")]
    public async Task<IActionResult> Index(int? operatore, DateTime? dal, DateTime? al, string? tipo, string? metodo, CancellationToken ct)
    {
        ViewData["Titolo"] = "Fascicolo operatore";
        return View(await CaricaAsync(Filtri(operatore, dal, al, tipo, metodo), ct));
    }

    [HttpGet("Qualita/FascicoloOperatore/Excel")]
    public async Task<IActionResult> Excel(int? operatore, DateTime? dal, DateTime? al, string? tipo, string? metodo, CancellationToken ct)
    {
        var f = Filtri(operatore, dal, al, tipo, metodo);
        var m = await CaricaAsync(f, ct);
        if (m.Fascicolo is not { } fa) return RedirectToAction(nameof(Index), new { dal = f.Dal, al = f.Al, tipo = f.Tipo });

        using var wb = new XLWorkbook();
        var titolo = $"Fascicolo operatore {m.NomeOperatore} – {f.Descrizione} – estratto il {DateTime.Today:dd/MM/yyyy} da ArcLab";

        // Riepilogo
        var sezioni = new List<(string Nome, ContiFascicolo C)>();
        if (f.Esterni != false) sezioni.Add(("PT esterni", fa.PtEsterni));
        if (f.Esterni != true) sezioni.Add(("PT interni", fa.PtInterni));
        if (f.Esterni is null) sezioni.Add(("PT totale", fa.Pt));
        sezioni.Add(("Prove in doppio (micro, chimici, MPN)", fa.Doppi));
        sezioni.Add(("χ² diluizioni", fa.Diluizioni));
        Foglio(wb, "Riepilogo", titolo,
            new[] { "Sezione", "Prove", "Entro limite / OK", "Attenzione / dubbie", "Fuori limite / insoddisfacenti", "Senza limite / non valutabili", "Classe" },
            sezioni.Select(s => new object?[] { s.Nome, s.C.Totale, s.C.Ok, s.C.Attenzione, s.C.Fuori, s.C.NonValutabili, s.C.Classe }).ToList(),
            sezioni.Select(s => Colore(s.C)).ToList());

        // Per metodo
        Foglio(wb, "Per metodo", titolo,
            new[] { "Parametro", "Metodo", "Prove eseguite", "PT", "di cui esterni", "di cui interni", "PT dubbi", "PT insoddisfacenti", "PT OK dopo l'ultimo insoddisfacente", "Classe PT",
                "Tipo doppi", "Prove in doppio", "Doppi attenzione", "Doppi fuori limite", "Doppi senza limite", "Classe doppi", "χ² diluizioni", "χ² oltre 3,842", "Classe χ²", "VP", "FN", "VN", "FP", "Sensibilità", "Specificità", "Nota" },
            fa.Righe.Select(r => new object?[] { r.Parametro, r.Metodo, r.ProveEseguite, r.Pt.Totale, r.PtEsterni.Totale, r.PtInterni.Totale, r.Pt.Attenzione, r.Pt.Fuori,
                r.OkDopoUltimoFail, Classe(r.Pt), string.Join(", ", r.DoppiPerTipo.Select(d => DoppiController.NomeBreve(d.Tipo))), r.Doppi.Totale, r.Doppi.Attenzione,
                r.Doppi.Fuori, r.Doppi.NonValutabili, Classe(r.Doppi), r.Diluizioni.Totale, r.Diluizioni.Fuori, Classe(r.Diluizioni),
                // 08/12/2026: metodi qualitativi.
                r.Qualitativi?.Vp, r.Qualitativi?.Fn, r.Qualitativi?.Vn, r.Qualitativi?.Fp,
                r.Qualitativi is { } q1 ? MotoreQualitativi.Percento(q1.Sensibilita) : null, r.Qualitativi is { } q2 ? MotoreQualitativi.Percento(q2.Specificita) : null,
                r.SenzaControlli ? "nessun controllo nel periodo" : null }).ToList(),
            fa.Righe.Select(r => r.HaNc ? "#F8CBAD" : r.SenzaControlli ? "#FFE699" : null).ToList());

        // PT
        Foglio(wb, "PT", titolo,
            new[] { "Data", "Esterno / interno", "Parametro", "Metodo", "N. QM", "Cod. campione", "Circuito", "Matrice", "Trovato", "Atteso", "Z-score", "Esito", "Commenti", "Azioni intraprese", "Esito delle azioni" },
            fa.ProvePt.Select(p => new object?[] { p.Data, p.Esterno ? "esterno" : "interno", p.NomeParametro, p.Metodica, p.IdQm, p.NumeroCampione, p.Circuito, p.Matrice,
                p.Trovato, p.Atteso, p.Z, EtichettaPt(MotoreFascicoloOperatore.EsitoDiPt(p)), p.Commenti, p.AzioniIntraprese, p.EsitoAzioni }).ToList(),
            fa.ProvePt.Select(p => ColoreEsito(MotoreFascicoloOperatore.EsitoDiPt(p))).ToList());

        // Doppi NC
        Foglio(wb, "Doppi NC", titolo,
            new[] { "Tipo", "Parametro", "Metodo", "Campione", "Data", "Val 1", "Val 2", "Valore controllato", "Limite", "Esito" },
            fa.DoppiNc.Select(p => new object?[] { DoppiController.NomeBreve(p.Tipo), p.NomeParametro, p.Metodo, p.Campione, p.Data, p.V1, p.V2,
                p.Tipo switch { TipoDoppio.Micro => p.DifferenzaLog, TipoDoppio.Chimici => p.Differenza, TipoDoppio.Diluizioni => p.Chi2DiluizioniUsato, _ => p.Chi2 },
                p.Tipo switch { TipoDoppio.Micro or TipoDoppio.Chimici => p.Precisione, TipoDoppio.Diluizioni => ProvaDoppio.Chi2DiluizioniTeorico, _ => ProvaDoppio.Chi2Limite95 },
                DoppiController.Etichetta(p.Esito) }).ToList(),
            fa.DoppiNc.Select(p => ColoreEsito(MotoreFascicoloOperatore.EsitoDiDoppio(p))).ToList());

        await _audit.RegistraAsync(AreaFunzionale.Qualita, "qualita.fascicolo.esporta", EsitoOperazione.Successo, "FascicoloOperatore",
            f.Operatore?.ToString(), new { f.Operatore, f.Dal, f.Al, f.Tipo, f.Metodo, Metodi = fa.Righe.Count }, ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var nome = string.Concat((m.NomeOperatore ?? "").Where(char.IsLetterOrDigit));
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Fascicolo_operatore_{nome}_{DateTime.Today:yyyyMMdd}.xlsx");
    }

    private static string? Classe(ContiFascicolo c) => c.Totale == 0 ? null : c.Classe;

    public static string EtichettaPt(EsitoControllo e) => e switch
    {
        EsitoControllo.Ok => "OK", EsitoControllo.Attenzione => "dubbio", EsitoControllo.Fuori => "insoddisfacente", _ => "non valutabile"
    };

    internal static string? ColoreEsito(EsitoControllo e) => e switch { EsitoControllo.Fuori => "#F8CBAD", EsitoControllo.Attenzione => "#FFE699", _ => null };

    internal static string? Colore(ContiFascicolo c) => c.Totale == 0 ? null : c.Classe switch { "C" => "#F8CBAD", "B" => "#FFE699", "A" => "#C6EFCE", _ => null };

    internal static void Foglio(XLWorkbook wb, string nome, string titolo, string[] intest, List<object?[]> righe, List<string?> colori)
    {
        var ws = wb.Worksheets.Add(nome);
        ws.Cell(1, 1).Value = titolo;
        ws.Cell(1, 1).Style.Font.Italic = true;
        for (var c = 0; c < intest.Length; c++) ws.Cell(2, c + 1).Value = intest[c];
        for (var i = 0; i < righe.Count; i++)
        {
            var r = i + 3;
            for (var c = 0; c < righe[i].Length; c++)
            {
                var cella = ws.Cell(r, c + 1);
                switch (righe[i][c])
                {
                    case null: break;
                    case DateTime d: cella.Value = d; cella.Style.DateFormat.Format = "dd/mm/yyyy"; break;
                    case int k: cella.Value = k; break;
                    case double x: cella.Value = x; break;
                    default: cella.Value = righe[i][c]!.ToString() ?? ""; break;
                }
            }
            if (colori[i] is string col) ws.Range(r, 1, r, intest.Length).Style.Fill.BackgroundColor = XLColor.FromHtml(col);
        }
        var testata = ws.Range(2, 1, 2, intest.Length);
        testata.Style.Font.Bold = true;
        testata.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
        testata.Style.Font.FontColor = XLColor.White;
        ws.SheetView.FreezeRows(2);
        if (righe.Count > 0) ws.Range(2, 1, righe.Count + 2, intest.Length).SetAutoFilter();
        ws.Columns().AdjustToContents(2, Math.Min(righe.Count + 2, 300));
        foreach (var c in ws.ColumnsUsed()) if (c.Width > 50) c.Width = 50;
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
    }
}

public sealed record ModelloFascicoloOperatore(FascicoloOperatoreController.FiltriFascicolo Filtri, IReadOnlyList<(int Id, string Nome)> Operatori,
    IReadOnlyList<(string Chiave, string Nome)> Metodi, FascicoloOperatore? Fascicolo, string NomeOperatore);
