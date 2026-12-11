# Proposta controlli: ricerca metodi, metodi nuovi e uso nel preventivo — definizione (09/12/2026)

Richiesta di Ludovico Zatterin (commerciale laboratorio). Analisi e proposta di Claude, decisioni di Mirko del 09/12/2026.
Stato: **realizzata il 09/12/2026**: punto 1; punto 3 (migrazione `ProposteControlliNeiPreventivi`); punto 2 (migrazione
`MetodiNuoviNelleProposte`).

## 0. Situazione di partenza
- **Proposta controlli** (`/Controlli`, permessi `controlli.proponi` / `controlli.approva`): metodi scelti da una tendina
  semplice, partenza da un controllo esistente («Modifica un controllo esistente»), controllo duplicati, nome con l'AI,
  regola «un solo laboratorio esterno per controllo». All'approvazione parte un'email a `Controlli:EmailResponsabili` e il
  controllo si crea a mano in ArcLab. La proposta non viene mai collegata al controllo creato: lo stato «Importato» dipende
  da una tabella ArcLab (`dbo.ImportDaLaboratorioAI`) che non esiste.
- **Metodi e controlli** (`/Metodi`, `metodi.consulta`): ricerca ricca (tutti i campi, distintivo «A» MARE.A, laboratorio
  esterno, «prendi i metodi da un controllo», tutti / almeno uno / esattamente), ma codice tutto dentro la pagina.
- **Preventivi analisi**: righe in fotografia; il tipo di riga «Proposta controllo» esiste ma non è usato; § dal laboratorio
  esterno del metodo; minimo per controllo (commesse attive, poi listino) con approvazione.
- **Laboratori esterni**: per i laboratori monitorati c'è il PDF dell'elenco prove ACCREDIA con il suo testo, lo stato e le
  prove sospese; non c'è un elenco prove a righe. La «Verifica metodi» vale solo per i metodi già in ArcLab.
- **Richieste a laboratori esterni**: parametro libero («nuovo»), senza matrice, accreditamento o legame con ACCREDIA.

## 1. Ricerca dei metodi come in Metodi e controlli (prima fase)
- La ricerca a suggerimenti di Metodi e controlli diventa un **modulo JavaScript condiviso** (`moduli/ricerca-metodi.js`)
  usato da entrambe le pagine: suggerimenti su tutti i campi (ID, riferimento, parametro, denominazione, sigla, metodo,
  dettagli, unità), distintivo «A» per l'accreditamento MARE.A e distintivo del laboratorio esterno, dettagli sotto.
- Lato server si riusa il catalogo che Proposta controlli già legge (`MetodiCatalogoAsync`), arricchito con
  accreditamento MARE.A, parametro e metodo; i dati di riga (denominazione, unità, cifre significative, costo, laboratorio)
  restano quelli della proposta.
- **Permessi** (decisione 1): in Proposta controlli la ricerca funziona con `controlli.proponi`, senza `metodi.consulta`.
- **Accorpare**: resta «Parti da un controllo» (precarica e diventa il controllo di partenza); in più
  **«Aggiungi i metodi di un altro controllo»**, ripetibile: unisce i metodi senza doppioni e annota nelle note da quali
  controlli vengono. Se un metodo porterebbe un secondo laboratorio esterno non viene aggiunto e lo si dice.
- Oltre al duplicato esatto (avviso al salvataggio, come oggi), sotto la tabella si segnalano i **controlli ArcLab che
  contengono già tutti i metodi scelti più altri**.
- Nessuna tabella nuova.

## 2. Metodi non ancora in ArcLab (terza fase)
- Riga «metodo nuovo» nella proposta, con: parametro, matrice, norma/metodo, laboratorio esterno (da ArcLab) **oppure
  metodo interno**, accreditato presso il laboratorio sì/no, riferimento ACCREDIA, unità di misura (facoltativa), costo
  proposto, note.
- **Metodo interno mai usato** (decisione 3): ammesso, con la scritta ben visibile «metodo interno da validare, non
  accreditato»; la proposta che lo contiene richiede l'**approvazione del responsabile di laboratorio** (`controlli.approva`).
- **Accreditato sì** (decisione 4) solo se scelto da una riga dell'elenco prove ACCREDIA del laboratorio (ricerca nel testo
  della revisione confermata, riusando il suggerimento di Verifica metodi); altrimenti «non accreditato». Si salvano il
  testo della riga e la revisione. Avvisi se il laboratorio è sospeso o la norma è tra le prove sospese. Con una revisione
  nuova la riga torna «da riverificare». Quando il metodo esiste in ArcLab lo prende in carico la Verifica metodi normale.
- **Segnalazione** (decisione 5): l'email di approvazione a `Controlli:EmailResponsabili` ha una sezione «Metodi da creare
  prima del controllo»; nel registro compare «n metodi da creare».
- **Richiesta al laboratorio** (decisione 6): dalla proposta con metodi nuovi esterni, pulsante «Crea richiesta al
  laboratorio esterno» che apre una richiesta precompilata in Richieste a laboratori esterni.
- Dati: colonne in più sulle righe della proposta, metodo ArcLab facoltativo (migrazione).

### Decisioni di Mirko del 09/12/2026 (prima della realizzazione del punto 2)
1. **Proposta approvata e poi modificata nei metodi** (righe aggiunte o tolte, costi, laboratorio, accreditamento) torna
   «Da approvare» e l'approvazione riparte. Correggere solo le note (o il nome) non toglie l'approvazione. Finché non è
   riapprovata non si usa in preventivi nuovi. I preventivi già fatti restano legati alla versione approvata
   (`DataVersioneProposta`) e non cambiano.
2. **Righe della proposta non cancellate**: colonna `Attiva`; al salvataggio si aggiornano le righe che restano, si inseriscono
   le nuove e si disattivano solo quelle tolte (niente copie). Tutte le letture vedono solo le righe attive.
3. **Versione approvata** (`controlli.Proposte.DataVersioneApprovata`): un preventivo si invia se ogni riga proposta è sulla
   versione approvata, anche se intanto la proposta è stata modificata; non si invia se una riga è presa da una versione
   diversa da quella approvata.
4. **Accreditamento dei metodi nuovi**: in subappalto solo dall'elenco ACCREDIA del laboratorio esterno, mai da MARE.A;
   per un metodo interno nuovo mai «accreditato» (decisione 3: «da validare, non accreditato»).

### Come è stato realizzato il punto 2 (09/12/2026)
- **Versione** della proposta = `DataUltimaModifica`, che ora cambia solo quando cambiano i metodi (non per note e nome,
  non per l'approvazione, non per l'abbinamento). All'approvazione `DataVersioneApprovata` = versione attuale. Per le proposte
  approvate prima di questa data la versione approvata è quella attuale. Regole pure in `Core/Offerte/RegoleProposteControllo.cs`.
- **Salvataggio** a righe: per ID riga (il modulo lo rimanda) o per metodo ArcLab; righe tolte con `Attiva = 0`; filtro
  globale EF sulle righe attive. Dal modulo si può chiedere solo Bozza o Da approvare; una proposta da riapprovare non
  torna in bozza.
- **Metodo nuovo** in Proposta controlli («Metodo non ancora in ArcLab»): parametro, matrice, norma/metodo, chi lo esegue
  (laboratorio ArcLab o interno), unità facoltativa, costo proposto, note; ✎ per correggerlo. Cifre significative e decimali
  si decidono quando il metodo si crea in ArcLab.
- **Elenco ACCREDIA**: ricerca nel testo della revisione confermata del laboratorio (Qualità › Laboratori esterni), con lo
  stesso confronto della Verifica metodi (spostato in `Core/Accreditamenti/MotoreRigheAccredia.cs`; la norma scritta per intero
  passa davanti). «Accreditato presso il laboratorio» solo scegliendo una riga; il server ricontrolla che la riga sia
  nell'elenco confermato di quel laboratorio. Avvisi: laboratorio sospeso, norma tra le prove sospese, laboratorio non
  monitorato, «da riverificare» se nel frattempo c'è una revisione nuova.
- **Registro**: «n da creare» e stato «Da riapprovare». **E-mail** di approvazione: sezione «Metodi da creare prima del
  controllo» con accreditamento, riga ACCREDIA e avvisi.
- **Richiesta al laboratorio**: «Crea richiesta al laboratorio esterno» (con `preventivi.gestione`) salva la proposta e apre
  Richieste a laboratori esterni con laboratorio, indirizzo dell'ultima richiesta e parametri precompilati.
- **Preventivi**: la riga proposta copia anche i metodi nuovi (senza ID ArcLab, costo proposto); «Accreditato» (MARE.A) solo
  per metodi ArcLab accreditati eseguiti da noi; in subappalto solo il §. Prezzo minimo con il costo proposto dei metodi
  nuovi. Invio e offerta definitiva solo con le righe sulla versione approvata. «Trasforma» elenca a parte i metodi nuovi.
- **Abbinamento** con metodi nuovi: si propongono i controlli che contengono tutti i metodi già esistenti e hanno lo stesso
  numero di metodi in tutto.
- Nota: dopo l'invio dell'e-mail la proposta è «Trasmesso» e non si modifica più (com'era); il ritorno a «Da approvare»
  riguarda quindi le proposte approvate rimaste «Approvato» (e-mail non partita).

## 3. Proposta usabile subito nel preventivo (seconda fase)
- In Preventivi analisi «Aggiungi proposta controllo», con il tipo di riga che esiste già; la riga copia i metodi della
  proposta. Nell'offerta: «ANALISI DI LABORATORIO — Nome (proposta P0012)».
  *(11/12/2026, Mirko: nei documenti per il cliente l'intestazione è «Analisi di laboratorio – Nome» senza codice, perché
  il controllo non è ancora in ArcLab; il codice P0012 resta nelle pagine interne. Vedi analisi-titoli-cliente-controlli.md §8.)*
- **Anche le bozze** (decisione 2), ma il preventivo **non si invia né si stampa in definitivo** finché la proposta non è
  approvata.
- Accreditamento e §: metodi esistenti come oggi; i metodi nuovi esterni hanno il laboratorio, quindi § e frase del
  laboratorio; mai «accreditati MARE.A». Metodi interni nuovi: «non accreditato».
- **Prezzo minimo**: somma dei costi dei metodi (esistenti dal listino ArcLab, nuovi dal costo proposto), calcolato dal
  server dalla proposta salvata. Sotto il minimo scatta l'approvazione esistente.
- **Abbinamento al controllo ArcLab**: «Abbina a un controllo ArcLab» nel registro, con proposta dei controlli che hanno
  esattamente gli stessi metodi creati dopo l'approvazione, oppure ID a mano. Si salvano ID, data e utente; la proposta
  diventa «Importato». Nei preventivi in Bozza o Da approvare la riga diventa «Controllo esistente» **solo con conferma,
  mostrando le differenze** (decisione 7); preventivi approvati, inviati o accettati non si toccano.
- Dati: 3 colonne sulla proposta (ID ArcLab abbinato, data, utente) e, decisione del 09/12/2026, `DataVersioneProposta`
  sulle righe del preventivo, per l'avviso «la proposta è cambiata dopo: aggiorna la riga».
- **Come è stato realizzato (09/12/2026)**:
  - «Aggiungi proposta controllo» in Preventivi analisi; la riga mostra «(proposta P0012)» e gli avvisi «non ancora
    approvata», «cambiata dopo · aggiorna la riga», «ora è il controllo ArcLab ID … · trasforma in controllo esistente».
  - Blocchi con proposta non approvata: niente stato «inviato»/«accettato», niente link di firma delle Condizioni con
    l'offerta; l'offerta PDF/Word esce con «BOZZA – NON VALIDA COME OFFERTA» in cima.
  - «Aggiorna la riga»: metodi nuovi dalla proposta; il prezzo cambia solo se era quello di listino.
  - «Trasforma»: conferma con metodi in più, in meno e cambiati; prezzo, sconto, quantità e nome della riga restano; l'ID
    della proposta resta sulla riga come traccia.
  - Le proposte non si raggruppano con altre righe (prima si trasformano).
  - Abbinamento: «Abbina a ArcLab» nel registro delle proposte approvate; proposti i controlli con esattamente gli stessi
    metodi, i più recenti prima (ArcLab non ha la data di creazione del controllo, quindi non si filtra per data).

## 3bis. Laboratori esterni (10/12/2026)
Nelle proposte e nei preventivi si possono scegliere solo laboratori esterni **Attivi e con Frase** in ArcLab; nei documenti
per il cliente il nome del laboratorio non compare mai (§ + Frase di ArcLab). Vedi
`definizione-laboratori-esterni-documenti-cliente.md`.

## 4. Ordine
1 → 3 → 2. Nella fase 3 la riga di preventivo è già pronta per i metodi nuovi, così la fase 2 non tocca i preventivi.
Migrazioni solo su `LaboratorioAI_Test`: una nella fase 3 (`ProposteControlliNeiPreventivi`), una nella fase 2
(`MetodiNuoviNelleProposte`).
