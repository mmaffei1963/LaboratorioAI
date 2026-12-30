using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Web.Autorizzazione;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Amministrazione → Impostazioni documenti. Punto unico per le configurazioni condivise tra i
/// moduli (revisione Condizioni Generali usata da offerte e Ordini di Accettazione, riferimento
/// modulo OA, indirizzi per le notifiche di errore, cartella di archiviazione). Pensata per essere
/// estesa con nuove voci di configurazione.
/// </summary>
[RichiedePermesso(Permessi.AmministrazioneConfigurazioni)]
public class ImpostazioniController : Controller
{
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;

    public ImpostazioniController(ContestoLaboratorioAI ctx, IContestoUtente utente, IServizioAudit audit)
    {
        _ctx = ctx; _utente = utente; _audit = audit;
    }

    public IActionResult Index()
    {
        ViewData["Titolo"] = "Impostazioni documenti";
        return View();
    }

    /// <summary>Definizione delle voci di configurazione modificabili da questa maschera.</summary>
    private static readonly (string Chiave, string Etichetta, string Categoria, string Descrizione, string Default)[] Voci =
    {
        ("Preventivi.RevisioneCondizioni",
            "Revisione Condizioni Generali di Fornitura (condivisa offerte + Ordini di Accettazione)",
            "Documenti", "Revisione corrente delle Condizioni Generali di Fornitura", "Mod. Com. 05 Rev. 19"),
        ("RichiesteEsterne.EmailCommessa",
            "Indirizzi per le richieste di inserimento commessa (analisi a laboratori esterni) — separati da ;",
            "Documenti", "Chi riceve la richiesta di inserimento commessa dalle «Richieste a laboratori esterni» (02/12/2026)",
            "dbertozzi@mare-a.com"),
        ("Preventivi.EmailApprovatori",
            "Indirizzi per le richieste di approvazione dei prezzi sotto il minimo — separati da ;",
            "Documenti", "Chi riceve l'e-mail quando un preventivo (analisi o consulenza) ha prezzi sotto il minimo praticato e va approvato (02/12/2026)",
            "mmaffei@mare-a.com; dbertozzi@mare-a.com"),
        ("Qualita.PT.OperatoriEsclusi",
            "Operatori esclusi dalla copertura PT (cognome e nome come in ArcLab) — separati da ;",
            "Documenti", "Operatori che non lavorano più ma non hanno la data di fine servizio in ArcLab: non compaiono nella copertura dei proficiency test (04/12/2026)",
            "Pesaresi Martina"),
        ("PreventiviConsulenza.RevisioneCondizioni",
            "Revisione Condizioni Generali di consulenza e formazione (contratti serie C)",
            "Documenti", "Revisione richiamata nei contratti di consulenza", "Mod. Com. 05-Cons Rev. 0"),
        ("OrdineAccettazione.ModuloRevisione",
            "Riferimento modulo Ordine di Accettazione",
            "Documenti", "Codice/rev. del modulo di Sistema Qualità dell'Ordine di Accettazione", "Mod. Acc. 01 Rev. 0 del 16/09/2026"),
        // 29/12/2026 (Condizioni Rev. 19, art. 3.2): avviso facoltativo sulle nuove Condizioni nell'Ordine di Accettazione.
        (LaboratorioAI.Core.Modelli.AvvisoCondizioni.ChiaveAttivo,
            "Ordine di Accettazione — avviso nuove Condizioni: acceso (sì / no)",
            "Documenti", "Con «sì» l'Ordine riporta: «Dal [data] sono in vigore le Condizioni Generali Rev. [revisione] pubblicate su www.mare-a.com/condizioni; entro 30 giorni il Cliente può recedere scrivendo a refertazione@mare-a.com.» Servono anche le tre voci sotto.", "no"),
        (LaboratorioAI.Core.Modelli.AvvisoCondizioni.ChiaveRevisione,
            "Ordine di Accettazione — avviso nuove Condizioni: numero della revisione (es. 19)",
            "Documenti", "Solo il numero, es. 19.", ""),
        (LaboratorioAI.Core.Modelli.AvvisoCondizioni.ChiaveDal,
            "Ordine di Accettazione — avviso nuove Condizioni: in vigore dal (gg/mm/aaaa)",
            "Documenti", "Data di entrata in vigore delle nuove Condizioni, scritta nell'avviso.", ""),
        (LaboratorioAI.Core.Modelli.AvvisoCondizioni.ChiaveFino,
            "Ordine di Accettazione — avviso nuove Condizioni: ultimo giorno in cui compare (gg/mm/aaaa)",
            "Documenti", "Dopo questa data l'avviso non compare più negli Ordini nuovi, anche se resta acceso.", ""),
        ("OrdineAccettazione.EmailErrori",
            "Indirizzi per le mail di errore (Ordini di Accettazione e Certificati esterni) — separati da ;",
            "Documenti", "Destinatari del riepilogo inviato quando un Ordine di Accettazione o un certificato esterno non arriva nella cartella Palomar",
            "mmaffei@mare-a.com; dbertozzi@mare-a.com; refertazione@mare-a.com"),
        ("OrdineAccettazione.CartellaOutput",
            "Cartella di archiviazione dei PDF Ordine di Accettazione (vuota = predefinita)",
            "Documenti", "Percorso base di archiviazione dei PDF degli Ordini (anche quelli da firmare dei privati)", ""),
        // 20/12/2026: PDF fissi degli Ordini pubblicati nel portale (modo manuale). Fuori dalle cartelle dei siti, che i backup copiano.
        ("Portale.CartellaOrdiniPubblicati",
            "Cartella dei PDF degli Ordini di Accettazione pubblicati nel portale",
            "Documenti", @"PDF fissi salvati al momento di «Pubblica» (uno per versione, mai sovrascritti). LaboratorioAI li scrive, il portale li legge: tutti e due i siti devono poterci accedere. Es. D:\MAREA\LaboratorioAI\OrdiniPortale. Fuori dalle cartelle Produzione\Web e \Portale (i backup della pubblicazione le copiano). Se vuota, in produzione non si pubblica.",
            ""),
        ("OrdineAccettazione.TestoVerificaPrivati",
            "Ordine da firmare (privati) — riquadro «Verifica e accettazione»",
            "Documenti", "Testo per i clienti privati senza Portale (al posto del rimando al Portale).", LaboratorioAI.Documenti.TestiCondizioniAccettazione.VerificaPrivati),
        ("OrdineAccettazione.TestoCondizioniPrivati",
            "Ordine da firmare (privati) — Condizioni Generali di Fornitura",
            "Documenti", "Testo delle Condizioni per i privati (preparato dalla Qualità). [revisione] viene sostituito con la revisione corrente.", LaboratorioAI.Documenti.TestiCondizioniAccettazione.CondizioniPrivati),
        ("OrdineAccettazione.TestoFirmaPrivati",
            "Ordine da firmare (privati) — dichiarazione sopra le firme",
            "Documenti", "Dichiarazione che il cliente sottoscrive alla consegna del campione (Ordine + Condizioni).", LaboratorioAI.Documenti.TestiCondizioniAccettazione.FirmaPrivati),
        ("CertificatiEsterni.CartellaArrivo",
            "Cartella di arrivo dei Certificati Esterni da rinominare (originali)",
            "Documenti", @"Cartella dove arrivano i PDF originali dei laboratori esterni, proposta in «Da cartella di rete». Es. \\192.168.23.1\marea\ArcLab\LaboratorioAI\CertificatiEsterni\Arrivo. Se vuota vale l'impostazione CertificatiEsterni:CartellaArrivo del file di configurazione.",
            ""),
        ("CertificatiEsterni.CartellaPalomar",
            "Cartella di prelievo Palomar per i Certificati Esterni SOLO ESTERNI",
            "Documenti", @"Ogni certificato esterno rinominato con sole prove esterne viene copiato qui e verificato; Palomar compila ArcLab (fatturato interscambio). Es. D:\marea\ArcLab\LaboratorioAI\CertificatiEsterni\Palomar\ESTERNI. Se vuota vale l'impostazione CertificatiEsterni:CartellaPalomar del file di configurazione.",
            @"\\SRVMAREA\marea\ArcLab\dati\Caricamento_Certificati_Esterni"),
        ("CertificatiEsterni.CartellaPalomarMisti",
            "Cartella di prelievo Palomar per i Certificati Esterni MISTI (campione con anche prove nostre)",
            "Documenti", @"Certificati esterni di campioni che hanno anche prove fatte da noi: Palomar li porta sul portale senza compilare ArcLab, i valori si inseriscono a mano nel certificato MARE.A. Es. D:\marea\ArcLab\LaboratorioAI\CertificatiEsterni\Palomar\INTERNI_ESTERNI. Se vuota i misti non si possono salvare.",
            ""),
        ("CertificatiEsterni.CartellaProcessatiEsterni",
            "Cartella degli originali già lavorati — Certificati Esterni SOLO ESTERNI",
            "Documenti", @"Dopo il salvataggio da cartella di rete l'originale viene spostato qui (es. D:\marea\ArcLab\LaboratorioAI\CertificatiEsterni\Processati\ESTERNI). Se vuota: sottocartella ""processati"" della cartella di arrivo.",
            ""),
        ("CertificatiEsterni.CartellaProcessatiMisti",
            "Cartella degli originali già lavorati — Certificati Esterni MISTI",
            "Documenti", @"Come sopra, per i certificati misti (es. D:\marea\ArcLab\LaboratorioAI\CertificatiEsterni\Processati\INTERNI_ESTERNI). Se vuota: sottocartella ""processati"" della cartella di arrivo.",
            ""),
        ("Rapportini.CartellaOutput",
            "Cartella di archiviazione dei PDF dei rapportini di consulenza (vuota = predefinita)",
            "Documenti", "Percorso base di archiviazione dei rapportini; se vuota App_Data\\Rapportini", ""),
        ("Rapportini.CartellaPalomar",
            "Cartella di prelievo Palomar per i rapportini di consulenza",
            "Documenti", @"Ogni rapportino inviato viene copiato qui e verificato; se vuota l'invio non riesce. In produzione: D:\MAREA\LaboratorioAI\Archivio\Rapportini\Palomar",
            ""),
        ("Rapportini.TestoFonteInformazioni",
            "Rapportini — Fonte delle informazioni",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.FonteInformazioni),
        ("Rapportini.TestoPianoAnalitico",
            "Rapportini — Piano di autocontrollo analitico",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.PianoAnalitico),
        ("Rapportini.TestoModalitaConsegna",
            "Rapportini — Modalità di consegna",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.ModalitaConsegna),
        ("Rapportini.TestoResponsabilita",
            "Rapportini — Esito e responsabilità: informazioni del Cliente",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.Responsabilita),
        ("Rapportini.TestoNonCertificazione",
            "Rapportini — Esito e responsabilità: non è una certificazione",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.NonCertificazione),
        ("Rapportini.TestoDecisioniCliente",
            "Rapportini — Esito e responsabilità: decisioni del Cliente",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.DecisioniCliente),
        ("Rapportini.TestoAnalisiLaboratorio",
            "Rapportini — Esito e responsabilità: analisi del Laboratorio",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.AnalisiLaboratorio),
        ("Rapportini.TestoOsservazioni",
            "Rapportini — Osservazioni (prestazioni da fatturare)",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.Osservazioni),
        ("Rapportini.TestoRendicontazione",
            "Rapportini — Osservazioni (convenzione o prepagato)",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.Rendicontazione),
        ("Rapportini.TestoCondizioni",
            "Rapportini — Richiamo alle Condizioni (MOD. CF 01)",
            "Rapportini", "Testo fisso del Rapporto di intervento di consulenza (modello MOD. CF 05)", LaboratorioAI.Documenti.TestiRapportino.Predefiniti.Condizioni),
        // 21/12/2026: procedura di taratura delle bilance (pulsante «Procedura» nella scheda). In BOZZA la vede solo chi ha il
        // permesso di validazione bilance; scrivendo APPROVATA la vedono tutti quelli che fanno tarature.
        ("Bilance.ProceduraRiferimento",
            "Procedura taratura bilance — codice, revisione e data (es. «PRO 4-05 Rev. 0 del 10/01/2027»)",
            "Documenti", "Stampato in testata della pagina «Procedura» della taratura bilance.", ""),
        // 21/12/2026 (definizione-compenso-hse.md)
        ("CompensoHse.InizioCollaborazione",
            "Compenso HSE — inizio della collaborazione (gg/mm/aaaa)",
            "Provvigioni", "I clienti HSE con fatture o commesse prima di questa data hanno l'avviso «cliente già presente prima di HSE».", "01/01/2026"),
        ("CompensoHse.PercentualePredefinita",
            "Compenso HSE — percentuale proposta (%)",
            "Provvigioni", "Percentuale proposta nella pagina Compenso HSE; si può cambiare a ogni calcolo.", "15"),
        ("Bilance.ProceduraStato",
            "Procedura taratura bilance — stato: BOZZA oppure APPROVATA (approvata = visibile a tutti)",
            "Documenti", "Finché non è APPROVATA la procedura è una bozza, visibile solo al Responsabile (permesso di validazione bilance).", "BOZZA"),
        ("Deleghe.LegaleRappresentanteMarea",
            "Deleghe operative — legale rappresentante di MARE.A (firma)",
            "Deleghe", "Nome riportato nel riquadro di firma per MARE.A", "Daniele Vaccarini"),
        ("Deleghe.ModelloWord",
            "Deleghe operative — modello Word (vuoto = modello predefinito del programma)",
            "Deleghe", @"Percorso completo del modello .docx con i segnaposto {{…}}; es. D:\MAREA\LaboratorioAI\Modelli\Delega_operativa_modello.docx", ""),
        ("Deleghe.CartellaArchivio",
            "Deleghe operative — cartella di archivio (Word, PDF e copie firmate; vuota = predefinita)",
            "Deleghe", @"In produzione: D:\MAREA\LaboratorioAI\Archivio\Deleghe", ""),
    };

    [HttpGet("api/impostazioni/documenti")]
    public async Task<IActionResult> Leggi(CancellationToken ct)
    {
        var presenti = await _ctx.Configurazioni.AsNoTracking()
            .Where(c => Voci.Select(v => v.Chiave).Contains(c.Chiave))
            .ToDictionaryAsync(c => c.Chiave, c => c.Valore, ct);

        var voci = Voci.Select(v => new
        {
            v.Chiave,
            v.Etichetta,
            Valore = presenti.TryGetValue(v.Chiave, out var val) && !string.IsNullOrWhiteSpace(val) ? val : v.Default
        });
        return Json(voci);
    }

    [HttpPost("api/impostazioni/documenti")]
    public async Task<IActionResult> Salva([FromBody] Dictionary<string, string?> valori, CancellationToken ct)
    {
        var ora = DateTime.UtcNow;
        foreach (var v in Voci)
        {
            if (valori is null || !valori.TryGetValue(v.Chiave, out var nuovo)) continue;
            var val = (nuovo ?? "").Trim();

            var cfg = await _ctx.Configurazioni.FirstOrDefaultAsync(x => x.Chiave == v.Chiave, ct);
            if (cfg is null)
                _ctx.Configurazioni.Add(new Configurazione
                {
                    Chiave = v.Chiave, Valore = val, Descrizione = v.Descrizione, Categoria = v.Categoria,
                    DataModifica = ora, IdUtenteModifica = _utente.IdUtente
                });
            else { cfg.Valore = val; cfg.DataModifica = ora; cfg.IdUtenteModifica = _utente.IdUtente; }
        }
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Amministrazione, "impostazioni.documenti.salvate",
            EsitoOperazione.Successo, dettaglio: new { Chiavi = valori?.Keys }, ct: ct);
        return Json(new { ok = true });
    }
}
