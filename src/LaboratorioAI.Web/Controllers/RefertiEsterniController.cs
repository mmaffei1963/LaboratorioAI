using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.LaboratoriEsterni;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi.RefertiEsterni;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Referti dei laboratori esterni (29/12/2026, tappa 1; definizione docs/definizioni/referti-laboratori-esterni.md):
/// referti arrivati per email, email senza referto o con mittente non riconosciuto, domini dei mittenti per laboratorio,
/// caricamento a mano di un'email, annullamento con motivo. L'abbinamento ai campioni arriva con la tappa 2.
/// ArcLab solo in lettura (nomi dei laboratori).
/// </summary>
[RichiedePermesso(Permessi.LaboratoriEsterniReferti)]
public class RefertiEsterniController : Controller
{
    private readonly ContestoLaboratorioAI _ctx;
    private readonly ServizioRefertiEsterni _servizio;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;

    public RefertiEsterniController(ContestoLaboratorioAI ctx, ServizioRefertiEsterni servizio, IContestoUtente utente, IServizioAudit audit)
    {
        _ctx = ctx; _servizio = servizio; _utente = utente; _audit = audit;
    }

    public IActionResult Index()
    {
        ViewData["Titolo"] = "Referti dei laboratori esterni";
        return View();
    }

    // ── Stato della lettura ──
    [HttpGet("api/referti-esterni/stato")]
    public async Task<IActionResult> Stato(CancellationToken ct)
    {
        var o = _servizio.Opzioni;
        var lettura = await _ctx.LettureCasella.AsNoTracking().FirstOrDefaultAsync(l => l.Casella == _servizio.ChiaveLettura, ct);
        var perStato = await _ctx.RefertiEsterni.AsNoTracking().GroupBy(r => r.Stato)
            .Select(g => new { Stato = g.Key, N = g.Count() }).ToListAsync(ct);
        var nonRiconosciute = await _ctx.MessaggiPosta.CountAsync(m => m.Esito == EsitoMessaggioPosta.MittenteNonRiconosciuto, ct);
        return Ok(new
        {
            origine = o.DaCartella ? (_servizio.CartellaUsabile ? "Cartella di prova" : "Cartella (non usabile qui)")
                    : o.DaCasella ? "Casella condivisa (non ancora attiva)" : "Spenta",
            dove = o.DaCasella ? o.Casella : o.DaCartella ? o.CartellaEsempi : null,
            puoLeggere = _servizio.CartellaUsabile,
            ultimaLettura = lettura?.DataUltimaLettura?.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
            nuoveUltimaLettura = lettura?.MessaggiUltimaLettura,
            ultimoErrore = lettura?.UltimoErrore,
            dataUltimoErrore = lettura?.DataUltimoErrore?.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
            daAbbinare = perStato.Where(s => s.Stato == StatoRefertoEsterno.DaAbbinare).Sum(s => s.N),
            totale = perStato.Sum(s => s.N),
            nonRiconosciute
        });
    }

    [HttpPost("api/referti-esterni/leggi")]
    public async Task<IActionResult> Leggi(CancellationToken ct)
    {
        if (!_servizio.CartellaUsabile)
            return BadRequest(new { messaggio = "La lettura a richiesta funziona solo con la cartella di prova, in sviluppo." });
        var e = await _servizio.LeggiCartellaAsync(ct);
        return Ok(new { messaggio = e.Messaggio ?? $"Lette {e.Lette} email: {e.Nuove} nuove ({e.Referti} referti), {e.GiaPresenti} già lette, {e.Errori} errori." });
    }

    // ── Referti arrivati ──
    [HttpGet("api/referti-esterni/elenco")]
    public async Task<IActionResult> Elenco(int? idLab, StatoRefertoEsterno? stato, int? giorni, bool anchePassati, CancellationToken ct)
    {
        var dal = DateTime.UtcNow.AddDays(-(giorni is > 0 ? giorni.Value : 90));
        var q = _ctx.RefertiEsterni.AsNoTracking().Where(r => r.DataArrivo >= dal);
        if (idLab is int l) q = q.Where(r => r.IdLabEsternoArcLab == l);
        if (stato is StatoRefertoEsterno s) q = q.Where(r => r.Stato == s);
        else if (!anchePassati) q = q.Where(r => r.Stato != StatoRefertoEsterno.Annullato && r.Stato != StatoRefertoEsterno.Duplicato);
        var righe = await q.OrderByDescending(r => r.DataArrivo).ThenByDescending(r => r.IdRefertoEsterno).Take(1000)
            .Select(r => new
            {
                r.IdRefertoEsterno, r.DataArrivo, r.NomeLaboratorio, r.NomeFile, r.Dimensione, r.FirmatoP7m, r.Stato,
                r.NumeroRapporto, Impronta = r.ImprontaSha256, r.IdRefertoOriginale, r.Note, r.MotivoAnnullamento, r.NomeUtenteAnnullamento,
                r.Messaggio!.Mittente, r.Messaggio.Oggetto, r.Messaggio.Origine,
                Abbinati = r.Abbinamenti.Where(a => !a.Annullato).Select(a => a.NumeroCampione).ToList()
            }).ToListAsync(ct);
        return Ok(righe.Select(r => new
        {
            r.IdRefertoEsterno,
            dataArrivo = r.DataArrivo.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
            r.NomeLaboratorio, r.NomeFile, kb = Math.Max(1, r.Dimensione / 1024), r.FirmatoP7m,
            stato = TestoStato(r.Stato), codiceStato = r.Stato.ToString(),
            r.NumeroRapporto, impronta = r.Impronta[..12], r.IdRefertoOriginale, r.Note, r.MotivoAnnullamento, r.NomeUtenteAnnullamento,
            r.Mittente, r.Oggetto, origine = r.Origine.ToString(), abbinati = r.Abbinati
        }));
    }

    /// <summary>Apre il PDF del referto nel browser (solo file dentro l'archivio dei referti).</summary>
    [HttpGet("api/referti-esterni/{id:int}/pdf")]
    public async Task<IActionResult> Pdf(int id, CancellationToken ct)
    {
        var r = await _ctx.RefertiEsterni.AsNoTracking().FirstOrDefaultAsync(x => x.IdRefertoEsterno == id, ct);
        if (r?.PercorsoFile is null) return NotFound(new { messaggio = "Referto non trovato." });
        var archivio = Path.GetFullPath(_servizio.Opzioni.CartellaArchivio).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var percorso = Path.GetFullPath(r.PercorsoFile);
        if (!percorso.StartsWith(archivio, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(percorso))
            return NotFound(new { messaggio = "Il file del referto non è nell'archivio." });
        var dati = await System.IO.File.ReadAllBytesAsync(percorso, ct);
        Response.Headers.ContentDisposition = $"inline; filename=\"{SoloAscii(r.NomeFile)}\"";
        return File(dati, "application/pdf");
    }

    public record RichiestaAnnulla(string? Motivo);

    [HttpPost("api/referti-esterni/{id:int}/annulla")]
    public async Task<IActionResult> Annulla(int id, [FromBody] RichiestaAnnulla req, CancellationToken ct)
    {
        var motivo = req.Motivo?.Trim();
        if (string.IsNullOrEmpty(motivo)) return BadRequest(new { messaggio = "Scrivi il motivo dell'annullamento." });
        var r = await _ctx.RefertiEsterni.Include(x => x.Abbinamenti).FirstOrDefaultAsync(x => x.IdRefertoEsterno == id, ct);
        if (r is null) return NotFound(new { messaggio = "Referto non trovato." });
        if (r.Annullato) return BadRequest(new { messaggio = "Il referto è già annullato." });
        var prima = new { r.Stato };
        var ora = DateTime.UtcNow;
        r.Annullato = true; r.Stato = StatoRefertoEsterno.Annullato; r.DataAnnullamento = ora;
        r.IdUtenteAnnullamento = _utente.IdUtente; r.NomeUtenteAnnullamento = Tronca(_utente.NomeCompleto, 100);
        r.MotivoAnnullamento = Tronca(motivo, 500);
        foreach (var a in r.Abbinamenti.Where(a => !a.Annullato))
        {
            a.Annullato = true; a.DataAnnullamento = ora; a.IdUtenteAnnullamento = _utente.IdUtente;
            a.NomeUtenteAnnullamento = r.NomeUtenteAnnullamento; a.MotivoAnnullamento = "Referto annullato: " + r.MotivoAnnullamento;
        }
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.LaboratoriEsterni, "referti.annullato", EsitoOperazione.Successo,
            tipoEntita: nameof(RefertoEsterno), idEntita: id.ToString(),
            dettaglio: new { prima, dopo = new { r.Stato, r.MotivoAnnullamento }, r.NomeFile, r.NomeLaboratorio }, ct: ct);
        return Ok(new { messaggio = "Referto annullato." });
    }

    // ── Email senza referto, mittente non riconosciuto, errori ──
    [HttpGet("api/referti-esterni/email")]
    public async Task<IActionResult> Email(EsitoMessaggioPosta? esito, int? giorni, CancellationToken ct)
    {
        var dal = DateTime.UtcNow.AddDays(-(giorni is > 0 ? giorni.Value : 90));
        var q = _ctx.MessaggiPosta.AsNoTracking().Where(m => m.DataRicezione >= dal && m.Esito != EsitoMessaggioPosta.ConReferti);
        if (esito is EsitoMessaggioPosta e) q = q.Where(m => m.Esito == e);
        var righe = await q.OrderByDescending(m => m.DataRicezione).Take(500)
            .Select(m => new { m.IdMessaggioPosta, m.DataRicezione, m.Mittente, m.DominioMittente, m.Oggetto, m.NomeLaboratorio, m.Esito, m.Messaggio, m.Origine })
            .ToListAsync(ct);
        return Ok(righe.Select(m => new
        {
            m.IdMessaggioPosta, data = m.DataRicezione.ToLocalTime().ToString("dd/MM/yyyy HH:mm"), m.Mittente, m.DominioMittente,
            m.Oggetto, m.NomeLaboratorio, esito = TestoEsito(m.Esito), codiceEsito = m.Esito.ToString(), m.Messaggio, origine = m.Origine.ToString()
        }));
    }

    /// <summary>Caricamento a mano di un'email (.eml o .msg), per i referti arrivati in un'altra casella.</summary>
    [HttpPost("api/referti-esterni/carica")]
    [RequestSizeLimit(40_000_000)]
    public async Task<IActionResult> Carica(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { messaggio = "Scegli un file .eml o .msg." });
        var est = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Dati.RefertiEsterni.LettoreEmail.Estensioni.Contains(est))
            return BadRequest(new { messaggio = "Si possono caricare solo email salvate da Outlook (.msg) o .eml." });
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var esito = await _servizio.ElaboraAsync(ms.ToArray(), Path.GetFileName(file.FileName), OrigineMessaggioPosta.Caricamento,
            null, _utente.IdUtente, ct);
        await _audit.RegistraAsync(AreaFunzionale.LaboratoriEsterni, "referti.caricata", esito.Errore ? EsitoOperazione.Errore : EsitoOperazione.Successo,
            tipoEntita: nameof(MessaggioPosta), idEntita: esito.IdMessaggio?.ToString(),
            dettaglio: new { File = Path.GetFileName(file.FileName), esito.Nuovo, esito.Referti, esito.Descrizione }, ct: ct);
        return Ok(new { messaggio = esito.Descrizione });
    }

    // ── Domini dei mittenti per laboratorio ──
    [HttpGet("api/referti-esterni/laboratori")]
    public async Task<IActionResult> Laboratori([FromServices] IRepositoryLaboratoriEsterni repo, CancellationToken ct)
    {
        var labs = await repo.LaboratoriPerMonitoraggioAsync(ct);
        var contatti = await _ctx.ContattiLaboratoriEsterni.AsNoTracking().Where(c => c.Attivo).ToDictionaryAsync(c => c.IdLabEsternoArcLab, ct);
        return Ok(labs.Where(l => l.Attivo || contatti.ContainsKey(l.Id))
            .Select(l =>
            {
                contatti.TryGetValue(l.Id, out var c);
                return new { l.Id, Nome = l.Nome?.Trim(), l.Attivo, l.NumeroProve, c?.DominiMittente, c?.GiorniSogliaRitardo };
            })
            .OrderBy(l => l.Nome));
    }

    public record RichiestaDomini(int IdLabEsterno, string? Nome, string? DominiMittente, int? GiorniSogliaRitardo);

    [HttpPost("api/referti-esterni/laboratori")]
    public async Task<IActionResult> SalvaDomini([FromBody] RichiestaDomini req, CancellationToken ct)
    {
        var errate = MittentiLaboratori.VociNonValide(req.DominiMittente);
        if (errate.Count > 0) return BadRequest(new { messaggio = "Non sono domini né indirizzi validi: " + string.Join(", ", errate) });
        if (req.GiorniSogliaRitardo is < 1 or > 365) return BadRequest(new { messaggio = "La soglia va da 1 a 365 giorni." });
        var voci = MittentiLaboratori.Voci(req.DominiMittente);
        var testo = voci.Count == 0 ? null : string.Join("; ", voci);
        if (testo?.Length > 1000) return BadRequest(new { messaggio = "Troppi domini: al massimo 1000 caratteri." });

        // Una voce già usata da un altro laboratorio renderebbe il mittente ambiguo.
        if (voci.Count > 0)
        {
            var altri = await _ctx.ContattiLaboratoriEsterni.AsNoTracking()
                .Where(c => c.Attivo && c.IdLabEsternoArcLab != req.IdLabEsterno && c.DominiMittente != null)
                .Select(c => new { c.NomeLaboratorio, c.DominiMittente }).ToListAsync(ct);
            var doppie = altri.SelectMany(a => MittentiLaboratori.Voci(a.DominiMittente).Where(voci.Contains).Select(v => $"{v} ({a.NomeLaboratorio})")).ToList();
            if (doppie.Count > 0) return BadRequest(new { messaggio = "Già usati da un altro laboratorio: " + string.Join(", ", doppie) });
        }

        var ora = DateTime.UtcNow;
        var c = await _ctx.ContattiLaboratoriEsterni.FirstOrDefaultAsync(x => x.IdLabEsternoArcLab == req.IdLabEsterno, ct);
        if (c is null)
        {
            c = new ContattoLaboratorioEsterno
            {
                IdLabEsternoArcLab = req.IdLabEsterno, DataCreazione = ora,
                NomeLaboratorio = Tronca(req.Nome?.Trim() is { Length: > 0 } n ? n : $"Laboratorio {req.IdLabEsterno}", 300)!
            };
            _ctx.ContattiLaboratoriEsterni.Add(c);
        }
        var prima = new { c.DominiMittente, c.GiorniSogliaRitardo };
        c.DominiMittente = testo;
        c.GiorniSogliaRitardo = req.GiorniSogliaRitardo;
        c.Attivo = true; c.DataCancellazione = null; c.DataUltimaModifica = ora; c.IdUtente = _utente.IdUtente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.LaboratoriEsterni, "referti.domini", EsitoOperazione.Successo,
            tipoEntita: nameof(ContattoLaboratorioEsterno), idEntita: req.IdLabEsterno.ToString(),
            dettaglio: new { c.NomeLaboratorio, prima, dopo = new { c.DominiMittente, c.GiorniSogliaRitardo } }, ct: ct);

        // Le email arrivate prima, con un mittente non ancora riconosciuto, si rileggono subito.
        var riconosciute = await _servizio.RielaboraNonRiconosciuteAsync(ct);
        return Ok(new
        {
            c.DominiMittente, c.GiorniSogliaRitardo,
            messaggio = "Salvato." + (riconosciute > 0 ? $" Riconosciute {riconosciute} email arrivate prima." : "")
        });
    }

    private static string TestoStato(StatoRefertoEsterno s) => s switch
    {
        StatoRefertoEsterno.DaAbbinare => "Da abbinare",
        StatoRefertoEsterno.Abbinato => "Abbinato",
        StatoRefertoEsterno.DaConfermare => "Da confermare",
        StatoRefertoEsterno.Sostituito => "Sostituito",
        StatoRefertoEsterno.Duplicato => "Duplicato",
        StatoRefertoEsterno.NonReferto => "Non è un referto",
        StatoRefertoEsterno.Annullato => "Annullato",
        _ => s.ToString()
    };

    private static string TestoEsito(EsitoMessaggioPosta e) => e switch
    {
        EsitoMessaggioPosta.ConReferti => "Con referti",
        EsitoMessaggioPosta.SenzaPdf => "Nessun PDF allegato",
        EsitoMessaggioPosta.MittenteNonRiconosciuto => "Mittente non riconosciuto",
        EsitoMessaggioPosta.Errore => "Email non leggibile",
        _ => e.ToString()
    };

    private static string SoloAscii(string s) =>
        new string(s.Select(ch => ch is >= ' ' and <= '~' && ch != '"' ? ch : '_').ToArray());

    private static string? Tronca(string? s, int max) => s is null ? null : s.Length > max ? s[..max] : s;
}
