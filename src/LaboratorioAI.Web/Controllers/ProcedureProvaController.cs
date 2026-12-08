using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.Qualita;
using LaboratorioAI.Documenti.Qualita;
using LaboratorioAI.Web.Autorizzazione;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

// Procedure di prova (PP) consultabili, fase 1 (07/12/2026). Definizione: docs\definizioni\definizione-qualita-procedure-prova.md.

public sealed record ModelloElencoPp(
    IReadOnlyList<RigaElencoPp> Righe, IReadOnlyDictionary<int, ProvaPt> Metodi,
    string? Testo, string? Reparto, string? Matrice, bool Disattivate, IReadOnlyList<string> Matrici, bool PuoGestire, int Totale);

/// <summary>Un file nell'anteprima del caricamento.</summary>
public sealed record FileAnteprimaPp(
    string Token, string NomeFile, DocumentoPpLetto? Documento, SituazioneCaricamentoPp? Situazione,
    InfoRevisionePp? Vigente, ProceduraProva? Esistente, string? Errore);

/// <summary>Scelte dell'anteprima per un file (model binding).</summary>
public sealed class SceltaFilePp
{
    public string Token { get; set; } = "";
    public string NomeFile { get; set; } = "";
    public bool Includi { get; set; }
    public string? Matrice { get; set; }
    public string? Reparto { get; set; }
    public string? LinkSharePoint { get; set; }
    public bool Sostituisci { get; set; }
    public bool Archivia { get; set; }
}

public sealed record ModelloSchedaPp(
    ProceduraProva Procedura, IReadOnlyList<InfoRevisionePp> Revisioni, InfoRevisionePp Revisione,
    IReadOnlyList<SezionePp> Sezioni, IReadOnlyList<ConfrontoSezionePp>? Confronto, InfoRevisionePp? RevisionePrecedente,
    IReadOnlyList<ProvaPt> MetodiCollegati, string? Evidenzia, bool PuoGestire);

public sealed record ModelloRicercaPp(string? Parola, IReadOnlyList<RisultatoRicercaPp> Risultati);

/// <summary>Una riga della pagina dei collegamenti: metodo ArcLab, PP proposte e PP salvata.</summary>
public sealed record RigaMetodoPp(ProvaPt Metodo, string? MatriceMetodo, PropostaPp Proposta, CollegamentoPp? Salvato);

public sealed record ModelloMetodiPp(IReadOnlyList<RigaMetodoPp> Righe, IReadOnlyList<RigaElencoPp> Procedure, bool PuoGestire);

[RichiedePermesso(Permessi.QualitaConsulta)]
public class ProcedureProvaController : Controller
{
    private const long LimiteCaricamento = 60L * 1024 * 1024;
    private readonly ServizioProcedureProva _servizio;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;

    public ProcedureProvaController(ServizioProcedureProva servizio, IContestoUtente utente, IServizioAudit audit)
    {
        _servizio = servizio; _utente = utente; _audit = audit;
    }

    private bool PuoGestire => _utente.HaPermesso(Permessi.QualitaGestisci);
    private string? Chi => _utente.NomeCompleto ?? _utente.Email;

    private Task Audit(string azione, string? id, object dati, CancellationToken ct) =>
        _audit.RegistraAsync(AreaFunzionale.Qualita, azione, EsitoOperazione.Successo, "ProcedureProva", id, dati, ct);

    // ── Elenco ───────────────────────────────────────────────────────────────────────────────────────────────────

    [HttpGet("Qualita/ProcedureProva")]
    public async Task<IActionResult> Index(string? testo, string? reparto, string? matrice, bool disattivate, CancellationToken ct)
    {
        ViewData["Titolo"] = "Procedure di prova";
        var tutte = await _servizio.ElencoAsync(disattivate, ct);
        var metodi = (await _servizio.MetodiArcLabAsync(ct)).ToDictionary(m => m.IdMetodo);
        var t = MotoreProcedureProva.Normalizza(testo);
        var righe = tutte.Where(r =>
                (t.Length == 0 || MotoreProcedureProva.Normalizza($"{r.Procedura.Codice} {r.Procedura.Parametro} {r.Procedura.Norma} {r.Procedura.Matrice}").Contains(t))
                && (string.IsNullOrEmpty(reparto) || r.Procedura.Reparto == reparto)
                && (string.IsNullOrEmpty(matrice) || (matrice == "-" ? r.Procedura.Matrice is null : r.Procedura.Matrice == matrice)))
            .ToList();
        var matrici = tutte.Select(r => r.Procedura.Matrice).OfType<string>().Distinct().Order().ToList();
        return View(new ModelloElencoPp(righe, metodi, testo, reparto, matrice, disattivate, matrici, PuoGestire, tutte.Count));
    }

    // ── Caricamento con anteprima ────────────────────────────────────────────────────────────────────────────────

    private static string CartellaTemporanea()
    {
        var c = Path.Combine(Path.GetTempPath(), "LaboratorioAI-PP");
        Directory.CreateDirectory(c);
        return c;
    }

    // Il token è un Guid: niente percorsi costruiti con testo arrivato dal browser.
    private static string? PercorsoTemporaneo(string token) =>
        Guid.TryParseExact(token, "N", out var g) ? Path.Combine(CartellaTemporanea(), g.ToString("N") + ".docx") : null;

    private static void PulisciTemporanei()
    {
        foreach (var f in Directory.EnumerateFiles(CartellaTemporanea(), "*.docx"))
            try { if (System.IO.File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddDays(-1)) System.IO.File.Delete(f); } catch (IOException) { }
    }

    [HttpGet("Qualita/ProcedureProva/Carica")]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public IActionResult Carica()
    {
        ViewData["Titolo"] = "Procedure di prova · carica";
        return View("Anteprima", new List<FileAnteprimaPp>());
    }

    [HttpPost("Qualita/ProcedureProva/Anteprima"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    [RequestSizeLimit(LimiteCaricamento), RequestFormLimits(MultipartBodyLengthLimit = LimiteCaricamento)]
    public async Task<IActionResult> Anteprima(List<IFormFile> file, CancellationToken ct)
    {
        ViewData["Titolo"] = "Procedure di prova · anteprima";
        PulisciTemporanei();
        var esito = new List<FileAnteprimaPp>();
        foreach (var f in file.Where(f => f.Length > 0))
        {
            var nome = Path.GetFileName(f.FileName);
            if (!nome.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            {
                esito.Add(new FileAnteprimaPp("", nome, null, null, null, null, "Non è un file Word .docx (i vecchi .doc vanno prima salvati come .docx)."));
                continue;
            }
            using var ms = new MemoryStream();
            await f.CopyToAsync(ms, ct);
            var dati = ms.ToArray();
            try
            {
                var doc = LettoreProceduraProva.Leggi(dati, nome);
                var token = Guid.NewGuid().ToString("N");
                await System.IO.File.WriteAllBytesAsync(PercorsoTemporaneo(token)!, dati, ct);
                var (situazione, vigente, esistente) = await _servizio.SituazioneAsync(doc, ct);
                esito.Add(new FileAnteprimaPp(token, nome, doc, situazione, vigente, esistente, null));
            }
            catch (Exception ex) when (ex is not OperationCanceledException) // file rovinato o non Word: lo si dice e si va avanti
            {
                esito.Add(new FileAnteprimaPp("", nome, null, null, null, null, "Il file non si legge come documento Word: " + ex.Message));
            }
        }
        if (esito.Count == 0) TempData["Errore"] = "Scegli almeno un file .docx.";
        return View("Anteprima", esito.OrderBy(e => e.Documento?.Procedura.Intestazione.Codice ?? "~").ThenBy(e => e.NomeFile).ToList());
    }

    [HttpPost("Qualita/ProcedureProva/Salva"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> Salva(List<SceltaFilePp> scelte, CancellationToken ct)
    {
        ViewData["Titolo"] = "Procedure di prova · esito del caricamento";
        var esiti = new List<EsitoCaricamentoPp>();
        foreach (var s in scelte)
        {
            var percorso = PercorsoTemporaneo(s.Token);
            if (percorso is null || !System.IO.File.Exists(percorso))
            {
                if (s.Includi) esiti.Add(new EsitoCaricamentoPp(null, null, SituazioneCaricamentoPp.NonSalvabile, false,
                    $"{s.NomeFile}: file non più disponibile (anteprima scaduta): ricaricalo."));
                continue;
            }
            if (!s.Includi)
            {
                System.IO.File.Delete(percorso);
                continue;
            }
            var dati = await System.IO.File.ReadAllBytesAsync(percorso, ct);
            var nome = Path.GetFileName(s.NomeFile);
            var doc = LettoreProceduraProva.Leggi(dati, nome);
            var e = await _servizio.SalvaAsync(doc, nome, dati,
                new ScelteCaricamentoPp(s.Matrice, s.Reparto, s.LinkSharePoint, s.Sostituisci, s.Archivia), Chi, ct);
            esiti.Add(e with { Messaggio = $"{nome}: {e.Messaggio}" });
            if (e.Salvato)
                await Audit("qualita.pp.carica", e.Codice, new
                {
                    e.Codice, e.Revisione, Situazione = e.Situazione.ToString(), File = nome, doc.Impronta,
                    Sezioni = doc.Procedura.Sezioni.Count, Immagini = doc.Immagini.Count, s.Matrice, s.Reparto
                }, ct);
            System.IO.File.Delete(percorso);
        }
        return View("Esito", esiti);
    }

    // ── Scheda ───────────────────────────────────────────────────────────────────────────────────────────────────

    [HttpGet("Qualita/ProcedureProva/Scheda/{codice}")]
    public async Task<IActionResult> Scheda(string codice, int? rev, bool confronta, string? q, CancellationToken ct)
    {
        var pp = await _servizio.ProceduraAsync(codice, ct);
        if (pp is null) { TempData["Errore"] = $"Procedura {codice} non trovata."; return RedirectToAction(nameof(Index)); }
        var revisioni = await _servizio.RevisioniAsync(pp.IdProceduraProva, ct);
        var revisione = revisioni.FirstOrDefault(r => r.NumeroRevisione == rev) ?? revisioni.FirstOrDefault(r => r.Vigente) ?? revisioni.FirstOrDefault();
        if (revisione is null) { TempData["Errore"] = $"Nessuna revisione caricata per {codice}."; return RedirectToAction(nameof(Index)); }
        var sezioni = await _servizio.SezioniAsync(revisione.IdRevisioneProceduraProva, ct);

        var precedente = revisioni.Where(r => r.NumeroRevisione < revisione.NumeroRevisione).MaxBy(r => r.NumeroRevisione);
        IReadOnlyList<ConfrontoSezionePp>? confronto = null;
        if (confronta && precedente is not null)
            confronto = MotoreProcedureProva.Confronta(await _servizio.SezioniAsync(precedente.IdRevisioneProceduraProva, ct), sezioni);

        var collegati = (await _servizio.CollegamentiAsync(ct)).Values.Where(c => c.IdProceduraProva == pp.IdProceduraProva).Select(c => c.IdMetodo).ToHashSet();
        var metodi = collegati.Count == 0 ? [] : (await _servizio.MetodiArcLabAsync(ct)).Where(m => collegati.Contains(m.IdMetodo)).ToList();

        ViewData["Titolo"] = $"{pp.Codice} {pp.Parametro}";
        return View(new ModelloSchedaPp(pp, revisioni, revisione, sezioni, confronto, precedente, metodi, q, PuoGestire));
    }

    [HttpPost("Qualita/ProcedureProva/Scheda/{codice}/Dati"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> SalvaDati(string codice, string? matrice, string? reparto, string? linkSharePoint, bool attiva, CancellationToken ct)
    {
        var pp = await _servizio.ProceduraAsync(codice, ct);
        if (pp is null) return NotFound();
        await _servizio.AggiornaAsync(pp.IdProceduraProva, matrice, reparto, linkSharePoint, attiva, ct);
        await Audit("qualita.pp.dati", pp.Codice, new { pp.Codice, matrice, reparto, linkSharePoint, attiva }, ct);
        TempData["Messaggio"] = "Dati della procedura salvati.";
        return RedirectToAction(nameof(Scheda), new { codice });
    }

    [HttpGet("Qualita/ProcedureProva/Immagine/{idRevisione:int}/{numero:int}")]
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> Immagine(int idRevisione, int numero, CancellationToken ct)
    {
        var im = await _servizio.ImmagineAsync(idRevisione, numero, ct);
        // Solo immagini: un tipo diverso non si serve come tale.
        return im is null ? NotFound() : File(im.Dati, im.TipoContenuto.StartsWith("image/") ? im.TipoContenuto : "application/octet-stream");
    }

    [HttpGet("Qualita/ProcedureProva/Scarica/{idRevisione:int}")]
    public async Task<IActionResult> Scarica(int idRevisione, CancellationToken ct)
    {
        var f = await _servizio.FileAsync(idRevisione, ct);
        if (f is null) return NotFound();
        await _audit.RegistraAsync(AreaFunzionale.Qualita, "qualita.pp.scarica", EsitoOperazione.Successo, "ProcedureProva",
            idRevisione.ToString(), new { idRevisione, f.Value.NomeFile }, ct);
        return File(f.Value.Dati, "application/vnd.openxmlformats-officedocument.wordprocessingml.document", f.Value.NomeFile);
    }

    // ── Ricerca ──────────────────────────────────────────────────────────────────────────────────────────────────

    [HttpGet("Qualita/ProcedureProva/Cerca")]
    public async Task<IActionResult> Cerca(string? q, CancellationToken ct)
    {
        ViewData["Titolo"] = "Procedure di prova · ricerca";
        var risultati = string.IsNullOrWhiteSpace(q) ? [] : await _servizio.CercaAsync(q, ct);
        return View(new ModelloRicercaPp(q?.Trim(), risultati));
    }

    // ── Collegamento ai metodi ArcLab ────────────────────────────────────────────────────────────────────────────

    [HttpGet("Qualita/ProcedureProva/Metodi")]
    public async Task<IActionResult> Metodi(CancellationToken ct)
    {
        ViewData["Titolo"] = "Procedure di prova · metodi ArcLab";
        var procedure = await _servizio.ElencoAsync(false, ct);
        var perAbbinamento = procedure.Select(r => new PpPerAbbinamento(r.Procedura.IdProceduraProva, r.Procedura.Codice,
            r.Procedura.Parametro, r.Procedura.Norma, r.Procedura.Matrice)).ToList();
        var salvati = await _servizio.CollegamentiAsync(ct);
        var righe = (await _servizio.MetodiArcLabAsync(ct)).Select(m => new RigaMetodoPp(m, MotoreProcedureProva.MatriceMetodo(m.NomeParametro),
                MotoreProcedureProva.ProponiPp(new MetodoPerAbbinamento(m.IdMetodo, m.NomeParametro, m.DettagliMetodo, m.RifBiblio), perAbbinamento),
                salvati.GetValueOrDefault(m.IdMetodo)))
            .ToList();
        return View(new ModelloMetodiPp(righe, procedure, PuoGestire));
    }

    [HttpPost("Qualita/ProcedureProva/Metodi"), ValidateAntiForgeryToken]
    [RichiedePermesso(Permessi.QualitaGestisci)]
    public async Task<IActionResult> SalvaMetodi(CancellationToken ct)
    {
        var metodi = await _servizio.MetodiArcLabAsync(ct);
        var scelte = new Dictionary<int, int?>();
        foreach (var m in metodi)
        {
            var v = Request.Form[$"pp_{m.IdMetodo}"].ToString();
            if (v.Length == 0) continue; // metodo non presente nel modulo: non si tocca
            scelte[m.IdMetodo] = int.TryParse(v, out var id) && id > 0 ? id : null;
        }
        var cambiati = await _servizio.SalvaCollegamentiAsync(scelte, Chi, ct);
        await Audit("qualita.pp.metodi", null, new { Metodi = scelte.Count(x => x.Value is not null), Cambiati = cambiati }, ct);
        TempData["Messaggio"] = $"Collegamenti salvati: {scelte.Count(x => x.Value is not null)} metodi collegati a una PP ({cambiati} modifiche).";
        return RedirectToAction(nameof(Metodi));
    }
}
