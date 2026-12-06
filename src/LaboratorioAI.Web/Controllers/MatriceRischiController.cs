using ClosedXML.Excel;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.Qualita;
using LaboratorioAI.IA;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>Riga dell'elenco delle schede: punteggio massimo e conteggi per livello.</summary>
public sealed record RigaElencoMatrice(SchedaRischioMetodo Scheda, int MaxPxG, int Alarp, int Inaccettabili, int? Area, string? Decisione, bool DaRivedere = false)
{
    public LivelloRischio Livello => MotoreMatriceRischi.Livello(MaxPxG);
}

public sealed class ModelloMatriceRischi
{
    public List<RevisioneMatriceRischi> Revisioni { get; init; } = new();
    public RevisioneMatriceRischi? Revisione { get; init; }
    public List<RigaElencoMatrice> Righe { get; init; } = new();
    public List<string> Matrici { get; init; } = new();
    public List<string> Reparti { get; init; } = new();
    public string? Matrice { get; init; }
    public string? Reparto { get; init; }
    public string? Livello { get; init; }
    public bool PuoGestire { get; init; }
    public bool PuoImportare { get; init; }
    public int TotaleSchede { get; init; }
}

public sealed class SchedaCompleta
{
    public required SchedaRischioMetodo Scheda { get; init; }
    public List<VoceMatriceRischi> Voci { get; init; } = new();
    public ValutazioneSchedaRischio? Valutazione { get; init; }
    public List<DicituraRdpScheda> Diciture { get; init; } = new();
    public int MaxPxG => Voci.Count == 0 ? 0 : Voci.Max(v => MotoreMatriceRischi.PxG(v.Probabilita, v.Gravita));
}

public sealed class ModelloSchedaRischio
{
    public required RevisioneMatriceRischi Revisione { get; init; }
    public List<RevisioneMatriceRischi> Revisioni { get; init; } = new();
    public required SchedaCompleta Dati { get; init; }
    public bool Modificabile { get; init; }
    public bool PuoGestire { get; init; }
    public bool DaRivedere { get; init; }
    public string? ValutazionePrecedente { get; init; }
    public int? Precedente { get; init; }
    public int? Successiva { get; init; }
    public List<AreaCompetenzaPt> Aree { get; init; } = new();
}

public sealed record RigaCollegamento(SchedaRischioMetodo Scheda, HashSet<int> Metodi, bool Proposti);

public sealed record ModelloCollegamenti(List<RigaCollegamento> Righe, List<ProvaPt> Metodi, bool PuoGestire);

public sealed class ModelloStampaMatrice
{
    public required RevisioneMatriceRischi Revisione { get; init; }
    public List<SchedaCompleta> Schede { get; init; } = new();
}

/// <summary>
/// Matrice dei rischi per metodo (05/12/2026, claude/definizione-qualita-matrice-rischi.md): sostituisce il file Excel
/// Mod. Q03_A. Fase 1: import dal file, elenco, scheda, riesame (bozza → approvata), stampa ed Excel, aree di competenza PT.
/// </summary>
[RichiedePermesso(Permessi.QualitaConsulta)]
public class MatriceRischiController : Controller
{
    private readonly ServizioMatriceRischi _servizio;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;
    private readonly IClientAnthropic _ia;

    public MatriceRischiController(ServizioMatriceRischi servizio, IContestoUtente utente, IServizioAudit audit, IClientAnthropic ia)
    {
        _servizio = servizio; _utente = utente; _audit = audit; _ia = ia;
    }

    private bool PuoGestire => _utente.HaPermesso(Permessi.QualitaGestisci);
    private string? Chi => _utente.NomeCompleto ?? _utente.Email;

    private Task Audit(string azione, object dati, CancellationToken ct) =>
        _audit.RegistraAsync(AreaFunzionale.Qualita, azione, EsitoOperazione.Successo, "MatriceRischi", null, dati, ct);

    private async Task<List<SchedaCompleta>> SchedeCompleteAsync(RevisioneMatriceRischi rev, int? idScheda, CancellationToken ct)
    {
        // 06/12/2026: le schede disattivate (metodo non più accreditato) spariscono dalla bozza ma restano nelle revisioni approvate.
        var idRevisione = rev.IdRevisioneMatriceRischi;
        var schede = (await _servizio.SchedeAsync(ct, tutte: rev.Stato != StatoRevisioneMatrice.Bozza)).Where(s => idScheda is null || s.IdSchedaRischioMetodo == idScheda).ToList();
        var voci = (await _servizio.VociAsync(idRevisione, idScheda, ct)).ToLookup(v => v.IdSchedaRischioMetodo);
        var val = (await _servizio.ValutazioniAsync(idRevisione, idScheda, ct)).ToDictionary(v => v.IdSchedaRischioMetodo);
        var dic = (await _servizio.DicitureAsync(idRevisione, idScheda, ct)).ToLookup(d => d.IdSchedaRischioMetodo);
        return schede.Where(s => voci[s.IdSchedaRischioMetodo].Any())
            .Select(s => new SchedaCompleta
            {
                Scheda = s, Voci = voci[s.IdSchedaRischioMetodo].OrderBy(v => v.Ordine).ToList(),
                Valutazione = val.GetValueOrDefault(s.IdSchedaRischioMetodo), Diciture = dic[s.IdSchedaRischioMetodo].ToList()
            }).ToList();
    }

    [HttpGet("Qualita/MatriceRischi")]
    public async Task<IActionResult> Index(int? rev, string? matrice, string? reparto, string? livello, CancellationToken ct)
    {
        ViewData["Titolo"] = "Matrice dei rischi per metodo";
        var revisione = await _servizio.RevisioneAsync(rev, ct);
        var righe = new List<RigaElencoMatrice>();
        var tutte = new List<SchedaCompleta>();
        if (revisione is not null)
        {
            tutte = await SchedeCompleteAsync(revisione, null, ct);
            var prec = await PrecedenteAsync(revisione, ct);
            righe = tutte.Select(s =>
            {
                var pxg = s.Voci.Select(v => MotoreMatriceRischi.PxG(v.Probabilita, v.Gravita)).ToList();
                return new RigaElencoMatrice(s.Scheda, s.MaxPxG,
                    pxg.Count(x => MotoreMatriceRischi.Livello(x) == LivelloRischio.Alarp),
                    pxg.Count(x => MotoreMatriceRischi.Livello(x) == LivelloRischio.Inaccettabile),
                    s.Valutazione?.NumeroAreaCompetenza, s.Valutazione?.Decisione, DaRivedere(s, revisione, prec));
            }).ToList();
        }
        var filtrate = righe
            .Where(r => string.IsNullOrEmpty(matrice) || r.Scheda.Matrice == matrice)
            .Where(r => string.IsNullOrEmpty(reparto) || r.Scheda.Reparto == reparto)
            .Where(r => livello switch
            {
                "alarp" => r.Livello >= LivelloRischio.Alarp,
                "inaccettabile" => r.Livello == LivelloRischio.Inaccettabile,
                _ => true
            }).ToList();
        return View(new ModelloMatriceRischi
        {
            Revisioni = await _servizio.RevisioniAsync(ct), Revisione = revisione, Righe = filtrate, TotaleSchede = righe.Count,
            Matrici = righe.Select(r => r.Scheda.Matrice).OfType<string>().Distinct().Order().ToList(),
            Reparti = righe.Select(r => r.Scheda.Reparto).OfType<string>().Distinct().Order().ToList(),
            Matrice = matrice, Reparto = reparto, Livello = livello, PuoGestire = PuoGestire,
            PuoImportare = PuoGestire && await _servizio.PuoImportareAsync(ct)
        });
    }

    [HttpGet("Qualita/MatriceRischi/Scheda/{id:int}")]
    public async Task<IActionResult> Scheda(int id, int? rev, CancellationToken ct)
    {
        var revisione = await _servizio.RevisioneAsync(rev, ct);
        if (revisione is null) return RedirectToAction(nameof(Index));
        var dati = (await SchedeCompleteAsync(revisione, id, ct)).FirstOrDefault();
        if (dati is null) { TempData["Errore"] = "Scheda non presente in questa revisione."; return RedirectToAction(nameof(Index), new { rev = revisione.IdRevisioneMatriceRischi }); }
        var ordine = (await SchedeCompleteAsync(revisione, null, ct)).Select(s => s.Scheda.IdSchedaRischioMetodo).ToList();
        var pos = ordine.IndexOf(id);
        var prec = await PrecedenteAsync(revisione, ct);
        ViewData["Titolo"] = "Matrice dei rischi · " + dati.Scheda.Nome;
        return View(new ModelloSchedaRischio
        {
            Revisione = revisione, Revisioni = await _servizio.RevisioniAsync(ct), Dati = dati,
            Modificabile = PuoGestire && revisione.Stato == StatoRevisioneMatrice.Bozza, PuoGestire = PuoGestire,
            Precedente = pos > 0 ? ordine[pos - 1] : null, Successiva = pos >= 0 && pos < ordine.Count - 1 ? ordine[pos + 1] : null,
            Aree = await _servizio.AreeAsync(ct),
            DaRivedere = DaRivedere(dati, revisione, prec), ValutazionePrecedente = prec?.Valutazioni.GetValueOrDefault(id)
        });
    }

    [HttpPost("Qualita/MatriceRischi/Scheda/{id:int}"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> SalvaScheda(int id, int rev, SalvataggioSchedaRischio dati, string? poi, CancellationToken ct)
    {
        try
        {
            await _servizio.SalvaSchedaAsync(rev, id, dati, Chi, ct);
            await Audit("matrice-rischi.salva-scheda", new { rev, id }, ct);
            TempData["Messaggio"] = "Scheda salvata.";
        }
        catch (InvalidOperationException ex) { TempData["Errore"] = ex.Message; }
        var vai = int.TryParse(poi, out var p) ? p : id;
        return RedirectToAction(nameof(Scheda), new { id = vai, rev });
    }

    [HttpPost("Qualita/MatriceRischi/Importa"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    [RequestSizeLimit(30_000_000)]
    public async Task<IActionResult> Importa(IFormFile? file, [FromServices] ImportatoreMatriceRischiExcel importatore, CancellationToken ct)
    {
        if (file is null || file.Length == 0) { TempData["Errore"] = "Scegli il file Excel della matrice (Mod. Q03_A)."; return RedirectToAction(nameof(Index)); }
        try
        {
            await using var s = file.OpenReadStream();
            using var ms = new MemoryStream();
            await s.CopyToAsync(ms, ct);
            ms.Position = 0;
            var m = importatore.Leggi(ms);
            var idRev = await _servizio.ImportaAsync(m, Chi, ct);
            await Audit("matrice-rischi.importa", new { file.FileName, Schede = m.Schede.Count, Aree = m.Aree.Count, m.Avvisi }, ct);
            TempData["Messaggio"] = $"Importate {m.Schede.Count} schede ({m.Schede.Sum(x => x.Voci.Count)} righe di rischio) e {m.Aree.Count} aree di competenza PT."
                + (m.Avvisi.Count > 0 ? " Avvisi: " + string.Join(" · ", m.Avvisi) : "");
            return RedirectToAction(nameof(Index), new { rev = idRev });
        }
        catch (InvalidOperationException ex) { TempData["Errore"] = ex.Message; }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            TempData["Errore"] = "Non riesco a leggere il file: " + ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Qualita/MatriceRischi/NuovaRevisione"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> NuovaRevisione(CancellationToken ct)
    {
        try
        {
            var id = await _servizio.NuovaRevisioneAsync(Chi, ct);
            await Audit("matrice-rischi.nuova-revisione", new { id }, ct);
            // 06/12/2026 (fase 2): il nuovo riesame si ricalcola subito con i dati aggiornati.
            string esito;
            try { esito = " " + MessaggioRicalcolo(await _servizio.RicalcolaAsync(id, true, Chi, ct), true); }
            catch (Exception ex) when (ex is not OperationCanceledException) { esito = " Ricalcolo non riuscito (" + ex.Message + "): riprova con «Ricalcola»."; }
            TempData["Messaggio"] = "Nuovo riesame aperto in bozza (copia dell'ultima revisione approvata)." + esito;
            return RedirectToAction(nameof(Index), new { rev = id });
        }
        catch (InvalidOperationException ex) { TempData["Errore"] = ex.Message; return RedirectToAction(nameof(Index)); }
    }

    private static string MessaggioRicalcolo(EsitoRicalcoloMatrice e, bool applica) =>
        $"Ricalcolate {e.Righe} righe su {e.Schede} schede" + (applica ? " (dettaglio e probabilità aggiornati con le proposte)." : " (solo proposte: usale riga per riga nella scheda).")
        + (e.Automatici.Count > 0 ? $" Per {e.Automatici.Count} schede ho usato l'abbinamento automatico ai metodi ArcLab: controllalo e salvalo in «Collega metodi ArcLab»." : "")
        + (e.SenzaCollegamento.Count > 0 ? $" Schede senza metodi ArcLab (nemmeno automatici), calcolate solo le NC: {string.Join(", ", e.SenzaCollegamento)} → «Collega metodi ArcLab»." : "");

    [HttpPost("Qualita/MatriceRischi/Ricalcola/{rev:int}"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> Ricalcola(int rev, bool applica, CancellationToken ct)
    {
        try
        {
            var e = await _servizio.RicalcolaAsync(rev, applica, Chi, ct);
            await Audit("matrice-rischi.ricalcola", new { rev, applica, e.Schede, e.Righe }, ct);
            TempData["Messaggio"] = MessaggioRicalcolo(e, applica);
        }
        catch (InvalidOperationException ex) { TempData["Errore"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { rev });
    }

    [HttpGet("Qualita/MatriceRischi/Collegamenti")]
    public async Task<IActionResult> Collegamenti(CancellationToken ct)
    {
        ViewData["Titolo"] = "Matrice dei rischi · metodi ArcLab";
        var schede = await _servizio.SchedeAsync(ct);
        var metodi = (await _servizio.MetodiArcLabAsync(ct)).GroupBy(m => m.IdMetodo).Select(g => g.First())
            .OrderBy(m => m.NomeParametro).ThenBy(m => m.RifBiblio).ToList();
        var salvati = await _servizio.CollegamentiAsync(ct);
        var righe = schede.Select(s =>
        {
            var ok = salvati.TryGetValue(s.IdSchedaRischioMetodo, out var l) && l.Count > 0;
            var scelti = ok ? l! : CalcoliMatriceRischi.MetodiProposti(s.Nome, s.Metodo, metodi.Select(m => (m.IdMetodo, m.NomeParametro, m.RifBiblio))).ToList();
            return new RigaCollegamento(s, scelti.ToHashSet(), !ok);
        }).ToList();
        return View(new ModelloCollegamenti(righe, metodi, PuoGestire));
    }

    [HttpPost("Qualita/MatriceRischi/Collegamenti"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> SalvaCollegamenti(CancellationToken ct)
    {
        var schede = await _servizio.SchedeAsync(ct);
        var perScheda = schede.ToDictionary(s => s.IdSchedaRischioMetodo,
            s => Request.Form[$"m_{s.IdSchedaRischioMetodo}"].Select(v => int.TryParse(v, out var n) ? n : 0).Where(n => n > 0).ToList());
        await _servizio.SalvaCollegamentiAsync(perScheda, ct);
        await Audit("matrice-rischi.collegamenti", new { Schede = perScheda.Count(x => x.Value.Count > 0) }, ct);
        TempData["Messaggio"] = $"Collegamenti salvati ({perScheda.Count(x => x.Value.Count > 0)} schede con metodi ArcLab). Ora puoi ricalcolare la bozza.";
        return RedirectToAction(nameof(Collegamenti));
    }

    [HttpPost("Qualita/MatriceRischi/Scheda/{id:int}/Attiva"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> AttivaScheda(int id, bool attiva, int? rev, CancellationToken ct)
    {
        try
        {
            var nome = await _servizio.ImpostaAttivaSchedaAsync(id, attiva, ct);
            await Audit(attiva ? "matrice-rischi.riattiva-scheda" : "matrice-rischi.disattiva-scheda", new { id, nome }, ct);
            TempData["Messaggio"] = attiva
                ? $"Scheda «{nome}» rimessa nella matrice: compare dal prossimo riesame (nella bozza aperta solo se ne fa già parte)."
                : $"Scheda «{nome}» tolta dalla matrice: non compare più nella bozza e nei prossimi riesami; resta nelle revisioni già approvate.";
        }
        catch (InvalidOperationException ex) { TempData["Errore"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { rev });
    }

    // ── Fase 3 (06/12/2026): valutazione complessiva proposta dall'AI, avviso «da rivedere» ──────────────────────────

    /// <summary>Dati della revisione approvata precedente: P per scheda e aspetto, valutazioni per scheda.</summary>
    private sealed record DatiPrecedenti(Dictionary<int, Dictionary<AspettoRischio, int>> Probabilita, Dictionary<int, string?> Valutazioni);

    private async Task<DatiPrecedenti?> PrecedenteAsync(RevisioneMatriceRischi rev, CancellationToken ct)
    {
        var p = await _servizio.RevisionePrecedenteAsync(rev, ct);
        if (p is null) return null;
        var voci = await _servizio.VociAsync(p.IdRevisioneMatriceRischi, null, ct);
        var val = await _servizio.ValutazioniAsync(p.IdRevisioneMatriceRischi, null, ct);
        return new DatiPrecedenti(
            voci.GroupBy(v => v.IdSchedaRischioMetodo).ToDictionary(g => g.Key, g => g.GroupBy(v => v.Aspetto).ToDictionary(x => x.Key, x => x.First().Probabilita)),
            val.ToDictionary(v => v.IdSchedaRischioMetodo, v => v.ValutazioneComplessiva));
    }

    private static bool DaRivedere(SchedaCompleta s, RevisioneMatriceRischi rev, DatiPrecedenti? prec) =>
        rev.Stato == StatoRevisioneMatrice.Bozza && prec is not null &&
        ValutazioneMatriceAi.DaRivedere(s.Valutazione?.ValutazioneComplessiva, prec.Valutazioni.GetValueOrDefault(s.Scheda.IdSchedaRischioMetodo),
            s.Voci.Select(v => (v.Aspetto, v.Probabilita, v.ProbabilitaProposta)),
            prec.Probabilita.GetValueOrDefault(s.Scheda.IdSchedaRischioMetodo) ?? new Dictionary<AspettoRischio, int>());

    private static string MessaggioAi(SchedaCompleta s, IEnumerable<RigaPerValutazione> righe, string? precedente) =>
        ValutazioneMatriceAi.Messaggio(s.Scheda.Metodo, s.Scheda.Matrice, s.Scheda.Reparto, righe,
            s.Valutazione?.Decisione, s.Valutazione?.NumeroAreaCompetenza, s.Valutazione?.NcClienti ?? 0, precedente);

    /// <summary>
    /// Proposta AI per una scheda, con i valori del form così come sono (anche non salvati). Restituisce solo il testo:
    /// lo mette nel riquadro la pagina, e si salva con «Salva».
    /// </summary>
    [HttpPost("Qualita/MatriceRischi/Scheda/{id:int}/ProponiValutazione"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> ProponiValutazione(int id, int rev, SalvataggioSchedaRischio dati, CancellationToken ct)
    {
        var revisione = await _servizio.RevisioneAsync(rev, ct);
        if (revisione is null || revisione.Stato != StatoRevisioneMatrice.Bozza) return BadRequest(new { errore = "La revisione non è in bozza." });
        var s = (await SchedeCompleteAsync(revisione, id, ct)).FirstOrDefault();
        if (s is null) return NotFound(new { errore = "Scheda non trovata." });
        var dalForm = dati.Voci.ToDictionary(v => v.Id);
        var righe = s.Voci.Select(v => dalForm.TryGetValue(v.IdVoceMatriceRischi, out var f)
            ? new RigaPerValutazione(v.Aspetto, f.Opportunita, f.Dettaglio, Math.Clamp(f.Probabilita, 0, 3), Math.Clamp(f.Gravita, 1, 3), f.Azioni)
            : new RigaPerValutazione(v.Aspetto, v.Opportunita, v.Dettaglio, v.Probabilita, v.Gravita, v.Azioni)).ToList();
        var conForm = new SchedaCompleta
        {
            Scheda = s.Scheda, Voci = s.Voci, Diciture = s.Diciture,
            Valutazione = new ValutazioneSchedaRischio { Decisione = dati.Decisione, NumeroAreaCompetenza = dati.NumeroAreaCompetenza, NcClienti = dati.NcClienti }
        };
        var prec = await PrecedenteAsync(revisione, ct);
        try
        {
            var r = await _ia.InterrogaConSistemaAsync(ValutazioneMatriceAi.Sistema,
                MessaggioAi(conForm, righe, prec?.Valutazioni.GetValueOrDefault(id) ?? s.Valutazione?.ValutazioneComplessiva), 900, ct);
            await Audit("matrice-rischi.proponi-valutazione", new { rev, id, r.TokenInput, r.TokenOutput }, ct);
            return Json(new { testo = r.Testo.Trim() });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return StatusCode(502, new { errore = "Proposta non riuscita: " + ex.Message });
        }
    }

    /// <summary>
    /// Proposte AI per tutte le schede della bozza la cui valutazione è ancora quella copiata dalla revisione precedente
    /// (o vuota): quelle già riscritte a mano non si toccano. 4 richieste alla volta; i testi vengono salvati nella bozza.
    /// </summary>
    [HttpPost("Qualita/MatriceRischi/ProponiTutte/{rev:int}"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> ProponiTutte(int rev, CancellationToken ct)
    {
        var revisione = await _servizio.RevisioneAsync(rev, ct);
        if (revisione is null || revisione.Stato != StatoRevisioneMatrice.Bozza)
        {
            TempData["Errore"] = "Le proposte si fanno solo su una revisione in bozza.";
            return RedirectToAction(nameof(Index), new { rev });
        }
        static string N(string? x) => System.Text.RegularExpressions.Regex.Replace(x ?? "", @"\s+", " ").Trim();
        var prec = await PrecedenteAsync(revisione, ct);
        var schede = (await SchedeCompleteAsync(revisione, null, ct))
            .Where(s => string.IsNullOrWhiteSpace(s.Valutazione?.ValutazioneComplessiva)
                        || N(s.Valutazione?.ValutazioneComplessiva) == N(prec?.Valutazioni.GetValueOrDefault(s.Scheda.IdSchedaRischioMetodo)))
            .ToList();
        var limite = new SemaphoreSlim(4);
        var risultati = await Task.WhenAll(schede.Select(async s =>
        {
            await limite.WaitAsync(ct);
            try
            {
                var righe = s.Voci.Select(v => new RigaPerValutazione(v.Aspetto, v.Opportunita, v.Dettaglio, v.Probabilita, v.Gravita, v.Azioni));
                var r = await _ia.InterrogaConSistemaAsync(ValutazioneMatriceAi.Sistema, MessaggioAi(s, righe, s.Valutazione?.ValutazioneComplessiva), 900, ct);
                return (Scheda: s, Testo: (string?)r.Testo.Trim(), Errore: (string?)null, Token: r.TokenInput + r.TokenOutput);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return (Scheda: s, Testo: (string?)null, Errore: (string?)ex.Message, Token: 0);
            }
            finally { limite.Release(); }
        }));
        foreach (var x in risultati.Where(x => !string.IsNullOrWhiteSpace(x.Testo)))
            await _servizio.SalvaValutazioneAsync(rev, x.Scheda.Scheda.IdSchedaRischioMetodo, x.Testo!, Chi, ct);
        var ok = risultati.Count(x => x.Testo is not null);
        var ko = risultati.Where(x => x.Errore is not null).ToList();
        await Audit("matrice-rischi.proponi-tutte", new { rev, Proposte = ok, Errori = ko.Count, Token = risultati.Sum(x => x.Token) }, ct);
        var saltate = (await SchedeCompleteAsync(revisione, null, ct)).Count - schede.Count;
        TempData["Messaggio"] = $"Valutazione complessiva proposta dall'AI per {ok} schede: rivedile una per una prima di approvare."
            + (saltate > 0 ? $" {saltate} schede non toccate perché la valutazione era già stata riscritta." : "")
            + (ko.Count > 0 ? $" Non riuscite: {string.Join(", ", ko.Select(x => x.Scheda.Scheda.Nome))} ({ko[0].Errore})." : "");
        return RedirectToAction(nameof(Index), new { rev });
    }

    [HttpPost("Qualita/MatriceRischi/Approva/{rev:int}"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> Approva(int rev, CancellationToken ct)
    {
        try
        {
            await _servizio.ApprovaAsync(rev, Chi, ct);
            await Audit("matrice-rischi.approva", new { rev }, ct);
            TempData["Messaggio"] = "Revisione approvata: da ora non si modifica più.";
        }
        catch (InvalidOperationException ex) { TempData["Errore"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { rev });
    }

    [HttpPost("Qualita/MatriceRischi/Annulla/{rev:int}"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> Annulla(int rev, CancellationToken ct)
    {
        try
        {
            await _servizio.AnnullaBozzaAsync(rev, Chi, ct);
            await Audit("matrice-rischi.annulla", new { rev }, ct);
            TempData["Messaggio"] = "Bozza annullata.";
        }
        catch (InvalidOperationException ex) { TempData["Errore"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Qualita/MatriceRischi/Stampa")]
    public async Task<IActionResult> Stampa(int? rev, int? scheda, CancellationToken ct)
    {
        var revisione = await _servizio.RevisioneAsync(rev, ct);
        if (revisione is null) return RedirectToAction(nameof(Index));
        ViewData["Titolo"] = "Matrice dei rischi · stampa";
        return View(new ModelloStampaMatrice { Revisione = revisione, Schede = await SchedeCompleteAsync(revisione, scheda, ct) });
    }

    [HttpGet("Qualita/MatriceRischi/Aree")]
    public async Task<IActionResult> Aree(CancellationToken ct)
    {
        ViewData["Titolo"] = "Aree di competenza PT";
        return View(await _servizio.AreeAsync(ct));
    }

    [HttpGet("Qualita/MatriceRischi/Excel")]
    public async Task<IActionResult> Excel(int? rev, CancellationToken ct)
    {
        var revisione = await _servizio.RevisioneAsync(rev, ct);
        if (revisione is null) return RedirectToAction(nameof(Index));
        var schede = await SchedeCompleteAsync(revisione, null, ct);
        var verde = XLColor.FromHtml("#0F766E");
        void Testata(IXLRange r)
        {
            r.Style.Font.Bold = true; r.Style.Fill.BackgroundColor = verde; r.Style.Font.FontColor = XLColor.White;
            r.Style.Alignment.WrapText = true; r.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
        void Livello(IXLCell c, int pxg)
        {
            var l = MotoreMatriceRischi.Livello(pxg);
            if (l == LivelloRischio.Nessuno) return;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml(MotoreMatriceRischi.Colore(l));
            c.Style.Font.FontColor = XLColor.FromHtml(MotoreMatriceRischi.ColoreTesto(l));
            c.Style.Font.Bold = true;
        }
        var stato = $"{revisione.Titolo} – {MotoreMatriceRischi.NomeStato(revisione.Stato)}" +
            (revisione.DataApprovazione is DateTime da ? $" il {da.ToLocalTime():dd/MM/yyyy}" : "");

        using var wb = new XLWorkbook();
        var rs = wb.Worksheets.Add("Riepilogo");
        rs.Cell(1, 1).Value = $"Matrice dei rischi legati ai metodi (Mod. Q03_A) – {stato}";
        rs.Cell(1, 1).Style.Font.Bold = true;
        var intest = new[] { "Scheda", "Metodo", "Matrice", "Reparto", "Area PT", "PxG max", "Livello", "Righe ALARP", "Righe inaccettabili", "NC clienti", "Decisione area PT" };
        for (var c = 0; c < intest.Length; c++) rs.Cell(3, c + 1).Value = intest[c];
        Testata(rs.Range(3, 1, 3, intest.Length));
        var r0 = 4;
        foreach (var s in schede)
        {
            var pxg = s.Voci.Select(v => MotoreMatriceRischi.PxG(v.Probabilita, v.Gravita)).ToList();
            rs.Cell(r0, 1).Value = s.Scheda.Nome;
            rs.Cell(r0, 2).Value = s.Scheda.Metodo;
            rs.Cell(r0, 3).Value = s.Scheda.Matrice ?? "";
            rs.Cell(r0, 4).Value = s.Scheda.Reparto ?? "";
            if (s.Valutazione?.NumeroAreaCompetenza is int a) rs.Cell(r0, 5).Value = a;
            rs.Cell(r0, 6).Value = s.MaxPxG;
            Livello(rs.Cell(r0, 6), s.MaxPxG);
            rs.Cell(r0, 7).Value = MotoreMatriceRischi.NomeLivello(MotoreMatriceRischi.Livello(s.MaxPxG));
            rs.Cell(r0, 8).Value = pxg.Count(x => MotoreMatriceRischi.Livello(x) == LivelloRischio.Alarp);
            rs.Cell(r0, 9).Value = pxg.Count(x => MotoreMatriceRischi.Livello(x) == LivelloRischio.Inaccettabile);
            rs.Cell(r0, 10).Value = s.Valutazione?.NcClienti ?? 0;
            rs.Cell(r0, 11).Value = s.Valutazione?.Decisione ?? "";
            r0++;
        }
        rs.SheetView.FreezeRows(3);
        rs.Columns().AdjustToContents();
        foreach (var col in rs.ColumnsUsed()) if (col.Width > 60) col.Width = 60;

        var nomi = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Riepilogo" };
        foreach (var s in schede)
        {
            var nome = new string(s.Scheda.Nome.Where(ch => !"[]:*?/\\".Contains(ch)).ToArray()).Trim();
            if (nome.Length > 31) nome = nome[..31];
            var base_ = nome; var k = 2;
            while (!nomi.Add(nome)) { var suff = $" ({k++})"; nome = (base_.Length + suff.Length > 31 ? base_[..(31 - suff.Length)] : base_) + suff; }
            var ws = wb.Worksheets.Add(nome);
            ws.Cell(1, 1).Value = "MATRICE DEI RISCHI LEGATI AI METODI";
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(2, 1).Value = s.Scheda.Metodo;
            ws.Cell(3, 1).Value = $"Matrice: {s.Scheda.Matrice} · Reparto: {s.Scheda.Reparto} · Settore: {s.Scheda.Settore} · {stato}";
            var h = new[] { "Aspetto/Processo", "Rischio / Opportunità", "Contesto", "Rischio/Opportunità (scostamento)", "Dettaglio scostamento", "Probabilità", "Gravità", "PxG", "Azioni in corso/attuate" };
            for (var c = 0; c < h.Length; c++) ws.Cell(5, c + 1).Value = h[c];
            Testata(ws.Range(5, 1, 5, h.Length));
            var r = 6;
            foreach (var v in s.Voci)
            {
                var pxg = MotoreMatriceRischi.PxG(v.Probabilita, v.Gravita);
                ws.Cell(r, 1).Value = MotoreMatriceRischi.Nome(v.Aspetto);
                ws.Cell(r, 2).Value = v.Opportunita ? "opportunità" : "rischio";
                ws.Cell(r, 3).Value = v.Contesto ?? "";
                ws.Cell(r, 4).Value = v.DescrizioneRischio ?? "";
                ws.Cell(r, 5).Value = v.Dettaglio ?? "";
                ws.Cell(r, 6).Value = v.Probabilita;
                ws.Cell(r, 7).Value = v.Gravita;
                ws.Cell(r, 8).Value = pxg;
                Livello(ws.Cell(r, 8), pxg);
                ws.Cell(r, 9).Value = v.Azioni ?? "";
                r++;
            }
            ws.Range(6, 1, Math.Max(6, r - 1), h.Length).Style.Alignment.WrapText = true;
            ws.Range(6, 1, Math.Max(6, r - 1), h.Length).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            r++;
            var val = s.Valutazione;
            var area = new (string, string?)[]
            {
                ("Riferibilità metrologica", val?.Riferibilita), ("Stabilità / robustezza", val?.Stabilita), ("Richieste clienti", val?.RichiesteClienti),
                ("Disponibilità PT", val?.DisponibilitaPt), ("Idoneità PT", val?.IdoneitaPt), ("Documentazione", val?.Documentazione),
                ("Decisione", val?.Decisione), ("N. area di competenza", val?.NumeroAreaCompetenza?.ToString()), ("NC da clienti", (val?.NcClienti ?? 0).ToString())
            };
            ws.Cell(r, 1).Value = "ATTRIBUZIONE AREA DI COMPETENZA PT"; ws.Cell(r, 1).Style.Font.Bold = true; r++;
            foreach (var (et, testo) in area) { ws.Cell(r, 1).Value = et; ws.Cell(r, 2).Value = testo ?? ""; r++; }
            r++;
            ws.Cell(r, 1).Value = "INDICAZIONI CHE DEVONO COMPARIRE SUL RAPPORTO DI PROVA"; ws.Cell(r, 1).Style.Font.Bold = true; ws.Cell(r, 9).Value = "Verificato"; r++;
            foreach (var d in s.Diciture) { ws.Cell(r, 1).Value = d.Testo; ws.Range(r, 1, r, 8).Merge().Style.Alignment.WrapText = true; ws.Cell(r, 9).Value = d.Verificata ? "SI" : "NO"; ws.Row(r).Height = 45; r++; }
            r++;
            ws.Cell(r, 1).Value = "VALUTAZIONE COMPLESSIVA"; ws.Cell(r, 1).Style.Font.Bold = true; r++;
            ws.Cell(r, 1).Value = val?.ValutazioneComplessiva ?? "";
            ws.Range(r, 1, r, 9).Merge().Style.Alignment.WrapText = true;
            ws.Row(r).Height = 75;
            var larghezze = new double[] { 28, 13, 22, 40, 50, 10, 9, 7, 40 };
            for (var c = 0; c < larghezze.Length; c++) ws.Column(c + 1).Width = larghezze[c];
            ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.FitToPages(1, 0);
        }
        await Audit("matrice-rischi.excel", new { rev = revisione.IdRevisioneMatriceRischi, Schede = schede.Count }, ct);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Matrice_rischi_metodi_{revisione.DataRiesame:yyyyMMdd}.xlsx");
    }
}
