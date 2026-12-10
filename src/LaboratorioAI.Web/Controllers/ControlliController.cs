using System.Net;
using System.Text;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Offerte;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.IA;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Proposta di nuovi controlli (consulenti/clienti). Scrive in tabelle di staging
/// (schema «controlli»), MAI su ArcLab. All'approvazione invia un'email con tutti i dati
/// utili per l'inserimento manuale del controllo in ArcLab (nessun import automatico).
/// </summary>
[RichiedePermesso(Permessi.ControlliProponi)]
public class ControlliController : Controller
{
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IRepositoryControlli _catalogo;
    private readonly IClientAnthropic _ia;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;
    private readonly IServizioEmail _email;
    private readonly IConfiguration _config;
    private readonly ILogger<ControlliController> _log;
    private readonly IRepositoryMetodi _metodi;
    private readonly IRepositoryLaboratoriEsterni _labEsterni;

    public ControlliController(
        ContestoLaboratorioAI ctx, IRepositoryControlli catalogo,
        IClientAnthropic ia, IContestoUtente utente, IServizioAudit audit,
        IServizioEmail email, IConfiguration config, ILogger<ControlliController> log,
        IRepositoryMetodi metodi, IRepositoryLaboratoriEsterni labEsterni)
    {
        _ctx = ctx; _catalogo = catalogo; _ia = ia; _utente = utente; _audit = audit;
        _email = email; _config = config; _log = log; _metodi = metodi; _labEsterni = labEsterni;
    }

    public IActionResult Index()
    {
        ViewData["Titolo"] = "Proposta controlli";
        return View();
    }

    // ── Catalogo metodi (ArcLab, sola lettura) ──
    [HttpGet("api/controlli/metodi")]
    public async Task<IActionResult> Metodi([FromQuery] string? filtro, CancellationToken ct) =>
        Json(await _catalogo.MetodiCatalogoAsync(filtro, ct));

    /// <summary>Controlli attivi, per la modifica di un controllo esistente (ricerca per nome o codice).</summary>
    [HttpGet("api/controlli/attivi")]
    public async Task<IActionResult> Attivi(CancellationToken ct) => Json(await _catalogo.ControlliAttiviAsync(ct));

    /// <summary>Righe metodo correnti di un controllo esistente (precarica la modifica).</summary>
    [HttpGet("api/controlli/righe-esistente")]
    public async Task<IActionResult> RigheEsistente([FromQuery] int idControllo, CancellationToken ct) =>
        Json(await _catalogo.RigheDiControlloAsync(idControllo, ct));

    /// <summary>Controlli ArcLab esistenti con lo stesso insieme di metodi (possibili duplicati).</summary>
    [HttpPost("api/controlli/duplicati")]
    public async Task<IActionResult> Duplicati([FromBody] ElencoMetodiDto req, CancellationToken ct)
    {
        var ids = (req.IdMetodi ?? new()).Where(i => i > 0).Distinct().ToList();
        var trovati = await _catalogo.ControlliConStessiMetodiAsync(ids, req.EscludiIdControllo, ct);
        return Json(trovati.Select(t => new { t.IdControllo, t.Controllo }));
    }

    /// <summary>
    /// 09/12/2026: controlli ArcLab che contengono già TUTTI i metodi scelti, eventualmente più altri (stessa ricerca di
    /// Metodi e controlli, logica «tutti»). Con il solo permesso controlli.proponi (definizione-proposta-controlli-preventivi.md §1).
    /// </summary>
    [HttpPost("api/controlli/contenuti-in")]
    public async Task<IActionResult> ContenutiIn([FromBody] ElencoMetodiDto req, CancellationToken ct)
    {
        var ids = (req.IdMetodi ?? new()).Where(i => i > 0).Distinct().ToList();
        if (ids.Count == 0) return Json(Array.Empty<object>());
        var trovati = await _metodi.ControlliPerMetodiAsync(ids, Core.Modelli.LogicaRicercaControlli.Tutti, ct);
        return Json(trovati.Where(c => c.Attivo && c.IdControllo != req.EscludiIdControllo)
            .OrderBy(c => c.NumeroMetodi).ThenBy(c => c.Controllo).Take(30)
            .Select(c => new { c.IdControllo, c.Controllo, c.NumeroMetodi, Uguale = c.NumeroMetodi == ids.Count }));
    }

    // ── 09/12/2026: metodi nuovi, non ancora in ArcLab (definizione-proposta-controlli-preventivi.md §2) ──

    /// <summary>Laboratori esterni di ArcLab, con lo stato ACCREDIA e l'elenco prove se il laboratorio è monitorato.</summary>
    [HttpGet("api/controlli/laboratori")]
    public async Task<IActionResult> Laboratori(CancellationToken ct)
    {
        var labs = await _labEsterni.LaboratoriConFraseAsync(ct);
        var elenchi = await AccrediaPerProposte.ElenchiAsync(_ctx, labs.Select(l => l.Id), ct);
        return Json(labs.GroupBy(l => l.Id).Select(g => g.First()).Select(l =>
        {
            elenchi.TryGetValue(l.Id, out var e);
            return new
            {
                l.Id, l.Nome, Monitorato = e is not null, Sospeso = e?.Sospeso ?? false,
                l.Attivo, NonUsabile = l.MotivoNonUsabile,   // 10/12/2026: regola Attivo + Frase
                Elenco = e?.Righe is not null, e?.NumeroRevisione
            };
        }));
    }

    /// <summary>
    /// Righe dell'elenco prove ACCREDIA del laboratorio che somigliano a norma e parametro del metodo nuovo: chi propone
    /// sceglie la riga giusta e solo così il metodo risulta «accreditato presso il laboratorio» (decisione 4).
    /// </summary>
    [HttpGet("api/controlli/accredia")]
    public async Task<IActionResult> RigheAccredia([FromQuery] int lab, [FromQuery] string? norma, [FromQuery] string? parametro, CancellationToken ct)
    {
        var elenchi = await AccrediaPerProposte.ElenchiAsync(_ctx, [lab], ct);
        if (!elenchi.TryGetValue(lab, out var e))
            return Json(new { monitorato = false, messaggio = "Il laboratorio non è monitorato in Qualità › Laboratori esterni: il metodo resta «non accreditato»." });
        if (e.Righe is null)
            return Json(new { monitorato = true, messaggio = "Per questo laboratorio non c'è un elenco prove ACCREDIA confermato: il metodo resta «non accreditato»." });
        return Json(new
        {
            monitorato = true, e.IdRevisione, e.NumeroRevisione, e.DataEmissione, e.Sospeso,
            Sospese = AccrediaPerProposte.SospeseConNorma(e, norma).Select(x => new { x.Matrice, x.Prova, x.Norma }),
            Righe = Core.Accreditamenti.MotoreRigheAccredia.Cerca(norma, parametro, e.Righe, 20).Select(x => new { x.Riga, Punteggio = Math.Round(x.Punteggio, 2) })
        });
    }

    /// <summary>Proposta di nome "intelligente" per il controllo, in base ai parametri scelti (AI).</summary>
    [HttpPost("api/controlli/proponi-nome")]
    public async Task<IActionResult> ProponiNome([FromBody] ElencoParametriDto req, CancellationToken ct)
    {
        var parametri = (req.Parametri ?? new()).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        if (parametri.Count == 0) return BadRequest(new { messaggio = "Aggiungi prima qualche metodo." });

        var sigle = await _catalogo.SigleDisponibiliAsync(ct);
        var vocabolario = sigle.Count > 0
            ? "\n\nVocabolario di sigle di laboratorio da preferire quando pertinenti: " + string.Join(", ", sigle.Distinct()) + "."
            : "";

        var prompt =
            "Sei un esperto di laboratorio di analisi. Proponi UN solo nome breve, chiaro e professionale " +
            "(massimo 8 parole, in italiano) per un pacchetto di analisi (\"controllo\"). Il nome deve far capire " +
            "quali parametri contiene, usando SIGLE brevi: usa la sigla indicata tra parentesi quadre quando è " +
            "presente accanto al parametro; per gli altri usa sigle o simboli standard di laboratorio (es. Pb, Cd, " +
            "Hg, As, pH, EC per Escherichia coli). Parametri/metodi del controllo:\n- " +
            string.Join("\n- ", parametri) + vocabolario +
            "\n\nRispondi esclusivamente con il nome proposto, senza virgolette e senza spiegazioni.";
        try
        {
            var r = await _ia.InterrogaAsync(prompt, ct);
            var nome = (r.Testo ?? "").Trim().Trim('"').Split('\n')[0].Trim();
            return Json(new { nome });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { messaggio = "Suggerimento non disponibile: " + ex.Message });
        }
    }

    // ── Registro e dettaglio ──
    [HttpGet("api/controlli/elenco")]
    public async Task<IActionResult> Elenco(CancellationToken ct)
    {
        var lista = await _ctx.ProposteControllo.AsNoTracking()
            .Where(p => p.Attivo && p.DataCancellazione == null)
            .OrderByDescending(p => p.DataCreazione).Take(300)
            .Select(p => new
            {
                p.IdPropostaControllo, p.CodiceLocale, p.Stato,
                p.Controllo, p.Origine, p.DataCreazione, p.IdControlloArcLab,
                NumeroMetodi = p.Righe.Count,
                MetodiDaCreare = p.Righe.Count(r => r.MetodoNuovo),   // 09/12/2026
                DaRiapprovare = p.Stato == StatoProposta.DaApprovare && p.DataVersioneApprovata != null,
                // Lo sconto riga in fase di proposta è sempre 0 (lo imposta il laboratorio), quindi
                // il totale è la somma dei costi; il calcolo con sconto è replicato lato client.
                Prezzo = p.Righe.Sum(r => r.CostoMetodoEuro ?? 0m)
            }).ToListAsync(ct);

        // Stato di importazione da ArcLab (registro dbo.ImportDaLaboratorioAI, sola lettura).
        // Se ArcLab è lento/irraggiungibile il registro si carica comunque, senza lo stato import.
        var codici = lista.Select(x => x.CodiceLocale).ToList();
        Dictionary<string, int> importati;
        try
        {
            importati = (await _catalogo.StatiImportAsync(codici, ct))
                .GroupBy(x => x.CodiceLocale).ToDictionary(g => g.Key, g => g.First().IdControllo);
        }
        catch
        {
            importati = new Dictionary<string, int>();
        }

        // Riconciliazione: le proposte presenti nel registro passano a stato Importato (sul DB proprio).
        if (importati.Count > 0)
        {
            var codiciImportati = importati.Keys.ToList();
            var daAggiornare = await _ctx.ProposteControllo
                .Where(p => codiciImportati.Contains(p.CodiceLocale) && p.Stato != StatoProposta.Importato)
                .ToListAsync(ct);
            if (daAggiornare.Count > 0)
            {
                // 09/12/2026: DataUltimaModifica è la versione dei metodi e non cambia (definizione §2).
                foreach (var p in daAggiornare) p.Stato = StatoProposta.Importato;
                await _ctx.SaveChangesAsync(ct);
            }
        }

        // 09/12/2026: il controllo ArcLab viene dall'abbinamento (colonna IdControlloArcLab) oppure dal registro import.
        var risposta = lista.Select(x =>
        {
            var idc = x.IdControlloArcLab ?? (importati.TryGetValue(x.CodiceLocale, out var r) ? r : (int?)null);
            return new
            {
                x.IdPropostaControllo, x.CodiceLocale, Codice = ProposteNeiPreventivi.Codice(x.IdPropostaControllo),
                Stato = idc is not null ? nameof(StatoProposta.Importato) : x.Stato.ToString(),
                x.Controllo, x.Origine, x.DataCreazione, x.NumeroMetodi, x.Prezzo, x.MetodiDaCreare, x.DaRiapprovare,
                Importato = idc is not null,
                IdControlloArcLab = idc
            };
        });
        return Json(risposta);
    }

    [HttpGet("api/controlli/{id:int}")]
    public async Task<IActionResult> Dettaglio(int id, CancellationToken ct)
    {
        var p = await _ctx.ProposteControllo.AsNoTracking()
            .Include(x => x.Righe)
            .FirstOrDefaultAsync(x => x.IdPropostaControllo == id, ct);
        if (p is null) return NotFound();
        var elenchi = await AccrediaPerProposte.ElenchiAsync(_ctx,
            p.Righe.Where(r => r.MetodoNuovo && r.IdLabEsternoArcLab is not null).Select(r => r.IdLabEsternoArcLab!.Value), ct);
        return Json(new
        {
            p.IdPropostaControllo, p.CodiceLocale, Stato = p.Stato.ToString(),
            p.Controllo, p.Note, p.Origine, p.IdControlloEsistenteArcLab,
            p.IdControlloArcLab, p.DataAbbinamento,   // 09/12/2026
            p.DaRiapprovare,
            Righe = p.Righe.OrderBy(r => r.Progressivo).Select(r => new
            {
                r.IdPropostaRigaMetodo,
                r.Progressivo, r.IdMetodoArcLab, r.Metodo, r.DenominazioneRiga, r.RifBiblio,
                r.CostoMetodoEuro, r.ScontoRiga, r.IdUnitaArcLab, r.UnitaMisura,
                r.IdLabEsternoArcLab, r.LabEsterno, r.CifreSignificative, r.MaxDecimali,
                // 09/12/2026: metodo nuovo
                r.MetodoNuovo, r.Parametro, r.Matrice, r.AccreditatoLab, r.IdRevisioneAccredia, r.TestoRigaAccredia, r.NoteMetodoNuovo,
                Avvisi = AccrediaPerProposte.Avvisi(r, r.IdLabEsternoArcLab is int l ? elenchi.GetValueOrDefault(l) : null)
            })
        });
    }

    // ── Salvataggio ──
    // 09/12/2026 (definizione-proposta-controlli-preventivi.md §2, decisioni di Mirko del 09/12/2026):
    // - righe aggiornate al loro posto, nuove inserite, tolte disattivate (Attiva = false): nessuna cancellazione fisica;
    // - DataUltimaModifica (versione dei metodi) cambia solo se cambiano i metodi; note e nome non la cambiano;
    // - proposta approvata e modificata nei metodi → «Da approvare» (RegoleProposteControllo.StatoDopoSalvataggio);
    // - metodi nuovi: «accreditato presso il laboratorio» solo da una riga dell'elenco ACCREDIA di quel laboratorio.
    [HttpPost("api/controlli/salva")]
    public async Task<IActionResult> Salva([FromBody] RichiestaSalvaProposta req, [FromServices] IFonteLaboratoriPerCliente laboratori, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Controllo))
            return BadRequest(new { messaggio = "Indicare il nome del controllo." });
        var righe = req.Righe ?? new();
        if (righe.Count == 0)
            return BadRequest(new { messaggio = "Aggiungi almeno un metodo al controllo." });
        if (righe.Any(r => !r.MetodoNuovo && !(r.IdMetodoArcLab > 0)))
            return BadRequest(new { messaggio = "Ogni riga deve riferirsi a un metodo valido." });
        // Metodo nuovo: servono parametro, norma/metodo e costo proposto.
        var incompleti = righe.Where(r => r.MetodoNuovo && (string.IsNullOrWhiteSpace(r.Parametro) || string.IsNullOrWhiteSpace(r.RifBiblio) || r.CostoMetodoEuro is null))
                              .Select(r => r.Parametro ?? "metodo nuovo").ToList();
        if (incompleti.Count > 0)
            return BadRequest(new { messaggio = "Metodo nuovo senza parametro, norma/metodo o costo proposto: " + string.Join(", ", incompleti) + "." });
        // Cifre significative (arrotonda) e MaxDecimali devono essere compilate per ogni metodo ArcLab (per i nuovi si decidono
        // quando il metodo si crea in ArcLab).
        var senzaArrot = righe.Where(r => !r.MetodoNuovo && (r.CifreSignificative is null || r.MaxDecimali is null))
                              .Select(r => r.DenominazioneRiga ?? r.Metodo ?? "metodo").ToList();
        if (senzaArrot.Count > 0)
            return BadRequest(new { messaggio = "Cifre significative / MaxDecimali mancanti su: " + string.Join(", ", senzaArrot) + "." });
        // Un controllo può contenere metodi di un solo laboratorio esterno (anche contando i metodi nuovi).
        var labEsterni = righe.Where(r => r.IdLabEsternoArcLab.HasValue)
                              .Select(r => r.IdLabEsternoArcLab!.Value).Distinct().ToList();
        if (labEsterni.Count > 1)
            return BadRequest(new { messaggio = "Un controllo può contenere metodi di un solo laboratorio esterno." });
        // 10/12/2026: un laboratorio non attivo o senza Frase in ArcLab non si può scegliere; se era già nella proposta
        // salvata la si può ancora modificare, ma non approvare.
        var labPerCliente = await laboratori.CaricaAsync(ct);
        var labPrima = req.IdPropostaControllo is int idPrima and > 0
            ? await _ctx.ProposteControllo.Where(x => x.IdPropostaControllo == idPrima).SelectMany(x => x.Righe).Select(r => r.IdLabEsternoArcLab).ToListAsync(ct)
            : new List<int?>();
        // Partendo da un controllo ArcLab esistente, i suoi laboratori non sono una scelta nuova.
        if (req.IdControlloEsistenteArcLab is int idDiPartenza and > 0)
            labPrima.AddRange((await _catalogo.RigheDiControlloAsync(idDiPartenza, ct)).Select(m => m.IdLabEsterno));
        var nuoviNonUsabili = LaboratoriNeiDocumenti.NuoviNonUsabili(labPerCliente, labEsterni.Select(x => (int?)x), labPrima);
        if (nuoviNonUsabili.Count > 0)
            return BadRequest(new { messaggio = LaboratoriNeiDocumenti.MessaggioScelta(nuoviNonUsabili) });
        // Se si parte da un controllo esistente, il nuovo controllo non può riusarne il nome tale e quale.
        if (req.IdControlloEsistenteArcLab is int idEsist and > 0)
        {
            var nomeOrig = await _catalogo.NomeControlloAsync(idEsist, ct);
            if (!string.IsNullOrWhiteSpace(nomeOrig) &&
                string.Equals(nomeOrig.Trim(), req.Controllo!.Trim(), StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { messaggio = $"Il controllo di partenza si chiama «{nomeOrig.Trim()}»: cambia il nome per proporne uno nuovo." });
        }

        // Righe come andranno salvate; l'accreditamento presso il laboratorio si controlla sull'elenco ACCREDIA.
        var idRevisioni = righe.Where(r => r.MetodoNuovo && r.AccreditatoLab && r.IdRevisioneAccredia is not null)
            .Select(r => r.IdRevisioneAccredia!.Value).Distinct().ToList();
        var revisioni = await _ctx.RevisioniAccreditamentoEsterno.AsNoTracking()
            .Where(r => idRevisioni.Contains(r.IdRevisione) && r.Confermata)
            .Join(_ctx.AccreditamentiEsterni, r => r.IdAccreditamento, a => a.IdAccreditamento,
                  (r, a) => new { r.IdRevisione, a.IdLabEsternoArcLab, r.TestoEstratto })
            .ToListAsync(ct);
        var nuove = new List<(RigaMetodoDto Dto, PropostaRigaMetodo Riga)>();
        int prog = 1;
        foreach (var d in righe)
        {
            var r = new PropostaRigaMetodo
            {
                Progressivo = d.Progressivo > 0 ? d.Progressivo : prog,
                IdMetodoArcLab = d.MetodoNuovo ? null : d.IdMetodoArcLab,
                Metodo = d.MetodoNuovo ? $"{d.Parametro!.Trim()} / {d.RifBiblio!.Trim()}" : d.Metodo,
                DenominazioneRiga = d.MetodoNuovo ? (string.IsNullOrWhiteSpace(d.DenominazioneRiga) ? d.Parametro!.Trim() : d.DenominazioneRiga) : d.DenominazioneRiga,
                RifBiblio = d.RifBiblio?.Trim(),
                CostoMetodoEuro = d.CostoMetodoEuro,
                ScontoRiga = d.ScontoRiga,
                IdUnitaArcLab = d.MetodoNuovo ? null : d.IdUnitaArcLab,
                UnitaMisura = d.UnitaMisura,
                IdLabEsternoArcLab = d.IdLabEsternoArcLab,
                LabEsterno = d.IdLabEsternoArcLab is null ? null : d.LabEsterno,
                CifreSignificative = d.CifreSignificative,
                MaxDecimali = d.MaxDecimali,
                MetodoNuovo = d.MetodoNuovo,
                Parametro = d.MetodoNuovo ? d.Parametro?.Trim() : null,
                Matrice = d.MetodoNuovo ? d.Matrice?.Trim() : null,
                NoteMetodoNuovo = d.MetodoNuovo ? d.NoteMetodoNuovo : null
            };
            prog++;
            // Accreditato presso il laboratorio: solo metodo nuovo, solo con laboratorio esterno (mai per i metodi interni,
            // decisione 3), solo se la riga è davvero nell'elenco prove ACCREDIA confermato di QUEL laboratorio (decisione 4).
            if (d.MetodoNuovo && d.AccreditatoLab && d.IdLabEsternoArcLab is int lab)
            {
                var rev = revisioni.FirstOrDefault(x => x.IdRevisione == d.IdRevisioneAccredia);
                if (rev is null || rev.IdLabEsternoArcLab != lab
                    || !Core.Accreditamenti.MotoreRigheAccredia.ContieneRiga(Core.Accreditamenti.MotoreRigheAccredia.Normalizza(rev.TestoEstratto), d.TestoRigaAccredia))
                    return BadRequest(new { messaggio = $"«{d.Parametro}»: la riga ACCREDIA non è nell'elenco prove confermato del laboratorio scelto. Sceglila di nuovo dall'elenco." });
                r.AccreditatoLab = true;
                r.IdRevisioneAccredia = rev.IdRevisione;
                r.TestoRigaAccredia = System.Text.RegularExpressions.Regex.Replace(d.TestoRigaAccredia!.Trim(), @"\s+", " ");
            }
            nuove.Add((d, r));
        }

        var ora = DateTime.UtcNow;
        PropostaControllo p;
        bool metodiCambiati;
        if (req.IdPropostaControllo is int id and > 0)
        {
            p = await _ctx.ProposteControllo.Include(x => x.Righe)
                    .FirstOrDefaultAsync(x => x.IdPropostaControllo == id && x.Attivo, ct)
                ?? throw new InvalidOperationException("Proposta non trovata.");
            if (p.Stato is StatoProposta.Trasmesso or StatoProposta.Importato)
                return BadRequest(new { messaggio = "Proposta già trasmessa: non modificabile." });

            // Abbinamento righe salvate ↔ righe del modulo: per ID riga, altrimenti per metodo ArcLab.
            var libere = p.Righe.ToList();
            metodiCambiati = false;
            foreach (var (d, r) in nuove)
            {
                var esistente = (d.IdPropostaRigaMetodo is > 0 ? libere.FirstOrDefault(x => x.IdPropostaRigaMetodo == d.IdPropostaRigaMetodo) : null)
                    ?? (!d.MetodoNuovo ? libere.FirstOrDefault(x => !x.MetodoNuovo && x.IdMetodoArcLab == r.IdMetodoArcLab) : null);
                if (esistente is null) { p.Righe.Add(r); metodiCambiati = true; continue; }
                libere.Remove(esistente);
                if (RegoleProposteControllo.MetodoCambiato(esistente, r)) metodiCambiati = true;
                Copia(r, esistente);
            }
            foreach (var tolta in libere) { tolta.Attiva = false; metodiCambiati = true; }
        }
        else
        {
            p = new PropostaControllo { DataCreazione = ora, DataUltimaModifica = ora, Stato = StatoProposta.Bozza };
            if (!string.IsNullOrWhiteSpace(req.CodiceLocale)) p.CodiceLocale = req.CodiceLocale!.Trim();
            foreach (var (_, r) in nuove) p.Righe.Add(r);
            _ctx.ProposteControllo.Add(p);
            metodiCambiati = true;
        }

        var statoPrima = p.Stato;
        // Approvata prima di questa colonna (09/12/2026): la versione approvata è quella che c'era fino a ora.
        if (statoPrima == StatoProposta.Approvato && metodiCambiati && p.DataVersioneApprovata is null && p.IdPropostaControllo > 0)
            p.DataVersioneApprovata = p.DataUltimaModifica;
        if (metodiCambiati) p.DataUltimaModifica = ora;
        p.Controllo = req.Controllo!.Trim();
        p.Note = req.Note;
        p.IdControlloEsistenteArcLab = req.IdControlloEsistenteArcLab;
        p.Origine = string.IsNullOrWhiteSpace(req.Origine) ? "consulente" : req.Origine;
        p.IdUtente = _utente.IdUtente;
        // Dal salvataggio si può chiedere solo Bozza o Da approvare: l'approvazione la dà chi ha controlli.approva.
        p.Stato = RegoleProposteControllo.StatoDopoSalvataggio(p.Stato, p.DataVersioneApprovata, metodiCambiati,
            req.Stato is int s && Enum.IsDefined(typeof(StatoProposta), s) ? (StatoProposta)s : null);

        await _ctx.SaveChangesAsync(ct);
        var attive = p.Righe.Where(r => r.Attiva).ToList();
        await _audit.RegistraAsync(
            AreaFunzionale.Controlli, "proposta.salvata", EsitoOperazione.Successo,
            tipoEntita: "PropostaControllo", idEntita: p.IdPropostaControllo.ToString(),
            dettaglio: new
            {
                p.Controllo, Metodi = attive.Count, MetodiNuovi = attive.Count(r => r.MetodoNuovo), p.IdControlloEsistenteArcLab,
                Stato = p.Stato.ToString(), MetodiCambiati = metodiCambiati,
                TornataDaApprovare = statoPrima == StatoProposta.Approvato && p.Stato == StatoProposta.DaApprovare
            }, ct: ct);
        return Json(new
        {
            p.IdPropostaControllo, p.CodiceLocale, Stato = p.Stato.ToString(), MetodiCambiati = metodiCambiati,
            TornataDaApprovare = statoPrima == StatoProposta.Approvato && p.Stato == StatoProposta.DaApprovare
        });
    }

    /// <summary>Copia sulla riga salvata i valori della riga del modulo (stessa riga, nessuna copia nuova).</summary>
    private static void Copia(PropostaRigaMetodo da, PropostaRigaMetodo a)
    {
        a.Progressivo = da.Progressivo; a.IdMetodoArcLab = da.IdMetodoArcLab; a.Metodo = da.Metodo; a.DenominazioneRiga = da.DenominazioneRiga;
        a.RifBiblio = da.RifBiblio; a.CostoMetodoEuro = da.CostoMetodoEuro; a.ScontoRiga = da.ScontoRiga; a.IdUnitaArcLab = da.IdUnitaArcLab;
        a.UnitaMisura = da.UnitaMisura; a.IdLabEsternoArcLab = da.IdLabEsternoArcLab; a.LabEsterno = da.LabEsterno;
        a.CifreSignificative = da.CifreSignificative; a.MaxDecimali = da.MaxDecimali; a.MetodoNuovo = da.MetodoNuovo;
        a.Parametro = da.Parametro; a.Matrice = da.Matrice; a.AccreditatoLab = da.AccreditatoLab; a.IdRevisioneAccredia = da.IdRevisioneAccredia;
        a.TestoRigaAccredia = da.TestoRigaAccredia; a.NoteMetodoNuovo = da.NoteMetodoNuovo;
    }

    [HttpPost("api/controlli/{id:int}/elimina")]
    public async Task<IActionResult> Elimina(int id, CancellationToken ct)
    {
        var p = await _ctx.ProposteControllo.FirstOrDefaultAsync(x => x.IdPropostaControllo == id, ct);
        if (p is null) return NotFound();
        if (p.Stato is StatoProposta.Trasmesso or StatoProposta.Importato)
            return BadRequest(new { messaggio = "Proposta già trasmessa: non eliminabile." });
        p.Attivo = false; p.DataCancellazione = DateTime.UtcNow; p.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(
            AreaFunzionale.Controlli, "proposta.eliminata", EsitoOperazione.Successo,
            tipoEntita: "PropostaControllo", idEntita: id.ToString(),
            dettaglio: new { p.Controllo }, ct: ct);
        return Ok();
    }

    // ── Approvazione: segna la proposta approvata e invia subito l'email con i dati per
    // l'inserimento manuale in ArcLab (nessun import automatico). ──
    [HttpPost("api/controlli/{id:int}/approva")]
    [RichiedePermesso(Permessi.ControlliApprova)]
    public async Task<IActionResult> Approva(int id, [FromServices] IFonteLaboratoriPerCliente laboratori, CancellationToken ct)
    {
        var p = await _ctx.ProposteControllo.Include(x => x.Righe)
            .FirstOrDefaultAsync(x => x.IdPropostaControllo == id, ct);
        if (p is null) return NotFound(new { messaggio = "Proposta non trovata." });
        if (p.Righe.Count == 0) return BadRequest(new { messaggio = "Nessun metodo: aggiungine almeno uno." });
        if (p.Stato is StatoProposta.Trasmesso or StatoProposta.Importato)
            return BadRequest(new { messaggio = "Proposta già trasmessa: non è più possibile approvarla di nuovo." });
        // 10/12/2026: regola Attivo + Frase sui laboratori esterni.
        var nonUsabili = LaboratoriNeiDocumenti.NonUsabili(await laboratori.CaricaAsync(ct), p.Righe.Select(r => (r.IdLabEsternoArcLab, r.LabEsterno)));
        if (nonUsabili.Count > 0)
            return BadRequest(new { messaggio = LaboratoriNeiDocumenti.Messaggio("La proposta", nonUsabili).Replace("non si può inviare", "non si può approvare") });

        // 09/12/2026: si approva la versione attuale dei metodi; DataUltimaModifica (la versione) non cambia, così i
        // preventivi fatti su questa versione risultano sulla versione approvata (definizione §2-§3).
        var riapprovata = p.DataVersioneApprovata is not null;
        p.Stato = StatoProposta.Approvato;
        p.DataVersioneApprovata = p.DataUltimaModifica;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(
            AreaFunzionale.Controlli, "proposta.approvata", EsitoOperazione.Successo,
            tipoEntita: "PropostaControllo", idEntita: id.ToString(),
            dettaglio: new
            {
                p.Controllo, Metodi = p.Righe.Count, MetodiNuovi = p.Righe.Count(r => r.MetodoNuovo),
                MetodiInterniDaValidare = p.Righe.Count(r => r.MetodoNuovo && r.IdLabEsternoArcLab is null), Riapprovata = riapprovata
            }, ct: ct);
        var elenchiEmail = await AccrediaPerProposte.ElenchiAsync(_ctx,
            p.Righe.Where(r => r.MetodoNuovo && r.IdLabEsternoArcLab is not null).Select(r => r.IdLabEsternoArcLab!.Value), ct);

        var destinatari = _config.GetSection("Controlli:EmailResponsabili").Get<string[]>() ?? Array.Empty<string>();
        try
        {
            await _email.InviaAsync(
                destinatari,
                $"Nuovo controllo da inserire in ArcLab: {p.Controllo}",
                CorpoEmailApprovazione(p, elenchiEmail), ct);

            p.Stato = StatoProposta.Trasmesso;
            p.DataTrasmissione = DateTime.UtcNow;
            await _ctx.SaveChangesAsync(ct);
            await _audit.RegistraAsync(
                AreaFunzionale.Controlli, "proposta.trasmessa", EsitoOperazione.Successo,
                tipoEntita: "PropostaControllo", idEntita: id.ToString(),
                dettaglio: new { Destinatari = destinatari }, ct: ct);
        }
        catch (Exception ex)
        {
            // La proposta resta Approvato (non Trasmesso): l'utente può ritentare l'invio
            // ripremendo "Approva", che è idempotente finché non si passa a Trasmesso/Importato.
            _log.LogError(ex, "Invio email proposta controllo {Id} non riuscito", id);
            await _audit.RegistraAsync(
                AreaFunzionale.Controlli, "proposta.trasmessa", EsitoOperazione.Errore,
                tipoEntita: "PropostaControllo", idEntita: id.ToString(),
                dettaglio: new { Errore = ex.Message }, ct: ct);
            return StatusCode(502, new
            {
                p.IdPropostaControllo,
                Stato = p.Stato.ToString(),
                messaggio = "Proposta approvata, ma l'invio dell'email non è riuscito: " + ex.Message + ". Riprova con \"Approva\"."
            });
        }

        return Json(new { p.IdPropostaControllo, Stato = p.Stato.ToString() });
    }

    // ── 09/12/2026: abbinamento al controllo creato davvero in ArcLab (definizione-proposta-controlli-preventivi.md §3) ──

    /// <summary>Controlli ArcLab attivi con esattamente gli stessi metodi della proposta: i candidati all'abbinamento.</summary>
    [HttpGet("api/controlli/{id:int}/abbinamenti")]
    public async Task<IActionResult> Abbinamenti(int id, CancellationToken ct)
    {
        var p = await _ctx.ProposteControllo.AsNoTracking().Include(x => x.Righe)
            .FirstOrDefaultAsync(x => x.IdPropostaControllo == id, ct);
        if (p is null) return NotFound(new { messaggio = "Proposta non trovata." });
        var ids = p.Righe.Where(r => r.IdMetodoArcLab > 0).Select(r => r.IdMetodoArcLab!.Value).Distinct().ToList();
        var nuovi = p.Righe.Count(r => r.MetodoNuovo);
        if (nuovi == 0)
        {
            var trovati = await _catalogo.ControlliConStessiMetodiAsync(ids, p.IdControlloEsistenteArcLab, ct);
            // I più recenti prima: il controllo appena creato da questa proposta ha di norma l'ID più alto.
            return Json(trovati.OrderByDescending(t => t.IdControllo).Select(t => new { t.IdControllo, t.Controllo }));
        }
        // 09/12/2026: con metodi nuovi (creati poi in ArcLab con un ID che la proposta non conosce) si propongono i controlli
        // che contengono tutti i metodi già esistenti e hanno in tutto lo stesso numero di metodi.
        var totale = ids.Count + nuovi;
        var candidati = ids.Count == 0 ? [] : await _metodi.ControlliPerMetodiAsync(ids, Core.Modelli.LogicaRicercaControlli.Tutti, ct);
        return Json(candidati.Where(c => c.Attivo && c.NumeroMetodi == totale && c.IdControllo != p.IdControlloEsistenteArcLab)
            .OrderByDescending(c => c.IdControllo).Select(c => new { c.IdControllo, c.Controllo }));
    }

    /// <summary>
    /// Abbina la proposta al controllo ArcLab indicato: salva ID, data e utente e la proposta diventa «Importato». I preventivi
    /// che la contengono propongono poi (con conferma) di trasformare la riga in «controllo esistente».
    /// </summary>
    [HttpPost("api/controlli/{id:int}/abbina")]
    public async Task<IActionResult> Abbina(int id, [FromBody] RichiestaAbbinamento req,
        [FromServices] LaboratorioAI.Web.Servizi.ServizioTitoliCliente titoliCliente, [FromServices] ILogger<ControlliController> log, CancellationToken ct)
    {
        var p = await _ctx.ProposteControllo.FirstOrDefaultAsync(x => x.IdPropostaControllo == id && x.Attivo, ct);
        if (p is null) return NotFound(new { messaggio = "Proposta non trovata." });
        if (p.Stato is not (StatoProposta.Approvato or StatoProposta.Trasmesso or StatoProposta.Importato))
            return BadRequest(new { messaggio = "Si abbina solo una proposta approvata." });
        if (req.IdControllo <= 0) return BadRequest(new { messaggio = "Indica l'ID del controllo ArcLab." });
        var nome = await _catalogo.NomeControlloAsync(req.IdControllo, ct);
        if (string.IsNullOrWhiteSpace(nome)) return BadRequest(new { messaggio = $"In ArcLab non c'è un controllo con ID {req.IdControllo}." });

        var precedente = p.IdControlloArcLab;
        p.IdControlloArcLab = req.IdControllo;
        p.DataAbbinamento = DateTime.UtcNow;
        p.IdUtenteAbbinamento = _utente.IdUtente;
        p.Stato = StatoProposta.Importato;
        // DataUltimaModifica resta com'era: l'abbinamento non cambia i metodi e non deve far dire ai preventivi
        // «la proposta è cambiata».
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(
            AreaFunzionale.Controlli, "proposta.abbinata", EsitoOperazione.Successo,
            tipoEntita: "PropostaControllo", idEntita: id.ToString(),
            dettaglio: new { p.Controllo, IdControllo = req.IdControllo, NomeArcLab = nome.Trim(), Precedente = precedente }, ct: ct);
        // 10/12/2026: il nome della proposta, ripulito, diventa il titolo per il cliente proposto (da confermare) se il controllo
        // non ne ha già uno confermato (analisi-titoli-cliente-controlli.md §5.1). Un errore qui non blocca l'abbinamento.
        try { await titoliCliente.ProponiDaPropostaAsync(req.IdControllo, id, p.Controllo, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "Titolo per il cliente non proposto per il controllo {Id}.", req.IdControllo); }
        return Json(new { p.IdPropostaControllo, p.IdControlloArcLab, Controllo = nome.Trim(), Stato = p.Stato.ToString() });
    }

    /// <summary>Corpo HTML dell'email inviata all'approvazione, con tutti i dati per creare
    /// manualmente il controllo (e la relativa commessa, se nuova) in ArcLab.</summary>
    private static string CorpoEmailApprovazione(PropostaControllo p, IReadOnlyDictionary<int, ElencoAccrediaLab> elenchi)
    {
        static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

        var sb = new StringBuilder();
        sb.Append("<div style=\"font-family:Segoe UI,Arial,sans-serif;font-size:14px;color:#222\">");
        sb.Append($"<h2 style=\"margin:0 0 4px\">{E(p.Controllo)}</h2>");
        sb.Append($"<p style=\"margin:0 0 12px;color:#555\">Codice locale: <b>{E(p.CodiceLocale)}</b> &middot; Origine: {E(p.Origine)}</p>");

        if (p.IdControlloEsistenteArcLab is int idEsist)
            sb.Append($"<p><b>Modifica del controllo ArcLab esistente ID {idEsist}</b>: creare un nuovo controllo con i metodi sottostanti (non sovrascrivere l'esistente).</p>");
        else
            sb.Append("<p>Nuovo controllo: nessun controllo di partenza in ArcLab.</p>");

        if (!string.IsNullOrWhiteSpace(p.Note))
            sb.Append($"<p><b>Note:</b> {E(p.Note)}</p>");

        sb.Append("<table style=\"border-collapse:collapse;width:100%;margin-top:8px\" cellpadding=\"6\">");
        sb.Append("<thead><tr style=\"background:#f0f0f0;text-align:left\">");
        foreach (var intestazione in new[] { "#", "Metodo", "Denominazione riga", "Rif. biblio", "U.M.", "Lab esterno", "Cifre sign.", "Max decimali", "Costo €", "Sconto %" })
            sb.Append($"<th style=\"border:1px solid #ddd\">{E(intestazione)}</th>");
        sb.Append("</tr></thead><tbody>");

        decimal totale = 0;
        foreach (var r in p.Righe.OrderBy(r => r.Progressivo))
        {
            totale += r.CostoMetodoEuro ?? 0m;
            sb.Append("<tr>");
            sb.Append($"<td style=\"border:1px solid #ddd\">{r.Progressivo}</td>");
            sb.Append(r.MetodoNuovo
                ? $"<td style=\"border:1px solid #ddd\">{E(r.Metodo)} <b style=\"color:#B42318\">(NUOVO, da creare)</b></td>"
                : $"<td style=\"border:1px solid #ddd\">{E(r.Metodo)} (ID {r.IdMetodoArcLab})</td>");
            sb.Append($"<td style=\"border:1px solid #ddd\">{E(r.DenominazioneRiga)}</td>");
            sb.Append($"<td style=\"border:1px solid #ddd\">{E(r.RifBiblio)}</td>");
            sb.Append($"<td style=\"border:1px solid #ddd\">{E(r.UnitaMisura)}</td>");
            sb.Append($"<td style=\"border:1px solid #ddd\">{E(r.LabEsterno)}</td>");
            sb.Append($"<td style=\"border:1px solid #ddd\">{r.CifreSignificative}</td>");
            sb.Append($"<td style=\"border:1px solid #ddd\">{r.MaxDecimali}</td>");
            sb.Append($"<td style=\"border:1px solid #ddd\">{r.CostoMetodoEuro:0.00}</td>");
            sb.Append($"<td style=\"border:1px solid #ddd\">{r.ScontoRiga:0.##}</td>");
            sb.Append("</tr>");
        }

        sb.Append("</tbody></table>");
        sb.Append($"<p style=\"margin-top:10px\"><b>Totale (senza sconti riga): {totale:0.00} €</b></p>");

        // 09/12/2026: metodi da creare in ArcLab prima del controllo (definizione-proposta-controlli-preventivi.md §2, decisione 5).
        var nuovi = p.Righe.Where(r => r.MetodoNuovo).OrderBy(r => r.Progressivo).ToList();
        if (nuovi.Count > 0)
        {
            sb.Append($"<h3 style=\"margin:18px 0 4px;color:#B42318\">Metodi da creare prima del controllo ({nuovi.Count})</h3>");
            sb.Append("<table style=\"border-collapse:collapse;width:100%\" cellpadding=\"6\"><thead><tr style=\"background:#f0f0f0;text-align:left\">");
            foreach (var t in new[] { "Parametro", "Matrice", "Norma / metodo", "Dove", "Accreditamento", "U.M.", "Costo proposto €", "Note" })
                sb.Append($"<th style=\"border:1px solid #ddd\">{E(t)}</th>");
            sb.Append("</tr></thead><tbody>");
            foreach (var r in nuovi)
            {
                var e = r.IdLabEsternoArcLab is int l ? elenchi.GetValueOrDefault(l) : null;
                var accr = r.IdLabEsternoArcLab is null
                    ? "<b style=\"color:#B42318\">metodo interno da validare, non accreditato</b> (approvazione del responsabile di laboratorio)"
                    : r.AccreditatoLab
                        ? $"accreditato presso il laboratorio: «{E(r.TestoRigaAccredia)}»"
                        : "non accreditato presso il laboratorio";
                var avvisi = AccrediaPerProposte.Avvisi(r, e).Where(a => !a.StartsWith("metodo interno")).ToList();
                if (avvisi.Count > 0) accr += $"<br><span style=\"color:#B45309\">{E(string.Join("; ", avvisi))}</span>";
                sb.Append("<tr>");
                sb.Append($"<td style=\"border:1px solid #ddd\">{E(r.Parametro)}</td>");
                sb.Append($"<td style=\"border:1px solid #ddd\">{E(r.Matrice)}</td>");
                sb.Append($"<td style=\"border:1px solid #ddd\">{E(r.RifBiblio)}</td>");
                sb.Append($"<td style=\"border:1px solid #ddd\">{(r.IdLabEsternoArcLab is null ? "interno (MARE.A)" : E(r.LabEsterno))}</td>");
                sb.Append($"<td style=\"border:1px solid #ddd\">{accr}</td>");
                sb.Append($"<td style=\"border:1px solid #ddd\">{E(r.UnitaMisura)}</td>");
                sb.Append($"<td style=\"border:1px solid #ddd\">{r.CostoMetodoEuro:0.00}</td>");
                sb.Append($"<td style=\"border:1px solid #ddd\">{E(r.NoteMetodoNuovo)}</td>");
                sb.Append("</tr>");
            }
            sb.Append("</tbody></table>");
        }
        sb.Append("<p style=\"color:#888;font-size:12px;margin-top:16px\">Email generata automaticamente da Laboratorio AI all'approvazione della proposta. Il controllo NON viene inserito automaticamente in ArcLab: va creato a mano.</p>");
        sb.Append("</div>");
        return sb.ToString();
    }
}

// ── DTO ──
public record RichiestaSalvaProposta
{
    public int? IdPropostaControllo { get; init; }
    public string? CodiceLocale { get; init; }
    public int? Stato { get; init; }
    public string? Controllo { get; init; }
    public string? Note { get; init; }
    public string? Origine { get; init; }
    public int? IdControlloEsistenteArcLab { get; init; }
    public List<RigaMetodoDto>? Righe { get; init; }
}

public record ElencoMetodiDto { public List<int>? IdMetodi { get; init; } public int? EscludiIdControllo { get; init; } }
/// <summary>09/12/2026: abbinamento di una proposta al controllo ArcLab.</summary>
public record RichiestaAbbinamento { public int IdControllo { get; init; } }
public record ElencoParametriDto { public List<string>? Parametri { get; init; } }

public record RigaMetodoDto
{
    /// <summary>09/12/2026: ID della riga salvata (per aggiornarla invece di riscriverla).</summary>
    public int? IdPropostaRigaMetodo { get; init; }
    public int Progressivo { get; init; }
    public int? IdMetodoArcLab { get; init; }
    public string? Metodo { get; init; }
    public string? DenominazioneRiga { get; init; }
    public string? RifBiblio { get; init; }
    public decimal? CostoMetodoEuro { get; init; }
    public double ScontoRiga { get; init; }
    public int? IdUnitaArcLab { get; init; }
    public string? UnitaMisura { get; init; }
    public int? IdLabEsternoArcLab { get; init; }
    public string? LabEsterno { get; init; }
    public int? CifreSignificative { get; init; }
    public int? MaxDecimali { get; init; }
    // 09/12/2026: metodo nuovo (definizione-proposta-controlli-preventivi.md §2)
    public bool MetodoNuovo { get; init; }
    public string? Parametro { get; init; }
    public string? Matrice { get; init; }
    public bool AccreditatoLab { get; init; }
    public int? IdRevisioneAccredia { get; init; }
    public string? TestoRigaAccredia { get; init; }
    public string? NoteMetodoNuovo { get; init; }
}
