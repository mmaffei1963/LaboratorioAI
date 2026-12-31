using System.Net;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.LaboratoriEsterni;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Documenti;
using LaboratorioAI.Web.Autorizzazione;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Invio campioni ai laboratori esterni (06/11/2026): dalla query Access di MARE.A, l'Excel dei campioni non certificati
/// con prove del laboratorio non ancora esitate né escluse, nel periodo di data analisi scelto, inviato per e-mail al
/// laboratorio con copia (e risposte) a refertazione@mare-a.com. ArcLab solo in lettura; registro degli invii qui.
/// </summary>
[RichiedePermesso(Permessi.LaboratoriEsterniInvio)]
public class InviiLaboratoriEsterniController : Controller
{
    /// <summary>Centro Ricerche Marine, il laboratorio usato nel 90% degli invii: preselezionato.</summary>
    public const int IdLabPredefinito = -867474552;
    public const string IndirizzoRefertazione = "refertazione@mare-a.com";

    private readonly ContestoLaboratorioAI _ctx;
    private readonly IRepositoryLaboratoriEsterni _repo;
    private readonly IServizioEmail _email;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;
    private readonly ILogger<InviiLaboratoriEsterniController> _log;

    public InviiLaboratoriEsterniController(ContestoLaboratorioAI ctx, IRepositoryLaboratoriEsterni repo, IServizioEmail email,
        IContestoUtente utente, IServizioAudit audit, ILogger<InviiLaboratoriEsterniController> log)
    {
        _ctx = ctx; _repo = repo; _email = email; _utente = utente; _audit = audit; _log = log;
    }

    public IActionResult Index()
    {
        ViewData["Titolo"] = "Invio campioni ai laboratori esterni";
        return View();
    }

    // ── Laboratori (ArcLab) con i loro indirizzi (LaboratorioAI) ──

    [HttpGet("api/invii-lab-esterni/laboratori")]
    public async Task<IActionResult> Laboratori([FromServices] IFonteLaboratoriPerCliente fonteLab, CancellationToken ct)
    {
        var labs = await _repo.LaboratoriAsync(ct);
        var regola = await fonteLab.CaricaAsync(ct);   // 10/12/2026: regola Attivo + Frase
        var contatti = await _ctx.ContattiLaboratoriEsterni.AsNoTracking().Where(c => c.Attivo).ToDictionaryAsync(c => c.IdLabEsternoArcLab, ct);
        return Ok(new
        {
            predefinito = IdLabPredefinito,
            copiaFissa = IndirizzoRefertazione,
            laboratori = labs.Select(l =>
            {
                contatti.TryGetValue(l.Id, out var c);
                return new { l.Id, l.Nome, EmailDestinatari = c?.EmailDestinatari, EmailCopia = c?.EmailCopia, c?.Note, NonUsabile = regola.MotivoNonUsabile(l.Id) };
            })
        });
    }

    public record RichiestaContatto(int IdLabEsterno, string? Nome, string? EmailDestinatari, string? EmailCopia, string? Note);

    [HttpPost("api/invii-lab-esterni/contatti")]
    public async Task<IActionResult> SalvaContatto([FromBody] RichiestaContatto req, CancellationToken ct)
    {
        var dest = Indirizzi(req.EmailDestinatari);
        var copia = Indirizzi(req.EmailCopia);
        var errati = dest.Concat(copia).Where(e => !IndirizziEmail.Formato.IsMatch(e)).ToList();
        if (errati.Count > 0) return BadRequest(new { messaggio = "Indirizzi non validi: " + string.Join(", ", errati) });

        var ora = DateTime.UtcNow;
        var c = await _ctx.ContattiLaboratoriEsterni.FirstOrDefaultAsync(x => x.IdLabEsternoArcLab == req.IdLabEsterno, ct);
        if (c is null)
        {
            c = new ContattoLaboratorioEsterno { IdLabEsternoArcLab = req.IdLabEsterno, DataCreazione = ora };
            _ctx.ContattiLaboratoriEsterni.Add(c);
        }
        c.NomeLaboratorio = Tronca(req.Nome?.Trim() is { Length: > 0 } n ? n : $"Laboratorio {req.IdLabEsterno}", 300)!;
        c.EmailDestinatari = dest.Count == 0 ? null : string.Join("; ", dest);
        c.EmailCopia = copia.Count == 0 ? null : string.Join("; ", copia);
        c.Note = Tronca(req.Note?.Trim(), 1000);
        c.Attivo = true; c.DataCancellazione = null;
        c.DataUltimaModifica = ora; c.IdUtente = _utente.IdUtente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.LaboratoriEsterni, "labesterni.contatti", EsitoOperazione.Successo,
            tipoEntita: nameof(ContattoLaboratorioEsterno), idEntita: req.IdLabEsterno.ToString(),
            dettaglio: new { c.NomeLaboratorio, c.EmailDestinatari, c.EmailCopia }, ct: ct);
        return Ok(new { c.EmailDestinatari, c.EmailCopia });
    }

    // ── Anteprima ──

    [HttpGet("api/invii-lab-esterni/anteprima")]
    public async Task<IActionResult> Anteprima([FromQuery] int idLab, [FromQuery] DateTime dal, [FromQuery] DateTime al,
        [FromQuery] bool arretrati, CancellationToken ct)
    {
        if (al < dal) return BadRequest(new { messaggio = "La data «al» è precedente alla data «dal»." });
        var prove = await ProveAsync(idLab, dal, al, arretrati, ct);
        var ids = prove.Select(p => p.IdProva).Distinct().ToList();
        var gia = await GiaInviateAsync(idLab, ids, ct);

        var campioni = prove.GroupBy(p => p.IdCampione).Select(g =>
        {
            var f = g.First();
            var inviate = g.Where(p => gia.ContainsKey(p.IdProva)).Select(p => gia[p.IdProva]).OrderBy(x => x.Data).ToList();
            return new
            {
                idCampione = g.Key, f.NumeroCampione, f.ClienteInsediamento, f.DenominazioneCampione, f.DataAnalisi,
                f.TemperaturaPrelievo, f.DataRicezione, arretrato = ArretratiInvio.EArretrata(f, dal),
                prove = EsportatoreInvioLaboratorioEsterno.Righe(g).Select(p => new { p.Prova, p.RifBiblio, p.RifMetodo }),
                idProve = g.Select(p => p.IdProva).ToList(),
                giaInviato = inviate.Count == 0 ? null : inviate[^1].Data.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                perAltraStrada = inviate.Count > 0 && inviate[^1].AltraStrada,
                tutteInviate = inviate.Count == g.Count()
            };
        }).OrderBy(c => c.DataAnalisi).ThenBy(c => c.NumeroCampione).ToList();
        return Ok(campioni);
    }

    /// <summary>
    /// 19/12/2026: numero dei campioni arretrati (data di analisi prima di «dal», prove in attesa, nessun invio registrato),
    /// per l'avviso in cima alla pagina.
    /// </summary>
    [HttpGet("api/invii-lab-esterni/arretrati")]
    public async Task<IActionResult> Arretrati([FromQuery] int idLab, [FromQuery] DateTime dal, CancellationToken ct)
    {
        var prove = await ProveAsync(idLab, dal, dal.Date.AddDays(-1), true, ct);
        return Ok(new { campioni = ArretratiInvio.CampioniArretrati(prove, dal), giorniIndietro = ArretratiInvio.GiorniIndietro });
    }

    /// <summary>
    /// Prove da inviare nel periodo; con <paramref name="arretrati"/> anche quelle con data di analisi fino a 90 giorni
    /// prima di «dal» ancora mai inviate a questo laboratorio (19/12/2026).
    /// </summary>
    private async Task<List<Core.Modelli.ProvaDaInviare>> ProveAsync(int idLab, DateTime dal, DateTime al, bool arretrati, CancellationToken ct)
    {
        var prove = (await _repo.ProveDaInviareAsync(idLab, ArretratiInvio.InizioRicerca(dal, arretrati), al, ct)).ToList();
        if (!arretrati) return prove;
        var vecchie = prove.Where(p => ArretratiInvio.EArretrata(p, dal)).Select(p => p.IdProva).Distinct().ToList();
        var gia = await GiaInviateAsync(idLab, vecchie, ct);
        return ArretratiInvio.Filtra(prove, dal, gia.Keys.ToHashSet());
    }

    /// <summary>
    /// Ultimo invio riuscito per prova, allo stesso laboratorio: data e se è una segnatura a mano.
    /// 19/12/2026: contano anche i «segnati come già inviati», non quelli annullati.
    /// </summary>
    private async Task<Dictionary<int, (DateTime Data, bool AltraStrada)>> GiaInviateAsync(int idLab, List<int> idProve, CancellationToken ct)
    {
        if (idProve.Count == 0) return new();
        var righe = await _ctx.RigheInvioLaboratorioEsterno.AsNoTracking()
            .Where(r => idProve.Contains(r.IdProvaArcLab) && r.Invio!.IdLabEsternoArcLab == idLab && r.Invio.Riuscito && !r.Invio.Annullato)
            .Select(r => new { r.IdProvaArcLab, r.Invio!.DataInvio, r.Invio.PerAltraStrada })
            .ToListAsync(ct);
        return righe.GroupBy(r => r.IdProvaArcLab).ToDictionary(g => g.Key, g =>
        {
            var u = g.OrderBy(x => x.DataInvio).Last();
            return (DateTime.SpecifyKind(u.DataInvio, DateTimeKind.Utc), u.PerAltraStrada);
        });
    }

    // ── Segnati a mano (19/12/2026): campioni arretrati spediti per altra strada ──

    public record RichiestaSegnaInviato(int IdLab, DateTime Dal, List<int>? Campioni, DateTime? DataInvio);

    /// <summary>
    /// «Segna come già inviato» sui campioni arretrati: registra un invio senza e-mail (PerAltraStrada) con le loro prove
    /// in attesa, così escono dagli arretrati. Chi e quando nel registro e nell'audit.
    /// </summary>
    [HttpPost("api/invii-lab-esterni/segna-inviato")]
    public async Task<IActionResult> SegnaInviato([FromBody] RichiestaSegnaInviato req, CancellationToken ct)
    {
        if (req.Campioni is null || req.Campioni.Count == 0)
            return BadRequest(new { messaggio = "Nessun campione arretrato selezionato." });
        var scelti = req.Campioni.ToHashSet();
        var prove = (await ProveAsync(req.IdLab, req.Dal, req.Dal.Date.AddDays(-1), true, ct))
            .Where(p => scelti.Contains(p.IdCampione) && ArretratiInvio.EArretrata(p, req.Dal)).ToList();
        if (prove.Count == 0)
            return BadRequest(new { messaggio = "Nessuna prova arretrata da segnare per i campioni scelti (forse già inviati, esitati o certificati)." });
        var primaRicezione = prove.Where(p => p.DataRicezione.HasValue).Select(p => p.DataRicezione!.Value).DefaultIfEmpty().Max();
        if (ArretratiInvio.ErroreDataInvio(req.DataInvio, DateTime.Today, primaRicezione == default ? null : primaRicezione) is string errore)
            return BadRequest(new { messaggio = errore });

        var nome = prove[0].LabEsterno?.Trim() is { Length: > 0 } n ? n : $"Laboratorio {req.IdLab}";
        var analisi = prove.Where(p => p.DataAnalisi.HasValue).Select(p => p.DataAnalisi!.Value.Date).ToList();
        // La data indicata è un giorno: si salva a mezzogiorno ora italiana, così in UTC resta lo stesso giorno.
        var dataInvio = DateTime.SpecifyKind(req.DataInvio!.Value.Date.AddHours(12), DateTimeKind.Local).ToUniversalTime();
        var nCampioni = prove.Select(p => p.IdCampione).Distinct().Count();
        var invio = new InvioLaboratorioEsterno
        {
            IdLabEsternoArcLab = req.IdLab, NomeLaboratorio = Tronca(nome, 300)!,
            Dal = analisi.Count > 0 ? analisi.Min() : req.Dal.Date, Al = analisi.Count > 0 ? analisi.Max() : req.Dal.Date,
            Destinatari = ArretratiInvio.DestinatariAltraStrada, Oggetto = ArretratiInvio.OggettoAltraStrada, NomeFile = "",
            NumeroCampioni = nCampioni, NumeroProve = prove.Count, Riuscito = true,
            PerAltraStrada = true, DataInvio = dataInvio, DataRegistrazione = DateTime.UtcNow,
            IdUtente = _utente.IdUtente, NomeUtente = Tronca(_utente.NomeCompleto ?? _utente.Email, 100),
            Righe = prove.Select(p => new RigaInvioLaboratorioEsterno
            {
                IdCampioneArcLab = p.IdCampione, IdProvaArcLab = p.IdProva, NumeroCampione = Tronca(p.NumeroCampione, 50)!
            }).ToList()
        };
        _ctx.InviiLaboratoriEsterni.Add(invio);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.LaboratoriEsterni, "labesterni.segna-inviato", EsitoOperazione.Successo,
            tipoEntita: nameof(InvioLaboratorioEsterno), idEntita: invio.IdInvioLaboratorioEsterno.ToString(),
            dettaglio: new
            {
                nome, DataInvio = req.DataInvio!.Value.ToString("dd/MM/yyyy"), invio.NumeroCampioni, invio.NumeroProve,
                Campioni = prove.Select(p => p.NumeroCampione).Distinct().ToList()
            }, ct: ct);
        return Ok(new { invio.IdInvioLaboratorioEsterno, invio.NumeroCampioni, invio.NumeroProve });
    }

    public record RichiestaAnnulla(string? Motivo);

    /// <summary>Annulla una segnatura a mano (motivo obbligatorio): non si cancella nulla, le prove tornano tra gli arretrati.</summary>
    [HttpPost("api/invii-lab-esterni/registro/{id:int}/annulla")]
    public async Task<IActionResult> AnnullaSegnatura(int id, [FromBody] RichiestaAnnulla req, CancellationToken ct)
    {
        var i = await _ctx.InviiLaboratoriEsterni.FirstOrDefaultAsync(x => x.IdInvioLaboratorioEsterno == id, ct);
        if (i is null) return NotFound(new { messaggio = "Invio non trovato." });
        if (ArretratiInvio.ErroreAnnullamento(i.PerAltraStrada, i.Annullato, req.Motivo) is string errore)
            return BadRequest(new { messaggio = errore });

        i.Annullato = true;
        i.DataAnnullamento = DateTime.UtcNow;
        i.IdUtenteAnnullamento = _utente.IdUtente;
        i.NomeUtenteAnnullamento = Tronca(_utente.NomeCompleto ?? _utente.Email, 100);
        i.MotivoAnnullamento = Tronca(req.Motivo!.Trim(), ArretratiInvio.MotivoMassimo);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.LaboratoriEsterni, "labesterni.annulla-segnatura", EsitoOperazione.Successo,
            tipoEntita: nameof(InvioLaboratorioEsterno), idEntita: id.ToString(),
            dettaglio: new
            {
                i.NomeLaboratorio, i.NumeroCampioni, i.NumeroProve, Motivo = i.MotivoAnnullamento,
                Prima = new { Annullato = false }, Dopo = new { Annullato = true }
            }, ct: ct);
        return Ok(new { i.IdInvioLaboratorioEsterno });
    }

    /// <summary>Scarica l'Excel senza inviarlo (per controllo).</summary>
    [HttpGet("api/invii-lab-esterni/excel")]
    public async Task<IActionResult> Excel([FromQuery] int idLab, [FromQuery] DateTime dal, [FromQuery] DateTime al,
        [FromQuery] string? campioni, [FromQuery] bool arretrati, CancellationToken ct)
    {
        var (prove, nome) = await SelezioneAsync(idLab, dal, al, arretrati, campioni, ct);
        var file = EsportatoreInvioLaboratorioEsterno.Genera(prove, nome, dal, al);
        return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            EsportatoreInvioLaboratorioEsterno.NomeFile(nome, DateTime.Now));
    }

    private async Task<(List<Core.Modelli.ProvaDaInviare> Prove, string NomeLab)> SelezioneAsync(
        int idLab, DateTime dal, DateTime al, bool arretrati, string? campioni, CancellationToken ct)
    {
        var prove = await ProveAsync(idLab, dal, al, arretrati, ct);
        if (!string.IsNullOrWhiteSpace(campioni))
        {
            var scelti = campioni.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var v) ? v : 0).Where(v => v != 0).ToHashSet();
            prove = prove.Where(p => scelti.Contains(p.IdCampione)).ToList();
        }
        var nome = prove.FirstOrDefault()?.LabEsterno?.Trim()
                   ?? (await _repo.LaboratoriAsync(ct)).FirstOrDefault(l => l.Id == idLab)?.Nome?.Trim()
                   ?? $"Laboratorio {idLab}";
        return (prove, nome);
    }

    // ── Invio ──

    public record RichiestaInvio(int IdLab, DateTime Dal, DateTime Al, List<int>? Campioni, string? Oggetto, string? Testo, bool Arretrati = false);

    [HttpPost("api/invii-lab-esterni/invia")]
    public async Task<IActionResult> Invia([FromBody] RichiestaInvio req, [FromServices] IFonteLaboratoriPerCliente fonteLab, CancellationToken ct)
    {
        if (req.Campioni is null || req.Campioni.Count == 0)
            return BadRequest(new { messaggio = "Nessun campione selezionato." });
        // 10/12/2026: a un laboratorio non attivo o senza Frase in ArcLab non si invia.
        if ((await fonteLab.CaricaAsync(ct)).MotivoNonUsabile(req.IdLab) is string motivo)
            return BadRequest(new { messaggio = $"Invio non possibile: {motivo}. Sistema il laboratorio in ArcLab." });
        var contatto = await _ctx.ContattiLaboratoriEsterni.AsNoTracking().FirstOrDefaultAsync(c => c.IdLabEsternoArcLab == req.IdLab && c.Attivo, ct);
        var dest = Indirizzi(contatto?.EmailDestinatari);
        if (dest.Count == 0)
            return BadRequest(new { messaggio = "Per questo laboratorio non ci sono indirizzi e-mail: inseriscili in «Indirizzi dei laboratori»." });
        var copia = Indirizzi(contatto?.EmailCopia).Append(IndirizzoRefertazione).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var (prove, nome) = await SelezioneAsync(req.IdLab, req.Dal, req.Al, req.Arretrati, string.Join(",", req.Campioni), ct);
        if (prove.Count == 0) return BadRequest(new { messaggio = "Nessuna prova da inviare per i campioni scelti (forse già esitate o certificate)." });

        var ora = DateTime.UtcNow;
        var oraLocale = DateTime.Now;
        var file = EsportatoreInvioLaboratorioEsterno.Genera(prove, nome, req.Dal, req.Al);
        var nomeFile = EsportatoreInvioLaboratorioEsterno.NomeFile(nome, oraLocale);
        var oggetto = string.IsNullOrWhiteSpace(req.Oggetto) ? OggettoPredefinito(oraLocale) : req.Oggetto.Trim();
        var testo = string.IsNullOrWhiteSpace(req.Testo) ? TestoPredefinito : req.Testo.Trim();
        var nCampioni = prove.Select(p => p.IdCampione).Distinct().Count();

        var invio = new InvioLaboratorioEsterno
        {
            IdLabEsternoArcLab = req.IdLab, NomeLaboratorio = Tronca(nome, 300)!, Dal = req.Dal.Date, Al = req.Al.Date,
            Destinatari = Tronca(string.Join("; ", dest), 1000)!, Copia = Tronca(string.Join("; ", copia), 1000),
            Oggetto = Tronca(oggetto, 300)!, Testo = Tronca(testo, 4000), NomeFile = nomeFile, FileExcel = file,
            NumeroCampioni = nCampioni, NumeroProve = prove.Count, DataInvio = ora,
            IdUtente = _utente.IdUtente, NomeUtente = Tronca(_utente.NomeCompleto ?? _utente.Email, 100),
            Righe = prove.Select(p => new RigaInvioLaboratorioEsterno
            {
                IdCampioneArcLab = p.IdCampione, IdProvaArcLab = p.IdProva, NumeroCampione = Tronca(p.NumeroCampione, 50)!
            }).ToList()
        };

        try
        {
            var corpo = "<p>" + WebUtility.HtmlEncode(testo).Replace("\n", "<br>") + "</p>" +
                        $"<p style=\"color:#555\">{nCampioni} campioni, {EsportatoreInvioLaboratorioEsterno.Righe(prove).Count} prove – file allegato: {WebUtility.HtmlEncode(nomeFile)}</p>" +
                        "<p>MARE.A s.r.l. – Laboratorio di Analisi<br>Via E. Toti, 2 – 47841 Cattolica (RN) – tel. 0541 830442</p>";
            invio.MessageId = Tronca(await _email.InviaConAllegatiAsync(dest, oggetto, corpo,
                new[] { new AllegatoEmail(nomeFile, file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet") },
                ct, rispondiA: new[] { IndirizzoRefertazione }, copia: copia), 300);
            invio.Riuscito = true;
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Invio campioni al laboratorio esterno {Lab} non riuscito", nome);
            invio.Riuscito = false;
            invio.Errore = Tronca(ex.Message, 2000);
        }

        _ctx.InviiLaboratoriEsterni.Add(invio);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.LaboratoriEsterni, "labesterni.invio",
            invio.Riuscito ? EsitoOperazione.Successo : EsitoOperazione.Errore,
            tipoEntita: nameof(InvioLaboratorioEsterno), idEntita: invio.IdInvioLaboratorioEsterno.ToString(),
            dettaglio: new { nome, invio.NumeroCampioni, invio.NumeroProve, invio.Destinatari, invio.Errore }, ct: ct);

        if (!invio.Riuscito)
            return StatusCode(502, new { messaggio = "E-mail non inviata: " + invio.Errore + " (l'invio è registrato come non riuscito; puoi riprovare)." });
        return Ok(new { invio.IdInvioLaboratorioEsterno, invio.NumeroCampioni, invio.NumeroProve, invio.Destinatari, invio.Copia });
    }

    // ── Registro ──

    [HttpGet("api/invii-lab-esterni/registro")]
    public async Task<IActionResult> Registro(CancellationToken ct)
    {
        var righe = await _ctx.InviiLaboratoriEsterni.AsNoTracking().OrderByDescending(i => i.DataInvio).Take(200)
            .Select(i => new { i.IdInvioLaboratorioEsterno, i.NomeLaboratorio, i.DataInvio, i.Dal, i.Al, i.NumeroCampioni, i.NumeroProve,
                               i.Destinatari, i.Copia, i.NomeUtente, i.Riuscito, i.Errore,
                               i.PerAltraStrada, i.DataRegistrazione, i.Annullato, i.DataAnnullamento, i.NomeUtenteAnnullamento, i.MotivoAnnullamento })
            .ToListAsync(ct);
        return Ok(righe.Select(i => new
        {
            i.IdInvioLaboratorioEsterno, i.NomeLaboratorio, DataInvio = DateTime.SpecifyKind(i.DataInvio, DateTimeKind.Utc),
            i.Dal, i.Al, i.NumeroCampioni, i.NumeroProve, i.Destinatari, i.Copia, i.NomeUtente, i.Riuscito, i.Errore,
            i.PerAltraStrada, i.Annullato, i.NomeUtenteAnnullamento, i.MotivoAnnullamento,
            DataRegistrazione = i.DataRegistrazione is DateTime r ? DateTime.SpecifyKind(r, DateTimeKind.Utc) : (DateTime?)null,
            DataAnnullamento = i.DataAnnullamento is DateTime a ? DateTime.SpecifyKind(a, DateTimeKind.Utc) : (DateTime?)null
        }));
    }

    [HttpGet("api/invii-lab-esterni/registro/{id:int}/excel")]
    public async Task<IActionResult> ExcelInviato(int id, CancellationToken ct)
    {
        var i = await _ctx.InviiLaboratoriEsterni.AsNoTracking().FirstOrDefaultAsync(x => x.IdInvioLaboratorioEsterno == id, ct);
        if (i?.FileExcel is null) return NotFound();
        return File(i.FileExcel, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", i.NomeFile);
    }

    // ── Ricerca negli invii per cliente e periodo (30/12/2026, richiesta di Mirko) ──

    /// <summary>
    /// Suggerimenti della casella «Cliente»: ricerca clienti condivisa (stesso motore di «Codice cliente portale»: parole
    /// parziali in qualunque ordine su ragione sociale, sedi, comune, P.IVA, C.F., codice). Forma attesa da ricerca-cliente.js.
    /// </summary>
    [HttpGet("api/invii-lab-esterni/clienti")]
    public async Task<IActionResult> Clienti(string? q, [FromServices] Servizi.IndiceClientiArcLab indice, CancellationToken ct) =>
        Ok(Core.ClientiPortale.RicercaClientiPortale.Cerca(await indice.VociAsync(ct), q).Select(c => new
        {
            idCliente = c.IdCliente, ragioneSociale = c.RagioneSociale.Trim(), codiceCliente = c.CodiceCliente?.Trim(),
            partitaIva = c.PartitaIva?.Trim(), codiceFiscale = c.CodiceFiscale?.Trim(),
            comuni = string.Join(", ", c.Sedi.Where(x => x.Attiva && !string.IsNullOrWhiteSpace(x.Comune)).Select(x => x.Comune!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(3))
        }));

    /// <summary>
    /// Campioni inviati (e-mail e segnati a mano, anche annullati), arretrati e da inviare, filtrati per laboratorio
    /// (vuoto = tutti), cliente (id scelto tra i suggerimenti, oppure testo), periodo e stato. Regole in StoricoInviiCampioni.
    /// </summary>
    [HttpGet("api/invii-lab-esterni/storico")]
    public async Task<IActionResult> Storico([FromQuery] int? idLab, [FromQuery] int? idCliente, [FromQuery] string? cliente,
        [FromQuery] DateTime? dal, [FromQuery] DateTime? al, [FromQuery] string? stato, [FromQuery] string? campione,
        [FromServices] Servizi.IndiceClientiArcLab indice, CancellationToken ct)
    {
        if (ErrorePeriodo(dal, al) is string errore) return BadRequest(new { messaggio = errore });
        var righe = await StoricoAsync(idLab, idCliente, cliente, dal!.Value, al!.Value, stato, campione, indice, ct);
        return Ok(new
        {
            totale = righe.Count,
            campioni = righe.Select(r => r.IdCampione).Distinct().Count(),
            troncato = righe.Count > StoricoInviiCampioni.RighePagina,
            righe = righe.Take(StoricoInviiCampioni.RighePagina).Select(r => new
            {
                r.IdCampione, r.NumeroCampione, r.Denominazione, r.Cliente, r.Sede, r.Laboratorio, r.Prove, r.DataAnalisi, r.IdInvio,
                DataInvio = r.DataInvio?.ToString("yyyy-MM-ddTHH:mm:ss"), Stato = r.Stato.ToString(), Etichetta = StoricoInviiCampioni.Etichetta(r.Stato)
            })
        });
    }

    [HttpGet("api/invii-lab-esterni/storico/excel")]
    public async Task<IActionResult> StoricoExcel([FromQuery] int? idLab, [FromQuery] int? idCliente, [FromQuery] string? cliente,
        [FromQuery] DateTime? dal, [FromQuery] DateTime? al, [FromQuery] string? stato, [FromQuery] string? campione,
        [FromServices] Servizi.IndiceClientiArcLab indice, CancellationToken ct)
    {
        if (ErrorePeriodo(dal, al) is string errore) return BadRequest(new { messaggio = errore });
        var righe = await StoricoAsync(idLab, idCliente, cliente, dal!.Value, al!.Value, stato, campione, indice, ct);
        var lab = idLab is int l ? (await _repo.LaboratoriAsync(ct)).FirstOrDefault(x => x.Id == l)?.Nome?.Trim() : null;
        var nomeCliente = idCliente is int ic ? (await indice.ClienteAsync(ic, ct))?.RagioneSociale.Trim() : cliente?.Trim();
        var filtri = string.Join(" · ", new[]
        {
            $"Periodo dal {dal:dd/MM/yyyy} al {al:dd/MM/yyyy}",
            lab is null ? "tutti i laboratori" : $"laboratorio {lab}",
            string.IsNullOrWhiteSpace(nomeCliente) ? null : $"cliente «{nomeCliente}»",
            string.IsNullOrWhiteSpace(campione) ? null : $"campione / lotto «{campione.Trim()}»",
            string.IsNullOrWhiteSpace(stato) ? null : $"stato: {stato}"
        }.Where(x => x is not null));
        var file = EsportatoreStoricoInviiEsterni.Genera(righe, filtri);
        await _audit.RegistraAsync(AreaFunzionale.LaboratoriEsterni, "labesterni.storico.excel", EsitoOperazione.Successo,
            dettaglio: new { filtri, Righe = righe.Count }, ct: ct);
        return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            EsportatoreStoricoInviiEsterni.NomeFile(DateTime.Now));
    }

    private static string? ErrorePeriodo(DateTime? dal, DateTime? al)
    {
        if (dal is null || al is null) return "Indica il periodo (dal / al).";
        if (al.Value.Date < dal.Value.Date) return "La data «al» è precedente alla data «dal».";
        if ((al.Value - dal.Value).TotalDays > 800) return "Periodo troppo lungo: al massimo due anni.";
        return null;
    }

    private async Task<IReadOnlyList<RigaStoricoInvio>> StoricoAsync(int? idLab, int? idCliente, string? cliente,
        DateTime dal, DateTime al, string? stato, string? campione, Servizi.IndiceClientiArcLab indice, CancellationToken ct)
    {
        // Invii registrati qui: le date sono UTC, il periodo è in giorni italiani; si legge con un giorno di margine.
        var daUtc = dal.Date.AddDays(-1);
        var aUtc = al.Date.AddDays(2);
        var registrate = (await _ctx.RigheInvioLaboratorioEsterno.AsNoTracking()
                .Where(r => r.Invio!.DataInvio >= daUtc && r.Invio.DataInvio < aUtc && (idLab == null || r.Invio.IdLabEsternoArcLab == idLab))
                .Select(r => new
                {
                    r.Invio!.IdInvioLaboratorioEsterno, r.Invio.IdLabEsternoArcLab, r.Invio.NomeLaboratorio, r.Invio.DataInvio,
                    r.Invio.Riuscito, r.Invio.PerAltraStrada, r.Invio.Annullato, r.IdCampioneArcLab, r.IdProvaArcLab, r.NumeroCampione
                }).ToListAsync(ct))
            .Select(r => new ProvaInviata(r.IdInvioLaboratorioEsterno, r.IdLabEsternoArcLab, r.NomeLaboratorio,
                DateTime.SpecifyKind(r.DataInvio, DateTimeKind.Utc).ToLocalTime(), r.Riuscito, r.PerAltraStrada, r.Annullato,
                r.IdCampioneArcLab, r.IdProvaArcLab, r.NumeroCampione))
            .ToList();

        // Da inviare, arretrati e (31/12/2026) esitati senza invio: prove dei laboratori esterni in ArcLab con data di
        // analisi nel periodo (al massimo fino a oggi), mai registrate come inviate a quel laboratorio.
        var oggi = DateTime.Today;
        var inAttesa = dal.Date > oggi ? new List<Core.Modelli.ProvaCampioneEsterno>()
            : (await _repo.ProveEsterneNelPeriodoAsync(idLab, dal, al.Date > oggi ? oggi : al, ct)).ToList();
        var idAttesa = inAttesa.Select(p => p.IdProva).Distinct().ToList();
        var giaInviate = idAttesa.Count == 0 ? new HashSet<(int, int)>() : (await _ctx.RigheInvioLaboratorioEsterno.AsNoTracking()
                .Where(r => idAttesa.Contains(r.IdProvaArcLab) && r.Invio!.Riuscito && !r.Invio.Annullato)
                .Select(r => new { r.IdProvaArcLab, r.Invio!.IdLabEsternoArcLab }).ToListAsync(ct))
            .Select(r => (r.IdProvaArcLab, r.IdLabEsternoArcLab)).ToHashSet();

        var dettagli = await _repo.ProveDeiCampioniAsync(registrate.Select(r => r.IdCampione).Distinct().ToList(), ct);
        return StoricoInviiCampioni.Componi(registrate, dettagli, inAttesa, giaInviate, dal, al, oggi, stato,
            await FiltroClienteAsync(idCliente, cliente, indice, ct), campione);
    }

    /// <summary>Cliente scelto tra i suggerimenti = quel cliente; testo = tutte le parole nei dati del cliente (come i suggerimenti).</summary>
    private static async Task<Func<RigaStoricoInvio, bool>?> FiltroClienteAsync(int? idCliente, string? testo,
        Servizi.IndiceClientiArcLab indice, CancellationToken ct)
    {
        if (idCliente is int id) return r => r.IdCliente == id;
        var parole = Core.ClientiPortale.RicercaClientiPortale.Parole(testo);
        if (parole.Count == 0) return null;
        var testi = (await indice.VociAsync(ct)).GroupBy(v => v.Cliente.IdCliente).ToDictionary(g => g.Key, g => g.First().Testo);
        return r => Core.ClientiPortale.RicercaClientiPortale.Corrisponde(
            r.IdCliente is int c && testi.TryGetValue(c, out var t) ? t : Core.ClientiPortale.RicercaClientiPortale.TestoDa(new[] { r.Cliente, r.Sede }),
            parole);
    }

    [HttpGet("api/invii-lab-esterni/testi")]
    public IActionResult Testi() => Ok(new { oggetto = OggettoPredefinito(DateTime.Now), testo = TestoPredefinito });

    // ── Helper ──

    public static string OggettoPredefinito(DateTime data) => $"MARE.A – Campioni inviati il {data:dd/MM/yyyy}";

    public const string TestoPredefinito =
        "In allegato l'elenco dei campioni inviati con le prove richieste. Per qualsiasi chiarimento rispondete a questa e-mail.";

    private static List<string> Indirizzi(string? testo) =>
        (testo ?? "").Split(new[] { ';', ',', ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static string? Tronca(string? s, int max) => s is null ? null : (s.Length > max ? s[..max] : s);
}
