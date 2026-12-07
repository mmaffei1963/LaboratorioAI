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
/// Prove in doppio (05/12/2026, claude/definizione-qualita-doppi.md): i tre report Access «Controllo Qualità Metodi
/// MICROBIOLOGICI / CHIMICI / MPN» con filtro per metodo, periodo e operatore, e la sintesi per operatore e metodo.
/// Dati di ArcLab in SOLA LETTURA.
/// </summary>
[RichiedePermesso(Permessi.QualitaConsulta)]
public class DoppiController : Controller
{
    private readonly IRepositoryDoppi _repo;
    private readonly IServizioAudit _audit;
    private readonly ContestoLaboratorioAI _ctx;

    public DoppiController(IRepositoryDoppi repo, IServizioAudit audit, ContestoLaboratorioAI ctx)
    {
        _repo = repo; _audit = audit; _ctx = ctx;
    }

    /// <summary>Filtri comuni. Periodo predefinito: dal 1° gennaio di 4 anni fa a oggi.</summary>
    /// <remarks>07/12/2026: più metodi insieme (revisioni dello stesso metodo, dal fascicolo operatore): «metodo=1,2» o «metodo=1&amp;metodo=2».</remarks>
    public sealed record FiltriDoppi(TipoDoppio? Tipo, DateTime Dal, DateTime Al, IReadOnlyList<int> Metodi, int? Operatore)
    {
        /// <summary>Il metodo scelto quando è uno solo.</summary>
        public int? Metodo => Metodi.Count == 1 ? Metodi[0] : null;
        public bool HaMetodo(int idMetodo) => Metodi.Count == 0 || Metodi.Contains(idMetodo);

        public string Descrizione => $"dal {Dal:dd/MM/yyyy} al {Al:dd/MM/yyyy}" + (Tipo == TipoDoppio.Micro || Tipo is null ? " · micro: colonie > 14 e < max colonie del metodo" : "");
    }

    /// <summary>Legge «metodo» anche ripetuto o con più valori separati da virgola.</summary>
    public static IReadOnlyList<int> Metodi(IEnumerable<string?>? metodo) => (metodo ?? Array.Empty<string?>())
        .SelectMany(x => (x ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .Select(x => int.TryParse(x, out var n) ? n : 0).Where(n => n > 0).Distinct().ToList();

    private static FiltriDoppi Filtri(string? tipo, DateTime? dal, DateTime? al, IEnumerable<string?>? metodo, int? operatore, bool tipoObbligatorio)
    {
        TipoDoppio? t = tipo switch { "chimici" => TipoDoppio.Chimici, "mpn" => TipoDoppio.Mpn, "micro" => TipoDoppio.Micro, "diluizioni" => TipoDoppio.Diluizioni, _ => null };
        if (tipoObbligatorio) t ??= TipoDoppio.Micro;
        var a = al?.Date ?? DateTime.Today;
        var d = dal?.Date ?? new DateTime(DateTime.Today.Year - 4, 1, 1);
        if (d > a) (d, a) = (a, d);
        return new FiltriDoppi(t, d, a, Metodi(metodo), operatore);
    }

    public static string Codice(TipoDoppio t) => t switch { TipoDoppio.Chimici => "chimici", TipoDoppio.Mpn => "mpn", TipoDoppio.Diluizioni => "diluizioni", _ => "micro" };
    public static string Nome(TipoDoppio t) => t switch
    {
        TipoDoppio.Chimici => "Metodi CHIMICI", TipoDoppio.Mpn => "Metodi MPN",
        TipoDoppio.Diluizioni => "Metodi MICROBIOLOGICI – congruità diluizione seriale", _ => "Metodi MICROBIOLOGICI"
    };
    /// <summary>Nome breve per la sintesi.</summary>
    public static string NomeBreve(TipoDoppio t) => t switch
    {
        TipoDoppio.Chimici => "Chimici", TipoDoppio.Mpn => "MPN", TipoDoppio.Diluizioni => "χ² diluizioni", _ => "Ripetibilità micro"
    };

    private async Task<List<ProvaDoppio>> LeggiAsync(TipoDoppio tipo, FiltriDoppi f, CancellationToken ct)
    {
        var prove = await _repo.ProveAsync(tipo, f.Dal, f.Al, ct);
        // MPN: come il report Access, solo le prove con G calcolabile.
        return prove.Where(p => tipo != TipoDoppio.Mpn || p.G is not null).ToList();
    }

    // ── Elenco per metodo (i tre report) ──────────────────────────────────────────────────

    [HttpGet("Qualita/Doppi")]
    public async Task<IActionResult> Index(string? tipo, DateTime? dal, DateTime? al, string[]? metodo, int? operatore, string? esito, CancellationToken ct)
    {
        var f = Filtri(tipo, dal, al, metodo, operatore, true);
        ViewData["Titolo"] = "Prove in doppio · " + Nome(f.Tipo!.Value);
        var tutte = await LeggiAsync(f.Tipo!.Value, f, ct);
        var filtrate = tutte.Where(p => f.HaMetodo(p.IdMetodo) && (f.Operatore is null || p.IdOperatore == f.Operatore)
            && FiltroEsito(p, esito)).ToList();
        return View(new ModelloDoppi(f, tutte, filtrate) { Esito = EsitoValido(esito) });
    }

    [HttpGet("Qualita/Doppi/Excel")]
    public async Task<IActionResult> IndexExcel(string? tipo, DateTime? dal, DateTime? al, string[]? metodo, int? operatore, string? esito, CancellationToken ct)
    {
        var f = Filtri(tipo, dal, al, metodo, operatore, true);
        var t = f.Tipo!.Value;
        var righe = (await LeggiAsync(t, f, ct)).Where(p => f.HaMetodo(p.IdMetodo) && (f.Operatore is null || p.IdOperatore == f.Operatore)
            && FiltroEsito(p, esito)).ToList();
        string[] intest = t switch
        {
            TipoDoppio.Micro => new[] { "Parametro", "Metodo", "Campione", "Tipo matrice 19036", "Data ricevimento", "Data fine prova", "Val 1", "Val 2", "Log val1", "Log val2", "Kp", "r (logC1-logC2)", "Limite di ripetibilità", "Max colonie", "Esito", "Operatore" },
            TipoDoppio.Chimici => new[] { "Parametro", "Metodo", "Campione", "Data inizio prova", "Val 1", "Val 2", "|X1-X2|", "Limite di attenzione", "Limite di accettabilità (r)", "Esito", "Operatore" },
            TipoDoppio.Diluizioni => new[] { "Parametro", "Metodo", "Campione", "Tipo matrice 19036", "Data ricevimento", "Data fine prova", "Risultato", "Val 1", "Val 2", "Val 3", "Val 4", "χ² calcolato", "χ² solo piastre 1 e 3", "χ² teorico", "Esito", "Operatore" },
            _ => new[] { "Parametro", "Metodo", "Campione", "Data ricevimento", "Data inizio prova", "Risultato 1", "Risultato 2", "Tubi +", "Tubi + 2", "G", "χ²", "χ² 95%", "Esito", "Operatore" }
        };
        var dati = righe.Select(p => t switch
        {
            TipoDoppio.Micro => new object?[] { p.NomeParametro, p.Metodo, p.Campione, p.TipoMatrice19036, p.DataRicevimento, p.DataFineProva, p.V1, p.V2, p.Log1, p.Log2, p.Kp, p.DifferenzaLog, p.Precisione, p.MaxColonie, Etichetta(p.Esito), p.Operatore },
            TipoDoppio.Chimici => new object?[] { p.NomeParametro, p.Metodo, p.Campione, p.DataInizioProva, p.V1, p.V2, p.Differenza, p.LimiteAttenzione, p.LimiteAccettabilita, Etichetta(p.Esito), p.Operatore },
            TipoDoppio.Diluizioni => new object?[] { p.NomeParametro, p.Metodo, p.Campione, p.TipoMatrice19036, p.DataRicevimento, p.DataFineProva, p.ValoreCalcolato, p.V1, p.V2, p.V3, p.V4, p.Chi2Diluizioni, p.Chi2Diluizioni13, ProvaDoppio.Chi2DiluizioniTeorico, Etichetta(p.Esito), p.Operatore },
            _ => new object?[] { p.NomeParametro, p.Metodo, p.Campione, p.DataRicevimento, p.DataInizioProva, p.V1, p.V2, p.Tubi1, p.Tubi2, p.G, p.Chi2, ProvaDoppio.Chi2Limite95, Etichetta(p.Esito), p.Operatore }
        }).ToList();
        return await ExcelAsync(Nome(t), intest, dati, righe.Select(p => p.Esito).ToList(), f, "qualita.doppi.esporta", ct);
    }

    /// <summary>Filtro per esito (05/12/2026, dal clic sulla sintesi): «fuori», «attenzione», «problemi» (fuori o attenzione), altrimenti tutte.</summary>
    public static string? EsitoValido(string? esito) => esito is "fuori" or "attenzione" or "problemi" ? esito : null;

    private static bool FiltroEsito(ProvaDoppio p, string? esito) => EsitoValido(esito) switch
    {
        "fuori" => p.Esito == EsitoDoppio.Fuori,
        "attenzione" => p.Esito == EsitoDoppio.Attenzione,
        "problemi" => p.Esito is EsitoDoppio.Fuori or EsitoDoppio.Attenzione,
        _ => true
    };

    // ── Sintesi per operatore ─────────────────────────────────────────────────────────────

    [HttpGet("Qualita/Doppi/Sintesi")]
    public async Task<IActionResult> Sintesi(string? tipo, DateTime? dal, DateTime? al, int? operatore, CancellationToken ct)
    {
        ViewData["Titolo"] = "Prove in doppio · sintesi per operatore";
        var f = Filtri(tipo, dal, al, null, operatore, false);
        var (righe, operatori, esclusi) = await SintesiAsync(f, ct);
        return View(new ModelloSintesiDoppi(f, righe, operatori, esclusi));
    }

    [HttpGet("Qualita/Doppi/Sintesi/Excel")]
    public async Task<IActionResult> SintesiExcel(string? tipo, DateTime? dal, DateTime? al, int? operatore, CancellationToken ct)
    {
        var f = Filtri(tipo, dal, al, null, operatore, false);
        var (righe, _, _) = await SintesiAsync(f, ct);
        var intest = new[] { "Operatore", "Tipo", "Parametro", "Metodo", "Prove in doppio", "Senza limite", "Entro limite", "% entro", "Attenzione", "Fuori limite", "% fuori", "Ultima prova", "Classe" };
        var dati = righe.Select(s => new object?[] { s.Operatore, Nome(s.Tipo), s.Parametro, s.Metodo, s.Totale, s.NonValutabili, s.Conti.Ok, s.Conti.PctOk,
            s.Conti.Warn, s.Conti.Fail, s.Conti.PctFail, s.UltimaProva, s.Classe }).ToList();
        var esiti = righe.Select(s => s.Classe switch { "C" => EsitoDoppio.Fuori, "B" => EsitoDoppio.Attenzione, _ => EsitoDoppio.Entro }).ToList();
        return await ExcelAsync("Sintesi prove in doppio", intest, dati, esiti, f, "qualita.doppi.sintesi.esporta", ct, percentuali: new[] { 8, 11 });
    }

    /// <summary>Sintesi dei tre tipi (o di quello scelto) senza gli operatori non più in servizio.</summary>
    private async Task<(IReadOnlyList<SintesiDoppi> Righe, IReadOnlyList<(int Id, string Nome)> Operatori, int Esclusi)> SintesiAsync(FiltriDoppi f, CancellationToken ct)
    {
        var prove = new List<ProvaDoppio>();
        foreach (var t in f.Tipo is TipoDoppio sc ? new[] { sc } : new[] { TipoDoppio.Micro, TipoDoppio.Chimici, TipoDoppio.Mpn, TipoDoppio.Diluizioni })
            prove.AddRange(await LeggiAsync(t, f, ct));
        var conf = await _ctx.Configurazioni.AsNoTracking().FirstOrDefaultAsync(c => c.Chiave == PtController.ChiaveOperatoriEsclusi, ct);
        var nomiEsclusi = (string.IsNullOrWhiteSpace(conf?.Valore) ? PtController.OperatoriEsclusiPredefiniti : conf!.Valore!)
            .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Normalizza).ToHashSet();
        var oggi = DateTime.Today;
        bool InServizio(ProvaDoppio p) => p.IdOperatore is not null && (p.FineServizioOperatore is null || p.FineServizioOperatore > oggi)
            && !nomiEsclusi.Contains(Normalizza(p.Operatore));
        var inServizio = prove.Where(InServizio).ToList();
        var operatori = inServizio.GroupBy(p => p.IdOperatore!.Value).Select(g => (g.Key, g.First().Operatore ?? ""))
            .OrderBy(x => x.Item2, StringComparer.CurrentCultureIgnoreCase).Select(x => (Id: x.Key, Nome: x.Item2)).ToList();
        var esclusi = prove.Where(p => !InServizio(p)).Select(p => p.IdOperatore).Distinct().Count();
        var righe = MotoreDoppi.Sintesi(inServizio.Where(p => f.Operatore is null || p.IdOperatore == f.Operatore));
        return (righe, operatori, esclusi);
    }

    private static string Normalizza(string? s) =>
        string.Join(' ', (s ?? "").ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public static string Etichetta(EsitoDoppio e) => e switch
    {
        EsitoDoppio.Fuori => "fuori limite",
        EsitoDoppio.Attenzione => "attenzione",
        EsitoDoppio.Entro => "entro limite",
        _ => "non calcolabile"
    };

    // ── Excel comune ──────────────────────────────────────────────────────────────────────

    private async Task<IActionResult> ExcelAsync(string foglio, string[] intest, List<object?[]> righe, List<EsitoDoppio> esiti, FiltriDoppi f,
        string azione, CancellationToken ct, int[]? percentuali = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(foglio.Length > 31 ? foglio[..31] : foglio);
        ws.Cell(1, 1).Value = $"{foglio} – {f.Descrizione} – estratto il {DateTime.Today:dd/MM/yyyy} da ArcLab";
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
                    case double x:
                        cella.Value = x;
                        if (percentuali?.Contains(c + 1) == true) cella.Style.NumberFormat.Format = "0%";
                        break;
                    default: cella.Value = righe[i][c]!.ToString(); break;
                }
            }
            var colore = esiti[i] switch { EsitoDoppio.Fuori => "#F8CBAD", EsitoDoppio.Attenzione => "#FFE699", _ => null };
            if (colore is not null) ws.Range(r, 1, r, intest.Length).Style.Fill.BackgroundColor = XLColor.FromHtml(colore);
        }
        var testata = ws.Range(2, 1, 2, intest.Length);
        testata.Style.Font.Bold = true;
        testata.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
        testata.Style.Font.FontColor = XLColor.White;
        ws.SheetView.FreezeRows(2);
        if (righe.Count > 0) ws.Range(2, 1, righe.Count + 2, intest.Length).SetAutoFilter();
        ws.Columns().AdjustToContents(2, Math.Min(righe.Count + 2, 300));
        foreach (var col in ws.ColumnsUsed()) if (col.Width > 50) col.Width = 50;
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        await _audit.RegistraAsync(AreaFunzionale.Qualita, azione, EsitoOperazione.Successo, "ProveInDoppio", null,
            new { Tipo = f.Tipo?.ToString(), f.Dal, f.Al, Metodi = string.Join(",", f.Metodi), f.Operatore, Righe = righe.Count }, ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{foglio.Replace(' ', '_')}_{DateTime.Today:yyyyMMdd}.xlsx");
    }
}

public sealed record ModelloDoppi(DoppiController.FiltriDoppi Filtri, IReadOnlyList<ProvaDoppio> Tutte, IReadOnlyList<ProvaDoppio> Prove)
{
    public string? Esito { get; init; }
    public IReadOnlyList<(int Id, string Nome)> Operatori => Tutte.Where(p => p.IdOperatore is not null).GroupBy(p => p.IdOperatore!.Value)
        .Select(g => (Id: g.Key, Nome: g.First().Operatore ?? "")).OrderBy(x => x.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    public IReadOnlyList<(int Id, string Nome)> Metodi => Tutte.GroupBy(p => p.IdMetodo)
        .Select(g => (Id: g.Key, Nome: $"{g.First().NomeParametro} – {g.First().Metodo}")).OrderBy(x => x.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
}

public sealed record ModelloSintesiDoppi(DoppiController.FiltriDoppi Filtri, IReadOnlyList<SintesiDoppi> Righe,
    IReadOnlyList<(int Id, string Nome)> Operatori, int OperatoriEsclusi);
