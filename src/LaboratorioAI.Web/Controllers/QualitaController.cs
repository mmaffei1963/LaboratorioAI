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

    // (08/12/2026) Filtro «Tipo di piano» (attività dei piani ArcLab, scelta multipla): con un tipo scelto piani, stato e
    // prossima scadenza di ogni strumento si riferiscono solo ai piani di quel tipo (MotoreScadenzeStrumenti.PerAttivita).
    // Il contatore in home non usa questo filtro.
    [HttpGet("Qualita/Strumenti")]
    public async Task<IActionResult> Strumenti(bool tutti, [FromQuery] int[]? attivita, CancellationToken ct)
    {
        ViewData["Titolo"] = "Elenco strumenti";
        var scelte = AttivitaStrumenti.Valide(attivita);
        var elenco = MotoreScadenzeStrumenti.FiltraPerAttivita(await _repo.ElencoAsync(tutti, DateTime.Today, ct), scelte, DateTime.Today);
        return View(new ModelloElencoStrumenti(elenco, tutti, DateTime.Today) { Attivita = scelte });
    }

    /// <summary>Testo di ricerca di una riga dell'elenco (lo stesso della pagina, per l'Excel filtrato).</summary>
    public static string TestoRicerca(StrumentoElenco s) =>
        string.Join(" ", new[] { s.IdApparecchio.ToString(), s.Nome, s.Denominazione, s.CodiceStrumento, s.Seriale, s.Modello, s.Costruttore, s.Fornitore }
            .Where(x => !string.IsNullOrWhiteSpace(x))).ToLowerInvariant();

    /// <summary>(08/12/2026) Excel con gli stessi filtri della pagina: tipo di piano, gruppo, collocazione, stato e ricerca.</summary>
    [HttpGet("Qualita/Strumenti/Excel")]
    public async Task<IActionResult> StrumentiExcel(bool tutti, [FromQuery] int[]? attivita, int? gruppo, string? collocazione, int? stato, string? q,
        CancellationToken ct)
    {
        var scelte = AttivitaStrumenti.Valide(attivita);
        StatoScadenza? statoScelto = stato is int st && Enum.IsDefined(typeof(StatoScadenza), st) ? (StatoScadenza)st : null;
        var parole = (q ?? "").ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var elenco = MotoreScadenzeStrumenti.FiltraPerAttivita(await _repo.ElencoAsync(tutti, DateTime.Today, ct), scelte, DateTime.Today)
            .Where(s => MotoreScadenzeStrumenti.Visibile(s, scelte.Count > 0, statoScelto))
            .Where(s => gruppo is null || (int)s.Gruppo == gruppo)
            .Where(s => string.IsNullOrEmpty(collocazione) || s.Collocazione == collocazione)
            .Where(s => parole.Length == 0 || parole.All(TestoRicerca(s).Contains))
            .ToList();
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Strumenti");
        var conTipo = scelte.Count > 0;
        string[] intest = { "Cod. ArcLab", "Strumento", "Codice strumento", "Denominazione", "Gruppo", "Costruttore", "Modello", "Seriale",
            "Fornitore", "Collocazione", "In servizio dal", "In uso", conTipo ? "Piani del tipo scelto" : "Piani attivi", "Stato", "Prossima scadenza", "Piano",
            conTipo ? "Ultima esecuzione" : "Ultima taratura" };
        for (var c = 0; c < intest.Length; c++) ws.Cell(1, c + 1).Value = intest[c];
        var r = 2;
        foreach (var s in elenco)
        {
            object?[] v = { s.IdApparecchio, s.Nome, s.CodiceStrumento, s.Denominazione, ClassificatoreStrumento.Etichetta(s.Gruppo),
                s.Costruttore, s.Modello, s.Seriale, s.Fornitore, s.Collocazione, s.DataEsercizio, s.NonInUso ? "no" : "sì",
                s.PianiAttivi, MotoreScadenzeStrumenti.Etichetta(s.Stato), s.ProssimaScadenza, s.PianoProssimaScadenza,
                conTipo ? s.Piani.Max(p => p.UltimaEsecuzione) : s.UltimaTaratura };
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
        if (conTipo)
        {
            // Riga sotto la tabella con il tipo di piano scelto.
            ws.Cell(r + 1, 1).Value = "Tipo di piano: " + string.Join(", ", scelte.Select(AttivitaStrumenti.Etichetta));
            ws.Cell(r + 1, 1).Style.Font.Italic = true;
        }

        await _audit.RegistraAsync(AreaFunzionale.Qualita, "qualita.strumenti.esporta", EsitoOperazione.Successo,
            "Strumenti", null, new { Tutti = tutti, Attivita = scelte, Gruppo = gruppo, Collocazione = collocazione, Stato = stato, Righe = elenco.Count }, ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var tipo = conTipo ? "_" + string.Join("_", scelte.Select(a => AttivitaStrumenti.Etichetta(a).Replace(' ', '-'))) : "";
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Elenco_strumenti{tipo}_{DateTime.Today:yyyyMMdd}.xlsx");
    }

    // ── Elenchi stampabili (04/12/2026) ──────────────────────────────────────────────────
    // Tre elenchi, per tutti i tipi di strumento o solo per quelli scelti:
    //  «anagrafica» = elenco strumentazione di Access (denominazione, modello, seriale, date, n. istruzioni);
    //  «operatori»  = elenco strumentazione / operatori / piano (EL.07 di Access): piani attivi e operatori abilitati;
    //  «piani»      = strumenti con i piani (tarature e altri) con valori, limiti, frequenza, scadenza e stato.

    //  «scadenze»   = (04/12/2026) piani che scadono entro un periodo scelto, in ordine di scadenza, con scaduti e mai eseguiti.
    public static readonly string[] TipiElenco = { "piani", "scadenze", "anagrafica", "operatori" };
    public static readonly int[] PeriodiScadenze = { 7, 15, 30, 60, 90, 180, 365 };

    /// <summary>Una riga dell'elenco delle scadenze: un piano di uno strumento.</summary>
    public sealed record RigaScadenza(StrumentoElenco Strumento, PianoStrumento Piano, StatoScadenza Stato, int? Giorni);

    /// <summary>Cosa mostra l'elenco delle tarature in scadenza (04/12/2026).</summary>
    public static readonly (string Codice, string Testo)[] ModiScadenze =
    {
        ("tutte", "in scadenza nel periodo, più scadute e mai eseguite"),
        ("future", "solo in scadenza nel periodo (da oggi in avanti)"),
        ("scadute", "solo scadute nel periodo (negli ultimi giorni scelti)"),
    };

    /// <summary>
    /// Tarature per l'elenco delle scadenze, in ordine di scadenza (mai eseguite in testa). <paramref name="modo"/>:
    /// «tutte» = scadenza da oggi a oggi + <paramref name="giorni"/>, più tutte le scadute e le mai eseguite;
    /// «future» = solo da oggi a oggi + giorni; «scadute» = solo scadute da oggi − giorni a ieri.
    /// I piani senza data (a ore, a campioni) non ci sono.
    /// </summary>
    public static List<RigaScadenza> Scadenze(IEnumerable<StrumentoElenco> strumenti, DateTime oggi, int giorni, string modo) =>
        // Solo le tarature (attività 25 e 26, comprese verifiche intermedie e mappature registrate come taratura): decisione di Mirko 04/12/2026.
        strumenti.SelectMany(s => s.Piani.Where(p => AttivitaStrumenti.EUnaTaratura(p.IdAttivita)).Select(p => new RigaScadenza(s, p, MotoreScadenzeStrumenti.StatoPiano(p, oggi),
                p.Scadenza is DateTime d ? (int)(d.Date - oggi.Date).TotalDays : null)))
            .Where(r => r.Stato == StatoScadenza.MaiEseguito ? modo == "tutte"
                : r.Giorni is int g && modo switch
                {
                    "future" => g >= 0 && g <= giorni,
                    "scadute" => g < 0 && g >= -giorni,
                    _ => g <= giorni
                })
            .OrderBy(r => r.Stato == StatoScadenza.MaiEseguito ? 0 : 1).ThenBy(r => r.Piano.Scadenza)
            .ThenBy(r => r.Strumento.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();

    public static string ModoValido(string? modo) => ModiScadenze.Any(m => m.Codice == modo) ? modo! : "tutte";

    [HttpGet("Qualita/Elenchi")]
    public async Task<IActionResult> Elenchi(string? tipo, [FromQuery] int[]? gruppi, bool tutti, bool soloTarature,
        bool alfabetico, int? giorni, string? modo, CancellationToken ct)
    {
        ViewData["Titolo"] = "Elenchi strumenti";
        var t = TipiElenco.Contains(tipo) ? tipo! : TipiElenco[0];
        var elenco = await _repo.ElencoAsync(tutti, DateTime.Today, ct, pianiCompleti: true);
        var disponibili = elenco.Select(s => s.Gruppo).Distinct().OrderBy(g => (int)g).ToList();
        var scelti = (gruppi ?? Array.Empty<int>()).Select(g => (GruppoStrumento)g).Where(disponibili.Contains).ToList();
        var filtrato = Filtra(elenco, scelti, soloTarature);
        return View(new ModelloElenchiStrumenti(t, disponibili, scelti, tutti, soloTarature, alfabetico, filtrato, DateTime.Today)
        {
            Giorni = giorni is int gg && gg > 0 ? Math.Min(gg, 3650) : 30,
            Modo = ModoValido(modo)
        });
    }

    [HttpGet("Qualita/Elenchi/Excel")]
    public async Task<IActionResult> ElenchiExcel(string? tipo, [FromQuery] int[]? gruppi, bool tutti, bool soloTarature,
        int? giorni, string? modo, CancellationToken ct)
    {
        var t = TipiElenco.Contains(tipo) ? tipo! : TipiElenco[0];
        var elenco = await _repo.ElencoAsync(tutti, DateTime.Today, ct, pianiCompleti: true);
        var scelti = (gruppi ?? Array.Empty<int>()).Select(g => (GruppoStrumento)g).ToList();
        var filtrato = Filtra(elenco, scelti, soloTarature)
            .OrderBy(s => (int)s.Gruppo).ThenBy(s => s.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(t switch { "anagrafica" => "Strumentazione", "operatori" => "Operatori e piani", "scadenze" => "Scadenze", _ => "Piani e scadenze" });
        var righe = new List<(object?[] Valori, StatoScadenza? Stato)>();
        string[] intest;
        if (t == "scadenze")
        {
            var gg = giorni is int g0 && g0 > 0 ? Math.Min(g0, 3650) : 30;
            intest = new[] { "Scadenza", "Giorni", "Stato", "Cod. SDA", "Strumento", "Tipo", "N° di serie", "Collocazione", "Attività", "Piano",
                "Ultima esecuzione", "Frequenza", "Valore impostato", "Unità", "Limite inferiore", "Limite superiore", "Incertezza max ammessa", "Responsabili" };
            foreach (var x in Scadenze(filtrato, DateTime.Today, gg, ModoValido(modo)))
                righe.Add((new object?[] { x.Piano.Scadenza, x.Giorni, MotoreScadenzeStrumenti.Etichetta(x.Stato), x.Strumento.IdApparecchio, x.Strumento.Nome,
                    ClassificatoreStrumento.Etichetta(x.Strumento.Gruppo), x.Strumento.Seriale, x.Strumento.Collocazione, x.Piano.Attivita, x.Piano.NomePiano,
                    x.Piano.UltimaEsecuzione, x.Piano.Frequenza, x.Piano.ValoreImpostato ?? x.Piano.ValoreTeorico, x.Piano.Unita,
                    x.Piano.LimiteInferiore, x.Piano.LimiteSuperiore, x.Piano.IncertezzaMaxAmmessa, x.Piano.Responsabili }, x.Stato));
        }
        else if (t == "anagrafica")
        {
            intest = new[] { "Cod. SDA", "Denominazione", "Descrizione", "Tipo", "Modello", "N° di serie", "In esercizio", "Ricezione", "Collaudo", "N. istruzioni", "Collocazione", "In uso" };
            foreach (var s in filtrato)
                righe.Add((new object?[] { s.IdApparecchio, s.Nome, s.Denominazione, ClassificatoreStrumento.Etichetta(s.Gruppo), s.Modello, s.Seriale,
                    s.DataEsercizio, s.DataRicevimento, s.DataCollaudo, s.NumeroIstruzioni, s.Collocazione, s.NonInUso ? "no" : "sì" }, null));
        }
        else if (t == "operatori")
        {
            intest = new[] { "Cod. SDA", "Denominazione", "Tipo", "Attività", "Intervento (piano)", "Operatori abilitati" };
            foreach (var s in filtrato)
            {
                if (s.Piani.Count == 0) righe.Add((new object?[] { s.IdApparecchio, s.Nome, ClassificatoreStrumento.Etichetta(s.Gruppo), null, null, null }, null));
                foreach (var p in s.Piani)
                    righe.Add((new object?[] { s.IdApparecchio, s.Nome, ClassificatoreStrumento.Etichetta(s.Gruppo), p.Attivita, p.NomePiano, p.Responsabili }, null));
            }
        }
        else
        {
            intest = new[] { "Cod. SDA", "Denominazione", "Tipo", "N° di serie", "Attività", "Piano", "Valore impostato", "Unità", "Limite inferiore",
                "Limite superiore", "Incertezza max ammessa", "Frequenza", "Ultima esecuzione", "Scadenza", "Stato" };
            foreach (var s in filtrato)
            {
                if (s.Piani.Count == 0)
                    righe.Add((new object?[] { s.IdApparecchio, s.Nome, ClassificatoreStrumento.Etichetta(s.Gruppo), s.Seriale, null, null, null, null, null, null, null, null, null, null,
                        MotoreScadenzeStrumenti.Etichetta(StatoScadenza.SenzaPiano) }, StatoScadenza.SenzaPiano));
                foreach (var p in s.Piani)
                {
                    var st = MotoreScadenzeStrumenti.StatoPiano(p, DateTime.Today);
                    righe.Add((new object?[] { s.IdApparecchio, s.Nome, ClassificatoreStrumento.Etichetta(s.Gruppo), s.Seriale, p.Attivita, p.NomePiano,
                        p.ValoreImpostato ?? p.ValoreTeorico, p.Unita, p.LimiteInferiore, p.LimiteSuperiore, p.IncertezzaMaxAmmessa, p.Frequenza,
                        p.UltimaEsecuzione, p.Scadenza, MotoreScadenzeStrumenti.Etichetta(st) }, st));
                }
            }
        }
        for (var c = 0; c < intest.Length; c++) ws.Cell(1, c + 1).Value = intest[c];
        var r = 2;
        foreach (var (valori, stato) in righe)
        {
            for (var c = 0; c < valori.Length; c++)
            {
                var cella = ws.Cell(r, c + 1);
                switch (valori[c])
                {
                    case null: break;
                    case DateTime d: cella.Value = d; cella.Style.DateFormat.Format = "dd/mm/yyyy"; break;
                    case int n: cella.Value = n; break;
                    case double x: cella.Value = x; break;
                    default: cella.Value = valori[c]!.ToString(); break;
                }
            }
            if (stato is StatoScadenza.Scaduto or StatoScadenza.MaiEseguito)
                ws.Range(r, 1, r, valori.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8CBAD");
            else if (stato is StatoScadenza.InScadenza)
                (t == "scadenze" ? ws.Range(r, 1, r, valori.Length) : ws.Range(r, valori.Length, r, valori.Length))
                    .Style.Fill.BackgroundColor = XLColor.FromHtml("#FFE699");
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
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(1, 1);

        await _audit.RegistraAsync(AreaFunzionale.Qualita, "qualita.elenchi.esporta", EsitoOperazione.Successo,
            "Strumenti", null, new { Tipo = t, Gruppi = scelti.Select(g => g.ToString()), Tutti = tutti, SoloTarature = soloTarature, Righe = righe.Count }, ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Elenco_strumenti_{t}_{DateTime.Today:yyyyMMdd}.xlsx");
    }

    /// <summary>Strumenti dei tipi scelti (nessuno = tutti); con <paramref name="soloTarature"/> solo i piani di taratura.</summary>
    private static List<StrumentoElenco> Filtra(IReadOnlyList<StrumentoElenco> elenco, IReadOnlyCollection<GruppoStrumento> gruppi, bool soloTarature) =>
        elenco.Where(s => gruppi.Count == 0 || gruppi.Contains(s.Gruppo))
            .Select(s => soloTarature ? s with { Piani = s.Piani.Where(p => AttivitaStrumenti.EUnaTaratura(p.IdAttivita)).ToList() } : s)
            .ToList();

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

public sealed record ModelloElenchiStrumenti(string Tipo, IReadOnlyList<GruppoStrumento> GruppiDisponibili,
    IReadOnlyList<GruppoStrumento> GruppiScelti, bool Tutti, bool SoloTarature, bool Alfabetico,
    IReadOnlyList<StrumentoElenco> Elenco, DateTime Oggi)
{
    /// <summary>Elenco delle scadenze: periodo in giorni da oggi e se escludere scaduti e mai eseguiti.</summary>
    public int Giorni { get; init; } = 30;
    public string Modo { get; init; } = "tutte";
}

public sealed record ModelloElencoStrumenti(IReadOnlyList<StrumentoElenco> Elenco, bool Tutti, DateTime Oggi)
{
    /// <summary>(08/12/2026) Tipi di piano (attività ArcLab) scelti nel filtro; vuoto = tutti.</summary>
    public IReadOnlyList<int> Attivita { get; init; } = Array.Empty<int>();
}

/// <summary>Rapporto di taratura/mappatura fatto in LaboratorioAI (si scarica con una POST all'API del modulo).</summary>
public sealed record RapportoLabAi(string Tipo, string? Numero, DateTime Data, DateTime? Scadenza, string UrlRapporto, bool PuoScaricare, string UrlModulo);

public sealed record ModelloSchedaStrumento(SchedaStrumento Scheda, IReadOnlyList<RapportoLabAi> Rapporti, DateTime Oggi);
