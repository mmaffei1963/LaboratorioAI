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
/// Proficiency test (04/12/2026, claude/definizione-qualita-pt.md): riepilogo per operatore (report Access
/// rPT_RiepilogoFinale_Operatori), risultati per metodo e operatore (EL.16), grafico degli z-score e copertura PT.
/// Dati della tabella CQ di ArcLab in SOLA LETTURA.
/// </summary>
[RichiedePermesso(Permessi.QualitaConsulta)]
public class PtController : Controller
{
    private readonly IRepositoryPt _repo;
    private readonly IServizioAudit _audit;
    private readonly ContestoLaboratorioAI _ctx;

    /// <summary>Impostazione: operatori da non considerare nella copertura (non più in servizio ma senza fine in ArcLab).</summary>
    public const string ChiaveOperatoriEsclusi = "Qualita.PT.OperatoriEsclusi";
    public const string OperatoriEsclusiPredefiniti = "Pesaresi Martina";

    public PtController(IRepositoryPt repo, IServizioAudit audit, ContestoLaboratorioAI ctx)
    {
        _repo = repo; _audit = audit; _ctx = ctx;
    }

    /// <summary>Filtri comuni. Anno di partenza predefinito: 4 anni fa (come il report Access).</summary>
    public sealed record FiltriPt(int Anno, string Tipo, int? Operatore, int? Metodo, bool AncheNonAccreditati)
    {
        public DateTime Dal => new(Anno, 1, 1);
        public bool? Esterni => Tipo switch { "interni" => false, "tutti" => null, _ => true };
        public string TipoValido => Tipo is "interni" or "tutti" ? Tipo : "esterni";
        public string Descrizione => $"dal {Dal:dd/MM/yyyy} · " + TipoValido switch { "interni" => "controlli interni", "tutti" => "esterni e interni", _ => "circuiti esterni" }
            + (AncheNonAccreditati ? " · tutti i metodi" : " · metodi accreditati con procedura attiva");
    }

    private static FiltriPt Filtri(int? anno, string? tipo, int? operatore, int? metodo, bool ancheNonAccreditati) =>
        new(anno is int a && a >= 1990 && a <= DateTime.Today.Year ? a : DateTime.Today.Year - 4, tipo ?? "esterni", operatore, metodo, ancheNonAccreditati);

    private async Task<(IReadOnlyList<ProvaPt> Tutte, List<ProvaPt> Filtrate)> CaricaAsync(FiltriPt f, CancellationToken ct)
    {
        var tutte = await _repo.ProveAsync(f.Dal, f.Esterni, !f.AncheNonAccreditati, ct);
        var filtrate = tutte.Where(p => (f.Operatore is null || p.IdOperatore == f.Operatore) && (f.Metodo is null || p.IdMetodo == f.Metodo)).ToList();
        return (tutte, filtrate);
    }

    // ── Riepilogo per operatore ──────────────────────────────────────────────────────────

    [HttpGet("Qualita/Pt")]
    public async Task<IActionResult> Index(int? anno, string? tipo, int? operatore, int? metodo, bool ancheNonAccreditati, CancellationToken ct)
    {
        ViewData["Titolo"] = "Proficiency test · riepilogo per operatore";
        var f = Filtri(anno, tipo, operatore, metodo, ancheNonAccreditati);
        var (tutte, filtrate) = await CaricaAsync(f, ct);
        return View(new ModelloPt(f, tutte, filtrate, MotorePt.Riepilogo(filtrate)));
    }

    [HttpGet("Qualita/Pt/Excel")]
    public async Task<IActionResult> IndexExcel(int? anno, string? tipo, int? operatore, int? metodo, bool ancheNonAccreditati, CancellationToken ct)
    {
        var f = Filtri(anno, tipo, operatore, metodo, ancheNonAccreditati);
        var (_, filtrate) = await CaricaAsync(f, ct);
        var righe = MotorePt.Riepilogo(filtrate);
        var intest = new[] { "Operatore", "Metodica", "Prove valide", "N. circuiti", "Anni", "N OK", "% OK", "N WARN", "% WARN", "N FAIL", "% FAIL",
            "Prove valide recenti", "OK recenti", "WARN recenti", "FAIL recenti", "Base della classe", "Recuperi (OK dopo l'ultimo FAIL)",
            "Classe prestazione", "Classe finale", "Ultima prova" };
        var dati = righe.Select(r => new object?[] { r.Operatore, r.Metodica, r.Tutto.Valide, r.NCircuiti, r.Anni, r.Tutto.Ok, r.Tutto.PctOk,
            r.Tutto.Warn, r.Tutto.PctWarn, r.Tutto.Fail, r.Tutto.PctFail, r.Recente.Valide, r.Recente.Ok, r.Recente.Warn, r.Recente.Fail,
            r.UsaRecente ? $"ultimi {MotorePt.MesiRecenti} mesi" : "tutto il periodo", r.Recuperi, r.ClassePrestazione, r.ClasseFinale, r.UltimaProva });
        return await ExcelAsync("Riepilogo PT", intest, dati, f, "qualita.pt.riepilogo.esporta", righe.Count, ct,
            colore: (riga, c) => c == 19 ? ColoreClasse(righe[riga].ClasseFinale) : null, percentuali: new[] { 7, 9, 11 });
    }

    // ── Risultati per metodo e operatore (EL.16) ──────────────────────────────────────────

    [HttpGet("Qualita/Pt/Risultati")]
    public async Task<IActionResult> Risultati(int? anno, string? tipo, int? operatore, int? metodo, bool ancheNonAccreditati, CancellationToken ct)
    {
        ViewData["Titolo"] = "Proficiency test · metodo-operatore";
        var f = Filtri(anno, tipo, operatore, metodo, ancheNonAccreditati);
        var (tutte, filtrate) = await CaricaAsync(f, ct);
        return View(new ModelloPt(f, tutte, filtrate, Array.Empty<RiepilogoPt>()));
    }

    [HttpGet("Qualita/Pt/Risultati/Excel")]
    public async Task<IActionResult> RisultatiExcel(int? anno, string? tipo, int? operatore, int? metodo, bool ancheNonAccreditati, CancellationToken ct)
    {
        var f = Filtri(anno, tipo, operatore, metodo, ancheNonAccreditati);
        var (_, filtrate) = await CaricaAsync(f, ct);
        var intest = new[] { "Metodo", "N. QM", "Data", "Cod. campione", "Accreditato", "Trovato", "Atteso", "Z-score", "Esito", "Operatore",
            "Circuito", "Matrice", "Commenti", "Azioni intraprese", "Esito delle azioni", "Esterno" };
        var dati = filtrate.Select(p => new object?[] { p.IntestazioneMetodo, p.IdQm, p.Data, p.NumeroCampione, p.Accreditato ? "sì" : "no",
            p.Trovato, p.Atteso, p.Z, p.Z is double z ? MotorePt.Esito(z).ToString().ToUpperInvariant() : null, p.Operatore, p.Circuito, p.Matrice,
            p.Commenti, p.AzioniIntraprese, p.EsitoAzioni, p.Esterno ? "sì" : "no" });
        return await ExcelAsync("Risultati PT", intest, dati, f, "qualita.pt.risultati.esporta", filtrate.Count, ct,
            colore: (riga, c) => c == 8 && filtrate[riga].Z is double z ? MotorePt.Esito(z) switch
            {
                EsitoPt.Fail => XLColor.FromHtml("#F8CBAD"),
                EsitoPt.Warn => XLColor.FromHtml("#FFE699"),
                _ => null
            } : null);
    }

    // ── Grafico degli z-score ─────────────────────────────────────────────────────────────

    [HttpGet("Qualita/Pt/Grafico")]
    public async Task<IActionResult> Grafico(int? anno, string? tipo, int? operatore, int? metodo, bool ancheNonAccreditati, CancellationToken ct)
    {
        ViewData["Titolo"] = "Proficiency test · grafico z-score";
        var f = Filtri(anno, tipo, operatore, metodo, ancheNonAccreditati);
        var (tutte, filtrate) = await CaricaAsync(f, ct);
        return View(new ModelloPt(f, tutte, filtrate, Array.Empty<RiepilogoPt>()));
    }

    // ── Copertura PT ──────────────────────────────────────────────────────────────────────

    public static readonly int[] MesiCopertura = { 12, 24, 36, 48, 60, 72, 84, 96 };

    /// <summary>
    /// Dati della copertura: storico dei circuiti esterni sui metodi accreditati attivi, metodi che contano (esclusi
    /// quelli di <see cref="MotorePt.MotivoEsclusioneCopertura"/>), operatori in servizio (senza fine servizio in ArcLab
    /// e non elencati nell'impostazione «Qualita.PT.OperatoriEsclusi»).
    /// </summary>
    private async Task<DatiCoperturaPt> DatiCoperturaAsync(CancellationToken ct)
    {
        var prove = await _repo.ProveAsync(new DateTime(1990, 1, 1), true, true, ct);
        var tutti = await _repo.MetodiAccreditatiAsync(ct);
        // 04/12/2026: metodi con lo stesso parametro e riferimento normativo sono lo stesso metodo anche se cambiano codice e
        // revisione: un solo «metodo» per la copertura, con i codici uniti e senza revisione; le prove su uno coprono tutti.
        var gruppi = tutti.Where(me => MotorePt.MotivoEsclusioneCopertura(me) is null)
            .GroupBy(MotorePt.ChiaveMetodoCopertura).ToList();
        var rappresentante = gruppi.ToDictionary(g => g.Key,
            g => g.OrderByDescending(me => me.DataRevisione ?? DateTime.MinValue).ThenByDescending(me => me.IdMetodo).First().IdMetodo);
        var metodi = gruppi.Select(g =>
        {
            var primo = g.First(me => me.IdMetodo == rappresentante[g.Key]);
            var codici = string.Join(" / ", g.Select(me => me.CodMetodo?.Trim()).Where(c => !string.IsNullOrEmpty(c)).Distinct());
            return primo with { CodMetodo = codici, CodiceRevisione = null, DataRevisione = null, SiglaProcedura = g.Count() > 1 ? null : primo.SiglaProcedura };
        }).ToList();
        int MetodoDi(ProvaPt p) => rappresentante.TryGetValue(MotorePt.ChiaveMetodoCopertura(p), out var r) ? r : p.IdMetodo;
        var esclusi = tutti.Select(me => (Metodo: me, Motivo: MotorePt.MotivoEsclusioneCopertura(me)))
            .Where(x => x.Motivo is not null).Select(x => (x.Metodo, x.Motivo!)).ToList();
        var oggi = DateTime.Today;
        var conf = await _ctx.Configurazioni.AsNoTracking().FirstOrDefaultAsync(c => c.Chiave == ChiaveOperatoriEsclusi, ct);
        var nomiEsclusi = (string.IsNullOrWhiteSpace(conf?.Valore) ? OperatoriEsclusiPredefiniti : conf!.Valore!)
            .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Normalizza).ToHashSet();
        var operatori = prove.Where(p => p.IdOperatore is not null && (p.FineServizioOperatore is null || p.FineServizioOperatore > oggi)
                && !nomiEsclusi.Contains(Normalizza(p.Operatore)))
            .GroupBy(p => p.IdOperatore!.Value).Select(g => (Id: g.Key, Nome: g.First().Operatore ?? ""))
            .OrderBy(o => o.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
        var ultime = prove.Where(p => p.Data is not null).GroupBy(p => (IdMetodo: MetodoDi(p), p.IdOperatore))
            .ToDictionary(g => g.Key, g => g.Max(p => p.Data!.Value));
        return new DatiCoperturaPt(prove, metodi, esclusi, operatori, ultime, nomiEsclusi.Count, MetodoDi);
    }

    /// <summary>Nome confrontabile: minuscole e spazi singoli («Pesaresi  Martina» = «pesaresi martina»).</summary>
    private static string Normalizza(string? s) =>
        string.Join(' ', (s ?? "").ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private sealed record DatiCoperturaPt(IReadOnlyList<ProvaPt> Prove, List<ProvaPt> Metodi, List<(ProvaPt Metodo, string Motivo)> Esclusi,
        List<(int Id, string Nome)> Operatori, Dictionary<(int IdMetodo, int? IdOperatore), DateTime> Ultime, int NumeroOperatoriEsclusi,
        Func<ProvaPt, int> MetodoDi);

    [HttpGet("Qualita/Pt/Copertura")]
    public async Task<IActionResult> Copertura(int? mesi, CancellationToken ct)
    {
        ViewData["Titolo"] = "Proficiency test · copertura";
        var m = mesi is int x && MesiCopertura.Contains(x) ? x : 24;
        var d0 = await DatiCoperturaAsync(ct);
        var (prove, metodi, operatori, ultime) = (d0.Prove, d0.Metodi, d0.Operatori, d0.Ultime);
        var oggi = DateTime.Today;
        var righe = metodi.Select(me =>
        {
            var pm = prove.Where(p => d0.MetodoDi(p) == me.IdMetodo && p.Data is not null).ToList();
            return new RigaCopertura(me, pm.Count == 0 ? null : pm.Max(p => p.Data),
                pm.Count(p => p.Data >= oggi.AddMonths(-m)),
                operatori.ToDictionary(o => o.Id, o => ultime.TryGetValue((me.IdMetodo, o.Id), out var d) ? d : (DateTime?)null));
        }).ToList();
        return View(new ModelloCoperturaPt(m, oggi, operatori, righe) { Esclusi = d0.Esclusi });
    }

    /// <summary>
    /// Per ogni operatore in servizio, i metodi accreditati (che contano nella copertura) senza un suo PT esterno negli
    /// ultimi <paramref name="mesi"/> mesi: mai fatto, o fatto prima del periodo (04/12/2026).
    /// </summary>
    [HttpGet("Qualita/Pt/Operatori")]
    public async Task<IActionResult> Operatori(int? mesi, bool anchePeriodo, CancellationToken ct)
    {
        ViewData["Titolo"] = "Proficiency test · metodi scoperti per operatore";
        var m = mesi is int x && MesiCopertura.Contains(x) ? x : 48;
        var d0 = await DatiCoperturaAsync(ct);
        var limite = DateTime.Today.AddMonths(-m);
        var perOperatore = d0.Operatori.Select(o =>
        {
            var righe = d0.Metodi.Select(me => (Metodo: me, Ultima: d0.Ultime.TryGetValue((me.IdMetodo, o.Id), out var d) ? d : (DateTime?)null))
                .ToList();
            var scoperti = righe.Where(r => r.Ultima is null || r.Ultima < limite)
                .OrderBy(r => r.Ultima is null ? 0 : 1).ThenBy(r => r.Metodo.NomeParametro, StringComparer.CurrentCultureIgnoreCase).ToList();
            return new OperatoreScopertoPt(o.Id, o.Nome, righe.Count - scoperti.Count, scoperti);
        }).ToList();
        return View(new ModelloOperatoriPt(m, DateTime.Today, limite, d0.Metodi.Count, perOperatore, d0.Esclusi));
    }

    // ── Excel comune ──────────────────────────────────────────────────────────────────────

    private static XLColor? ColoreClasse(string classe) => classe switch
    {
        "A" => XLColor.FromHtml("#C6EFCE"),
        "B" => XLColor.FromHtml("#FFE699"),
        "C" => XLColor.FromHtml("#F8CBAD"),
        _ => null
    };

    private async Task<IActionResult> ExcelAsync(string foglio, string[] intest, IEnumerable<object?[]> righe, FiltriPt f, string azione, int n,
        CancellationToken ct, Func<int, int, XLColor?>? colore = null, int[]? percentuali = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(foglio);
        ws.Cell(1, 1).Value = $"{foglio} – {f.Descrizione} – estratto il {DateTime.Today:dd/MM/yyyy} da ArcLab";
        ws.Cell(1, 1).Style.Font.Italic = true;
        for (var c = 0; c < intest.Length; c++) ws.Cell(2, c + 1).Value = intest[c];
        var r = 3;
        var i = 0;
        foreach (var valori in righe)
        {
            for (var c = 0; c < valori.Length; c++)
            {
                var cella = ws.Cell(r, c + 1);
                switch (valori[c])
                {
                    case null: break;
                    case DateTime d: cella.Value = d; cella.Style.DateFormat.Format = "dd/mm/yyyy"; break;
                    case int k: cella.Value = k; break;
                    case double x:
                        cella.Value = x;
                        if (percentuali?.Contains(c + 1) == true) cella.Style.NumberFormat.Format = "0%";
                        break;
                    case bool b: cella.Value = b ? "sì" : "no"; break;
                    default: cella.Value = valori[c]!.ToString(); break;
                }
                if (colore?.Invoke(i, c + 1) is XLColor col) cella.Style.Fill.BackgroundColor = col;
            }
            r++; i++;
        }
        var testata = ws.Range(2, 1, 2, intest.Length);
        testata.Style.Font.Bold = true;
        testata.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
        testata.Style.Font.FontColor = XLColor.White;
        ws.SheetView.FreezeRows(2);
        if (r > 3) ws.Range(2, 1, r - 1, intest.Length).SetAutoFilter();
        ws.Columns().AdjustToContents(2, Math.Min(r, 300));
        foreach (var col in ws.ColumnsUsed()) if (col.Width > 60) col.Width = 60;
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        await _audit.RegistraAsync(AreaFunzionale.Qualita, azione, EsitoOperazione.Successo, "ProficiencyTest", null,
            new { f.Anno, Tipo = f.TipoValido, f.Operatore, f.Metodo, f.AncheNonAccreditati, Righe = n }, ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{foglio.Replace(' ', '_')}_{DateTime.Today:yyyyMMdd}.xlsx");
    }
}

public sealed record ModelloPt(PtController.FiltriPt Filtri, IReadOnlyList<ProvaPt> Tutte, IReadOnlyList<ProvaPt> Prove, IReadOnlyList<RiepilogoPt> Riepilogo)
{
    /// <summary>Operatori e metodi presenti nel periodo (per i filtri).</summary>
    public IReadOnlyList<(int Id, string Nome)> Operatori => Tutte.Where(p => p.IdOperatore is not null)
        .GroupBy(p => p.IdOperatore!.Value).Select(g => (g.Key, g.First().Operatore ?? ""))
        .OrderBy(x => x.Item2, StringComparer.CurrentCultureIgnoreCase).ToList();
    public IReadOnlyList<(int Id, string Nome)> Metodi => Tutte.GroupBy(p => p.IdMetodo)
        .Select(g => (g.Key, g.First().IntestazioneMetodo))
        .OrderBy(x => x.Item2, StringComparer.CurrentCultureIgnoreCase).ToList();
}

public sealed record RigaCopertura(ProvaPt Metodo, DateTime? UltimaProva, int ProveNelPeriodo, IReadOnlyDictionary<int, DateTime?> UltimaPerOperatore);

public sealed record ModelloCoperturaPt(int Mesi, DateTime Oggi, IReadOnlyList<(int Id, string Nome)> Operatori, IReadOnlyList<RigaCopertura> Righe)
{
    /// <summary>Metodi accreditati che non contano nella copertura, con il motivo.</summary>
    public IReadOnlyList<(ProvaPt Metodo, string Motivo)> Esclusi { get; init; } = Array.Empty<(ProvaPt, string)>();
}

public sealed record OperatoreScopertoPt(int IdOperatore, string Nome, int Coperti, IReadOnlyList<(ProvaPt Metodo, DateTime? Ultima)> Scoperti);

public sealed record ModelloOperatoriPt(int Mesi, DateTime Oggi, DateTime Limite, int MetodiTotali, IReadOnlyList<OperatoreScopertoPt> Operatori,
    IReadOnlyList<(ProvaPt Metodo, string Motivo)> Esclusi);
