using System.Net;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Documenti;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

public sealed record ModelloElencoRichiesteEsterne(IReadOnlyList<RichiestaAnalisiEsterna> Richieste);

public sealed record ModelloRichiestaEsterna(RichiestaAnalisiEsterna Richiesta, IReadOnlyList<Core.Modelli.VoceAnagrafica> Laboratori,
    string? DestinatariLaboratorio, string DestinatariCommessa)
{
    /// <summary>10/12/2026: laboratori non usabili (regola Attivo + Frase in ArcLab) → motivo; non si possono scegliere.</summary>
    public IReadOnlyDictionary<int, string> NonUsabili { get; init; } = new Dictionary<int, string>();
}

/// <summary>Dati del modulo (le righe arrivano come Parametri[i].… e Campioni[i].…).</summary>
public sealed class ModuloRichiestaEsterna
{
    public int? Id { get; set; }
    public DateTime? DataRichiesta { get; set; }
    public int IdLabEsterno { get; set; }
    public string? IndirizzoLaboratorio { get; set; }
    public string? OffertaLaboratorio { get; set; }
    public int GiorniConsegna { get; set; } = 10;
    public string? EmailRisultati { get; set; }
    public bool MostraCliente { get; set; }
    public int? IdClienteArcLab { get; set; }
    public string? Cliente { get; set; }
    public string? Insediamento { get; set; }
    public string? IndirizzoInsediamento { get; set; }
    public string? Note { get; set; }
    public string? NoteCommessa { get; set; }
    public List<ModuloParametro> Parametri { get; set; } = new();
    public List<ModuloCampione> Campioni { get; set; } = new();

    public sealed class ModuloParametro
    {
        public int? IdMetodoArcLab { get; set; }
        public string? Parametro { get; set; }
        public string? Metodo { get; set; }
        public string? Note { get; set; }
    }

    public sealed class ModuloCampione
    {
        public int? IdCampioneArcLab { get; set; }
        public string? Protocollo { get; set; }
        public string? Denominazione { get; set; }
        public DateTime? DataRicevimento { get; set; }
    }
}

/// <summary>
/// Richieste di analisi ai laboratori esterni (02/12/2026, richiesta di Ludo): parametri nuovi da affidare a un
/// laboratorio esterno (es. CSA) quando la «richiesta analisi lab ext» di ArcLab non si può usare. Dalla richiesta escono
/// il PDF per il laboratorio (scaricabile o inviato per e-mail ai contatti del laboratorio, copia a refertazione@) e la
/// richiesta di inserimento commessa per Bertozzi. La usa chi fa le offerte (preventivi.gestione). ArcLab in sola lettura.
/// </summary>
[RichiedePermesso(Permessi.PreventiviGestione)]
public class RichiesteEsterneController : Controller
{
    public const string ChiaveEmailCommessa = "RichiesteEsterne.EmailCommessa";
    public const string EmailCommessaPredefinita = "dbertozzi@mare-a.com";
    private const string Refertazione = "refertazione@mare-a.com";
    private const string CartellaImmagini = "images/preventivo";
    /// <summary>Centro Ricerche Marine (come negli invii ai laboratori esterni), se non c'è una richiesta precedente.</summary>
    private const int IdLabPredefinito = InviiLaboratoriEsterniController.IdLabPredefinito;

    private readonly ContestoLaboratorioAI _db;
    private readonly IRepositoryLaboratoriEsterni _labEsterni;
    private readonly IRepositoryControlli _catalogo;
    private readonly IServizioEmail _email;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;
    private readonly IWebHostEnvironment _ambiente;
    private readonly ILogger<RichiesteEsterneController> _log;

    public RichiesteEsterneController(ContestoLaboratorioAI db, IRepositoryLaboratoriEsterni labEsterni, IRepositoryControlli catalogo,
        IServizioEmail email, IContestoUtente utente, IServizioAudit audit, IWebHostEnvironment ambiente, ILogger<RichiesteEsterneController> log)
    {
        _db = db; _labEsterni = labEsterni; _catalogo = catalogo; _email = email; _utente = utente; _audit = audit; _ambiente = ambiente; _log = log;
    }

    private string Immagini => Path.Combine(_ambiente.WebRootPath, CartellaImmagini);

    private Task<RichiestaAnalisiEsterna?> CaricaAsync(int id, CancellationToken ct) =>
        _db.Set<RichiestaAnalisiEsterna>().Include(r => r.Parametri).Include(r => r.Campioni)
            .FirstOrDefaultAsync(r => r.IdRichiestaAnalisiEsterna == id, ct);

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Titolo"] = "Richieste a laboratori esterni";
        var elenco = await _db.Set<RichiestaAnalisiEsterna>().AsNoTracking().Include(r => r.Campioni)
            .OrderByDescending(r => r.Anno).ThenByDescending(r => r.Numero).Take(300).ToListAsync(ct);
        return View(new ModelloElencoRichiesteEsterne(elenco));
    }

    public async Task<IActionResult> Modifica(int? id, int? daProposta, [FromServices] IFonteLaboratoriPerCliente fonteLab, CancellationToken ct)
    {
        RichiestaAnalisiEsterna r;
        if (id is int i)
        {
            var trovata = await CaricaAsync(i, ct);
            if (trovata is null) return NotFound();
            r = trovata;
        }
        else
        {
            // Nuova: laboratorio e indirizzo dell'ultima richiesta di chi scrive (o il predefinito).
            var ultima = await _db.Set<RichiestaAnalisiEsterna>().AsNoTracking()
                .OrderByDescending(x => x.IdRichiestaAnalisiEsterna).FirstOrDefaultAsync(ct);
            r = new RichiestaAnalisiEsterna
            {
                DataRichiesta = DateTime.Today,
                IdLabEsternoArcLab = ultima?.IdLabEsternoArcLab ?? IdLabPredefinito,
                IndirizzoLaboratorio = ultima?.IndirizzoLaboratorio,
                EmailRisultati = Refertazione,
                MostraCliente = true
            };
            // 09/12/2026: «Crea richiesta al laboratorio esterno» da Proposta controlli (definizione-proposta-controlli-preventivi.md
            // §2, decisione 6): laboratorio e parametri dai metodi nuovi esterni della proposta; si controlla e si salva qui.
            if (daProposta is int idp)
            {
                var prop = await _db.ProposteControllo.AsNoTracking().Include(x => x.Righe)
                    .FirstOrDefaultAsync(x => x.IdPropostaControllo == idp && x.Attivo, ct);
                var esterni = prop?.Righe.Where(x => x.MetodoNuovo && x.IdLabEsternoArcLab is not null).OrderBy(x => x.Progressivo).ToList() ?? [];
                if (prop is not null && esterni.Count > 0)
                {
                    var lab = esterni[0].IdLabEsternoArcLab!.Value;
                    r.IdLabEsternoArcLab = lab;
                    r.IndirizzoLaboratorio = await _db.Set<RichiestaAnalisiEsterna>().AsNoTracking()
                        .Where(x => x.IdLabEsternoArcLab == lab && x.IndirizzoLaboratorio != null)
                        .OrderByDescending(x => x.IdRichiestaAnalisiEsterna).Select(x => x.IndirizzoLaboratorio).FirstOrDefaultAsync(ct);
                    r.Note = $"Richiesta per la proposta di controllo {ProposteNeiPreventivi.Codice(idp)} «{prop.Controllo}»: metodi non ancora in uso da noi.";
                    var ordine = 1;
                    foreach (var x in esterni)
                        r.Parametri.Add(new ParametroRichiestaAnalisiEsterna
                        {
                            Ordine = ordine++,
                            Parametro = string.IsNullOrWhiteSpace(x.Matrice) ? x.Parametro ?? "" : $"{x.Parametro} ({x.Matrice})",
                            Metodo = x.RifBiblio,
                            Note = string.Join(" · ", new[] { x.AccreditatoLab ? "accreditato (elenco ACCREDIA)" : "non accreditato", x.NoteMetodoNuovo }
                                .Where(t => !string.IsNullOrWhiteSpace(t)))
                        });
                }
            }
        }
        ViewData["Titolo"] = id is null ? "Nuova richiesta a laboratorio esterno" : $"Richiesta {r.NumeroCompleto}";
        var laboratori = await _labEsterni.LaboratoriAsync(ct);
        var regola = await fonteLab.CaricaAsync(ct);
        return View(new ModelloRichiestaEsterna(r, laboratori, await DestinatariLaboratorioAsync(r.IdLabEsternoArcLab, ct),
            string.Join("; ", await DestinatariCommessaAsync(ct)))
        {
            NonUsabili = laboratori.Select(l => (l.Id, Motivo: regola.MotivoNonUsabile(l.Id))).Where(x => x.Motivo is not null)
                .ToDictionary(x => x.Id, x => x.Motivo!)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Salva(ModuloRichiestaEsterna m, string? azione, [FromServices] IFonteLaboratoriPerCliente fonteLab, CancellationToken ct)
    {
        var adesso = DateTime.UtcNow;
        RichiestaAnalisiEsterna r;
        if (m.Id is int id)
        {
            var trovata = await CaricaAsync(id, ct);
            if (trovata is null) return NotFound();
            r = trovata;
        }
        else
        {
            var anno = (m.DataRichiesta ?? DateTime.Today).Year;
            var numero = (await _db.Set<RichiestaAnalisiEsterna>().Where(x => x.Anno == anno).MaxAsync(x => (int?)x.Numero, ct) ?? 0) + 1;
            r = new RichiestaAnalisiEsterna
            {
                Anno = anno, Numero = numero, DataCreazione = adesso,
                IdUtente = _utente.IdUtente, NomeUtente = Tronca(_utente.NomeCompleto, 100)
            };
            _db.Add(r);
        }

        var laboratori = await _labEsterni.LaboratoriAsync(ct);
        // 10/12/2026: un laboratorio non attivo o senza Frase in ArcLab non si sceglie; se era già sulla richiesta resta
        // (la richiesta si modifica), ma non si invia.
        var regola = await fonteLab.CaricaAsync(ct);
        if (m.IdLabEsterno != r.IdLabEsternoArcLab && regola.MotivoNonUsabile(m.IdLabEsterno) is string motivoScelta)
        {
            TempData["Errore"] = $"Laboratorio non cambiato: {laboratori.FirstOrDefault(l => l.Id == m.IdLabEsterno)?.Nome?.Trim()} – {motivoScelta}.";
            m.IdLabEsterno = r.IdLabEsternoArcLab;
        }
        var lab = laboratori.FirstOrDefault(l => l.Id == m.IdLabEsterno);
        r.DataRichiesta = (m.DataRichiesta ?? DateTime.Today).Date;
        r.IdLabEsternoArcLab = m.IdLabEsterno;
        r.NomeLaboratorio = Tronca(lab?.Nome?.Trim(), 255) ?? r.NomeLaboratorio;
        r.IndirizzoLaboratorio = Tronca(m.IndirizzoLaboratorio?.Trim(), 500);
        r.OffertaLaboratorio = Tronca(m.OffertaLaboratorio?.Trim(), 200);
        r.GiorniConsegna = m.GiorniConsegna is > 0 and < 100 ? m.GiorniConsegna : 10;
        r.EmailRisultati = Tronca(string.IsNullOrWhiteSpace(m.EmailRisultati) ? Refertazione : m.EmailRisultati.Trim(), 255);
        r.MostraCliente = m.MostraCliente;
        r.IdClienteArcLab = m.IdClienteArcLab;
        r.Cliente = Tronca(m.Cliente?.Trim(), 255);
        r.Insediamento = Tronca(m.Insediamento?.Trim(), 255);
        r.IndirizzoInsediamento = Tronca(m.IndirizzoInsediamento?.Trim(), 300);
        r.Note = Tronca(m.Note?.Trim(), 2000);
        r.NoteCommessa = Tronca(m.NoteCommessa?.Trim(), 2000);
        r.DataUltimaModifica = adesso;

        // Righe: si riscrivono da capo (sono figlie della richiesta, nessun riferimento esterno).
        _db.RemoveRange(r.Parametri);
        _db.RemoveRange(r.Campioni);
        r.Parametri = m.Parametri.Where(p => !string.IsNullOrWhiteSpace(p.Parametro)).Select((p, i) => new ParametroRichiestaAnalisiEsterna
        {
            Ordine = i + 1, IdMetodoArcLab = p.IdMetodoArcLab, Parametro = Tronca(p.Parametro!.Trim(), 300)!,
            Metodo = Tronca(p.Metodo?.Trim(), 300), Note = Tronca(p.Note?.Trim(), 500)
        }).ToList();
        r.Campioni = m.Campioni.Where(c => !string.IsNullOrWhiteSpace(c.Denominazione) || !string.IsNullOrWhiteSpace(c.Protocollo))
            .Select((c, i) => new CampioneRichiestaAnalisiEsterna
            {
                Ordine = i + 1, IdCampioneArcLab = c.IdCampioneArcLab, Protocollo = Tronca(c.Protocollo?.Trim(), 30),
                Denominazione = Tronca(string.IsNullOrWhiteSpace(c.Denominazione) ? "—" : c.Denominazione.Trim(), 500)!,
                DataRicevimento = c.DataRicevimento
            }).ToList();

        if (lab is null) { TempData["Errore"] = "Scegli il laboratorio esterno."; }
        await _db.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Preventivi, "richiestaesterna.salvata", EsitoOperazione.Successo,
            "RichiestaAnalisiEsterna", r.IdRichiestaAnalisiEsterna.ToString(), new { r.Anno, r.Numero, r.NomeLaboratorio }, ct);

        var dest = Url.Action(nameof(Modifica), new { id = r.IdRichiestaAnalisiEsterna })!;
        if (azione is "invia-laboratorio" or "invia-commessa" && regola.MotivoNonUsabile(r.IdLabEsternoArcLab) is string motivoInvio)
        {
            TempData["Errore"] = $"La richiesta non si può inviare: {r.NomeLaboratorio} – {motivoInvio}. Cambia laboratorio o sistemalo in ArcLab.";
            return Redirect(dest);
        }
        if (azione == "invia-laboratorio") return await InviaLaboratorioInternoAsync(r, ct);
        if (azione == "invia-commessa") return await InviaCommessaInternoAsync(r, ct);
        TempData["Messaggio"] ??= "Salvato.";
        return Redirect(dest);
    }

    public async Task<IActionResult> PdfLaboratorio(int id, CancellationToken ct)
    {
        var r = await CaricaAsync(id, ct);
        if (r is null) return NotFound();
        return File(GeneratoreRichiestaAnalisiEsterna.PdfLaboratorio(r, Immagini), "application/pdf", GeneratoreRichiestaAnalisiEsterna.NomeFileLaboratorio(r));
    }

    public async Task<IActionResult> PdfCommessa(int id, CancellationToken ct)
    {
        var r = await CaricaAsync(id, ct);
        if (r is null) return NotFound();
        return File(GeneratoreRichiestaAnalisiEsterna.PdfCommessa(r, Immagini), "application/pdf", GeneratoreRichiestaAnalisiEsterna.NomeFileCommessa(r));
    }

    private async Task<IActionResult> InviaLaboratorioInternoAsync(RichiestaAnalisiEsterna r, CancellationToken ct)
    {
        var dest = Url.Action(nameof(Modifica), new { id = r.IdRichiestaAnalisiEsterna })!;
        if (r.Parametri.Count == 0) { TempData["Errore"] = "Aggiungi almeno un parametro."; return Redirect(dest); }
        var contatto = await _db.Set<ContattoLaboratorioEsterno>().AsNoTracking()
            .FirstOrDefaultAsync(c => c.IdLabEsternoArcLab == r.IdLabEsternoArcLab && c.Attivo, ct);
        var destinatari = Indirizzi(contatto?.EmailDestinatari);
        if (destinatari.Count == 0)
        {
            TempData["Errore"] = "Il laboratorio non ha indirizzi e-mail: aggiungili in «Invio campioni ai laboratori esterni», oppure scarica il PDF e mandalo tu.";
            return Redirect(dest);
        }
        var copia = Indirizzi(contatto?.EmailCopia).Append(Refertazione).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var pdf = GeneratoreRichiestaAnalisiEsterna.PdfLaboratorio(r, Immagini);
        var oggetto = $"MARE.A – Richiesta esecuzione analisi n. {r.NumeroCompleto}" +
                      (string.IsNullOrWhiteSpace(r.OffertaLaboratorio) ? "" : $" (Vs. offerta {r.OffertaLaboratorio})");
        var corpo = "<p>Buongiorno,</p><p>in allegato la nostra richiesta di esecuzione analisi n. " + WebUtility.HtmlEncode(r.NumeroCompleto) +
                    ". Per qualsiasi chiarimento potete rispondere a questa e-mail.</p><p>Cordiali saluti<br>MARE.A srl – Laboratorio</p>";
        try
        {
            await _email.InviaConAllegatiAsync(destinatari, oggetto, corpo,
                new[] { new AllegatoEmail(GeneratoreRichiestaAnalisiEsterna.NomeFileLaboratorio(r), pdf, "application/pdf") }, ct,
                rispondiA: new[] { Refertazione }, copia: copia);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Richiesta {Numero} non inviata al laboratorio", r.NumeroCompleto);
            TempData["Errore"] = "E-mail non inviata: " + ex.Message;
            return Redirect(dest);
        }
        r.DataInvioLaboratorio = DateTime.UtcNow;
        r.DestinatariLaboratorio = Tronca(string.Join("; ", destinatari), 500);
        if (r.Stato == StatoRichiestaAnalisiEsterna.Bozza) r.Stato = StatoRichiestaAnalisiEsterna.Inviata;
        await _db.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Preventivi, "richiestaesterna.inviata.laboratorio", EsitoOperazione.Successo,
            "RichiestaAnalisiEsterna", r.IdRichiestaAnalisiEsterna.ToString(), new { r.NomeLaboratorio, destinatari }, ct);
        TempData["Messaggio"] = $"Richiesta inviata a {string.Join(", ", destinatari)} (copia a {string.Join(", ", copia)}).";
        return Redirect(dest);
    }

    private async Task<IActionResult> InviaCommessaInternoAsync(RichiestaAnalisiEsterna r, CancellationToken ct)
    {
        var dest = Url.Action(nameof(Modifica), new { id = r.IdRichiestaAnalisiEsterna })!;
        var destinatari = await DestinatariCommessaAsync(ct);
        var pdf = GeneratoreRichiestaAnalisiEsterna.PdfCommessa(r, Immagini);
        var e = (string? s) => WebUtility.HtmlEncode(s ?? "");
        var corpo = $"<p>{e(_utente.NomeCompleto ?? "Un collega")} chiede l'inserimento della commessa per analisi affidate a " +
                    $"<b>{e(r.NomeLaboratorio)}</b> (richiesta n. {e(r.NumeroCompleto)}).</p>" +
                    $"<p>Cliente: <b>{e(r.Cliente)}</b>{(string.IsNullOrWhiteSpace(r.Insediamento) ? "" : " – " + e(r.Insediamento))}<br>" +
                    $"Parametri: {e(string.Join(", ", r.Parametri.Select(p => p.Parametro)))}</p>" +
                    (string.IsNullOrWhiteSpace(r.NoteCommessa) ? "" : $"<p>Note: {e(r.NoteCommessa)}</p>") +
                    "<p>Il dettaglio è nel PDF allegato e in LaboratorioAI → Commerciale → Richieste a laboratori esterni.</p>";
        try
        {
            await _email.InviaConAllegatiAsync(destinatari, $"Richiesta inserimento commessa – {r.Cliente} – {r.NomeLaboratorio}", corpo,
                new[] { new AllegatoEmail(GeneratoreRichiestaAnalisiEsterna.NomeFileCommessa(r), pdf, "application/pdf") }, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Richiesta commessa {Numero} non inviata", r.NumeroCompleto);
            TempData["Errore"] = "E-mail non inviata: " + ex.Message;
            return Redirect(dest);
        }
        r.DataInvioCommessa = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Preventivi, "richiestaesterna.inviata.commessa", EsitoOperazione.Successo,
            "RichiestaAnalisiEsterna", r.IdRichiestaAnalisiEsterna.ToString(), new { destinatari }, ct);
        TempData["Messaggio"] = $"Richiesta di inserimento commessa inviata a {string.Join(", ", destinatari)}.";
        return Redirect(dest);
    }

    [HttpPost]
    public async Task<IActionResult> CambiaStato(int id, StatoRichiestaAnalisiEsterna stato, CancellationToken ct)
    {
        var r = await CaricaAsync(id, ct);
        if (r is null) return NotFound();
        r.Stato = stato;
        if (stato == StatoRichiestaAnalisiEsterna.CommessaInserita)
        {
            r.DataCommessaInserita = DateTime.UtcNow;
            r.NomeCommessaInserita = Tronca(_utente.NomeCompleto, 100);
        }
        r.DataUltimaModifica = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Preventivi, "richiestaesterna.stato", EsitoOperazione.Successo,
            "RichiestaAnalisiEsterna", id.ToString(), new { stato = stato.ToString() }, ct);
        TempData["Messaggio"] = "Stato aggiornato.";
        return RedirectToAction(nameof(Modifica), new { id });
    }

    /// <summary>Copia come nuova richiesta (stesso laboratorio, parametri e cliente; campioni da rifare).</summary>
    [HttpPost]
    public async Task<IActionResult> Duplica(int id, CancellationToken ct)
    {
        var o = await CaricaAsync(id, ct);
        if (o is null) return NotFound();
        var anno = DateTime.Today.Year;
        var numero = (await _db.Set<RichiestaAnalisiEsterna>().Where(x => x.Anno == anno).MaxAsync(x => (int?)x.Numero, ct) ?? 0) + 1;
        var adesso = DateTime.UtcNow;
        var n = new RichiestaAnalisiEsterna
        {
            Anno = anno, Numero = numero, DataRichiesta = DateTime.Today, IdLabEsternoArcLab = o.IdLabEsternoArcLab,
            NomeLaboratorio = o.NomeLaboratorio, IndirizzoLaboratorio = o.IndirizzoLaboratorio, OffertaLaboratorio = o.OffertaLaboratorio,
            GiorniConsegna = o.GiorniConsegna, EmailRisultati = o.EmailRisultati, MostraCliente = o.MostraCliente,
            IdClienteArcLab = o.IdClienteArcLab, Cliente = o.Cliente, Insediamento = o.Insediamento, IndirizzoInsediamento = o.IndirizzoInsediamento,
            Note = o.Note, NoteCommessa = o.NoteCommessa, DataCreazione = adesso, DataUltimaModifica = adesso,
            IdUtente = _utente.IdUtente, NomeUtente = Tronca(_utente.NomeCompleto, 100),
            Parametri = o.Parametri.OrderBy(p => p.Ordine).Select(p => new ParametroRichiestaAnalisiEsterna
            { Ordine = p.Ordine, IdMetodoArcLab = p.IdMetodoArcLab, Parametro = p.Parametro, Metodo = p.Metodo, Note = p.Note }).ToList()
        };
        _db.Add(n);
        await _db.SaveChangesAsync(ct);
        TempData["Messaggio"] = $"Creata la richiesta {n.NumeroCompleto} come copia della {o.NumeroCompleto}: aggiungi i campioni.";
        return RedirectToAction(nameof(Modifica), new { id = n.IdRichiestaAnalisiEsterna });
    }

    // ── API per il modulo ───────────────────────────────────────────

    /// <summary>Campioni di un lotto ArcLab, con cliente e insediamento.</summary>
    [HttpGet("api/richieste-esterne/lotto")]
    public async Task<IActionResult> Lotto([FromQuery] string? cod, CancellationToken ct)
    {
        var codice = (cod ?? "").Trim();
        var barra = codice.IndexOf('/');
        if (barra > 0) codice = codice[..barra];
        if (codice.Length == 0) return BadRequest(new { messaggio = "Scrivi il codice del lotto." });
        var campioni = await _labEsterni.CampioniDelLottoAsync(codice, ct);
        return Ok(campioni.Select(c => new
        {
            c.IdCampione, c.NumeroCampione, c.DenominazioneCampione, c.Matrice,
            DataRicezione = c.DataRicezione?.ToString("yyyy-MM-dd"), c.IdCliente, c.RagioneSociale, c.NomeInsediamento, c.IndirizzoInsediamento
        }));
    }

    /// <summary>Metodi del catalogo ArcLab che contengono il testo; quelli del laboratorio scelto per primi.</summary>
    [HttpGet("api/richieste-esterne/metodi")]
    public async Task<IActionResult> Metodi([FromQuery] string? q, [FromQuery] int? lab, CancellationToken ct)
    {
        if ((q ?? "").Trim().Length < 2) return Ok(Array.Empty<object>());
        var metodi = await _catalogo.MetodiCatalogoAsync(q!.Trim(), ct);
        return Ok(metodi.OrderByDescending(m => lab is int l && m.IdLabEsterno == l).Take(40).Select(m => new
        {
            m.Id, Parametro = m.DettagliMetodo ?? m.DenominazioneRiga ?? m.Descrizione, Metodo = m.RifBiblio,
            DelLaboratorio = lab is int l2 && m.IdLabEsterno == l2
        }));
    }

    /// <summary>Indirizzo usato nell'ultima richiesta allo stesso laboratorio (per riproporlo).</summary>
    [HttpGet("api/richieste-esterne/indirizzo")]
    public async Task<IActionResult> Indirizzo([FromQuery] int lab, CancellationToken ct)
    {
        var ultima = await _db.Set<RichiestaAnalisiEsterna>().AsNoTracking()
            .Where(r => r.IdLabEsternoArcLab == lab && r.IndirizzoLaboratorio != null)
            .OrderByDescending(r => r.IdRichiestaAnalisiEsterna).Select(r => r.IndirizzoLaboratorio).FirstOrDefaultAsync(ct);
        return Ok(new { indirizzo = ultima, destinatari = await DestinatariLaboratorioAsync(lab, ct) });
    }

    // ── Supporto ────────────────────────────────────────────────────

    private async Task<string?> DestinatariLaboratorioAsync(int idLab, CancellationToken ct) =>
        await _db.Set<ContattoLaboratorioEsterno>().AsNoTracking()
            .Where(c => c.IdLabEsternoArcLab == idLab && c.Attivo).Select(c => c.EmailDestinatari).FirstOrDefaultAsync(ct);

    private async Task<List<string>> DestinatariCommessaAsync(CancellationToken ct)
    {
        var conf = await _db.Configurazioni.AsNoTracking().FirstOrDefaultAsync(x => x.Chiave == ChiaveEmailCommessa, ct);
        var elenco = Indirizzi(conf?.Valore);
        return elenco.Count > 0 ? elenco : Indirizzi(EmailCommessaPredefinita);
    }

    private static List<string> Indirizzi(string? testo) =>
        (testo ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => s.Contains('@')).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static string? Tronca(string? s, int max) => s is null || s.Length <= max ? s : s[..max];
}
