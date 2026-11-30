using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.Servizi;

/// <summary>
/// Calcolo e verifica delle impronte concatenate del registro delle evidenze (Approvazione Condizioni, 09/10/2026).
/// Impronta = SHA-256 (esadecimale maiuscolo) del testo:
///   ImprontaPrecedente | IdRichiesta | IdCliente | Tipo | DataUtc (ISO 8601, 7 decimali) | NomeUtente | IndirizzoIp | UserAgent | Dati
/// con «|» come separatore e campi vuoti per i null. L'Id della riga non entra (si conosce solo dopo l'inserimento):
/// l'ordine è dato dalla catena stessa. Solo logica, nessun accesso ai dati.
/// </summary>
public static class CatenaEvidenze
{
    /// <summary>Impronta «precedente» della prima riga del registro.</summary>
    public static readonly string Origine = new('0', 64);

    public static string Calcola(EventoApprovazione e) =>
        Sha256(string.Join("|",
            e.ImprontaPrecedente,
            e.IdRichiestaApprovazione?.ToString(CultureInfo.InvariantCulture) ?? "",
            e.IdClienteArcLab?.ToString(CultureInfo.InvariantCulture) ?? "",
            e.Tipo,
            DateTime.SpecifyKind(e.DataUtc, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ", CultureInfo.InvariantCulture),
            e.NomeUtente ?? "",
            e.IndirizzoIp ?? "",
            e.UserAgent ?? "",
            e.Dati ?? ""));

    /// <summary>SHA-256 di un testo UTF-8, in esadecimale maiuscolo.</summary>
    public static string Sha256(string testo) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(testo)));

    /// <summary>SHA-256 di un contenuto binario (es. PDF), in esadecimale maiuscolo.</summary>
    public static string Sha256(byte[] dati) => Convert.ToHexString(SHA256.HashData(dati));

    /// <summary>Esito della verifica: righe controllate e, se rotta, la prima riga che non torna.</summary>
    public sealed record EsitoVerifica(int RigheControllate, long? PrimaRigaErrata, string? Motivo)
    {
        public bool Integra => PrimaRigaErrata is null;
    }

    /// <summary>
    /// Verifica l'intera catena: le righe devono arrivare in ordine di Id. Per ogni riga ricalcola l'impronta e controlla
    /// che la «precedente» coincida con l'impronta della riga prima.
    /// </summary>
    public static EsitoVerifica Verifica(IEnumerable<EventoApprovazione> righeInOrdine)
    {
        var attesaPrecedente = Origine;
        var n = 0;
        foreach (var r in righeInOrdine)
        {
            n++;
            if (!string.Equals(r.ImprontaPrecedente, attesaPrecedente, StringComparison.OrdinalIgnoreCase))
                return new EsitoVerifica(n, r.IdEventoApprovazione, "l'impronta precedente non coincide con la riga prima: una riga è stata tolta o inserita");
            if (!string.Equals(Calcola(r), r.Impronta, StringComparison.OrdinalIgnoreCase))
                return new EsitoVerifica(n, r.IdEventoApprovazione, "il contenuto della riga non corrisponde alla sua impronta: la riga è stata modificata");
            attesaPrecedente = r.Impronta;
        }
        return new EsitoVerifica(n, null, null);
    }
}

/// <summary>
/// Clausole da approvare specificamente secondo la Rev. 19 (30/11/2026: le 21 del documento «Approvazione specifica
/// clausole vessatorie Rev. 19» dell'Avv. Gaudenzi, con titolo e testo integrale come nelle Condizioni). Usate per
/// precompilare l'elenco di una nuova revisione; restano modificabili finché la revisione è in bozza.
/// </summary>
public static class ClausoleCondizioniPredefinite
{
    public static readonly IReadOnlyList<(string Articolo, string ContenutoBreve, string TestoIntegrale)> Rev19 = new[]
    {
        ("3.2", "Accettazione delle nuove revisioni delle Condizioni e facoltà di recesso",
            "3.2 Ogni Consegna successiva costituisce l’accettazione delle Condizioni nella revisione in vigore a quella data. Il Laboratorio rende conoscibili le nuove revisioni pubblicandole sul sito nella pagina pubblica www.mare-a.com/condizioni. La pubblicazione di nuove Condizioni viene comunicata ai Clienti sul Portale Clienti e/o con richiamo nell’Ordine di Accettazione; il Cliente che non intenda accettarle si astiene dal consegnare Campioni ed entro 30 giorni dalla comunicazione di modifica ricevuta con le modalità sopra descritte, avrà la facoltà di recedere liberamente dal contratto comunicando per iscritto al Laboratorio, all’indirizzo refertazione@mare-a.com, la sua volontà di recesso dal contratto."),
        ("3.3", "Validità delle Offerte e rinnovo tacito del contratto",
            "3.3 Le Offerte hanno la validità indicata nel documento. Salvo diversa indicazione, le Offerte hanno la validità di 12 mesi dalla data di emissione.\nIl contratto perfezionato viene tacitamente rinnovato di anno in anno, con facoltà di recesso delle parti da esercitarsi con comunicazione scritta da far pervenire all’altra parte almeno 30 giorni prima della scadenza del contratto. Per essere valida la comunicazione di recesso al Laboratorio deve pervenire all’indirizzo refertazione@mare-a.com.\nIn caso di rinnovo del contratto le condizioni generali applicate saranno le ultime pubblicate nella pagina pubblica www.mare-a.com/condizioni, con riferimento alla data di rinnovo.\nLe prove non quotate in Offerta sono eseguite al prezzo indicato nell’Allegato 1 “Offerta analisi di Laboratorio”."),
        ("4.2", "Termine di 24 ore per la verifica dell’Ordine di Accettazione",
            "4.2 L’Ordine di Accettazione resta consultabile nel Portale clienti. Prima dell’inizio delle prove e comunque non oltre 24 ore dalla pubblicazione il Cliente è tenuto a verificare l’Ordine di Accettazione e a segnalare per iscritto a refertazione@mare-a.com eventuali difformità rispetto a quanto inteso consegnare e richiedere. In assenza di tempestiva segnalazione nel termine suindicato i dati identificativi del Campione, le prove, i metodi e i riferimenti riportati nell’Ordine di Accettazione si intendono confermati dal Cliente e saranno riportati nel Rapporto di Prova come informazioni fornite dal Cliente."),
        ("5.4", "Limitazioni di responsabilità del Laboratorio",
            "5.4 I risultati si riferiscono al Campione così come ricevuto e alle condizioni in cui si trovava al momento della Consegna. Il Laboratorio non risponde di risultati inesatti derivanti dall’inosservanza, da parte del Cliente, delle istruzioni operative di prelievo, né da dati identificativi incompleti o errati ricevuti dal Cliente."),
        ("7.2", "Limitazioni di responsabilità del Laboratorio",
            "7.2 Il Cliente è tenuto a comunicare al Laboratorio, al momento della Consegna, se i Campioni rientrano nell’ambito delle procedure di autocontrollo e il Cliente ne sarà responsabile a norma dell’Art. 5.5. Qualora il Cliente abbia dichiarato che il Campione rientra nell’ambito delle procedure di autocontrollo e la prova sia affidata da MARE.A srl ad un laboratorio esterno, il Laboratorio verifica al momento dell’affidamento, con le modalità e nei limiti indicati all’Art.8.2, che il laboratorio terzo sia iscritto nell’elenco regionale e accreditato per la prova e la matrice specifiche. Se dal Rapporto di Prova del laboratorio esterno la prova eseguita non dovesse risultare accreditata, il Laboratorio informa il Cliente e la prova sarà ripetuta su un nuovo Campione (Art.5) affidato ad un laboratorio esterno accreditato per la prova utile ai fini dell’autocontrollo; i costi per la ripetizione della prova saranno a carico del Laboratorio. Resta esclusa ogni ulteriore responsabilità del Laboratorio per le conseguenze dell’indisponibilità del risultato nel periodo intercorrente."),
        ("7.3", "Limitazioni di responsabilità del Laboratorio",
            "7.3 Per le prove eseguite dal Laboratorio il Rapporto di prova viene emesso alla validazione dei risultati. L’eventuale comunicazione anticipata dei risultati fuori limite rispetto ai riferimenti normativi o di specifica forniti dal Cliente, può essere richiesta solo per le prove affidate a laboratori terzi e in sede di riesame dell’Ordine di accettazione tramite e mail a refertazione@mare-a.com; entro il giorno lavorativo successivo al ricevimento del risultato fuori limite, il Laboratorio ne darà comunicazione al Cliente che ne abbia fatto richiesta, all’indirizzo e mail comunicato. Il Laboratorio non risponde del mancato o ritardato ricevimento dovuto a recapiti errati o non aggiornati o a malfunzionamenti dei mezzi di comunicazione."),
        ("7.5", "Responsabilità a carico del Cliente",
            "7.5 Ogni valutazione e decisione conseguente ai risultati sfavorevoli spetta al Cliente. Il Cliente operatore del settore alimentare (OSA) è tenuto a mettere a disposizione delle Autorità competenti i risultati delle prove eseguite in autocontrollo.\nIl Laboratorio non risponde delle decisioni assunte od omesse dal Cliente sulla base dei risultati delle prove richieste."),
        ("8.2", "Prove in subappalto: limitazioni di responsabilità del Laboratorio",
            "8.2 Il Laboratorio può affidare in subappalto ad altri laboratori le prove per le quali non è accreditato. Le prove per le quali il Laboratorio è accreditato non sono affidate ad altri laboratori, salvo quanto previsto dall’Art. 8.3. I laboratori terzi sono valutati dal Laboratorio secondo la propria procedura interna di valutazione dei fornitori in conformità alla UNI CEI EN ISO/IEC 17025 tra quelli accreditati per la prova specifica; per prove particolari, per le quali non esistano laboratori accreditati o ricorrano esigenze tecniche specifiche, il Laboratorio può avvalersi anche di laboratori non accreditati per quella prova. Le prove in subappalto sono identificate come tali nell’All. 1 “Offerta analisi di laboratorio” con l’indicazione del laboratorio terzo mediante denominazione o numero di iscrizione nell’elenco regionale dei laboratori; il Cliente con l’accettazione dell’Offerta o con la Consegna del campione chiede che le prove in subappalto siano eseguite presso il laboratorio terzo indicato nel predetto All.1. Al momento dell’affidamento il Laboratorio verifica l’iscrizione e l’accreditamento del laboratorio terzo per la prova e la matrice specifiche, consultando le fonti pubbliche disponibili (banca dati ACCREDIA ed elenco regionale). Il Laboratorio non risponde delle variazioni dello stato di accreditamento successive all’affidamento delle prove, ferma restando per le prove in autocontrollo la ripetizione prevista dall’Art. 7.2. E’ onere del Cliente consultare direttamente le fonti pubbliche disponibili suindicate per verificare nel corso del rapporto lo stato di iscrizione e di accreditamento del laboratorio terzo. Il Cliente che necessiti di una prova in subappalto eseguita presso un laboratorio accreditato per quella prova, deve farne espressa richiesta a fronte della quale il Laboratorio formulerà/aggiornerà l’Offerta. Il Laboratorio può rendere disponibile nell’area riservata del Portale Clienti il Rapporto di Prova (RdP) emesso dal laboratorio terzo che è l’unico responsabile dei risultati in esso riportati. Quando nel RdP del Laboratorio sono riportati risultati delle prove in subappalto questi sono identificati come eseguiti presso altra struttura. La responsabilità del Laboratorio per le prove affidate in subappalto è limitata alla corretta trasmissione del Campione, delle informazioni fornite dal Cliente e alla trasmissione dei risultati."),
        ("8.3", "Affidamento eccezionale di prove accreditate: limitazioni di responsabilità del Laboratorio",
            "8.3 Solo in via eccezionale, per ragioni impreviste (ad esempio il guasto improvviso di un’apparecchiatura) che impediscano di eseguire una prova per la quale il Laboratorio è accreditato, previo assenso del Cliente il Laboratorio può affidare l’esecuzione della prova ad un laboratorio esterno accreditato per quella prova, di cui ha verificato la competenza. L’assenso da parte del Cliente può essere espresso con semplice e-mail che vale a tutti gli effetti come assenso scritto e non è richiesto alcun modulo specifico. In mancanza di assenso il Laboratorio è sollevato da ogni responsabilità per l’impossibilità di eseguire la prova."),
        ("9.1", "Oneri di controllo a carico del Cliente e limitazioni di responsabilità del Laboratorio",
            "9.1 Il Rapporto di Prova è emesso in formato elettronico con firma digitale, in unico esemplare conservato presso gli archivi informatici di MARE.A srl per 5 anni, ed è comunicato al Cliente mediante pubblicazione in formato .pdf nell’area riservata del Portale clienti, salvo diversa modalità di comunicazione espressamente indicata in Offerta; la pubblicazione costituisce consegna del Rapporto di Prova. Il Laboratorio invia un avviso di pubblicazione agli indirizzi e-mail comunicati dal Cliente; l’avviso ha funzione di cortesia e il mancato recapito, per qualunque causa, non incide sulla consegna né sui termini che ne decorrono. È onere del Cliente consultare periodicamente il Portale e prendere visione dei risultati, inclusi gli eventuali esiti sfavorevoli.\nIn caso di indisponibilità del Portale il Laboratorio trasmette i Rapporti di Prova agli indirizzi e-mail comunicati dai Clienti, con pari effetto di consegna (Art.9.8)."),
        ("9.2", "Limitazioni di responsabilità del Laboratorio per le informazioni fornite dal Cliente",
            "9.2 Per le informazioni fornite dal Cliente riportate nel Rapporto di Prova il Laboratorio declina ogni responsabilità anche ai sensi della UNI CEI EN ISO/IEC 17025."),
        ("9.4", "Tempi di consegna e limitazioni di responsabilità del Laboratorio",
            "9.4 I tempi di consegna dei risultati, salvo diverso accordo in Offerta e salvo impedimenti tecnici comunicati al Cliente, sono indicativamente:\n- 10 giorni lavorativi dalla Consegna del campione per le prove chimiche e microbiologiche eseguite dal Laboratorio, esclusa la prova per la Legionella;\n- 20 giorni lavorativi dalla Consegna del campione per la prova della Legionella e per tutte le prove affidate in subappalto a laboratori terzi.\nIl ritardo nella consegna dei risultati rispetto ai tempi indicativi suindicati non dà diritto a risarcimenti o riduzioni di prezzo, salvo dolo o colpa grave imputabili al Laboratorio."),
        ("9.8", "Onere di consultazione e archiviazione dei Rapporti di Prova a carico del Cliente; consegna via e-mail in caso di indisponibilità o cessazione del Portale Clienti",
            "9.8 La consultazione dello storico dei Rapporti di Prova nel Portale clienti è un servizio di cortesia e non un servizio di conservazione documentale. Il Cliente è tenuto a scaricare e archiviare presso di sé i Rapporti di Prova entro 30 giorni dalla pubblicazione, anche in adempimento dei propri obblighi di conservazione della documentazione di autocontrollo. Il Laboratorio non risponde di danni derivanti dall’indisponibilità, temporanea o definitiva, dello storico nel Portale Clienti.\nIn caso di indisponibilità o di cessazione, anche volontaria, del Portale Clienti il Laboratorio può trasmettere i Rapporti di Prova agli indirizzi e-mail comunicati dai Clienti, con pari effetto di consegna."),
        ("9.10", "Cessazione dell’accesso al Portale Clienti dopo l’interruzione del rapporto",
            "9.10 Con l’interruzione del rapporto l’accesso al portale sarà consentito per ulteriori 30 giorni, dopo di che il Cliente non avrà più accesso ai dati e documenti pubblicati nell’area riservata."),
        ("11.2", "Termini di contestazione dei risultati e limiti delle modalità di verifica",
            "11.2 Il Cliente che intenda contestare il risultato della prova lo comunica per iscritto entro 10 giorni dalla pubblicazione del Rapporto di Prova nel Portale clienti. Poiché il Laboratorio non è tenuto a conservare il Campione residuo oltre il termine delle prove, la verifica avviene sulla base delle registrazioni tecniche del Laboratorio (dati grezzi, controlli di qualità, tarature, tracciabilità); la ripetizione della prova sarà possibile solo se disponibile un residuo di campione. Decorso il termine suindicato la contestazione non è più ammessa."),
        ("13.1", "Limitazioni di responsabilità del Laboratorio per le prove in subappalto",
            "13.1 Il Laboratorio si impegna ad eseguire le prove in conformità ai metodi indicati e al proprio sistema di gestione accreditato, ed è responsabile per la conformità delle prove eseguite ai metodi indicati e per il rispetto del proprio sistema di gestione accreditato. Per le prove affidate in subappalto è responsabile esclusivamente il Laboratorio affidatario che ha materialmente eseguito la prova anche se il Rapporto di Prova consegnato al Cliente è emesso dal Laboratorio."),
        ("13.2", "Casi di esclusione della responsabilità del Laboratorio verso il Cliente e verso i terzi",
            "13.2 Il Laboratorio non è responsabile verso il Cliente e verso i terzi dei risultati indicati nei Rapporti di prova e non risponde neppure: a) dei risultati inesatti derivanti da informazioni incomplete o errate fornite dal Cliente, da Prelievo, conservazione o trasporto non conformi, o da scostamenti dichiarati ai sensi dell’Art. 6.4; b) dell’uso che il Cliente o terzi facciano dei risultati, incluse, a titolo esemplificativo e non esaustivo, le decisioni di immissione sul mercato, ritiro, richiamo, accettazione o rifiuto di forniture; c) delle valutazioni sul lotto o sul prodotto tratte dal Cliente o da terzi in relazione ai risultati delle prove eseguite sul Campione; d) dei ritardi dovuti a inadempimenti del Cliente o a cause di forza maggiore. Il Cliente che intenda tutelarsi contro perdite o danni propri e verso terzi, provvede alla stipula di apposita copertura assicurativa in proprio."),
        ("13.3", "Danno massimo risarcibile e manleva del Laboratorio",
            "13.3 Nei casi di responsabilità imputabile al Laboratorio il risarcimento è in ogni caso limitato al danno diretto e non può eccedere dieci volte il corrispettivo pagato per la prova che ha generato il danno, con un massimo di € 10.000,00 per evento; è esclusa la responsabilità per danni indiretti (es. lucro cessante, perdita di clientela o di immagine, perdita di chance) salvo dolo.\nIn ogni caso il Cliente manleva e tiene indenne il Laboratorio, i suoi dipendenti e collaboratori/consulenti da ogni pretesa di terzi - incluse le spese legali – derivante dall’uso dei Rapporti di Prova da parte del Cliente, da informazioni errate fornite dal Cliente, dalla violazione delle Condizioni e dalle ipotesi di cui al precedente punto 13.2."),
        ("14.2", "Sospensione delle prestazioni e dell’accesso al Portale Clienti in caso di ritardato pagamento",
            "14.2 I termini di pagamento sono indicati in Offerta; in caso di ritardo sono dovuti gli interessi moratori ai sensi del D.Lgs. 231/2002. Decorsi 30 giorni dalla scadenza di una fattura, anche se contestata, il Laboratorio può, anche ai sensi dell’art. 1460 c.c. e previo avviso al Cliente: a) sospendere l’accettazione di nuovi Campioni; b) sospendere la pubblicazione dei nuovi Rapporti di Prova, fatta eccezione per quelli con esiti sfavorevoli rilevanti per la sicurezza alimentare, che verranno comunque pubblicati nel Portale clienti; c) sospendere l’accesso al Portale clienti. I Rapporti di Prova già pubblicati prima della sospensione restano scaricabili dal Cliente per il termine di cui all’Art. 9.8.\nLe prestazioni e le funzioni del portale Clienti saranno riattivate a saldo avvenuto.\nIl Laboratorio non risponde dei ritardi o dei danni derivanti dalla sospensione."),
        ("14.3", "Inefficacia sospensiva delle contestazioni sull’obbligo di pagamento (solve et repete)",
            "14.3 Le eventuali contestazioni da parte del Cliente sui risultati indicati nei rapporti di prova non sospendono l’obbligo di pagamento per la prestazione eseguita (art. 1462 c.c.) pertanto il Laboratorio emetterà regolare fattura nei termini contrattualmente pattuiti e in caso di mancato pagamento potrà agire anche in via giudiziale nei confronti del Cliente per il recupero del credito vantato."),
        ("18.1", "Foro competente esclusivo",
            "18.1 Il contratto è regolato dalla legge italiana. Per qualsiasi controversia relativa alla validità, interpretazione, esecuzione o risoluzione del contratto è competente in via esclusiva il Foro di Rimini."),
    };
}
