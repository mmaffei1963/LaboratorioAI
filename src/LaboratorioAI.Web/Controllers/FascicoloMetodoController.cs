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
/// Fascicolo metodo (08/12/2026, docs/definizioni/definizione-qualita-fascicolo-metodo.md): per un metodo accreditato
/// (revisioni unite) tutta la storia di controllo qualità — PT esterni e interni, prove in doppio, χ² delle diluizioni — con
/// la PP collegata. Serve per i riesami, la matrice dei rischi e le visite ACCREDIA. Dati di ArcLab in SOLA LETTURA;
/// calcoli in <see cref="MotoreFascicoloMetodo"/>.
/// </summary>
[RichiedePermesso(Permessi.QualitaConsulta)]
public class FascicoloMetodoController : Controller
{
    private readonly IRepositoryPt _pt;
    private readonly IRepositoryDoppi _doppi;
    private readonly IRepositoryProveOperatore _prove;
    private readonly IServizioAudit _audit;
    private readonly ContestoLaboratorioAI _ctx;
    private readonly LinkProcedureProva _linkPp;
    private readonly ServizioProcedureProva _pp;

    public FascicoloMetodoController(IRepositoryPt pt, IRepositoryDoppi doppi, IRepositoryProveOperatore prove, IServizioAudit audit,
        ContestoLaboratorioAI ctx, LinkProcedureProva linkPp, ServizioProcedureProva pp)
    {
        _pt = pt; _doppi = doppi; _prove = prove; _audit = audit; _ctx = ctx; _linkPp = linkPp; _pp = pp;
    }

    /// <summary>
    /// Filtri. Periodo unico predefinito: i 4 anni fino a oggi; ogni sezione può avere un periodo suo (vuoto = periodo unico).
    /// PT predefinito «tutti».
    /// </summary>
    public sealed record FiltriFascicoloMetodo(string? Metodo, int? Operatore, PeriodoFascicolo Periodo, string Tipo,
        PeriodoFascicolo PeriodoPt, PeriodoFascicolo PeriodoDoppi, PeriodoFascicolo PeriodoDiluizioni, bool PeriodiDiversi)
    {
        /// <summary>true = solo esterni, false = solo interni, null = tutti.</summary>
        public bool? Esterni => Tipo switch { "esterni" => true, "interni" => false, _ => null };
        /// <summary>Descrizione del tipo di PT.</summary>
        public string DescrizioneTipo => Tipo switch { "esterni" => "solo PT esterni", "interni" => "solo PT interni", _ => "PT esterni e interni" };

        /// <summary>Parametri della query (per link ed Excel), senza il metodo.</summary>
        public string Query()
        {
            var q = new List<string> { $"dal={Periodo.Dal:yyyy-MM-dd}", $"al={Periodo.Al:yyyy-MM-dd}", $"tipo={Tipo}" };
            if (Operatore is int o) q.Add($"operatore={o}");
            if (PeriodiDiversi)
            {
                q.Add($"ptDal={PeriodoPt.Dal:yyyy-MM-dd}"); q.Add($"ptAl={PeriodoPt.Al:yyyy-MM-dd}");
                q.Add($"dpDal={PeriodoDoppi.Dal:yyyy-MM-dd}"); q.Add($"dpAl={PeriodoDoppi.Al:yyyy-MM-dd}");
                q.Add($"dlDal={PeriodoDiluizioni.Dal:yyyy-MM-dd}"); q.Add($"dlAl={PeriodoDiluizioni.Al:yyyy-MM-dd}");
            }
            return string.Join("&", q);
        }
    }

    private static PeriodoFascicolo Periodo(DateTime? dal, DateTime? al, PeriodoFascicolo predefinito)
    {
        if (dal is null && al is null) return predefinito;
        var a = al?.Date ?? predefinito.Al;
        var d = dal?.Date ?? predefinito.Dal;
        if (d > a) (d, a) = (a, d);
        return new PeriodoFascicolo(d, a);
    }

    private static FiltriFascicoloMetodo Filtri(string? metodo, int? operatore, DateTime? dal, DateTime? al, string? tipo,
        DateTime? ptDal, DateTime? ptAl, DateTime? dpDal, DateTime? dpAl, DateTime? dlDal, DateTime? dlAl)
    {
        var a = al?.Date ?? DateTime.Today;
        var d = dal?.Date ?? a.AddYears(-4).AddDays(1);
        if (d > a) (d, a) = (a, d);
        var unico = new PeriodoFascicolo(d, a);
        var pPt = Periodo(ptDal, ptAl, unico);
        var pDp = Periodo(dpDal, dpAl, unico);
        var pDl = Periodo(dlDal, dlAl, unico);
        return new FiltriFascicoloMetodo(string.IsNullOrWhiteSpace(metodo) ? null : metodo, operatore, unico,
            tipo is "esterni" or "interni" ? tipo : "tutti", pPt, pDp, pDl, pPt != unico || pDp != unico || pDl != unico);
    }

    private async Task<ModelloFascicoloMetodo> CaricaAsync(FiltriFascicoloMetodo f, int? idMetodo, CancellationToken ct)
    {
        var metodi = await _pt.MetodiAccreditatiAsync(ct);
        string? avviso = null;
        // Dai link delle altre pagine arriva l'IdMetodo ArcLab: si passa al metodo con tutte le revisioni.
        if (f.Metodo is null && idMetodo is int idm)
        {
            var chiave = MotoreFascicoloMetodo.ChiaveDaIdMetodo(idm, metodi);
            if (chiave is null) avviso = "Il metodo scelto non è tra i metodi accreditati con procedura attiva in ArcLab.";
            f = f with { Metodo = chiave };
        }

        FascicoloMetodo? fascicolo = null;
        InfoPpFascicolo? pp = null;
        if (f.Metodo is string k)
        {
            var conf = await _ctx.Configurazioni.AsNoTracking().FirstOrDefaultAsync(c => c.Chiave == PtController.ChiaveOperatoriEsclusi, ct);
            var esclusi = (string.IsNullOrWhiteSpace(conf?.Valore) ? PtController.OperatoriEsclusiPredefiniti : conf!.Valore!)
                .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(MotoreFascicoloOperatore.NormalizzaNome).ToHashSet();
            var pt = await _pt.ProveAsync(f.PeriodoPt.Dal, null, false, ct);
            var doppi = new List<ProvaDoppio>();
            foreach (var t in new[] { TipoDoppio.Micro, TipoDoppio.Chimici, TipoDoppio.Mpn })
                // MPN: come la pagina Prove in doppio, solo le prove con G calcolabile.
                doppi.AddRange((await _doppi.ProveAsync(t, f.PeriodoDoppi.Dal, f.PeriodoDoppi.Al, ct)).Where(p => t != TipoDoppio.Mpn || p.G is not null));
            doppi.AddRange(await _doppi.ProveAsync(TipoDoppio.Diluizioni, f.PeriodoDiluizioni.Dal, f.PeriodoDiluizioni.Al, ct));
            var idMetodi = metodi.Where(m => MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio) == k).Select(m => m.IdMetodo).Distinct().ToList();
            var eseguite = await _prove.ProveEseguitePerMetodoAsync(idMetodi, f.Periodo.Dal, f.Periodo.Al, ct);
            fascicolo = MotoreFascicoloMetodo.Calcola(k, f.PeriodoPt, f.PeriodoDoppi, f.PeriodoDiluizioni, f.Esterni, f.Operatore,
                metodi, pt, doppi, eseguite, DateTime.Today, esclusi);
            if (fascicolo is null) avviso = "Il metodo scelto non è tra i metodi accreditati con procedura attiva in ArcLab.";
            else pp = await PpAsync(k, ct);
        }
        var nomeOperatore = fascicolo?.OperatoriDisponibili.FirstOrDefault(o => o.IdOperatore == f.Operatore)?.Nome;
        return new ModelloFascicoloMetodo(f, MotoreFascicoloOperatore.MetodiPerFiltro(metodi), fascicolo, pp, avviso, nomeOperatore);
    }

    /// <summary>PP vigente collegata al metodo (collegamenti delle procedure di prova, estesi alle altre revisioni).</summary>
    private async Task<InfoPpFascicolo?> PpAsync(string chiave, CancellationToken ct)
    {
        var mappe = await _linkPp.MappeAsync(ct);
        if (!mappe.PerChiave.TryGetValue(chiave, out var codice)) return null;
        var proc = await _pp.ProceduraAsync(codice, ct);
        if (proc is null) return new InfoPpFascicolo(codice, null, null, null);
        var vigente = (await _pp.RevisioniAsync(proc.IdProceduraProva, ct)).FirstOrDefault(r => r.Vigente);
        return new InfoPpFascicolo(codice, proc.Parametro, vigente?.NumeroRevisione, vigente?.DataRevisione);
    }

    [HttpGet("Qualita/FascicoloMetodo")]
    public async Task<IActionResult> Index(string? metodo, int? id, int? operatore, DateTime? dal, DateTime? al, string? tipo,
        DateTime? ptDal, DateTime? ptAl, DateTime? dpDal, DateTime? dpAl, DateTime? dlDal, DateTime? dlAl, CancellationToken ct)
    {
        ViewData["Titolo"] = "Fascicolo metodo";
        var f = Filtri(metodo, operatore, dal, al, tipo, ptDal, ptAl, dpDal, dpAl, dlDal, dlAl);
        return View(await CaricaAsync(f, id, ct));
    }

    [HttpGet("Qualita/FascicoloMetodo/Excel")]
    public async Task<IActionResult> Excel(string? metodo, int? id, int? operatore, DateTime? dal, DateTime? al, string? tipo,
        DateTime? ptDal, DateTime? ptAl, DateTime? dpDal, DateTime? dpAl, DateTime? dlDal, DateTime? dlAl, CancellationToken ct)
    {
        var m = await CaricaAsync(Filtri(metodo, operatore, dal, al, tipo, ptDal, ptAl, dpDal, dpAl, dlDal, dlAl), id, ct);
        var f = m.Filtri;
        if (m.Fascicolo is not { } fa) return Redirect(Url.Content("~/Qualita/FascicoloMetodo?") + f.Query());

        using var wb = new XLWorkbook();
        var titolo = $"Fascicolo metodo {fa.Parametro} – {fa.Riferimento}" + (m.NomeOperatore is null ? "" : $" – operatore {m.NomeOperatore}")
            + $" – {f.DescrizioneTipo} – estratto il {DateTime.Today:dd/MM/yyyy} da ArcLab";

        // Riepilogo, con i periodi di ogni sezione.
        var sezioni = Sezioni(m);
        var righeRiep = sezioni.Select(s => new object?[] { s.Nome, s.Periodo.Descrizione, s.C.Totale, s.C.Ok, s.C.Attenzione, s.C.Fuori, s.C.NonValutabili, Classe(s.C) }).ToList();
        var coloriRiep = sezioni.Select(s => FascicoloOperatoreController.Colore(s.C)).ToList();
        righeRiep.Add(new object?[] { "PT OK dopo l'ultimo insoddisfacente", null, fa.OkDopoUltimoFail });
        coloriRiep.Add(null);
        if (fa.Qualitativi is { } q)
        {
            // 08/12/2026: metodi qualitativi, come la tabella del report Access CQest (EL 18).
            righeRiep.Add(new object?[] { "Metodo qualitativo (PT)", $"VP {q.Vp} · FN {q.Fn} · VN {q.Vn} · FP {q.Fp}",
                null, null, null, null, null, $"Sensibilità {MotoreQualitativi.Percento(q.Sensibilita)} · specificità {MotoreQualitativi.Percento(q.Specificita)}" });
            coloriRiep.Add(q.Bassa ? "#F8CBAD" : null);
        }
        righeRiep.Add(new object?[] { "Revisioni ArcLab", string.Join(" / ", fa.Revisioni.Select(r => r.Descrizione)) });
        coloriRiep.Add(null);
        righeRiep.Add(new object?[] { "Procedura di prova", m.Pp is null ? "nessuna PP collegata" : m.Pp.Descrizione });
        coloriRiep.Add(null);
        FascicoloOperatoreController.Foglio(wb, "Riepilogo", titolo,
            new[] { "Sezione", "Periodo", "Prove", "Entro limite / OK", "Attenzione / dubbie", "Fuori limite / insoddisfacenti", "Senza limite / non valutabili", "Classe" },
            righeRiep, coloriRiep);

        // PT
        FascicoloOperatoreController.Foglio(wb, "PT", titolo,
            new[] { "Data", "Esterno / interno", "Revisione", "N. QM", "Cod. campione", "Circuito", "Matrice", "Trovato", "Atteso", "Z-score", "Esito", "Operatore", "Commenti", "Azioni intraprese", "Esito delle azioni" },
            fa.ProvePt.Select(p => new object?[] { p.Data, p.Esterno ? "esterno" : "interno", p.Metodica, p.IdQm, p.NumeroCampione, p.Circuito, p.Matrice,
                p.Trovato, p.Atteso, p.Z, FascicoloOperatoreController.EtichettaPt(MotoreFascicoloOperatore.EsitoDiPt(p)), p.Operatore, p.Commenti, p.AzioniIntraprese, p.EsitoAzioni }).ToList(),
            fa.ProvePt.Select(p => FascicoloOperatoreController.ColoreEsito(MotoreFascicoloOperatore.EsitoDiPt(p))).ToList());

        // Prove in doppio e diluizioni: tutte le prove del metodo nel periodo.
        FascicoloOperatoreController.Foglio(wb, "Doppi", titolo,
            new[] { "Tipo", "Metodo", "Campione", "Data", "Val 1", "Val 2", "Valore controllato", "Limite", "Esito", "Operatore" },
            fa.ProveDoppi.Select(p => new object?[] { DoppiController.NomeBreve(p.Tipo), p.Metodo, p.Campione, p.Data, p.V1, p.V2,
                p.Tipo switch { TipoDoppio.Micro => p.DifferenzaLog, TipoDoppio.Chimici => p.Differenza, _ => p.Chi2 },
                p.Tipo switch { TipoDoppio.Micro or TipoDoppio.Chimici => p.Precisione, _ => ProvaDoppio.Chi2Limite95 },
                DoppiController.Etichetta(p.Esito), p.Operatore }).ToList(),
            fa.ProveDoppi.Select(p => FascicoloOperatoreController.ColoreEsito(MotoreFascicoloOperatore.EsitoDiDoppio(p))).ToList());
        FascicoloOperatoreController.Foglio(wb, "Diluizioni", titolo,
            new[] { "Metodo", "Campione", "Data", "Val 1", "Val 2", "Val 3", "Val 4", "χ²", "χ² teorico", "Esito", "Operatore" },
            fa.ProveDiluizioni.Select(p => new object?[] { p.Metodo, p.Campione, p.Data, p.V1, p.V2, p.V3, p.V4, p.Chi2DiluizioniUsato,
                ProvaDoppio.Chi2DiluizioniTeorico, DoppiController.Etichetta(p.Esito), p.Operatore }).ToList(),
            fa.ProveDiluizioni.Select(p => FascicoloOperatoreController.ColoreEsito(MotoreFascicoloOperatore.EsitoDiDoppio(p))).ToList());

        // Operatori
        FascicoloOperatoreController.Foglio(wb, "Operatori", titolo,
            new[] { "Operatore", "In servizio", "Prove eseguite", "PT", "PT esterni", "PT interni", "PT dubbi", "PT insoddisfacenti", "Classe PT",
                "Prove in doppio", "Doppi attenzione", "Doppi fuori limite", "Classe doppi", "χ² diluizioni", "χ² oltre 3,842", "Classe χ²", "Nota" },
            fa.Operatori.Select(o => new object?[] { o.Nome, o.InServizio ? "sì" : "no", o.ProveEseguite, o.Pt.Totale, o.PtEsterni.Totale, o.PtInterni.Totale,
                o.Pt.Attenzione, o.Pt.Fuori, Classe(o.Pt), o.Doppi.Totale, o.Doppi.Attenzione, o.Doppi.Fuori, Classe(o.Doppi),
                o.Diluizioni.Totale, o.Diluizioni.Fuori, Classe(o.Diluizioni), o.SenzaControlli ? "nessun controllo nel periodo" : null }).ToList(),
            fa.Operatori.Select(o => o.HaNc ? "#F8CBAD" : o.SenzaControlli ? "#FFE699" : null).ToList());

        await _audit.RegistraAsync(AreaFunzionale.Qualita, "qualita.fascicolometodo.esporta", EsitoOperazione.Successo, "FascicoloMetodo",
            fa.Chiave, new { f.Metodo, f.Operatore, Periodo = f.Periodo.Descrizione, PeriodoPt = f.PeriodoPt.Descrizione,
                PeriodoDoppi = f.PeriodoDoppi.Descrizione, PeriodoDiluizioni = f.PeriodoDiluizioni.Descrizione, f.Tipo }, ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var nome = string.Concat(fa.Parametro.Where(char.IsLetterOrDigit));
        if (nome.Length > 40) nome = nome[..40];
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Fascicolo_metodo_{nome}_{DateTime.Today:yyyyMMdd}.xlsx");
    }

    /// <summary>Sezioni del riepilogo (con «tutti» i PT esterni, interni e totale), con il loro periodo.</summary>
    public static List<(string Nome, PeriodoFascicolo Periodo, ContiFascicolo C)> Sezioni(ModelloFascicoloMetodo m) => Sezioni(m.Vista!);

    /// <summary>Sezioni del riepilogo di un fascicolo (anche nella serie).</summary>
    public static List<(string Nome, PeriodoFascicolo Periodo, ContiFascicolo C)> Sezioni(VistaFascicoloMetodo f)
    {
        var fa = f.Fascicolo;
        var s = new List<(string, PeriodoFascicolo, ContiFascicolo)>();
        if (f.Esterni != false) s.Add(("PT esterni", f.PeriodoPt, fa.PtEsterni));
        if (f.Esterni != true) s.Add(("PT interni", f.PeriodoPt, fa.PtInterni));
        if (f.Esterni is null) s.Add(("PT totale", f.PeriodoPt, fa.Pt));
        s.Add(("Prove in doppio (micro, chimici, MPN)", f.PeriodoDoppi, fa.Doppi));
        s.Add(("χ² diluizioni", f.PeriodoDiluizioni, fa.Diluizioni));
        return s;
    }

    private static string? Classe(ContiFascicolo c) => c.Totale == 0 ? null : c.Classe;
}

/// <summary>PP vigente collegata al metodo.</summary>
public sealed record InfoPpFascicolo(string Codice, string? Parametro, int? Revisione, DateTime? DataRevisione)
{
    /// <summary>«PP07-36 rev. 09 del 12/02/2024».</summary>
    public string Descrizione => Codice + (Revisione is int r ? $" rev. {r:00}" : "") + (DataRevisione is DateTime d ? $" del {d:dd/MM/yyyy}" : "");
}

public sealed record ModelloFascicoloMetodo(FascicoloMetodoController.FiltriFascicoloMetodo Filtri, IReadOnlyList<(string Chiave, string Nome)> Metodi,
    FascicoloMetodo? Fascicolo, InfoPpFascicolo? Pp, string? Avviso, string? NomeOperatore)
{
    /// <summary>Dati per la vista condivisa _Contenuto (08/12/2026).</summary>
    public VistaFascicoloMetodo? Vista => Fascicolo is null ? null
        : new VistaFascicoloMetodo(Fascicolo, Pp, Filtri.Periodo, Filtri.PeriodoPt, Filtri.PeriodoDoppi, Filtri.PeriodoDiluizioni, Filtri.Tipo,
            Filtri.Operatore, NomeOperatore);
}

/// <summary>
/// (08/12/2026) Quello che serve alla vista condivisa del fascicolo di un metodo (Views/FascicoloMetodo/_Contenuto.cshtml),
/// usata dal Fascicolo metodo e dai Fascicoli metodo in serie. <paramref name="Periodo"/> è il periodo unico (prove eseguite e
/// link al fascicolo operatore); <paramref name="Prefisso"/> rende unici gli id quando nella pagina ci sono più fascicoli;
/// <paramref name="Numero"/> e <paramref name="Totale"/> solo nella serie.
/// </summary>
public sealed record VistaFascicoloMetodo(FascicoloMetodo Fascicolo, InfoPpFascicolo? Pp, PeriodoFascicolo Periodo, PeriodoFascicolo PeriodoPt,
    PeriodoFascicolo PeriodoDoppi, PeriodoFascicolo PeriodoDiluizioni, string Tipo, int? Operatore, string? NomeOperatore,
    string Prefisso = "", int? Numero = null, int? Totale = null)
{
    /// <summary>true = solo esterni, false = solo interni, null = tutti.</summary>
    public bool? Esterni => Tipo switch { "esterni" => true, "interni" => false, _ => null };
    /// <summary>Descrizione del tipo di PT.</summary>
    public string DescrizioneTipo => Tipo switch { "esterni" => "solo PT esterni", "interni" => "solo PT interni", _ => "PT esterni e interni" };
}
