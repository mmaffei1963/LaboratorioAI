using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Offerte;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Documenti;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Preventivi/offerte commerciali. Compone le offerte a partire dai controlli e metodi ArcLab
/// (sola lettura) e le salva nello schema «preventivi». MAI scrittura su ArcLab.
/// </summary>
[RichiedePermesso(Permessi.PreventiviGestione)]
public class PreventiviController : Controller
{
    private const string ChiaveRevisione = "Preventivi.RevisioneCondizioni";
    private const string RevisioneDefault = "Mod. Com. 05 Rev. 18 del 16/04/25";

    /// <summary>Revisione corrente delle Condizioni Generali (da Configurazioni, con fallback al default).</summary>
    private async Task<string> RevisioneCorrenteAsync(CancellationToken ct)
    {
        var c = await _ctx.Configurazioni.AsNoTracking().FirstOrDefaultAsync(x => x.Chiave == ChiaveRevisione, ct);
        return string.IsNullOrWhiteSpace(c?.Valore) ? RevisioneDefault : c!.Valore!;
    }

    private readonly ContestoLaboratorioAI _ctx;
    private readonly IServizioPreventivi _servizio;
    private readonly IRepositoryControlli _catalogo;
    private readonly IRepositoryAnagrafiche _anagrafiche;
    private readonly IRepositoryLaboratoriEsterni _labEsterni;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;
    private readonly IGeneratoreOffertaPreventivo _offerta;
    private readonly IWebHostEnvironment _ambiente;

    public PreventiviController(
        ContestoLaboratorioAI ctx, IServizioPreventivi servizio, IRepositoryControlli catalogo,
        IRepositoryAnagrafiche anagrafiche, IRepositoryLaboratoriEsterni labEsterni,
        IContestoUtente utente, IServizioAudit audit, IGeneratoreOffertaPreventivo offerta,
        IWebHostEnvironment ambiente)
    {
        _ctx = ctx; _servizio = servizio; _catalogo = catalogo; _anagrafiche = anagrafiche;
        _labEsterni = labEsterni; _utente = utente; _audit = audit; _offerta = offerta; _ambiente = ambiente;
    }

    private const string ModelloCartaIntestata = "docx/Carta_intestata_Marea.docx";
    private const string CartellaImmaginiCartaIntestata = "images/preventivo";

    public IActionResult Index()
    {
        ViewData["Titolo"] = "Preventivi";
        ViewData["PuoApprovare"] = _utente.HaPermesso(Permessi.PreventiviApprova);
        return View();
    }

    // ═══════════════════════════════════════════════════════════════
    // Cataloghi (ArcLab, sola lettura) e listino
    // ═══════════════════════════════════════════════════════════════

    /// <summary>Ricerca clienti ArcLab per ragione sociale (anagrafica mista: se non trovato si digita libero).</summary>
    [HttpGet("api/preventivi/clienti")]
    public async Task<IActionResult> Clienti([FromQuery] string? filtro, CancellationToken ct)
    {
        var clienti = await _anagrafiche.ClientiAsync(ct);
        if (!string.IsNullOrWhiteSpace(filtro))
        {
            var f = filtro.Trim();
            clienti = clienti
                .Where(c => c.Nome.Contains(f, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        return Json(clienti.Take(50).Select(c => new { c.Id, c.Nome }));
    }

    /// <summary>
    /// Dettaglio del cliente (Partita IVA + indirizzi dei suoi insediamenti) per precompilare il form
    /// quando si sceglie un cliente già in archivio. La PIVA è univoca; l'indirizzo dipende dall'insediamento
    /// (un cliente può averne più di uno), quindi la UI mostra un selettore se ce n'è più di uno.
    /// </summary>
    [HttpGet("api/preventivi/clienti/{id:int}/dettaglio")]
    public async Task<IActionResult> DettaglioCliente(int id, [FromServices] IRepositoryConsulenze consulenze, CancellationToken ct)
    {
        var d = await _anagrafiche.DettaglioClienteAsync(id, ct);
        if (d is null) return NotFound();
        // 29/10/2026: telefono dall'anagrafica AZW (ANACF), collegata come nei preventivi di consulenza.
        string? telefono = null;
        var anagrafica = await consulenze.AnagraficaClienteAsync(id, ct);
        if (anagrafica is not null)
            telefono = (await LaboratorioAI.Dati.Consulenza.AnagraficaAzw.TrovaAsync(_ctx, anagrafica, ct)).Cliente?.Telefono?.Trim();
        return Json(new { d.IdCliente, d.PartitaIva, d.Indirizzo, d.Cap, d.Citta, d.Provincia, d.Email, Telefono = telefono });
    }

    /// <summary>Controlli attivi da aggiungere al preventivo.</summary>
    [HttpGet("api/preventivi/controlli")]
    public async Task<IActionResult> Controlli(CancellationToken ct) =>
        Json(await _catalogo.ControlliAttiviAsync(ct));

    // ═══════════════════════════════════════════════════════════════
    // 09/12/2026: proposte di controllo nel preventivo (definizione-proposta-controlli-preventivi.md §3)
    // ═══════════════════════════════════════════════════════════════

    /// <summary>Proposte di controllo che si possono mettere nel preventivo (anche in bozza), le più recenti prima.</summary>
    [HttpGet("api/preventivi/proposte")]
    public async Task<IActionResult> Proposte(CancellationToken ct)
    {
        var lista = await _ctx.ProposteControllo.AsNoTracking()
            // 09/12/2026: le proposte da riapprovare (approvate e poi modificate nei metodi) non entrano in preventivi nuovi.
            .Where(p => p.Attivo && p.DataCancellazione == null && p.Righe.Any()
                        && !(p.Stato == StatoProposta.DaApprovare && p.DataVersioneApprovata != null))
            .OrderByDescending(p => p.DataUltimaModifica).Take(300)
            .Select(p => new
            {
                p.IdPropostaControllo, p.Controllo, p.Stato, p.IdControlloArcLab,
                NumeroMetodi = p.Righe.Count, Totale = p.Righe.Sum(r => r.CostoMetodoEuro ?? 0m),
                MetodiNuovi = p.Righe.Count(r => r.MetodoNuovo)
            }).ToListAsync(ct);
        return Json(lista.Select(p => new
        {
            p.IdPropostaControllo, Codice = ProposteNeiPreventivi.Codice(p.IdPropostaControllo), p.Controllo,
            Stato = p.Stato.ToString(),
            Approvata = p.Stato is StatoProposta.Approvato or StatoProposta.Trasmesso or StatoProposta.Importato,
            p.IdControlloArcLab, p.NumeroMetodi, p.Totale, p.MetodiNuovi
        }));
    }

    /// <summary>
    /// Compone la riga «proposta controllo»: copia dei metodi della proposta, con accreditamento, denominazione, costo e frase
    /// del laboratorio esterno letti oggi da ArcLab; prezzo = somma dei costi dei metodi (listino della proposta).
    /// </summary>
    [HttpPost("api/preventivi/riga-proposta")]
    public async Task<IActionResult> RigaProposta([FromBody] RichiestaRigaProposta req, CancellationToken ct)
    {
        var p = await _ctx.ProposteControllo.AsNoTracking().Include(x => x.Righe)
            .FirstOrDefaultAsync(x => x.IdPropostaControllo == req.IdPropostaControllo && x.Attivo && x.DataCancellazione == null, ct);
        if (p is null) return NotFound(new { messaggio = "Proposta di controllo non trovata." });
        if (p.Righe.Count == 0) return BadRequest(new { messaggio = "La proposta non ha metodi." });
        // 09/12/2026: approvata e poi modificata nei metodi → si riapprova prima di usarla (decisione di Mirko del 09/12/2026).
        if (!RegoleProposteControllo.UsabileNeiPreventivi(p))
            return BadRequest(new { messaggio = $"La proposta {ProposteNeiPreventivi.Codice(p.IdPropostaControllo)} è stata modificata dopo l'approvazione ed è da riapprovare in Proposta controlli: finché non è riapprovata non si usa nei preventivi (le righe già fatte restano sulla versione approvata)." });

        var catalogo = (await _catalogo.MetodiCatalogoAsync(null, ct)).GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.First());
        var frasi = (await _labEsterni.LaboratoriConFraseAsync(ct)).GroupBy(l => l.Id).ToDictionary(g => g.Key, g => g.First().Frase);

        var riga = new RigaPreventivo
        {
            Tipo = TipoRigaPreventivo.PropostaControllo,
            IdPropostaControllo = p.IdPropostaControllo,
            DataVersioneProposta = p.DataUltimaModifica,
            Descrizione = p.Controllo,
            OriginePrezzo = OriginePrezzoPreventivo.Listino,
            ScontoPercentuale = req.ScontoPercentuale,
            Quantita = 1
        };
        foreach (var r in p.Righe.OrderBy(x => x.Progressivo))
        {
            VoceMetodo? cat = null;
            if (r.IdMetodoArcLab is int idm) catalogo.TryGetValue(idm, out cat);
            riga.Metodi.Add(new RigaMetodoPreventivo
            {
                Progressivo = riga.Metodi.Count + 1,
                IdMetodoArcLab = r.IdMetodoArcLab,
                Libero = r.MetodoNuovo,   // 09/12/2026: metodo nuovo, non ancora in ArcLab (definizione §2)
                Descrizione = r.Metodo,
                DenominazioneRiga = r.DenominazioneRiga,
                Denominazione = r.MetodoNuovo
                    ? (string.IsNullOrWhiteSpace(r.Matrice) ? r.Parametro : $"{r.Parametro} ({r.Matrice})")
                    : cat?.DettagliMetodo ?? r.DenominazioneRiga,
                RiferimentoNormativo = r.RifBiblio,
                UnitaMisura = r.UnitaMisura,
                CostoMetodoEuro = cat?.Costo ?? r.CostoMetodoEuro,
                // «Accreditato» in offerta è l'accreditamento MARE.A: solo metodi ArcLab accreditati eseguiti da noi. In subappalto
                // vale solo il § del laboratorio; i metodi nuovi (esterni o interni da validare) non sono mai accreditati MARE.A.
                Accreditato = !r.MetodoNuovo && r.IdLabEsternoArcLab is null && (cat?.Accreditato ?? false),
                CifreSignificative = r.CifreSignificative,
                MaxDecimali = r.MaxDecimali,
                IdLabEsternoArcLab = r.IdLabEsternoArcLab,
                LabEsterno = r.LabEsterno,
                LabEsternoFrase = r.IdLabEsternoArcLab is int idl ? frasi.GetValueOrDefault(idl) : null
            });
        }
        riga.PrezzoBase = Math.Round(riga.Metodi.Sum(m => m.CostoMetodoEuro ?? 0m), 2, MidpointRounding.AwayFromZero);
        riga.PrezzoFinale = Math.Round(riga.PrezzoBase * (1 - riga.ScontoPercentuale / 100m), 2, MidpointRounding.AwayFromZero);
        return Json(ProiettaRiga(riga));
    }

    /// <summary>
    /// Stato delle proposte presenti nelle righe (per gli avvisi a video): approvata o no, ultima modifica (per «la proposta
    /// è cambiata»), controllo ArcLab abbinato (per «trasforma in controllo esistente»).
    /// </summary>
    [HttpGet("api/preventivi/proposte/stato")]
    public async Task<IActionResult> StatoProposte([FromQuery] string? ids, CancellationToken ct)
    {
        var elenco = (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => int.TryParse(x, out var n) ? n : 0).Where(n => n > 0).Distinct().Take(200).ToList();
        var lista = await _ctx.ProposteControllo.AsNoTracking()
            .Where(p => elenco.Contains(p.IdPropostaControllo)).ToListAsync(ct);
        return Json(lista.ToDictionary(p => p.IdPropostaControllo.ToString(), p => new
        {
            Codice = ProposteNeiPreventivi.Codice(p.IdPropostaControllo), p.Controllo, Stato = p.Stato.ToString(),
            p.Approvata, p.Attivo, p.DataUltimaModifica, p.IdControlloArcLab,
            // 09/12/2026: versione approvata (la riga si invia se è su questa) e «da riapprovare»
            p.VersioneApprovata, p.DaRiapprovare
        }));
    }

    /// <summary>02/12/2026: approvazione dei prezzi sotto il minimo (non registrato nel contenitore).</summary>
    private ApprovazionePrezziMinimi Approvazioni => ActivatorUtilities.CreateInstance<ApprovazionePrezziMinimi>(HttpContext.RequestServices);

    /// <summary>
    /// 02/12/2026: prezzo minimo di riferimento dei controlli indicati (commesse attive, altrimenti listino), per
    /// l'avviso a video. Il riferimento (cliente e commessa) solo a chi può approvare.
    /// </summary>
    [HttpGet("api/preventivi/minimi")]
    public async Task<IActionResult> Minimi([FromServices] IRepositoryCommesse commesse, [FromQuery] string? ids, CancellationToken ct)
    {
        var elenco = (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => int.TryParse(x, out var n) ? n : 0).Where(n => n > 0).Distinct().Take(200).ToList();
        var minimi = await new ServizioPrezziMinimi(commesse, _catalogo).MinimiAsync(elenco, ct);
        var puoApprovare = _utente.HaPermesso(Permessi.PreventiviApprova);
        return Json(minimi.ToDictionary(x => x.Key.ToString(), x => new { prezzo = x.Value.Prezzo, riferimento = puoApprovare ? x.Value.Riferimento : null }));
    }

    /// <summary>27/10/2026: prezzo minimo e massimo di ogni controllo nelle commesse di laboratorio attive.</summary>
    [HttpGet("api/preventivi/prezzi-commesse")]
    public async Task<IActionResult> PrezziCommesse([FromServices] IRepositoryCommesse commesse, CancellationToken ct) =>
        Json((await commesse.PrezziControlliCommesseAttiveAsync(ct))
            .ToDictionary(x => x.IdControllo.ToString(), x => new { x.Minimo, x.Massimo, x.Commesse, x.Medio }));

    /// <summary>Verifica se un metodo è già presente tra i nostri (prima di inserirlo a campo libero).</summary>
    [HttpGet("api/preventivi/metodi")]
    public async Task<IActionResult> Metodi([FromQuery] string? filtro, CancellationToken ct) =>
        Json(await _servizio.CercaMetodiNostriAsync(filtro ?? "", ct));

    /// <summary>Laboratori esterni (dai nostri) con la frase da riportare in offerta per il subappalto.</summary>
    [HttpGet("api/preventivi/lab-esterni")]
    public async Task<IActionResult> LabEsterni(CancellationToken ct) =>
        Json((await _labEsterni.LaboratoriConFraseAsync(ct)).Select(l => new { l.Id, l.Nome, l.Frase, l.Attivo, NonUsabile = l.MotivoNonUsabile }));   // 10/12/2026

    /// <summary>Voci accessorie da listino (giudizio conformità, conservazione, ecc.).</summary>
    [HttpGet("api/preventivi/accessori")]
    public async Task<IActionResult> Accessori(CancellationToken ct) =>
        Json(await _ctx.ListinoAccessori.AsNoTracking()
            .Where(v => v.Attivo)
            .OrderBy(v => v.Descrizione)
            .Select(v => new { v.IdVoceAccessorio, v.Codice, v.Descrizione, v.Prezzo, v.UnitaMisura })
            .ToListAsync(ct));

    /// <summary>Condizioni di pagamento predefinite (Amministrazione → Voci preventivi), per la
    /// selezione nel campo "Condizioni di pagamento" dell'offerta (poi restano modificabili).</summary>
    [HttpGet("api/preventivi/metodi-pagamento")]
    public async Task<IActionResult> MetodiPagamento(CancellationToken ct) =>
        Json(await _ctx.MetodiPagamento.AsNoTracking()
            .Where(v => v.Attivo)
            .OrderBy(v => v.Ordine).ThenBy(v => v.Descrizione)
            .Select(v => new { v.IdMetodoPagamento, v.Descrizione })
            .ToListAsync(ct));

    /// <summary>Impostazioni predefinite del modulo (revisione Condizioni Generali corrente).</summary>
    [HttpGet("api/preventivi/impostazioni")]
    public async Task<IActionResult> Impostazioni(CancellationToken ct) =>
        Json(new { RevisioneCondizioni = await RevisioneCorrenteAsync(ct) });

    /// <summary>Compone una riga da un controllo esistente (prezzo base a cascata + snapshot metodi).</summary>
    [HttpPost("api/preventivi/riga-controllo")]
    public async Task<IActionResult> RigaControllo([FromBody] RichiestaRigaControllo req, CancellationToken ct)
    {
        if (req.IdControllo <= 0) return BadRequest(new { messaggio = "Controllo non valido." });
        var riga = await _servizio.ComponiRigaControlloAsync(
            req.IdControllo, req.NomeControllo, req.IdClienteArcLab, req.ScontoPercentuale, ct, req.IdInsediamentoArcLab);
        return Json(ProiettaRiga(riga));
    }

    /// <summary>05/11/2026: insediamenti del cliente, per scegliere la sede di una riga (prezzi di commessa per sede).</summary>
    [HttpGet("api/preventivi/clienti/{id:int}/insediamenti")]
    public async Task<IActionResult> InsediamentiCliente(int id, CancellationToken ct) =>
        Json((await _anagrafiche.InsediamentiAsync(id, ct)).Select(i => new { i.Id, i.Nome }));

    /// <summary>05/11/2026: prezzo base di un controllo per cliente e (facoltativo) insediamento, quando si cambia la sede della riga.</summary>
    [HttpPost("api/preventivi/prezzo-riga")]
    public async Task<IActionResult> PrezzoRiga([FromBody] RichiestaRigaControllo req, CancellationToken ct)
    {
        if (req.IdControllo <= 0) return BadRequest(new { messaggio = "Controllo non valido." });
        var riga = await _servizio.ComponiRigaControlloAsync(req.IdControllo, null, req.IdClienteArcLab, 0m, ct, req.IdInsediamentoArcLab);
        return Json(new { riga.PrezzoBase, OriginePrezzo = (int)riga.OriginePrezzo });
    }

    /// <summary>
    /// 26/10/2026 («Duplica»): prezzo base che oggi avrebbe ogni controllo esistente per il cliente indicato (prezzo di
    /// commessa o listino, come per una riga nuova). Il preventivo duplicato tiene i prezzi vecchi: questo serve solo a
    /// segnalare le righe con un prezzo diverso.
    /// </summary>
    [HttpPost("api/preventivi/prezzi-attuali")]
    public async Task<IActionResult> PrezziAttuali([FromBody] RichiestaPrezziAttuali req, CancellationToken ct)
    {
        // Chiave «idControllo» oppure «idControllo-idInsediamento» (05/11/2026: righe con l'insediamento indicato).
        var risultato = new Dictionary<string, decimal>();
        var richieste = (req.IdControlli ?? []).Where(i => i > 0).Select(i => (Id: i, Ins: (int?)null))
            .Concat((req.Righe ?? []).Where(r => r.IdControllo > 0).Select(r => (Id: r.IdControllo, Ins: r.IdInsediamentoArcLab)))
            .Distinct().Take(200);
        foreach (var (id, ins) in richieste)
        {
            try
            {
                var riga = await _servizio.ComponiRigaControlloAsync(id, null, req.IdClienteArcLab, 0m, ct, ins);
                risultato[ins is int i ? $"{id}-{i}" : id.ToString()] = riga.PrezzoBase;
            }
            catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException) { /* controllo non più in catalogo */ }
        }
        return Json(risultato);
    }

    // ═══════════════════════════════════════════════════════════════
    // Registro e dettaglio
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Registro preventivi. 21/10/2026: ricerca facoltativa.
    /// <paramref name="testo"/> = numero («2026/012», «12») oppure parte del nome del cliente
    /// (ragione sociale o «Nome cliente» dei clienti generici); <paramref name="dal"/>/<paramref name="al"/> =
    /// intervallo sulla data dell'offerta (o di creazione se manca), estremi compresi.
    /// </summary>
    [HttpGet("api/preventivi/elenco")]
    public async Task<IActionResult> Elenco([FromQuery] string? testo, [FromQuery] DateTime? dal, [FromQuery] DateTime? al,
        [FromQuery] bool daApprovare, CancellationToken ct)
    {
        var q = _ctx.Preventivi.AsNoTracking().Where(p => p.Attivo && p.DataCancellazione == null);
        var filtrato = false;
        // 04/12/2026: solo i preventivi con richiesta di approvazione dei prezzi sotto il minimo in attesa.
        if (daApprovare) { filtrato = true; q = q.Where(p => p.Stato == StatoPreventivo.DaApprovare); }

        var t = (testo ?? "").Trim();
        if (t.Length > 0)
        {
            filtrato = true;
            var mNum = System.Text.RegularExpressions.Regex.Match(t, @"^(\d{4})\s*/\s*(\d+)$");
            if (mNum.Success)
            {
                int anno = int.Parse(mNum.Groups[1].Value), num = int.Parse(mNum.Groups[2].Value);
                q = q.Where(p => p.Anno == anno && p.Numero == num);
            }
            else if (int.TryParse(t, out var n))
                q = q.Where(p => p.Numero == n
                    || (p.ClienteRagioneSociale != null && p.ClienteRagioneSociale.Contains(t))
                    || (p.ClienteNome != null && p.ClienteNome.Contains(t)));
            else
                q = q.Where(p => (p.ClienteRagioneSociale != null && p.ClienteRagioneSociale.Contains(t))
                    || (p.ClienteNome != null && p.ClienteNome.Contains(t)));
        }
        if (dal is DateTime d1)
        {
            filtrato = true; var da = d1.Date;
            q = q.Where(p => (p.DataOfferta ?? p.DataCreazione) >= da);
        }
        if (al is DateTime d2)
        {
            filtrato = true; var fino = d2.Date.AddDays(1);
            q = q.Where(p => (p.DataOfferta ?? p.DataCreazione) < fino);
        }

        var righe = await q
            .OrderByDescending(p => p.DataCreazione).Take(filtrato ? 1000 : 300)
            .Select(p => new
            {
                p.IdPreventivo, p.Numero, p.Anno, Stato = p.Stato.ToString(),
                p.ClienteRagioneSociale, p.ClienteNome, p.Oggetto, p.DataOfferta,
                p.TotaleImponibile, p.RichiedeApprovazione,
                NumeroRighe = p.Righe.Count, p.IdUtenteCreatore
            }).ToListAsync(ct);

        // 29/10/2026: redattore = chi ha creato il preventivo (IdUtenteCreatore).
        var idRedattori = righe.Where(r => r.IdUtenteCreatore != null).Select(r => r.IdUtenteCreatore!.Value).Distinct().ToList();
        var redattori = await _ctx.Utenti.AsNoTracking().Where(u => idRedattori.Contains(u.IdUtente))
            .ToDictionaryAsync(u => u.IdUtente, u => u.NomeCompleto, ct);

        // "Chi ha fatto l'ultima modifica": letto dall'audit trail già esistente, nessuna colonna nuova.
        var ultime = await _audit.UltimeOperazioniAsync("Preventivo", righe.Select(r => r.IdPreventivo.ToString()), ct);

        return Json(righe.Select(r =>
        {
            ultime.TryGetValue(r.IdPreventivo.ToString(), out var u);
            return new
            {
                r.IdPreventivo, r.Numero, r.Anno, r.Stato,
                r.ClienteRagioneSociale, r.ClienteNome, r.Oggetto, r.DataOfferta,
                r.TotaleImponibile, r.RichiedeApprovazione, r.NumeroRighe,
                Redattore = r.IdUtenteCreatore is int ir ? redattori.GetValueOrDefault(ir) : null,
                UltimaModificaDi = u?.EmailUtente,
                UltimaModificaIl = u?.DataOra
            };
        }));
    }

    /// <summary>
    /// 10/12/2026: avvisi per l'operatore sui laboratori esterni del preventivo salvato: nomi di laboratorio nei titoli
    /// e nei metodi (nell'offerta vengono tolti in automatico) e laboratori non usabili (il preventivo non si invia).
    /// </summary>
    [HttpGet("api/preventivi/{id:int}/avvisi-laboratori")]
    public async Task<IActionResult> AvvisiLaboratori(int id, [FromServices] IFonteLaboratoriPerCliente laboratori, CancellationToken ct)
    {
        var p = await _ctx.Preventivi.AsNoTracking().Include(x => x.Righe).ThenInclude(r => r.Metodi)
            .FirstOrDefaultAsync(x => x.IdPreventivo == id, ct);
        if (p is null) return NotFound();
        var lab = await laboratori.CaricaAsync(ct);
        var avvisi = new List<string>();
        foreach (var r in p.Righe.OrderBy(x => x.Progressivo))
        {
            var testi = new[] { r.Descrizione, r.Note }
                .Concat(r.Metodi.SelectMany(m => new[] { m.Denominazione, m.Descrizione, m.DenominazioneRiga, m.RiferimentoNormativo }));
            var trovati = testi.SelectMany(lab.Trovati).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (trovati.Count > 0)
                avvisi.Add($"Riga {r.Progressivo} «{r.Descrizione}»: contiene il nome di un laboratorio esterno ({string.Join(", ", trovati)}). " +
                           "Nell'offerta per il cliente viene tolto in automatico; se puoi, correggi il testo.");
        }
        if (lab.Pulisci(p.Note) != p.Note)
            avvisi.Add("Le note del preventivo contengono il nome di un laboratorio esterno: nell'offerta viene tolto.");
        foreach (var n in LaboratoriNeiDocumenti.NonUsabili(lab, p.Righe.SelectMany(r => r.Metodi).Select(m => (m.IdLabEsternoArcLab, m.LabEsterno))))
            avvisi.Add($"{n.Nome}: {n.Motivo}. Il preventivo non si può inviare finché non cambi laboratorio o lo sistemi in ArcLab.");
        return Json(avvisi);
    }

    [HttpGet("api/preventivi/{id:int}")]
    public async Task<IActionResult> Dettaglio(int id, CancellationToken ct)
    {
        var p = await _ctx.Preventivi.AsNoTracking()
            .Include(x => x.Righe).ThenInclude(r => r.Metodi)
            .FirstOrDefaultAsync(x => x.IdPreventivo == id, ct);
        if (p is null) return NotFound();
        var origine = p.IdPreventivoOrigine is int io
            ? await _ctx.Preventivi.AsNoTracking().Where(x => x.IdPreventivo == io).Select(x => new { x.Anno, x.Numero }).FirstOrDefaultAsync(ct)
            : null;

        return Json(new
        {
            p.IdPreventivo, p.Numero, p.Anno, Stato = (int)p.Stato, StatoTesto = p.Stato.ToString(),
            p.IdPreventivoOrigine,
            NumeroOrigine = origine?.Numero is int no ? $"{origine.Anno}/{no:000}" : null,
            p.IdClienteArcLab, p.ClienteRagioneSociale, p.ClientePartitaIva, p.ClienteIndirizzo,
            p.ClienteCap, p.ClienteCitta, p.ClienteProvincia, p.ClienteEmail, p.ClienteTelefono, p.ClienteNome,
            p.Oggetto, p.DataOfferta, p.ValiditaGiorni, RinnovoTacito = !p.SenzaRinnovoTacito, p.GiaPagato, p.CondizioniPagamento, p.RevisioneCondizioni,
            p.TotaleImponibile, p.AliquotaIva, p.RichiedeApprovazione, Approvato = ApprovazionePrezziMinimi.Approvato(p), p.Note, p.RiepilogoPromozionale, p.MostraInsediamenti,
            Righe = p.Righe.OrderBy(r => r.Progressivo).Select(ProiettaRiga)
        });
    }

    // ═══════════════════════════════════════════════════════════════
    // Salvataggio / approvazione / eliminazione
    // ═══════════════════════════════════════════════════════════════

    [HttpPost("api/preventivi/salva")]
    public async Task<IActionResult> Salva([FromBody] RichiestaSalvaPreventivo req, [FromServices] IFonteLaboratoriPerCliente laboratori, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.ClienteRagioneSociale))
            return BadRequest(new { messaggio = "Indicare il cliente (ragione sociale)." });
        var righe = req.Righe ?? new();
        if (righe.Count == 0)
            return BadRequest(new { messaggio = "Aggiungi almeno una riga al preventivo." });

        // 09/12/2026: righe «proposta controllo» (definizione-proposta-controlli-preventivi.md §3).
        var idProposte = righe.Where(r => r.Tipo == (int)TipoRigaPreventivo.PropostaControllo)
            .Select(r => (r.IdPropostaControllo, r.DataVersioneProposta)).ToList();
        if (idProposte.Any(i => i.IdPropostaControllo is not > 0))
            return BadRequest(new { messaggio = "Una riga «proposta controllo» non indica la proposta: toglila e aggiungila di nuovo." });
        if (req.Stato is int sr && (StatoPreventivo)sr is StatoPreventivo.Inviato or StatoPreventivo.Accettato)
        {
            var nonApprovate = await ProposteNeiPreventivi.NonApprovateAsync(_ctx, idProposte, ct);
            if (nonApprovate.Count > 0)
                return BadRequest(new { messaggio = "Il preventivo contiene controlli proposti non ancora approvati: " + string.Join(", ", nonApprovate) +
                    ". Salvalo senza segnarlo inviato o accettato: si potrà inviare quando la proposta sarà approvata in Proposta controlli." });
        }

        // 10/12/2026: regola Attivo + Frase sui laboratori esterni. Un laboratorio già nel preventivo salvato resta
        // (il preventivo si modifica), ma il preventivo non si segna inviato/accettato; uno scelto adesso è rifiutato.
        var labPerCliente = await laboratori.CaricaAsync(ct);
        var labRichiesti = righe.SelectMany(r => r.Metodi ?? new()).Select(m => m.IdLabEsternoArcLab).ToList();
        var labPrima = req.IdPreventivo is int idPrima and > 0
            ? await _ctx.RighePreventivo.Where(r => r.IdPreventivo == idPrima).SelectMany(r => r.Metodi).Select(m => m.IdLabEsternoArcLab).ToListAsync(ct)
            : new List<int?>();
        var labNuoviNonUsabili = LaboratoriNeiDocumenti.NuoviNonUsabili(labPerCliente, labRichiesti, labPrima);
        if (labNuoviNonUsabili.Count > 0)
            return BadRequest(new { messaggio = LaboratoriNeiDocumenti.MessaggioScelta(labNuoviNonUsabili) });
        if (req.Stato is int sl && (StatoPreventivo)sl is StatoPreventivo.Inviato or StatoPreventivo.Accettato)
        {
            var labNonUsabili = LaboratoriNeiDocumenti.NonUsabili(labPerCliente, righe.SelectMany(r => r.Metodi ?? new()).Select(m => (m.IdLabEsternoArcLab, m.LabEsterno)));
            if (labNonUsabili.Count > 0)
                return BadRequest(new { messaggio = LaboratoriNeiDocumenti.Messaggio("Il preventivo", labNonUsabili) + " Salvalo senza segnarlo inviato o accettato." });
        }

        var ora = DateTime.UtcNow;
        Preventivo p;
        var statoPrima = StatoPreventivo.Bozza;
        if (req.IdPreventivo is int id and > 0)
        {
            p = await _ctx.Preventivi.Include(x => x.Righe).ThenInclude(r => r.Metodi)
                    .FirstOrDefaultAsync(x => x.IdPreventivo == id, ct)
                ?? throw new InvalidOperationException("Preventivo non trovato.");
            if (p.Stato is StatoPreventivo.Inviato or StatoPreventivo.Accettato)
                return BadRequest(new { messaggio = "Preventivo già inviato/accettato: non modificabile." });
            statoPrima = p.Stato;
            foreach (var r in p.Righe) _ctx.RigheMetodoPreventivo.RemoveRange(r.Metodi);
            _ctx.RighePreventivo.RemoveRange(p.Righe);
            p.Righe.Clear();
            p.DataUltimaModifica = ora;
        }
        else
        {
            p = new Preventivo { DataCreazione = ora, DataUltimaModifica = ora, Stato = StatoPreventivo.Bozza,
                IdPreventivoOrigine = req.IdPreventivoOrigine is > 0 ? req.IdPreventivoOrigine : null };
            _ctx.Preventivi.Add(p);
        }

        // Testata
        p.IdClienteArcLab = req.IdClienteArcLab;
        p.ClienteRagioneSociale = req.ClienteRagioneSociale!.Trim();
        p.ClientePartitaIva = Pulisci(req.ClientePartitaIva);
        p.ClienteIndirizzo = Pulisci(req.ClienteIndirizzo);
        p.ClienteCap = Pulisci(req.ClienteCap);
        p.ClienteCitta = Pulisci(req.ClienteCitta);
        p.ClienteProvincia = Pulisci(req.ClienteProvincia);
        p.ClienteEmail = Pulisci(req.ClienteEmail);
        p.ClienteTelefono = Pulisci(req.ClienteTelefono);
        p.SenzaRinnovoTacito = req.RinnovoTacito == false;
        // «Già pagato» e «Nome cliente» hanno senso solo per il cliente generico («Spett.le cliente»).
        var generico = System.Text.RegularExpressions.Regex.IsMatch(p.ClienteRagioneSociale ?? "", @"^\s*spett",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        p.GiaPagato = req.GiaPagato && generico;
        p.ClienteNome = generico ? Pulisci(req.ClienteNome) : null;
        p.Oggetto = Pulisci(req.Oggetto);
        p.DataOfferta = req.DataOfferta?.Date ?? p.DataOfferta ?? DateTime.Today;
        p.ValiditaGiorni = req.ValiditaGiorni is int v && v > 0 ? v : 365;
        p.CondizioniPagamento = Pulisci(req.CondizioniPagamento);
        p.RevisioneCondizioni = string.IsNullOrWhiteSpace(req.RevisioneCondizioni)
            ? await RevisioneCorrenteAsync(ct) : req.RevisioneCondizioni!.Trim();
        p.AliquotaIva = req.AliquotaIva is decimal iva && iva >= 0 ? iva : 22m;
        p.Note = Pulisci(req.Note);
        p.RiepilogoPromozionale = req.RiepilogoPromozionale;
        p.MostraInsediamenti = req.MostraInsediamenti;
        p.IdUtenteCreatore ??= _utente.IdUtente;

        // La revisione predefinita si imposta in Amministrazione → Impostazioni documenti.
        // Qui resta solo la revisione della singola offerta (snapshot), eventualmente sovrascritta.

        // Righe (+ metodi)
        var prog = 1;
        foreach (var rd in righe)
        {
            var riga = new RigaPreventivo
            {
                Progressivo = rd.Progressivo > 0 ? rd.Progressivo : prog++,
                Tipo = (TipoRigaPreventivo)rd.Tipo,
                IdControlloArcLab = rd.IdControlloArcLab,
                IdPropostaControllo = rd.IdPropostaControllo,
                DataVersioneProposta = rd.Tipo == (int)TipoRigaPreventivo.PropostaControllo ? rd.DataVersioneProposta : null,   // 09/12/2026
                IdVoceAccessorio = rd.IdVoceAccessorio,
                Descrizione = rd.Descrizione,
                IdControlliOrigine = rd.IdControlliOrigine,
                RifLocale = rd.RifLocale,
                IdInsediamentoArcLab = rd.IdInsediamentoArcLab,
                Insediamento = rd.IdInsediamentoArcLab is null ? null : Pulisci(rd.Insediamento),
                OriginePrezzo = (OriginePrezzoPreventivo)rd.OriginePrezzo,
                PrezzoBase = rd.PrezzoBase,
                ScontoPercentuale = rd.ScontoPercentuale,
                Quantita = rd.Quantita < 1 ? 1 : rd.Quantita,
                Note = rd.Note
            };
            var progM = 1;
            foreach (var md in rd.Metodi ?? new())
                riga.Metodi.Add(new RigaMetodoPreventivo
                {
                    Progressivo = md.Progressivo > 0 ? md.Progressivo : progM++,
                    IdMetodoArcLab = md.IdMetodoArcLab,
                    Libero = md.IdMetodoArcLab is null,
                    Descrizione = md.Descrizione,
                    DenominazioneRiga = md.DenominazioneRiga,
                    // Per i metodi da catalogo ArcLab arriva già valorizzata (DettagliMetodo, via
                    // riga-controllo). Per i metodi a campo libero (subappalto inserito a mano) non
                    // esiste un DettagliMetodo ArcLab: si usa la Denominazione riga così come compilata
                    // nel modulo, per non lasciare la colonna vuota in offerta.
                    Denominazione = md.Denominazione ?? md.DenominazioneRiga,
                    RiferimentoNormativo = md.RiferimentoNormativo,
                    UnitaMisura = md.UnitaMisura,
                    CostoMetodoEuro = md.CostoMetodoEuro,
                    // 09/12/2026: il «controllo in subappalto (campo libero)» non porta mai l'accreditamento MARE.A, nemmeno
                    // se il metodo scelto dal catalogo è accreditato da noi e il laboratorio è stato tolto: in offerta
                    // conta solo il laboratorio esterno (decisione di Mirko, definizione-proposta-controlli-preventivi.md §1).
                    Accreditato = rd.Tipo != (int)TipoRigaPreventivo.ControlloLibero && md.Accreditato,
                    CifreSignificative = md.CifreSignificative,
                    MaxDecimali = md.MaxDecimali,
                    IdLabEsternoArcLab = md.IdLabEsternoArcLab,
                    LabEsterno = md.LabEsterno,
                    LabEsternoFrase = md.LabEsternoFrase
                });
            p.Righe.Add(riga);
        }

        // Prezzi finali, totale e flag approvazione (calcolo server-side, non ci si fida del client).
        _servizio.Ricalcola(p);
        // 02/12/2026: l'approvazione serve solo se una riga ha il prezzo unitario finale sotto il minimo
        // (commesse attive, altrimenti listino); lo sconto da solo non la chiede più.
        await Approvazioni.AggiornaAsync(p, ct);
        var approvato = ApprovazionePrezziMinimi.Approvato(p);

        // Stato richiesto (senza mai superare l'approvazione se serve e non è stata concessa).
        if (req.Stato is int s && Enum.IsDefined(typeof(StatoPreventivo), s))
        {
            var richiesto = (StatoPreventivo)s;
            if (!approvato && richiesto is StatoPreventivo.Approvato or StatoPreventivo.Inviato or StatoPreventivo.Accettato)
                richiesto = StatoPreventivo.DaApprovare;
            if (!p.RichiedeApprovazione && richiesto is StatoPreventivo.DaApprovare)
                richiesto = StatoPreventivo.Bozza;
            // Un preventivo approvato resta approvato a ogni salvataggio, finché le righe sotto il minimo non cambiano.
            if (approvato && p.RichiedeApprovazione && statoPrima == StatoPreventivo.Approvato && richiesto is StatoPreventivo.Bozza)
                richiesto = StatoPreventivo.Approvato;
            p.Stato = richiesto;
        }
        if (p.Stato == StatoPreventivo.Approvato && !approvato)
            p.Stato = StatoPreventivo.Bozza;   // cambiato dopo l'approvazione: va richiesta di nuovo

        // Numerazione progressiva per anno alla prima assegnazione.
        if (p.Numero is null)
        {
            var anno = (p.DataOfferta ?? DateTime.Today).Year;
            var max = await _ctx.Preventivi.Where(x => x.Anno == anno).MaxAsync(x => (int?)x.Numero, ct) ?? 0;
            p.Anno = anno;
            p.Numero = max + 1;
        }

        await _ctx.SaveChangesAsync(ct);
        if (p.Stato == StatoPreventivo.DaApprovare && statoPrima != StatoPreventivo.DaApprovare)
            await Approvazioni.AvvisaApprovatoriAsync(p, _utente.NomeCompleto ?? "Un collega", ct);
        await _audit.RegistraAsync(
            AreaFunzionale.Preventivi, "preventivo.salvato", EsitoOperazione.Successo,
            tipoEntita: "Preventivo", idEntita: p.IdPreventivo.ToString(),
            dettaglio: new { p.Numero, p.Anno, p.ClienteRagioneSociale, Righe = p.Righe.Count, p.TotaleImponibile, Stato = p.Stato.ToString(), p.IdPreventivoOrigine }, ct: ct);

        return Json(new { p.IdPreventivo, p.Numero, p.Anno, Stato = (int)p.Stato, StatoTesto = p.Stato.ToString(), p.TotaleImponibile, p.RichiedeApprovazione,
            Approvato = approvato });
    }

    /// <summary>Genera l'offerta in Word (RTF) o PDF a partire dal preventivo salvato.</summary>
    [HttpGet("api/preventivi/{id:int}/offerta")]
    public async Task<IActionResult> Offerta(int id, [FromQuery] string? formato, [FromServices] IFonteLaboratoriPerCliente laboratori, CancellationToken ct)
    {
        var p = await _ctx.Preventivi.AsNoTracking()
            .Include(x => x.Righe).ThenInclude(r => r.Metodi)
            .FirstOrDefaultAsync(x => x.IdPreventivo == id, ct);
        if (p is null) return NotFound();
        // 02/12/2026: con prezzi sotto il minimo l'offerta si scarica solo dopo l'approvazione (chi approva la vede sempre).
        if (!ApprovazionePrezziMinimi.Approvato(p) && !_utente.HaPermesso(Permessi.PreventiviApprova))
            return Content("L'offerta ha prezzi sotto il minimo praticato: si può scaricare dopo l'approvazione di Mirko Maffei o Davide Bertozzi. " +
                "Salva il preventivo con «Richiedi approvazione».", "text/plain; charset=utf-8");

        // 09/12/2026: con controlli proposti non ancora approvati l'offerta esce solo come bozza, con l'avviso in evidenza.
        var nonApprovate = await ProposteNeiPreventivi.NonApprovateAsync(_ctx, ProposteNeiPreventivi.Di(p), ct);
        var avvisoBozza = nonApprovate.Count > 0 ? ProposteNeiPreventivi.AvvisoBozza(nonApprovate) : null;
        // 10/12/2026: con un laboratorio esterno non usabile (non attivo o senza Frase in ArcLab) l'offerta è solo una bozza.
        var labOfferta = await laboratori.CaricaAsync(ct);
        var labNonUsabiliOfferta = LaboratoriNeiDocumenti.NonUsabili(labOfferta, p.Righe.SelectMany(r => r.Metodi).Select(m => (m.IdLabEsternoArcLab, m.LabEsterno)));
        if (labNonUsabiliOfferta.Count > 0)
            avvisoBozza = (avvisoBozza is null ? "" : avvisoBozza + " ") +
                "BOZZA – NON VALIDA COME OFFERTA: un laboratorio esterno non si può usare in subappalto (cambia laboratorio o sistemalo in ArcLab).";

        var pdf = string.Equals(formato, "pdf", StringComparison.OrdinalIgnoreCase);
        byte[] contenuto;
        string estensione, mime;
        if (pdf)
        {
            var cartellaLoghi = Path.Combine(_ambiente.WebRootPath, CartellaImmaginiCartaIntestata);
            contenuto = _offerta.GeneraPdf(p, cartellaLoghi, labOfferta, avvisoBozza);
            estensione = "pdf";
            mime = "application/pdf";
        }
        else
        {
            var modello = Path.Combine(_ambiente.WebRootPath, ModelloCartaIntestata);
            if (!System.IO.File.Exists(modello))
                return NotFound(new { messaggio = "Modello di carta intestata non trovato: " + ModelloCartaIntestata });
            contenuto = _offerta.GeneraWord(p, modello, labOfferta, avvisoBozza);
            estensione = "docx";
            mime = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
        }
        await _audit.RegistraAsync(
            AreaFunzionale.Preventivi, "preventivo.offerta", EsitoOperazione.Successo,
            tipoEntita: "Preventivo", idEntita: id.ToString(),
            dettaglio: new { p.Numero, p.Anno, Formato = estensione, Bozza = avvisoBozza is not null }, ct: ct);
        return File(contenuto, mime, _offerta.NomeFile(p, estensione));
    }

    [HttpPost("api/preventivi/{id:int}/approva")]
    [RichiedePermesso(Permessi.PreventiviApprova)]
    public async Task<IActionResult> Approva(int id, CancellationToken ct)
    {
        var p = await _ctx.Preventivi.Include(x => x.Righe).FirstOrDefaultAsync(x => x.IdPreventivo == id, ct);
        if (p is null) return NotFound();
        p.Stato = StatoPreventivo.Approvato;
        p.ImprontaApprovazione = ApprovazionePrezziMinimi.Impronta(p);   // 02/12/2026: vale per queste righe e questi prezzi
        p.IdUtenteApprovatore = _utente.IdUtente;
        p.DataApprovazione = DateTime.UtcNow;
        p.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(
            AreaFunzionale.Preventivi, "preventivo.approvato", EsitoOperazione.Successo,
            tipoEntita: "Preventivo", idEntita: id.ToString(),
            dettaglio: new { p.Numero, p.Anno }, ct: ct);
        return Json(new { Stato = (int)p.Stato, StatoTesto = p.Stato.ToString(), Approvato = true });
    }

    [HttpPost("api/preventivi/{id:int}/elimina")]
    public async Task<IActionResult> Elimina(int id, CancellationToken ct)
    {
        var p = await _ctx.Preventivi.FirstOrDefaultAsync(x => x.IdPreventivo == id, ct);
        if (p is null) return NotFound();
        if (p.Stato is StatoPreventivo.Inviato or StatoPreventivo.Accettato)
            return BadRequest(new { messaggio = "Preventivo già inviato/accettato: non eliminabile." });
        p.Attivo = false; p.DataCancellazione = DateTime.UtcNow; p.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(
            AreaFunzionale.Preventivi, "preventivo.eliminato", EsitoOperazione.Successo,
            tipoEntita: "Preventivo", idEntita: id.ToString(),
            dettaglio: new { p.Numero, p.Anno }, ct: ct);
        return Ok();
    }

    // ── Helpers ──
    private static string? Pulisci(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static object ProiettaRiga(RigaPreventivo r) => new
    {
        r.Progressivo, Tipo = (int)r.Tipo,
        r.IdControlloArcLab, r.IdPropostaControllo, r.DataVersioneProposta, r.IdVoceAccessorio,
        r.Descrizione, r.IdControlliOrigine, r.RifLocale, r.IdInsediamentoArcLab, r.Insediamento, OriginePrezzo = (int)r.OriginePrezzo,
        r.PrezzoBase, r.ScontoPercentuale, r.Quantita, r.PrezzoFinale, r.Note,
        Metodi = r.Metodi.OrderBy(m => m.Progressivo).Select(m => new
        {
            m.Progressivo, m.IdMetodoArcLab, m.Libero, m.Descrizione, m.DenominazioneRiga, m.Denominazione,
            m.RiferimentoNormativo, m.UnitaMisura, m.CostoMetodoEuro, m.Accreditato,
            m.CifreSignificative, m.MaxDecimali, m.IdLabEsternoArcLab, m.LabEsterno, m.LabEsternoFrase
        })
    };
}

// ═══════════════════════════════════════════════════════════════
// DTO
// ═══════════════════════════════════════════════════════════════

/// <summary>09/12/2026: riga «proposta controllo».</summary>
public record RichiestaRigaProposta
{
    public int IdPropostaControllo { get; init; }
    public decimal ScontoPercentuale { get; init; }
}

public record RichiestaRigaControllo
{
    public int IdControllo { get; init; }
    public string? NomeControllo { get; init; }
    public int? IdClienteArcLab { get; init; }
    public decimal ScontoPercentuale { get; init; }
    /// <summary>05/11/2026: insediamento della riga (facoltativo).</summary>
    public int? IdInsediamentoArcLab { get; init; }
}

public record RichiestaPrezziAttuali
{
    public int? IdClienteArcLab { get; init; }
    public List<int>? IdControlli { get; init; }
    /// <summary>05/11/2026: righe con insediamento (controllo + insediamento).</summary>
    public List<RichiestaRigaControllo>? Righe { get; init; }
}

public record RichiestaSalvaPreventivo
{
    public int? IdPreventivo { get; init; }
    public int? Stato { get; init; }

    public int? IdClienteArcLab { get; init; }
    public string? ClienteRagioneSociale { get; init; }
    public string? ClientePartitaIva { get; init; }
    public string? ClienteIndirizzo { get; init; }
    public string? ClienteCap { get; init; }
    public string? ClienteCitta { get; init; }
    public string? ClienteProvincia { get; init; }
    public string? ClienteEmail { get; init; }
    public string? ClienteTelefono { get; init; }
    /// <summary>21/10/2026: nome del cliente per «Spett.le cliente».</summary>
    public string? ClienteNome { get; init; }

    public string? Oggetto { get; init; }
    /// <summary>21/10/2026: rinnovo tacito ogni 12 mesi (null = sì, come prima).</summary>
    public bool? RinnovoTacito { get; init; }
    /// <summary>21/10/2026: «Spett.le cliente» che ha già pagato.</summary>
    public bool GiaPagato { get; init; }
    public DateTime? DataOfferta { get; init; }
    public int? ValiditaGiorni { get; init; }
    public string? CondizioniPagamento { get; init; }
    public string? RevisioneCondizioni { get; init; }
    public decimal? AliquotaIva { get; init; }
    public string? Note { get; init; }
    /// <summary>26/10/2026: preventivo di partenza, se è una copia («Duplica»).</summary>
    public int? IdPreventivoOrigine { get; init; }
    public bool RiepilogoPromozionale { get; init; }
    public bool MostraInsediamenti { get; init; }

    public List<RigaPreventivoDto>? Righe { get; init; }
}

public record RigaPreventivoDto
{
    public int Progressivo { get; init; }
    public int Tipo { get; init; }
    public int? IdControlloArcLab { get; init; }
    public int? IdPropostaControllo { get; init; }
    /// <summary>09/12/2026: versione della proposta copiata nella riga (Tipo = PropostaControllo).</summary>
    public DateTime? DataVersioneProposta { get; init; }
    public int? IdVoceAccessorio { get; init; }
    public string? Descrizione { get; init; }
    /// <summary>Solo per Tipo = GruppoControlli: Id ArcLab (o RifLocale) dei controlli raggruppati, separati da "-".</summary>
    public string? IdControlliOrigine { get; init; }
    /// <summary>Solo per Tipo = ControlloLibero: riferimento locale (es. "L00001") assegnato alla creazione.</summary>
    public string? RifLocale { get; init; }
    /// <summary>05/11/2026: insediamento della riga (facoltativo).</summary>
    public int? IdInsediamentoArcLab { get; init; }
    public string? Insediamento { get; init; }
    public int OriginePrezzo { get; init; }
    public decimal PrezzoBase { get; init; }
    public decimal ScontoPercentuale { get; init; }
    public int Quantita { get; init; }
    public string? Note { get; init; }
    public List<RigaMetodoPreventivoDto>? Metodi { get; init; }
}

public record RigaMetodoPreventivoDto
{
    public int Progressivo { get; init; }
    public int? IdMetodoArcLab { get; init; }
    public string? Descrizione { get; init; }
    public string? DenominazioneRiga { get; init; }
    /// <summary>Denominazione ufficiale del metodo (Metodo.DettagliMetodo), come nei Rapporti di Prova.</summary>
    public string? Denominazione { get; init; }
    public string? RiferimentoNormativo { get; init; }
    public string? UnitaMisura { get; init; }
    public decimal? CostoMetodoEuro { get; init; }
    public bool Accreditato { get; init; }
    public int? CifreSignificative { get; init; }
    public int? MaxDecimali { get; init; }
    public int? IdLabEsternoArcLab { get; init; }
    public string? LabEsterno { get; init; }
    public string? LabEsternoFrase { get; init; }
}
