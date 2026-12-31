# Changelog

Il formato segue [Keep a Changelog](https://keepachangelog.com/it/1.1.0/).

## Presenze, fase 4b: calendario ferie e riservatezza del prospetto (19/11/2026)
- Nuova pagina `/Presenze/Ferie`: ferie e permessi di tutti i lavoratori, un blocco per mese come nel CALENDARIO Excel, con la riga «Assenti» (giorni con due o più persone fuori evidenziati) e filtro per sede. Le altre causali (malattia, L. 104, donazione sangue, seggio...) non compaiono mai. Link «Vedi chi è in ferie» da «Nuova assenza».
- Prospetto mensile: sulle righe dei colleghi chi non gestisce le presenze non vede più commenti, ore da giustificare, straordinario e totali; vede solo assenze, festività e chiusure. L'esportazione in Excel (contiene i commenti) è riservata a `presenze.gestisci`.
- Nuove regole `CalendarioFeriePresenze` (Core\Presenze, 16 test).

## Presenze, fase 4: prospetto mensile, riepilogo, calendario aziendale, esportazione Excel (19/11/2026)
- Nuova pagina `/Presenze/Prospetto`: il mese di tutti i lavoratori come il vecchio CALENDARIO (colori: FS/FE giallo, chiusure rosso, assenze nel colore del lavoratore, straordinario in rosso, ore non lavorate grigio corsivo; commento con il motivo al passaggio del mouse). Filtro per sede. Ognuno apre in modifica solo la propria riga.
- Pulsante «Esporta in Excel» (ClosedXML): stessa struttura del CALENDARIO, con totali di riga e di giorno e foglio Legenda. È una copia in lettura: i dati restano nel database.
- Nuova pagina `/Presenze/Riepilogo` (solo `presenze.gestisci`): totali del mese per lavoratore e chi è in sede adesso.
- Nuova pagina `/Presenze/Calendario`: festività e chiusure per tutte le sedi o per una sede, visibile a tutti; aggiungere e togliere voci è riservato a `presenze.gestisci`, con il motivo e la riga nel registro delle modifiche (prima e dopo).
- Le festività nazionali e i patroni si precaricano una volta sola per anno: se ne togli una non ricompare. Il registro delle modifiche non mostra la riga tecnica del precarico.
- Nuove regole `RegoleCalendarioPresenze` e `ProspettoPresenze` (Core\Presenze, 26 test).
- Menu Presenze: Prospetto mensile, Riepilogo presenze, Calendario aziendale.

## Presenze, fase 3: timbra, presenze del mese, correzioni (19/11/2026)
- Nuove pagine `/Presenze` (Timbra), `/Presenze/Mese` (Le mie presenze), giorno con correzione delle timbrature (motivo obbligatorio), `/Presenze/Assenza` (giornata intera o ore, anche su piu' giorni), `/Presenze/Registro`, `/Presenze/Lavoratori` (solo `presenze.gestisci`).
- Nuovo `ServizioPresenze` (Dati\Presenze), nuove regole `RegolePresenze` e `FusoPresenze` (Core\Presenze, 25 test): fuso orario Europe/Rome, ora legale, validazioni, assenze su piu' giorni.
- Il calendario aziendale si precarica da solo: festivita' nazionali (San Francesco dal 2026) e patroni (Cattolica 30 aprile, Pesaro 24 settembre).
- Timbrature e assenze non si cancellano: si annullano con il motivo, e ogni correzione va nel registro (solo in aggiunta).
- Menu: gruppo Presenze.

## Presenze, fase 2: tabelle e permessi (19/11/2026)
- Nuove entita' `SedeAziendale`, `Lavoratore`, `Timbratura`, `Assenza`, `GiornoCalendarioAziendale`, `ImpostazionePresenze`, `ModificaPresenze` (`Core\Entita\Presenze.cs`) e relative configurazioni nello schema `presenze` (`ConfigurazioniPresenze.cs`). Sedi Cattolica e Pesaro e inizio conteggi 1/1/2027 gia' inseriti.
- Permessi `presenze.timbra` (assegnato una volta sola a tutti i ruoli esistenti) e `presenze.gestisci` (da dare in "Utenti e ruoli" a Mirko e Vaccarini).
- Migrazioni `Presenze` (tabelle) e `PresenzeRegistroSoloAggiunta` (trigger: il registro delle modifiche non si puo' modificare ne' cancellare).
- Nessun accesso a ArcLab. Nessuna cancellazione fisica.

## Presenze, fase 1: motore di calcolo (19/11/2026)
- Nuovo motore di calcolo delle presenze in `LaboratorioAI.Core\Presenze` (nessun accesso al database): arrotondamento al quarto d'ora, coppie entrata/uscita con anomalie, ore da contratto, festivita' nazionali (San Francesco dal 2026), chiusure aziendali, straordinario, ore non lavorate, contenuto e colore delle celle del prospetto.
- Regole portate 1:1 dall'app di Vaccarini. Test: 335, di cui 272 generati chiamando il codice Python originale (260 giornate e 12 mesi interi).
- I residui di ferie e permessi non si gestiscono: li fornisce Contabilcoop.

## Limiti normativi: citazioni di righe di tabella (19/11/2026)
- `RegoleLimiti.CitazioneATratti`: i pezzi brevi che contengono una cifra non vengono piu' scartati. Una citazione con il valore sbagliato (es. "Antimonio | 5 | ug/l" contro "10") non risulta piu' presente nella fonte. Corretto il test `Citazione_RigaDiTabellaBreve` che falliva.
## Script per due postazioni, ufficio e portatile (06/11/2026)
- Il codice e' su GitHub (repository privato): si lavora con `git pull` / `git push`; vedi `LAVORARE_DA_DUE_POSTAZIONI.md`.
- Nuovi `scripts\PostazioneComune.ps1` (riconosce il PC dell'ufficio `PCMAREA01`), `scripts\Controlla-Ambiente.ps1` e `scripts\Controlla-Pubblicazione.ps1`.
- `Avvia_LaboratorioAI`, `Avvia_Portale`, `Avvia_Tracciato` (.ps1): usano la cartella in cui si trovano, impostano `ASPNETCORE_ENVIRONMENT=Development` e **non partono** se manca `appsettings.Development.json` o se `LaboratorioAI`, `ArcLab` o `Tracciabilita` puntano alla produzione. Sul portatile preimpostano la cartella Econorma locale e spengono il controllo ACCREDIA notturno.
- `Pubblica-Produzione`, `Pubblica-Portale`, `Pubblica-Tracciato` (.bat): si pubblica solo dal PC dell'ufficio e dopo aver controllato che il codice sia allineato a GitHub (altrimenti conferma scritta).
- `Ripristina-Produzione-13-10.bat` e `datapump_dati_locale_to_prod.ps1`: aggiunta una conferma scritta (possono rovinare la produzione); `pubblica_web.ps1` solo dal PC dell'ufficio.
- `Backup_Su_D.bat`, `Script-Database-Tracciato.bat`, `Crea-Collegamenti-Desktop-Tracciato.ps1`: percorso del progetto preso dalla posizione dello script; sul portatile non si crea il collegamento di pubblicazione.
- `scripts\estrai-andamento-clienti.ps1`: istanza locale `.\SQLEXPRESS` (vale su entrambi i PC).
- Nuovi `INIZIO-LAVORO.bat` e `FINE-LAVORO.bat` (script in `scripts\Inizio-Lavoro.ps1` e `Fine-Lavoro.ps1`): pull con controlli e proposta di aggiornare il database locale quando arrivano migrazioni; commit e push con blocco se ci sono password in chiaro, file di configurazione locali, database o file oltre 50 MB.
- `.gitignore`: ignorate le copie di backup delle configurazioni (`appsettings*.json.*`, come `appsettings.Development.json.prima-di-D`).

## Manualistica - primo documento generato in C# (11/11/2026)
- `ContestoGenerazione`: il porto in C# di `contesto()` di motore.js, riga per riga. Le regole non sono state reinterpretate — una differenza anche piccola fa uscire o sparire un paragrafo da un documento firmato, e non se ne accorgerebbe nessuno.
- `GeneratoreManualistica`: apre la revisione approvata, toglie i blocchi con la condizione falsa, scrive i campi e scioglie i controlli contenuto. Nell'ordine del motore: i blocchi per primi, perche' togliere un blocco dopo averlo compilato cancellerebbe un valore senza che si veda.
- Riusa `ControlliContenuto` del DVR (`Scrivi` conserva la formattazione, `Sciogli` toglie il controllo lasciando il contenuto): nessun codice OpenXml nuovo.
- **Tratta solo `CAMPO:` e `SE:`.** Un modello che usa `TESTO:`, `LISTA:`, `RIPETI:`, `SEZIONE:`, `FIRMA:` o `SPECIALE:` viene rifiutato dicendo quali, invece di uscire incompleto in silenzio. Oggi basta per i cartelli.
- Nella schermata della check list si sceglie un documento, si leggono gli avvisi e si scarica. Il documento non si salva da nessuna parte: cartella dei consegnati, PDF e invio sono il pezzo dopo.

## Manualistica - si compila la check list (10/11/2026)
- Schermata `Manualistica/Compila/{id}`: i sei passi, le domande di ciascuno rese secondo il tipo (tendina, si'/no, numero, data, testo, scelta multipla) e **il salvataggio a ogni risposta** — in sopralluogo non si preme «salva», e quello che si e' scritto non deve dipendere dal ricordarsene.
- Una riga per domanda in `man.ValoriCompilazione`: la risposta e' una sola e la seconda volta si sovrascrive. Risposta vuota = riga tolta: «non risposto» e «risposto con niente» sono la stessa cosa.
- Nei passi compaiono solo le voci che valgono per tutti i documenti. Quelle legate a un modello appartengono alla scheda di quel documento — la lettera al Responsabile, la scheda dell'archivio — e li' si compilano, con il contesto che dice quale modello e'.
- **Mancano gli editor dei blocchi ripetuti**: sedi, autorizzati, responsabili, archivi e caselle e-mail non si compilano ancora, e nei passi che li riguardano la schermata lo dice.

## Manualistica - le check list dei clienti, primo pezzo (10/11/2026)
- Nuovo `ServizioCompilazioni` e pagina «Manualistica → Check list dei clienti»: elenco delle check list e apertura di una nuova, da un cliente di ArcLab o a mano per un cliente che nei gestionali non c'e' ancora.
- I dati del cliente si **copiano** nella compilazione, non si rimandano ad ArcLab: i documenti si firmano e restano validi anni, e devono dire cosa il cliente era il giorno in cui sono stati fatti. Si riusa `DettaglioClienteAsync`, gia' scritto per i preventivi: nessuna query nuova su ArcLab, che resta in sola lettura.
- Restano da fare le sei schermate dei passi: questa pagina apre la compilazione, non la compila ancora.

## Manualistica - anche i campi di testo diventano domande (10/11/2026)
- L'estrazione legge ora tutti i `CAMPO:` dei modelli, non solo quelli con una tendina: i 71 campi di testo diventano domande, di tipo testo o data secondo il controllo contenuto.
- Nella pagina si **spengono** le domande il cui valore arriva da un'altra parte — il nome di un autorizzato, l'indirizzo di una sede, il prezzo nel contratto. Si fa una volta, una per una o in blocco, e resta: si spegne, non si cancella, perche' il campo nel modello c'e' ancora.
- **`Attivo` non si sovrascrive piu' alla rilettura dei modelli.** Prima ogni estrazione lo rimetteva a vero: la rassegna si sarebbe persa al primo ricaricamento di un modello, senza che nessuno se ne accorgesse.
- Le tre domande che governano e che compaiono anche nei modelli come testo — ore di conservazione, di formazione, di ripristino — non si leggono piu' dai modelli: le possiede `VociGovernanti` con il loro tipo e il valore predefinito.

## Manualistica - le domande che governano i documenti (10/11/2026)
- Nuovo `VociGovernanti`: le 22 domande che non stanno nei modelli perche' non scrivono niente — videosorveglianza, telecamera piscina, sala, piani, guardiano, capo chef, cinque finalita', tipi di backup, contratto — e che il motore legge per decidere quali documenti escono. Le crea `PopolamentoManualistica` al primo avvio, solo quelle che mancano: una voce gia' presente non si tocca, perche' potrebbe essere stata spostata o spenta a mano.
- I valori non sono scelti: sono quelli che `contesto()` confronta in motore.js. L'unico nostro e' `SOLO_VISIONE`, la quarta modalita' della videosorveglianza, che il motore riconosce per esclusione e non nomina mai — da concordare con Vaccarini.
- Le voci lette dai modelli passano a `Ordine` sopra il mille, cosi' dentro un passo si chiede «c'e' la videosorveglianza?» prima di «dov'e' il DVR?».
- Il quadro completo di cosa una compilazione deve contenere e' in `docs\Privacy\SPECIFICA_Checklist_Dati.md`.

## Manualistica - archivi, gestionali e caselle e-mail (10/11/2026)
- Otto tabelle nuove (migrazione `ArchiviGestionaliCaselle`): `man.ArchiviCompilazione` con `ArchiviAccessi`, `ArchiviInteressati`, `ArchiviCategorieDati`; `man.GestionaliCompilazione` con `man.ArchiviGestionali`; `man.CaselleEmailCompilazione` con `man.CaselleEmailFunzioni`. Completano i blocchi ripetuti: sedi, autorizzati e responsabili c'erano gia' dal 01/11.
- Una tabella sola per archivi cartacei e informatici, con il tipo come colonna: le domande che ci si fa sopra non distinguono fra carta e computer, e con due tabelle ogni ricerca andrebbe scritta due volte.
- Chi accede, categorie e gestionali sono righe, non caselle fisse. Il modello Word ne ha tre, tre, sei e due, ma e' lo spazio nella tabella, non una regola: un albergo con quattro gestionali li ha davvero. **Il generatore dovra' avvisare quando il documento ne stampa meno di quanti ce ne sono** — senza quell'avviso la scelta perderebbe dati in silenzio.
- I gestionali sono un'anagrafica del cliente, non un dato del PC: nessuno dei loro sei campi dipende dalla postazione, e lo stesso software sta spesso su piu' PC. Il consulente scrive PASSEPARTOUT una volta e lo spunta dove serve.
- Decisioni e motivi in `docs\Privacy\PROPOSTA_Blocchi_Ripetuti.md`.

## Manualistica - i passi della check list viaggiano con il codice (10/11/2026)
- Nuovo `PassiDecisi`: il passo di ciascuna delle 85 domande, dalla rassegna fatta sui 32 modelli approvati. Lo applica `ServizioVociChecklist` quando la domanda nasce, cosi' in produzione le domande nascono gia' al posto giusto e la rassegna non si rifa'.
- Si applica solo alla nascita: chi sposta un passo dalla pagina non se lo vede tornare indietro. Una domanda che nella tabella non c'e' nasce senza passo e compare nel filtro «senza passo» — voluto, perche' un campo nuovo va guardato da una persona.

## Manualistica - dizionario della check list dai modelli (05/11/2026)
- Nuovi `TendineModello` e `ServizioVociChecklist`: le voci delle tendine si leggono dalle revisioni approvate e popolano `man.VociChecklist` e `man.OpzioniVoce`. Pagina «Manualistica → Voci della check list»: si guarda l'anteprima, poi si scrive. Le voci scritte a mano dai consulenti non si toccano; quelle sparite dai modelli si spengono senza cancellarsi.
- **L'identita' di un campo segue il modo in cui il motore lo riempie.** Nelle lettere e negli archivi riempie per posizione (`fillPos`, chiave «TAG#n») e li' lo stesso tag ripetuto e' un campo diverso: nella scheda dell'archivio informatico «LUOGO DI CONSERVAZIONE» compare due volte, una per i dati sul PC — con «Cloud» — e una per quelli del gestionale — con «Server farm del gestionale». Dappertutto altrove riempie per tag (`fill`) e le occorrenze sono lo stesso campo, anche dentro le sedi del trattamento e gli elenchi delle misure di sicurezza, dove le righe del modello sono un prototipo che il motore duplica.
- I tre blocchi a posizione sono elencati per nome in `TendineModello`: si sanno solo leggendo il motore, e se il motore ne aggiunge uno va aggiunto li', come per il vocabolario dei marcatori. Sui 32 modelli: 85 domande con tendina e 618 voci, di cui 213 legate a un solo documento.
- Elenco delle domande nella stessa pagina: si vedono le voci di ciascuna, si assegna il passo della check list — l'unica cosa che dai modelli non si ricava — anche a piu' domande insieme, e un pulsante propone i passi mancanti dal nome del campo, da rivedere.
- `man.VociChecklist.Codice` da 60 a 80 caratteri (migrazione `CodiceVoceChecklist80`): il codice porta anche l'occorrenza.

## Manualistica - le tendine sono per modello (04/11/2026)
- `man.OpzioniVoce.IdModelloDocumento` (nullable; migrazione `OpzioniVocePerModello`): una voce di tendina vale per tutti i modelli o per uno solo.
- Motivo, verificato sui 32 modelli approvati: otto campi delle lettere di nomina hanno tendine diverse **per progetto**. Nella lettera alla web agency fra gli interessati c'e' «PROSPECT», in quella all'Experience fra i trattamenti ci sono «Parchi tematici» e «Strutture termali», nella Software house quelli informatici. Un dizionario unico avrebbe offerto a ogni lettera i trattamenti delle altre.
- Dei 148 campi dei modelli, 77 hanno una tendina e 71 sono testo libero.

## Anagrafica dei comuni (04/11/2026)
- Nuova tabella `app.Comuni` con l'elenco ISTAT: 7.904 comuni con provincia, regione, codice catastale e CAP. Serve a scrivere i luoghi sempre allo stesso modo nei documenti generati, invece di «Cattolica (RN)», «CATTOLICA» e «Cattolica (Rimini)» nello stesso pacchetto.
- I CAP stanno in `app.ComuniCap`, una riga per CAP: 8.570 righe. Con un solo CAP il campo si compila da se', con piu' di uno diventa una tendina (Rimini 4, Milano 42, Roma 82). Tabella figlia e non colonna, altrimenti Roma comparirebbe 82 volte nell'elenco dei comuni.
- Chiave vera: il codice ISTAT. Sei comuni hanno lo stesso nome in province diverse (Calliano, Castro, Peglio, Samone, San Teodoro), quindi negli elenchi il comune si mostra sempre con la sigla della provincia.
- L'elenco e' una risorsa incorporata (`Anagrafiche\comuni-istat.csv`): per aggiornarlo si sostituisce il file e si ricompila. Il popolamento si puo' rieseguire — aggiunge, corregge e spegne i soppressi, senza cancellare niente.
- Migrazione `Comuni` da creare e applicare.

## Manualistica - allineamento alla versione 23 del motore (04/11/2026)
- Dodici combinazioni di videosorveglianza e telecamera piscina, tutte ammesse (erano otto, con le altre impedite). Quando i due impianti si comportano in modo diverso la DPIA scrive una frase per impianto.
- `VocabolarioMarcatori`: nuove condizioni `VIDEO_VISIONE`, `PISCINA_VISIONE`, `VISIONE_DIRETTA`, `IMPIANTI_MISTI_REGISTRAZIONE`, `IMPIANTI_MISTI_VISIONE`; nuovi testi `DPIA_CONSERVAZIONE_IMPIANTO`, `DPIA_IMPIANTO_SOLA_VISIONE`, `DPIA_VISIONE_IMPIANTO`. Senza queste voci il controllo dei marcatori avrebbe rifiutato i modelli del 03/11.
- Trentaduesimo modello controllato `CARTA_RIEPILOGO`, con la condizione di servizio `NON_NEL_PACCHETTO`: versionato e approvato come gli altri, ma non consegnato come documento. Gli alias di riconoscimento dal nome del file vanno confrontati con il nome vero quando il file arriva.
- Confronto con il `motore.js` consegnato da Vaccarini il 04/11 (copia in `docs\Privacy\motore_v23.js`): il vocabolario è ora verificato sulla sorgente, non ricostruito. Tolta `DITTA_PIANI_RICEVE_NOMINATIVI`, che il motore non conosce: è una regola di inclusione del pacchetto, non una condizione dei modelli.
- `IMPEGNO_DITTA_PIANI` esce solo se è stata chiesta almeno una copia, come in `pacchetto()`.
- `ModelloDocumento.RichiedeMarcatori` (migrazione `ModelloRichiedeMarcatori`): distingue «questo file non ha marcatori perché non ne ha bisogno» da «questo file ha perso i controlli contenuto salvandolo». Falso per i modelli di servizio; il popolamento corregge anche le righe già inserite.
- Scelta del manuale in testa alla pagina dei modelli: la pagina non conosce più «PRIVACY» scritto nel codice, usa il primo tipo attivo e accetta `?tipo=`. Il caricamento entra nel manuale che si sta guardando, la selezione si azzera cambiando manuale, e piscine, legionellosi, HACCP e sicurezza compariranno da soli quando saranno a catalogo.
- Riconoscimento dal nome del file verificato sui 32 modelli del 04/11 (`docs\Privacy\FILE PRIVACY SLUG`): 32 su 32, nessuna ambiguità.

## Manualistica - impianto del modulo (01/11/2026)
- Nuovo schema `man`: 23 tabelle per la manualistica che i consulenti consegnano ai clienti (privacy come primo tipo; piscine, legionellosi, HACCP e sicurezza si aggiungono come dati, senza toccare lo schema).
- Modelli Word versionati nel database (`man.RevisioniModello`) con approvazione (02/11/2026: una firma, di chi ha il permesso di approvare; resta registrato chi ha caricato e chi ha approvato). Ogni documento prodotto resta legato alla revisione del modello con cui e' stato generato (`man.ManualiGeneratiRevisioni`).
- Scelta del modello per tipo, macro attivita' e regione (`CodiceAttivita`, `SiglaRegione`: null = vale per tutte).
- Check list configurabile con voci e opzioni; le voci scritte a mano possono entrare nelle tendine per le compilazioni successive e si disattivano quando sono superate, senza cancellarle.
- Nominativi dei lavoratori non richiesti e non salvati: solo qualifica e quantita'.
- Nuovi permessi `manualistica.consulta`, `manualistica.genera`, `manualistica.modelli.gestisci`, `manualistica.modelli.approva`, `manualistica.impostazioni`; nuova `AreaFunzionale.Manualistica`.
- Impostazioni in `app.Configurazioni`, documenti generati su cartella del server, pubblicazione al cliente tramite `log.RegistroDocumenti`: nessuna tabella nuova per cose che esistono gia'.
- Documenti di riferimento: `docs\Privacy\PROGETTO_Manualistica_Privacy.md`, `MODELLO_DATI_Manualistica.md`, `INVENTARIO_Motore_Manualistica.md`.
- Migrazione `Manualistica` da creare e applicare.

## Tracciato - ricette e lotti per data (25/10/2026)
- Nuove ricette con ingredienti che coprono piu categorie (matrici), con numero di lotti per fornitore.
- Pagina «Lotti da usare in un giorno»: per ogni fornitore attivo (consegne negli ultimi 90 giorni) gli ultimi lotti impegnati fino a quel giorno; esclusione manuale dei fornitori.
- Migrazione `RicetteIngredienti`: RicetteRighe.Etichetta e LottiPerFornitore, nuova tabella RicetteRigheCategorie.

## 2026-10-25 — Tracciato: matrice sul lotto
- Il lotto ha ora la propria matrice (`Lotto.IdCategoria`, nuova migrazione `LottoCategoria`): lo stesso articolo può arrivare in matrici diverse (es. farina 00 in silos o in sacchi) e la ricetta cerca i lotti per matrice. L'importazione la ricava dalla riga di Ordine; la scheda lotto la mostra.

## 2026-10-25 — Tracciato: importazione da Ordine, categorie e profili di controllo
- L'importazione legge la tabella Ordine (righe con lotto) invece di MAGAZZINO: categoria esatta da IDMatrice, scadenza dei lotti, giudizio e note di accettazione, controlli registrati (confezione, temperatura, prelievo, organolettico, certificati), unità di misura per riga.
- Le 114 matrici del vecchio programma diventano categorie; quelle con gli stessi controlli condividono un profilo di controllo (48 profili). I controlli «non richiesto» non entrano nel profilo.
- Nuovi comandi di sola lettura: `struttura`, `valori`, `controlli`. `azzera` cancella anche i profili.

## 2026-10-25 — Tracciato: consultazione lotti
- Nuove pagine per gli utenti d'azienda: elenco lotti con ricerca e filtro «solo in magazzino», scheda del lotto (arrivi e movimenti, giacenza = somma dei movimenti), rintracciabilità a monte e a valle (motore esistente). Solo lettura. Il gestore MARE.A vede un avviso, non i dati.

## [1.0.0] — non ancora rilasciata

### Fase 1 — Impianto

- Modello di dominio: utenti, ruoli, permessi, analisi AI, registro DVR,
  audit trail, sessioni portale, tentativi di accesso
- Contesto EF Core con schemi separati `sec`, `app`, `portale`, `log`
- Popolamento iniziale idempotente di ruoli e permessi
- Autenticazione tramite Entra ID
- Autorizzazione a permessi granulari con generazione automatica delle policy
- Provisioning automatico dell'utente al primo accesso
- Servizio di audit trail resiliente agli errori
- Layout applicativo e navigazione filtrata per permessi
- Sonda di stato su `/stato`
- Configurazione IIS con hosting in-process

### Fase 2 — Validazione e Consultazione

- Accesso in sola lettura ad ArcLab tramite Dapper, con query parametrizzate
- Elenco campioni da validare con semaforo di giacenza
- Dettaglio campione con prove, limiti, unità di misura e laboratori esterni
- Integrazione API Anthropic tramite HttpClient, senza dipendenze di terze parti
- Archiviazione delle analisi: ogni esecuzione è un record, nessuna sovrascrittura
- Recupero dell'analisi archiviata senza costo aggiuntivo
- Analisi massiva sequenziale con riuso dell'archivio e semaforo di sintesi
- Ricerca campioni con quattordici criteri combinabili
- Stato campione calcolato: in corso, certificato, spedito originale
- Ricerca certificati emessi con analisi a posteriori
- Pannello identificativi tecnici per diagnosi
- Frontend a moduli ES, senza pipeline di compilazione

### Fase 3 — Metodi, Commesse, Laboratori Esterni

- Ricerca bidirezionale metodi ↔ controlli con tre logiche di confronto
- Esplosione del controllo con accreditamento MARE.A, subappalto e stato del metodo
- Quadro dei prezzi sulle commesse in vigore, riservato agli utenti abilitati
- Ricerca commesse per tipologia, con filtri adattati al laboratorio o alla consulenza
- Esplosione delle commesse in campioni collegati o prestazioni erogate
- Scadenza delle prestazioni calcolata dalla durata di commessa, con evidenza dei ritardi
- Interrogazione dei laboratori esterni sulla data di analisi effettiva
- Riepilogo per laboratorio, matrice e metodo con conteggio delle certificate
- Esportazione in Excel su due fogli con formattazione e filtri automatici
- Gli importi commerciali sono filtrati lato server in base ai permessi

### Fase 4 — Portale Clienti

- Progetto separato, rilasciabile e proteggibile in modo indipendente
- Credenziali lette da ArcLab, mai duplicate nel sistema
- Confronto a tempo costante su impronte di lunghezza fissa
- Confronto eseguito anche per codici inesistenti, per non rivelare quali siano validi
- Risposta indistinguibile fra codice inesistente e credenziale errata
- Protezione da tentativi ripetuti, per codice cliente e per indirizzo
- Filtro Serilog che esclude le credenziali da ogni livello di log
- Sessioni su database con token opaco, revocabili singolarmente
- Pulizia periodica delle sessioni scadute
- Vincolo sul cliente applicato nelle query, non nell'interfaccia
- Dettaglio dei risultati analitici riservato all'accesso operatore, con avvertenza
- Lettura dell'indirizzo reale del visitatore dietro Cloudflare

### Fase 5 — DVR Legionellosi

- Compilazione dei controlli contenuto tramite DocumentFormat.OpenXml
- Riconoscimento per tag, etichetta o impronta delle opzioni di elenco
- Normalizzazione dei caratteri tipografici introdotti dalla correzione di Word
- Sezioni condizionate rimosse o sciolte secondo le caratteristiche della struttura
- Rimozione delle pagine rimaste vuote dopo l'esclusione delle sezioni
- Richiesta di ricostruzione dell'indice all'apertura del documento
- Scioglimento dei controlli nel documento consegnato
- Tabella del piano di campionamento popolata dai punti indicati
- Precaricamento dei dati anagrafici e dei punti di prelievo storici da ArcLab
- Generazione massiva in secondo piano con avanzamento interrogabile
- Registro dei documenti prodotti, con esito e operatore
- Funzione di ispezione dei modelli per verificare la corrispondenza dei campi

### Correzioni post-collaudo — Luglio 2026

- Risolto l'errore 500 su «Da Validare» e «Ricerca campioni»: la causa era
  una query EF Core non traducibile in `ServizioAnalisi.ArchivioAsync`
  (`GroupBy(...).Select(g => g.First())` con proprietà di navigazione).
  Riscritta selezionando la riga con `IdAnalisi` massimo per campione.
  Non era, come ipotizzato, un problema di versione SQL Server o di `STRING_AGG`.
- Sostituiti i due usi di `STRING_AGG` in `RepositoryCampioni.cs` con
  `FOR XML PATH`: uno per indipendenza dalla versione, l'altro perché
  `STRING_AGG(DISTINCT ...)` è sintassi non valida su ogni versione.
- «Da Validare» ora esclude anche i campioni con `AnalisiChiusa` impostata:
  aggiunto `ISNULL(ca.AnalisiChiusa, 0) = 0` alla query.
- Etichette di stato in Consultazione arricchite con icona (Certificato / In corso).
- I valori di legionella ora compaiono nei certificati. Scoperto che la costante
  `IdRigaMetodoDaEscludere = 18963`, documentata come «riga tecnica», corrisponde
  in realtà alla determinazione di legionella (IdMetodo 5381). `CompletoAsync`
  accetta ora `includiProveEscluse`: il certificato la richiede, mentre analisi AI
  e «Da Validare» mantengono l'esclusione. Formattazione con `>`/`<` già gestita
  da `ProvaCampione.ValoreFormattato`.

### Correzioni — Agosto 2026

- Taratura incubatori/celle/frigoriferi (Modulo 04-02): l'incertezza del campione
  di riferimento u(CR) è ora **interpolata** linearmente tra i due punti di
  certificato che racchiudono la temperatura di esercizio (prima: valore del punto
  più vicino), coerente con la correzione già interpolata. Rilevato confrontando la
  taratura di un frigorifero (esercizio 5 °C) con il foglio storico: al punto più
  vicino il motore usava l'incertezza del solo punto a 0 °C. Il set di riferimento
  di validazione resta uniforme a 0,06 come il foglio storico, quindi i casi VAL e
  i valori attesi non cambiano (validazione superata). Il Piano di Validazione
  Calcolo Incubatori va aggiornato (u(CR) interpolata) e ri-approvato dal RSQ.

### Fase 6 — DVR Piscine (integrazione componente)

- Componente DVR Piscine integrato nella soluzione: precompilazione da ArcLab
  (sola lettura), salvataggio della scheda sul database proprio con payload JSON
  (stile `AnalisiAi`), generazione del documento Word dal record salvato.
- Base normativa reale (in vigore): Accordo Stato-Regioni 16/1/2003, Tabella A;
  frequenze UNI 10637; metodi ISTISAN 07/11 (A.C. 2576 = aggiornamento futuro).
- Aggancio ArcLab alle analisi piscina già svolte tramite le matrici 213/214
  (`acqua di piscina - in vasca` / `- immissione in vasca`), con join
  `Campione → Lotto → commessa → Insediamento`, cliente via `Cod_Cliente`.
- `RepositoryPiscine` su Dapper e schema reale; entità `DvrPiscina` con migrazione
  `AggiuntaDvrPiscine`; permessi `piscine.genera` / `piscine.registro`;
  `AreaFunzionale.Piscine`; controller, vista, modulo ES, navigazione, registro.
- Scope del DVR: tecnico-sanitario sulla piscina, con rimando al DVR aziendale
  generale ex art. 28 d.lgs. 81/2008.
- Prossime estensioni: tabelle editabili parametri/punti/scadenzario con standard
  Tabella A riutilizzabile; rischio residuo calcolato dalle risposte.

### Manuale di autocontrollo piscine (in corso — dato unico, output multipli)

- Impostazione "documenti separati, dato unico": la stessa `SchedaPiscina`
  alimenterà DVR, Manuale di autocontrollo (ER) / Registro tecnico (Marche) e
  Regolamento interno. Estensione dei campi via payload JSON, senza migrazioni DB.
- Grado 1 — anagrafica estesa e classificazione: codice fiscale, sede legale e
  stagionalità (da ArcLab), ATECO, attività, periodo, gestore, anno di costruzione,
  categoria A/B/C, gruppo, autorizzazioni sanitaria/scarico, fonte di
  approvvigionamento; figure responsabile sicurezza bagnanti e assistente ai bagnanti.
- Grado 2 — impianti tecnologici per vasca: `VascaPiscina` estesa (forma, struttura,
  rivestimento, pompe, filtri/prefiltri, immissione/ripresa, ricircolo, riscaldamento,
  ricambio, sistema di dosaggio, principio attivo, sistema automatico di analisi);
  UI vasche riorganizzata a schede (card) per vasca.
- Prossimo passo: modelli Word tag-based (Manuale ER, Registro Marche, Regolamento)
  ottenuti "tag-izzando" i modelli reali esistenti, e pulsanti di generazione
  dedicati con gli stessi criteri di salvataggio (download + archivio + percorso).
- Variabili individuate e classificate in `docs/../Dizionario_Variabili_Manuale_Piscine.md`
  (nel repo di lavoro Piscine).

### Regolamento interno piscina (completato)

- Modello Word ottenuto "tag-izzando" il documento reale di MARE.A: loghi e
  formattazione preservati, valori sostituiti da segnaposto testuali.
- Generatore a sostituzione token (robusto ai run di Word), con archiviazione e
  nome file coerenti col DVR (download + copia in archivio + percorso mostrato).
- Conversione automatica della profondità in piedi (ft) a partire dai metri/cm.
- Righe dell'idromassaggio condizionate: compaiono solo se esiste una vasca di
  tipo "Idromassaggio" (campo Tipo reso menu a tendina nella card vasca).
- Endpoint `genera-regolamento`, pulsante dedicato, campi orario e ubicazione servizi.

### Manuale di autocontrollo — infrastruttura + strato 1 (intestazione ER)

- `OpzioniPiscine` estesa con i modelli del manuale per regione
  (`ManualeModelloEmiliaRomagna` / `ManualeModelloMarche`); il generatore sceglie
  il modello dalla regione dell'insediamento, preferendo quello presente su disco
  (fallback su ER finché il modello Marche non è pronto).
- `IGeneratorePiscine.GeneraManuale` + `GeneratorePiscine.GeneraManuale`
  (sostituzione token come il Regolamento) + `MappaManuale` (strato 1).
- Endpoint `api/piscine/genera-manuale/{id}`, pulsante "Genera Manuale" nella UI.
- Modello ER `Manuale_ER_Modello.docx` ottenuto tag-izzando il manuale reale
  (Hotel Love Boat): intestazione/dati generali, figure di responsabilità,
  classificazione e autorizzazioni, più il nome nell'intestazione di pagina.
  Verificato: zero residui del cliente, tutti i token si popolano.
- Strati successivi: blocco impianti per vasca, tabelle parametri/punti/
  scadenzario, variante Marche (Registro tecnico) e piano di autocontrollo.

### Manuale ER — correzioni da revisione (copertina, header, figure)

- Il generatore ora sostituisce i token anche in intestazioni e piè di pagina
  (prima solo nel corpo): la ragione sociale compare nell'intestazione di pagina.
- Copertina: tag-izzate le caselle di testo (nome + indirizzo + comune) che
  python-docx non vede; il corpo (comprese le textbox) è già coperto dal generatore.
- Figure di responsabilità su una sola riga con il nome intero, senza distinzione
  Nome/Cognome (coerente con la raccolta dati). «Datore di lavoro» è un campo
  dedicato (non più derivato dal gestore).
- Tolta l'«Edizione» (resta la revisione), sia in tabella sia nell'intestazione.
- Nuovo campo «Data dichiarazione responsabile» riportato nella dichiarazione.
- Corretto il rientro dal Registro: le analisi degli ultimi 5 anni vengono
  rilette da ArcLab all'apertura (non erano salvate nella scheda).

### Manuale ER — strato 2a: sezione vasche (DESCRIZIONE)

- Meccanismo per vasca: token distinti per vasca principale (`vp_`) e
  idromassaggio (`vi_`); il generatore assegna la prima vasca non-idro a `vp_` e
  la vasca idromassaggio a `vi_`.
- I campi tecnici del manuale erano menu a tendina di Word (content control a
  livello di cella): portati nella raccolta dati con le identiche opzioni.
  Card vasca estesa con Forma, Superficie, Variazione batimetrica, Attrezzature
  accessorie (a tendina), oltre a volume/profondità già presenti.
- Modello ER: blocchi DESCRIZIONE di vasca principale e idromassaggio tag-izzati
  (forma, superficie, volume, profondità, variazione, attrezzature).
- Corretta la tabella autorizzazione in «Caratteristiche tecniche»: la data ora
  è accanto a «del» (prima era in alto e restava «N.D.» letterale).
- Restano per lo strato 2b: impianto tecnico per vasca (pompe, filtri,
  riscaldamento, °T, ricircolo, ricambio…), circolazione (bocchette, sfioratoi,
  vasca di compenso), capienza, e la rimozione del blocco idromassaggio quando
  la vasca non è presente.

### Manuale ER — strato 2b (1/n): caratteristiche tecniche e vigilanza (pag. 31-32)

- Criterio confermato: ogni menù a tendina di Word diventa un campo della raccolta
  dati con le stesse opzioni (campo libero se non c'è tendina); i content control
  vengono scartati, il manuale resta solo testo.
- Nuovi campi (fieldset «Caratteristiche tecniche funzionali e vigilanza»):
  tipologia strutturale (1-4), tipo utilizzazione (A-F), contatore immissione,
  registrazione ingressi, caratteristica vasca (superficie e profondità),
  lati del bordo liberi, vigilanza bagnanti. Fonte di approvvigionamento ora
  riportata nel manuale.
- Rimossa la riga «N° di assistenti bagnanti» dalla capienza (ridondante con la
  sezione dedicata).
- Restano su pag. 32: sezione «Assistente bagnanti» (togliere il primo punto,
  scelte a tendina) e «Istruttori di nuoto» (aggiungere l'opzione «Sono presenti»);
  poi impianto tecnico vasca (37), circolazione (38) con cubatura vasca di
  compenso, idromassaggio (39) con la regola < 4 m³, e HACCP pH (44).

### Manuale ER — tag-izzazione completa (strati 2-3)

- Tutte le scelte a tendina di Word del manuale ER sono state spostate nella
  raccolta dati con le stesse opzioni; il documento generato contiene solo testo
  (nessun content control residuo). Coperto: caratteristiche tecniche e vigilanza,
  assistente bagnanti/istruttori, sezione vasche (descrizione, impianto tecnico,
  circolazione) per vasca principale e idromassaggio, HACCP (pericolo/azione/
  monitoraggio), sostanze chimiche, servizi igienici, docce, vaschette lavapiedi,
  pronto soccorso, accessi.
- Regola UNI 10637 sull'idromassaggio (< 4 m³ → sezione rimossa + frase rossa
  Montserrat 10 con spaziatura; ≥ 4 m³ → premessa rossa; assente → rimossa).
- Matrice pulizie: operazioni rese testo fisso, «addetto» come campo unico.
- Rimossi ~240 paragrafi vuoti che generavano pagine bianche.
- Correzioni codifica (`&lt;` → `<`) e grassetto sui valori di caratteristica vasca.
- Resta la variante Marche (Registro tecnico) sullo stesso impianto a token.

### Manuale ER — correzione «il file non si apre in Word»

- Causa: sostituendo alcuni content control **inline** era stato inserito un
  `<w:p>` dentro un altro `<w:p>` (paragrafi annidati, invalidi in OOXML). Word
  rifiuta di aprire; LibreOffice li tollera, per questo i controlli strutturali
  standard non lo evidenziavano.
- Modello ripulito (0 paragrafi annidati). Aggiunta rete di sicurezza nel
  generatore (`CorreggiParagrafiAnnidati`) che li corregge a ogni generazione.
- Rimozione sezione idromassaggio: eliminate anche le voci d'indice (PAGEREF)
  che restavano orfane (`RimuoviVociIndice`), altra causa di rifiuto da Word.
- Nome file download reso ASCII pulito (niente punti di «S.R.L.» che
  storpiavano il Content-Disposition).

### Variante Marche — Registro tecnico funzionale (DGR 1431/2013)

- Modello Sporting tag-izzato con gli stessi criteri dell'ER: intestazione,
  anagrafica, gestore/figure, classificazione, capienza, caratteristiche e
  impianto vasca, sostanze chimiche, ditte di manutenzione. Zero dati del
  cliente originale residui; documento solo testo.
- Campi condivisi con l'ER riusano gli stessi token (si compilano dalla scheda
  esistente). Campi specifici marchigiani (soglie 240 m²/160 cm, posti letto,
  immissione/ripresa, curva caratteristica, neutralizzante, sistema automatico,
  ditte manutenzione) hanno token dedicati `mar_`/`ditta_`, nuovi campi nel
  modello e nel form (fieldset «Dati specifici Marche»), e mappatura dedicata.
- Categoria in versione marchigiana; il generatore sceglie il modello dalla
  regione dell'insediamento. Tutte le tendine Word portate nella raccolta dati.

### Fase 7 — Prefatturazione (Tamponi in contratto, Non fatturare)

- **Tamponi in contratto**: traduzione in T-SQL (sola lettura) della logica di
  prefatturazione dei tamponi. Individua i tamponi fatturabili nel periodo con gli
  stessi criteri di ArcLab (scadenza incasso, non-fatturare, certificato non
  fatturato, vettore presente, campione non già fatturato) e aggancia, per
  insediamento, il contratto di consulenza HACCP con il n° tamponi inclusi.
  IdControllo 180/203/2513 con filtro controlli componibile (spunte + campo
  opzionale). Riepilogo per insediamento + dettaglio; Excel su due fogli.
- **Non fatturare**: campioni con `commessa.NonFatturare` attivo nel periodo.
  Doppio riepilogo per prelevatore e per ricevitore, ciascuno con riga «Totale
  generale»; entrambe le tabelle cliccabili per filtrare il dettaglio. Dettaglio
  con `commessa.PrezzoControllo` e flag contratto HACCP. Excel con colonna e foglio
  ricevitore, oltre a quello prelevatore.
- Permessi dedicati `prefatturato.tamponi` e `prefatturato.nonfatturare`; nuove
  aree di navigazione; controller, viste e moduli ES separati.

### Fase 7 — Estensioni su schede esistenti

- **Certificati emessi**: sotto ogni prova ora compaiono esecutore, numero del
  laboratorio esterno (`LabEsterno.NumeroAccredia`) e accreditamento del metodo
  (MARE.A `Metodo.Accreditato` / esterno via `labEstMetodo.AccrLabEsterno`,
  letto con `EXISTS`).
- **Laboratori Esterni**: aggiunto il filtro per numero lotto e l'indicazione
  «accreditato esterno» a video (badge) e in Excel (colonna dedicata).
- **Consultazione**: filtri prelevatore e ricevitore; colonne prezzo, IdControllo
  e prelevatore; tabella per singola prova negli identificativi tecnici
  (accreditamento interno/esterno, IdProva, IdRigaMetodo), attivabile sia dalla
  maschera sia cliccando il campione nell'elenco.
- **Totali delle card sempre completi** su tutte le schede: dove il dettaglio a
  video è limitato, i totali sono calcolati lato server sull'intera selezione
  (Consultazione: `TotaliRicercaAsync`) o sull'estrazione completa.
- **IdControllo** mostrato accanto al nome del controllo (Tamponi, Non fatturare)
  e messaggio «Elenco troncato» arricchito con il numero di righe mostrate.
- **Launcher desktop** (`Avvia_LaboratorioAI.bat` / `.ps1`): avvia il server se
  non è già attivo (sonda `/stato`) e apre `http://localhost:5080` nel browser.

### Fase 8 — Strumenti (tarature) e Monitoraggio TempLog (agosto 2026)

- **Nutrizionali**: archivio materie prime (import USDA/CREA/CNF, import AI da
  scheda tecnica PDF), Ricette con calcolo in tempo reale, rapporto, verifica AI.
- **Taratura termometri / incubatori / mappatura / bilance** (moduli 04-01,
  04-02, 04-03, 45): motori di calcolo validati contro i fogli storici con test
  xUnit, rapporti PDF/Word, validazione del calcolo con registro e avviso di
  scadenza, analisi AI anti-errore archivio-first, funzione «duplica».
- **Bilance**: budget EURAMET cg-18, pesiere condivise, rapporto a due pagine con
  grafico e note esplicative; termometro di riferimento selezionabile da ArcLab.
- **Piani di validazione delle formule** (docx) per bilance e mappatura, in
  `docs/Validazione`, con formule allineate al codice.
- **Monitoraggio TempLog Econorma**: lettura del file notturno `.xls`
  (ExcelDataReader), limiti di taratura letti da ArcLab in sola lettura tramite
  mappatura canale→sonda→`PianoInterventi` TARATURA; evidenziazione escursioni
  rosso/blu; tabella «valori per orario»; monitor con grafici interattivi per
  canale (tooltip con ora, valore e limite superato); report escursioni Excel/PDF;
  export sonde ArcLab con data ultima sincronizzazione; **validazione umana**
  (Conforme/Dubbio/Non conforme) singola e multipla con registro. I dati non
  vengono mai alterati (a differenza della macro Econorma originale).
- **Menù per macroaree**: Laboratorio, Manualistica, Nutrizionali, Strumenti.
- Nuovi schemi SQL: `nutrizionale`, `taratura`, `incubatori`, `mappatura`,
  `bilance`, `templog`. Nuovi permessi: `templog.esegui`, `templog.mappatura`,
  `templog.validazione` (oltre a quelli dei moduli strumenti).

### Fase 9 — Scadenziario tarature ed etichette (agosto 2026)

- **Scadenziario tarature strumenti interni** (sola lettura ArcLab): piani
  `IdAttività` 25/26, ultima taratura da `MAX(SchedeIntervento.DataInt)` per piano,
  scadenza = ultima + `FreqGiorni`, apparecchiature in uso; raggruppamento per tipo
  (Termometri; Incubatori/Termostati/Stufe; Frigoriferi/Congelatori; Altro).
- **Archivio termometri clienti (esterni)**: import dal foglio «2011-2026»
  (ExcelDataReader), solo tarature correnti (righe RINNOVATO/DISMESSO escluse);
  flag `Fatturato` dalla colonna «Fatt», filtro «da fatturare», selezione cliente
  da ArcLab, pulsante «svuota archivio importato». Le tarature dei termometri
  cliente eseguite nel modulo Taratura confluiscono nell'elenco esterni.
- **Etichette termometro** generate dal modulo Taratura: Excel nel formato del
  blocchetto storico (foglio 2020), con sfondo colorato ciclico per anno di
  taratura (rosso mattone, azzurro, blu, verde, arancione, viola) e testo a
  contrasto; date scritte come testo per evitare il troncamento.
- Rinominato il modulo TempLog in **«Monitoraggio Econorma»** (intestazione
  «Visore Dati Econorma»); allineati i nomi dei file esportati.
- Nuovo schema SQL `tarature` (tabella `TermometriEsterni`). Nuovi permessi:
  `scadenziario.visualizza`, `scadenziario.gestione`.

### Fase 10 — Accettazione, Proposta controlli, esterni non ricertificati (agosto 2026)

- **Accettazione** (schema `app`, staging): maschera ottimizzata per smartphone con
  sezioni «accessorie» apribili (registro accettazioni, verbale, dati facoltativi);
  insediamento con città, commesse per insediamento con prezzo, prelevatori/ricevitori
  attivi, tecniche/imballaggi, esploso del controllo, procedura automatica dalla
  matrice, laboratorio esterno automatico, luogo prelievo. **Verbale di prelievo
  con numero interno `VP-NNNNNN`** (contatore atomico `UPDLOCK, HOLDLOCK`,
  modificabile). Data/ora ricezione attribuita alla sincronizzazione (non
  compilabile). PDF: richiesta analisi e catena di custodia (lab esterno),
  etichetta campione/lotto e scheda ricezione (campione). Verifica di importabilità.
  La generazione del `CodLotto` e l'import in ArcLab **restano a Palomar**: nota di
  mappatura XML→tabelle consegnata (`docs/Accettazione/`).
- **Certificati esterni Non Ricertificati** («Solo esterni»): confronto tra i
  certificati esterni presenti sul portale (`[Marea].dbo.Entries` via `IDCliente`
  → `Clienti`) e i certificati interni; elenca i campioni con certificato esterno
  ma senza ricertificazione MARE.A (originale spedito), con stato di fatturazione;
  export Excel. Schema `app`, `AreaFunzionale.SoloEsterni = 18`,
  permesso `soloesterni.visualizza`.
- **Proposta controlli** (schema `app`, staging): catalogo dei metodi attivi
  (`ProceduraMetodo.Attivo` ↔ `metodo`), prezzo sommato automaticamente, regola del
  **lab esterno unico**, verifica **duplicati** (stesso insieme distinto di metodi)
  con popup, **proposta del nome via AI** con le sigle di `Sigla_Metodo`, **modifica
  di un controllo esistente** (ricerca per nome o `IdControllo`, precarica le righe)
  con guardia server-side sul riutilizzo del nome, validazione di `Arrotonda`
  (cifre significative) e `MaxDecimali`. Genera **XML per import supervisionato**:
  nessuna scrittura diretta in ArcLab. `AreaFunzionale.Controlli = 19`, permessi
  `controlli.proponi` / `controlli.approva`.
- **Stato «Spedito originale»** in Consultazione e Laboratori esterni: quando il
  certificato esterno è sul portale (Marea `Entries`) ma manca la ricertificazione
  interna, lo stato diventa *Spedito originale*, con filtro dedicato. Distingue il
  ritardo (IdCertificato nullo, nessun esterno) dal spedito-l'originale (esterno
  presente e non ricertificato). Realizzato con una **CTE su Marea + LEFT JOIN**
  (`CteEstPortale`/`JoinEstPortale` in `CostantiArcLab`) per evitare il timeout
  (error −2) delle EXISTS correlate per riga; confronto cross-collation con
  `COLLATE DATABASE_DEFAULT`.
- **Schede di variabilità dei manuali** (docx): metodologia di apprendimento delle
  parti fisse/variabili/condizionali applicata a DVR Sicurezza e Manuale HACCP
  (`docs/Validazione/Modelli_Studio_Manuali/`), inviate ai consulenti per la
  calibrazione. Base per il futuro modello dati + template.
- **Contatore interno riusato** per il numero di verbale (rinuncia alla generazione
  del `CodLotto`, lasciata a Palomar).
- **Ricerca errori** (nuova pagina in area Laboratorio, sola lettura ArcLab): quattro
  verifiche diagnostiche con export Excel — doppioni di parametro sui rapporti di
  prova (selezione anni, esclusi microbiologici, eccezione valore energetico 236),
  metodi attivi senza `Cifre_significative`/`Decimali_Max`, metodi con margine
  `CostoMetodoEuro`/`CostoAnoi` sotto soglia % impostabile (o negativo), metodi doppi
  per stesso `IdParametro` + `DettagliMetodo` + `RifMetodo` (al netto di spazi e
  maiuscole/minuscole); **lotti senza ricevitore** e **senza vettore** (per anno di
  ricezione); **coerenza di categoria prelevatore/vettore** (decisa dai nomi:
  interno vs cliente/terza parte devono coincidere; se il prelevatore è cliente/terza
  parte il verbale `Lotto.BuonoPrelievo` non deve esserci); **campioni «chiusi» non
  pronti alla stampa** (`Campione.AnalisiChiusa` = Sì ma con prove senza
  `VerificaValore`, senza `DataInizioProva`/`DataFineProva`, o rigametodo senza
  `Arrotonda`/`MaxDecimali`), con ricerca per data (Lotto.DataRic) o per singolo
  lotto/campione. In cima alla pagina un **cruscotto** con spunte per eseguire i
  controlli selezionati (riepilogo con semafori e «Apri» che apre e lancia la sezione
  di dettaglio) e **«Esporta tutto»** in un unico Excel con un foglio per controllo.
  Permesso `ricercaerrori.visualizza`, area 21; nessuna nuova tabella (permesso
  popolato all'avvio).
- **Audit trail esteso a tutti i moduli operatore**: le chiamate `IServizioAudit.
  RegistraAsync` sono state aggiunte (oltre a DVR/Laboratori esterni/Tamponi già
  coperti) ad Accettazione (salva/elimina/tracciato/PDF), Proposta controlli
  (salva/elimina/XML), Certificati esterni Non Ricertificati e Non fatturare
  (export), Piscine (salva/DVR/regolamento/manuale), Taratura/Incubatori/Mappatura/
  Bilance (salva/validazione/analisi AI), Monitoraggio Econorma (validazioni/
  mappatura), Da Validare (analisi AI singola e massiva), Scadenziario (salva/
  elimina/svuota/import), Materie prime (import/estrazione AI/salva/elimina) e
  Ricette (salva/verifica AI). Ogni voce registra utente, IP, area, azione, esito,
  dettaglio JSON e versione dell'app. Aggiunta l'area funzionale `Mappatura = 20`.

### Consultazione — Esporta risultati (RDP) (agosto 2026)

- Nuovo export **«Esporta risultati (RDP)»** in Ricerca campioni: i risultati completi
  come sul rapporto di prova, **una riga per prova** (con eventuali sotto-righe
  analita), sui campioni filtrati e **solo certificati**. Traduzione in T-SQL della
  storica query Access del rapporto (`IIf`→`CASE`, `&`→`CONCAT`, `maggioredi=-1`→`<>0`),
  con `certificato` in INNER JOIN; riusa gli stessi filtri di ricerca (`ComponiFiltri`)
  e la CTE portale. Passthrough dinamico: le colonne del SELECT diventano le colonne
  del foglio (`IEsportatoreRisultatiRdp`). Colonne: n° certificato/data, cliente,
  insediamento, n° ricezione, denominazione/matrice, **punto campionato**, date e
  temperature, prelevatore/verbale; per prova: parametro/denominazione, **risultato**
  con segno, unità, limiti di fiducia, analita e relativi limiti, metodo/rif. biblio,
  **accreditamento** (asterisco), responsabile, date prova, laboratorio esterno.

### Nutrizionali — Scheda di verifica per il committente (agosto 2026)

- Il **rapporto nutrizionale** diventa anche **scheda di verifica dati**: include la
  tabella **ingredienti** (denominazione, quantità kg, %, **fonte dei valori** con
  riferimento/URL) e una **clausola di responsabilità** (`TestiRapportoNutrizionale.
  ClausolaResponsabilita`) con cui il committente, usando i dati per l'etichettatura,
  si assume la verifica della corretta trascrizione di ricetta/quantità e dell'idoneità
  delle fonti; per dubbi deve contattare il laboratorio. Obiettivo: condividere il
  rischio di errore con il cliente.
- Il rapporto è ora esportabile anche in **Excel** (oltre a PDF/Word): stessa scheda
  con ingredienti/fonti/clausola. Nuovo pulsante «Rapporto Excel» in Ricette.

### Note di schema ArcLab consolidate

- `CodLotto`/`CodCampione` sono testo: confronto con interi via `TRY_CONVERT(int, …)`.
- **Scadenziario**: «UltimiInterventi» (query Access) = `MAX(SchedeIntervento.DataInt)`
  per `IdPianoInt`; attività di taratura = `IdAttività` 25/26.
- **TempLog / Econorma**: la sonda ha in `apparecchiature.Associato1` il testo
  dell'ambiente con «Cod: <IdApparecchio>»; i limiti stanno nel `PianoInterventi`
  dell'ambiente con `NomePiano` «TARATURA» (mai «MAPPATURA»); `NonInUso` è `bit`.
- Prelevatore: `Campione.IdPrelevatore → mansione (IdAttività = 1) → Organico`.
  Ricevitore: `Lotto.IdRicevitore → mansione (IdAttività = 2) → Organico`.
- Contratto HACCP: commessa `IdTipoCommessa = 5`, `DescrIncarico LIKE
  'Gestione ed assistenza autocontrol%HACCP%'` (una «l» per il refuso
  «autocontrolo»), con prestazioni presenti; n° tamponi = `DurataPres`.

### Certificati esterni — nome per Palomar (30/09/2026)

- Nuovo formato del nome, concordato con Palomar:
  `GG-MM-AA-lotto-campione-idInsediamento-cliente-prodotto-matrice-idMatrice-EST-LAB-idLabEsterno-RdP-(AVV|STD)`.
  `idMatrice` (`Campione.IdMatrice`) e `idLabEsterno` (`rigametodo.IdLabEsterno` delle prove del
  campione, scelto per sigla del PDF o perché unico) servono a Palomar per il caricamento sul portale.
  Se non determinabili il nome contiene `IDMATRICE`/`IDLAB`: il salvataggio viene rifiutato finché
  non si sostituiscono.
- La data del nome (e della sottocartella di archivio) è la **data di ricezione** del campione,
  non più quella di emissione: l'anno coincide con quello del lotto (aggancio portale a cavallo d'anno).
  La data di emissione resta quella registrata come `DataCertificato` per l'import in ArcLab.
- Aggancio del campione ArcLab per lotto/campione vincolato al lotto ricevuto **entro la data di
  emissione** (il più vicino): evita di agganciare lo stesso numero di lotto dell'anno successivo
  (cliente sbagliato → portale sbagliato). Se la data non c'è o non torna, ripiego sul più recente con avviso.
- **Ogni `-` nel nome è un separatore** (15 campi fissi): nel testo libero (cliente, prodotto,
  matrice) trattini e barre diventano spazi, nell'RdP diventano `_` (`2604327-001` → `2604327_001`,
  solo nel nome file). Confermato con Palomar.
- **Sigle laboratori esterni in Amministrazione** (tabella `certificati.SigleLaboratoriEsterni`,
  migrazione `SigleLaboratoriEsterni`): una riga per `LabEsterno` ArcLab con sigla e parole chiave
  per riconoscerlo nel PDF. La sigla nel nome ora si prende dalla tabella per l'`idLabEsterno`
  agganciato; se manca, sigla provvisoria + avviso. Il dizionario nel codice resta solo come proposta.
- `Pubblica-Produzione.ps1`: esclusi dalla copia (e dal ripristino) solo gli `appsettings*.json`;
  prima erano esclusi tutti i `.json`, compresi `deps.json`/`runtimeconfig.json` generati dalla
  compilazione, che in produzione restavano vecchi.

### Offerte e Ordini di Accettazione allineati alle Condizioni Rev. 19 (30/09/2026)

Principio: nei documenti per il cliente nessun impegno non richiesto da legge, norma o accreditamento
(l'Offerta prevale sulle Condizioni, Art. 2.4).
- **Offerta** (Word e PDF, testi condivisi in `TestiOfferta.cs`): "Il nostro lavoro" riscritto senza
  promesse (tempi, reperibilità festiva, "valide in sede giuridica", "partner accreditati"); n. ACCREDIA
  corretto in **00729 L** (era 0947L); richiamo alle Condizioni senza "tempi di consegna"/"campionamento";
  validità coerente con l'Art. 3.3; seconda firma di **approvazione specifica** (artt. 1341-1342 c.c.)
  stampata solo con Condizioni ad articoli numerati (Rev. 19+); piè di pagina "Offerta N. … – Pagina X di Y".
- **Subappalto** (Offerta e Ordine): mai più l'id interno ArcLab del laboratorio (es. "n° 1403269539");
  frase ArcLab o nome del laboratorio + "prova in subappalto, non accreditata dal Laboratorio" (Art. 8.2).
- **Ordine di Accettazione** (Word e PDF): "Accettazione n." al posto di "Riferimento lotto n."; recapiti
  come destinatari di avvisi di cortesia; riquadri allineati al nuovo Allegato A (24 ore dalla
  pubblicazione, prezzo comunicato, autocontrollo non dichiarato, verbale di prelievo sostituito);
  allegato tecnico con **Autocontrollo** (`Campione.Escludi_statistica`, query tollerante) e **Prelievo
  eseguito da** (prelevatore ArcLab), priorità solo se urgente; prove identiche raggruppate
  ("Salmonella spp. (5 aliquote)"); piè di pagina "Mod. Acc. … – Accettazione n. … – Pagina X di Y".

### Navigazione, ricerca e verifica metodi (01/10/2026)

- **Menu e pagina principale da un'unica definizione** (`Navigazione/MenuApplicazione.cs`): il menu in
  testata e le schede della Home sono generati dalla stessa lista, quindi una pagina nuova compare in
  entrambi. Gruppi: **Laboratorio Operatori**, **Laboratorio Servizi** (Prelievo vocale, Proposta controlli,
  Preventivi), **Laboratorio Ricerche**, Manualistica, Nutrizionali,
  Strumenti, **Monitor Econorma** (con "Monitoraggio Econorma", spostato da Strumenti), Amministrazione.
  Pulsante **Home** in testata.
- **Caselle azzerabili** (`js/campi-azzerabili.js`, caricato da `_Layout`): × per svuotare il singolo
  campo nei filtri (`.griglia-filtri`, `input[type=search]`, `data-azzerabile`).
- **Consultazione**: filtro **Id controllo** (prevale sulla scelta per nome); l'elenco dei controlli mostra
  anche l'Id.
- **Verifica metodi laboratori esterni**: il nome del parametro è `Metodo.DettagliMetodo` (come nel
  Rapporto di Prova; ripiego su `Parametro.NomeParametro`), il riferimento resta `Metodo.RifBiblio`; il
  suggerimento della riga ACCREDIA usa anche il nome del parametro (peso 25%).

### Emissione massiva Ordini di Accettazione e registro di controllo Palomar (01/10/2026)

- **Registro di controllo** `log.RegistroDocumenti` (append-only, migrazione `RegistroDocumenti`): una riga
  per ogni Ordine di Accettazione emesso e ogni certificato esterno salvato, con esito
  **OK / Parziale / Errore / Non pronto / Già emesso**, messaggio, file d'origine, archivio e Palomar, e
  verifica che il file sia davvero nella cartella Palomar (esistenza + dimensione).
  Servizio `ServizioRegistroDocumenti`.
- **Ordini di Accettazione**: emissione **massiva** (lotti spuntati, oppure tutti i pronti non emessi del
  periodo); ogni PDF è archiviato e **copiato nella cartella di prelievo Palomar** (nuova impostazione
  `OrdineAccettazione.CartellaPalomar`), con stato di consegna sul lotto (Inviato / NON in Palomar) e
  pulsante **Riprova Palomar**. Riquadro con l'esito dell'ultima emissione e sezione **Registro** con filtro
  "solo problemi". Il vecchio "Genera schedulati" è sostituito (endpoint mantenuto, stessa logica).
- **Certificati esterni**: ogni salvataggio è registrato; se il file non risulta in Palomar l'originale
  resta nella cartella di arrivo (si può ritentare) e l'esito è "Parziale"; "Parziale" anche se l'originale
  non si sposta in `processati`. Sezione **Registro** con il conteggio dei PDF ancora in arrivo.
- **Mail di riepilogo** agli indirizzi di `OrdineAccettazione.EmailErrori` (ora usati anche per i certificati
  esterni) quando un'esecuzione ha errori o file non consegnati: a fine emissione massiva / "Salva tutti",
  subito per il salvataggio singolo.
- **Correzione PDF Ordine di Accettazione** (errore 500 "'Rectangle' must not be null here"): la doppia riga
  tra un campione e l'altro era un paragrafo vuoto con bordi, che PDFsharp/MigraDoc 6.1 non sa impaginare
  quando cade in fondo alla pagina. Ora è una tabella di una riga; il riquadro delle condizioni è diviso in
  una riga per blocco, così può proseguire sulla pagina successiva.

### Rapportini di consulenza — fase 1 (04/10/2026)

- Nuova pagina **Laboratorio Servizi → Rapportini di consulenza** (`/Rapportini`): il consulente compila al
  sopralluogo cliente, insediamento, data, consulente (Organico ArcLab, ricordato per utente), commessa di
  consulenza facoltativa (tutte, attive e non attive), voce di fattura (proposta dalla commessa o scelta),
  descrizione per la fattura (max 250 caratteri, con le frasi già usate), ore, luogo, importo a corpo o
  tariffa × ore, fatturazione a ore / a consuntivo / convenzione, contratto prepagato (ultimo scalo e ore
  residue).
- PDF "Rapporto di intervento di consulenza" su carta intestata; invio = copia verificata nella cartella
  Palomar (`Rapportini.CartellaPalomar`) + archivio (`Rapportini.CartellaOutput`) + registro di controllo e
  mail di riepilogo se non arriva.
- Gestione (permesso `rapportini.gestione`): contestazione, correzione dell'importo con motivo, conferma
  singola o multipla (convenzione e prepagato diventano "Rendicontato"), annullamento senza cancellazione.
- Schema `cons` (migrazione `Rapportini`): `Rapportini`, `ConsulentiUtenti`, `VociIncarico` (fasce
  ID_Tipo_Incarico → voce, con 159–183 = FON corretto e 118–119 senza voce).
- Permessi nuovi: `rapportini.compila`, `rapportini.gestione` (l'amministratore li riceve in automatico).

### Statistiche — temperatura di prelievo (05/10/2026)

- Nuova colonna **Temp. prelievo** (`Campione.TempPrelievo`) nella tabella a video e nell'Excel, subito dopo
  la data di prelievo (nell'Excel dopo il punto di prelievo). Nell'Excel il valore è un numero quando è
  leggibile come tale (anche con la virgola), altrimenti resta il testo registrato in ArcLab.

### Rapportini di consulenza — modello MOD. CF 05 e documentazione di riferimento (05/10/2026)

- PDF allineato al modello approvato: Rif. offerta/contratto (dalla commessa ArcLab se c'è, altrimenti scritto
  dal consulente), Rif. delega operativa (solo dal registro per cliente), **Attività svolta** puntuale (campo
  nuovo, distinto dalla descrizione breve per la fattura; minimo 80 caratteri per l'invio), **Documentazione di
  riferimento** (documenti esaminati, modificati/emessi con consegna in bozza o definitiva, fonte delle
  informazioni, piano di autocontrollo analitico, modalità di consegna con la data di pubblicazione),
  **Esito e responsabilità**, follow-up facoltativo, richiamo alle Condizioni MOD. CF 01. Luogo "da remoto".
- Controllo della nota d'uso 3: se un documento che "può richiamare il Laboratorio" è modificato o emesso,
  l'invio richiede la verifica esplicita del consulente.
- Nuova pagina **Amministrazione → Consulenze: documenti e deleghe**: elenco dei documenti tipo (con i flag
  "può richiamare il Laboratorio" e "piano analitico") e registro delle deleghe operative per cliente.
- Testi fissi del rapporto modificabili in **Impostazioni documenti** (campi su più righe).
- Migrazione `RapportiniDocumentazione`: tabelle `cons.RapportiniDocumenti`, `cons.DocumentiTipo` (6 documenti
  iniziali), `cons.DelegheClienti` e nuovi campi in `cons.Rapportini`. Le righe documenti sostituite da una
  modifica restano disattivate (nessuna cancellazione fisica).

### Deleghe operative per i consulenti (06/10/2026)

- Generazione della **delega operativa** dal modello Word (`wwwroot/docx/Delega_operativa_modello.docx`,
  rev. 2 del modello MARE.A, con segnaposto `{{…}}`; note d'uso e nota legale tolte dal documento per il
  cliente) in **Word e PDF**. Il testo vive solo nel modello: per cambiarlo si modifica il file (percorso
  alternativo in Impostazioni → `Deleghe.ModelloWord`).
- Dal rapportino ("Genera delega" quando manca) oppure da **Amministrazione → Consulenze: documenti e
  deleghe** scegliendo il cliente. Solo clienti con una **commessa di consulenza attiva** in ArcLab.
- Dati da ArcLab: ragione sociale, P.IVA, codice fiscale, sede legale, sede operativa (insediamento),
  consulente. Legale rappresentante scritto a mano e salvato sulla delega (riproposto alla successiva).
  Qualifica e iscrizione all'Albo del consulente salvate una volta in amministrazione (`cons.ConsulentiDati`).
- Registro per **cliente e consulente**: la delega nasce "Da firmare"; con "Registra firma" (data e copia
  firmata facoltativa) diventa in essere. Nei rapportini compare solo la delega in essere del consulente del
  rapportino. Firma per MARE.A da Impostazioni (`Deleghe.LegaleRappresentanteMarea`).
- Migrazione `DelegheOperative`.
- **Deleghe su più sedi:** la delega vale per le sedi operative scelte (una riga "Sede operativa" per
  ciascuna nel documento) oppure per **tutte le sedi del cliente**, anche future. Nei rapportini compare solo
  se vale per la sede del rapportino. Tabella `cons.DelegheInsediamenti` (migrazione `DelegheSedi`).
- **Carta intestata** MARE.A sulla delega: nel modello Word (intestazione e piè dalla carta intestata) e nel
  PDF (come Ordini e rapportini). Tolto il colore verde (e il rosso residuo) dal testo del modello.


### Preventivi consulenza — analisi di laboratorio nei pacchetti (06/10/2026)

- **Pacchetti con controlli ArcLab:** ogni pacchetto di settore ha ora una sezione «Analisi di laboratorio» con
  controlli ArcLab ben definiti (non più «analisi alimento» generiche), cercati per nome o ID, con parametri,
  metodi, accreditamento e listino visibili. Più controlli si possono raggruppare in una riga con nome
  commerciale e prezzo unico (ID sempre tracciati) e poi separare di nuovo. Tabella `cons.AnalisiPacchettiConsulenza`.
- Per ogni analisi: **compresa nel canone** (prezzo non stampato) oppure **a pagamento** (prezzo indicato,
  fatturata a esecuzione, vale anche come «per conoscenza»); **analisi all'anno** facoltative; prezzo
  facoltativo, altrimenti come nei preventivi analisi (prezzo di commessa del cliente, poi listino).
- **Duplica pacchetto**, ultima modifica e autore nell'elenco; le vecchie righe di analisi generiche sono
  segnalate «da sostituire».
- **Nel preventivo:** il pacchetto porta anche le analisi, con copia dei metodi da ArcLab (servizio dei
  preventivi analisi riusato). Si aggiungono, tolgono e raggruppano controlli; scegliendo il cliente i prezzi
  si aggiornano a quelli di commessa; pulsante «Ricalcola i prezzi da ArcLab». Tabelle
  `cons.AnalisiPreventiviConsulenza` e `cons.MetodiAnalisiConsulenza`.
- **Nel contratto Word:** sezione «Analisi di laboratorio» con tabella denominazione / metodo / accreditamento
  come nell'offerta analisi, simboli e frase ACCREDIA per il subappalto, prezzo solo per quelle a pagamento e
  stima annua nelle condizioni economiche.
- **Dati per ArcLab:** tabella delle commesse di laboratorio (IDControllo, PrezzoControllo; 0 se compresa nel canone).
- **Excel di revisione per la riunione:** dall'elenco pacchetti si scarica un Excel con le analisi generiche e i
  controlli ArcLab possibili; si scrive l'ID scelto e si reimporta (niente doppioni, riga generica tolta).
- Tasto Invio nei moduli di preventivi e pacchetti: salva (o aggiunge il controllo cercato) invece di premere
  il primo pulsante del modulo.
- Migrazione `AnalisiPacchettiConsulenza`.

### Rapporto di intervento — correzioni dopo la prova (06/10/2026)

- Il rapporto sta in **una pagina**: caratteri e spazi più compatti, «Voce in fattura» su tutta la larghezza del
  riepilogo (con la modalità), riepilogo che non si spezza fra due pagine.
- **Rif. delega operativa** sempre presente nel rapporto; senza delega: «nessuna delega operativa in essere».
- Testo «Decisioni del Cliente»: aggiunto «salvo specifico incarico o autorizzazione scritta del Cliente»
  (coerenza con le trasmissioni all'ULSS su autorizzazione, es. clienti Chioggia).
- Nel modulo: indicatore **Delega operativa firmata SÌ/NO** per cliente e consulente; promemoria sotto la voce
  in fattura (deve corrispondere all'attività svolta; le frasi proposte vengono dai rapportini precedenti).
- Corretto errore 500 sulle frasi proposte per la voce in fattura quando cliente o consulente non sono ancora
  scelti (COUNT su NULL, errore SQL 8117).

### Preventivi consulenza — riferimento commerciale e responsabile cliente (06/10/2026)

- Nel contratto, sotto il consulente di riferimento: **Riferimento commerciale** (solo se il commerciale è indicato)
  e **Responsabile cliente** (solo se presente).
- Il responsabile cliente si ricava dalla **zona dell'anagrafica AZW** (ANACF.ZONA, ora letta dall'importazione
  AZW) tramite la nuova tabella delle sigle in **Amministrazione → Responsabili clienti** (`cons.ResponsabiliCliente`:
  sigla, nome, e-mail, attiva), con il pulsante «Aggiungi le sigle presenti in AZW». Nel preventivo resta modificabile.
- Migrazione `ResponsabiliClienteConsulenza` (nuova tabella, colonna `Zona` in `provv.AzwClienti`, colonne
  `CommercialeNome`, `ResponsabileCliente`, `ZonaCliente` in `cons.PreventiviConsulenza`).

### Preventivi consulenza — contratto in PDF (06/10/2026)

- Pulsante «Scarica contratto (PDF)» accanto al Word: stesso contenuto, su carta intestata MARE.A.
- La conversione Word → PDF delle deleghe è ora un componente comune (`ConvertitoreWordPdf`), con sfondi di
  paragrafi e celle; usato da deleghe e contratti di consulenza.

### Provvigioni Carloni — accordo dell'08/01/2025 (07/10/2026)

- Nuove voci per gli accordi a convenzioni: «Contratti occasionali (spot), 1° anno» e «Contratti di analisi, 1° anno».
  Il primo anno parte dalla prima fattura del cliente (con importi nella base della voce) emessa dalla data della commessa.
- Occasionali = commesse di consulenza (tipo 5) con rapporto occasionale e il riferimento del commerciale; non si
  applicano se la fattura rientra in una convenzione.
- Analisi = commesse di laboratorio (tipo 3) con il riferimento del commerciale: l'importazione ora legge il
  riferimento anche sulle commesse di analisi. Non entrano nelle convenzioni né nella voce extra laboratorio di Ludo.
- Le due voci si aggiungono allo 0% agli accordi esistenti; la percentuale si imposta dalla pagina dell'accordo.
- Test del motore aggiornati.

### Clienti da seguire (07/10/2026)

- Nuova pagina «Clienti da seguire» (Laboratorio · Ricerche): clienti con fatturato di analisi in calo (ultimi 12 mesi interi
  contro i 12 precedenti) con semaforo e motivi, sezione Legionella (perso, in ritardo, in calo, da ricordare, nuovo),
  clienti che comprano solo consulenza, elenco «da chiamare». Esportazione Excel.
- Scheda cliente: grafici mensili (SVG, senza librerie) di fatturato e campioni, analisi per controllo con quelle perse,
  registro delle azioni del commerciale (con prossimo contatto e annullamento), proposta di assegnazione, spunta «intermediario».
- Assegnazioni (proposte dal commerciale, approvate da chi ha `clienti.gestisci`) e soglie modificabili in Amministrazione.
- L'importazione AZW copia anche il riepilogo mensile dei campioni ArcLab (sola lettura) in `clienti.CampioniMensiliArcLab`.
- Schema nuovo `clienti` (migrazione `ClientiDaSeguire`); permessi `clienti.seguire` e `clienti.gestisci`.
- Motore `MotoreAndamentoClienti` (Core) con test; verificato sui dati reali: stessi risultati del prototipo Excel.
- (stessa sera) Periodi selezionabili: ultimi 12, 6 o 3 mesi o da inizio anno, confrontati con lo stesso periodo dell'anno
  prima o di due anni prima; soglie in proporzione alla durata. Scheda cliente su 36 mesi con i mesi confrontati in evidenza.
  Pulsante «Importa AZW ora» nella pagina (con `clienti.gestisci`) e avviso se mancano i campioni ArcLab.

### Monitor Econorma nel registro attività (08/10/2026)

- I controller del Monitor (area MonitorTemperature) ora scrivono nel registro attività (`log.Audit`, area 24):
  `monitortemperature.esportazione.dashboard|storico|monitor|differenze|grafici|controllo` (con filtri e righe esportate)
  e `monitortemperature.sonde.sincronizza` (sonde lette da ArcLab, inserite, aggiornate). Le consultazioni non si registrano.
- Area «Sicurezza» per accessi e uscite riservata al numero 29 (il 28 è «Clienti»).
- «Sincronizza mappatura da ArcLab» (Sonde) è ora un pulsante con conferma (POST) invece di un collegamento: non parte più per errore.
- Pagina Sonde: colonne «Seriale in LabAI» e «Codice Econorma» accanto al seriale ArcLab; in rosso i seriali diversi, in giallo
  i seriali usati da più sonde in ArcLab, avviso con il riepilogo e le sonde non ancora mappate.
- Menu Monitor Econorma: nuova voce «Sonde e sincronizzazione» (/MonitorTemperature/Sonde).

### Nuova home a cartelle (08/10/2026)

- Menu e pagina principale riorganizzati in dieci cartelle per mestiere (Ciclo analitico, Ricerche e statistiche,
  Commerciale, Consulenza, Legionella e piscine, Nutrizionale, Strumenti e tarature, Monitor Econorma,
  Amministrazione e fatturazione, Impostazioni e controllo). Tutte le 48 funzioni restano, con gli stessi permessi e indirizzi.
- Home: cartelle con icona; il clic apre una finestra con le funzioni (collegamenti normali). «Preventivi» → «Preventivi analisi».
- Contatori, ricerca delle funzioni e preferiti: passo successivo.

## 08/10/2026 — Home: contatori «cose da fare» (passo 2a)
- Nuovo `Web\Navigazione\ContatoriHome.cs` (ServizioContatoriHome) e `GET api/home/contatori` (HomeController): numeri calcolati solo per le voci visibili all'utente, in parallelo, max 10 s ciascuno, tenuti in memoria 2 minuti; se una fonte non risponde quel numero non compare (avviso nel log).
- Contatori: Da validare (campioni da validare), Ordini di accettazione (lotti pronti ultimi 7 giorni con ordine da emettere o non consegnato), Certificati esterni (PDF nella cartella di arrivo), Clienti da seguire (promemoria di oggi o in ritardo), Proposta controlli (da approvare), Rapportini (inviati o contestati; solo i propri per chi non li gestisce), Scadenziario (tarature scadute o entro 30 giorni), Sonde (seriali da verificare), Assegnazioni clienti (da approvare).
- Query di solo conteggio aggiunte: `IRepositoryCampioni.ContaDaValidareAsync`, `IRepositoryOrdineAccettazione.LottiProntiAsync` (ArcLab sola lettura).
- Home: bollino rosso sulla cartella (somma) ed etichetta sulla funzione; `home.js` chiede i numeri dopo l'apertura della pagina. `AddMemoryCache` in Program.cs.

## 08/10/2026 — Home: preferiti (stellina) e soglia Legionella «in calo» separata
- Preferiti: stellina accanto a ogni funzione nelle finestre della home; riga «Preferiti» in cima alla home, con i contatori. Nuova tabella `app.PreferitiUtenti` (IdUtente, Url, Ordine, Attivo; togliere la stella disattiva la riga, nessuna cancellazione). `POST api/home/preferiti` accetta solo funzioni che l'utente vede.
- Clienti da seguire: nuova soglia `LegionellaSogliaCalo` (default −20%, come finora la soglia del rosso) in «Soglie»; il motore la usa per lo stato Legionella «in calo». Test `Legionella_InCalo_UsaLaSogliaPropria`.
- Serve la migrazione `PreferitiESogliaLegionella` (comando in chat).

## 08/10/2026 — Accreditamento esterno per laboratorio esecutore
- «Accreditato esterno» ora vale solo se il metodo è accreditato presso il laboratorio che ha eseguito la prova (`labEstMetodo.IdLabEsterno = rigametodo.IdLabEsterno`), non presso un qualsiasi laboratorio a cui è affidato lo stesso metodo. Le prove interne non risultano più «accreditato lab esterno».
- Interessa: Certificati emessi (pagina ed Excel), Laboratori Esterni (elenco ed Excel), Metodi → metodi del controllo (laboratorio e accreditamento della riga del controllo). Ricerca metodi: laboratorio scelto sempre nello stesso ordine.
- File: RepositoryCampioni.cs, RepositoryLaboratoriEsterni.cs, RepositoryMetodi.cs (sola lettura ArcLab).

## 08/10/2026 — Ordine di Accettazione: data di emissione e decorrenza delle 24 ore
- Testata: «Emesso il gg/mm/aaaa» al posto di «Stampato in data» (solo data, senza ora: scelta di Mirko).
- Verifica dell'Ordine: le 24 ore decorrono dalla pubblicazione nel Portale clienti; aggiunto «fanno fede la data e l'ora di pubblicazione registrate dal Portale».
- La revisione citata viene da Impostazioni documenti (Preventivi.RevisioneCondizioni, condivisa con le offerte): va impostata a Rev. 19 perché coincida con gli articoli richiamati.

## 08/10/2026 — Accreditamenti da sistemare (subappalti)
- Nuovo `Dati\LaboratorioAI\Accreditamenti\ServizioAnomalieAccreditamenti.cs` e `GET api/laboratori-esterni/accreditamenti/da-sistemare` (sola lettura):
  1. metodi classificati in LabAI (sulla revisione ACCREDIA confermata) in modo diverso dal flag `labEstMetodo.AccrLabEsterno` di ArcLab;
  2. laboratori con `LabEsterno.NumeroAccredia` di ArcLab diverso (o mancante) rispetto al numero monitorato (confronto sulle sole cifre);
  3. controllo ACCREDIA fermo: nessun invio dell'agente né controllo manuale nel registro da oltre 3 giorni.
- Pagina Laboratori Esterni: riquadro «Accreditamenti da sistemare»; si aggiorna dopo ogni classificazione o conferma.
- Home: contatore «da sistemare» sulla voce Laboratori Esterni (cartella Ciclo analitico). In sviluppo il controllo risulta fermo perché l'agente invia alla produzione.
- `IRepositoryMetodiLabEsterno.LaboratoriAsync` (nome e numero ACCREDIA da ArcLab, sola lettura).

- Correzione: il controllo «da sistemare» andava in errore 500 (array.Contains in una query EF, compilato come Contains su ReadOnlySpan non traducibile da EF Core 8): sostituito con un confronto esplicito. Stessa precauzione sul contatore «da spedire».

## 08/10/2026 — Prove in subappalto: mai «accreditato MARE.A»
- Per le prove eseguite da un laboratorio esterno conta solo l'accreditamento del laboratorio esterno (Condizioni Generali, Art. 8.2):
  - Certificati emessi: pagina (etichette) ed Excel (colonna 9);
  - Consultazione: colonna accreditamento («esterno» / «no»);
  - Statistiche: colonna e filtro «Accreditato» = accreditato MARE.A solo per prove interne;
  - Portale clienti: badge «A» solo per prove interne (RepositoryPortale, condiviso: va ripubblicato anche il Portale).

## 08/10/2026 — Home: ricerca delle funzioni
- Casella «Cerca una funzione» sotto il benvenuto: filtra nel browser le funzioni visibili all'utente (nome, descrizione, cartella), senza accenti né maiuscole; ogni parola deve comparire. Mentre si scrive i risultati prendono il posto delle cartelle, con i contatori. Invio apre il primo risultato, Esc svuota, «/» porta alla casella.

## 08/10/2026 — Laboratori monitorati e date ACCREDIA (proposte 5 e 9)
- Laboratori Esterni → «Laboratori esterni monitorati»: con il permesso `labesterni.accreditamento` pulsanti «Aggiungi laboratorio» e «Modifica», casella «Mostra anche i disattivati». Numero a 5 cifre, sede una lettera; nessuna cancellazione (disattiva/riattiva); cambiando numero o sede la revisione confermata si azzera. Nuovo `ServizioLaboratoriMonitorati`, API `accreditamenti/tutti` e `accreditamenti/laboratorio`; audit `accreditamento.laboratorio.aggiunto|modificato`.
- Data di emissione delle revisioni ACCREDIA letta in formato italiano (prima: 05/10 letto come 10 maggio, 25/09 scartata). Al prossimo controllo le revisioni già registrate con data diversa vengono corrette (log informativo). Va ripubblicato anche l'Agente ACCREDIA (usa ClientAccredia).

## 08/10/2026 — Stato ACCREDIA dei laboratori in subappalto (sospensione/revoca)
- L'agente AgenteAccredia legge dalla banca dati ACCREDIA l'elenco dei laboratori accreditati e di quelli con sospensione attiva e invia lo stato (Accreditato / Sospeso / NonTrovato) insieme alle revisioni.
- Nuove colonne `StatoAccredia`, `DataStatoAccredia` in `labesterni.Accreditamenti` (migrazione StatoAccreditamentiEsterni).
- Laboratori Esterni: colonna «Stato ACCREDIA»; i laboratori sospesi o non trovati compaiono in «Da sistemare» e nel contatore della home; e-mail a ogni cambio di stato.
- Se la lettura dello stato non riesce o il risultato non è plausibile, l'agente non invia nulla (nessun falso allarme).
- 08/10/2026 (correzione): la sospensione ACCREDIA riguarda singole prove (asterisco sulla riga della prova), non tutto il laboratorio. Etichetta «sospensione su alcune prove» (arancione) al posto di «SOSPESO»; testi del riquadro «da sistemare» e dell'e-mail aggiornati. Primo rilevamento: ALS Italia 00141/A e IZS delle Venezie 00139/A.

## 08/10/2026 — Prove sospese dei laboratori in subappalto
- L'Agente ACCREDIA, per i laboratori monitorati con sospensione attiva, legge dalla banca dati ACCREDIA le prove con asterisco (matrice, prova, norma, tecnica) e le invia a LabAI.
- Nuova tabella `labesterni.ProveSospese` (migrazione ProveSospeseLaboratoriEsterni): una riga per prova, con data di rilevazione, ultima lettura e fine sospensione; nessuna cancellazione.
- Riquadro «Accreditamenti da sistemare»: una riga per prova sospesa, con i metodi che affidiamo al laboratorio che citano la stessa norma («possibile metodo nostro coinvolto», da verificare).
- E-mail: elenco delle prove sospese nuove e di quelle non più sospese.

## 08/10/2026 — Offerta allineata alle Condizioni Rev. 19 (BOZZA 18)
- Durata: di norma 12 mesi con rinnovo tacito annuale e revisione con preavviso di 30 giorni (Art. 3.3); campo «Durata (giorni)» con 365 predefinito; una durata più breve vale senza rinnovo tacito. In testata «Durata: 12 mesi, rinnovo tacito».
- Accettazione: pubblicazione nel Portale, avvisi e-mail di cortesia (Art. 2.2), perfezionamento come Art. 3.1; accettazione dal Portale per ogni nuova Offerta e per le revisioni che toccano le clausole approvate.
- Approvazione specifica allineata all'Allegato C: aggiunti Art. 3.3 e Art. 7.3.
- 08/10/2026: Ordine di Accettazione, prelievo: «non predispone piani di campionamento e non svolge attività di campionamento accreditata». Nota sulle prove in subappalto (§) di Offerta e Ordine di Accettazione riallineata agli Artt. 7.2 e 8.2 Rev. 19 (verifica del Laboratorio all'affidamento per autocontrollo o su richiesta in Offerta, senza garanzia), un solo testo condiviso (TestiOfferta.NotaSubappalto). Il contratto di consulenza mantiene la sua nota.
- 08/10/2026: contratto di consulenza, sezione «Analisi di laboratorio»: nota sulle prove in subappalto (§) uguale a Offerta e Ordine di Accettazione (Artt. 7.2 e 8.2 Rev. 19), con «Committente» al posto di «Cliente».
- 08/10/2026: Offerta, durata sempre 12 mesi con rinnovo tacito (Art. 3.3), anche per le offerte salvate con 60 giorni; tolto il campo «Durata» dalla maschera dei preventivi.

## 09/10/2026 — Ricerca errori: denominazioni dei metodi
- Nuovo controllo 9 «Denominazioni dei metodi da controllare» (nato da «Manganese» stampato sul metodo del mercurio UNI EN ISO 12846): metodi attivi la cui denominazione (Metodo.DettagliMetodo) non cita il parametro, o è usata per parametri diversi. Per ognuno i rapporti di prova emessi nel periodo.
- Falsi allarmi: pulsante «È corretta» con nota, salvato in `app.DenominazioniMetodoVerificate` (migrazione DenominazioniMetodoVerificate); vale finché in ArcLab non cambiano denominazione o parametro; «Annulla» senza cancellare. Registro attività e Excel.
- Logica in Core (ControlloDenominazioniMetodi), ArcLab in sola lettura.
- 09/10/2026: «Ricerca errori» spostata dalla cartella Ricerche a Ciclo analitico (stesso indirizzo e permesso).
- 09/10/2026: Offerta e Ordine di Accettazione senza numeri di articolo nel testo («Condizioni Generali di Fornitura»), tranne l'elenco dell'approvazione specifica (Allegato C). Firme dell'Offerta facoltative, solo per chi firma digitalmente (l'accettazione dal Portale non richiede firme). Nota sul subappalto riallineata alla regola del 05/10 (solo prove non accreditate; prova accreditata solo in via eccezionale con assenso del Cliente anche via e-mail).
- 09/10/2026: Ordine di Accettazione, allegato tecnico: riga «Comunicazione anticipata dei fuori limite» (RT-08 rev. 06) da Campione.RichiesteCliente: «Richiesta dal Cliente» se contiene «Richiesta Comunicazione anticipata dei fuori limite» (con l'eventuale testo che segue), altrimenti «Non richiesta dal Cliente».
- 09/10/2026: firme dell'Offerta facoltative, a mano con timbro o con firma digitale.
- 09/10/2026: Ordine di Accettazione, allegato tecnico: colonna delle etichette più larga (5,2 cm) e tabella analisi con denominazione più larga e «Accr.» più stretta, meno righe a capo (PDF e Word).
- 09/10/2026: allegato tecnico, colonna etichette a 7,2 cm (Word 4080 twip): «Comunicazione anticipata dei fuori limite» su una riga; a capo eventualmente nei valori.

## 2026-10-09 — Tarature: numerazione, letture a gruppi, eliminazione dal registro
- Incubatori: colonna «N.» delle letture (riparte a ogni cambio di posizione). Bilance, linearità: colonna «N.».
- Termometri e incubatori: pulsante «Aggiungi 10 letture» (completa il gruppo a 10; se completo, 10 righe con la lettera successiva: 10 A, 10 B, …).
- Bilance, linearità: pulsante «Aggiungi 5 punti» (porta i punti a 5; con la portata propone 0/25/50/75/100%).
- Termometri, incubatori, bilance, mappature: «Elimina dal registro» (solo permesso di validazione, motivo obbligatorio, Attivo = false + registro operazioni), «Mostra eliminate» e «Ripristina». Nessuna migrazione.
- Nuovo modulo comune wwwroot/js/registro-strumenti.js.

## 2026-10-09 — Condizioni e firme, fase 1 (Specifica v0.4)
- Nuovo schema `contratti`: RevisioniCondizioni (PDF nel database, impronta SHA-256 congelata alla pubblicazione), ClausoleCondizioni, FirmatariClienti, RichiesteApprovazione, EventiApprovazione (registro a sola aggiunta con impronte concatenate, trigger che vieta UPDATE/DELETE).
- Pagina Commerciale → «Condizioni e firme»: revisioni e clausole (precompilazione Rev. 19, pubblicazione), Firmatario per cliente (blocco caselle generiche con conferma), richieste di approvazione, registro con verifica integrità.
- Permessi nuovi: condizioni.gestione, condizioni.firmatari (area Contratti).
- Pubblica-Portale.bat: pubblicazione del Portale clienti con Pubblica-Produzione.ps1 (backup in Produzione\Backup\Portale, verifica /stato).
- 10/10/2026: riferimento della revisione composto in automatico da numero e data con il prefisso di Impostazioni documenti (niente testo libero); avviso se Impostazioni cita una revisione diversa; «Ritira» per una revisione pubblicata per errore e senza richieste.

## 2026-10-10 — Condizioni e firme, fase 2
- Portale: pagina /Firma/{codice} (link personale, codice casuale 256 bit, nel db solo l'impronta; percorso mascherato nei log). Apertura obbligatoria dei PDF, caselle 1-3, doppia conferma; modalità D firma grafica con mouse/dito (due riquadri, controllo minimo, immagine + tracciato in contratti.FirmeGraficheApprovazione). Ogni passo nel registro; al perfezionamento il server verifica i passi sul registro.
- Web: «Invia link» / «Reinvia» (e-mail al Firmatario, PDF dell'Offerta congelato al primo invio), download Ricevuta; servizio ServizioRicevuteApprovazione: genera la Ricevuta PDF (RA-AAAA-NNNN) e la invia a Firmatario + e-mail cliente ArcLab con Message-ID nel registro.
- IServizioEmail.InviaConAllegatiAsync (allegati + Message-ID). Avvia_Portale.bat per lo sviluppo.

## 2026-10-10 — Condizioni e firme: invio massivo
- Excel dei clienti con campioni negli ultimi 12 mesi (ArcLab, sola lettura), precompilato con i Firmatari già designati; ricaricamento con anteprima riga per riga (nuovo/cambia/invariato, salta, errori, e-mail generiche escluse salvo conferma).
- «Prepara»: designa i Firmatari e crea le richieste sulla revisione pubblicata, senza inviare. «Metti in coda»: ServizioInvioLinkMassivo invia un link ogni 3 s, al massimo Condizioni:InviiMassimiGiorno (250, poi 1000) al giorno; errori ritentati dopo 30 min; «Ferma l'invio».
- Logica comune in ServizioApprovazioni (designazione, richiesta, invio link). Nuovi campi RichiestaApprovazione.InvioAccodato ed ErroreInvioLink (migrazione da creare).

## 2026-10-10 — Invio massivo: limite giornaliero 1000
- Condizioni:InviiMassimiGiorno predefinito portato da 250 a 1000 (piano Brevo Starter, 20.000 e-mail/mese, nessun limite giornaliero). Evitare campagne massive da aprile a luglio.

## 2026-10-10 — Condizioni e firme: «Rispondi a»
- Le e-mail del link e della Ricevuta hanno il Reply-To verso mmaffei@, commercialelab@, gsimoncelli@mare-a.com (Condizioni:RispondiA, separati da «;», per cambiarli senza ricompilare). IServizioEmail.InviaConAllegatiAsync: nuovo parametro facoltativo rispondiA.
- Brevo: dominio mare-a.com autenticato (DKIM brevo1/brevo2 su Cloudflare).
- Rispondi a cambiato in refertazione@mare-a.com (casella condivisa); filtro sulle risposte: oggetto contiene «Condizioni Generali».
- «Metti in coda» e «Ferma l'invio» del massivo riservati a condizioni.gestione (Responsabile); chi ha solo condizioni.firmatari prepara (Excel, Prepara) e vede una nota al posto dei pulsanti.

## 2026-10-10 sera — Pubblicazione in produzione
- Web pubblicata con Pubblica-Produzione.bat (tarature, Ordine di Accettazione, Condizioni e firme, invio massivo 1000/giorno, Rispondi a refertazione@). Migrazioni fino a CondizioniInvioMassivo applicate all'avvio. Controllati Strumenti e Commerciale: OK.

## 2026-10-11 — Utenti e ruoli; cartella Palomar certificati esterni
- Ruoli per mestiere (tabella «Ruoli e permessi di LaboratorioAI» di Mirko): Amministratore, Responsabile, Responsabile Qualità, Qualità, Tecnico, Campionatore, Accettazione, Commerciale, Consulente, Socio, Consultazione; Operatore disattivato. Permessi e assegnazioni iniziali in DatiIniziali/ProfiliRuoli.cs, applicati UNA volta al primo avvio (quando manca il ruolo «tecnico»): chi è in elenco riceve i suoi ruoli (registrato in anticipo se non è ancora entrato), gli altri passano a Consultazione; in sviluppo l'utente di sviluppo resta Amministratore.
- Nuovo permesso provvigioni.consulta (soci): Provvigioni e Accordi in sola lettura ([RichiedeUnoDeiPermessi] + [SolaLetturaSenza]; il layout disattiva i moduli POST).
- Chi entra per la prima volta riceve Consultazione (non più Amministratore). Persone registrabili in anticipo per e-mail (Utenti.ObjectIdEntra nullable, Utenti.Note; Ruoli.Attivo, Ruoli.Ordine).
- Permessi riletti dal database a ogni richiesta (TrasformazionePermessi + ServizioPermessiUtente, memoria 1 min azzerata dalle modifiche).
- Pagina Impostazioni → Utenti e ruoli (/Utenti, amministrazione.utenti): persone, ruoli, disattivazione, tabella permessi per ruolo; ruolo Amministratore e permessi dei ruoli modificabili solo da un Amministratore; almeno un Amministratore attivo; audit utente.registrato/utente.modificato/ruolo.permessi.modificati.
- Impostazioni documenti: «Cartella di prelievo Palomar per i Certificati Esterni rinominati» (CertificatiEsterni.CartellaPalomar, predefinita \\SRVMAREA\marea\ArcLab\dati\Caricamento_Certificati_Esterni); CertificatiEsterniController la usa prima del file di configurazione.
- Migrazione da creare: UtentiERuoli.
- Ruolo Qualità: aggiunto «Firmatari e richieste» (condizioni.firmatari) per l'Excel delle firme.

## 2026-10-11 — Richiesta del Firmatario ai clienti (inviti) e promemoria
- Nuova tabella contratti.InvitiFirmatario (migrazione da creare: InvitiFirmatario). Invito all'e-mail aziendale ArcLab (Clienti.Email, sola lettura, più indirizzi ammessi) con link personale (256 bit, solo impronta nel db) alla pagina Portale /Indica/{codice}: nome, cognome, ruolo, e-mail nominativa (doppia), casella generica sconsigliata ma ammessa; vale la prima risposta.
- ServizioInvitiFirmatario: situazione dei clienti con campioni negli ultimi 12 mesi (approvato / richiesta in corso / firmatario senza richiesta / invito / da invitare / senza e-mail), Excel, preparazione, invio, elaborazione della risposta (designa Firmatario, crea richiesta, invia subito il link).
- ServizioInvioLinkMassivo: elabora le risposte, invia richieste e inviti in coda, promemoria a 7 e 14 giorni (Condizioni:PromemoriaGiorni) per inviti e richieste non approvate; inviti e promemoria solo feriali 8-18; tetto giornaliero comune (InviatiOggiAsync).
- La designazione manuale di un Firmatario annulla gli inviti aperti del cliente. «Ferma l'invio» ferma anche gli inviti.
- Pagina Condizioni: sezione «Richiesta del Firmatario ai clienti» (situazione, Excel, Prepara, Metti in coda solo gestione) e, nella scheda cliente, «Invia la richiesta al cliente».
- Sviluppo: Condizioni:EmailDiProva in appsettings.Development.json devia gli inviti a mmaffei@mare-a.com (oggetto «[PROVA – per …]»).
- Core: IndirizziEmail (formato, generiche, elenco) condiviso da Web e Portale. Portale: log mascherati anche per /Indica.

## 2026-10-11 — Guide d'uso
- Pulsante «? Guida» in testata: sulla pagina di una funzione apre la sua guida in un pannello laterale (Esc chiude); altrove «? Guide» porta all'elenco /Guide. Guida a pagina intera stampabile /Guide/{codice}. Registro delle guide in Navigazione/Guide.cs (permessi come il menu); contenuti in Views/Guide/_{Codice}.cshtml.
- Prima guida: Condizioni e firme (situazioni per commerciali/qualità/accettazione, sezione per il Responsabile, cosa vede il cliente, automatismi, glossario).
- Solo sviluppo: POST /api/guide/schermata salva le schermate delle guide in wwwroot/img/guide.

## 2026-10-11 — Link «di riserva» nelle e-mail
- Brevo (piano Starter) riscrive i link dei pulsanti per il tracciamento dei clic e non lo si può disattivare (solo Enterprise, su richiesta); l'indirizzo scritto come testo non viene riscritto (verificato su e-mail reale). E-mail del link di approvazione e dell'invito: indirizzo diretto in evidenza in un riquadro grigio «Se il pulsante non si apre, clicchi su questo indirizzo». Guida aggiornata.

## 11/10/2026 — Guide della parte Commerciale
- Nuove guide «? Guida» per: Clienti da seguire, Preventivi analisi, Proposta controlli, Le mie provvigioni (registrate in Navigazione/Guide.cs, contenuti in Views/Guide/_*.cshtml).
- Schermate con dati anonimizzati in wwwroot/img/guide: clienti-riquadri, clienti-elenco, clienti-azione, preventivi-registro, preventivi-righe, controlli-proposta. Le mie provvigioni senza schermate (dati personali).
- Le sezioni «Solo per chi approva / per il Responsabile» compaiono solo a chi ha il permesso.

## 11/10/2026 — Guide di Strumenti e tarature
- Nuove guide «? Guida» per: Taratura termometri (con gestione CDR ed etichetta), Taratura incubatori, Mappatura incubatori, Taratura bilance (con pesiera), Scadenziario tarature.
- Schermate in wwwroot/img/guide: taratura-misure, incubatori-risultati, mappatura-risultati, bilance-prove, scadenziario-esterni (clienti anonimizzati).
- Le sezioni «Solo per Responsabile e Qualità» (validazione del calcolo, elimina dal registro) e «Per chi gestisce lo scadenziario» compaiono solo a chi ha il permesso.

## 11/10/2026 — Guide di Ricerche e statistiche
- Nuove guide «? Guida» per: Ricerca campioni (Consultazione), Certificati emessi, Metodi e controlli, Commesse, Statistiche.
- Schermate in wwwroot/img/guide: consultazione-risultati, certificati-dettaglio, metodi-ricerca, commesse-elenco, statistiche-ricerca (clienti anonimizzati).
- La guida «Certificati emessi» è registrata prima di «Ricerca campioni» perché il suo percorso (/Consultazione/Certificati) inizia come quello della Consultazione.

## 11/10/2026 — Guide del Ciclo analitico
- Nuove guide «? Guida» per: Accettazione campioni, Prelievo vocale, Da Validare, Certificati esterni · rinomina, Certificati esterni non ricertificati, Laboratori Esterni, Ricerca errori.
- Ordini di Accettazione senza guida: sviluppo sospeso (gli OdA partiranno probabilmente da ArcLab).
- Schermate: validazione-dettaglio, prelievo-campione (formato telefono), accettazione-lotto, certificati-esterni-esito (esempio costruito con dati di prova), ricerca-errori-cruscotto.

## 11/10/2026 — Guide del Nutrizionale
- Nuove guide «? Guida» per: Materie prime (scheda PDF con AI, inserimento a mano, somma componenti, import CREA/USDA/CNF) e Ricette nutrizionali (dichiarazione, calo peso, verifica AI, Nutrition Facts USA/Canada).
- Schermate: materie-prime-scheda, ricette-dichiarazione (committente anonimizzato).

## 11/10/2026 — Guide della Consulenza
- Nuove guide «? Guida» per: Preventivi consulenza (nuovo contratto, pacchetto, analisi, stati, dati per le commesse ArcLab), Attività e pacchetti consulenza (allineamento con ArcLab, modalità di prezzo, contenuti, pacchetti, revisione Excel), Rapportini di consulenza (compilazione, casella di verifica, delega operativa, prepagato; per chi gestisce: conferma, contestazione, registro invii).
- La guida «Attività e pacchetti» copre anche /PreventiviConsulenza/AttivitaModifica, /Pacchetti e /Pacchetto (registrata prima di quella dei Preventivi consulenza).
- Schermate: preventivi-consulenza-attivita, pacchetto-consulenza, rapportino-intervento (cliente e consulente anonimizzati).

## 11/10/2026 — Guide di Amministrazione e fatturazione
- Nuove guide «? Guida» per: Tamponi in contratto, Non fatturare, Provvigioni (incluse Convenzioni ed elenco «in sviluppo»), Accordi provvigioni (incluse Basi di calcolo), Segnalatori e compensi.
- Nessuna schermata: le pagine contengono importi e dati commerciali riservati.
- Chi ha solo provvigioni.consulta (soci) vede la guida in versione sola lettura, senza le sezioni operative.

## 11/10/2026 — Guide di Impostazioni e controllo
- Nuove guide «? Guida» per: Impostazioni documenti, Voci preventivi, Sigle laboratori esterni, Responsabili clienti, Consulenze: documenti e deleghe, Utenti e ruoli, Registro attività.
- «Clienti da seguire: soglie e assegnazioni» usa la guida di Clienti da seguire (sezione per il Responsabile).
- Nessuna schermata (pagine di amministrazione).

## 11/10/2026 — «Chiedi alla guida»
- Casella «Chiedi alla guida» nel pannello giallo, nell'elenco Guide e nelle guide a pagina intera: l'AI risponde usando solo le guide e il menu che la persona può vedere (nessun dato ArcLab o clienti), con prompt caching.
- Ogni domanda registrata in log.DomandeGuida (persona, pagina, domanda, risposta, 👍/👎, token, costo); dopo 12 mesi testo e persona svuotati in automatico (ServizioScadenzaDomandeGuida).
- Nuova pagina Impostazioni → Domande alla guida (/Guide/Domande, permesso guide.domande): filtri, 👎 in evidenza, domande frequenti, costo mese, Excel. Con relativa guida.
- Migrazione da creare: DomandeGuida.

## 11/10/2026 — Caselle info@ e segreteria@
- ProfiliRuoli: info@ è di Silvia Migani, segreteria@ di Federica Volponi (non più caselle condivise). stafflab@ resta condivisa (Angelica Teodorani e Giulia Simoncelli L).

## 12/10/2026 — Cambi di gestione (subentri) — fase 1, Legionella
- Nuova pagina Commerciale → «Cambi di gestione (Legionella)» (/ClientiDaSeguire/Subentri): sedi con Legionella 12-24 mesi fa e nessun campione negli ultimi 12; cerca nello stesso posto (stesso nome o indirizzo) un cliente arrivato dopo. Esiti A nuovo gestore nostro, B anagrafica doppia, C nuovo gestore non attivo, D nessun subentro, E cliente attivo da altra sede; affidabilità alta/media/bassa (bassa = da verificare).
- Conferma / Scarta / abbinamento manuale con ricerca / «Nessun subentro», con nome e data; annullabili. Tabella clienti.SubentriInsediamenti.
- Verifica P.IVA sul servizio europeo VIES (singola o in blocco, 60 per volta), tabella clienti.VerifichePartitaIva.
- L'importazione AZW copia anche insediamenti e campioni per insediamento da ArcLab (sola lettura): clienti.InsediamentiArcLab, clienti.CampioniInsediamentiArcLab.
- Sezione Legionella di Clienti da seguire: riquadro riassuntivo ed esito del cambio di gestione sotto lo stato del cliente.
- Permesso nuovo clienti.subentri (commerciali, consulenti, accettazione); gli importi li vede solo chi ha clienti.seguire. Guida «Cambi di gestione».
- Motore in Core/Andamento/MotoreSubentri.cs con test (MotoreSubentriTest, 8 casi dalle prove in SSMS).
- Migrazione da creare: Subentri.

## 12/10/2026 — Più modalità di pagamento nelle offerte (analisi e consulenza)
- Campo «Condizioni di pagamento»: una modalità per riga; scegliendo dall'elenco si aggiungono (senza doppioni), con avviso sotto il campo.
- Con una sola riga il documento resta com'era; con due o più: «Condizioni di pagamento – indicare con una X la modalità scelta:» e una riga «[  ]» per ciascuna (offerta analisi Word e PDF, contratto di consulenza Word).
- Nessuna migrazione: si usa il campo esistente.

## 12/10/2026 — Correzione importazione AZW
- Lettura insediamenti ArcLab: tolta la colonna Telefono (non esiste in Insediamento) che faceva fallire l importazione.

## 12/10/2026 — Cambi di gestione: scelta del periodo
- Filtri Periodo (ultimi 12/6/3 mesi o da inizio anno) e confronto (stessi mesi di 1 o 2 anni prima), come in Clienti da seguire; predefinito 12 mesi contro l anno prima. Il testo in alto riporta i mesi esatti; periodo mantenuto dopo Conferma/Scarta/Annulla/VIES ed Excel; la sezione Legionella passa il proprio periodo.
- Test: FinestraSeiMesi (9 casi in totale).

## 12/10/2026 — Offerta analisi: voci accessorie, prezzi, sconti, modalità di pagamento
- Voci accessorie: titolo e testo descrittivo (nuovo, facoltativo, nel campo Note della riga) su tutta la larghezza; prezzo sotto a destra come per i controlli (Word e PDF). Nel modulo: titolo modificabile e testo descrittivo per ogni voce; testo anche per l'accessorio libero.
- Prezzi solo IVA esclusa (tolto «IVA incl.»); con lo sconto: «Prezzo: € 142,00 – sconto 10% = € 127,80 (IVA escl.)».
- Modalità di pagamento separate da una riga vuota (ognuna può avere più righe, es. banca e IBAN); con due o più: frase di scelta e casella per ciascuna, prima riga in grassetto e le altre rientrate (offerta Word/PDF e contratto di consulenza).
- Righe.Note portato a 4000 caratteri: migrazione da creare (NoteRighePreventivo).

## 12/10/2026 — Cambi di gestione estesi ad analisi e consulenza
- Filtro «Servizio»: Legionella (predefinito), tutte le analisi, analisi esclusa la Legionella; consulenza: tutta (esclusa formazione), sicurezza, igiene alimentare (HACCP), ambiente e rifiuti, privacy, formazione. Testi, colonne ed Excel seguono il servizio (campioni o prestazioni).
- Aree della consulenza dalla voce del tipo di incarico (cons.VociIncarico): 626/RSP sicurezza, HAC/AT igiene alimentare, RIF ambiente, PRY privacy, F62/FHA/FON e commesse tipo 4 formazione.
- L'importazione AZW copia anche le prestazioni di consulenza e formazione per sede e mese (clienti.PrestazioniInsediamentiArcLab, sola lettura ArcLab).
- Motore generalizzato (AttivitaInsediamentoMese: presenza e ambito); voce di menu ora «Cambi di gestione». Test: 10 casi.
- Migrazione da creare (insieme a NoteRighePreventivo se non ancora fatta).

## 2026-10-12 — Certificati esterni: solo esterni / misti, annullamento, stato ArcLab
- Analisi: dalle prove del campione in ArcLab (sola lettura) il certificato è classificato "Solo esterni" o "Misto" (campione con anche prove nostre); correggibile a mano; due tabelle separate.
- Misti: salvati nella cartella Palomar INTERNI_ESTERNI (nuova impostazione CertificatiEsterni.CartellaPalomarMisti), nessun import ArcLab.
- Registro di controllo: colonna Tipo / ArcLab; per i misti controllo live dei valori inseriti in ArcLab ("da inserire" / "inserito") e filtro "solo misti da inserire".
- Annulla con motivo: riga "Annullato" collegata (nessuna cancellazione), file tolto da Palomar se non prelevato (Arrivo\annullati), originale rimesso in arrivo, uscita dalla coda di import ArcLab.
- Migrazione da creare: CertificatiMistiEAnnulli (4 colonne in log.RegistroDocumenti).
- Originali già lavorati: cartella dei processati separata per solo esterni e misti (Impostazioni documenti CertificatiEsterni.CartellaProcessatiEsterni / CartellaProcessatiMisti; se vuote resta Arrivo\processati). L'annullamento cerca l'originale in tutte e tre.
- Audit: IdEntita troncata a 100 caratteri e voce non salvata staccata dal contesto (nomi lunghi dei certificati esterni).
- Certificati esterni: cartella di arrivo impostabile in Impostazioni documenti (CertificatiEsterni.CartellaArrivo).
- Taratura bilance: carico consigliato per la ripetibilità = massimo del campo di taratura (se compilato), altrimenti portata.
- Menu: «Preventivi consulenza» anche in Commerciale (resta in Consulenza).
- Portale: filtro Stato non dava più errore 400 (stato inviato come testo, ora accettato).
- Prelievo vocale: tendine (clienti, insediamenti del cliente, controlli, matrici, imballaggi, luoghi) da ArcLab, tenute sul dispositivo per l'offline; resta l'inserimento libero.
- Portale: in sviluppo i log anche nella finestra (Now listening…).
- Prelievo vocale: tendina punti di prelievo già usati nell'insediamento (25 più frequenti, ultimi 2 anni).
- Menu in alto: apertura al tocco su iPhone/iPad (prima solo al passaggio del mouse).
- Prelievo vocale: corretta la tendina insediamenti/punti (leggeva il cliente prima dell'aggiornamento).
- Prelievo vocale: luogo di prelievo proposto per insediamento (luoghi già usati lì), sempre con inserimento libero.

## 2026-10-13 — Cruscotto Direzione, fase 1
- Nuovo gruppo di menu «Direzione» (ruolo Direzione: soci + Bertozzi, creato e assegnato al primo avvio): Indicatori economici e Classificazione voci.
- Importazione notturna AZW estesa: contabilità analitica (dati_importati_preconsuntivo) per mese/centro/voce/commessa/conto, voci, centri, commesse (schema dir).
- Classificazione voci come Power BI (Mapping_Costi), in tabella modificabile; voci nuove proposte e «da verificare».
- Indicatori ricalcolati e riscontrati con Power BI al centesimo (2020-2025, MAREA e Laboratorio). Correzioni di definizione: VA/EBITDA/EBIT senza ammortamenti e imposte; quota 1/5 Amministrazione solo sulle aree.
- Sviluppo: PercorsoAzw sulla copia D:\LabAnalisi\mirko.maffei\AZW_07.accdb (non il db di lavoro di Access).
- Migrazione da creare: Direzione.

## 2026-10-13 — Cruscotto Direzione, fase 2
- «Aggiorna da AZW» anche in Direzione (permesso direzione.gestisci).
- Andamento territorio: fatturato per regione/provincia/comune della sede del cliente AZW (DETTANA ricavi su TESTANA.CODCF, note di credito sottratte), clienti attivi/nuovi/persi, filtri area, voce, commessa, zona, commerciale; confronto sede di Pesaro (PU, Marche sud vs RN, FC) con crescita annua prima/dopo il 2022; export Excel.
- Nuove tabelle dir.FatturatoClienti, colonna provv.AzwClienti.CodiceVenditore. Migrazione da creare: DirezioneTerritorio.

## 13/10/2026 - Pubblicazione Direzione fase 1 in produzione
- Primo tentativo fallito (500 all avvio, causa non registrata: il ripristino aveva sovrascritto il log). Secondo tentativo riuscito.
- Pubblica-Produzione.ps1: il ripristino non tocca piu la cartella log; corretto TrimStart nel ripristino automatico.
- DatiIniziali: l assegnazione iniziale del ruolo Direzione non blocca piu l avvio (errore riportato nel log come avviso).
- Direzione: Commento AI su Indicatori economici e Andamento territorio (numeri calcolati dal programma, nomi dei primi 30 clienti per elenco), archivio dir.CommentiAi, guida aggiornata. Migrazione da creare: DirezioneCommentiAi.
- Direzione fase 3: Rendimento commerciali (/Direzione/Commerciali): costo = voce personale AZW riconosciuta dal nome + provvigioni; portato = base provvigioni; seguito = clienti con codice venditore; margine con MdC% aree pesate sul costo; contributo e cumulato; Excel; Commento AI. Nessuna migrazione nuova.

## 14/10/2026 - Clienti da seguire: togli dalla lista
- Scheda cliente: «Togli dalla lista» con motivo (acquisito da un altro nostro cliente, cessata attivita, non recuperabile, altro con nota), «Rimetti in lista». Tabella clienti.ClientiTolti (nessuna cancellazione).
- I clienti tolti spariscono da rossi/gialli, Legionella, solo consulenza, da chiamare e Cambi di gestione; nuova sezione «Tolti dalla lista». Se fatturano o mandano campioni dopo il mese di uscita ricompaiono con «tornato attivo».
- Acquisiti: lo storico si somma al cliente che li ha acquisiti (anche a catena); nella sua scheda «Comprende anche lo storico di...».
- Direzione: i clienti acquisiti contano a parte («acq.»), non fra i persi (territorio, rendimento commerciali, commento AI).
- Scheda cliente: commerciale proposto per l assegnazione = commerciale dell utente, altrimenti quello con accordo di laboratorio (Ludovico).
- Test UsciteClientiTest. Migrazione da creare: ClientiTolti.
- 14/10: corretto timeout di Clienti da seguire (filtro clienti nella query solo per la scheda, niente «lista nulla oppure contiene»).
- 14/10: «Acquisito da»: ricerca del cliente ordinata (codice, nome che comincia, nome che contiene, poi citta), fino a 40 risultati; con piu parole devono esserci tutte.

## 14/10/2026 — Ordini di Accettazione: ordine da firmare per i clienti privati
- Gli Ordini per il Portale li genera Palomar da ArcLab: tolti «Emetti», l'emissione massiva/schedulata e la copia nella cartella Palomar (voce OrdineAccettazione.CartellaPalomar tolta da Impostazioni documenti).
- Nuova pagina /OrdiniAccettazione/Privato/{IdLotto} (pulsante «Stampa da firmare» di ArcLab): e-mail per il Rapporto di Prova (ricordata per cliente), consegna e-mail / a mano / entrambi, firmato oggi; Stampa = PDF archiviato (_privato.pdf) + registro + audit.
- PDF privati: riquadro «Consegna del Rapporto di Prova», testi senza rimandi al Portale, riquadro firme Cliente / MARE.A. Testi modificabili in Impostazioni documenti (TestoVerificaPrivati, TestoCondizioniPrivati, TestoFirmaPrivati).
- Pagina Ordini di Accettazione: sezione «Consegnati ai privati» con ricerca per lotto/cliente/e-mail, divisa fra «da inviare per e-mail» e «da consegnare a mano», modifica di e-mail, modalita, firmato il, note. Lotti: anteprima e «Stampa da firmare».
- Home: tolto il contatore «da spedire» degli Ordini di Accettazione. Guida «Ordini di Accettazione».
- Nuova tabella accettazione.OrdiniPrivati. Migrazione da creare: OrdiniPrivati.
- 14/10: Ordini di Accettazione, Lotti ricevuti: filtri per cliente e insediamento (nome o indirizzo), colonna Insediamento; senza date cerca in tutto l'archivio (max 2000 lotti).
- 14/10: Lotti ricevuti: cliente da elenco ArcLab (scrivi e scegli) e insediamento da tendina dei suoi insediamenti; testo libero come ripiego per il cliente.
- 14/10: Ordine da firmare: messaggio distinto per lotto inesistente o lotto senza campioni salvati.

## 15/10/2026 — Condizioni Generali: firma con codice OTP via e-mail
- Dopo Cass. Sez. III ord. 20945/2026 (la sola spunta non basta per le clausole vessatorie): nel Portale l'approvazione si firma con un codice di 6 cifre inviato per e-mail al Firmatario (10 minuti, 5 tentativi, 5 codici l'ora, reinvio dopo 60 s). Nel registro solo l'impronta del codice; codice legato all'impronta dei testi dichiarati. Modalita CaselleOtp.
- Tolta la firma grafica (mouse/dito) e la finestra di doppia conferma dalla pagina del Portale.
- Ricevuta: modalita e riga «firmata elettronicamente con codice OTP inviato a … il … e inserito il …».
- ServizioEmailSmtp spostato da Web a Dati (LaboratorioAI.Dati.Email), MailKit nel progetto Dati: lo usa anche il Portale. Portale: sezione Smtp in appsettings (password da user-secrets / appsettings.Production.json), in sviluppo Condizioni:EmailDiProva.
- Guida Condizioni aggiornata (le schermate della pagina di firma andranno rifatte).
- 15/10: ServizioEmailSmtp in Dati senza GetValue (pacchetto Binder assente).
- 15/10: ricerca clienti tollerante (RicercaNomi: ignora punteggiatura/spazi, ordina per pertinenza) in Condizioni e Consulenze amministrazione; Condizioni usa un elenco di suggerimenti proprio (suggerimenti.js) al posto del datalist.
- 15/10: Da Validare, analisi massiva a blocchi di 2 campioni con avanzamento (errore 524 Cloudflare oltre 100 s).
- 15/10: Ordine di Accettazione, allegato tecnico: nuova riga «Luogo di prelievo» (Campione.LuogoPrelievo); imballaggio, punto e luogo di prelievo, data prelievo, T° di ricevimento e controllo stampati solo se compilati (PDF e Word).

## 17/10/2026 — Limiti normativi, fase 1a: schede limite, fonti ufficiali, estrazione con l'AI
- Nuova pagina /LimitiNormativi (menu Ciclo analitico, dopo «Da Validare»): schede limite e fonti, con guida. Procedura «Gestione dei limiti normativi» Rev. 0.
- Schema `limiti`: FontiNormative, VersioniFonti (copia originale, testo letto, impronta SHA-256, data «vigente al»), LimitiNormativi (scheda per versione: codice LEG-/ACQ-/MOL-…, operatore ≤ < ≥ intervallo «assente in», valore, unità, n/c/m/M, tipo di limite, citazione, testo della segnalazione, validità, stato Proposta/Validata/Da riverificare/Respinta/Superata), AbbinamentiLimiti (parametri ArcLab). Nessuna cancellazione fisica. Migrazione da creare: LimitiNormativi.
- Fonti: «Aggiungi le fonti della fase 1» (Linee guida Legionella 2015, D.Lgs. 18/2023, Reg. 2073/2005, 2019/627, 853/2004, 2023/915), «Scarica» dall'indirizzo ufficiale o «Carica file» (PDF, HTML salvato, testo). Testo invariato = nessuna nuova versione.
- «Estrai con AI» in background (ServizioEstrazioneLimiti, fino a 10 minuti, niente errore 524): l'AI propone le schede con i parametri ArcLab abbinati; scartate le proposte la cui citazione non si trova parola per parola nel testo salvato e quelle già presenti.
- Validazione: Valida / Correggi / Respingi (motivo obbligatorio). Non valida chi ha proposto o corretto. Correggere una scheda validata crea una nuova versione «Proposta»; alla validazione la precedente diventa «Superata».
- Permessi limiti.consulta e limiti.valida (area Limiti normativi): da spuntare in «Utenti e ruoli». Home: contatore «da validare» solo per i validatori.
- ClientAnthropic: tempo massimo per chiamata (TimeoutSecondi per le chiamate normali, dedicato per i lavori lunghi); HttpClient con margine di 15 minuti.
- Test LimitiNormativiTest. Le segnalazioni in «Da Validare» arrivano con la fase 1b.
- 17/10: Scarica rifiuta le pagine di controllo anti-bot (salute.gov.it «Pagina di convalida del browser») e le pagine web al posto di un PDF; le versioni già salvate con quella pagina sono segnate «non è la norma» e non si possono mandare all'AI.
- 17/10: Agente fonti (strumenti/AgenteFonti), come l'agente ACCREDIA: sul PC dell'ufficio scarica le fonti EUR-Lex da Cellar (ultimo testo consolidato trovato con SPARQL) e Normattiva dalle API Open Data (tutti gli articoli e gli allegati vigenti) e le invia al server (api/fonti-agente, segreto LimitiNormativi:AgenteSegreto o quello dell'agente ACCREDIA; in sviluppo basta localhost). Sul server «Scarica» resta solo per le altre fonti.
- 17/10: Nuova versione di una fonte: le schede validate tratte da quella fonte passano a «Da riverificare». Fonti fase 1: aggiunta la Direttiva (UE) 2020/2184 (valori dell'Allegato I del D.Lgs. 18/2023, che in Gazzetta è un'immagine); indirizzi EUR-Lex sul numero CELEX di base.
- 17/10: Testo delle fonti HTML: una riga di tabella = una riga di testo con le celle separate da « | » (prima ogni cella andava a capo), tolti i segni del consolidato EUR-Lex (►M9, ◄) e i richiami di nota «( 7 )»; citazioni controllate anche a tratti nell'ordine (riga di tabella, parti omesse con «…»). Prima prova sul Reg. 2073: le 2 citazioni erano state scartate per questo.
- 17/10: Estrazione AI a più giri (fino a 4) quando la risposta supera i token, con l'elenco dei limiti già estratti; doppioni saltati solo nella stessa fonte, stesso valore in un'altra fonte = scheda creata con nota per chi valida; niente schede per parametri senza valore numerico.
- 18/10: Estrazione AI: parametri ArcLab tenuti in memoria 6 ore (timeout SQL su D.Lgs. e 2073), se ArcLab non risponde si prosegue senza abbinamenti; nell'esito i primi esempi di citazioni non trovate. Agente fonti: opzione --salva <cartella> per tenere una copia locale dei testi inviati.
- 18/10: Citazioni valide anche se brevi (righe di tabella come «Antimonio | 10 | μg/l»): almeno 10 caratteri utili con una cifra e il nome del parametro (prima ne servivano 15: scartati i parametri chimici della Direttiva 2020/2184).
- 18/10: Citazioni di 7-9 caratteri utili valide solo con l'unità dopo il valore («Rame | 2,0 | mg/l» sì, «Nitrati | 15» no); all'AI detto di non estrarre le tabelle di prestazione dei metodi (incertezza, LOQ, % del valore di parametro) né frequenze di campionamento.
- 18/10: Schede limite: ordinamento per parametro (schede dello stesso parametro vicine, segno «×2/×3» sui possibili doppioni), colonna Fonte, selezione multipla e «Respingi le selezionate» con un motivo unico (validazione sempre una per una).
- 18/10: Estrai con AI: si scelgono le famiglie da estrarre e l'AI assegna la famiglia a ogni scheda (una fonte come il Reg. 2073 produce insieme schede Molluschi e Alimenti); parametri ArcLab elencati per famiglia; doppioni per famiglia. Le famiglie scelte viaggiano nell'esito «In coda (famiglie: …)», nessuna modifica al database.
- 18/10: Schede limite, «validazione rapida»: sotto ogni scheda citazione, condizioni e parametri ArcLab; «Valida le selezionate» con nota facoltativa (stesse regole della validazione singola, una riga di registro per scheda; saltate quelle proposte o corrette da chi valida; avviso per le schede senza parametri ArcLab).
- 18/10: Schede limite: le spunte restano quando la tabella si ricarica (apertura di una scheda, aggiornamento automatico durante le estrazioni, cambio filtro); Valida/Respingi le selezionate agiscono solo sulle schede visibili con il filtro attuale; conferma anche per Respingi.
- 18/10: Verifica delle schede validate («quattro occhi»): controlli automatici (valore nella citazione, unità rispetto ad ArcLab, nome del parametro ArcLab, tipo di limite/famiglia, schede senza ArcLab, contraddizioni) e revisione con l'AI per fonte in background (conforme/dubbio/errato con citazione controllata; modello Anthropic:ModelloRevisione, vuoto = lo stesso). Rilievi chiusi con nota, Excel per giro. Nuove tabelle limiti.GiriVerifica e limiti.RilieviVerifica: migrazione da creare VerificaLimiti.
- 18/10: Fase 1b passo 1 — Categorie normative (dal testo «Matrice / categoria» delle schede degli Alimenti) e abbinamento delle matrici ArcLab alle categorie: proposta con l'AI in background, conferma in tabella (✓/✕, conferma in blocco, «nessuna categoria»). Nuova scheda «Categorie e matrici». Tabelle limiti.CategorieNormative e limiti.MatriciCategorie: migrazione da creare CategorieLimiti.
- 18/10: Fase 1b passo 2 — «Da Validare»: colori dei limiti normativi per campione (viola da correggere, rosso limite di legge superato, arancione da segnalare/dipende dalla fase, grigio non confrontabile, verde) calcolati sulle schede limite validate e sulle categorie confermate; controlli tecnici (unità, arrotondamento, parametro ripetuto, subappalto senza frase, prelievo dopo ricezione, tempi massimi ricezione→inizio prova, E. coli > coliformi, LOQ sopra il limite). Filtro per colore, ordinamento per gravità, riquadro rilievi nel dettaglio.
- 18/10: Limiti normativi, nuova scheda «Tempi massimi»: ore massime tra ricezione e inizio prova per famiglia o per singolo parametro ArcLab (il parametro prevale), modificabili da chi valida, righe disattivabili (non cancellabili); valori iniziali Acque 24, Legionella 48, Molluschi 24, Alimenti 48, Piscine 24. Nuova tabella limiti.TempiMassimiProva: migrazione da creare TempiMassimiProva.
- 18/10: Proposta abbinamenti con l'AI: se non ci sono categorie (nessuna scheda degli Alimenti) lo dice subito invece di accodare un giro destinato a fallire; messaggi «Proposta in corso/non riuscita» invece di «Revisione».
- 18/10: «Da Validare» — validazione del campione da LaboratorioAI: riquadro «Validazione» con stato ArcLab (giudizio in GiudCamp, analisi chiusa, richiesta giudizio del cliente), scelta del giudizio tra quelli della matrice (GiudizioMatrice, non sospesi) o 212 automatico per i clienti senza GiudizioConf, conferma in più per campioni rossi/viola, annullamento finché non è in ArcLab, apertura diretta con /Validazione?campione=<IdCampione>. LaboratorioAI scrive solo in scambio.GiudiziDaRiportare (una validazione attiva per campione, indice univoco); Palomar importa in ArcLab. Nuovo permesso validazione.conferma. Migrazione da creare: GiudiziDaRiportare.
- 19/10: «Da Validare», controllo tempi ricezione → inizio prova: si conta dalla data prevista di inizio = ricezione + Campione.RitardoAnalisi (ritardo programmato, es. shelf life); prima le shelf life risultavano tutte viola.
- 19/10: Spettanze dei consulenti a percentuale (De Angelis, Bacchiani, Remedia): Amministrazione → Spettanze consulenti e «Le mie spettanze». Calcolo sugli incassi AZW con ZONA del cliente (suoi clienti) e COMMESSA della riga (suo lavoro): a) consulenze 50%, b) analisi portate 10%, c) analisi interne dei suoi clienti 10%, d) primo anno di servizi di altri 10%, e) formazione di altri 10%, f) docenze 50% del fatturato, g) tarature 50%; contratti a versioni con date; gruppi di voci VOCICOST modificabili; acconti = sue fatture fornitore (centro FOR = docenze a ore, a parte); conguaglio annuale e chiusura che congela; Excel. Importazione AZW: COMMESSA sulle righe di fattura e note, fatture dei consulenti. Nuovo permesso spettanze.proprie. Migrazione da creare: SpettanzeConsulenti.
- 19/10: Spettanze consulenti: pulsante «Importa AZW ora» anche nella pagina (stessa importazione di Provvigioni); corretto il controllo dei permessi della pagina (403).
- 19/10: «Le mie spettanze» spostata nel menu Consulenza.
- 19/10: «Da Validare»: all'apertura i filtri (testo e colore) ripartono sempre vuoti (il browser li ripristinava e l'elenco risultava vuoto); il messaggio dice quale filtro è attivo, con il pulsante «Togli i filtri».
- 19/10: «Da Validare», controllo dei tempi massimi ricezione → inizio prova solo sulle prove eseguite internamente (escluse quelle in subappalto a laboratori esterni).

- 2026-10-19: pulsante «Aggiorna dati da AZW» in «Le mie provvigioni» e «Le mie spettanze» (max ogni 15 minuti, una sola importazione alla volta). Nessuna migrazione.
- 2026-10-20: Amministrazione → «Consuntivo per area» (costi e ricavi per area da AZW, contributo AMM in parti uguali, confronto anno prima, andamento mensile, dettaglio registrazioni, Excel, stampa). Nuova tabella dir.RegistrazioniAnalitiche (migrazione ConsuntiviPerArea), permesso consuntivi.consulta al ruolo Socio.
- 2026-10-20: Da Validare: parametro ripetuto ammesso 5 volte (unità campionarie) o 9 per l'istamina, viola solo se diverso; parametri indicatori acque/piscine superati (es. coliformi) ora rossi = non conforme. Nessuna migrazione.
- 2026-10-20: Consuntivo per area: sezione Grafici (utile per area con contributo vs anno prima, utile MARE.A progressivo, ricavi e costi per area, 10 voci di costo più alte), SVG senza librerie. Nessuna migrazione.
- 2026-10-20: Offerte di laboratorio (PDF e Word): colonna «U.M.» (unità di misura del metodo) nella tabella dei metodi. Nessuna migrazione.
- 2026-10-20: Limiti normativi: unità con specificazione della matrice («MPN/100 g di carne e liquido intervalvare») confrontabili con «MPN/100g»; pulsante «Ritira» per le schede validate (passano a Respinta con motivo, nessuna cancellazione). Nessuna migrazione.
- 2026-10-20: Analisi AI dei risultati: temperatura 0 (stesso dato, stesso giudizio), regole precise per BORDERLINE (non per «< valore» né per parametri senza limite di legge), riga finale «ESITO FINALE:» letta per il giudizio. Nessuna migrazione.
- 2026-10-20: Revisione AI dei limiti: corretto l'errore «Members 'm' and 'M' … cannot both bind» (campi m/M rinominati m_piccola/M_grande nel JSON inviato all'AI). Nessuna migrazione.
- 2026-10-21: Preventivi: rinnovo tacito facoltativo (spunta, predefinito sì; senza rinnovo testo in deroga all'Art. 3.3), campo Telefono del cliente, «Spett.le cliente» con tutti i dati da compilare a mano in prima pagina. Migrazione PreventiviRinnovoTelefono (SenzaRinnovoTacito, ClienteTelefono).
- 2026-10-21: Nuovo ruolo «Amministrazione contabile» (Silvia Migani, Federica Volponi), sola lettura: prefatturato, provvigioni, accordi, spettanze, segnalatori e compensi, consuntivo per area. Segnalatori visibili in sola lettura con provvigioni.consulta. Nessuna migrazione.
- 2026-10-21: Preventivi: spunta «Già pagato» per «Spett.le cliente» (riga Pagamento in prima pagina: GIÀ EFFETTUATO / da effettuare). Migrazione PreventiviGiaPagato.
- 2026-10-21: Offerta «Spett.le cliente»: e-mail sempre vuota da compilare a mano; pagamento con due caselle «Pagato» / «Non pagato» (Pagato spuntata se segnato in maschera). Utenti e ruoli: intestazione dei ruoli e colonna dei permessi fisse durante lo scorrimento. Nessuna migrazione.

## 21/10/2026 — Preventivi: «Nome cliente» e ricerca nel registro
- Nuovo campo `ClienteNome` (solo «Spett.le cliente»): in maschera «Nome cliente», in Word/PDF riga «Nome cliente» (vuota da compilare se non indicato). Intestazione invariata «Spett.le cliente». Migrazione: PreventiviNomeCliente.
- Registro preventivi: ricerca per numero (2026/012 o 12) o cliente (ragione sociale o nome) e intervallo di date offerta.

## 21/10/2026 — Pulsante «⟳ AZW» nella barra in alto
- Nuovo AzwController (`GET api/azw/stato`, `POST api/azw/aggiorna`), per tutti gli utenti autenticati, senza permesso dedicato. Stessa regola delle pagine personali: al massimo ogni 15 minuti, una importazione alla volta; dopo l importazione sincronizza le convenzioni. Audit `azw.aggiorna`.
- _Layout: pulsante accanto al nome utente, suggerimento con l ora dell ultimo aggiornamento, avviso con l esito e link «Ricarica la pagina». File wwwroot/js/aggiorna-azw.js, stili in sito.css.
- Promemoria all apertura: avviso «aggiorna AZW se ti servono calcoli contabili» con pulsante «Aggiorna ora»; una volta per sessione del browser e solo se i dati hanno più di 15 minuti.

## 21/10/2026 — Compensi soci (Direzione)
- Nuova sezione Direzione → «Compensi soci» e «Rimborsi spese soci». Definizione: claude/definizione-compensi-soci.md.
- Schema `soci`: Soci, AnniCompensi, PercentualiVociLaboratorio, CompensiSociAnno, PremiAreaLaboratorio, CategorieRimborsi, RimborsiSpese, RicevuteRimborsi. Migrazione: CompensiSoci.
- Permessi `compensisoci.consulta` (al ruolo Socio alla creazione) e `compensisoci.gestisci` (Amministratori); in più la pagina richiede un socio attivo collegato all'e-mail e, per modificare, il socio «gestore».
- Calcolo come il foglio Excel (MotoreCompensiSoci + test); RSPP, base laboratorio e percepiti da dir.RegistrazioniAnalitiche; recupero automatico dall'anno prima; chiusura/riapertura dell'anno con cifre AZW fissate.
- Importazione del foglio «2026x2025» del vecchio Excel con confronto dei totali; esportazione Excel; rimborsi con ricevuta facoltativa e maggiorazione per categoria.

## 22/10/2026 — Spettanze consulenti: percentuale del campionamento per le analisi esterne
- Contratto consulente: nuovo campo `PercCampionamentoEsterne` («b) esterne %»). Le analisi esterne (gruppo Analisi esterne, ANE) portate dal consulente usano questa percentuale; vuoto = come b). Test aggiunti.

## 22/10/2026 — Spettanze consulenti: filtro per date fatture e incassi
- Gestione e «Le mie spettanze»: filtro fatture dal/al e incassi dal/al, scorciatoie «Solo fatture dell anno (incassi fino a oggi)» e «Incassi dell anno di fatture degli anni prima»; vista filtrata ricalcolata da AZW, senza acconti e conguaglio.
- Nuova tabella «Per anno della fattura» (anche nella vista dell anno) e colonna «Data fattura» nei movimenti; Excel con foglio «Per anno fattura» e filtri. Nessuna migrazione.

## 22/10/2026 — Ciclo analitico: campioni in ritardo con avviso settimanale
- Nuova pagina «Campioni in ritardo» (permesso validazione.visualizza; impostazioni e «non mostrare più» con validazione.conferma). Campioni senza rapporto di prova oltre la soglia del tipo (famiglia della matrice; soglia a parte per il subappalto), dall inizio = ricezione + RitardoAnalisi. Gruppi: parametri mancanti, rapporto da emettere, subappalto. Excel.
- Avviso all apertura nei giorni impostati (impostazioni in app.Configurazioni, chiave CicloAnalitico.AvvisoRitardi). Tabella app.CampioniNascostiRitardi. Migrazione da creare.

## 22/10/2026 — Compensi soci: rimborsi trasferte da AZW
- Importazione AZW: tabella Viaggi (con MEZZI e Operatori_commerciale, collegate a AZW_07_Dati.accdb) in soci.TrasferteAzw. Rimborso = km x costo al km + autostrada + vitto e alloggio + costi diversi; solo mezzo privato (TipoMezzo 2); per data della trasferta.
- Prospetto: riga «Rimborsi trasferte» separata da «Altri rimborsi spese»; pagina «Rimborsi trasferte» per socio e mese, Excel. Soci.OperatoreTrasferteAzw (vuoto = nome del socio), AnniCompensi.TrasferteDaAzw (falso per l anno caricato dal vecchio Excel), CompensiSociAnno.TrasferteAzwChiusura. Migrazione da creare.
- 22/10/2026: in sviluppo (accesso di sviluppo attivo) l utente di sviluppo vede i compensi soci come il socio gestore, con un avviso in pagina.

## 22/10/2026 — Compensi soci: accessori e maturato non pagato per area
- In fondo al prospetto: accessori dei soci (indennità lab, premi area lab, RSPP, responsabile d area, premio, assicurazione, amministratore) per area, con fatturato e margine del consuntivo prima e dopo AMM e incidenza %; rimborsi a parte. Specchietto dei compensi maturati e non pagati (differenza − recupero) per area con margine rettificato. Excel: foglio «Accessori per area».
- Ripartizione per socio (CompensiSociAnno.QuotaFissaAmministrazione, RipartizioneAree): Maffei 16.000 AMM resto Lab; Vaccarini 6.000 AMM resto Lab; Sertori 50% Sicurezza 50% Formazione (RSPP tutta Sicurezza); Scaramucci Sicurezza; Giulini Igiene. Migrazione da creare.
- 22/10/2026: per area conta tutta la differenza ancora da pagare (non più differenza − recupero); ripartizione apposita della differenza (CompensiSociAnno.RipartizioneDifferenza; Vaccarini → Igiene). Migrazione da creare.

## 22/10/2026 — Consuntivo per area: rettifica con i compensi soci da pagare
- Spunta «Rettifica compensi soci» (solo soci, solo anno intero 1/1–31/12): righe «Compensi soci ancora da pagare», «Utile rettificato», contributo AMM dei compensi da pagare e «Utile rettificato con contributo AMM», con l'anno prima se presente nei compensi soci; anche nell'Excel.
- Da pagare = differenza del prospetto compensi (anche il debito degli anni prima), divisa per area come nel prospetto per area (Vaccarini → Igiene).
- Nessuna migrazione.

## 22/10/2026 — Importazione AZW: protezione della contabilità analitica
- La contabilità analitica (consuntivo, cruscotto Direzione, compensi soci) non si riscrive se il file AZW è più vecchio di quanto già importato: ultima registrazione indietro di più di 7 giorni, file senza registrazioni o meno del 90% delle righe. Il resto dell'importazione procede.
- Avviso nel messaggio di «⟳ AZW» (in rosso), nella pagina Provvigioni e sotto i filtri del Consuntivo. Nuovo `Core/Direzione/ControlloContabilitaAnalitica.cs` con test. Nessuna migrazione.

## 23/10/2026 — Tracciato (tracciabilità per produttori alimentari): base del progetto
- Nuovi progetti nella soluzione: `LaboratorioAI.Tracciabilita.Core` (entità, regole, motori), `.Dati` (contesto EF Core), `.Web` (sito su http://localhost:5082) e `LaboratorioAI.Tracciabilita.Tests`. Servizio a canone «by MARE.A» per produttori (prima piadine/pinsa, poi ittico e altri settori); progetto documentato in `claude/analisi-tracciabilita.md`.
- Database separato `Tracciabilita` (schema `trac`): i dati dei clienti del servizio non stanno mai in `LaboratorioAI`. Nessuna scrittura su ArcLab né AZW, nessun collegamento a ArcLab in questa fase.
- Modello a eventi: lotti, movimenti in sola aggiunta (giacenza = somma, correzione = storno), lotti in uso, produzioni con consumi (proposto/confermato/modificato), spedizioni, trasferimenti tra insediamenti, richiami e simulazioni, allergeni (Reg. UE 1169/2011).
- Isolamento tra aziende su più livelli: filtro automatico per azienda, controllo in salvataggio, nessuna cancellazione fisica (solo alla chiusura del servizio, solo gestore); trigger e sicurezza a livello di riga di SQL Server in `VincoliSicurezzaSql` (sicurezza a livello di riga spenta finché non collaudata).
- Motori con test: codice lotto (giorno dell'anno, es. `296`, `296-CAT-2`), proposta lotti per ricetta, rintracciabilità a monte e a valle su più livelli, giacenze e storni, controlli di coerenza.
- Sito minimale (pagina iniziale e `/stato`); accesso con utenti e ruoli per azienda, schermate e importazione dal vecchio Access nelle consegne successive. Avvio: `Avvia_Tracciato.bat`.
- Migrazione `Iniziale` da creare (contesto `ContestoTracciabilita`), poi `database update` su `Tracciabilita_Test`.

## 24/10/2026 — Tracciato: accesso con e-mail e password
- Pagina di accesso (`/Accesso`) con e-mail e password, uscita (`/Esci`), sessione in cookie cifrato (8 ore, scorrevole). Utenti personali per azienda: servono al registro attività. Password di almeno 12 caratteri, impronta con l'hasher standard di ASP.NET Core.
- Sicurezza: stesso messaggio per e-mail sconosciuta e password sbagliata, tempi simili, blocco di 15 minuti dopo 5 tentativi falliti, esiti scritti nel registro attività, controllo a ogni richiesta che utente e servizio dell'azienda siano ancora attivi (sospendendo un utente la sessione cade subito).
- Primo utente gestore creato all'avvio da `Tracciabilita:GestoreIniziale:Email` / `:Password` (user-secrets, mai nel repository). `Utenti`: nuove colonne `TentativiFalliti` e `BloccatoFinoUtc`. **Migrazione da creare** (`AccessoUtenti`).
- Il sito ora ricava azienda e gestore dalla sessione; senza accesso il database non mostra nessun dato. Ruoli per insediamento e scelta dell'insediamento: consegna successiva.

## 24/10/2026 — Tracciato: pagine del gestore e inviti
- Area riservata al personale MARE.A (`/Gestione`): elenco aziende, creazione azienda (con prima sede e impostazioni), sedi aggiuntive (rispetto del limite contrattuale), utenti con ruolo e sede, stato del servizio (attivo, sospeso, in chiusura), registro attività consultabile e filtrabile per azienda.
- Invito: alla creazione di un utente si genera un link monouso valido 7 giorni con cui la persona sceglie la password (`/Invito/...`). Nel database resta solo l'impronta del codice. Lo stesso meccanismo serve da «Reimposta password». Per ora il link lo copia e lo manda il gestore; l'invio automatico via e-mail è la consegna successiva.
- Disattivando un utente la sua sessione cade alla richiesta successiva. Ogni azione del gestore è scritta nel registro.
- `Utenti`: nuove colonne `ImprontaInvito` e `ScadenzaInvitoUtc`. **Migrazione da creare** (`InvitiUtenti`).

## 24/10/2026 — Tracciato: importazione dal vecchio programma Access
- Nuovo progetto `LaboratorioAI.Tracciabilita.Importazione` (console, da lanciare dalla cartella principale). Legge il file Access in sola lettura con il driver ODBC a 64 bit: non scrive mai nel file Access né in ArcLab/AZW.
- `prova`: rapporto sul contenuto, proposte di abbinamento di fornitori e articoli in due file CSV da compilare in Excel (`Documenti\ImportazioneTracciato`, fuori dal repository perché contengono dati reali), righe sospette con il numero di riga.
- `importa`: scrive solo in un database di prova (nome che finisce per `_Test`), in una transazione, rilanciabile senza duplicati. Fornitori (per codice del vecchio programma), categorie (matrici), articoli, legami articolo-fornitore, lotti, accettazioni e movimenti. Storico: i lotti con data di impegno entrano chiusi (carico e uscita di chiusura «storico importato»), restano in magazzino solo quelli senza impegno.
- Nessuna nuova migrazione.

## 26/10/2026 — Da Validare: correzioni ai limiti; Preventivi: «Duplica»
- Limiti: attività dell'acqua (aw) adimensionale (niente più «unità di misura mancante»); negli alimenti e molluschi MPN e ufc non si confrontano mai (la scheda non si applica, nessun rilievo); nuova etichetta azzurra «Nessun limite di legge» quando nessuna scheda si applica al campione («Nei limiti» solo se c'è stato un confronto). Filtro colori aggiornato.
- AI: regola per l'acqua di rete (conta colonie a 22/36 °C senza valore di legge: mai BORDERLINE né NON CONFORME). Le analisi archiviate vanno rieseguite.
- Preventivi: pulsante «Duplica» (registro e scheda): nuova bozza con le stesse righe e prezzi, data di oggi, numero al salvataggio, revisione Condizioni in vigore; righe con prezzo di oggi diverso segnalate («oggi: … € usa»), ricalcolate se si cambia cliente. Nuovo campo `Preventivi.IdPreventivoOrigine` → migrazione `PreventiviDuplica`.

## 27/10/2026 — Preventivi: ricerca controllo per ID e prezzi delle commesse attive
- Casella «cerca solo per ID»: mostra gli ID che iniziano con le cifre digitate; l'ID esatto compare sempre per primo (anche nella ricerca per nome).
- Accanto a ogni controllo (suggerimenti e righe del preventivo): «commesse attive: min–max € (n)», dalle commesse di laboratorio non scadute di tutti i clienti (sola lettura ArcLab). Nessuna migrazione.

## 28/10/2026 — Ricerca errori: prezzi commesse ArcLab ↔ listini Marea
- Nuova sezione 10: commesse di laboratorio attive di ArcLab (per insediamento e controllo) confrontate con `Marea.dbo.Listini` (cliente via `Marea.Clienti.IDArcLab`, clienti non obsoleti). Fa fede ArcLab. Casi: prezzo diverso (con differenza), manca in Marea, solo in Marea, prezzi diversi tra insediamenti. Filtri per caso e cliente/controllo, esportazione Excel. Sola lettura. `Core/Repository/ConfrontoPrezziMarea.cs` con test. Nessuna migrazione.
- 28/10/2026: conteggio «Commesse con prezzo diverso da Marea» nel Cruscotto controlli (casella 10, «Apri» porta alla sezione già filtrata) e in evidenza in cima ai risultati della sezione 10.
- 28/10/2026: Ricerca errori, nuova sezione 11 «Commesse: altre differenze ArcLab ↔ Marea» (anche nel cruscotto): nome controllo diverso nei listini, commessa mancante in Marea, non attiva in ArcLab, insediamento diverso, controllo non riconoscibile nella descrizione, parametri diversi (per nome, unità campionarie accorpate). Fa fede ArcLab. `Core/Repository/ConfrontoCommesseMarea.cs` con test. Nessuna migrazione.
- 28/10/2026: confronto ArcLab ↔ Marea per contratto: Listini.IDContratto = commessa.NContratto (+ controllo); senza contratto, per cliente e controllo. Sezione 11: la descrizione del listino si confronta con commessa.DescrIncarico (da cui Marea la copia), non più con il nome del controllo.
- 28/10/2026: sezioni 10 e 11 con le date della commessa ArcLab (DataCommessa, DataUltimoRinnovo) e l'ultima modifica del listino nel portale, anche nell'Excel.
- 28/10/2026: sezioni 10 e 11 limitate ai clienti attivi in ArcLab (Clienti.Attivo = 1) e con codice contabilità, sia per le commesse ArcLab sia per listini e commesse di Marea.
- 28/10/2026: sezione 11, nuovo caso «Cliente attivo nel portale ma non in ArcLab»: clienti non obsoleti in Marea che in ArcLab non sono attivi, non hanno codice contabilità, non esistono o non sono collegati; con righe di listino, commesse e ultimo accesso al portale.
- 28/10/2026: il portale prende solo le commesse con numero di contratto (verificato sui dati): «Manca in Marea» (sezioni 10 e 11) solo per commesse con NContratto. Nuova sezione 12 «Commesse attive senza numero di contratto» (errore da sistemare in ArcLab), con filtro per uso, cruscotto ed Excel. Colonna «Ultimo campione» (ultimo lotto ricevuto sulla commessa) nelle sezioni 10, 11 e 12.

## 29/10/2026 — Telefono del cliente dall'anagrafica AZW
- Preventivi analisi: scegliendo un cliente ArcLab il telefono si precompila dall'anagrafica AZW (ANACF), come P.IVA, indirizzo ed e-mail; resta modificabile ed è stampato in prima pagina.
- Contratti di consulenza: nuovo campo «Telefono» del committente (da AZW al caricamento del cliente, modificabile), stampato accanto all'e-mail. Migrazione `PreventiviConsulenzaTelefono`.
- Ricerca del cliente AZW estratta in `Dati/Consulenza/AnagraficaAzw.cs` (stessa regola: codice cliente, codici delle commesse, P.IVA, C.F.).
- 29/10/2026: Da Validare, corretto: se durante un'analisi AI si apriva un altro campione, il risultato (testo ed etichetta nell'elenco) finiva sul campione aperto invece che su quello analizzato. Ora va sempre al campione analizzato; se non è aperto compare un avviso. I pulsanti di analisi mostrano lo stato del campione aperto. Solo JavaScript.
- 29/10/2026: colonna «Redattore» (chi ha creato il preventivo) negli elenchi dei preventivi analisi (IdUtenteCreatore) e consulenza (utente di creazione); nelle consulenze resta anche «Consulente». Nessuna migrazione.
- 29/10/2026: preventivi consulenza in due fasi (Fase 1 obbligatoria, Fase 2 opzionale, testi liberi: titolo, descrizione, condizione di attivazione); ogni attività assegnata a una fase; totali separati (Fase 2 fuori dal corrispettivo); nel contratto le due sezioni e le righe economiche separate; nelle commesse da compilare nota «Fase 2». Attività «personalizzata» (solo Laboratorio AI, tipo commessa 5, IdTipoIncarico −5, creata in automatico e mai disattivata da «Allinea»): nel preventivo titolo, unità, testo, modalità e prezzo liberi. Migrazione `PreventiviConsulenzaFasiPersonalizzate`.

## 29/10/2026 sera – Preventivi consulenza: blocchi di quotazione (osservazioni di Ludo)
- Le «due fasi» sono sostituite dai **blocchi di quotazione**, quanti se ne vuole: titolo e descrizione liberi, totale proprio, i totali non si sommano. Nuova tabella `cons.BlocchiPreventivoConsulenza`; nelle righe `Fase` → `Blocco`; tolti `DueFasi`, `Fase1/2*`, `TotaleFase2*` (solo dati di prova).
- Elenco: il totale è quello del primo blocco, con «+ altri N blocchi».
- Contratto: fascia per il blocco, attività come sottotitolo (omesso se ripete il blocco), righe «per conoscenza» al loro posto, «IVA esclusa» su ogni prezzo, totale per blocco, tabella riassuntiva dei blocchi, linee divisorie, titoli tenuti col testo, nuova pagina per Condizioni economiche e per Condizioni generali e firme. Le analisi restano una sezione a sé.
- Migrazione da creare: `PreventiviConsulenzaBlocchi`.

## 03/11/2026 — Tarature: carta intestata e committente; Monitor: seriale attivo e limiti; Scadenziario clienti: stati e filtri
- Rapporti di taratura (termometri, incubatori, mappatura, bilance): stessa carta intestata (intestazione e piè di pagina) per tutti (`Documenti/CartaIntestataRapporti.cs`). Cliente e insediamento ArcLab in campi propri («Committente», modulo JS `committente-taratura.js`), stampati in testata; l'insediamento solo se indicato. Nome file con il cliente.
- Identificazione dello strumento del cliente libera (marca, modello, matricola): non propone più l'anagrafica clienti ma gli strumenti di quel cliente già tarati. Incubatori: il misuratore è sempre interno (nessuna scelta di origine). Rapporti salvati prima: il cliente si ricava dallo strumento («Origine: Cliente»).
- Monitor Econorma → Sonde: il seriale confrontato con ArcLab è quello attivo per EconormaAcquisizione (`temperature.StoricoSerialiSonde`), non quello di `MappaSonde` (scritto alla prima sincronizzazione e mai aggiornato). Colonna «Limiti monitoraggio» e pagina «Allinea limiti da ArcLab…»: anteprima delle differenze, copia dei limiti di ArcLab in `temperature.Apparecchiature` solo per le apparecchiature spuntate (nuovo permesso `monitortemperature.limiti`). Gli allarmi già registrati non cambiano. La vecchia pagina del sito MonitorTemperature scriveva in `dbo.Apparecchiature`, che non esiste più.
- Scadenziario, termometri clienti: stato «in uso / rinnovata / dismessa» (come le colonne Rinnovato e Dismesso del vecchio Excel), pulsanti sulla riga, proposta di rinnovo dopo una taratura nuova (stesso cliente e tipologia, da spuntare; `Core/Tarature/RinnoviTermometri.cs` con test). Filtri per cliente, riferimento, stato e preavviso in giorni; nascoste le «in uso» scadute da oltre 12 mesi (conta la data di scadenza).
- Migrazione da creare: `TaratureCommittenteRinnovi`.
- 03/11/2026: Metodi e Controlli, «Dai metodi ai controlli»: casella «Prendi i metodi da un controllo» (nome o ID). I metodi del controllo entrano tra quelli scelti; aggiunte le altre prove, «Cerca controlli» con «tutti i metodi» trova i controlli che li contengono (richiesta di Zatterin). Solo JavaScript e vista, nessuna migrazione.
- 03/11/2026: Taratura incubatori, misuratore: testo «misuratore associato alla cella o all'apparecchiatura sulla quale si legge la temperatura da confrontare con il CDR». Il misuratore segue l'origine dell'apparecchiatura (interno: elenco ArcLab; del cliente: testo libero con i misuratori del cliente già tarati, nuovo `api/incubatori/misuratori-cliente`). Nessuna migrazione.
- 03/11/2026: Termometri clienti, tipo e servizio. Tipo: a sonda, a gabbia, pirometro (anche «a infrarossi»), datalogger, altro; servizio: solo taratura oppure termometro nuovo fornito da noi + taratura. Si scelgono nella taratura termometri (passano allo scadenziario) e nella scheda dello scadenziario; colonne e filtri nello scadenziario. All'avvio il tipo delle righe esistenti si ricava dalla tipologia (SONDA → a sonda, PIROMETRO/INFRAROSSI → pirometro…), il servizio dell'archivio è «solo taratura». La proposta di rinnovo confronta il tipo. Migrazione da creare: `TermometriTipoServizio`.

## 05/11/2026 — Tabelle ordinabili; ID controllo in Commesse (richieste di Zatterin)
- In tutto il sito un clic sull'intestazione di una colonna ordina la tabella (crescente/decrescente, ▲▼): numeri all'italiana, date, testo; valore esplicito con `data-ordina`. `wwwroot/js/tabelle-ordinabili.js` nel layout. Clienti da seguire: valori grezzi per semaforo, importi, variazione, perdita, campioni e ultimo campione.
- Ricerche → Commesse (laboratorio): colonna «ID controllo».
- 05/11/2026: Da Validare, limiti: nei piani a 3 classi (n, c, m, M) un risultato «< x» con x tra m e M non è più viola (osservazione di Bertozzi, 9713/01 Enterobatteriacee 5 UC); resta viola se x supera M. Rilievi identici (stesso testo, più unità campionarie) in una riga sola con «(N prove)».
- 05/11/2026: Clienti da seguire, colonna «In corso»: campioni ricevuti dall'ultimo mese intero in poi, che si fatturano il mese dopo (valore a listino, fuori dal semaforo).
- 05/11/2026: Preventivi analisi, insediamento facoltativo per riga di controllo: il prezzo di commessa si prende da quella sede (poi dal cliente, poi listino), stampato nell'offerta sotto il controllo. Migrazione da creare: `PreventiviRigaInsediamento`.
- 05/11/2026: Metodi e Controlli, «Dai metodi ai controlli»: nei suggerimenti, sotto norma e parametro, ID del metodo, denominazione della riga (se diversa), sigla, riferimento del metodo, unità di misura e dettagli; la ricerca trova anche questi (Zatterin: prove su superfici che sembravano uguali). I metodi scelti mostrano l'ID. Nessuna migrazione.

## 05/11/2026 — Analisi AI con i limiti di legge (piscina 9379/01)
- Il prospetto dell'AI riporta, per ogni prova, i limiti di legge validati in Limiti normativi che si applicano al campione («[limite di legge: … (scheda)]»), con la stessa regola del controllo automatico (MotoreSegnalazioni.LimitiPerProva).
- Nuova query ArcLab in sola lettura: RepositoryLimitiArcLab.ProveCampioneAsync (prove di un campione qualsiasi).
- Istruzioni all'AI: fuori dal limite di legge = NON CONFORME; vietato citare intervalli «configurati» non presenti; nel dubbio DA VERIFICARE (mai CONFORME per mancanza di limite).
- Nuovo esito finale «DA VERIFICARE» (giudizio NonDeterminato, mostrato come «Da verificare»). Nessuna migrazione.
- Test: MotoreSegnalazioniTest +2.

## 05/11/2026 — Richieste analisi privati (Mod. Com. 05A)
- Nuova pagina Ciclo analitico → «Richieste analisi privati» (/RichiestePrivati), permesso `richiesteprivati.gestione` (Permessi.Tutti + DatiIniziali).
- Dati cliente (nome, CF, indirizzo, telefono, e-mail, ritiro RdP, pagamento alla consegna del campione o del RdP), campione (matrice ArcLab, punto, data/ora, contenitore Imballaggio ArcLab + fornito da, temperatura), prove dalle commesse in vigore del cliente MAF2 con prezzo IVA inclusa, tempi proposti 10/20 gg lavorativi (Legionella ed esterne 20) modificabili, giudizio di conformità con norma (tendina dalle norme con limiti validati per la matrice) e supplemento 50 € IVA inclusa.
- Nuove tabelle preventivi.RichiesteAnalisiPrivati e preventivi.RigheRichiestaAnalisiPrivati → MIGRAZIONE DA CREARE (RichiesteAnalisiPrivati).
- Modulo Word dal modello wwwroot/docx/Modulo_Richiesta_Analisi_Privati.docx (segnaposto {{…}}), compilato o in bianco. Dalla bozza: Mod. Com. 06 → 05A, Art. 8.2 corretto, tolti allegato interno e segni di revisione.
- ArcLab solo in lettura: RepositoryCommesse.ControlliCommesseClienteAsync; ServizioSegnalazioniLimiti.NormePerMatriceAsync.
- Test: RegoleRichiestePrivatiTest (6).
- (stessa sera) Il modulo diventa **Mod. Com. 05B** e non contiene più le Condizioni: le richiama (Mod. Com. 05A Rev. 0) insieme all'informativa privacy (**Mod. Com. 05C Rev. 0**), da consegnare stampate al cliente. Condizioni separate in docs/Condizioni_Fornitura_Clienti_Privati_Mod_Com_05A_Rev0_BOZZA.docx (8.2 corretto, art. 11.1 richiama il 05C).
- (20:20) Richieste privati: ricerca dei controlli MAF2 in una tabella larga (nome, ID o prova) con «Prove» per vedere il dettaglio prima di aggiungere; nei controlli scelti l'elenco prove con metodo. Modulo 05B e Condizioni 05A su carta intestata MARE.A (stessi loghi di offerte e ordini). Messaggio chiaro se manca la migrazione (prima: «Errore 500»).

## 06/11/2026 — Ordine di Accettazione per i privati
- Dalla maschera «Richieste analisi privati» si genera ora l'**Ordine di Accettazione per i privati** (Mod. Com. 05B) con lo stesso aspetto degli Ordini di Accettazione: carta intestata, riepilogo con prezzi IVA inclusa (totale, di cui imponibile, di cui IVA), pagamento, consegna del RdP, riquadro condizioni adattato alle Condizioni per i privati (Mod. Com. 05A), allegato tecnico (prelievo: Cliente; fuori limite; giudizio e pareri; tempi; prove per controllo con §), sottoscrizione, approvazione specifica 1341-1342 e consenso facoltativo. Anche in bianco. Nuovi file: OrdinePrivatoDocx.cs, TestiOrdinePrivato.cs; in OrdineAccettazioneDocx solo helper resi internal.
- Maschera: comunicazione anticipata dei fuori limite (predefinito no), giudizio e pareri (predefinito no), consenso comunicazioni commerciali (facoltativo), imponibile e IVA sotto il totale.
- Nuovi campi RichiesteAnalisiPrivati.ComunicazioneFuoriLimite e ConsensoComunicazioni → MIGRAZIONE DA CREARE (RichiestePrivatiOrdine). Il totale imponibile ora comprende il supplemento scorporato.
- Il modello Modulo_Richiesta_Analisi_Privati.docx non è più usato (si può eliminare).
- docs: Condizioni 05A rifatte dalla nuova bozza (8.2 corretto, 11.1 richiama 05C, su carta intestata); Informativa privacy con codice Mod. Com. 05C Rev. 0 in intestazione.

## 06/11/2026 — Preventivi: insediamento in offerta solo se spuntato (richiesta Zatterin)
- Nuova casella «Riporta nell'offerta l'insediamento scelto sulle righe» (Preventivo.MostraInsediamenti, predefinito no). Senza spunta l'offerta è come prima; l'insediamento sulla riga continua a servire per il prezzo. → MIGRAZIONE DA CREARE (PreventiviMostraInsediamenti).
- (13:45) Ordine privati, Sottoscrizione: la frase finisce con «l'informativa sul trattamento dei dati personali clienti privati» (senza codice).
- (14:10) Ordine privati in bianco: «Allegato 1» con i controlli delle commesse MAF2 (prezzo IVA inclusa, tempi, prove come nell'allegato tecnico, § e frasi dei laboratori terzi).

## 06/11/2026 — Ordini di Accettazione dei lotti MAF2 con il modello dei privati
- In «Ordini di Accettazione» i lotti del cliente con codice contabilità MAF2 (Spettabile cliente) escono, in Word e PDF (anche portale e «Stampa da firmare»), con l'Ordine di Accettazione per i privati (Mod. Com. 05B): destinatario «Spettabile cliente – <Campione.LuogoPrelievo>», prezzi IVA inclusa con imponibile e IVA, condizioni 05A, prelievo del Cliente, fuori limite e giudizio da ArcLab (senza indicazione: no), pagamento e consenso da spuntare a mano. Tutti gli altri clienti invariati.
- OrdineAccettazione.ClienteCodContabilita (da Clienti.CodContabilita, sola lettura). OrdinePrivatoDocx riscritto su un modello unico (bianco, maschera, lotto ArcLab); PDF dei privati per conversione del Word.
- Ordine in bianco: casella da spuntare accanto a ogni controllo dell'Allegato 1.

## 06/11/2026 — Invio campioni ai laboratori esterni
- Nuova pagina Ciclo analitico → «Invio campioni ai lab esterni» (/InviiLaboratoriEsterni), permesso `labesterni.invio` (Permessi.Tutti + DatiIniziali).
- Dalla query Access di MARE.A: campioni non certificati, data analisi (DataRic + RitardoAnalisi) nel periodo, prove del laboratorio non esitate (nessun valore, non verificate) e non escluse/annullate. Laboratorio preselezionato: Centro Ricerche Marine (-867474552).
- Excel (ClosedXML) con le colonne della query, una riga per campione e prova; e-mail ai destinatari del laboratorio, Cc e Reply-To refertazione@mare-a.com. IServizioEmail.InviaConAllegatiAsync: nuovo parametro opzionale «copia» (Cc).
- Nuove tabelle accettazione.ContattiLaboratoriEsterni, InviiLaboratoriEsterni (con l'Excel inviato), RigheInvioLaboratorioEsterno («già inviato») → MIGRAZIONE DA CREARE (InviiLaboratoriEsterni).

## 10/11/2026 — Ricerca fatture per descrizione (Amministrazione)
- L'importazione da AZW legge anche le righe dei documenti di vendita dal 2019 (TABFST01 testata, TABFST02 righe; FE fatture, CE note di credito) e le ricompone in voci con il testo completo della fattura (riga con prezzo + righe di solo testo TIPRIG=1). Tabella di lavoro dir.VociDocumentiVenditaAzw → MIGRAZIONE DA CREARE (VociDocumentiVenditaAzw). Un errore di lettura non blocca il resto dell'importazione.
- Nuova pagina Amministrazione → «Ricerca fatture per descrizione» (/RicercaFatture): periodo, più parole separate da «;» (senza maiuscole/accenti), cliente, tipo documento; totale imponibile (note di credito in negativo), n. fatture/note/clienti, Excel.
- Permesso `ricercafatture.consulta`, assegnato una volta ai ruoli Socio e Amministrazione contabile (Migani, Volponi); Amministratori come sempre.

## 11/11/2026 — Ricerca fatture per descrizione: costi, aree, commesse, zone e riquadri
- Pagina /RicercaFatture: «Cosa cercare» ricavi / solo fatture / solo note / costi / ricavi e costi; testo facoltativo; filtri per area (centri accorpati come nel Consuntivo per area, scelta multipla), cliente/fornitore con suggerimenti, chi ha fatto il lavoro (commessa AZW) e chi gestisce il cliente (zona AZW); riquadri riassuntivi (ricavi netti, costi, differenza, righe) e totali per area su tutte le righe filtrate; a video max 5.000 righe; Excel con foglio «Totali».
- Costi = registrazioni della contabilità analitica (dir.RegistrazioniAnalitiche) con voce non di ricavo, in positivo; testo cercato nella descrizione e nel nome del fornitore.
- Commessa delle voci di vendita senza commessa: quella della contabilità analitica della stessa fattura (AzwRigheFattura) se unica.
- Importazione AZW: cliente/fornitore di ogni registrazione analitica (TESTANA per ANNREG+NUMREG, nome da ANACF) → nuove colonne ClienteFornitore, CodiceControparte, RagioneSocialeControparte; se la lettura fallisce l'importazione prosegue con un avviso.
- Nuova tabella provv.StoricoZoneClienti: a ogni importazione si registrano i cambi di zona dei clienti; ogni documento prende la zona valida alla sua data (prima della prima rilevazione: la prima zona conosciuta).
- MIGRAZIONE DA CREARE: RicercaDocumentiCostiZone.
- Definizione: claude/definizione-ricerca-documenti-azw.md. Test: RicercaDocumentiAzwTest.

## 12/11/2026 — Controlli per matrice e prezzo medio pesato
- Metodi e Controlli: nuovo riquadro «Controlli per matrice» (una o più matrici ArcLab, periodo di ricevimento, predefinito ultimi 12 mesi): controlli usati sui campioni, dal più usato, con campioni, clienti e — con il permesso metodi.prezzi — prezzo minimo, medio pesato e massimo; pulsante «Parametri» (metodi del controllo) ed Excel. Contano solo le commesse di laboratorio attive con campioni nel periodo (esclusa MIRKO1).
- Prezzo medio pesato per cliente (media delle commesse di ogni cliente, poi media tra i clienti: ogni cliente conta uno) aggiunto dove c'erano minimo e massimo: dettaglio del controllo in Metodi e Controlli, prezzi delle commesse attive nei Preventivi.
- Sola lettura su ArcLab, nessuna migrazione. Test: StatistichePrezziTest.

## 14/11/2026 — Monitor Econorma: timeout di «Controllo» e «Differenze»
- In produzione le pagine Controllo e Differenze andavano in timeout (oltre 30 s) con circa 100.000 misure: la query univa Misure1 con Misure su IdSonda + DataOra (Misure non ha indici su queste colonne) e poi con la vista vw_StoricoTemperature, che rilegge tutta Misure.
- Riscritte le due query: sonda, apparecchiatura e limiti presi direttamente da Sonde / AssegnazioneSonde / Apparecchiature (stessi join della vista), Controllo senza più Misure; filtro sulle date sempre valorizzato (dal 1900 / al 9999 al posto di NULL) e OPTION (RECOMPILE); elenco sonde di Controllo dalla tabella Sonde.
- Nessuna modifica alle tabelle Econorma, nessuna migrazione. Differenza di comportamento: in Controllo compaiono anche le misure di Misure1 senza la gemella in Misure.

## 16/11/2026 — Controllo pubblicazione certificati (Ciclo analitico)
- Nuova pagina /ControlloPubblicazione: confronta i certificati spediti in ArcLab (certificato.DataSped) con quelli caricati sul portale clienti (Marea.dbo.Entries, tipo «Certificato», senza Allegati A); aggancio con NCertificato contenuto in NomeFile o Titolo; controparte cercata con 30 giorni di margine.
- Quattro controlli con contatori: date diverse (con «firmato dopo la pubblicazione»), solo ArcLab, solo portale (facoltativo: nascosti gli esterni con nome regolare), caricati più volte (la versione inglese non conta). Excel con un foglio per controllo. Periodo massimo 6 mesi.
- Permesso nuovo certificati.controllopubblicazione (assegnato solo agli amministratori: da dare ai ruoli in Utenti e ruoli). Sola lettura su LabAnalisiDati e Marea, nessuna migrazione.

## 16/11/2026 — Bilance: max incertezza ammessa in % del carico minimo di linearità
- Il campo «Max incertezza ammessa» è ora una percentuale del carico minimo (diverso da zero) della prova di linearità, come già scritto nel rapporto; prima il programma confrontava l'incertezza estesa massima con il valore come se fosse in grammi (0,02 g).
- Conforme se l'incertezza estesa massima è inferiore al limite = % × carico minimo; il risultato a video e il rapporto mostrano percentuale, carico minimo e limite in grammi.
- Valore predefinito 2; indicazione sotto il campo: strumenti interni sempre 2%, bilance dei clienti dal 2 al 5% secondo il loro autocontrollo, in assenza di dati 3%.
- All'avvio le tarature salvate con il vecchio valore (minore di 1) passano a 2. Nessuna migrazione. Test: Conformita_in_percentuale_del_carico_minimo.

## 16/11/2026 — Controllo pubblicazione certificati: query più veloce (errore 524 in produzione)
- Con periodi lunghi la pagina superava i 100 secondi di Cloudflare (errore 524). Abbinamento ora per uguaglianza sul numero certificato ricavato dal nome regolare del file (gg-mm-aa-NCertificato-...), con la ricerca dentro il testo solo per i file rimasti senza abbinamento; «Solo portale» cerca il certificato ArcLab solo tra quelli dell'anno del periodo e del precedente; margine ai bordi ridotto da 30 a 15 giorni.

## 16/11/2026 — Validazione: «Avvisare il cliente» (Campione.Avviso_Cliente)
- Nella validazione del campione (Da Validare) nuova casella «Avvisare il cliente (parametri fuori specifica)», sempre non spuntata: la mette chi valida. LabAI mostra l'etichetta «Avviso cliente» se in ArcLab è già impostato.
- Nuovo campo scambio.GiudiziDaRiportare.AvvisoCliente (MIGRAZIONE DA CREARE: ValidazioneAvvisoCliente); in ArcLab l'importazione di Palomar lo riporta in Campione.Avviso_Cliente (solo a sì, non lo toglie mai).

## 16/11/2026 — Controllo pubblicazione: «Solo ArcLab» dice cosa c'è sul portale
- Per ogni certificato spedito ma non trovato nel periodo, la pagina cerca sul portale qualsiasi file con quel numero (qualsiasi data e tipo) e lo spiega: «non trovato», «solo l'Allegato A: manca il certificato» oppure «caricato il …, fuori periodo: spedizione in ArcLab diversa di N giorni» (es. 2089-02-10A26: caricato il 22/04, DataSped in ArcLab 08/09). Colonne nuove anche nell'Excel.

## 16/11/2026 — Consuntivo: grafico delle 10 voci di costo
- Titolo esplicito: totale MARE.A di tutte le aree, rettifiche comprese.
- Tooltip di ogni barra con la divisione per area (es. Formazione 16.000 · Sicurezza 16.000).


## 17/11/2026 — Clienti e insediamenti non allineati con il portale
- Nuova pagina «Clienti e insediamenti» (Ciclo analitico), senza date: insediamenti ArcLab con campioni ricevuti negli
  ultimi 6/12/24 mesi che sul portale (Marea.Insediamenti / Marea.Clienti) mancano, sono disattivati o sono collegati al
  cliente sbagliato. Con Excel. Stesso permesso del Controllo pubblicazione certificati.
- Controllo pubblicazione certificati: nuovo riquadro e foglio Excel «Clienti e insediamenti» con lo stesso controllo,
  limitato agli insediamenti con certificati spediti nel periodo scelto.
- Casi: mancano cliente e insediamento; manca l'insediamento; insediamento disattivato; cliente disattivato;
  insediamento sotto un altro cliente ArcLab; insediamento sotto un cliente del portale senza codice ArcLab giusto.
- Sola lettura su LabAnalisiDati e Marea.

## 17/11/2026 — Clienti e insediamenti: stato in ArcLab e spunta per i disattivati
- Nuova colonna «In ArcLab» (pagina, riquadro del Controllo pubblicazione ed Excel): cliente attivo (Clienti.Attivo) e
  insediamento in uso (Insediamento.NonInUso) in ArcLab.
- Spunta «Nascondi gli insediamenti e i clienti disattivati sul portale», valida anche per l'Excel.

## 17/11/2026 — Clienti e insediamenti: filtro per i non attivi in ArcLab
- Spunta «Nascondi i clienti non attivi in ArcLab» (cliente non attivo o insediamento non in uso), valida anche per l'Excel.

## 17/11/2026 — Da Validare: «< 4» nei conteggi delle acque e organolettici mai viola
- Conteggi microbiologici sulla stessa quantità della norma (es. coliformi «< 4 ufc/100 ml» contro «assenti in 100 ml»
  o «0 ufc/100 ml»): «< x» con x > 1 vuol dire colonie presenti sotto il conteggio, quindi non conforme (prima risultava
  assente). «< 1» resta conforme; negli alimenti con quantità diverse (es. «< 10 ufc/g» contro «assente in 25 g») invariato.
- I caratteri organolettici (odore, sapore, aspetto, colore, gusto) non danno più rilievi viola (unità, arrotondamento,
  tempi di inizio, limite di quantificazione).
- Test: AssenteIn_MinoreDiQuattro_NonConforme, LimiteZeroUfc_MinoreDiQuattro_NonConformeMinoreDiUnoOk, Organolettici_MaiViola.

## 17/11/2026 — Da Validare: cliente che richiede il giudizio di conformità
- Elenco: etichetta «Giudizio di conformità» sui campioni dei clienti con Clienti.GiudizioConf = 1 in ArcLab.
- Scheda: etichetta «Giudizio di conformità richiesto» e riquadro giallo sopra la scelta del giudizio, che ricorda di
  scegliere un giudizio di conformità prima di validare (la regola che blocca la validazione senza scelta c'era già).

## 17/11/2026 — Offerte sul portale clienti (prima consegna)
- Portale: nuova scheda «Offerte» accanto a «Campioni», con l'offerta di laboratorio del cliente costruita dalle commesse
  ArcLab attive (laboratorio, senza scadenza, non chiuse, prezzo > 0, comprese le «non fatturare»): oggetto e riferimenti,
  ALL.1 Offerta analisi di laboratorio (Cod. controllo, Incarico, Costo, Data incarico, Ult. modifica), Dettaglio incarico
  con i metodi e le prove in subappalto (§) come nell'allegato tecnico degli OA, condizioni. Pulsante «Scarica PDF» con la
  carta intestata delle offerte. Il cliente vede solo la sua offerta, l'operatore sceglie il cliente.
- Stesso controllo su più insediamenti (regole A-D in RegoleOfferteClienti): A una riga; B tutte; C tutte; D il prezzo più alto.
- LaboratorioAI: nuova pagina «Anomalie offerte» (stesso permesso di Ricerca errori) con i casi B e D di tutti i clienti, ed Excel.
- Portale: aggiunto il riferimento al progetto Documenti (PDF) e i loghi della carta intestata. Sola lettura su ArcLab, nessuna migrazione.
- Seconda consegna: storico delle variazioni (Ult. modifica con etichetta), popup al cliente, mail settimanale delle anomalie.
- Test: RegoleOfferteClientiTest.

## 17/11/2026 — Offerte: ultima modifica ISTAT e link alle Condizioni
- «Ult. modifica»: per gli incarichi con data precedente al 21/01/2026 (aggiornamento ISTAT applicato in ArcLab) vale il
  21/01/2026 con l'etichetta «Aggiornamento ISTAT 2026»; per quelli successivi la data dell'incarico.
- L'indirizzo delle Condizioni generali di fornitura (https://www.mare-a.com/laboratorio-analisi/) è un collegamento
  cliccabile sul portale (nuova scheda) e nel PDF.
- Test: UltimaModifica_PrimaDelDataIstat_21Gennaio2026ConEtichetta.

## 17/11/2026 — Portale: tolti i riferimenti all'accreditamento
- Pagine di firma delle Condizioni e di indicazione del firmatario: nella testata l'indirizzo (Via E. Toti, 2 — 47841 Cattolica) al posto di «Laboratorio accreditato ACCREDIA».

## 17/11/2026 — Offerte: solo clienti attivi con codice contabilità
- Anche l'offerta del portale considera solo clienti attivi (Clienti.Attivo) con codice contabilità; per gli altri risulta «Nessun incarico di analisi attivo».

## 17/11/2026 — Portale: password personale, recupero via email, ripristino dell'operatore
- Il cliente può scegliere una password personale al posto della partita IVA (pulsante «Password» in alto, solo accesso
  cliente; nessun obbligo). Con una password personale attiva la partita IVA non vale più per entrare.
- «Password dimenticata?» nella pagina di accesso: codice di 6 cifre (15 minuti, 5 tentativi) inviato all'email del
  cliente in ArcLab (Clienti.email); risposta sempre uguale per non rivelare quali codici cliente esistono.
- Accesso operatore: per il cliente scelto si vede se entra con la partita IVA o con una password personale, con il
  pulsante «Ripristina credenziali originali».
- Nuove tabelle portale.PasswordClienti, portale.CodiciRecuperoPassword, portale.EventiPasswordClienti (solo impronte,
  nessuna password o codice in chiaro). MIGRAZIONE DA CREARE: PasswordPortaleClienti. ArcLab in sola lettura.
- Test: RegolePasswordPortaleTest.

## 18/11/2026 — Portale: sicurezza (verifica del browser nuovo, intestazioni, indirizzi reali)
- Chi entra con la partita IVA da un browser non riconosciuto riceve un codice (15 minuti, 5 tentativi) all'email del
  cliente in ArcLab; con «Ricorda questo browser» non serve più per 180 giorni. Con una password personale la verifica
  non serve. Clienti senza email in ArcLab (o invio fallito): accesso come prima, segnalato nel log. Al massimo 6
  verifiche l'ora per cliente, poi accesso bloccato temporaneamente. Il ripristino dell'operatore revoca i browser riconosciuti.
- Intestazioni di sicurezza su tutte le pagine (Content-Security-Policy, X-Frame-Options, X-Content-Type-Options,
  Referrer-Policy, Permissions-Policy).
- Indirizzi reali dei visitatori: X-Forwarded-For accettato solo da Cloudflare e dalle reti interne (prima era ignorato).
- Nuove tabelle portale.DispositiviFidati e portale.VerificheAccesso. MIGRAZIONE DA CREARE: VerificaBrowserPortale.

## 18/11/2026 — Portale: filtri e ricerca campioni più veloci
- /api/campioni/filtri era la richiesta più lenta (da 7 a 48 secondi, errori 500 a 30 secondi): query separate per
  cliente e per operatore (senza «@IdCliente IS NULL OR»), OPTION (RECOMPILE) e risultato tenuto in memoria 20 minuti.
  L'operatore senza cliente scelto vede i cataloghi completi di matrici e controlli.
- Ricerca campioni: OPTION (RECOMPILE) e attesa massima 60 secondi.

## 18/11/2026 — Portale: Ordini di accettazione
- Nuova scheda «Ordini di accettazione»: lotti ricevuti del cliente (di partenza gli ultimi 12 mesi; filtri per periodo,
  insediamento e n° lotto) con «Scarica PDF». Lotti con campioni senza parametri: «In preparazione».
- Stesso documento dell'anteprima di LaboratorioAI (stesso repository e generatore); revisione delle Condizioni: quella
  pubblicata in vigore alla data di ricezione del lotto (Condizioni e firme), altrimenti quella delle impostazioni.
- Il cliente vede e scarica solo i propri lotti (controllo anche sul PDF); i privati (MAF2) restano solo in LaboratorioAI.
- Destinato a sostituire la pubblicazione degli Ordini di Palomar. Sola lettura su ArcLab, nessuna migrazione.

## 18/11/2026 — Portale, Ordini di accettazione: anteprima
- Pulsante «Anteprima» accanto a «Scarica PDF»: apre l'Ordine in una nuova scheda del browser.

## 18/11/2026 — Scadenziario tarature (esterni) e maschera di taratura
- Due colonne: «N° rapporto» (generato dal modulo Taratura, es. «26-012»; vuoto per l'archivio storico) e «Codice
  strumento» (il numero dell'archivio, oppure il codice strumento della taratura per le righe create dal modulo Taratura).
  Per queste righe il codice non si modifica dallo scadenziario.
- Ricerche libere su N° rapporto, Codice strumento e Tipologia.
- Maschera di taratura: nuovo campo «Riferimento interno (solo scadenziario)», non stampato nel rapporto, che passa nel
  «Rif.» della riga dello scadenziario. Nessuna migrazione.

## 18/11/2026 — Service worker solo per Prelievo vocale
- sw.js (cache labai-prelievo-v5) gestisce solo i file della pagina Prelievo vocale: prima intercettava tutto il sito e dopo un aggiornamento il browser poteva mostrare pagine vecchie.

## 19/11/2026 — Portale: scheda «Documenti» (da Palomar / Marea.Entries)
- Nuova scheda Documenti: tutti i documenti pubblicati del cliente (Marea.Entries, SOLA LETTURA), filtro predefinito sull'area Laboratorio.
- Regole fisse nella query: esclusi i documenti bloccati (IsBloccato) e i certificati senza DataFirma (non firmati digitalmente).
- Colonne: Scarica / Non letto, insediamento, data caricamento, tipo, titolo (badge «Non conforme» se IsPositivo = 1), campione, data prelievo, verbale, luogo, punto, scadenza (vuota per i certificati).
- Filtri su tutti i campi: area, esito (tutti / conformi / non conformi), lettura, insediamento, tipo, date di caricamento, prelievo e scadenza, testo su titolo, campione, verbale, luogo, punto, etichette.
- Stato letto/non letto nella nuova tabella portale.LettureDocumenti (migrazione LettureDocumentiPortale); senza riga vale «letto» se il documento era già stato scaricato da Palomar. L'accesso operatore non cambia lo stato del cliente.
- Scarico solo dei documenti del cliente in sessione, solo da percorsi sotto D:\web\, C:\web\, D:\marea\ (configurabile con Portale:Documenti:RadiciAmmesse; traduzione della radice con Portale:Documenti:SostituisciDa / SostituisciCon).
- File: Core/Entita/LetturaDocumentoPortale.cs, Core/Modelli/ModelliDocumentiPortale.cs, Core/Repository/IRepositoryDocumentiPortale.cs, Dati/LaboratorioAI/Configurazioni/ConfigurazioneLetturaDocumentoPortale.cs, Dati/ArcLab/Repository/RepositoryDocumentiPortale.cs, Portale/Servizi/ServizioDocumentiPortale.cs, Portale/Controllers/DocumentiController.cs, Portale/Views/Home/Index.cshtml, Portale/wwwroot/js/portale.js, Portale/wwwroot/css/portale.css; Portale/Program.cs con comando di inserimento (due righe DI).

## 19/11/2026 — Portale: accesso operatori con Microsoft 365
- Nella pagina di accesso, pulsante «Accesso personale MARE.A (Microsoft 365)»: login Microsoft (stessa registrazione Entra ID di LaboratorioAI), poi sessione operatore del portale se la persona è un utente attivo di LaboratorioAI con almeno un ruolo attivo (decisione di Mirko: tutti i colleghi; per l'operatore il portale è consultazione più ripristino delle credenziali).
- Il token della sessione torna nel frammento dell'indirizzo (#operatore=…), mai inviato al server né nei log, e la pagina lo cancella subito; il cookie Microsoft si cancella al rientro.
- Sessioni: nuova colonna portale.SessioniPortale.EmailOperatore (migrazione OperatoreMicrosoft365); il ripristino delle credenziali del cliente registra chi l'ha fatto.
- Vecchio accesso con codice MAREA e password: spento togliendo Portale:CredenzialeOperatore dalla configurazione di produzione; si riattiva in emergenza rimettendo la voce.
- Sviluppo: il pulsante fa un accesso di sviluppo come «Utente di sviluppo» (sviluppo@mare-a.com), senza Microsoft.
- Produzione: copiare la sezione «EntraId» dall'appsettings.Production.json della Web a quello del Portale; in Entra ID aggiungere l'URI di reindirizzamento https://portale.mare-a.com/signin-oidc.
- File: Portale/Autenticazione/AccessoOperatore365.cs, Portale/Controllers/OperatoreController.cs, Portale/Servizi/ServizioAccessoPortale.cs, Portale/Servizi/ServizioPasswordPortale.cs, Portale/Controllers/PasswordController.cs, Core/Entita/SessionePortale.cs, Core/Modelli/ModelliPortale.cs, Dati/LaboratorioAI/Configurazioni/ConfigurazioniPortaleAudit.cs, Portale/Views/Home/Index.cshtml, Portale/wwwroot/js/portale.js, Portale/wwwroot/css/portale.css; Program.cs e csproj del Portale con comandi di inserimento.
## Presenze, fase 5: guide e contatore nella home (19/11/2026)
- Due guide d'uso: Â«PresenzeÂ» (per tutti: timbrare, correggere, ferie, prospetto, calendario ferie) e Â«Presenze: gestioneÂ» (solo chi gestisce: lavoratori, riepilogo, correzioni dei colleghi, calendario aziendale, esportazione). Â«Chiedi alla guidaÂ» le legge in automatico.
- Pagina principale: accanto a Â«Riepilogo presenzeÂ» compare il numero dei giorni con timbrature da controllare (mese corrente e precedente, tutti i lavoratori; solo per chi gestisce le presenze).
## Presenze, fase 5b: Â«Chi c'Ã¨ adessoÂ» (20/11/2026)
- Nuova pagina `/Presenze/ChiCe` (menu Presenze â†’ Chi c'Ã¨ adesso), per tutti: per ogni lavoratore attivo lo stato di oggi (in servizio, uscito, non ancora timbrato, assente, non previsto), con l'ora dell'ultima timbratura e il luogo scritto da chi timbra. L'assenza si vede solo come Â«assenteÂ», mai la causale. Si aggiorna ogni minuto (dati in memoria per 30 secondi), con filtro per sede.
- Pagina principale: sulla voce Â«Chi c'Ã¨ adessoÂ» il numero di chi Ã¨ in servizio.
- Nuove regole `DisponibilitaPresenze` (Core\Presenze, 17 test). Guida Â«PresenzeÂ» aggiornata.
## Presenze: avviso se manca il motivo (20/11/2026)
- Nella pagina del giorno il motivo di correzione, aggiunta e annullamento e' obbligatorio gia' nel modulo: se manca, il browser avvisa subito e non invia. I messaggi di esito e di errore sono ora riquadri ben visibili (verde e rosso).

## 27/11/2026 — Condizioni e firme: 17 clausole della Rev. 19 e testo di accettazione
- «Carica le clausole della Rev. 19» precompila le 17 clausole del documento «Accettazione delle Condizioni» BOZZA 7 (3.2, 3.3, 4.2, 4.3, 5.4, 7.2, 7.3, 8.2, 9.1, 9.4, 9.8, 11.2, 13.1, 13.2, 13.3, 14.2, 18.1), con titolo e testo integrale (pannello «leggi» della pagina di firma). Il 13.4 confluisce nel 13.3.
- Pagina di firma invariata nella struttura (decisione di Mirko: tre caselle e codice OTP, un'unica approvazione sotto l'elenco delle clausole, dati minimi del Firmatario).
- Casella 1 senza Offerta: testo allineato alla sezione 3 del documento (si applicano a ogni Offerta, Ordine di Accettazione e Rapporto di Prova; subappalto delle prove indicate nell'Offerta analisi di laboratorio).
- File: Core/Servizi/CatenaEvidenze.cs, Core/Servizi/TestiApprovazione.cs, Web/Controllers/CondizioniController.cs, Web/wwwroot/js/moduli/condizioni.js, Web/Views/Condizioni/Index.cshtml.

## 30/11/2026 — Condizioni e firme: clausole e testi dell'Avv. Gaudenzi
- «Carica le clausole della Rev. 19» precompila le 21 clausole del documento «Approvazione specifica clausole vessatorie Rev. 19» dell'Avv. Gaudenzi: 3.2, 3.3, 4.2, 5.4, 7.2, 7.3, 7.5, 8.2, 8.3, 9.1, 9.2, 9.4, 9.8, 9.10, 11.2, 13.1, 13.2, 13.3, 14.2, 14.3, 18.1, con titolo e testo integrale (verificati sulle Condizioni Rev. 19 con Informativa privacy). Rispetto alle 17 del 27/11: tolta la 4.3, aggiunte 7.5, 8.3, 9.2, 9.10, 14.3.
- Casella 1: testo del riquadro 1 del documento (presa visione e accettazione integrale, con l'indirizzo www.mare-a.com/condizioni) più la presa visione dell'Informativa privacy; con Offerta, l'accettazione dell'Offerta in testa.
- Casella 2: introduzione con «artt. 1341, secondo comma, e 1342 c.c.» e «riportate integralmente».
- File: Core/Servizi/CatenaEvidenze.cs, Core/Servizi/TestiApprovazione.cs, Web/Controllers/CondizioniController.cs, Web/wwwroot/js/moduli/condizioni.js, Web/Views/Condizioni/Index.cshtml (comprende anche le modifiche del 27/11).

## 02/12/2026 — Preventivi: approvazione dei prezzi sotto il minimo
- Preventivi analisi e analisi «a pagamento» dei preventivi di consulenza: se il prezzo unitario finale (sconto compreso) di un controllo è sotto il prezzo minimo serve l'approvazione di chi ha preventivi.approva (Mirko, Bertozzi). Minimo = prezzo più basso del controllo nelle commesse di laboratorio attive di tutti i clienti (stessi criteri della fascia «min–max» già mostrata), altrimenti listino del controllo (somma dei costi dei metodi). Gruppi: somma dei minimi dei controlli d'origine; controlli liberi: somma dei costi dei metodi. Voci accessorie libere; analisi comprese nel canone escluse.
- Lo sconto % da solo non chiede più l'approvazione (decisione di Mirko).
- A video: «⚑ sotto il minimo (x €)» sulla riga; il riferimento (cliente e commessa del minimo) solo a chi approva.
- Richiesta di approvazione: e-mail agli indirizzi di Impostazioni documenti «Preventivi.EmailApprovatori» (predefiniti mmaffei@ e dbertozzi@).
- L'approvazione vale per quelle righe e quei prezzi (impronta): se cambiano, va richiesta di nuovo. Senza approvazione non si scarica l'offerta/il contratto (chi approva sì) e il contratto di consulenza non passa a inviato/accettato.
- Migrazione PrezziMinimiPreventivi: preventivi.Righe (PrezzoMinimo, SottoMinimo, RiferimentoMinimo), preventivi.Preventivi (ImprontaApprovazione), cons.AnalisiPreventiviConsulenza (PrezzoMinimo, SottoMinimo, RiferimentoMinimo), cons.PreventiviConsulenza (RichiedeApprovazione, impronte, richiesta e approvazione).

## 02/12/2026 — Presenze: festività e chiusure nell'intestazione del prospetto mensile
- L'intestazione dei giorni mostra in giallo fine settimana e festività, in rosso le chiusure aziendali (con «FE»/«CH» e il motivo al passaggio del mouse), anche quando non ci sono lavoratori da mostrare. Valgono le voci generali e, se è scelta una sede, quelle della sede.
- File: Web/Controllers/PresenzeController.cs, Web/Views/Presenze/Prospetto.cshtml.

## 02/12/2026 — Commerciale: Richieste a laboratori esterni (richiesta di Ludo)
- Nuova pagina «Richieste a laboratori esterni» (Commerciale, permesso preventivi.gestione): laboratorio esterno (dall'elenco ArcLab, preselezionato l'ultimo usato), data, offerta del laboratorio, consegna risultati (giorni, e-mail), campioni (dal codice lotto ArcLab o a mano), parametri dal catalogo metodi ArcLab (prima quelli del laboratorio) o liberi, cliente (facoltativo nella richiesta al laboratorio), note per il laboratorio e note per la commessa.
- Due PDF su carta intestata: richiesta di esecuzione analisi per il laboratorio (scaricabile o inviata per e-mail ai contatti del laboratorio, copia e risposte a refertazione@) e richiesta di inserimento commessa (inviata agli indirizzi di Impostazioni documenti «RichiesteEsterne.EmailCommessa», predefinito dbertozzi@).
- Elenco con stato (bozza, inviata, commessa inserita, annullata), duplica.
- Migrazione RichiesteAnalisiEsterne: accettazione.RichiesteAnalisiEsterne, ParametriRichiesteAnalisiEsterne, CampioniRichiesteAnalisiEsterne.

## 03/12/2026 — Compensi soci: situazione mese per mese e previsione di fine anno
- Nuova pagina «Mese per mese e previsione» (Compensi soci, stessa riservatezza del prospetto): maturato, percepito e saldo a fine di ogni mese, progressivi dal 1° gennaio, per socio e in totale. Voci annuali (base, amministratore, responsabile d'area, assicurazione, premio, premi area laboratorio) per dodicesimi; RSPP, base laboratorio, rimborsi, trasferte e percepiti da AZW fino a fine mese; recupero dall'anno prima per intero.
- Previsione di fine anno (anno in corso) con due metodi: stagionale (RSPP e voci della base laboratorio dei mesi che mancano come gli stessi mesi dell'anno prima) e lineare (media dei mesi fatti). Percepito dei mesi che mancano = percepito totale dell'anno prima / 12 al mese. Rata mensile per chiudere in pari.
- Consuntivo per area: la rettifica «compensi soci ancora da pagare» si può fare anche su un periodo dal 1° gennaio alla fine di un mese (prima solo anno intero), confrontata con lo stesso periodo dell'anno prima.
- Nessuna migrazione.

## 03/12/2026 — Compensi soci mese per mese: riporto dall'anno prima a parte
- Nella situazione a fine mese la prima riga mostra il riporto dall'anno prima (differenza dell'anno prima o recupero scritto a mano); nei mesi il maturato è quello dell'anno, senza riporto. Il saldo comprende il riporto. Stessa impostazione nella previsione di fine anno (colonna «Riporto»).

## 04/12/2026 — Preventivi da approvare: contatore sulla home e filtri
- Home: contatore «da approvare» su Preventivi analisi e Preventivi consulenza, solo per chi ha il permesso preventivi.approva.
- Preventivi analisi: casella «Solo da approvare ⚑» nel registro (anche con /Preventivi?daApprovare=1).
- Preventivi consulenza: nel filtro Stato la voce «⚑ da approvare (tutti gli anni)» e il segno ⚑ accanto allo stato dei contratti in attesa.
- E-mail agli approvatori: indicazione del filtro. Nessuna migrazione.

## 04/12/2026 — Sezione Qualità, fase 1: elenco strumenti e scheda strumento
- Nuova cartella «Qualità» (permessi qualita.consulta e qualita.gestisci, dati una volta sola a Responsabile, Responsabile Qualità, Qualità, Tecnico; Amministratori come sempre).
- Elenco strumenti (/Qualita/Strumenti): apparecchiature di ArcLab in sola lettura con gruppo, costruttore, modello, seriale, collocazione, piani attivi, stato delle scadenze (scaduto, mai eseguito, in scadenza 30 giorni, in regola, senza piano), prossima scadenza e ultima taratura; filtri, Excel (registrato nel registro attività), stampa/PDF; anche gli strumenti non in uso su richiesta.
- Scheda strumento (/Qualita/Strumento/{id}): identificazione, uso e istruzioni, metodi di prova collegati, apparecchiature collegate (Associato «Cod:»), piani con limiti, unità, incertezza, frequenza, responsabili, procedura e stato, storico degli interventi con operatore, valore, conformità, fattore di correzione, rientro e certificato, rapporti di taratura fatti in LaboratorioAI (PDF). Stampa/PDF.
- Contatore sulla home: strumenti in uso con un piano scaduto o mai eseguito.
- Classificatore degli strumenti: nuovi gruppi (bilance, pipette, strumenti di misura, autoclavi, cappe), visibili anche nello scadenziario.
- Nessuna migrazione: i permessi si creano all'avvio.

## 04/12/2026 — Qualità: elenchi stampabili e filtri dello storico interventi
- Nuova pagina «Elenchi stampabili» (/Qualita/Elenchi): tre elenchi per tutti i tipi di strumento o per quelli scelti (termometri, frigo/congelatori, incubatori/termostati, bilance, pipette, strumenti di misura, autoclavi, cappe, altro), divisi per tipo o in ordine alfabetico, con stampa/PDF (intestazione MARE.A e numero di pagina) ed Excel:
  - piani, limiti e scadenze: per ogni strumento i piani attivi (o solo le tarature) con valore, limiti, unità, incertezza max, frequenza, ultima esecuzione, scadenza e stato; scaduti e mai eseguiti in rosso;
  - elenco strumentazione (come in Access): denominazione, modello, n° di serie, in esercizio, ricezione, collaudo, cod. SDA, n. istruzioni;
  - strumentazione / operatori / piano (come EL.07 di Access): piani attivi e operatori abilitati.
- Scheda strumento: storico degli interventi filtrabile per tipo di intervento, piano ed esito (solo non conformi); «N. istruzioni» al posto di «N° archivio».
- Nessuna migrazione.

## 04/12/2026 — Qualità: elenco delle scadenze
- Elenchi stampabili: nuovo elenco «Scadenze entro un periodo» (1 settimana, 15 giorni, 1 mese, 2, 3, 6 mesi, 1 anno): piani che scadono nel periodo, in ordine di scadenza, con giorni mancanti, strumento, attività e piano, ultima esecuzione, frequenza, limiti, responsabili e stato; scaduti e mai eseguiti in testa e in rosso (escludibili). Filtri per tipo di strumento e «solo i piani di taratura»; stampa/PDF ed Excel. Nessuna migrazione.

## 04/12/2026 — Qualità: tarature in scadenza
- Elenchi stampabili: nuovo elenco «Tarature in scadenza entro un periodo» (1 settimana, 15 giorni, 1 mese, 2, 3, 6 mesi, 1 anno): solo i piani di taratura (attività 25 e 26) che scadono nel periodo, in ordine di scadenza, con giorni mancanti, strumento, piano, ultima esecuzione, frequenza, limiti, responsabili e stato; scadute e mai eseguite in testa e in rosso (escludibili). Filtro per tipo di strumento; stampa/PDF ed Excel. Nessuna migrazione.

## 04/12/2026 — Qualità: tarature in scadenza
- Elenchi stampabili: nuovo elenco «Tarature in scadenza» (solo piani di taratura, attività 25 e 26) per un periodo di 1 settimana, 15 giorni, 1 mese, 2, 3, 6 mesi o 1 anno, con tre scelte: in scadenza nel periodo più scadute e mai eseguite; solo in scadenza nel periodo; solo scadute nel periodo (negli ultimi giorni scelti). In ordine di scadenza, con giorni, strumento, piano, ultima esecuzione, frequenza, limiti, responsabili e stato; scadute in rosso. Filtro per tipo di strumento; stampa/PDF ed Excel. Nessuna migrazione.

## 04/12/2026 — Qualità: proficiency test (PT)
- Nuova voce «Proficiency test» nella cartella Qualità (permesso qualita.consulta), dati della tabella CQ di ArcLab in sola lettura (Esterno_Interno 1 = esterni, 0 = interni):
  - Riepilogo per operatore (come il report Access rPT_RiepilogoFinale_Operatori): prove valide, circuiti, anni, OK/WARN/FAIL con percentuali, base (ultimi 36 mesi se almeno 5 prove, altrimenti tutto il periodo), recuperi (OK dopo l'ultimo FAIL), classe A/B/C colorata con recupero. In Access la colonna «N_OK» mostrava in realtà i recuperi: qui sono due colonne distinte.
  - Risultati metodo-operatore (come l'EL.16): per metodo data, campione, trovato, atteso, z-score, operatore, circuito, matrice, commenti, azioni; |z| ≥ 3 in rosso, 2 < |z| < 3 in giallo.
  - Grafico degli z-score nel tempo per metodo, con linee a ±2 e ±3 e colore per operatore.
  - Copertura PT: metodi accreditati con procedura attiva, ultimo circuito esterno, PT nel periodo (12/24/36/48 mesi) e ultimo PT di ogni operatore in servizio.
- Filtri: anno di partenza, esterni/interni/tutti, operatore, metodo, anche metodi non accreditati. Stampa/PDF ed Excel (registrato nel registro attività).
- Una procedura per metodo (la attiva più recente): ogni prova conta una volta sola anche se il metodo ha più procedure.
- Elenchi strumenti: piccola correzione dell'intestazione di stampa.
- Nessuna migrazione.

## 04/12/2026 — PT: metodi scoperti per operatore ed esclusioni dalla copertura
- Nuova pagina «Scoperti per operatore» (/Qualita/Pt/Operatori): per ogni operatore in servizio i metodi accreditati senza un suo PT esterno nel periodo (da 1 a 8 anni), con «mai fatto» o la data dell'ultimo PT; riepilogo iniziale per operatore; stampa/PDF.
- Copertura PT: periodo fino a 96 mesi (passi di 12); non contano superfici, acque in 250 ml, metodi con «UC > 1» e Salmonella diversa da 250 (elenco dei metodi esclusi in fondo alla pagina).
- Nuova impostazione «Qualita.PT.OperatoriEsclusi» (Impostazioni documenti), predefinito «Pesaresi Martina»: operatori che non lavorano più ma non hanno la fine servizio in ArcLab.
- Nessuna migrazione.

## 04/12/2026 — PT: copertura senza codice e revisione del metodo
- Copertura PT e Scoperti per operatore: i metodi con lo stesso parametro e riferimento normativo sono un solo metodo anche se cambiano codice e revisione (es. pH C664 e C671): codici uniti, senza revisione; un PT su uno copre tutti.
- Esclusione dei metodi con più di 1 U.C. (scritti «5 U.C.», «2 U.C.» in ArcLab).

## 05/12/2026 — Qualità: prove in doppio (carte di controllo)
- Nuova voce «Prove in doppio» nella cartella Qualità (permesso qualita.consulta): i tre report Access «Controllo Qualità Metodi MICROBIOLOGICI / CHIMICI / MPN» letti direttamente da ArcLab in sola lettura, con gli stessi filtri e calcoli delle query Access (DatiAnalisiXCQ, DatiAnalisiXCQChimicaMPN, DatiAnalisiXCQMPN):
  - microbiologici: colonie > 14 e < metodo.MaxColonie, log, Kp = |C1−C2|/√(C1+C2), r = |logC1−logC2| confrontato con la precisione del metodo;
  - chimici: |X1−X2| con limite di accettabilità r (precisione del metodo) e di attenzione (r × 0,3084), esclusi i «minore di» e i metodi con incertezza scaduta;
  - MPN (MPN/100g): G, χ² e χ² 95% (3,841).
  Filtri per periodo, metodo e operatore; un blocco per metodo; fuori limite in rosso, attenzione in giallo; stampa/PDF ed Excel.
- Sintesi per operatore e metodo: prove in doppio, entro limite, attenzione, fuori limite, percentuali, ultima prova e classe A/B/C con le regole dei PT; esclusi gli operatori non più in servizio (fine servizio in ArcLab o impostazione «Operatori esclusi»). Stampa/PDF ed Excel.
- Nessuna migrazione.

## 05/12/2026 — Prove in doppio: carte di controllo e correzioni
- Carta di controllo di Shewhart sotto ogni metodo, come nei report Access: micro Kp con linee 2 e 2,6; chimici |X1−X2| con r e limite di attenzione; MPN G con 2,772 e 0,954. Punti in ordine di tempo, fuori limite in rosso.
- Corretta la lettura di precisione e max colonie del metodo quando in ArcLab sono scritte con la virgola (la sintesi dava 0 prove valutabili).
- Sintesi: «Prove in doppio» conta tutte le prove; nuova colonna «Senza limite» per quelle senza precisione nel metodo.
- Descrizione del metodo senza i collegamenti ipertestuali di Access.

## 05/12/2026 — Prove in doppio: dal riepilogo al dettaglio
- Sintesi per operatore: i numeri «Fuori limite» e «Attenzione» sono collegamenti alle prove in questione (stesso metodo, operatore e periodo).
- Elenco delle prove in doppio: nuovo filtro «Esito» (tutte, fuori limite o attenzione, solo fuori limite, solo attenzione), anche per l'Excel; la carta di controllo mostra comunque tutte le prove del metodo con quelle fuori limite in rosso.
- Comprende le correzioni e i grafici di «doppi_grafici».

## 05/12/2026 – Prove in doppio: χ² congruità della diluizione seriale
- Nuovo tipo «χ² diluizioni» in Qualità › Prove in doppio (come il report Access CarteControlloTutteKiQuadroDil).
- Dati da ArcLab (sola lettura): Valore1 > 14, Valore1+Valore2 > 0, Valore3 > 1, parametri senza «ACQUA», procedura del metodo attiva; periodo sulla data di fine prova.
- χ² = 2·[S·log10(S/10) + S34·log10(S34) − T·log10(T/11)]; se non calcolabile si usano le sole piastre 1 e 3 (segnato con *). Fuori se > 3,842.
- Stessi strumenti della ripetibilità: filtri periodo/metodo/operatore/esito, righe fuori in rosso, Stampa/PDF, Excel, carta di controllo con linea a 3,842.
- Incluso nella sintesi per operatore (classe A/B/C) con i numeri «fuori limite» cliccabili verso il dettaglio.
- File: Core/Qualita/MotoreDoppi.cs, Dati/ArcLab/Repository/RepositoryDoppi.cs, Web/Controllers/DoppiController.cs, Web/Views/Doppi/Index.cshtml, Sintesi.cshtml.

## 05/12/2026 – Qualità › Matrice dei rischi per metodo (fase 1)
- Sostituisce il file Excel Mod. Q03_A (claude/definizione-qualita-matrice-rischi.md). Menu Qualità › «Matrice dei rischi».
- Nuove tabelle (schema `qualita`): SchedeRischioMetodo, SchedeRischioMetodiArcLab, RevisioniMatriceRischi, VociMatriceRischi,
  ValutazioniSchedeRischio, DicitureRdpSchede, AreeCompetenzaPt → migrazione `MatriceRischi`.
- Import dal file .xlsm: ogni foglio con le righe di rischio diventa una scheda, PIANIFICAZIONE diventa l'elenco delle aree di
  competenza PT; la matrice caricata è la revisione approvata di partenza (ricaricabile finché non si apre un riesame).
- Elenco schede con PxG massimo colorato (Trascurabile / ALARP / Inaccettabile), filtri per matrice, reparto, livello.
- Scheda: righe di rischio (P, G, PxG), attribuzione area PT, NC da clienti (a mano, 0 di base), indicazioni RdP, valutazione.
- Riesame: «Nuovo riesame» copia l'ultima approvata in bozza; si modifica (permesso qualita.gestisci), poi si approva o si annulla.
- Stampa/PDF nel formato Mod. Q03_A (una scheda per pagina) ed Excel (riepilogo + un foglio per scheda); pagina Aree di competenza PT.
- File: Core/Entita/MatriceRischi.cs, Core/Qualita/MotoreMatriceRischi.cs, Dati/LaboratorioAI/Configurazioni/ConfigurazioniMatriceRischi.cs,
  Dati/LaboratorioAI/ContestoLaboratorioAI.cs, Dati/Qualita/ServizioMatriceRischi.cs, Web/Servizi/ImportatoreMatriceRischiExcel.cs,
  Web/Controllers/MatriceRischiController.cs, Web/Views/MatriceRischi/*, Web/Navigazione/MenuApplicazione.cs; Program.cs (2 righe DI).

## 06/12/2026 – Matrice dei rischi: fase 2 (ricalcolo dai dati)
- «Collega metodi ArcLab»: per ogni scheda i metodi accreditati di ArcLab (proposta automatica per parametro e norma, da confermare).
  Le revisioni dello stesso metodo (stesso parametro e riferimento normativo) si sommano da sole.
- «Ricalcola» sulla bozza (e in automatico a ogni «Nuovo riesame»): frequenza per trimestre e n. analisi (ArcLab, anno del riesame,
  trimestri conclusi), circuiti interlaboratorio (storico + ultimi 4 anni, ultimo circuito), prove in doppio (ultimi 3 anni, con χ²
  diluizioni come informazione), campioni contaminati (PT interni, ultimi 3 anni), NC da clienti. Testo e P proposti secondo le soglie
  della definizione; con «aggiorna anche dettaglio e P» le proposte sostituiscono dettaglio e probabilità (la gravità non cambia mai).
- Nella scheda: proposta sotto il dettaglio con «Usa la proposta» e P proposta sotto la tendina.
- Nessuna migrazione, nessuna modifica a Program.cs.
- File: Core/Qualita/MotorePt.cs (ChiaveMetodo), Core/Qualita/MotoreMatriceRischi.cs, Dati/Qualita/ServizioMatriceRischi.cs,
  Web/Controllers/MatriceRischiController.cs, Web/Views/MatriceRischi/Index.cshtml, Scheda.cshtml, Collegamenti.cshtml.

## 06/12/2026 – Matrice dei rischi: togliere una scheda (metodo non più accreditato)
- Nella scheda, pulsante «Togli dalla matrice» (permesso qualita.gestisci): la scheda viene disattivata, non cancellata.
  Sparisce dalla bozza, dai prossimi riesami, dal ricalcolo e dai collegamenti ArcLab; resta nelle revisioni già approvate
  (es. Riesame 2025) con l'avviso «tolta dalla matrice». «Rimetti nella matrice» la riattiva.
- «Nuovo riesame» copia solo le schede attive.
- File: Dati/Qualita/ServizioMatriceRischi.cs, Web/Controllers/MatriceRischiController.cs, Web/Views/MatriceRischi/Scheda.cshtml.

## 06/12/2026 – Matrice dei rischi: fase 3, valutazione complessiva con AI
- Nella scheda in bozza: «Proponi con AI» scrive una proposta di valutazione complessiva coerente con le righe (valori della pagina,
  anche non salvati); cita le righe ALARP/inaccettabili con i loro esiti, non dice «sempre positivi» se ci sono esiti negativi;
  la valutazione precedente serve solo da modello di stile. Il testo va rivisto e salvato.
- Nell'elenco della bozza: «Proponi valutazioni con AI» per tutte le schede la cui valutazione è ancora quella copiata dalla
  revisione precedente (quelle già riscritte non si toccano); i testi vengono salvati nella bozza, da rivedere prima di approvare.
- Avviso «valutazione da rivedere» (elenco e scheda) quando il testo è ancora quello della revisione precedente ma almeno una P è cambiata.
- File: Core/Qualita/MotoreMatriceRischi.cs, Dati/Qualita/ServizioMatriceRischi.cs, Web/Controllers/MatriceRischiController.cs,
  Web/Views/MatriceRischi/Index.cshtml, Scheda.cshtml. Contiene anche le modifiche di matrice_togli_scheda e matrice_rischi_auto.

## 07/12/2026 – Qualità: fascicolo operatore
- Nuova voce «Fascicolo operatore» in Qualità, dopo «Prove in doppio» (permesso qualita.consulta). Scelti l'operatore e il periodo
  (predefinito ultimi 12 mesi), mostra in una pagina sola PT esterni e interni, prove in doppio (micro, chimici, MPN) e χ² delle
  diluizioni, solo sui metodi accreditati con procedura attiva, con le revisioni dello stesso metodo unite (parametro + riferimento).
  Filtri: operatore in servizio, dal/al, PT tutti/esterni/interni, metodo.
- Riepilogo per sezione con classe A/B/C (regole dei PT, calcolata sul periodo senza recupero; a parte i PT OK dopo l'ultimo
  insoddisfacente). Tabella per metodo con le prove eseguite dall'operatore (da ArcLab): righe rosse se c'è un NC, gialle se ha
  lavorato sul metodo senza nessun controllo nel periodo. PT interni senza z-score: trovato diverso da atteso = insoddisfacente.
- I numeri di dubbi/attenzione e di insoddisfacenti/fuori sono cliccabili: per doppi e χ² aprono Prove in doppio già filtrata,
  per i PT il dettaglio del metodo nella pagina. Stampa/PDF A4 orizzontale con «Note / esito della valutazione» e firma del
  Responsabile di laboratorio; Excel con 4 fogli (registrato in audit).
- Prove in doppio: il filtro metodo accetta più metodi insieme (`metodo=1,2`), così dal fascicolo si vedono tutte le revisioni.
- Link al fascicolo dal nome dell'operatore nel riepilogo PT e nella sintesi Prove in doppio.
- Nessuna migrazione. ArcLab solo in lettura (nuova query delle prove eseguite per operatore).
- File: Core/Qualita/MotoreFascicoloOperatore.cs, Core/Repository/IRepositoryProveOperatore.cs,
  Dati/ArcLab/Repository/RepositoryProveOperatore.cs, Web/Controllers/FascicoloOperatoreController.cs,
  Web/Views/FascicoloOperatore/Index.cshtml, Web/Controllers/DoppiController.cs, Web/Views/Doppi/Index.cshtml, Sintesi.cshtml,
  Web/Views/Pt/Index.cshtml, Web/Navigazione/MenuApplicazione.cs, Program.cs (1 riga DI),
  tests/LaboratorioAI.Core.Tests/MotoreFascicoloOperatoreTest.cs, docs/definizioni/definizione-qualita-fascicolo-operatore.md.

## 07/12/2026 – Qualità: procedure di prova (PP), fase 1
- Nuova voce «Procedure di prova» in Qualità (consultare: qualita.consulta; caricare e collegare: qualita.gestisci). Il Word in
  SharePoint resta il documento controllato; LaboratorioAI ne tiene una copia in sola lettura legata alla revisione.
- **Carica PP**: uno o più .docx; anteprima prima di salvare con codice, revisione, data, norma, sezioni riconosciute (rimandi,
  punti della norma con «non applicato», verifica prestazionale, incertezza, campionamento superfici), immagini e avvisi
  (intestazione non letta, punti doppi, sezioni mancanti o non riconosciute, data scritta male). Matrice e reparto proposti e da
  confermare («Superfici» quando c'è la sezione di campionamento ISO 18593). Revisione nuova → vigente, la precedente in archivio;
  stesso file → saltato; stessa revisione con file diverso → solo se si sceglie «sostituisci»; revisione più vecchia → solo in
  archivio se richiesto. Audit di ogni caricamento e di ogni scarico del Word.
- **Elenco** con filtri (testo, reparto, matrice), revisione vigente, metodi ArcLab collegati, scarico della copia e link SharePoint.
- **Scheda**: indice a lato, sezioni con i «non applicato» in grigio (opzione «solo i punti applicati»), rimandi IO/PRO/MOD
  evidenziati, tabelle e immagini, selettore della revisione e confronto con la precedente (sezioni cambiate, aggiunte, tolte),
  stampa; dati modificabili: matrice, reparto, link SharePoint, attiva.
- **Ricerca** in tutte le PP vigenti, con il punto evidenziato e il link alla sezione.
- **Metodi ArcLab collegati**: proposta automatica per norma (senza anno), parametro e matrice; quando due PP hanno stessa norma e
  parametro e la matrice non le separa si propongono tutte e due e si sceglie a mano.
- Link alla PP del metodo da: scheda della matrice dei rischi, intestazione del metodo in Prove in doppio, riga del metodo nel
  fascicolo operatore, copertura PT.
- Lettura dei Word con OpenXml (nessuna AI): ricompone i numeri spezzati dell'intestazione, ignora il vecchio percorso di rete,
  scioglie gli «smart tag» dei vecchi Word (altrimenti si perdevano pezzi come «36°C»). Provata sulle 21 PP attuali.
- **Migrazione ProcedureProva** (5 tabelle nello schema qualita), già creata e applicata da Mirko sul db di test; in produzione si
  applica da sola alla pubblicazione. ArcLab solo in lettura.
- File: Core/Entita/ProcedureProva.cs, Core/Qualita/MotoreProcedureProva.cs, Dati/LaboratorioAI/Configurazioni/
  ConfigurazioniProcedureProva.cs, Dati/LaboratorioAI/ContestoLaboratorioAI.cs, Dati/Qualita/ServizioProcedureProva.cs,
  Documenti/Qualita/LettoreProceduraProva.cs, Web/Controllers/ProcedureProvaController.cs, Web/Servizi/LinkProcedureProva.cs,
  Web/Views/ProcedureProva/*.cshtml, Web/Views/MatriceRischi/Scheda.cshtml, Web/Views/Doppi/Index.cshtml,
  Web/Views/FascicoloOperatore/Index.cshtml, Web/Views/Pt/Copertura.cshtml, Web/Navigazione/MenuApplicazione.cs, Program.cs (2 righe DI),
  tests/LaboratorioAI.Core.Tests/MotoreProcedureProvaTest.cs, docs/definizioni/definizione-qualita-procedure-prova.md, LEGGIMI.md.

## 08/12/2026 – Qualità: filtro «Tipo di piano» nell'Elenco strumenti
- Nuova riga «Tipo di piano» sopra i filtri dell'Elenco strumenti, a scelta multipla: Taratura ordinaria (26), Taratura
  primaria (25), Controllo funzionamento (7), Manutenzione (6), Pulizia (24). Nessuno spuntato = tutti i piani (come prima).
- Con un tipo scelto: compaiono solo gli strumenti con almeno un piano attivo di quel tipo; colonna «Piani del tipo», stato
  (scaduto / in scadenza / in regola / mai eseguito) e prossima scadenza calcolati solo su quei piani; «Ultima taratura» diventa
  «Ultima esecuzione» (dei piani di quel tipo). Lo stato «Senza piano» mostra gli strumenti in uso senza un piano attivo di quel tipo.
- Si combina con ricerca, gruppo, collocazione, stato e «anche non in uso». Stampa: sotto il titolo «Tipo di piano: …».
  Excel: stessi filtri della pagina (anche gruppo, collocazione, stato e ricerca), tipo nel nome del file
  (es. `Elenco_strumenti_Taratura-ordinaria_Taratura-primaria_20261208.xlsx`) e in una riga sotto la tabella.
- Il contatore in home non cambia. Nessuna migrazione. ArcLab solo in lettura.
- File: Core/Modelli/ModelliQualitaStrumenti.cs (AttivitaStrumenti, MotoreScadenzeStrumenti.PerAttivita/FiltraPerAttivita/Visibile),
  Web/Controllers/QualitaController.cs, Web/Views/Qualita/Strumenti.cshtml, Web/wwwroot/js/moduli/qualita.js,
  tests/LaboratorioAI.Core.Tests/FiltroTipoPianoStrumentiTest.cs, docs/definizioni/definizione-qualita-strumenti.md.

## 08/12/2026 – Qualità: Fascicolo metodo
- Nuova voce «Fascicolo metodo» in Qualità, dopo «Fascicolo operatore» (permesso qualita.consulta). È il gemello del fascicolo
  operatore: scelto un metodo accreditato (revisioni unite), mostra tutta la sua storia di controllo qualità.
- **Filtri**: metodo, operatore (anche chi non è più in servizio), PT tutti/esterni/interni. Periodo predefinito gli ultimi
  4 anni, con la possibilità di dare un periodo diverso a PT, prove in doppio e χ² diluizioni.
- **Contenuto**:
  - intestazione con parametro, riferimento, revisioni ArcLab e PP vigente collegata (link alla scheda);
  - riepilogo per sezione con classe A/B/C (regole del fascicolo operatore, senza recupero);
  - grafico degli z-score e carte di controllo delle prove in doppio e del χ², una per revisione;
  - tabella per operatore con le prove eseguite sul metodo (nuova query ArcLab in sola lettura) e il link al suo fascicolo
    operatore;
  - dettaglio dei PT.
  - I numeri di NC portano al dettaglio PT nella pagina oppure a Prove in doppio, già filtrato con tutte le revisioni.
- **Stampa/PDF** A4 orizzontale: ogni sezione su una pagina nuova, metodo e «Pagina X di Y» nel piè di pagina, riquadro note
  e firma. **Excel** con i fogli Riepilogo, PT, Doppi, Diluizioni, Operatori; export in audit (`qualita.fascicolometodo.esporta`).
- **Link al fascicolo metodo** dal nome del metodo in: fascicolo operatore, sintesi Prove in doppio, copertura PT, scheda
  della matrice dei rischi, scheda PP.
- Grafico z-score e carta di controllo spostati in due viste condivise. PT › Grafico e Prove in doppio restano identiche,
  verificato confrontando le pagine prima e dopo.
- Nessuna migrazione. ArcLab solo in lettura.
- File:
  - Core: Qualita/MotoreFascicoloMetodo.cs, Repository/IRepositoryProveOperatore.cs;
  - Dati: ArcLab/Repository/RepositoryProveOperatore.cs;
  - Web: Controllers/FascicoloMetodoController.cs, Controllers/FascicoloOperatoreController.cs (Foglio e colori riusabili),
    Servizi/GraficiQualita.cs, Views/FascicoloMetodo/Index.cshtml, Views/Shared/_GraficoZPt.cshtml,
    Views/Shared/_CartaControlloDoppi.cshtml, Views/Pt/Grafico.cshtml, Views/Doppi/Index.cshtml, Views/Doppi/Sintesi.cshtml,
    Views/Pt/Copertura.cshtml, Views/FascicoloOperatore/Index.cshtml, Views/MatriceRischi/Scheda.cshtml,
    Views/ProcedureProva/Scheda.cshtml, Navigazione/MenuApplicazione.cs;
  - test: tests/LaboratorioAI.Core.Tests/MotoreFascicoloMetodoTest.cs;
  - documenti: docs/definizioni/definizione-qualita-fascicolo-metodo.md, LEGGIMI.md.

## 08/12/2026 – Qualità: grafico z-score, punti con la stessa data
- **Grafico z-score** di PT › Grafico e del Fascicolo metodo (stessa vista condivisa):
  - **Stessa data**: le prove con la stessa data non si sovrappongono più. I punti sono affiancati in orizzontale (9 px l'uno
    dall'altro, nell'ordine della legenda) e il valore di z non cambia.
    Esempio: m403 del 20/03/25, tre operatori con z 0,20 / 0,17 / 0,20.
  - **Passaggio del mouse**: su un punto si leggono data, circuito, operatore e z.
  - **Una sola data** (o date entro 60 giorni): l'asse del tempo si allarga di 6 mesi per parte attorno alle prove, invece
    dell'intervallo di un mese di prima. Con al massimo 3 date, queste sono scritte sotto l'asse.
- Il Fascicolo operatore non ha il grafico z-score: per lui non cambia nulla. Nessuna migrazione.
- File: Web/Views/Shared/_GraficoZPt.cshtml.

## 08/12/2026 – Qualità: fascicoli metodo in serie
- Nuova pagina **Qualità › Fascicoli metodo in serie** (permesso `qualita.consulta`): prepara in una volta i fascicoli di più
  metodi accreditati, per il riesame e le visite ACCREDIA.
  - **Scelta**: elenco dei metodi accreditati (revisioni unite) con spunta, reparto, matrice, PP, ultimo PT di sempre secondo
    il tipo scelto (E = esterno, I = interno), numero di PT / doppi / χ² nei periodi predefiniti. Filtri per reparto, matrice
    e testo; «Spunta tutti» / «Nessuno» sui metodi visibili.
  - **Periodi**: predefiniti in alto (PT, prove in doppio, χ²: ultimi 4 / 6 / 8 / 10 anni; tipo di PT tutti / esterni /
    interni). Per ogni metodo e sezione: «predefinito», 4–10 anni o «date a mano». Le righe con periodi diversi sono evidenziate.
  - **Ricorda queste impostazioni** (solo con `qualita.gestisci`): salva predefiniti, periodi di ogni metodo e spunte.
  - **Prepara i fascicoli** (si apre in una nuova scheda): copertina con data, chi l'ha prodotta, tipo di PT e tabella
    riassuntiva (PP, periodi, classi PT / doppi / χ², NC; righe rosse con NC, gialle senza controlli). Poi il fascicolo di ogni
    metodo, identico al Fascicolo metodo.
  - **Stampa / PDF**: un unico PDF dal browser. Ogni fascicolo parte su una pagina nuova, con il piè di pagina «Fascicolo n di
    N – metodo»; «Pagina X di Y» conta tutto il documento. **Excel riassuntivo** con la tabella della copertina.
  - Dati di ArcLab letti una volta sola per tutti i metodi (sola lettura), elaborazione immediata.
    Audit: `qualita.fascicoliserie.genera`, `.esporta`, `.ricorda`, con metodi e periodi.
- Il contenuto del Fascicolo metodo è ora in una vista condivisa (`_Contenuto` + `_Stile`): la pagina singola resta identica,
  verificato confrontando l'HTML prima e dopo su 5 casi.
- **Migrazione `FascicoliMetodoSerie`**: nuova tabella `qualita.ImpostazioniFascicoloMetodo` (un record per metodo: spunta e
  periodi ricordati, indice unico su ChiaveMetodo). I predefiniti stanno in `Configurazioni`, chiave
  `Qualita.FascicoliSerie.Predefiniti`. Già applicata a `LaboratorioAI_Test`; in produzione si applica da sola alla pubblicazione.
- File:
  - Core: Entita/ImpostazioneFascicoloMetodo.cs, Qualita/MotoreFascicoliSerie.cs, Repository/IRepositoryProveOperatore.cs;
  - Dati: LaboratorioAI/Configurazioni/ConfigurazioneImpostazioneFascicoloMetodo.cs, LaboratorioAI/ContestoLaboratorioAI.cs,
    Migrations/20261208172419_FascicoliMetodoSerie*, Qualita/ServizioFascicoliSerie.cs,
    ArcLab/Repository/RepositoryProveOperatore.cs;
  - Web: Controllers/FascicoliSerieController.cs, Controllers/FascicoloMetodoController.cs (VistaFascicoloMetodo),
    Servizi/LinkProcedureProva.cs (PpPerChiaveAsync), Views/FascicoliSerie/Index.cshtml, Views/FascicoliSerie/Serie.cshtml,
    Views/FascicoloMetodo/Index.cshtml, _Contenuto.cshtml, _Stile.cshtml, Navigazione/MenuApplicazione.cs, Program.cs;
  - test: tests/LaboratorioAI.Core.Tests/MotoreFascicoliSerieTest.cs;
  - documenti: CLAUDE.md e HANDOFF §11 (nuova regola sulle migrazioni), docs/definizioni/definizione-qualita-fascicoli-in-serie.md,
    LEGGIMI.md.

## 08/12/2026 – Stampa: niente avvisi della pagina nei PDF
- Gli avvisi e promemoria della pagina (aggiornamento dati AZW, campioni in ritardo, «consultazione in sola lettura») non
  vengono più stampati. Finivano nei PDF di fascicolo metodo, fascicolo operatore e fascicoli in serie. La regola è nel CSS
  comune, quindi vale per la stampa di tutte le pagine.
  Verificato con un PDF di Edge: l'avviso AZW era visibile a schermo e nel PDF non c'è.
- Fascicoli in serie: verificato che con la stampa del browser «Pagina X di Y» non può ricominciare per ogni fascicolo.
  Con Edge il contatore delle pagine non si azzera e «di Y» è sempre il totale del documento. Resta la numerazione
  continua, con «Fascicolo n di N – metodo» nel piè di pagina; verificato anche questo su un PDF reale (22 pagine, 4 fascicoli).
- File: Web/wwwroot/css/sito.css.

## 08/12/2026 – Qualità: metodi qualitativi, sensibilità e specificità
- **Metodi qualitativi** (presenza/assenza): riconosciuti dal «Tipo metodo» = qualitativo di ArcLab.
- **Conteggi e formule**: VP (trovato + atteso = 2), VN (= 0), FN (z = −4), FP (z = +4), come le query Access del report
  CQest (EL 18). Sensibilità = VP / (VP + FN), specificità = VN / (VN + FP), «n.d.» se il denominatore è 0. In rosso sotto il
  100%. La classe A/B/C non cambia.
- **Righe non contate**: trovato ≠ atteso ma z = 0, come Access. Sono elencate sotto il riquadro con data, metodo e commento.
- **Dove**:
  - **PT › Risultati**: riquadro sotto ogni metodo qualitativo.
  - **Fascicolo metodo**: riquadro «Metodo qualitativo» nella sezione PT, riga nell'Excel.
  - **Fascicoli in serie**: colonna S / Sp in copertina e nell'Excel.
  - **Fascicolo operatore**: S / Sp dell'operatore nella tabella per metodo e nel dettaglio PT; colonne VP…Sp nell'Excel.
  - **Matrice dei rischi**: S e Sp nel dettaglio proposto di «circuiti interlaboratorio» e «campioni contaminati».
    Sotto il 100% la probabilità proposta è almeno 2. Con «n.d.» la probabilità non cambia e il dettaglio scrive
    «nessun campione positivo… sensibilità non valutabile» (o negativo / specificità).
- **Regola corretta** per i PT senza z-score: prima lo z; se manca, «trovato ≠ atteso = insoddisfacente» solo nei qualitativi
  (esterni e interni). I quantitativi senza z sono «non valutabili»; prima, se interni, risultavano insoddisfacenti. Vale per
  fascicoli e campioni contaminati della matrice.
- **Verifica con Access**: Salmonella AFNOR BRD 07/11-12/05 (250 g), ultimi 4 anni → VP 38, VN 30, S 100%, Sp 100%, come il
  report.
- Nessuna migrazione. ArcLab solo in lettura (letto in più il tipo del metodo).
- File:
  - Core: Qualita/MotoreQualitativi.cs (nuovo), Qualita/MotorePt.cs (ProvaPt.Qualitativo), Qualita/MotoreFascicoloOperatore.cs,
    Qualita/MotoreFascicoloMetodo.cs, Qualita/MotoreMatriceRischi.cs;
  - Dati: ArcLab/Repository/RepositoryPt.cs;
  - Web: Servizi/GraficiQualita.cs (RiquadroQualitativo), Views/Shared/_RiquadroQualitativo.cshtml, Views/FascicoloMetodo/_Contenuto.cshtml,
    Views/FascicoliSerie/Serie.cshtml, Views/FascicoloOperatore/Index.cshtml, Views/Pt/Risultati.cshtml,
    Controllers/FascicoloMetodoController.cs, Controllers/FascicoliSerieController.cs, Controllers/FascicoloOperatoreController.cs;
  - test: MotoreQualitativiTest.cs (nuovo), MotoreFascicoloOperatoreTest.cs;
  - documenti: definizioni pt, fascicolo-metodo, fascicolo-operatore, fascicoli-in-serie, matrice-rischi.

## 09/12/2026 – Portale clienti: niente codici via email all'accesso
- **Verifica dei browser nuovi spenta**: chi entra con codice cliente + partita IVA entra subito, senza codice via email.
- **«Password dimenticata?» spento**: nella pagina di accesso c'è la frase «Hai dimenticato la password? Contatta il laboratorio
  (tel. 0541 830442, info@mare-a.com) e la riportiamo alla partita IVA». L'operatore usa «Ripristina credenziali originali».
- Le due funzioni restano nel codice: si riaccendono nel file `appsettings.json` del Portale, sezione `Portale`,
  con `VerificaBrowserNuovi` e `RecuperoPasswordEmail` a `true` (di base `false`).
- Invariati: password personale (pulsante «Password»), OTP della firma delle Condizioni, protezione dai tentativi ripetuti,
  impronta della password, registro degli eventi.
- Da pubblicare con il prossimo `Pubblica-Portale.bat` (in produzione il portale è fermo al 16/11).
- Nessuna migrazione.
- File: Portale/Servizi/OpzioniPortale.cs, Portale/Servizi/ServizioAccessoPortale.cs, Portale/Controllers/PasswordController.cs,
  Portale/Views/Home/Index.cshtml, Portale/wwwroot/js/portale.js, Portale/wwwroot/css/portale.css, Portale/appsettings.json;
  definizione-password-portale.md.

## 09/12/2026 – Proposta controlli: ricerca dei metodi come in Metodi e controlli, accorpamento (fase 1)
Richiesta di Ludovico Zatterin; definizione `docs/definizioni/definizione-proposta-controlli-preventivi.md` (fasi 1 → 3 → 2).
- **Ricerca dei metodi**: in Proposta controlli la tendina diventa la ricerca a suggerimenti di Ricerche › Metodi e controlli
  (ID, norma, parametro, denominazione, sigla, metodo, dettagli, unità; «A» = accreditato MARE.A; laboratorio esterno).
  Il codice è condiviso: nuovo modulo `wwwroot/js/moduli/ricerca-metodi.js`, usato da entrambe le pagine. Basta il permesso
  `controlli.proponi`.
- **Accorpare**: «Parti da un controllo» come prima, più «Aggiungi i metodi di un altro controllo», ripetibile. Niente
  doppioni; nelle note si scrive «Accorpa: ID nome»; i metodi di un secondo laboratorio esterno restano fuori e lo si dice.
- **Controlli che contengono già tutti i metodi scelti** (più altri, o gli stessi): elencati sotto la tabella dei metodi.
- Catalogo dei metodi: ora legge anche l'accreditamento MARE.A (prima risultava sempre «no»). Effetto anche in Preventivi:
  un metodo accreditato scelto dal catalogo in un controllo libero ora risulta accreditato.
- **Preventivi, controllo in subappalto (campo libero)**: i suoi metodi non risultano mai «accreditati MARE.A», nemmeno se
  il metodo scelto dal catalogo è accreditato da noi e il laboratorio è stato tolto (in offerta «—»). Con il laboratorio
  esterno resta il simbolo §. Verificato su un preventivo di prova con il metodo 520 (accreditato MARE.A, affidato a EPTA):
  controllo esistente 3317 e controllo libero con EPTA → §; controllo libero senza laboratorio → «—».
  I preventivi già salvati non cambiano: offerta e ristampa usano i dati salvati.
- Guida di Proposta controlli aggiornata. Nessuna migrazione; ArcLab solo in lettura.
- File: Core/Repository/IRepositoryControlli.cs (VoceMetodo: NomeParametro, RifMetodo, TestoRicerca),
  Dati/ArcLab/Repository/RepositoryControlli.cs, Web/Controllers/ControlliController.cs (`api/controlli/contenuti-in`),
  Web/Views/Controlli/Index.cshtml, Web/wwwroot/js/moduli/controlli.js, Web/wwwroot/js/moduli/metodi.js,
  Web/wwwroot/js/moduli/ricerca-metodi.js (nuovo), Web/Views/Guide/_Controlli.cshtml,
  Web/Controllers/PreventiviController.cs, Web/wwwroot/js/moduli/preventivi.js;
  docs/definizioni/definizione-proposta-controlli-preventivi.md (nuova), LEGGIMI.md.

## 09/12/2026 – Proposta controlli nel preventivo e abbinamento al controllo ArcLab (fase 3)
Definizione `docs/definizioni/definizione-proposta-controlli-preventivi.md` §3.
- **Preventivi analisi › «Aggiungi proposta controllo»**: si sceglie una proposta di Proposta controlli, anche in bozza. La
  riga copia i metodi (accreditamento, denominazione, costo e frase del laboratorio esterno letti oggi da ArcLab), il prezzo
  è la somma dei costi dei metodi. In offerta: «ANALISI DI LABORATORIO — Nome (proposta P0012)»; § per i metodi in subappalto.
- **Proposta non approvata**: il preventivo non si segna inviato o accettato, non si manda con il link di firma delle
  Condizioni, e l'offerta PDF/Word esce con «BOZZA – NON VALIDA COME OFFERTA: contiene controlli proposti non ancora approvati».
- **Prezzo minimo** della riga proposta: somma dei costi dei metodi riletta dal server dalla proposta salvata (listino ArcLab
  di oggi); sotto il minimo scatta l'approvazione di sempre.
- **Avvisi sulla riga**: «non ancora approvata», «la proposta è cambiata dopo · aggiorna la riga», «ora è il controllo ArcLab
  ID … · trasforma in controllo esistente» (solo in bozza / da approvare; con conferma che mostra le differenze dei metodi;
  prezzo, sconto, quantità e nome restano). Le proposte non si raggruppano.
- **Proposta controlli › «Abbina a ArcLab»** nel registro delle proposte approvate: propone i controlli con esattamente gli
  stessi metodi, si conferma l'ID; la proposta diventa «Importato». Nel registro compare il codice P0012.
- **Migrazione `ProposteControlliNeiPreventivi`** (applicata su LaboratorioAI_Test): `controlli.Proposte` + `IdControlloArcLab`,
  `DataAbbinamento`, `IdUtenteAbbinamento` (indice su `IdControlloArcLab`); `preventivi.Righe` + `DataVersioneProposta`
  (indice su `IdPropostaControllo`). Solo colonne nuove vuote; nessun dato esistente cambia.
- File: Core/Entita/Controlli.cs, Core/Entita/Preventivi.cs; Dati/.../ConfigurazioniControlli.cs, ConfigurazioniPreventivi.cs,
  Migrations/…_ProposteControlliNeiPreventivi; Documenti/GeneratoreOffertaPreventivo.cs, OffertaDocx.cs, TestiOfferta.cs;
  Web/Controllers/PreventiviController.cs, ControlliController.cs; Web/Servizi/ProposteNeiPreventivi.cs (nuovo),
  ApprovazionePrezziMinimi.cs, ServizioApprovazioni.cs; Web/Views/Preventivi/Index.cshtml; Web/wwwroot/js/moduli/preventivi.js,
  controlli.js; guide _Preventivi e _Controlli; definizione aggiornata.

## 09/12/2026 – Catalogo metodi: laboratorio esterno solo dalla tabella dei laboratori di ArcLab; stato delle proposte
- **Catalogo dei metodi** di Proposta controlli, controllo in subappalto dei preventivi e Richieste a laboratori esterni: il
  laboratorio esterno di un metodo non viene più dall'ultima riga di controllo in cui compare, ma solo dalla tabella
  `labEstMetodo` di ArcLab, come in Ricerche › Metodi e controlli (decisione di Mirko). Prima m 421 (ID 520), M 703 (5009),
  m403 (477) e M626 (4996), fatti in casa ma affidati fuori in un solo controllo (3317 Birra / EPTA, 3724 Acqua / White Lab),
  arrivavano già «esterni». Verificato: ora arrivano interni; 651 metodi su 805 hanno un laboratorio in `labEstMetodo`.
- **Proposta controlli**: il salvataggio accetta solo gli stati Bozza e Da approvare. Prima chiamando direttamente il
  servizio si poteva salvare una proposta come «Approvato» senza l'approvazione di `controlli.approva`.
- File: Dati/ArcLab/Repository/RepositoryControlli.cs; Web/Controllers/ControlliController.cs.

## 09/12/2026 – Proposta controlli: metodi non ancora in ArcLab, versioni approvate, righe non cancellate (fase 2)
Definizione `docs/definizioni/definizione-proposta-controlli-preventivi.md` §2 e decisioni di Mirko del 09/12/2026.
- **Metodo non ancora in ArcLab** nella proposta: parametro, matrice, norma/metodo, laboratorio esterno o interno, unità
  facoltativa, costo proposto, note. Interno = «metodo interno da validare, non accreditato», approvazione del responsabile
  di laboratorio. Esterno: «accreditato presso il laboratorio» solo scegliendo una riga dell'elenco prove ACCREDIA del
  laboratorio (revisione confermata), ricontrollata dal server; avvisi per laboratorio sospeso, prova sospesa, laboratorio
  non monitorato, revisione nuova («da riverificare»). Mai accreditamento MARE.A per i metodi nuovi.
- Registro con «n da creare»; e-mail di approvazione con la sezione «Metodi da creare prima del controllo».
- **Crea richiesta al laboratorio esterno**: apre Richieste a laboratori esterni precompilata con laboratorio e parametri.
- **Proposta approvata e modificata nei metodi** → «Da riapprovare»: non entra in preventivi nuovi; le note e il nome non
  tolgono l'approvazione. I preventivi fatti sulla versione approvata restano inviabili; una riga presa da una versione non
  approvata blocca invio e offerta definitiva («aggiorna la riga»). L'approvazione e l'abbinamento non cambiano più la
  versione (prima facevano comparire a torto «la proposta è cambiata dopo» nei preventivi).
- **Righe della proposta**: aggiornate al loro posto, nuove inserite, tolte disattivate (prima venivano cancellate e riscritte
  a ogni salvataggio).
- Preventivi: metodi nuovi nella riga proposta (§ e frase del laboratorio per quelli in subappalto); «Accreditato» MARE.A
  solo per metodi ArcLab accreditati eseguiti da noi (anche nelle righe proposta, come per i controlli in subappalto).
- Corretto: in Proposta controlli la funzione «Abbina a ArcLab» (fase 3) aveva un errore di scrittura che bloccava tutta la
  pagina.
- **Migrazione `MetodiNuoviNelleProposte`** (applicata su LaboratorioAI_Test): `controlli.RigheMetodo` `IdMetodoArcLab`
  facoltativo, + `MetodoNuovo`, `Parametro`, `Matrice`, `AccreditatoLab`, `IdRevisioneAccredia`, `TestoRigaAccredia`,
  `NoteMetodoNuovo`, `Attiva` (predefinito 1); `controlli.Proposte` + `DataVersioneApprovata`. Righe esistenti: attive, nessun
  altro dato cambia.
- Prove sul database di sviluppo: riga ACCREDIA inventata rifiutata; metodo interno mai accreditato; solo note → stessa
  versione e stato; metodo tolto → riga disattivata, proposta «Da approvare», esclusa dai preventivi nuovi; preventivo sulla
  versione approvata inviato; riga su versione vecchia bloccata con «BOZZA» in offerta; pagina e ricerca ACCREDIA nel browser.
  780 test superati (10 nuovi).
- File: Core/Entita/Controlli.cs; Core/Offerte/RegoleProposteControllo.cs (nuovo); Core/Accreditamenti/MotoreRigheAccredia.cs
  (nuovo); Dati/.../ConfigurazioniControlli.cs, Accreditamenti/ServizioVerificaMetodiEsterni.cs, Migrations/…_MetodiNuoviNelleProposte;
  Documenti/GeneratoreTracciatoControllo.cs; Web/Controllers/ControlliController.cs, PreventiviController.cs,
  RichiesteEsterneController.cs; Web/Servizi/AccrediaPerProposte.cs (nuovo), ProposteNeiPreventivi.cs, ApprovazionePrezziMinimi.cs;
  Web/Views/Controlli/Index.cshtml; wwwroot/js/moduli/controlli.js, preventivi.js; guide _Controlli e _Preventivi;
  tests/RegoleProposteControlloTest.cs (nuovo); definizione aggiornata.


## 10/12/2026 – Le prove non mandano più email vere

- Fuori dalla produzione (Web app e Portale) **tutte le email** (approvazioni, offerte, richieste ai laboratori esterni,
  ricevute, codici del portale…) vanno solo all'indirizzo di prova `EmailSviluppo:DeviaTutteA` di `appsettings.Development.json`.
  Oggetto con «[PROVA]», riquadro rosso in cima con i destinatari veri (A e Cc), nessuna copia (Cc) inviata.
- Se l'impostazione manca, l'email **non parte**: resta una riga nel log con destinatari e oggetto.
- In produzione non cambia niente (invio SMTP diretto come prima).
- Nota: `appsettings.Development.json` non è nel repository; sull'altra postazione, senza la riga, le email in prova
  semplicemente non partono.
- **Tracciato**: stessa protezione (`InvioEmailSviluppo`, impostazione `Posta:DeviaTutteA` nel suo
  `appsettings.Development.json`). Senza l'impostazione l'ordine al fornitore non parte e la pagina dice perché.
- Verifica della produzione: i `web.config` di Web, Portale e Tracciato (nel repository, nella cartella di pubblicazione e
  sul server SRVMAREA) contengono `ASPNETCORE_ENVIRONMENT=Production`; la pubblicazione copia il `web.config` (esclude solo
  gli appsettings*.json). Senza la variabile ASP.NET Core vale comunque «Production». In produzione le email partono come prima.
- Nuova regola n. 6 in CLAUDE.md: «Le prove non devono mai mandare email vere».
- Decisioni di Mirko sulla fase 2 delle proposte: cambiare il nome non toglie l'approvazione; le proposte «Trasmesso» non
  si modificano (se serve se ne fa una nuova); i dati di prova restano nel database di sviluppo.
- Test: 783 Laboratorio AI (3 nuovi), 162 Tracciato (3 nuovi). Nessuna migrazione.
- File: Core/Servizi/DeviazioneEmail.cs (nuovo); Dati/Email/ServizioEmailSviluppo.cs (nuovo); Web/Program.cs;
  Portale/Program.cs; Tracciabilita.Core/Motori/DeviazionePosta.cs (nuovo); Tracciabilita.Web/Servizi/InvioEmail.cs,
  Program.cs; appsettings.Development.json di Web, Portale e Tracciato (locali); tests/DeviazioneEmailTest.cs e
  tests/LaboratorioAI.Tracciabilita.Tests/DeviazionePostaTests.cs (nuovi); CLAUDE.md.


## 10/12/2026 – Laboratori esterni: mai il nome per il cliente, e solo laboratori Attivi e con Frase

Richiesta di Zatterin, decisioni di Mirko del 10/12/2026 (definizione `docs/definizioni/definizione-laboratori-esterni-documenti-cliente.md`).
- **Nota per il cliente** = Frase del laboratorio in ArcLab esattamente com'è + «– prova non accreditata dal nostro
  Laboratorio», con § (o §1, §2…). Si usa sempre la Frase attuale di ArcLab, anche per righe vecchie salvate senza.
  Tolto il ripiego «laboratorio esterno qualificato» e il nome del laboratorio quando mancava la Frase. Nessun numero ACCREDIA.
- **Pulizia automatica dei nomi** da titoli dei controlli, metodi, riferimenti e note in tutti i documenti per il cliente:
  - offerta Word e PDF;
  - offerta del portale (pagina e PDF);
  - ordine di accettazione (Word e PDF);
  - ordine privati;
  - contratto di consulenza.
  Es. «Acque di piscina Vasca 2 (nostro + EPTA)» → «Acque di piscina Vasca 2 (nostro)»; non restano «( + )», parentesi vuote
  o doppi spazi. Ricerca a parola intera (Eptacloro resta), dai nomi di ArcLab (anche le sigle senza punti: C.S.A. → CSA,
  L.A.V. → LAV) e dalle parole chiave di «Sigle laboratori esterni».
- **Avviso nel preventivo** (riga arancione) quando un titolo, un metodo o le note contengono il nome di un laboratorio, o
  c'è un laboratorio non usabile.
- **Regola «usabile in subappalto» = Attivo e Frase in ArcLab**. Messaggi: «Laboratorio esterno non attivo in ArcLab»,
  «Laboratorio non qualificato: manca la Frase in ArcLab». Oggi non usabili: i due Protex (senza Frase) e Consorzio
  Interuniversitario, Green Analytics, Rocchi, Neotron, Synlab (non attivi).
  - Non si scelgono (si vedono in grigio con il motivo) in: proposte controlli, preventivi analisi, contratti di
    consulenza, richieste a laboratori esterni, invio campioni.
  - I documenti che li contengono già si modificano ma non si inviano:
    - proposta: non si approva;
    - preventivo: non diventa inviato o accettato, e l'offerta esce «BOZZA»;
    - offerta del portale: non si approva;
    - contratto: non diventa inviato o accettato;
    - richiesta o invio al laboratorio: non parte.
  - Nelle richieste e negli invii al laboratorio il nome resta (il documento va a lui).
- **Sigle laboratori esterni**: nuove colonne «Attivo in ArcLab», «Frase (ArcLab)» e «Usabile in subappalto» (sola lettura).
  La vecchia colonna «Attivo» della sigla ora si chiama «Sigla attiva».
- **Elenco da rinominare in ArcLab**: `docs/Controlli_ArcLab_con_nome_laboratorio.xlsx`, con 105 controlli attivi su 1829.
  Contiene ID, titolo, nome trovato e titolo proposto senza il nome. Le 86 righe di prima venivano da una ricerca a pezzi
  di parola. Ora conta la parola intera e in più si trovano CSA (15) e LAV (6). Esempi da guardare:
  - 3426 «Acqua (Torbidità Accreditata Epta)» diventa «(Torbidità Accreditata)»: va rinominato in ArcLab;
  - 3893 «… White» non viene tolto da solo («white» è una parola comune).
- Sola lettura su ArcLab (SELECT). Prove solo su LaboratorioAI_Test, nessuna email.
- Test: 825 Laboratorio AI (42 nuovi):
  - regola, nota, parole e pulizia con i casi difficili;
  - un test che genera i documenti veri e fallisce se il nome del laboratorio arriva al cliente.
  Tracciato 162. Nessuna migrazione.
- File:
  - Core: Offerte/LaboratoriEsterniPerCliente.cs (nuovo), Servizi/IFonteLaboratoriPerCliente.cs (nuovo),
    Modelli/ModelliRicerca.cs;
  - Dati: LaboratorioAI/FonteLaboratoriPerCliente.cs (nuovo), ArcLab/Repository/RepositoryLaboratoriEsterni.cs;
  - Documenti: OffertaDocx, GeneratoreOffertaPreventivo, GeneratoreOffertaCliente, OrdineAccettazioneDocx,
    GeneratoreOrdineAccettazione, OrdinePrivatoDocx, ContrattoConsulenzaDocx, TestiOfferta;
  - Portale: Controllers/OfferteController.cs, Servizi/ServizioOrdiniPortale.cs, Program.cs;
  - Web, controller: Controlli, Preventivi, PreventiviConsulenza, RichiesteEsterne, InviiLaboratoriEsterni,
    OrdiniAccettazione, RichiestePrivati, SigleLaboratori;
  - Web, altro: Servizi/ServizioApprovazioni.cs, Program.cs, viste Preventivi/Index, RichiesteEsterne/Modifica,
    SigleLaboratori/Index;
  - JS: controlli.js, preventivi.js, invii-lab-esterni.js, sigle-laboratori.js;
  - guide: _Preventivi, _Controlli, _PreventiviConsulenza, _InviiLaboratoriEsterni, _SigleLaboratori;
  - test: LaboratoriEsterniPerClienteTest.cs, DocumentiSenzaNomeLaboratorioTest.cs (nuovi), progetto dei test con
    riferimento a Documenti e PdfPig;
  - docs: definizioni (nuova + LEGGIMI + proposte), Excel dei controlli.


## 10/12/2026 – Subappalto: niente «accreditata/o» nei titoli e nei metodi per il cliente

Decisione di Mirko prima della pubblicazione.
- Sulle **righe in subappalto**, nei documenti per il cliente, dal titolo e dal metodo si tolgono anche «accreditata»,
  «accreditato», «accreditate», «accreditati», «accr.», «accred.» (maiuscole e minuscole; anche «non accreditata»), con la
  stessa pulizia di spazi e parentesi. L'unica indicazione di accreditamento per il subappalto resta la nota § con la Frase.
  Es. 3426 «Acqua (Torbidità Accreditata Epta)» → «Acqua (Torbidità)».
  - Titolo «in subappalto» = il controllo ha almeno una prova di un laboratorio esterno; metodo = è esterno.
  - Righe nostre invariate; «accreditamento» non si tocca.
  - Vale in tutti i documenti per il cliente: offerta Word e PDF, offerta del portale (anche la tabella prezzi), ordine,
    ordine privati e contratto.
- **Excel** `docs/Controlli_ArcLab_con_nome_laboratorio.xlsx`:
  - nuova colonna «Contiene «accredit»» (solo il 3426 tra i 105) e proposta di titolo senza nome né accreditamento;
  - nuovo foglio «Accredit senza nome»: 6 controlli con «accredit» nel titolo ma senza nome di laboratorio, con le prove
    in subappalto. 5 sono tutti in subappalto (2715, 2803, 2810, 3136 «… presso laboratorio n°0282 (numero
    accreditamento)» e 3773 «(tutto ACCREDITATO)»); il 4125 «(metodo ISO non accr.)» è nostro e resta com'è.
- Test: 834 Laboratorio AI (9 nuovi, compreso il caso 3426). Il test sui documenti veri ora controlla anche le parole
  di accreditamento e ha trovato il riepilogo dell'ordine privati scoperto, corretto. Nessuna migrazione.
- File: Core/Offerte/LaboratoriEsterniPerCliente.cs; Documenti: OffertaDocx, GeneratoreOffertaPreventivo,
  GeneratoreOffertaCliente, OrdineAccettazioneDocx, GeneratoreOrdineAccettazione, OrdinePrivatoDocx, ContrattoConsulenzaDocx;
  Portale/Controllers/OfferteController.cs; tests LaboratoriEsterniPerClienteTest e DocumentiSenzaNomeLaboratorioTest;
  definizione laboratori esterni; Excel.


## 10/12/2026 – Titoli dei controlli per il cliente: glossario, proposte con l'AI e conferme (prima parte)

Definizione: `docs/definizioni/analisi-titoli-cliente-controlli.md` (ok di Mirko del 10/12/2026).
- **Nuova pagina** Commerciale › «Titoli per il cliente» (`/TitoliCliente`), con il permesso nuovo
  `controlli.titolicliente`. Non è in nessun ruolo predefinito: lo assegna Mirko (l'Amministratore lo ha comunque, come
  tutti i permessi). Numero «da confermare» sulla voce della home. Guida nuova.
- **Ordine di lavoro**: prima il glossario, poi i titoli.
  - «Proponi glossario con l'AI»: nome per il cliente, categoria e priorità dei parametri e nome breve delle matrici, per
    i controlli più usati (si sceglie quanti; 0 = tutti). Il programma aggiunge 9 famiglie di matrici da confermare.
  - Schede «Glossario parametri» e «Glossario matrici»: rivedere e confermare, anche più voci insieme.
  - «Proponi titoli con l'AI»: solo per i controlli con il glossario tutto confermato; gli altri vanno in «Manca
    glossario». Il titolo lo compone sempre il programma con le regole; l'AI sceglie solo tipo di analisi e parametri da
    citare. Con un solo parametro il titolo lo fa il programma senza AI.
  - Scheda «Titoli»: Da confermare / Confermati / Manca glossario, filtri per matrice e motivo, conferma singola e per
    gruppi, «Modifica e conferma» con i controlli che si aggiornano mentre si scrive, «Riporta all'automatico».
- **Prima di ogni invio all'AI** la pagina mostra il costo stimato e aspetta la conferma. Invio «a lotti» con
  Claude Opus 5.5 (metà prezzo, risposta entro 24 ore); il sito controlla da solo ogni minuto e salva le proposte, mai
  confermate. Ogni invio resta nella scheda «Invii all'AI» con costo stimato e costo reale.
- **Controlli automatici** su ogni titolo: massimo 80 caratteri; niente nomi di laboratori, «accredit…», norme o
  «conforme», sigle interne, codici di offerta, parole vaghe («completo», «routine», «di legge», «standard»); parametri
  presenti nel controllo e scritti come nel glossario (maiuscole); «e altri N» giusto; controllo misto → «Microbiologica e
  chimica» con un parametro per tipo; «su N unità» per le unità campionarie. Profili ed enti: errore nella proposta, solo
  avviso se rimessi a mano.
- Titolo ArcLab cambiato dopo la conferma → il controllo torna «Da confermare» con il vecchio titolo come proposta.
  Abbinamento di una Proposta controlli ad ArcLab → il nome della proposta, ripulito, diventa la proposta di titolo.
- **Non ancora fatto (seconda parte, prima della pubblicazione)**: l'uso dei titoli confermati nei documenti per il
  cliente (offerta Word/PDF, portale, ordine, ordine privati, contratto) e il codice «Cod. 3532» a parte. Fino ad allora i
  documenti restano come oggi.
- **Prova**: in LaboratorioAI_Test solo la prova su circa 50 controlli; giro completo e conferme in produzione dopo la
  pubblicazione. Le conferme fatte in test non vanno in produzione (database separati). Nessuna email.
- **Migrazione `TitoliControlliPerCliente`** (applicata solo a LaboratorioAI_Test): quattro tabelle nuove nello schema
  `controlli`, vuote: `TitoliPerCliente`, `GlossarioParametri`, `GlossarioMatrici`, `GenerazioniTitoli`. Nessuna tabella
  esistente cambia.
- Test: 859 Laboratorio AI (25 nuovi in RegoleTitoliClienteTest, compresi gli esempi approvati: 3747, 3458 in stile A,
  4000, 2851 «su 5 unità», 4102).
- File: Core: Entita/TitoliCliente.cs, TitoliCliente/RegoleTitoliCliente.cs, TitoliCliente/IstruzioniAiTitoli.cs,
  Repository/IRepositoryTitoliControlli.cs, Costanti/Permessi.cs; Dati: ArcLab/Repository/RepositoryTitoliControlli.cs
  (solo SELECT), Configurazioni/ConfigurazioniTitoliCliente.cs, ContestoLaboratorioAI.cs, DatiIniziali.cs, migrazione;
  IA: ClientLottiAnthropic.cs, OpzioniAnthropic.cs (ModelloTitoli e prezzi); Web: Servizi/ServizioTitoliCliente.cs,
  Servizi/ServizioLottiTitoli.cs, Controllers/TitoliClienteController.cs, ControlliController.cs (abbinamento),
  Views/TitoliCliente/Index.cshtml, js/moduli/titoli-cliente.js, Views/Guide/_TitoliCliente.cshtml, Navigazione
  (menu, guide, contatori), Program.cs; test RegoleTitoliClienteTest.cs.


## 10/12/2026 – Pulizia dei documenti per il cliente: via anche numero ACCREDIA e «numero accreditamento»

Richiesta di Mirko prima della prova sui titoli.
- Sulle **righe in subappalto** dei documenti per il cliente, oltre al nome del laboratorio e alle parole «accreditata/o»,
  si tolgono ora:
  - il **numero ACCREDIA dei laboratori esterni**, letto da ArcLab (colonna `NumeroAccredia` di `LabEsterno`, più il
    numero in fondo al nome, es. «EPTA NORD Srl n 0282», perché in ArcLab i due non sempre coincidono). Si toglie con o
    senza zeri iniziali, se preceduto da «n», «n°», «n.», «nr», «numero» oppure scritto con gli zeri («0282»). Un «282»
    senza niente davanti resta (potrebbe essere una quantità);
  - le frasi «presso (il) laboratorio (esterno) n°…», «(numero accreditamento)», «numero/n./n°/nr. (di)
    accreditamento».
- Esempio reale (2715, 2803, 2810, 3136): «Alimenti Chimico Olio profilo 1 - prove eseguite in subappalto presso
  laboratorio n°0282 (numero accreditamento)» → «Alimenti Chimico Olio profilo 1 - prove eseguite in subappalto».
  Controllato su tutti i 1823 controlli attivi di ArcLab: le regole nuove toccano solo questi 4.
- I **controlli automatici dei titoli per il cliente** segnalano come errore anche un numero di accreditamento o
  «numero accreditamento».
- Le righe nostre (non in subappalto) non cambiano. ArcLab: solo lettura (una colonna in più nella SELECT).
- Test: 869 Laboratorio AI (10 casi nuovi, compresi 2715, 2803, 2810, 3136).
- File: Core/Modelli/ModelliRicerca.cs (`VoceLaboratorioEsterno.NumeroAccredia`), Core/Offerte/LaboratoriEsterniPerCliente.cs,
  Core/TitoliCliente/RegoleTitoliCliente.cs, Dati/ArcLab/Repository/RepositoryLaboratoriEsterni.cs,
  tests/LaboratoriEsterniPerClienteTest.cs.


## 11/12/2026 – Titoli dei controlli per il cliente nei documenti e «Cod.» a parte (seconda parte)

Definizione: `docs/definizioni/analisi-titoli-cliente-controlli.md` §8 (ok di Mirko dell'11/12/2026).
- Nei documenti per il cliente va il **titolo confermato** del controllo (Commerciale › Titoli per il cliente) quando la
  descrizione nel documento è ancora quella di ArcLab. Se l'operatore ha scritto una descrizione sua, o se è un gruppo
  di controlli, resta la sua, ripulita come sempre. Senza titolo confermato: il titolo ArcLab ripulito, come prima.
- Il **codice** non è più attaccato al titolo («(ID 3532)», «(ID controllo 3532)»): va a parte, sempre «Cod. 3532».
  - **Preventivo Word e PDF**: intestazione «Analisi di laboratorio – *titolo*», non più tutta in maiuscolo; sotto, una
    riga piccola grigia «Cod. 3532» (gruppo «Cod. 3532, 3600»). Proposte e controlli liberi, che non sono ancora in
    ArcLab, non hanno codice (vedi la voce successiva).
  - **Offerta laboratorio** (PDF e portale): colonna «Cod.» (prima «Cod. Controllo») e titolo nella colonna «Incarico»;
    nel dettaglio il titolo e sotto «Cod. 3532».
  - **Ordine di accettazione** Word e PDF: riga «Controllo» con il titolo e riga «Cod.» sotto.
  - **Ordine dei privati**: colonna «Cod.» nel riepilogo; «Analisi – *titolo*» e sotto «Cod. 3532»; anche nell'Allegato 1.
  - **Contratto di consulenza**: il titolo dell'analisi e sotto «Cod. 3532».
- Le offerte già firmate (salvate come PDF con impronta) non cambiano. Un documento scaricato di nuovo esce con le regole
  di oggi.
- Le pagine interne dei colleghi non cambiano (restano «(ID …)»).
- Guide aggiornate: «Titoli per il cliente» (dove va il titolo) e «Preventivi analisi» (come compare il controllo).
- Nessuna migrazione. Nessuna email.
- Test: 882 Laboratorio AI (13 nuovi in TitoliClienteNeiDocumentiTest: regola del titolo, riga del codice e i documenti
  veri generati: preventivo Word e PDF, offerta laboratorio PDF e portale, ordine di accettazione Word e PDF, ordine dei
  privati, contratto).
- File: Core: TitoliCliente/TitoliNeiDocumenti.cs (nuovo), Offerte/LaboratoriEsterniPerCliente.cs (TitoloControllo);
  Dati: LaboratorioAI/FonteLaboratoriPerCliente.cs (legge i titoli confermati); Documenti: CodiceControlloPdf.cs (nuovo,
  riga «Cod.» per PDF e Word), TestiOfferta.cs, OffertaDocx.cs, GeneratoreOffertaPreventivo.cs, GeneratoreOffertaCliente.cs,
  OrdineAccettazioneDocx.cs, GeneratoreOrdineAccettazione.cs, OrdinePrivatoDocx.cs, ContrattoConsulenzaDocx.cs; Portale:
  wwwroot/js/portale.js; Web: Views/Guide/_TitoliCliente.cshtml, _Preventivi.cshtml, Navigazione/Guide.cs; test:
  TitoliClienteNeiDocumentiTest.cs, DocumentiSenzaNomeLaboratorioTest.cs, LaboratoriEsterniPerClienteTest.cs.


## 11/12/2026 – Codice solo per i controlli ArcLab; laboratori monitorati: numero unico solo fra gli attivi

Richieste di Mirko dopo la seconda parte dei titoli.
- **Documenti per il cliente: nessun codice per i controlli non ancora in ArcLab.** Una proposta di controllo («P0012»)
  o un controllo libero («L00001») non ha la riga «Cod.»; in un gruppo si citano solo i codici ArcLab
  («3532-L00002» → «Cod. 3532»). Nelle pagine interne P… e L… restano. Nota aggiunta anche in
  definizione-proposta-controlli-preventivi.md §3.
- **Laboratori esterni monitorati (ACCREDIA)**: il controllo «numero già usato» non conta più le voci disattivate. Si può
  così disattivare la voce doppia di un laboratorio (es. Protex Italia, Id ArcLab 1674573663) e aggiungere quella attiva
  con lo stesso numero e sede. Riattivare una voce con un numero già usato da un laboratorio attivo resta vietato.
  I controlli ACCREDIA lavorano solo sui laboratori attivi, quindi la voce disattivata non dà fastidio.
- **Migrazione `AccreditamentiNumeroUnicoSoloAttivi`**: l'indice unico su numero e sede di `labesterni.Accreditamenti`
  vale solo per le righe attive (`[Attivo] = 1`). Nessuna colonna e nessun dato cambiano. File creato; da applicare su
  LaboratorioAI_Test dopo l'ok di Mirko.
- **Punto aperto** nella definizione dei titoli: copia PDF con impronta salvata quando preventivo o ordine passa a
  «Inviato», e scaricamento da quella copia (da definire).
- Test: 882 Laboratorio AI (aggiornati i casi della riga del codice; nuovo: proposte e controlli liberi senza codice).
- File: Core/TitoliCliente/TitoliNeiDocumenti.cs, Documenti/TestiOfferta.cs, Dati: Accreditamenti/ServizioLaboratoriMonitorati.cs,
  Configurazioni/ConfigurazioniAccreditamentiEsterni.cs, migrazione; guida _Preventivi.cshtml; definizioni
  analisi-titoli-cliente-controlli.md e definizione-proposta-controlli-preventivi.md; test TitoliClienteNeiDocumentiTest.cs.


## 11/12/2026 – Laboratori monitorati ACCREDIA: nel menu «Aggiungi laboratorio» tutti i laboratori di ArcLab

Segnalazione di Mirko (Oil Control Transformers non compariva).
- Il menu «Laboratorio (da ArcLab)» della finestra «Aggiungi laboratorio» (Laboratori Esterni › Laboratori esterni
  monitorati) usava la lista dei filtri della pagina, che contiene solo i laboratori con almeno una prova in ArcLab
  (`rigametodo`). Mancavano così i laboratori senza prove: Oil Control Transformers, la voce attiva di Protex, ALS
  Italia, Neotron.
- Ora il menu mostra **tutti** i laboratori di LabEsterno, con accanto «— non attivo» e/o «— nessuna prova in ArcLab».
  La lista dei filtri della pagina, di Invio campioni e di Richieste esterne non cambia.
- Migrazione `AccreditamentiNumeroUnicoSoloAttivi` (voce precedente) **applicata su LaboratorioAI_Test** e verificata:
  indice `IX_Accreditamenti_NumeroAccreditamento_Sede` unico con filtro `[Attivo]=(1)`.
- ArcLab: solo lettura (query nuova `LaboratoriPerMonitoraggioAsync`). Nessuna migrazione nuova. Nessuna email.
- Provato sull'app in locale: il menu elenca 22 laboratori, Oil Control compreso. Test: 882 Laboratorio AI.
- File: Core/Modelli/ModelliRicerca.cs (`LaboratorioPerMonitoraggio`), Core/Repository/IRepositoryLaboratoriEsterni.cs,
  Dati/ArcLab/Repository/RepositoryLaboratoriEsterni.cs, Web/Controllers/LaboratoriEsterniController.cs
  (`api/laboratori-esterni/accreditamenti/laboratori-arclab`), wwwroot/js/moduli/laboratori-esterni.js.


## 11/12/2026 – Pulizia dei documenti: numeri ACCREDIA vecchi da una lista fissa, non più dal nome ArcLab

Mirko ha tolto i numeri dai nomi dei laboratori in ArcLab: il numero ACCREDIA sta solo in `LabEsterno.NumeroAccredia`.
- La pulizia dei documenti per il cliente non legge più il numero dal nome. Toglie il numero della colonna e i numeri
  vecchi (prima del 2025) di una lista fissa nel codice, legata all'Id del laboratorio (`NumeriAccreditamentoStorici`:
  es. EPTA NORD «0282», ARPAM «0271», WHITE LAB «0183L»).
- Controllato: nessun'altra parte del programma usava il numero nel nome (il riquadro «Numero ACCREDIA diverso in
  ArcLab» confronta la colonna con il numero monitorato; il monitoraggio usa la sua tabella; gli elenchi mostrano il nome).
- Pulizia rilanciata sui 1829 controlli attivi di ArcLab (sola lettura): nessun titolo per il cliente contiene un numero
  ACCREDIA, vecchio o nuovo.
- Definizione dei titoli: aggiunti i punti aperti «documenti in inglese con FraseInglese» ed «Excel certificato della
  Consultazione resta interno».
- Test: 883 Laboratorio AI (nuovo: numeri vecchi dalla lista fissa con i nomi senza numero). Nessuna migrazione. Nessuna email.
- File: Core/Offerte/NumeriAccreditamentoStorici.cs (nuovo), Core/Offerte/LaboratoriEsterniPerCliente.cs,
  tests/LaboratoriEsterniPerClienteTest.cs, docs/definizioni/analisi-titoli-cliente-controlli.md.


## 14/12/2026 – Titoli per il cliente: risposte dell'AI tagliate e pulsante «Rileggi risposte»

Problema in produzione: gli invii n. 1 (11/12) e n. 2 (14/12) del glossario hanno dato «0 parametri proposti».
- Causa (verificata in sola lettura su log, `controlli.GenerazioniTitoli` e risposte dei lotti rilette da Anthropic): il
  limite di lunghezza delle risposte sui parametri era troppo basso (45 token per parametro: 2.100 per 40 parametri). L'AI
  si è fermata a metà elenco (stop_reason «max_tokens»; invio 2: 2.100 + 1.785 = 3.885 token, esattamente il limite) e il
  programma, non trovando la «]» finale, scartava tutta la risposta senza dirlo. Le matrici, più corte, sono passate.
- Correzioni:
  - limite portato a 100 token per parametro e 40 per matrice (è solo un tetto: si paga quello che l'AI scrive);
  - lettura tollerante: da una risposta tagliata o con un elemento rovinato si salvano le voci complete;
  - l'esito dell'invio dice quante risposte sono state tagliate;
  - scheda «Invii all'AI»: pulsante **«Rileggi risposte»** sugli invii completati (entro 29 giorni): rilegge da Anthropic le
    risposte già pagate e salva le proposte che mancano, senza nuovo invio e senza costi. Non tocca voci o titoli confermati.
- Con le risposte di produzione: «Rileggi» sull'invio 1 recupera 58 parametri su 73, sull'invio 2 altri 2 (60 in tutto);
  i 13 rimasti si propongono con un nuovo invio (pochi centesimi).
- Test: 887 (nuovo `RisposteAiTitoliTest`, con la risposta reale tagliata dell'invio 1 in `tests/.../Dati/`). Nessuna migrazione.
- File: Core/TitoliCliente/IstruzioniAiTitoli.cs, IA/ClientLottiAnthropic.cs, Web/Servizi/ServizioTitoliCliente.cs,
  Web/Controllers/TitoliClienteController.cs, Web/wwwroot/js/moduli/titoli-cliente.js, tests/RisposteAiTitoliTest.cs,
  tests/Dati/risposta-glossario-troncata-20261211.txt, tests/LaboratorioAI.Core.Tests.csproj, Views/Guide/_TitoliCliente.cshtml.


## 14/12/2026 – Titoli per il cliente: titolo leggibile e parametri accanto

Scheda «Titoli» della pagina Titoli per il cliente:
- il titolo per il cliente si vede per intero, come testo che va a capo (prima la casella stretta lo tagliava,
  es. «Ghiaccio – Microbiologica (E.»); la colonna è più larga e «Controlli» più stretta;
- la casella per correggerlo compare solo con «Modifica e conferma» (poi «Salva e conferma» o «Annulla»);
- accanto al titolo c'è l'elenco dei parametri del controllo con i nomi del glossario, in ordine di importanza: in grassetto
  quelli citati nel titolo, in giallo quelli senza voce nel glossario, e quanti «non vanno nel titolo».
- Test: nuovo `ParametriDaRivedereTest`. Nessuna migrazione.
- File: Core/TitoliCliente/RegoleTitoliCliente.cs (PerRevisione), Web/Servizi/ServizioTitoliCliente.cs,
  Web/Controllers/TitoliClienteController.cs, Web/wwwroot/js/moduli/titoli-cliente.js, Views/TitoliCliente/Index.cshtml,
  Views/Guide/_TitoliCliente.cshtml, tests/RegoleTitoliClienteTest.cs.


## 14/12/2026 – Ora italiana nelle pagine Titoli per il cliente e Limiti normativi

Le date con l'ora sono salvate in UTC; in alcune pagine arrivavano al browser senza l'indicazione «UTC» e si vedevano un'ora
indietro (es. 20:59 invece di 21:59).
- Titoli per il cliente: «Inviato» e fine degli invii all'AI, data di conferma dei titoli.
- Limiti normativi: date di proposta, validazione e modifica delle schede, ultima verifica delle fonti, giri di verifica.
- Controllate le altre pagine nuove: Ordini di accettazione, Invii ai laboratori esterni, Direzione e commenti AI erano già
  giuste. Controllo pubblicazione mostra le date del database del portale certificati (Marea.Entries) così come sono: non toccata.
- Test: 888. Nessuna migrazione.
- File: Web/Controllers/TitoliClienteController.cs, Web/wwwroot/js/moduli/limiti-normativi.js.


## 15/12/2026 – Titoli per il cliente: invio n. 6 fermo e messaggio «Errore» senza dettagli

Produzione: l'invio n. 6 (1320 titoli, 14/12 22:16) restava «In corso, 0 di 1320 pronte». Verificato in sola lettura:
Anthropic l'aveva finito in 3 minuti (22:19, 1320 riuscite, nessun errore). Il programma non riusciva a salvare le risposte:
due parametri ArcLab dello stesso controllo con lo stesso nome nel glossario («Listeria monocytogenes», es. ricerca e conta)
mandavano in errore i controlli automatici del titolo («An item with the same key has already been added»). Il servizio in
background riprovava ogni minuto senza scriverlo nella pagina; «Controlla ora» dava errore 500 e la pagina mostrava solo «Errore».
- Due parametri con lo stesso nome per il cliente si citano una volta sola; i controlli del titolo non si rompono più.
- Un controllo che non si riesce a salvare non blocca più gli altri: l'esito dice quanti e il primo errore.
- Se le risposte sono arrivate ma non si salvano, l'esito dell'invio lo dice (non più «0 di N pronte»).
- «Errore» dopo 3 giorni solo se Anthropic non ha davvero finito; «Rileggi risposte» anche sugli invii finiti in errore.
- I messaggi di errore della pagina dicono cosa è fallito e a che ora.
- Dopo la pubblicazione l'invio n. 6 si salva da solo al primo controllo (le risposte restano da Anthropic 29 giorni): non va
  rilanciato. Nessuna scrittura fatta in produzione.
- Test: 889 (nuovo `ParametriConLoStessoNomeTest`). Nessuna migrazione.
- File: Core/TitoliCliente/RegoleTitoliCliente.cs, Web/Servizi/ServizioTitoliCliente.cs, Web/Servizi/ServizioLottiTitoli.cs,
  Web/Controllers/TitoliClienteController.cs, Web/wwwroot/js/moduli/titoli-cliente.js, tests/RegoleTitoliClienteTest.cs.


## 15/12/2026 – Titoli per il cliente: famiglia riconosciuta anche dalla matrice ArcLab più frequente

127 controlli erano in «Manca glossario» con «matrice non riconosciuta» (titolo ArcLab senza parole di famiglia e nessuna
matrice netta). Ora, se il titolo e i prefissi dei parametri non contengono parole di famiglia, il programma cerca le stesse
parole nel nome della matrice ArcLab più frequente del controllo, anche sotto la soglia 80% / 10 campioni.
- Simulazione in sola lettura sui dati di produzione, con le famiglie corrette e nuove (elenco dato a Mirko, le inserisce lui
  dalla pagina; «conserve» e «della pesca» per non prendere «conservanti» e il frutto): da 127 a 42 controlli non riconosciuti; ne resta 1 con campioni negli ultimi 2 anni (10 campioni). Gli altri
  41 sono di prova, «Controllo Qualità» (circuiti SENATE/LGC) o senza campioni.
- Con le nuove parole circa 75 controlli «Acque reflue…», finora riconosciuti come «Acqua» (la parola «reflui» non trovava
  «reflue»), passano ad «Acque reflue». I titoli già confermati non cambiano.
- Testo della scheda Glossario matrici e guida aggiornati.
- Test: 892 (nuovo `FamigliaDallaMatricePrevalenteTest`). Nessuna migrazione.
- File: Core/TitoliCliente/RegoleTitoliCliente.cs, Web/Views/TitoliCliente/Index.cshtml, Web/Views/Guide/_TitoliCliente.cshtml,
  tests/RegoleTitoliClienteTest.cs.

**Matrice cambiata e «Riproponi i selezionati»** (stesso giorno). Con le nuove famiglie 76 titoli confermati (quasi tutti acque
reflue, più 2 ghiaccio e 1 sterilità commerciale) non iniziano più con la matrice del glossario.
- Scheda Titoli, elenco nuovo **«Matrice cambiata»**: i titoli confermati (non scritti a mano) che non iniziano con
  «Matrice – » del glossario; nella riga è scritta la matrice nuova.
- Azione in blocco **«Riproponi i selezionati»**: tornano «Da confermare» (motivo «riproposto») e il prossimo «Proponi titoli con
  l'AI» li ripropone, se sono tra i controlli scelti. Finché non si riconfermano, al cliente (pagina e documenti) va il titolo
  confermato di prima. Registrato nell'audit (`controlli.titolo.riproposto`).
- Controllato in sola lettura: un solo controllo ha «aceto» (3146 «alimenti chimico Acidità (acido acetico)», matrice più
  frequente «aceto bianco», titolo confermato): resta nella famiglia «Alimenti», nessun cambio.
- **Migrazione `TitoliRiproposti`**: tabella `controlli.TitoliPerCliente`, colonna nuova `TitoloConfermatoPrecedente`
  nvarchar(100) vuota; nessun indice, nessun dato modificato. Applicata su LaboratorioAI_Test; in produzione alla pubblicazione.
- Test: 894 (nuovo `MatriceCambiataERiproposteTest`).
- File: Core/Entita/TitoliCliente.cs, Core/TitoliCliente/RegoleTitoliCliente.cs, Dati/LaboratorioAI/Configurazioni/
  ConfigurazioniTitoliCliente.cs, Dati/LaboratorioAI/FonteLaboratoriPerCliente.cs, Dati/Migrations/*_TitoliRiproposti.cs,
  Web/Servizi/ServizioTitoliCliente.cs, Web/Controllers/TitoliClienteController.cs, Web/Views/TitoliCliente/Index.cshtml,
  Web/Views/Guide/_TitoliCliente.cshtml, Web/wwwroot/js/moduli/titoli-cliente.js, tests/RegoleTitoliClienteTest.cs.

## 16/12/2026 – Commerciale → «Clienti per servizio» (prima fase)
Richiesta di Selene, decisioni di Mirko del 16/12/2026 (`docs/definizioni/definizione-clienti-per-servizio.md`; analisi con i
conteggi in `analisi-clienti-per-servizio.md`).
- **Pagina nuova** `/ClientiPerServizio` (menu Commerciale), permesso nuovo **`clienti.perservizio`**, non assegnato a nessun
  ruolo (lo assegna Mirko). Schede: Elenco · Macrosettori dei clienti · Abbinamenti ai servizi · Macrosettori e settori. Guida.
- **Elenco**: clienti ArcLab attivi con almeno una sede attiva e almeno un servizio nel periodo (12, 24, 36 o 48 mesi,
  predefinito 24), una riga per cliente e servizio: Legionella (solo consulenza), Formazione, Sicurezza, HACCP, Privacy, Ambiente.
  Laboratorio sempre escluso (commesse tipo 3, voci di laboratorio). **Chi esegue** = commessa AZW delle righe di fattura del
  periodo (se manca, quella della contabilità analitica dello stesso documento); per la formazione «Ufficio formazione».
  **Responsabile** = zona AZW. Commessa ArcLab attiva solo se ha la data, non è chiusa né scaduta, cliente e sede attivi e c'è
  attività nel periodo (prestazione, data della commessa o fattura AZW dello stesso servizio). Incongruenze segnalate.
  Filtri: cliente, servizi, chi esegue, responsabile, macrosettore/settore (anche aggiuntivi), provincia, comune, solo con email.
- **Scarica Excel** dell'elenco filtrato, colonna «Email da usare» (cliente, sedi, AZW; senza doppioni e senza PEC). Nessuna email
  inviata; circolari e consenso privacy rimandati a una fase successiva.
- **Copertura dei dati** mostrata nella pagina: fatture AZW dal 10/01/2019 (i 48 mesi sono coperti); prestazioni di consulenza
  in ArcLab registrate con regolarità solo da marzo 2023: con 48 mesi compare l'avviso.
- **Macrosettori** (13, modificabili dalla pagina, a due livelli con i pacchetti di consulenza; «Base» non è un settore): uno
  principale per cliente più eventuali aggiuntivi. Proposta con le regole (parole nel nome del cliente e delle sedi, pacchetto
  dell'ultimo preventivo), poi AI a lotti per i rimasti con **costo stimato prima dell'invio**; sempre conferma umana. All'AI vanno
  solo ragione sociale, nomi e città delle sedi, servizi, incarichi e pacchetto: mai contatti, email o importi. Controllo degli
  invii ogni minuto (`ServizioLottiMacrosettori`). Audit di ogni proposta, conferma, modifica e disattivazione.
- **Abbinamenti ai servizi** modificabili dalla pagina (tipo incarico, voce AZW con eventuale parola nella descrizione, centro AZW,
  parola); valori iniziali come da definizione §1.1, inseriti al primo accesso alla pagina. Manuale piscine in Legionella.
- **Import notturno**: nello stesso import AZW si leggono da ArcLab (solo SELECT) sedi (con cliente attivo, email, «non in uso»),
  contatti e commesse di consulenza/formazione con data e ultima prestazione. Se una lettura fallisce o dà meno dell'80% delle
  righe della notte prima, quella tabella **non si svuota** (restano i dati precedenti), l'errore va nel log e nell'esito
  dell'importazione e la pagina lo mostra.
- Prova su LaboratorioAI_Test (import di sviluppo, nessun invio all'AI): 24 mesi 1.804 clienti (Legionella 878, Formazione 925,
  Sicurezza 825, HACCP 818, Privacy 82, Ambiente 8), 1.788 con email; regole: 1.214 proposte di macrosettore, 898 clienti
  rimasti, stima AI circa $0,97.
- **Migrazione `ClientiPerServizio`** (schema `clienti`): `InsediamentiArcLab` + colonne Cap, Provincia, EmailSede, NonInUso,
  ClienteAttivo, EmailCliente; tabelle nuove `ContattiArcLab`, `CommesseServizioArcLab` (con DataLettura, per «dati aggiornati al»),
  `AbbinamentiMacrocategoria`, `Macrosettori`, `Settori`, `MacrosettoriClienti` (un solo macrosettore attivo uguale e un solo
  principale attivo per cliente: indici filtrati), `InviiMacrosettoriAi`. Nessuna tabella o colonna tolta. Applicata su
  LaboratorioAI_Test; in produzione alla pubblicazione.
- Test: 956 (nuovi `RegoleMacrocategoriaTest`, `MotoreClientiPerServizioTest`, `ControlloCopieArcLabTest`, `ProposteMacrosettoreTest`).
- File: Core/Entita/ClientiPerServizio.cs, Core/Entita/ClientiDaSeguire.cs, Core/ClientiPerServizio/*.cs, Core/Costanti/Permessi.cs,
  Dati/LaboratorioAI/Configurazioni/ConfigurazioniClientiPerServizio.cs, ConfigurazioniClientiDaSeguire.cs, ContestoLaboratorioAI.cs,
  DatiIniziali/DatiIniziali.cs, Dati/Provvigioni/ImportatoreAzw.cs, Dati/Migrations/*_ClientiPerServizio.cs,
  Documenti/EsportatoreClientiPerServizio.cs, Web/Servizi/ServizioClientiPerServizio.cs, Web/Servizi/ServizioMacrosettoriClienti.cs,
  Web/Controllers/ClientiPerServizioController.cs, Web/Views/ClientiPerServizio/Index.cshtml, Web/Views/Guide/_ClientiPerServizio.cshtml,
  Web/wwwroot/js/moduli/clienti-per-servizio.js, Web/Navigazione/MenuApplicazione.cs, Web/Navigazione/Guide.cs, Web/Program.cs,
  tests/ClientiPerServizioTest.cs.

## 16/12/2026 – Ricerche → «Codice cliente portale»
Quando un cliente telefona e chiede il codice per entrare nel portale.
- **Pagina nuova** `/CodicePortale` (menu Ricerche), permesso nuovo **`clienti.codiceportale`**, non assegnato a nessun ruolo
  (lo assegna Mirko). Guida «Codice cliente portale». Nessuna migrazione.
- **Ricerca** con un solo campo e suggerimenti dopo 3 caratteri (massimo 20, prima i clienti attivi, poi chi ha le parole
  all'inizio della ragione sociale): ragione sociale, nomi e indirizzi delle sedi, comune, P.IVA, codice fiscale, codice cliente.
  Più parole in qualunque ordine, anche a metà («rag pesar» → RAGANELLI S.R.L., Pesaro); maiuscole, accenti, punteggiatura e
  forme societarie (srl, s.r.l., snc, sas, spa, di, &, c. …) non contano. Clienti e sedi letti da ArcLab (solo SELECT) ogni 10 minuti.
  I suggerimenti non mostrano il codice.
- **Scheda**: codice cliente, ragione sociale, P.IVA, codice fiscale, attivo/non attivo, sedi attive; stato del portale (abilitato;
  credenziali originali o password cambiata dal cliente il …; mai la password). Segnala chi non può entrare (senza codice o P.IVA)
  e i clienti non attivi che il portale lascia comunque entrare. Avviso: verificare chi chiama, preferire l'invio all'email.
- **Invia il codice all'email del cliente**: email del cliente in ArcLab (senza PEC), mostrata in parte (m***@dominio.it); testo
  breve con codice cliente, indirizzo del portale e come entrare, senza password né P.IVA. Fuori produzione passa dalla deviazione di prova.
- **Ripristina credenziali originali** (solo se il cliente ha una password personale): stessa funzione del portale, ora in
  `RipristinoCredenzialiPortale` (Dati) e usata da entrambi; l'evento va anche in `portale.EventiPasswordClienti` («da <nome> (LaboratorioAI)»).
- **Audit** (`clienti.codiceportale.visualizzato` / `.invio` / `.ripristino`): ogni apertura della scheda (= codice visto), ogni
  invio (con gli indirizzi mascherati) e ogni ripristino, con chi e quando.
- Prova in sviluppo: ricerca sui dati della copia locale di ArcLab, scheda, invio deviato all'indirizzo di prova, ripristino
  senza password personale («niente da ripristinare»), righe di audit su LaboratorioAI_Test. Il ripristino effettivo non è stato
  provato dal vivo (in LaboratorioAI_Test nessun cliente ha una password personale): la logica è quella del portale, spostata.
- Test: 981 (nuovi `RicercaClientiPortaleTest`: parole parziali, ordine diverso, forme societarie, accenti, P.IVA/CF/codice, ordinamento, email mascherata).
- File: Core/ClientiPortale/RicercaClientiPortale.cs, Core/Repository/IRepositoryClientiPortale.cs, Core/Costanti/Permessi.cs,
  Dati/ArcLab/Repository/RepositoryClientiPortale.cs, Dati/LaboratorioAI/RipristinoCredenzialiPortale.cs, DatiIniziali/DatiIniziali.cs,
  Portale/Servizi/ServizioPasswordPortale.cs, Web/Servizi/ServizioCodicePortale.cs, Web/Controllers/CodicePortaleController.cs,
  Web/Views/CodicePortale/Index.cshtml, Web/Views/Guide/_CodicePortale.cshtml, Web/wwwroot/js/moduli/codice-portale.js,
  Web/Navigazione/MenuApplicazione.cs, Web/Navigazione/Guide.cs, Web/Program.cs, tests/RicercaClientiPortaleTest.cs.

## 16/12/2026 – «Codice cliente portale»: portale clienti Palomar
Il portale dei clienti è quello Palomar, non il portale di LaboratorioAI.
- **Email**: indirizzo del portale `https://marea.palomar.srl/portale` e Rispondi-a `refertazione@mare-a.com` in `appsettings.json`
  (sezione `CodicePortale`: `UrlPortale`, `RispondiA`), non nel codice; se mancano l'invio si ferma con un messaggio. Riga della
  password sempre uguale: «Password: la partita IVA della vostra azienda. Se l'avete cambiata e non la ricordate, chiedete il
  ripristino a refertazione@mare-a.com.». Tolta la frase col telefono; resta «Se non avete chiesto voi questo messaggio, potete ignorarlo.».
  Testo in `Core/ClientiPortale/EmailCodicePortale.cs`.
- **Pagina**: tolti lo stato «password personale / credenziali originali» e il pulsante «Ripristina credenziali originali» (riguardano
  il portale di LaboratorioAI). Al loro posto: «Il ripristino della password del portale Palomar si fa su richiesta del cliente a
  refertazione@mare-a.com.». Restano gli avvisi se in ArcLab mancano codice cliente o partita IVA. Tolta l'API `ripristina`.
- Il ripristino nel portale di LaboratorioAI resta com'è, nella parte operatore del portale (usa `RipristinoCredenzialiPortale`, invariato).
- Guida, permesso e menu aggiornati (il permesso `clienti.codiceportale` ora copre: vedere il codice e inviarlo).
- Prova: email di prova inviata in sviluppo (deviata all'indirizzo di prova) per RAGANELLI S.R.L. Test: 982 (nuovo `TestoEmailPalomar`).
- File: Web/appsettings.json, Core/ClientiPortale/EmailCodicePortale.cs, Web/Servizi/ServizioCodicePortale.cs,
  Web/Controllers/CodicePortaleController.cs, Web/wwwroot/js/moduli/codice-portale.js, Web/Views/Guide/_CodicePortale.cshtml,
  Core/Costanti/Permessi.cs, DatiIniziali/DatiIniziali.cs, Web/Navigazione/MenuApplicazione.cs, Web/Navigazione/Guide.cs,
  tests/RicercaClientiPortaleTest.cs.

## 16/12/2026 – Clienti per servizio: filtro «Cliente» con il motore di «Codice cliente portale»
- Il filtro «Cliente» cerca in ragione sociale, codice cliente, P.IVA, nomi e indirizzi delle sedi, comune, provincia e CAP, con
  parole parziali in qualunque ordine; maiuscole, accenti, punteggiatura e forme societarie non contano (stesso motore di
  «Codice cliente portale»).
- **Suggerimenti** mentre si scrive (dopo 3 caratteri, massimo 20, tra i clienti dell'elenco del periodo): scegliendone uno si vede
  solo quel cliente. Se non si sceglie e si preme «Cerca», il filtro vale come testo: tutti i clienti con quelle parole
  (prova su LaboratorioAI_Test, 24 mesi: «hotel» → 530 clienti, 135 dei quali hanno «hotel» solo nel nome di una sede).
  Vale anche per lo Scarica Excel. API nuova `api/clienti-servizio/clienti`, parametro nuovo `idCliente` per elenco ed Excel.
- Ricerca (anche nella pagina «Codice cliente portale»): le sigle si uniscono solo con i punti attaccati («s.n.c.» → snc) e le lettere
  singole non contano più («Rossi & C. s.n.c.» → «rossi»); prima «& C. s.n.c.» diventava «csnc» e non trovava nulla. I numeri di una cifra contano.
- Test: 990 (nuovi `RicercaClientiServizioTest`, casi in più in `RicercaClientiPortaleTest`).
- File: Core/ClientiPortale/RicercaClientiPortale.cs, Core/ClientiPerServizio/RicercaClientiServizio.cs (nuovo),
  Web/Servizi/ServizioClientiPerServizio.cs, Web/Controllers/ClientiPerServizioController.cs, Web/Views/ClientiPerServizio/Index.cshtml,
  Web/wwwroot/js/moduli/clienti-per-servizio.js, Web/Views/Guide/_ClientiPerServizio.cshtml (guida), tests/RicercaClientiServizioTest.cs,
  tests/RicercaClientiPortaleTest.cs.

## 17/12/2026 – Import AZW: il pulsante «⟳ AZW» continua in background; istruzioni per l'import notturno in produzione
Causa del problema del 17/12 (pagina Clienti per servizio con «ArcLab mai», fatture ferme al 16/12 16:49): in produzione l'import
notturno era spento (`Provvigioni:ImportazioneNotturna`, così dal 03/10 secondo i log) e IIS spegne l'app quando nessuno la usa;
gli import col pulsante si annullavano se si cambiava pagina (16/12 alle 16:44 e alle 21:39). Con la versione del 16/12 sera
nessun import era mai arrivato in fondo, quindi le copie ArcLab nuove erano vuote.
- **Pulsante «⟳ AZW»**: l'importazione gira in background sul server (`ImportazioneAzwInBackground`, singleton) e continua anche
  se si cambia pagina o si chiude il browser; si ferma solo se si ferma l'applicazione. Una sola alla volta (anche con l'import
  notturno e le pagine personali): un secondo clic riceve «C'è già un aggiornamento in corso». Il pulsante mostra «⟳ AZW…» finché
  dura, su qualunque pagina; l'esito compare in un avviso anche se nel frattempo si è cambiata pagina. Resta la regola dei 15 minuti.
- Esito nel log («Importazione AZW dal pulsante finita in N s (avviata da …)»), in `provv.ImportazioniAzw` e nell'audit
  (`azw.aggiorna` all'avvio con l'utente, `azw.aggiorna.esito` alla fine). `api/azw/aggiorna` ora risponde subito;
  `api/azw/stato` dice anche se c'è un import in corso e l'esito dell'ultimo.
- Import notturno: nel log anche «avviata» e la durata.
- **Istruzioni** `docs/istruzioni-import-notturno-produzione.md` e script `scripts/Imposta-ImportazioneNotturna.ps1` (cambia solo
  `Provvigioni:ImportazioneNotturna` in `appsettings.Production.json` senza mostrarne il resto, con copia di sicurezza e controllo);
  IIS: pool AlwaysRunning, timeout di inattività 0, riciclo a orario fisso, precarica sul sito. Import notturno alle 03:30 (predefinita),
  circa 1–2 minuti.
- Prova in sviluppo: richiesta chiusa dopo 2 s, import finito da solo in 67 s; secondo clic respinto; audit e copie ArcLab aggiornati.
  Script del pulsante eseguito senza errori in Edge senza finestra; script PowerShell provato su file finti (chiave presente,
  assente, sezione assente, file rotto, BOM).
- Test: 996 (nuovi `StatoImportazioneAzwTest`: quando si parte, una sola alla volta anche in parallelo). Nessuna migrazione.
- File: Core/Provvigioni/StatoImportazioneAzw.cs (nuovo), Dati/Provvigioni/ImportatoreAzw.cs, Web/Servizi/ImportazioneAzwInBackground.cs
  (nuovo), Web/Servizi/ImportazioneNotturnaAzw.cs, Web/Controllers/AzwController.cs, Web/wwwroot/js/aggiorna-azw.js, Web/Program.cs,
  scripts/Imposta-ImportazioneNotturna.ps1 (nuovo), docs/istruzioni-import-notturno-produzione.md (nuovo), tests/StatoImportazioneAzwTest.cs.

## 17/12/2026 – Produzione: impostazioni di «Codice cliente portale» (script)
In produzione la pagina diceva «Manca l'impostazione CodicePortale:UrlPortale o CodicePortale:RispondiA»: gli script di
pubblicazione non copiano gli `appsettings*.json` (l'`appsettings.json` sul server è del 15/09/2026).
- Script `scripts/Imposta-CodicePortale.ps1`: aggiunge o aggiorna **solo** la sezione `CodicePortale` (UrlPortale
  `https://marea.palomar.srl/portale`, RispondiA `refertazione@mare-a.com`) in `appsettings.Production.json` di produzione, senza
  mostrare il resto del file; copia di sicurezza prima, controllo del JSON e dei valori dopo (altrimenti rimette la copia);
  `-SoloControlla` mostra solo i due valori. Non serve riciclare il pool: l'app rilegge il file da sola e la pagina legge le
  impostazioni a ogni invio.
- Controllo delle altre impostazioni recenti (solo i nomi delle chiavi, confronto tra progetto e `appsettings.json` sul server;
  `appsettings.Production.json` non letto): Titoli per il cliente e Clienti per servizio non hanno impostazioni proprie;
  `EmailSviluppo` serve solo fuori dalla produzione; `Posta` è di Tracciato; nel Portale mancano `Portale:VerificaBrowserNuovi` e
  `Portale:RecuperoPasswordEmail`, che valgono già false come deciso il 09/12/2026. Nient'altro da aggiungere.
- Provato su file finti (sezione assente, valori vecchi, già a posto, file rotto, BOM).

## 17/12/2026 – Import notturno affidabile senza modifiche a IIS
Decisione di Mirko: niente modifiche a IIS (che spegne l'app quando nessuno la usa); l'affidabilità la dà il codice.
- **Ora predefinita 03:05** (prima 03:30): l'app è sveglia per l'agente ACCREDIA delle 03:00 (IIS la spegne verso le 03:20).
  Impostazione `Provvigioni:OraImportazione` («HH:mm»), ora anche nello script.
- **Attesa del file AZW**: `Copia.bat` sul PC di Mirko (operazione pianificata «AZW - Aggiornamento DB Access + Power BI _ 1») parte
  alle 03:00 e a dicembre è finito tra le 03:01:46 e le 03:05:21; prima di leggere AZW l'import aspetta che il file sia fermo da
  1 minuto (al massimo 8 minuti).
- **Recupero all'avvio**: 30 secondi dopo l'avvio dell'app (con IIS, alla prima richiesta), se dopo le 03:05 di oggi non c'è nessuna
  importazione riuscita (notturna, pulsante o recupero), la lancia in background una volta, scrivendolo nel log.
- L'import notturno e il recupero usano lo stesso meccanismo del pulsante «⟳ AZW» (`ImportazioneAzwInBackground`): una sola
  importazione alla volta, esito nel log («Importazione AZW finita in N s (import notturno | recupero all'avvio | nome utente)») e
  nell'audit. Messaggi del log unificati.
- Script `scripts/Imposta-ImportazioneNotturna.ps1`: nuovo parametro `-Ora 03:05`; mostra e cambia solo `ImportazioneNotturna` e
  `OraImportazione` (copia di sicurezza, controllo, ripristino). Istruzioni aggiornate in `docs/istruzioni-import-notturno-produzione.md`.
- Prova in sviluppo (import acceso solo per la prova con variabili d'ambiente): recupero all'avvio partito e finito in 72 s; al
  riavvio successivo «non necessario»; import all'ora fissata partito e finito in 67 s. Script provato su file finti.
- Test: 1008 (nuovi `RegoleImportazioneNotturnaTest`). Nessuna migrazione.
- File: Core/Provvigioni/RegoleImportazioneNotturna.cs (nuovo), Web/Servizi/ImportazioneNotturnaAzw.cs, Web/Servizi/ImportazioneAzwInBackground.cs,
  scripts/Imposta-ImportazioneNotturna.ps1, docs/istruzioni-import-notturno-produzione.md, tests/RegoleImportazioneNotturnaTest.cs.

## 17/12/2026 – Codice fiscale per associazioni e A.S.D. senza P.IVA
Osservazione di Selene: associazioni e A.S.D. non hanno la P.IVA (in ArcLab «99999999999») e hanno solo il codice fiscale.
In ArcLab `Clienti.CodFisc` è quasi sempre vuoto (82 clienti attivi su 3.571), mentre l'anagrafica AZW (copia notturna
`provv.AzwClienti`) lo ha per quasi tutti: il C.F. si prende da ArcLab e, se manca, da AZW (stesso codice cliente).
- **Clienti per servizio**: colonna «C.F.» accanto alla P.IVA nell'Excel; nella pagina il C.F. compare accanto alla P.IVA (e nei
  suggerimenti) quando è diverso dalla P.IVA. La P.IVA resta quella di ArcLab, anche «99999999999». Il campo «Cliente» trova anche
  il codice fiscale.
- **Codice cliente portale**: P.IVA segnaposto = vuota, tutte 9, tutte 0 o non di 11 cifre (anche le estere, SM…/DE…). Per questi
  clienti la scheda mostra il C.F., «(assente)» accanto alla P.IVA, «Password iniziale: da verificare con refertazione» e l'avviso
  «P.IVA assente: verifica con refertazione quale password usa sul portale». **Invio automatico sospeso**: pulsante spento con la
  spiegazione, e il server rifiuta l'invio anche se chiamato direttamente. Il testo dell'email per loro lo decide Mirko.
- Guide «Codice cliente portale» e «Clienti per servizio» aggiornate.
- Conteggio in sola lettura (17/12/2026): 232 clienti attivi su 3.571 con P.IVA segnaposto (207 «99999999999», 24 non di 11 cifre
  di cui 21 estere o con lettere, 1 vuota; nessuna tutta zeri); 167 hanno un codice fiscale (2 anche in ArcLab, gli altri solo in AZW).
- Test: 1022 (nuovi `PartitaIvaSegnapostoTest`, ricerca per C.F. in `RicercaClientiServizioTest`). Nessuna migrazione.
- File: Core/ClientiPortale/PartitaIvaSegnaposto.cs (nuovo), Core/ClientiPerServizio/MotoreClientiPerServizio.cs e
  RicercaClientiServizio.cs, Documenti/EsportatoreClientiPerServizio.cs, Web/Servizi/ServizioClientiPerServizio.cs e
  ServizioCodicePortale.cs, Web/Controllers/ClientiPerServizioController.cs, Web/Views/ClientiPerServizio/Index.cshtml,
  wwwroot/js/moduli/clienti-per-servizio.js e codice-portale.js, guide.

## 17/12/2026 – Codice cliente portale: password = valore del campo P.IVA
Risposta di refertazione: sul portale Palomar la password iniziale è esattamente il valore del campo P.IVA di ArcLab, anche
«99999999999» o le P.IVA estere («SM…»). Sostituisce la sospensione dell'invio decisa poco prima.
- **Invio riattivato** per tutti i clienti con un valore nel campo P.IVA; resta spento (con avviso e spiegazione) solo se il campo
  è vuoto.
- **Riga della password nell'email**: P.IVA normale (11 cifre, non segnaposto) → invariata («Password: la partita IVA della vostra
  azienda. Se l'avete cambiata…»); tutti gli altri casi (tutte 9, tutte 0, estere, con lettere, non di 11 cifre) →
  «Password: <valore esatto del campo P.IVA>. Se l'avete cambiata…», stessa frase sul ripristino.
- **Scheda**: per gli stessi casi «Password iniziale: <valore>» al posto dell'avviso; il codice fiscale resta visibile.
- Guida «Codice cliente portale» aggiornata.
- Test: 1037 (`PartitaIvaSegnapostoTest`: password da mostrare, invio spento solo se vuota, testo dell'email nei due casi).
  Nessuna migrazione.
- File: Core/ClientiPortale/PartitaIvaSegnaposto.cs ed EmailCodicePortale.cs, Web/Servizi/ServizioCodicePortale.cs,
  wwwroot/js/moduli/codice-portale.js, Views/Guide/_CodicePortale.cshtml, tests/PartitaIvaSegnapostoTest.cs.

## 18/12/2026 – Tarature: ricerca del cliente come in «Codice cliente portale» e collegamento delle tarature vecchie
Segnalazione dei colleghi: in Taratura termometri non si trovano tutti i clienti. Analisi (sola lettura):
- l'elenco era una datalist con tutti i clienti ArcLab che hanno almeno una sede (anche i non attivi); il browser cerca solo
  testo attaccato nella ragione sociale: niente nomi di sede/struttura (175 clienti attivi con una sede «Hotel…» che non è nel
  nome), niente parole in altro ordine, «srl» ≠ «S.R.L.»;
- difetto: 2.597 ragioni sociali ArcLab finiscono con spazi; scegliendo uno di questi clienti il programma non lo riconosceva
  più (confronto del testo): sedi vuote e taratura salvata senza collegamento al cliente (38 tarature su 40 in produzione).
Cosa cambia (termometri, incubatori, mappatura, bilance; casella comune `committente-taratura.js`):
- **Casella «Cliente» con il motore di «Codice cliente portale»**: suggerimenti dopo 3 caratteri (massimo 20, prima gli
  attivi, i non attivi con «(non attivo)»), parole parziali in qualunque ordine su ragione sociale, nomi e indirizzi delle sedi,
  comune, P.IVA, codice fiscale, codice cliente; senza maiuscole, accenti, punteggiatura e forme societarie. Ci sono anche i
  clienti senza sedi (insediamento vuoto). Sotto il cliente compaiono le sedi trovate dalla ricerca (es. «pioppa» → «HOTEL LA
  PIOPPA»): scegliendone una si imposta anche l'insediamento. L'elenco «Insediamento» resta come prima.
- Il cliente si riconosce dalla scelta (id), non più dal testo; il nome salvato è senza spazi in coda. Un nome scritto a mano
  resta possibile, con la scritta «non collegato ad ArcLab».
- Ricerca (anche per «Codice cliente portale» e «Clienti per servizio»): a parità, prima il nome più corto
  («riccione srl» → «RICCIONE S.R.L.»).
- **Collegamento una tantum** (autorizzato da Mirko) `CollegamentoClientiTarature`: 60 s dopo il primo avvio collega al cliente
  ArcLab le tarature attive salvate solo col nome, **solo se il nome senza spazi corrisponde a un solo cliente ArcLab**. Scrive
  solo `IdClienteArcLab` e, se univoca (una sola sede in uso, o una sola sede in tutto) e non già indicata,
  `IdInsediamentoArcLab`; risultati, date, firme e nomi stampati nei rapporti non cambiano. Ogni collegamento nell'audit
  («tarature.collega-cliente», prima/dopo); riepilogo nel log (avviso «Collegamento tarature al cliente ArcLab») e nell'audit
  («tarature.collega-clienti.riepilogo», che fa da segno «già fatto»). Se ArcLab non risponde riprova all'avvio successivo.
  Simulazione in sola lettura sui dati di produzione: 38 su 38 collegabili (17 anche con la sede, 21 solo il cliente).
  Provato su LaboratorioAI_Test: 4 su 4 collegate, audit corretto; al riavvio non si ripete.
- Codice: `IndiceClientiArcLab` (indice clienti ArcLab condiviso, prima dentro ServizioCodicePortale), `ServizioClientiTarature`,
  endpoint `api/{taratura|incubatori|mappatura|bilance}/clienti/cerca` (al posto di `.../clienti`).
- Guide Taratura, Incubatori, Mappatura, Bilance aggiornate. Test: 1046 (nuovi `ClientiTaratureTest`). Nessuna migrazione.
- File: Core/Tarature/ClientiTarature.cs (nuovo), Core/ClientiPortale/RicercaClientiPortale.cs, Web/Servizi/IndiceClientiArcLab.cs,
  ServizioClientiTarature.cs, CollegamentoClientiTarature.cs (nuovi), ServizioCodicePortale.cs, Program.cs, controller Taratura,
  Incubatori, Mappatura, Bilance, viste Index dei quattro moduli, wwwroot/js/moduli/committente-taratura.js, guide.

## 18/12/2026 – Nomi di clienti e sedi ArcLab senza spazi in coda; Ricette con la casella nuova
Da fare PRIMA della pubblicazione della casella nuova delle tarature (stessa pubblicazione).
- **Spazi tolti alla lettura da ArcLab** (`RepositoryAnagrafiche`): ragione sociale in `ClientiAsync` e `ClientiDistintiAsync`,
  nome della sede in `InsediamentiAsync`; e nome della sede in `RepositoryAccettazione.InsediamentiPerClienteAsync`.
  399 nomi di sede ArcLab finiscono con spazi: l'etichetta era «NOME␣␣␣ - CITTÀ» e così finiva nei rapporti (tarature,
  accettazione). Vale per tutti i moduli che usano questi elenchi (tarature, ricette, scadenziario, accettazione, ordini di
  accettazione, preventivi, consulenze…). Le altre letture delle sedi tolgono già gli spazi o non compongono il nome.
- **Ricette (Nutrizionale)**: committente con la stessa casella dei moduli di taratura (suggerimenti dopo 3 caratteri, motore
  di «Codice cliente portale»; cliente riconosciuto dalla scelta, «non collegato ad ArcLab» se scritto a mano). Endpoint
  `api/ricette/clienti/cerca` al posto di `api/ricette/clienti`. `committente-taratura.js` accetta l'id della casella e può
  non cercare gli strumenti.
- **Ricette vecchie senza collegamento** (simulazione in sola lettura, 18/12/2026): 8 su 13 con committente; 7 collegabili
  (un solo cliente ArcLab con quel nome, che in ArcLab finisce con spazi), 1 scritta a mano diversa da ArcLab (da sistemare a
  mano). Poi Mirko ha deciso: collegarle (voce sotto).
- Guida Ricette aggiornata. Nessuna migrazione.
- File: Dati/ArcLab/Repository/RepositoryAnagrafiche.cs e RepositoryAccettazione.cs, Web/Controllers/RicetteController.cs,
  Views/Ricette/Index.cshtml, wwwroot/js/moduli/ricette.js e committente-taratura.js, Views/Guide/_Ricette.cshtml.

### Punto aperto – Preventivi e Accettazione riconoscono il cliente dal nome
`preventivi.js` (mappa nome → cliente) e `accettazione.js` (`trovaId`) trovano l'id del cliente ArcLab confrontando il nome
(già senza spazi, quindi oggi funzionano). Con due clienti con lo stesso nome possono prendere quello sbagliato. Da fare più
avanti: passare all'id (es. con la stessa casella dei suggerimenti). Deciso da Mirko il 18/12/2026.

## 18/12/2026 – Ricette vecchie: collegamento una tantum al cliente ArcLab
Autorizzato da Mirko: le 7 ricette collegabili si collegano una sola volta alla pubblicazione, con le stesse regole delle tarature.
- `CollegamentoClientiTarature` fa anche le Ricette (Nutrizionale), 60 s dopo l'avvio: ricette attive con committente e senza
  `IdClienteArcLab`; si collega solo se il nome senza spazi corrisponde a UN solo cliente ArcLab. Si scrive solo
  `IdClienteArcLab` (le ricette non hanno la sede): denominazione, ingredienti, risultati e rapporti non cambiano.
- Ogni collegamento nell'audit («ricette.collega-cliente», prima/dopo); riepilogo nel log (avviso «Collegamento ricette al
  cliente ArcLab») e nell'audit («ricette.collega-clienti.riepilogo»), che fa da segno «già fatto», separato da quello delle
  tarature. Se ArcLab non risponde riprova all'avvio successivo.
- Atteso in produzione: 7 collegate; «LA COTTA FOOD SRL» (ricetta n. 13) resta nel log come «NON collegata … da sistemare a
  mano»: la sistema Mirko (in ArcLab il cliente è «LACOTTA FOOD SRLS»).
- Provato su LaboratorioAI_Test: 6 su 6 collegate, audit corretto, tarature non ripetute.
- File: Web/Servizi/CollegamentoClientiTarature.cs. Nessuna migrazione.

## 18/12/2026 – Casella «Cliente»: tre ritocchi grafici
Tarature (termometri, incubatori, mappatura, bilance), Ricette, Codice cliente portale, Clienti per servizio.
- **Un solo «×»** per svuotare il campo: si nasconde quello nativo del browser nei campi di ricerca che hanno già il nostro
  (vale per tutte le caselle di ricerca del programma, che avevano lo stesso doppione).
- **Scritta rossa «non collegato ad ArcLab»** solo quando si esce dal campo senza aver scelto un suggerimento (o aprendo un
  dato salvato scritto a mano), non più mentre si scrive.
- **Suggerimenti**: ragione sociale in grassetto, codice e comuni in grigio e testo normale (prima prendevano il maiuscolo
  grassetto dell'etichetta). Il riquadro si apre subito sotto il campo.
- Provato con una pagina di prova nel browser (Edge): un «×», nessuna nota mentre si scrive, nota all'uscita, stile corretto.
- File: wwwroot/css/sito.css, wwwroot/js/moduli/committente-taratura.js, Views/ClientiPerServizio/Index.cshtml.
  Nessuna migrazione.

## 19/12/2026 – Invio campioni ai laboratori esterni: arretrati non ancora inviati
Segnalazione del laboratorio: i campioni di shelf-life «non compaiono tra quelli da inviare».
- **Analisi (sola lettura su ArcLab)**: in ArcLab la singola prova non ha una data di analisi prevista (`prove.DataInizioProva`
  è vuota per tutte le 398 prove esterne in attesa); la data di analisi è del campione = ricezione del lotto + «ritardo
  analisi» del campione, e lo shelf-life ha un campione per ogni tempo (T30, T60…). La pagina filtrava già così (es. EPTA NORD
  il 22/12/26 trova i T60 9535/03, 9536/03, 9537/03). Il periodo predefinito però è ieri–oggi: i campioni con data di analisi
  passata e non ancora spediti non si vedevano (65 in produzione).
- **Nuovo** (approvato da Mirko): casella «anche gli arretrati non ancora inviati», attiva all'apertura. Con la casella, la
  ricerca aggiunge i campioni con data di analisi prima del periodo (fino a 90 giorni prima), prove del laboratorio in attesa
  e nessun invio riuscito registrato qui allo stesso laboratorio; in tabella hanno l'etichetta rossa «arretrato». Excel e invio
  seguono la stessa scelta.
- **In cima alla pagina** il numero degli arretrati del laboratorio scelto («Arretrati non ancora inviati: N campioni»),
  aggiornato cambiando laboratorio o data «dal» e dopo ogni ricerca o invio.
- La scelta del tipo di data (analisi / ricezione / prelievo) per ora no (deciso da Mirko).
- Attenzione: il registro degli invii di questa pagina in produzione ha solo 2 invii (Centro Ricerche Marine): i campioni
  spediti per altra strada e in attesa di risultato contano come arretrati finché non arriva l'esito.
- Test: `ArretratiInvioTest` (4). Provato in sviluppo: Centro Ricerche Marine 1 arretrato, EPTA NORD 44 (dati di copia locale).
- File: Core/LaboratoriEsterni/ArretratiInvio.cs (nuovo), Web/Controllers/InviiLaboratoriEsterniController.cs,
  Views/InviiLaboratoriEsterni/Index.cshtml, wwwroot/js/moduli/invii-lab-esterni.js, Views/Guide/_InviiLaboratoriEsterni.cshtml,
  tests/LaboratorioAI.Core.Tests/ArretratiInvioTest.cs. Nessuna migrazione.

## 19/12/2026 – Invio campioni ai laboratori esterni: «Segna come già inviato» e annullamento
Per gli arretrati spediti per altra strada (approvato da Mirko, con l'annullamento).
- **Segna come già inviato**: pulsante sulle righe «arretrato» e sopra la tabella (righe arretrate spuntate). Chiede la data
  di invio (non futura, non prima della ricezione); non parte nessuna e-mail. Si registra un invio «per altra strada» con le
  prove arretrate dei campioni: chi l'ha segnato e quando; i campioni escono dagli arretrati. «Già inviato» mostra la data
  con «per altra strada».
- **Annulla segnatura**: nel «Registro degli invii», solo sulle righe «Segnato a mano», con motivo obbligatorio. Non si
  cancella nulla: la riga resta come «annullata» (chi, quando, motivo) e i campioni tornano tra gli arretrati. Gli invii con
  e-mail non si annullano.
- Audit: «labesterni.segna-inviato» e «labesterni.annulla-segnatura» (prima/dopo).
- **Migrazione `InviiSegnatiAMano`** (20261219162521_InviiSegnatiAMano), tabella `accettazione.InviiLaboratoriEsterni`, solo colonne nuove:
  `PerAltraStrada` bit (default 0), `DataRegistrazione` datetime2, `Annullato` bit (default 0), `DataAnnullamento` datetime2,
  `IdUtenteAnnullamento` int, `NomeUtenteAnnullamento` nvarchar(100), `MotivoAnnullamento` nvarchar(500). Gli invii
  esistenti restano invariati. Applicata su LaboratorioAI_Test; in produzione si applica da sola alla pubblicazione.
- Test: `ArretratiInvioTest` (+3: data di invio, regole di annullamento, ritorno tra gli arretrati). Provato in sviluppo su
  EPTA NORD: 44 arretrati → segnato 9537/01 → 43 → annullato → 44; data futura, invio con e-mail e doppio annullamento rifiutati.
- File: Core/Entita/InviiLaboratoriEsterni.cs, Core/LaboratoriEsterni/ArretratiInvio.cs,
  Dati/LaboratorioAI/Configurazioni/ConfigurazioniInviiLaboratoriEsterni.cs, Dati/Migrations/20261219162521_InviiSegnatiAMano.cs (+ Designer, snapshot),
  Web/Controllers/InviiLaboratoriEsterniController.cs, Views/InviiLaboratoriEsterni/Index.cshtml,
  wwwroot/js/moduli/invii-lab-esterni.js, Views/Guide/_InviiLaboratoriEsterni.cshtml, tests/.../ArretratiInvioTest.cs.

## 19/12/2026 – Clienti per servizio: Piscine, vista per cliente, consulente, servizio mancante
Richieste di Selene, approvate da Mirko.
- **Nomi**: «Chi esegue il lavoro» → **«Consulente»** (la commessa AZW delle fatture); «Responsabile» → **«Responsabile del
  cliente (zona AZW)»**. Filtri, colonne, Excel, guida e definizione.
- **Vista per cliente** (nuova, accanto all'elenco): una riga per cliente, una colonna per servizio con il consulente e la
  data più recente tra ultima fattura e ultima attività ArcLab, «—» se il servizio manca. Ordine per ragione sociale o
  «attività più recente prima». Excel della vista («…_PerCliente.xlsx»).
- **Servizio mancante** (filtro nuovo): es. servizio Sicurezza spuntato e «Servizio mancante: Privacy».
- **Filtro Consulente**: ora escono i clienti in cui il consulente segue almeno un servizio, con TUTTI i loro servizi (anche
  di altri consulenti); i suoi sono evidenziati in giallo. Prima si vedevano solo le righe del consulente.
- **Macrocategoria «Piscine»**, separata da Legionella: tipo incarico 117, voce MAP, AT/ATR/HAC con «piscin», parola «piscin».
  Valori iniziali aggiornati. In produzione gli abbinamenti si aggiornano **una sola volta alla pubblicazione**
  (`AggiornamentoAbbinamentiPiscine`, 60 s dopo l'avvio, approvato da Mirko): 5 righe cambiate (115-117 → 115-116;
  MAP → Piscine; AT e ATR «legionell;piscin» → «legionell»; parola «piscin» → Piscine) e 4 aggiunte (117, AT «piscin»,
  ATR «piscin», HAC «piscin» → Piscine). Si cambiano solo le righe ancora come nei valori iniziali; nessuna cancellazione;
  audit prima/dopo per ogni riga; riepilogo nel log («Abbinamenti «Clienti per servizio» per la macrocategoria Piscine») e
  nell'audit («clienti.perservizio.abbinamenti.piscine.riepilogo», segno «già fatto»).
- Provato su LaboratorioAI_Test (abbinamenti come in produzione): 5 cambiate, 4 aggiunte; in 24 mesi Legionella 878 → 870,
  Piscine 74 (come la stima in sola lettura sulla produzione: 8 passano del tutto, 66 in entrambe).
- Voci 626/RSP con «piscin» (DVR piscine): **nessuna riga** in 48 mesi, quindi nessuna regola.
- **Settori**: si aggiungevano già dalla scheda «Macrosettori e settori» (riga «nuovo settore»); «Officine meccaniche» e
  «Gommisti» vanno aggiunti lì. Attenzione: in produzione nessun cliente ha ancora un macrosettore confermato, quindi il
  filtro per settore non trova nessuno finché non si classificano i clienti.
- Corretto anche lo spazio mancante prima di `style` nella casella «Cliente» (ritocco del 18/12).
- Test: `ClientiPerServizioTest` aggiornato (117, MAP, AT/ATR/HAC «piscin» → Piscine), nuovi `AggiornamentoPiscineTest` (5) e
  `VistaPerClienteTest` (6). Nessuna migrazione (la macrocategoria è un testo).
- File: Core/Entita/ClientiPerServizio.cs, Core/ClientiPerServizio/RegoleMacrocategoria.cs, ValoriInizialiClientiPerServizio.cs,
  AggiornamentoPiscine.cs (nuovo), VistaPerCliente.cs (nuovo), Web/Servizi/ServizioClientiPerServizio.cs,
  AggiornamentoAbbinamentiPiscine.cs (nuovo), Web/Program.cs, Web/Controllers/ClientiPerServizioController.cs,
  Documenti/EsportatoreClientiPerServizio.cs, Views/ClientiPerServizio/Index.cshtml, wwwroot/js/moduli/clienti-per-servizio.js,
  Views/Guide/_ClientiPerServizio.cshtml, docs/definizioni/definizione-clienti-per-servizio.md, tests.

## 19/12/2026 – Clienti per servizio: date future delle commesse ArcLab
Richiesta di Mirko: alcune commesse ArcLab hanno la data nel futuro (es. marzo 2027) e finivano in cima all'ordine
«attività più recente prima».
- Nell'ordine «attività più recente prima» (vista per cliente) una data futura **conta come oggi**: i clienti con attività
  di oggi o con data futura stanno insieme in cima, poi per ragione sociale.
- La data si mostra lo stesso, con il segno **«⏳ data futura»** nella colonna «Ultima attività ArcLab» dell'elenco e nelle
  celle della vista per cliente; in Excel come testo «gg/mm/aaaa (data futura)».
- Test: `DateFutureClientiPerServizioTest` (2). Provato in sviluppo. Nessuna migrazione.
- File: Core/ClientiPerServizio/VistaPerCliente.cs, Web/Servizi/ServizioClientiPerServizio.cs,
  Web/Controllers/ClientiPerServizioController.cs, Documenti/EsportatoreClientiPerServizio.cs,
  wwwroot/js/moduli/clienti-per-servizio.js, tests/LaboratorioAI.Core.Tests/ClientiPerServizioPiscineTest.cs.

## 19/12/2026 – Clienti per servizio: pagina vuota (correzione)
- Dopo il segno «data futura» la pagina non riempiva i filtri e la tabella: nel JavaScript un apostrofo («nell'ordine»)
  chiudeva la stringa e il browser fermava tutto il file (SyntaxError). Sostituito con l'apostrofo tipografico.
- Riprovata in Edge: filtri pieni, filtro Consulente, vista «una riga per cliente», servizio mancante.
- File: wwwroot/js/moduli/clienti-per-servizio.js.

## 19/12/2026 – Clienti per servizio: nomi dei consulenti (scheda «Consulenti»)
Richiesta di Mirko: i nomi delle commesse AZW non erano uniformi («Bonci Laura» ma «Marco»).
- **Scheda «Consulenti»** nuova in Clienti per servizio: una riga per commessa AZW usata nelle fatture degli ultimi 48 mesi
  (25 oggi), con nome AZW, **nome da mostrare**, casella **«non è un consulente»**, numero di righe e clienti. Vuoto = nome AZW.
  Nessuna cancellazione (Disattiva = torna il nome AZW); ogni salvataggio nell'audit («clienti.perservizio.consulente.nuovo/modifica»).
- **Filtro Consulente** per nome da mostrare: commesse con lo stesso nome sono una sola voce (GIANLU e REMEDI = «Remedia Gianluca»).
  I «non consulenti» (LUDO, ZATT, ANDREA, BUSCAG, CHIARA, PRE) non sono nel filtro; se un servizio ha solo loro, la cella dice
  «nessun consulente». Stesso nome in colonne, vista per cliente ed Excel.
- **Ricerca documenti AZW**: «chi ha fatto il lavoro» usa lo stesso nome (es. «Sertori Marco (MARCO)»). AZW non si tocca.
- **Nomi iniziali** dati da Mirko (21 commesse + PRE come non consulente; GIOELE, LUIPEL, MARTI vuoti): inseriti **una sola
  volta alla pubblicazione** (`NomiConsulentiIniziali`, 60 s dopo l'avvio), solo per le commesse senza riga, con audit per
  riga e riepilogo nel log («Nomi dei consulenti «Clienti per servizio»») e nell'audit («clienti.perservizio.consulenti.iniziali.riepilogo»).
- Corretto anche l'ordine «attività più recente prima»: a parità di data non era per ragione sociale (un commento aveva
  coperto il `ThenBy`).
- **Migrazione `20261219174120_NomiConsulenti`** (approvata da Mirko): tabella nuova `clienti.NomiConsulenti` (IdNomeConsulente,
  CodiceCommessaAzw nvarchar(20) con indice unico, NomeDaMostrare nvarchar(100), NonConsulente bit default 0, Attivo bit
  default 1, DataUltimaModifica, NomeUtenteModifica). Applicata a LaboratorioAI_Test; in produzione alla pubblicazione.
- Provato su LaboratorioAI_Test: 22 righe inserite con 22 voci di audit; menu Consulente con 16 nomi + Ufficio formazione;
  «Remedia Gianluca» 81 clienti; salvataggio dalla scheda con audit; Ricerca documenti con i nomi nuovi.
- Test: `NomiConsulentiTest` (8). 1079 test superati.
- File: Core/Entita/ClientiPerServizio.cs, Core/ClientiPerServizio/NomiConsulenti.cs (nuovo), MotoreClientiPerServizio.cs,
  VistaPerCliente.cs, Dati/…/ConfigurazioniClientiPerServizio.cs, ContestoLaboratorioAI.cs, Migrations/20261219174120_NomiConsulenti,
  Web/Servizi/ServizioClientiPerServizio.cs, NomiConsulentiIniziali.cs (nuovo), Program.cs, Controllers/ClientiPerServizioController.cs,
  RicercaFattureController.cs, Views/ClientiPerServizio/Index.cshtml, wwwroot/js/moduli/clienti-per-servizio.js,
  Views/Guide/_ClientiPerServizio.cshtml, _RicercaFatture.cshtml, docs/definizioni/definizione-clienti-per-servizio.md, tests.

## 19/12/2026 – Clienti per servizio: casella «solo i servizi del consulente»
Richiesta di Mirko.
- Accanto al menu «Consulente», casella **«solo i servizi del consulente»**, spenta di default e disattivata finché non si
  sceglie un consulente.
  - Spenta: come prima, i clienti del consulente con tutti i loro servizi.
  - Accesa: solo le righe cliente × servizio seguite da quel consulente. Nella vista «una riga per cliente» i servizi seguiti
    da altri consulenti mostrano **«·»**, i servizi assenti **«—»**.
  - Vale anche per l'Excel (con una nota in cima che spiega «·» e «—»).
- Provata in Edge su LaboratorioAI_Test: Sertori Marco, 273 clienti; casella spenta 768 righe, accesa 393 (tutte sue).
- Test: `SoloServiziDelConsulenteTest` (3). 1082 test superati. Nessuna migrazione.
- File: Core/ClientiPerServizio/VistaPerCliente.cs, Web/Servizi/ServizioClientiPerServizio.cs,
  Web/Controllers/ClientiPerServizioController.cs, Views/ClientiPerServizio/Index.cshtml, wwwroot/js/moduli/clienti-per-servizio.js,
  Views/Guide/_ClientiPerServizio.cshtml, docs/definizioni/definizione-clienti-per-servizio.md, tests/…/NomiConsulentiTest.cs.

## 19/12/2026 – Spettanze consulenti: docenze a ore nei corsi pubblici
Segnalazione di Remedia (docenze nei corsi pubblici mancanti), decisioni di Mirko. Definizione: docs/definizioni/definizione-docenze-orarie.md.
- Analisi (sola lettura): le righe dei corsi pubblici 2026 (O62, OHA, FPS, FOA) non hanno la COMMESSA, quindi non entrano
  nella voce f); Remedia nel 2026 non ha fatture sul centro FOR. Le sue ore non risultavano da nessuna parte.
- **Pagina nuova «Docenze a ore»** (`/DocenzeOrarie`, menu vicino a Spettanze consulenti): per consulente e anno, una riga
  per giorno di docenza (data, corso, tipo Sicurezza/Altro, ore, tariffa, note). Tariffa vuota = quella del contratto alla
  data; diversa solo con nota obbligatoria. Modifica; annullamento con motivo (nessuna cancellazione). Anno chiuso = solo lettura.
  Avvisi di possibile doppio conteggio: stessa docenza due volte; fatture di formazione con la sua commessa (voce f) da 7
  giorni prima a 60 giorni dopo la docenza.
- **Permesso nuovo «spettanze.docenze»** (in Permessi.Tutti e nel catalogo): solo questa pagina, niente compensi, contratti
  o riepiloghi. Da assegnare (Mirko e Selene).
- **Contratti**: due campi nuovi «Docenza sicurezza €/h» e «Docenza altro €/h» (vuoti = non indicati). Vanno compilati nei
  contratti dei tre consulenti (nessun anno è chiuso in produzione, si possono mettere nei contratti attuali).
- **Spettanze consulenti / Le mie spettanze**: «Docenze a ore» diventa dovuto (ore registrate) · già fatturato (sue fatture
  FOR) · da fatturare; riquadro con l'elenco delle docenze e gli avvisi; Excel con le tre righe e il foglio «Docenze a ore».
  La chiusura dell'anno congela anche il dovuto delle docenze. Il conguaglio a percentuale non cambia.
- Audit: «spettanze.docenza.nuova / modifica / annullata» (con tariffa del contratto e segno «diversa dal contratto»).
- **Migrazione `20261219184557_DocenzeOrarieConsulenti`** (approvata): tabella `provv.DocenzeOrarieConsulenti`; colonne
  `TariffaDocenzaSicurezza`, `TariffaDocenzaAltro` in `provv.ContrattiConsulenti`; `DocenzeOrarieRegistrate` in
  `provv.AnniSpettanzeChiusi`. Applicata a LaboratorioAI_Test.
- Provato in Edge su LaboratorioAI_Test (contratto di prova di Remedia con le tariffe; docenze di prova poi annullate):
  tariffa dal contratto, errore senza nota con tariffa diversa, 2,5 ore, avviso «inserita due volte», annullamento con
  motivo, riepilogo nelle Spettanze.
- Test: `DocenzeOrarieTest` (11). 1093 test superati.
- File: Core/Entita/SpettanzeConsulenti.cs, Core/Provvigioni/MotoreDocenzeOrarie.cs (nuovo), Core/Costanti/Permessi.cs,
  Dati/…/DatiIniziali.cs, ConfigurazioniSpettanzeConsulenti.cs, ContestoLaboratorioAI.cs, Migrations/20261219184557_DocenzeOrarieConsulenti,
  Dati/Provvigioni/ServizioSpettanzeConsulenti.cs, ServizioDocenzeOrarie.cs (nuovo), Web/Controllers/DocenzeOrarieController.cs (nuovo),
  SpettanzeConsulentiController.cs, Views/DocenzeOrarie/Index.cshtml (nuova), Views/SpettanzeConsulenti/Index.cshtml, _Risultato.cshtml,
  Navigazione/MenuApplicazione.cs, Guide.cs, Views/Guide/_DocenzeOrarie.cshtml (nuova), Program.cs,
  docs/definizioni/definizione-docenze-orarie.md (nuova), LEGGIMI.md, tests.

## 20/12/2026 – Pubblicazione nel portale (sezioni accese, spente o di prova; Ordini di accettazione pubblicati a mano)
Decisioni di Mirko del 20/12/2026. Definizione: docs/definizioni/definizione-pubblicazione-portale.md.
- **Pagina nuova** Impostazioni → «Pubblicazione nel portale» (`/PubblicazionePortale`), permesso nuovo **`portale.pubblicazione`**
  (in Permessi.Tutti e nel catalogo, non assegnato). Per Campioni, Offerte, Ordini di accettazione, Documenti e Condizioni e firme:
  **Spenta** (niente scheda nel menu, indirizzi «Sezione non disponibile», pagine di firma «Pagina non disponibile») /
  **Solo clienti di prova** (elenco per sezione con la ricerca di «Codice cliente portale»; togliere = disattivare) / **Accesa per tutti**.
  Gli operatori MARE.A vedono tutto, con la nota «spenta per i clienti» / «solo clienti di prova». Effetto nel portale entro 30 secondi.
  Stati iniziali: tutto acceso per tutti, Ordini in modo **manuale**.
- **Ordini di accettazione in modo manuale** (permesso nuovo **`ordini.pubblica`**): nella pagina Ordini di Accettazione colonna
  «Portale» (non pubblicato / Pubblicato / Ritirato / ⚠ modificato dopo la pubblicazione), pulsanti Pubblica, Ripubblica, Ritira (motivo
  obbligatorio), storico delle versioni con il PDF di ognuna. PDF **fisso** salvato su disco a ogni pubblicazione (nuova versione, mai
  sovrascritto) con l'impronta dei dati del lotto: se ArcLab cambia, «modificato dopo la pubblicazione». Riquadro **«Pubblica tutti i
  lotti pronti»** (periodo, conteggio, conferma, a blocchi di 10 con avanzamento e Ferma; i già pubblicati con gli stessi dati si saltano).
  Privati e lotti non pronti esclusi. Nessuna email al cliente.
- **Portale**: filtro `[SezionePortale]` su Offerte, Ordini, Documenti, ricerca ed Excel dei Campioni; controllo nelle pagine Indica e Firma
  (Condizioni e firme); `GET /api/accesso/sezioni` per il menu; in modo manuale la scheda Ordini mostra solo i lotti pubblicati e scarica
  il PDF fisso della versione corrente.
- **PDF su disco, non nel database** (circa 220 KB per Ordine, circa 13.000 lotti l'anno; il database di produzione è SQL Express, 10 GB):
  impostazione nuova **«Cartella dei PDF degli Ordini di Accettazione pubblicati nel portale»** (`Portale.CartellaOrdiniPubblicati`, Impostazioni
  documenti). Va fuori da Produzione\Web e \Portale, scrivibile da LaboratorioAI e leggibile dal portale. Vuota: in produzione non si pubblica;
  in sviluppo App_Data\OrdiniPortale.
- Audit: portale.sezione.stato, portale.ordini.modo, portale.prova.aggiunto / tolto, portale.ordine.pubblicato / ripubblicato / ritirato.
- **Migrazione `20261220180824_PubblicazionePortale`** (approvata; solo tabelle nuove nello schema portale): `portale.SezioniPortale`
  (5 righe iniziali), `portale.ClientiProvaPortale`, `portale.PubblicazioniOrdini` (versioni con percorso, impronta dei dati e SHA-256 del PDF).
  Applicata a LaboratorioAI_Test.
- Provato in Edge su LaboratorioAI_Test: stati e cliente di prova (poi rimessi come prima); Pubblica → Ripubblica (v2) → Ritira → Pubblica (v3),
  storico e PDF; «Pubblica tutti i lotti pronti» sul 14/12 (15 lotti in circa 4 secondi, nessun falso «modificato»); portale con l'accesso
  operatore: menu con la nota, solo i lotti pubblicati (8 su 30 di un cliente), PDF identico alla versione pubblicata, 404 per lotti non
  pubblicati o di altri clienti. Non provabile in sviluppo: la sessione di un cliente (serve la sua password) e un link di firma valido.
  Le prove hanno lasciato 18 versioni di Ordini pubblicate in LaboratorioAI_Test (lotti del 14/12 e il lotto 11977).
- HANDOFF: corretto «portale fermo al 16/11» (pubblicato il 10/12, l'11/12 e il 16/12).
- Test: `PubblicazionePortaleTest` (8). 1101 test superati.
- Pubblicazione: prima `Pubblica-Produzione.bat` (migrazione), poi `Pubblica-Portale.bat`.
- File: Core/Entita/PubblicazionePortale.cs (nuovo), Core/PubblicazionePortale/MotorePubblicazionePortale.cs (nuovo), Core/Costanti/Permessi.cs;
  Dati/…/DatiIniziali.cs, Configurazioni/ConfigurazioniPubblicazionePortale.cs (nuovo), ContestoLaboratorioAI.cs, Portale/ServizioSezioniPortale.cs (nuovo),
  Migrations/20261220180824_PubblicazionePortale; Web: Controllers/PubblicazionePortaleController.cs e PubblicazioneOrdiniController.cs (nuovi),
  OrdiniAccettazioneController.cs, ImpostazioniController.cs, Servizi/ServizioPubblicazioneOrdini.cs (nuovo), Views/PubblicazionePortale/Index.cshtml (nuova),
  Views/OrdiniAccettazione/Index.cshtml, wwwroot/js/moduli/ordini-accettazione.js, Navigazione/MenuApplicazione.cs, Guide.cs,
  Views/Guide/_PubblicazionePortale.cshtml (nuova), _OrdiniAccettazione.cshtml, Program.cs; Portale: Autenticazione/SezionePortaleAttribute.cs (nuovo),
  Controllers/AccessoController.cs, CampioniController.cs, OfferteController.cs, OrdiniController.cs, DocumentiController.cs, FirmaController.cs,
  IndicaController.cs, Servizi/ServizioOrdiniPortale.cs, Views/Shared/NonDisponibile.cshtml (nuova), Views/Home/Index.cshtml, wwwroot/js/portale.js,
  Program.cs; docs/definizioni/definizione-pubblicazione-portale.md (nuova), LEGGIMI.md; HANDOFF_LaboratorioAI.md; tests.

## 21/12/2026 — Taratura bilance: esito subito, giudizio complessivo corretto, d obbligatoria, carichi consigliati, Procedura (bozza); mappatura: ripiani fuori intervallo

- **Difetto corretto (giudizio)**: il giudizio «conforme» guardava solo l'incertezza della linearità; una taratura con eccentricità fuori
  (es. B26-014) risultava conforme. Ora la taratura è **conforme solo se eccentricità, ripetibilità e linearità sono tutte conformi**
  (scheda e rapporto). Il rapporto si ricalcola a ogni stampa: ristampando le tarature vecchie si applicano i criteri nuovi
  (i rapporti fissi con revisioni sono nella voce successiva).
- **Criteri** in un solo punto (`CriteriBilancia`): eccentricità entro 15 divisioni (ora 15 esatte sono accettate, IO 4-05 «inaccettabile se
  superiore»); **ripetibilità: scarto tipo entro 2 divisioni** (la IO 4-05 rev. 9 non ha un criterio: scelta di Mirko); linearità come prima
  (U massima sotto la % del carico minimo). Servono 5 posizioni, 5 letture e 5 punti, altrimenti la prova è non conforme.
- **Esito subito**: mentre si scrive, accanto a ogni prova CONFORME / NON CONFORME con il valore trovato e il criterio; in alto il giudizio
  complessivo e gli avvisi ⚠. Il calcolo è quello del server (`api/bilance/calcola`, ora restituisce risultato e avvisi).
- **Divisione d obbligatoria**, senza valore predefinito (prima 0,0001 g, rimasta anche su bilance da 6–15 kg). Avvisi: d incoerente con
  la portata (più di 10 milioni o meno di 100 divisioni) o con le letture (decimali); carico dell'eccentricità o della ripetibilità diverso
  dalle letture di oltre il 5% (caso B26-002); variazione di temperatura oltre ±2 °C (IO 4-05); masse della pesiera usate con certificato scaduto.
- **Linearità sempre con 5 righe** (zero + 4 carichi); il salvataggio richiede almeno 5 punti. «Aggiungi 5 punti» → «Usa carichi consigliati».
- **Carichi consigliati ottenibili con la pesiera** scelta (somme delle masse registrate), con la regola dell'IO 4-05: eccentricità ≥ Max/3,
  ripetibilità tra 0,5 Max e Max, linearità 25/50/75/100%; scritta «valori consigliati: puoi cambiarli in base ai pesi disponibili» e avviso se la
  pesiera non arriva al carico. I campi scritti a mano non vengono toccati.
- **Ripetibilità: massa impiegata** (nominale e valore convenzionale dalla pesiera) nella scheda e nel rapporto («non indicata» per le vecchie).
  Salvata nel JSON delle prove: nessuna migrazione.
- **Rapporto**: riga d'esito di ogni prova (con criterio) e giudizio complessivo con le prove non conformi; criteri scritti a parole.
- **Procedura** (`/Bilance/Procedura`, pulsante nella scheda): pagina stampabile/PDF scritta dalle regole del programma e dall'IO 4-05.
  **BOZZA** finché in Impostazioni documenti `Bilance.ProceduraStato` non è APPROVATA (con `Bilance.ProceduraRiferimento` compilato):
  intanto la vede solo chi ha `bilance.validazione`.
- Analisi AI: il testo inviato riporta anche l'esito della ripetibilità e il giudizio complessivo.
- **Mappatura**: sotto il giudizio dei test statistici, riga «Tutti i ripiani entro l'intervallo ammesso» / «Ripiani fuori intervallo: …»
  (pagina e rapporto). Termometri (nessun giudizio) e incubatori (un solo criterio) non avevano il difetto.
- Provato in Edge su LaboratorioAI_Test: dati della B26-014 con d = 0,0001 → eccentricità NON CONFORME, giudizio NON CONFORME e due avvisi su d;
  con d = 1 → tutto conforme, nessun avviso; carichi consigliati 1000/3000/4000/5000 g (pesiera fino a 5.131 g); rapporto PDF e pagina Procedura.
- Test: `BilanciaCriteriTest` (13). 1114 test superati. Nessuna migrazione.
- File: Core/Servizi/CriteriBilancia.cs (nuovo), ServizioBilancia.cs, ServizioControlliBilancia.cs, Modelli/ModelliBilancia.cs, ModelliRapportoBilancia.cs,
  ModelliMappatura.cs; Documenti/GeneratoreRapportoBilancia.cs, GeneratoreRapportoMappatura.cs; Web/Controllers/BilanceController.cs, ImpostazioniController.cs,
  Views/Bilance/Index.cshtml, Procedura.cshtml e ProceduraNonDisponibile.cshtml (nuove), wwwroot/js/moduli/bilance.js, mappatura.js,
  Views/Guide/_Bilance.cshtml, _Mappatura.cshtml, Navigazione/Guide.cs; tests/BilanciaCriteriTest.cs (nuovo).

## 21/12/2026 — Tarature: rapporti emessi con PDF fisso e revisioni (termometri, incubatori, mappatura, bilance)
Definizione: `docs/definizioni/definizione-rapporti-taratura-emessi.md`.
- **Emetti rapporto** (riquadro «Rapporto emesso» sotto la scheda): genera il PDF definitivo con i dati salvati e lo conserva nel database
  con impronta SHA-256. È l'unico documento ufficiale; da quel momento la scheda è bloccata (Salva rifiutato anche dal server).
- **Anteprima PDF / Anteprima Word** (prima «Rapporto PDF/Word»): solo controllo, con la scritta rossa «ANTEPRIMA – non valido».
- **Correggi (nuova revisione)**: motivo obbligatorio, scheda di nuovo modificabile, poi «Emetti la rev. n». Il PDF porta in testata la
  revisione e all'inizio «Sostituisce il rapporto n. … rev. m del …» con il motivo. Le revisioni precedenti restano nello storico con il loro PDF.
  **Annulla correzione** la segna «Annullata» (niente cancellazioni; il numero di revisione non si riusa).
- **Già consegnato prima dell'archivio…**: registra la rev. 0 senza PDF con data di consegna, solo per rapporti consegnati prima di oggi
  (decisione: sì per B26-002 e B26-003; no per B26-014…021, mai consegnati, che si emettono come rev. 0 normale).
- Audit: rapporti.emesso, rapporti.revisione.emessa, rapporti.correzione.aperta/annullata, rapporti.precedente.registrato.
- **Migrazione `RapportiTaraturaEmessi`**: nuova tabella `tarature.RapportiEmessi` (IdRapportoEmesso, Modulo, IdTaratura, NumeroRapporto,
  Revisione, IdRapportoSostituito, Motivo, Stato, Conforme, PdfContenuto varbinary(max), NomeFile, HashPdf, ImprontaDati, EmessoDa, IdUtente,
  DataEmissione); indice unico (Modulo, IdTaratura, Revisione), indice su NumeroRapporto. Applicata solo a LaboratorioAI_Test; in produzione
  si applica da sola alla pubblicazione.
- Provato su LaboratorioAI_Test (tutti e quattro i moduli): emissione rev. 0, riemissione rifiutata, Salva bloccato, motivo corto rifiutato,
  correzione e rev. 1 con «Sostituisce…» nel PDF, «prima dell'archivio» + correzione annullata + rev. 2, anteprima con scritta rossa;
  riquadro verificato in Edge. Test: `RapportiEmessiTest` (11). 1125 test superati.
- File: Core/Entita/RapportoEmesso.cs, Core/Servizi/MotoreRapportiEmessi.cs (nuovi), Modelli/ModelliRapporto{Taratura,Incubatore,Mappatura,Bilancia}.cs;
  Dati/Configurazioni/ConfigurazioneRapportoEmesso.cs (nuovo), ContestoLaboratorioAI.cs, Migrations/20261221102654_RapportiTaraturaEmessi;
  Documenti/CartaIntestataRapporti.cs e i 4 generatori; Web/Servizi/ServizioRapportiEmessi.cs, Controllers/RapportiEmessiController.cs (nuovi),
  Taratura/Incubatori/Mappatura/BilanceController.cs, Program.cs, le 4 Views/*/Index.cshtml, wwwroot/js/moduli/rapporti-emessi.js (nuovo),
  Views/Guide/_Taratura, _Incubatori, _Mappatura, _Bilance, Navigazione/Guide.cs; docs/definizioni (definizione + LEGGIMI);
  tests/RapportiEmessiTest.cs (nuovo).

## 21/12/2026 — Ricerca dei controlli anche dai parametri (Preventivi, Preventivi consulenza, Proposta controlli)
Definizione: `docs/definizioni/definizione-ricerca-controlli-parametri.md`.
- Quando si aggiunge un controllo, la ricerca trova il controllo anche da **parametri** (ArcLab, riga, glossario), titolo per il
  cliente, metodo/norma, matrice e ID: es. «legionella», «e. coli», «istamina», «ph cloro». Parole parziali, in qualunque ordine,
  tutte presenti, senza maiuscole e accenti; le parole di 1–2 lettere valgono come inizio di parola.
- Suggerimenti: ID, titolo, matrice, «usato N volte in 2 anni», titolo per il cliente se diverso, parametri trovati evidenziati.
  In cima l'ID esatto, poi i controlli più usati negli ultimi 2 anni. Solo controlli attivi.
- Vale in Preventivi («Aggiungi controllo esistente»; «cerca solo per ID» invariato), Preventivi consulenza (analisi di
  laboratorio e pacchetti) e Proposta controlli («Parti da un controllo», «Aggiungi i metodi di un altro controllo», che
  passano dalla tendina del browser ai suggerimenti).
- Provato con i dati veri di ArcLab (sola lettura) e in Edge sulle tre pagine. Test: `RicercaControlliTest` (10). 1135 test superati.
  Nessuna migrazione.
- File: Core/Servizi/RicercaControlli.cs (nuovo), Core/Repository/IRepositoryControlli.cs, Dati/ArcLab/Repository/RepositoryControlli.cs;
  Web/Servizi/ServizioRicercaControlli.cs, Controllers/RicercaControlliController.cs, wwwroot/js/ricerca-controlli.js (nuovi), Program.cs,
  wwwroot/js/moduli/preventivi.js, preventivi-consulenza.js, controlli.js, Views/Preventivi/Index.cshtml, Views/Controlli/Index.cshtml,
  Views/Guide/_Preventivi, _PreventiviConsulenza, _Controlli, Navigazione/Guide.cs; docs/definizioni (definizione + LEGGIMI);
  tests/RicercaControlliTest.cs (nuovo).

## 21/12/2026 — Compenso HSE (pagina nuova)
Definizione: `docs/definizioni/definizione-compenso-hse.md`.
- Nuova pagina **Amministrazione › Compenso HSE** (`/CompensoHse`), per chi ha `direzione.consulta` o `provvigioni.gestisci`:
  compenso al partner HSE sui clienti con codice venditore HSE in AZW, su tutto il fatturato del cliente (imponibile, IVA esclusa).
- Periodo a scelta; percentuale proposta 15%; base **riscosso** (incassi del periodo riportati a imponibile; parziali solo per la
  parte pagata; insoluti a zero, mostrati come «da incassare») oppure **fatturato** (fatture meno note di credito del periodo).
- Elenco clienti con fatturato, note di credito, riscosso, da incassare, base e compenso; aprendo un cliente: fatture, incassi
  del periodo, righe di fattura (voce, descrizione, importo). Excel con fogli Clienti, Fatture, Righe fattura, Totali.
- Avviso «cliente già presente prima di HSE» (prima fattura o commessa ArcLab prima dell'inizio della collaborazione): oggi
  3293, 4945, 4952, 6296, restano inclusi. Eccezioni per cliente (escluso, incluso dal, incluso confermato) con motivo e audit.
- «Registra pagamento» per periodi conclusi: un periodo pagato mostra i dati registrati e non si ricalcola; periodi sovrapposti
  bloccati; annullamento con motivo, nessuna cancellazione.
- Nuove impostazioni: `CompensoHse.InizioCollaborazione` (01/01/2026), `CompensoHse.PercentualePredefinita` (15).
- **Migrazione `20261221112030_CompensoPartnerHse`** (applicata su LaboratorioAI_Test): tabelle `provv.EccezioniCompensoPartner`
  (indice unico per venditore+cliente sulle attive) e `provv.PagamentiCompensoPartner`.
- Provato su LaboratorioAI_Test con i dati AZW veri: eccezione, pagamento, periodo già pagato, sovrapposto, annullamento, Excel,
  audit. Test: `CompensoPartnerTest` (11). 1146 test superati.
- File: Core/Entita/CompensoPartner.cs, Core/Provvigioni/MotoreCompensoPartner.cs (nuovi); Dati/Configurazioni/ConfigurazioniCompensoPartner.cs
  (nuovo), ContestoLaboratorioAI.cs, Migrations/20261221112030_CompensoPartnerHse; Web/Servizi/ServizioCompensoPartner.cs,
  Controllers/CompensoHseController.cs, Views/CompensoHse/Index.cshtml, Views/Guide/_CompensoHse.cshtml (nuovi), Program.cs,
  Controllers/ImpostazioniController.cs, Navigazione/MenuApplicazione.cs, Navigazione/Guide.cs; docs/definizioni (definizione + LEGGIMI);
  tests/CompensoPartnerTest.cs (nuovo).

## 21/12/2026 — Schede di taratura: colori dei campi (termometri, incubatori, mappatura, bilance)
- Nella scheda si distingue a colpo d'occhio che cosa si compila: **bianco** = da compilare; **asterisco rosso e bordo a sinistra**
  = obbligatorio, **giallo chiaro finché è vuoto**; **grigio** (bordo tratteggiato, cursore «non consentito») = non modificabile,
  con un suggerimento al passaggio del mouse («dalla pesiera…», «assegnato dal programma al salvataggio», «si sceglie dopo il
  cliente (da ArcLab)», «rapporto emesso…»). Piccola legenda in cima alla scheda. Stessi colori in stampa della pagina (il
  rapporto PDF per il cliente non cambia).
- Obbligatori: termometri CDR, strumento, data; incubatori CDR, misuratore, apparecchiatura, temperatura di esercizio,
  tolleranza, data; mappatura CDR, apparecchiatura, temperatura di esercizio, tolleranza, data; bilance pesiera, data,
  identificazione, portata, divisione d.
- Fissi: bilance valore convenzionale di eccentricità e ripetibilità e colonne della pesiera nella linearità; N° rapporto dopo il
  salvataggio; con il rapporto emesso tutta la scheda (campi e pulsanti delle righe) finché non si apre una correzione.
- Provato in Edge sui quattro moduli (nuova scheda, scheda con rapporto emesso, duplicato). Nessuna migrazione.
- File: wwwroot/js/campi-scheda.js (nuovo), wwwroot/js/moduli/rapporti-emessi.js, wwwroot/js/moduli/bilance.js, wwwroot/css/sito.css,
  Views/{Taratura,Incubatori,Mappatura,Bilance}/Index.cshtml, Views/Guide/_Taratura, _Incubatori, _Mappatura, _Bilance.
- Aggiunta (21/12/2026, stesso giorno): **bilance**, avviso in cima alla scheda quando un carico non si ottiene con le masse
  della pesiera registrata. Per la linearità serve controllare il carico o aggiornare la pesiera. Per eccentricità e ripetibilità
  va bene solo con una massa non tarata. Il valore convenzionale dell'eccentricità resta vuoto se il carico non si ottiene,
  come già succedeva per la ripetibilità. Provato in Edge. File: wwwroot/js/moduli/bilance.js, Views/Bilance/Index.cshtml,
  Views/Guide/_Bilance.cshtml.

## 21/12/2026 — N° rapporto di taratura sempre assegnato dal programma, senza doppioni
- Termometri, incubatori, mappatura, bilance: il **N° rapporto** è sempre grigio («assegnato dal programma al salvataggio»),
  anche sulle tarature nuove. Un numero inviato dalla pagina si ignora. Prima di toglierlo ho controllato la produzione:
  tutti i numeri 2026 erano già quelli automatici, nessuno scritto a mano.
- Numero = il più alto già usato per modulo e anno + 1. Contano anche le tarature eliminate dal registro, così un numero
  non si riusa mai. Prima il numero veniva dal conteggio delle tarature; con i dati attuali il risultato è lo stesso.
- Una taratura già numerata **tiene il suo numero** anche se si cambia l'anno della data.
- **Indice univoco** sul numero in ciascuno dei quattro moduli. Se due persone salvano insieme e prendono lo stesso numero, il
  database rifiuta il secondo e il programma riprova con il numero successivo (fino a 5 volte).
- **Migrazione `20261221114421_NumeroRapportoUnivoco`** (applicata su LaboratorioAI_Test): indici univoci filtrati
  (`NumeroRapporto IS NOT NULL`) su `taratura.Tarature`, `taratura.TaratureIncubatori`, `taratura.Mappature`,
  `bilance.TaratureBilance`. Solo indici, nessuna colonna. Verificato prima che in produzione e in prova non ci fossero numeri
  doppi o vuoti.
- Provato in Edge su LaboratorioAI_Test (mappatura): numero assegnato al salvataggio; «M26-999» scritto a mano ignorato; due
  salvataggi contemporanei → M26-006 e M26-007, con il doppio rifiutato dall'indice e ripetuto; data portata al 2027 → il numero
  resta M26-004. Test: `NumerazioneRapportiTest` (5). 1151 test superati.
- File: Core/Servizi/NumerazioneRapporti.cs, Web/Servizi/NumeratoreRapporti.cs (nuovi); Controllers/Taratura, Incubatori,
  Mappatura, BilanceController.cs; Dati/Configurazioni/ConfigurazioniTaratura.cs, ConfigurazioniBilancia.cs, Migrations;
  Views/{Taratura,Incubatori,Mappatura,Bilance}/Index.cshtml, Views/Guide/_Taratura, _Incubatori, _Mappatura, _Bilance;
  tests/NumerazioneRapportiTest.cs (nuovo).

## 21/12/2026 — Clienti per servizio: RSPP esterno, commerciale, consulente sicurezza, mese di lavorazione
Richieste di Laura e Selene, approvate da Mirko (docs/definizioni/definizione-clienti-per-servizio.md §9).
- **RSPP esterno**: nuova macrocategoria, separata da Sicurezza (tipo incarico 95, voce AZW RSP, parole «RSPP» e
  «responsabile del servizio prevenzione»). «corso RSPP» e i corsi RSPP-DL restano Formazione. Il consulente è l'RSPP
  nominato (commessa AZW delle righe RSP). Sul database già in uso le regole si aggiornano **una sola volta all'avvio dopo la
  pubblicazione** (`AggiornamentoRsppECommerciali`, 75 secondi dopo l'avvio): 3 righe cambiate e 3 aggiunte, audit prima/dopo,
  nessuna cancellazione. «Clienti senza RSPP esterno» = Sicurezza + Servizio mancante RSPP esterno (esempio nella guida,
  per il corso Datore di lavoro entro il 24/05/2027). Su Test (24 mesi): 311 clienti con RSPP esterno, 512 con Sicurezza senza.
- **Commerciale**: colonna e filtro nell'elenco, nella vista per cliente e nell'Excel. Vale il codice venditore di AZW;
  se manca, il commerciale sceglie «lo seguo io» dalla colonna (con audit); se AZW ha un codice diverso vale AZW e la riga
  mostra ⚠. Scheda nuova **«Commerciali»** per i nomi da mostrare; nomi iniziali (CAR, ZAT, HSE e quelli della tabella CODVET
  di AZW) inseriti una volta sola con audit. TPA, GIU, FAG, MIC, VACSER, MAFSCA, MICSER: nome da scrivere nella scheda.
- **Consulente sicurezza**: colonna e filtro nella scheda «Macrosettori dei clienti».
- **Mese di lavorazione** per cliente × servizio, legato all'anno: menu nell'elenco (si salva subito, audit prima/dopo), anno
  del programma, filtro (anche «nessun mese»), ordine per mese, colonna nell'Excel, mese nella cella della vista per cliente.
  Pulsante «Copia il programma dell'anno precedente» (copia solo dove nell'anno scelto non c'è niente).
- Corretto: il filtro **Macrosettore** dell'elenco non veniva mandato al server (era finito per sbaglio in un commento del
  JavaScript il 19/12/2026), quindi non filtrava.
- **Migrazione `20261221121600_ClientiPerServizioCommercialiMesi`** (applicata su LaboratorioAI_Test): tabelle nuove
  `clienti.NomiCommerciali` (codice univoco), `clienti.AssegnazioniCommerciale` (una sola assegnazione attiva per cliente,
  indice univoco filtrato), `clienti.MesiLavorazione` (univoco per cliente, servizio e anno; indice sull'anno). Nessuna
  colonna cambiata nelle tabelle esistenti.
- Provato su LaboratorioAI_Test (API ed Edge): aggiornamento una tantum, filtri, «lo seguo io» (anche rifiuto con codice AZW
  e codice sconosciuto), mese, copia dall'anno prima, Excel, scheda Commerciali, filtro Consulente sicurezza; audit controllato.
  Test: `ClientiPerServizioRsppCommercialiTest` (16). 1167 test superati.
- File: Core/Entita/ClientiPerServizio.cs; Core/ClientiPerServizio/RegoleMacrocategoria.cs, ValoriInizialiClientiPerServizio.cs,
  AggiornamentoPiscine.cs, AggiornamentoRspp.cs (nuovo), CommercialiEMesi.cs (nuovo); Dati/Configurazioni/
  ConfigurazioniClientiPerServizio.cs, ContestoLaboratorioAI.cs, Migrations; Web/Servizi/ServizioClientiPerServizio.cs,
  ServizioMacrosettoriClienti.cs, AggiornamentoAbbinamentiPiscine.cs, AggiornamentoRsppECommerciali.cs (nuovo), Program.cs;
  Controllers/ClientiPerServizioController.cs; Documenti/EsportatoreClientiPerServizio.cs; Views/ClientiPerServizio/Index.cshtml;
  wwwroot/js/moduli/clienti-per-servizio.js; Views/Guide/_ClientiPerServizio.cshtml; docs/definizioni/definizione-clienti-per-servizio.md;
  tests/ClientiPerServizioRsppCommercialiTest.cs (nuovo).

## 21/12/2026 — Direzione: «Costo e fatturato per operatore»
Pagina nuova, approvata da Mirko (docs/definizioni/definizione-costo-fatturato-operatori.md). Menu Direzione, permesso
`direzione.consulta`; corrispondenze modificabili con `direzione.gestisci`. Solo lettura su AZW (copie notturne).
- Per ogni persona: **Personale** (voce di costo AZW intestata), **Provvigioni** (commerciali: righe della busta paga «premi e
  incentivi», già nel costo e non sommate due volte), **Rimborsi** (voce RV con la sua commessa), **Altre spese**, **Fatturato**
  (righe di ricavo con la sua commessa), differenza e rapporto ricavi/costo. Dettaglio per voce, conto e area.
- **Commerciali**: fatturato dei clienti con il loro codice venditore e, fuori dal laboratorio, dei clienti delle commesse
  ArcLab di cui sono riferimento; provvigioni maturate del modulo Provvigioni solo come confronto.
- **Soci** e **percentuale**: costo AZW con avviso; per l'anno intero opzione «costo di competenza» (Compensi soci senza
  recupero; Spettanze: maturato + docenze a ore).
- **Laboratorio** a parte (costo delle persone e dell'area 04 contro fatturato delle commesse di laboratorio e dell'area),
  **Struttura** (Volponi, Migani) solo costo, righe **non attribuite** in fondo (costi per voce, ricavi per area e commessa).
- Periodo: anno intero o da gennaio a un mese; filtro per area; Excel con fogli «Elenco» e «Dettaglio».
- **Migrazione `20261221134758_DirezioneOperatoriCosti`** (applicata su LaboratorioAI_Test): tabella nuova `dir.OperatoriCosti`
  (nome, tipo, voce di costo, commesse, nota, attiva, ultima modifica); indice univoco filtrato sulla voce delle persone attive.
  Nessuna tabella esistente cambiata.
- **Una sola volta all'avvio dopo la pubblicazione** (`AggiornamentoOperatoriCosti`, 90 secondi dopo l'avvio, con audit):
  26 corrispondenze iniziali (solo se la tabella è vuota); scheda «Consulenti» di Clienti per servizio: ANDREA = «Massi
  Andrea» (non Carloni), SIMONC = «Simoncelli Giulia (1995)» (solo se il nome è ancora quello di prima), nuove GSIMON, CARAND,
  GIOELE, SABRIN, SCHERP (solo se mancano).
- Provato su LaboratorioAI_Test: aggiornamento una tantum (26 persone; 2 nomi corretti, 4 inseriti: GIOELE c'era già),
  elenco 2025 con e senza competenza, 2026 fino a giugno area 04, salvataggio e rifiuti (voce o commessa già di un altro,
  commessa inesistente, tipo mancante), Excel, audit, pagina in Edge, guida. Test: `CostoFatturatoOperatoriTest` (11),
  `NomiConsulentiTest` aggiornato. 1179 test superati.
- File: Core/Entita/Direzione.cs; Core/Direzione/MotoreCostoFatturatoOperatori.cs (nuovo); Core/ClientiPerServizio/NomiConsulenti.cs;
  Dati/Configurazioni/ConfigurazioniDirezione.cs, ContestoLaboratorioAI.cs, Migrations; Dati/Direzione/ServizioCostoFatturatoOperatori.cs
  (nuovo); Web/Controllers/CostoFatturatoOperatoriController.cs (nuovo); Web/Servizi/AggiornamentoOperatoriCosti.cs (nuovo);
  Program.cs; Navigazione/MenuApplicazione.cs, Guide.cs; Views/Direzione/Operatori.cshtml, Views/Guide/_CostoFatturatoOperatori.cshtml,
  wwwroot/js/moduli/direzione-operatori.js (nuovi); docs/definizioni/definizione-costo-fatturato-operatori.md (nuova), LEGGIMI.md;
  tests/CostoFatturatoOperatoriTest.cs (nuovo), tests/NomiConsulentiTest.cs.

## 21/12/2026 — Rendimento commerciali senza provvigioni doppie; «Fatturato laboratorio» solo ricavi
Richiesta di Mirko (definizione-costo-fatturato-operatori.md §4 e §7).
- **Rendimento commerciali**: le provvigioni pagate in busta paga (righe «premi e incentivi» della voce personale, es. CAR)
  si tolgono dallo stipendio e non si contano due volte. Per ogni anno valgono le provvigioni calcolate dal modulo Provvigioni
  se quell'anno ha un calcolo, altrimenti quelle pagate in busta; avviso se in un anno ci sono entrambe. Etichetta «Costo
  stipendio (voce AZW, senza provvigioni in busta)» nella pagina e nell'Excel; spiegazione nella pagina e nella guida Direzione.
  Effetto oggi (Test, 2023–2026): costo totale, contributo e rapporti invariati; per Carloni nel 2024 e 2025 le provvigioni
  in busta passano dalla riga stipendio alla riga provvigioni. Il doppio conteggio sarebbe nato quando le provvigioni 2026,
  già calcolate dal modulo, fossero pagate in busta.
- **Costo e fatturato per operatore**: chi non ha una voce di costo (es. «Fatturato laboratorio») ha solo righe di ricavo; le
  spese con le sue commesse (es. formazione con commessa MIRKO) vanno fra i costi non attribuiti.
- Test: `RendimentoCommercialiProvvigioniTest` (2), `CostoFatturatoOperatoriTest` aggiornato. 1181 test superati.
- File: Core/Direzione/MotoreRendimentoCommerciali.cs, MotoreCostoFatturatoOperatori.cs; Dati/Direzione/ServizioRendimentoCommerciali.cs;
  Web/Controllers/DirezioneController.cs; Views/Direzione/Commerciali.cshtml; Views/Guide/_Direzione.cshtml;
  wwwroot/js/moduli/direzione-commerciali.js; docs/definizioni/definizione-costo-fatturato-operatori.md;
  tests/CostoFatturatoOperatoriTest.cs.

## 21/12/2026 — Clienti per servizio: scheda «Valutazioni specifiche» con le scadenze
Richiesta di Selene, approvata da Mirko (docs/definizioni/definizione-valutazioni-specifiche.md).
- Nuova scheda **Valutazioni specifiche** in Commerciale → Clienti per servizio: clienti con Sicurezza o RSPP esterno, per ogni
  tipo (DVR, piano di emergenza, gestanti, minori, chimico, cancerogeni, rumore, vibrazioni, biologico, MMC, movimenti ripetuti,
  stress, videoterminali, microclima, ATEX, ROA, CEM) l'ultima data e la scadenza (data + periodicità).
- La data si trova da sola nelle commesse ArcLab (tipo di incarico) e nelle fatture AZW della voce 626 (parole della descrizione;
  «chimico» e «biologico» solo nella 626). Il consulente può scriverla a mano (vale più dei dati), segnare la valutazione
  «compresa nel DVR» (prende la data dell'ultimo DVR, anche di quelli futuri; azione rapida per cliente) o «non dovuta» con nota.
- Riepilogo per anno e tipo («già scadute», anni, «da completare»), filtri per consulente, cliente, tipo, anno di scadenza e stato.
- Tipi e periodicità modificabili dalla pagina; **periodicità tutte vuote**, le compilano i consulenti.
- Prima compilazione: «Scarica Excel da compilare» per consulente e «Importa Excel» con anteprima delle modifiche e degli errori
  prima di salvare. Audit su ogni modifica e su ogni riga importata. Nessuna cancellazione.
- `/ClientiPerServizio#valutazioni` (o un'altra scheda) apre direttamente quella scheda.
- **Migrazione `ValutazioniSpecifiche`**: tabelle nuove `clienti.TipiValutazione` e `clienti.ValutazioniCliente` (con indice unico
  cliente + tipo). Applicata solo su LaboratorioAI_Test; in produzione si applica da sola alla pubblicazione.
- Provato su LaboratorioAI_Test: 823 clienti, 17 tipi iniziali; date trovate per DVR (328 clienti), emergenza (225) e poche
  specifiche; salvataggio e rifiuti (data futura, periodicità fuori misura), «compresa nel DVR», «non dovuta», Excel per consulente,
  import con anteprima (2 modifiche, 2 righe con errori, righe invariate ignorate, secondo import senza modifiche), audit, pagina in
  Edge. I valori di prova sono stati riportati vuoti. Test: `ValutazioniSpecificheTest` (26). 1207 test superati.
- File: Core/Entita/ClientiPerServizio.cs; Core/ClientiPerServizio/ValutazioniSpecifiche.cs (nuovo);
  Dati/Configurazioni/ConfigurazioniClientiPerServizio.cs, ContestoLaboratorioAI.cs, Migrations/20261221141608_ValutazioniSpecifiche;
  Web/Servizi/ServizioValutazioniSpecifiche.cs (nuovo); Web/Controllers/ValutazioniSpecificheController.cs (nuovo); Program.cs;
  Views/ClientiPerServizio/Index.cshtml; wwwroot/js/moduli/clienti-valutazioni.js (nuovo), clienti-per-servizio.js;
  Views/Guide/_ClientiPerServizio.cshtml; Navigazione/Guide.cs; docs/definizioni/definizione-valutazioni-specifiche.md (nuova), LEGGIMI.md;
  tests/ValutazioniSpecificheTest.cs (nuovo).

## 21/12/2026 — Clienti per servizio: casella «Cliente» uguale in tutte le schede; tabella dell'Elenco nella pagina
Richiesta di Mirko.
- **Valutazioni specifiche**: la casella Cliente è quella dell'Elenco (suggerimenti dopo 3 caratteri, parole parziali, sede,
  comune, P.IVA, C.F., codice; propone solo clienti di Sicurezza o RSPP esterno). Il filtro cliente ora vale anche per il
  **riepilogo** e per l'**Excel da compilare** (prima la ricerca guardava solo la ragione sociale e l'Excel la ignorava).
- **Macrosettori dei clienti**: la casella «Cerca» diventa «Cliente», con la stessa ricerca e i suggerimenti (prima solo
  ragione sociale e P.IVA, senza suggerimenti).
- La casella è in un solo script (`ricerca-cliente.js`), usato da Elenco, Valutazioni specifiche e Macrosettori dei clienti.
- **Elenco**: la tabella sta nella pagina: intestazioni e testi vanno a capo, spazi e menu a tendina più stretti, email a capo.
  Se lo schermo è stretto scorre di lato solo la tabella. Vista «una riga per cliente»: colonne dei servizi più strette.
- `#scheda` nell'indirizzo apre la scheda anche senza ricaricare la pagina.
- Provato in Edge (comandato da uno script, scrivendo nelle caselle) su LaboratorioAI_Test, finestre larghe 1440 e 1280: tabella
  dell'Elenco larga quanto il riquadro; suggerimenti nelle tre schede; «hotel» + Invio = 274 clienti su 823 in elenco, riepilogo
  ed Excel; scelta di un suggerimento = 1 cliente; dettaglio del cliente con 17 tipi; Macrosettori dei clienti con il cliente
  scelto. 1207 test superati.
- File: Web/Controllers/ClientiPerServizioController.cs, ValutazioniSpecificheController.cs; Web/Servizi/ServizioClientiPerServizio.cs,
  ServizioMacrosettoriClienti.cs, ServizioValutazioniSpecifiche.cs; Views/ClientiPerServizio/Index.cshtml;
  wwwroot/js/moduli/ricerca-cliente.js (nuovo), clienti-per-servizio.js, clienti-valutazioni.js; wwwroot/css/sito.css;
  Views/Guide/_ClientiPerServizio.cshtml; docs/definizioni/definizione-valutazioni-specifiche.md.

## 21/12/2026 — Versione nell'indirizzo anche per i moduli JavaScript importati; avvio che chiede di riavviare
Segnalazione di Mirko: in «Valutazioni specifiche» il campo Cliente non dava suggerimenti e «hotel» + Invio lasciava il
riepilogo a 823.
- **Causa**: `Avvia_LaboratorioAI.bat`, se il server è già acceso, apriva solo il browser. Restava acceso il server delle 15:24,
  compilato prima delle modifiche: la pagina era vecchia (senza il riquadro dei suggerimenti) ma i file JavaScript, letti dalla
  cartella del progetto, erano nuovi. Lo script cercava il riquadro, non lo trovava e si fermava, anche su Invio.
- **Moduli importati con la versione**: solo lo script principale di ogni pagina aveva `?v=` (asp-append-version); i moduli
  importati da altri moduli (`import … from './altro.js'`, 19 casi in tutto il programma) no, e dopo una pubblicazione il browser
  poteva tenere quelli vecchi. Ora il layout contiene una «import map» con la versione (hash del contenuto) di tutti i file di
  `wwwroot/js`, rifatta da sola quando un file cambia (`Servizi/MappaModuliJs.cs`).
- **Avvio**: se LaboratorioAI è già acceso, `Avvia_LaboratorioAI.bat` dice da quando è acceso e chiede se riavviarlo
  (Invio = sì; N = apri solo il browser).
- Casella Cliente più robusta: se manca il riquadro dei suggerimenti, Invio filtra lo stesso.
- Provato in Edge con finestra visibile e cache attiva (LaboratorioAI_Test): moduli caricati con `?v=`; suggerimenti con «hotel»;
  Invio = 274 clienti e riepilogo ridotto; dopo una modifica a un modulo un normale F5 carica la versione nuova. Aperte 12 pagine
  che importano moduli (Bilance, Taratura, Metodi, Controlli, Condizioni, Direzione…): tutti i file JavaScript con la versione,
  nessun errore.
- File: Web/Servizi/MappaModuliJs.cs (nuovo); Program.cs; Views/Shared/_Layout.cshtml; wwwroot/js/moduli/ricerca-cliente.js;
  Avvia_LaboratorioAI.ps1.

## 21/12/2026 — Analisi interne ed esterne: valori reali (Direzione)
Il Consuntivo per area non cambia. Pagina nuova nel menu **Direzione → «Analisi interne ed esterne: valori reali»**
(permesso `direzione.consulta`): i ricavi delle analisi divisi tra lavoro nostro e dei laboratori esterni secondo i metodi di ogni
controllo, con costi veri, margini e confronto con la divisione ANA/ANE di oggi. Definizione: docs/definizioni/definizione-analisi-interne-esterne.md.
- **Quota esterna di ogni controllo** = prezzo di listino dei metodi esterni ÷ prezzo di tutti i metodi, divisa per laboratorio;
  ricalcolata ogni notte da ArcLab (03:15, recupero all'avvio, pulsante «Ricalcola adesso»), con storico per data di validità.
  Correzione manuale con motivo e registro attività; decade quando cambiano i metodi del controllo (avviso nella pagina).
- **Ricavi**: voci del gruppo «Analisi» (Spettanze), stessi importi del Consuntivo, voce per voce. Ogni riga di fattura AZW → certificati
  → controllo → quota alla data del certificato; righe senza certificati con la quota media della voce, segnate «stimato».
- **Costi**: fatture dei laboratori (voce EST) per fornitore; costi interni = area Laboratorio senza EST. **Costo atteso** dal listino
  dei laboratori in ArcLab (LabEstMetodo), per laboratorio e mese: oggi quel listino è quasi vuoto.
- **Laboratori e fornitori**: abbinamento laboratorio ArcLab ↔ fornitore AZW, riempito una volta per nome all'avvio (22 righe,
  12 da verificare: IZS, White Lab/L.A.V., Protex, Omega e altri fornitori senza laboratorio ArcLab).
- Excel con 4 fogli (riepilogo, voci, laboratori, mesi). Guida «Analisi interne ed esterne».
- **Migrazione `QuoteEsterneControlli`** (applicata solo su LaboratorioAI_Test): tabelle nuove `dir.QuoteEsterneControlli`,
  `dir.QuoteEsterneControlliLab`, `dir.LaboratoriEsterniFornitori`. Nessuna tabella esistente cambia.
- ArcLab e AZW in sola lettura. 26 test nuovi (1233 superati). Provato in Edge su LaboratorioAI_Test: pagina 2025, Excel, elenco
  quote, correzione e ritiro della correzione sul controllo 3560, abbinamenti.
- File: Core/Entita/QuoteEsterne.cs, Core/Direzione/MotoreQuoteEsterne.cs, MotoreAnalisiInterneEsterne.cs (nuovi);
  Dati/LaboratorioAI/Configurazioni/ConfigurazioniDirezione.cs, ContestoLaboratorioAI.cs, Migrations/20261221164243_QuoteEsterneControlli;
  Web/Servizi/ServizioAnalisiInterneEsterne.cs, RicalcoloNotturnoQuoteEsterne.cs, Controllers/AnalisiInterneEsterneController.cs (nuovi);
  Views/Direzione/AnalisiInterneEsterne.cshtml, QuoteControlli.cshtml, QuotaControllo.cshtml, LaboratoriFornitori.cshtml,
  Views/Guide/_AnalisiInterneEsterne.cshtml (nuove); Program.cs; Navigazione/MenuApplicazione.cs, Guide.cs;
  tests/LaboratorioAI.Core.Tests/AnalisiInterneEsterneTest.cs; docs/definizioni/definizione-analisi-interne-esterne.md, LEGGIMI.md.

## 21/12/2026 — Analisi interne ed esterne: voce AND a Omega, verifiche sui laboratori in perdita
- **Voci tutte di un laboratorio**: nella pagina «Laboratori e fornitori» c'è la colonna «Voci tutte sue». Una voce AZW scritta lì
  è esterna al 100% e va tutta a quel laboratorio, senza guardare i certificati. Impostata una volta sola (con audit)
  **AND (analisi droghe) → Omega** (fornitore 0335, non è in ArcLab). Nella pagina, la voce AND è indicata come «Tutta esterna: Omega».
- Corretto: l'avviso «costi senza ricavi attribuiti» compare solo se il laboratorio non ha davvero ricavi.
- Nella pagina e nell'Excel, un fornitore compare una volta sola anche se ha nomi diversi nelle fatture e nell'abbinamento.
- IZS resta un gruppo unico finché Mirko non dice quale codice è di quale sede.
- Verifiche in sola lettura su CSA, Chelab, White Lab e Sicural (vedi definizione): la causa principale del margine negativo sono le
  righe ANE che citano il rapporto di prova del laboratorio esterno con il suo nome invece del certificato ArcLab.
- **Migrazione `VociLaboratoriEsterni`** (applicata solo su LaboratorioAI_Test): nuova colonna `VociAzw` (testo, facoltativa) in
  `dir.LaboratoriEsterniFornitori`. Nient'altro cambia.
- 1 test nuovo (1234 superati). Provato in Edge su LaboratorioAI_Test.
- File: Core/Entita/QuoteEsterne.cs, Core/Direzione/MotoreAnalisiInterneEsterne.cs; Dati/LaboratorioAI/Configurazioni/ConfigurazioniDirezione.cs,
  Migrations/20261221170725_VociLaboratoriEsterni; Web/Servizi/ServizioAnalisiInterneEsterne.cs, Controllers/AnalisiInterneEsterneController.cs;
  Views/Direzione/AnalisiInterneEsterne.cshtml, LaboratoriFornitori.cshtml; Views/Guide/_AnalisiInterneEsterne.cshtml;
  tests/LaboratorioAI.Core.Tests/AnalisiInterneEsterneTest.cs; docs/definizioni/definizione-analisi-interne-esterne.md.

## 21/12/2026 — Analisi interne ed esterne: righe attribuite dal nome del laboratorio
- Le righe di fattura senza certificati ArcLab che **nominano un laboratorio esterno** («Rif. rapporto di prova Gruppo CSA n. …»,
  «Epta Nord», «Istituto Italiano dei plastici»…) sono ora tutte esterne e tutte di quel laboratorio, per tutte le voci di analisi
  (anche AMB). Prima erano «stimate» e la loro parte esterna andava quasi tutta a EPTA. Nuova colonna «Dal nome del lab.» nella
  tabella per voce e nell'Excel. Le altre righe senza certificati (forfait) prendono la quota media delle sole righe con certificati.
- Effetto sul 2025: le righe attribuite dal nome pesano il 3,3% del fatturato delle voci di analisi (16% della voce ANE); lo stimato
  scende al 10,8%; il margine di CSA passa da −149% a −30%, Sicural da −9% a −1%. Chelab e White Lab restano negativi.
- Verifica dei controlli 4000, 4098, 4091 e 2732: la configurazione dei metodi in ArcLab è giusta, nessuna correzione da chiedere a Palomar.
- 6 test nuovi (1240 superati). Provato in Edge su LaboratorioAI_Test. Nessuna migrazione.
- File: Core/Direzione/MotoreQuoteEsterne.cs, MotoreAnalisiInterneEsterne.cs; Web/Controllers/AnalisiInterneEsterneController.cs;
  Views/Direzione/AnalisiInterneEsterne.cshtml; Views/Guide/_AnalisiInterneEsterne.cshtml;
  tests/LaboratorioAI.Core.Tests/AnalisiInterneEsterneTest.cs; docs/definizioni/definizione-analisi-interne-esterne.md.

## 21/12/2026 — Elenco dei certificati Chelab 2025 senza fattura (per l'amministrazione)
- Nuovo file **`docs/Chelab_certificati_2025_senza_fattura.xlsx`**: i 26 certificati del 2025 (su 34) con prove esterne Chelab
  il cui numero non compare in nessuna riga di vendita AZW (cercato fino al 17/12/2026). Colonne: certificato, data, data di
  ricevimento, commessa, cliente, controllo, prove esterne, «Esito verifica» e «Note» da compilare. Estratto in sola lettura da ArcLab e AZW.
- Sono 24 certificati di Gustrò (allergeni, controlli 4073 e 4074, ottobre 2025) e 2 di Spador (verde malachite, controllo 3934,
  gennaio 2025). Nelle note gli indizi trovati: per Gustrò le fatture «AT» del 2025 di consulenza sulla shelf life «ed analisi di
  laboratorio»; per Spador nessuna vendita fino alla riga ANA del 31/08/2026 «Rif. offerta dott. Zatterin».
- DM Europe: lasciata com'è (decisione di Mirko).
- Nessuna modifica al codice né al database.

## 22/12/2026 — Clienti per servizio: programma attività (richiesta di Lara Ergascov (con Laura Bonci))
- Nuova scheda **«Programma attività»**. Per ogni cliente e servizio:
  - il **ciclo ArcLab dell'anno**: data prevista = inizio del ciclo + durata della commessa, come lo scadenzario Access;
  - lo **stato preso da ArcLab**: da fare, chiuso da fatturare, fatturato;
  - le **attività** scritte in LaboratorioAI: sopralluoghi, riunione periodica, prova di evacuazione, altro, con stato da fare / svolta / annullata.
- In rosso: le attività e i cicli da fare con il mese passato.
- Filtri: anno, servizio, consulente (AZW), **responsabile della prestazione (ArcLab)**, cliente, stato, mese.
- **Contratto** per cliente e servizio:
  - sopralluoghi all'anno, scritti a mano (DurataPres non si usa);
  - riunione periodica e prova di evacuazione, solo se comprese nel contratto.
- **«Crea il programma dell'anno»** crea solo le attività che mancano.
- **«Copia il programma dell'anno precedente»** ora copia anche le attività.
- Nella scheda del cliente: **numero lavoratori** e **contatti**.
  - Ruoli: datore di lavoro, RLS, referente…
  - Mai all'AI. Si disattivano, non si cancellano.
  - I contatti ArcLab si vedono in sola lettura, con le sedi che hanno una commessa.
- **Cicli da verificare in ArcLab**: aperti con la data prevista di più di 12 mesi fa. Sono a parte, non in rosso.
  - C'è un Excel scaricabile, con la colonna «Fattura AZW dopo l'inizio del ciclo» (sì/no, senza importi).
  - Copia in `docs/Cicli_ArcLab_da_verificare.xlsx`: 1.012 cicli (890 sì, 122 no).
- Elenco: il **mese di lavorazione** è proposto da ArcLab (mese della data prevista). La tendina resta per correggerlo; anche nell'Excel.
- **Filtro Consulente**: con dei servizi spuntati, il cliente passa se il consulente segue uno qualsiasi dei suoi servizi.
  - Si vedono solo i servizi spuntati.
  - Esempio: Lara con «RSPP esterno» vede i suoi 31 clienti di Sicurezza dove l'RSPP lo fattura un collega.
- Guida: nuove voci «Programma attività», «Cicli da verificare» e «Perché i numeri sono diversi dallo scadenzario di Access».
- Import notturno: nuova copia in sola lettura dei cicli ArcLab (tabella Prestazioni).
  - Solo SELECT.
  - Cicli aperti più quelli degli ultimi 3 anni.
  - Controllo dell'80% come le altre copie.
- **Migrazione `ProgrammaAttivitaClienti`**, applicata solo su LaboratorioAI_Test.
  - 5 tabelle nuove nello schema `clienti`: `PrestazioniServizioArcLab`, `AttivitaProgramma`, `ImpostazioniServizioCliente`,
    `DatiClienti`, `ContattiClienti`.
  - Nessuna tabella esistente cambia.
- 6 test nuovi, 1 cambiato (1246 superati). Provato in Edge su LaboratorioAI_Test; i dati di prova sono stati annullati o disattivati.
- File:
  - Core: Entita/ProgrammaAttivita.cs, ClientiPerServizio/ProgrammaAttivita.cs, ClientiPerServizio/VistaPerCliente.cs.
  - Dati: Configurazioni/ConfigurazioniClientiPerServizio.cs, ContestoLaboratorioAI.cs, Provvigioni/ImportatoreAzw.cs,
    Migrations/20261222190153_ProgrammaAttivitaClienti.
  - Web:
    - Servizi/ServizioProgrammaAttivita.cs, ServizioClientiPerServizio.cs;
    - Controllers/ProgrammaAttivitaController.cs, ClientiPerServizioController.cs;
    - Program.cs;
    - Views/ClientiPerServizio/Index.cshtml, Views/Guide/_ClientiPerServizio.cshtml, Navigazione/Guide.cs;
    - wwwroot/js/moduli/clienti-programma.js, clienti-per-servizio.js.
  - tests: ProgrammaAttivitaTest.cs, ClientiPerServizioPiscineTest.cs.
  - docs: definizioni/definizione-clienti-per-servizio.md.

## 23/12/2026 — Clienti per servizio: lavoro per sede e correzioni (richiesta di Lara Ergascov (con Laura Bonci))
- **Una riga per cliente + sede + servizio** nell'Elenco e nel Programma attività, quando la sede è nota da ArcLab.
  - I servizi che risultano solo da AZW vanno sull'unica sede; con più sedi sono «sede non indicata».
  - Per i clienti con una sola sede non cambia niente di visibile.
  - La vista «una riga per cliente» diventa «una riga per cliente e sede».
  - Al 23/12/2026: 4.310 righe (erano 3.910), 2.166 sedi, 1.804 clienti.
- **Consulente per sede**: scelto a mano nel contratto, altrimenti il responsabile ArcLab dell'ultimo ciclo della sede, altrimenti AZW.
  - Il filtro consulente vale sulla sede: con Lara, di Raganelli escono le due sedi e solo la Sicurezza è sua.
- **Per sede** anche: contratto (sopralluoghi, riunione, prova di evacuazione), consulente di riferimento, attività, numero dei lavoratori.
- Filtro e colonna **«Sede»** nell'Elenco, nel Programma e negli Excel (colonna in fondo).
- **Mese della riga**: prima la prossima attività da fare, poi il mese scelto a mano (per cliente e servizio), poi il ciclo ArcLab da fare.
  - Se nessun ciclo è da fare: il mese dell'ultimo ciclo con «(fatturato)».
  - Prima Raganelli mostrava «settembre» anche con il ciclo da fare a dicembre.
- **Cicli nella cella**: incarico abbreviato («Gestione sicurezza», «DVR», «Planimetrie»…).
  - Per intero i cicli da fare e l'ultimo fatturato; gli altri sotto «+ N fatturati», che si apre al clic.
  - Tolti solo i doppioni identici: quelli di Raganelli erano DVR e Piano di emergenza con la stessa data.
- **Contatti ArcLab**: si vedono solo quelli con telefono, cellulare o email; i nomi finti («X X») diventano «(senza nome)».
- **Seconda migrazione `ProgrammaAttivitaPerSede`**, applicata solo su LaboratorioAI_Test (la prima resta com'è).
  - `ImpostazioniServizioCliente` → `ImpostazioniServizioSede` (con sede e `CodiceConsulenteRiferimento`).
  - `DatiClienti` → `DatiSedi` (con sede).
  - `AttivitaProgramma.IdInsediamento` obbligatoria: 0 = sede non indicata.
  - Le due tabelle vecchie si tolgono: su Test avevano solo i dati di prova azzerati; in produzione nascono vuote nella stessa pubblicazione.
- Guida e definizione (§12) aggiornate.
- 19 test nuovi (1265 superati). Provato in Edge su LaboratorioAI_Test con Lara su Raganelli, Cento Fiori e Hotel Nuovo Belvedere.
  I dati di prova sono stati annullati o azzerati.
- File:
  - Core: ClientiPerServizio/LavoroPerSede.cs (nuovo), ClientiPerServizio/MotoreClientiPerServizio.cs, Entita/ProgrammaAttivita.cs.
  - Dati: Configurazioni/ConfigurazioniClientiPerServizio.cs, ContestoLaboratorioAI.cs, Migrations/20261223114841_ProgrammaAttivitaPerSede.
  - Documenti: EsportatoreClientiPerServizio.cs.
  - Web:
    - Servizi/ServizioClientiPerServizio.cs, ServizioProgrammaAttivita.cs;
    - Controllers/ClientiPerServizioController.cs, ProgrammaAttivitaController.cs;
    - Views/ClientiPerServizio/Index.cshtml, Views/Guide/_ClientiPerServizio.cshtml;
    - wwwroot/js/moduli/clienti-per-servizio.js, clienti-programma.js.
  - tests: LavoroPerSedeTest.cs (nuovo).
  - docs: definizioni/definizione-clienti-per-servizio.md.

## 23/12/2026 — Clienti per servizio: tamponi compresi nel ciclo (chiarimento di Mirko su Prestazioni.DurataPres)
- `Prestazioni.DurataPres` è il **numero di tamponi** compresi nel ciclo, non i sopralluoghi. Non crea attività: i sopralluoghi restano a mano.
- Programma attività: il ciclo mostra **«tamponi compresi: N»** quando N è maggiore di zero.
- Excel dei cicli da verificare: nuova colonna **«Tamponi compresi»** in fondo (oggi vuota: nessun ciclo vecchio aperto ha i tamponi).
- Import notturno: la copia `PrestazioniServizioArcLab` legge anche DurataPres (solo SELECT). Al 23/12/2026: 499 cicli su 7.882, quasi tutti HACCP.
- **Terza migrazione `TamponiCompresiCicli`**, applicata solo su LaboratorioAI_Test: una colonna nuova `TamponiCompresi` (int, facoltativa)
  in `clienti.PrestazioniServizioArcLab`. Nessun'altra tabella cambia.
- Guida e definizione (§11.2, nuovo §12.7) aggiornate. Test: 1265 superati. Provato in Edge (IL MIO CASALE: «tamponi compresi: 6»).
- File:
  - Core: Entita/ProgrammaAttivita.cs, ClientiPerServizio/ProgrammaAttivita.cs (commento).
  - Dati: Provvigioni/ImportatoreAzw.cs, Migrations/20261223131238_TamponiCompresiCicli.
  - Web: Servizi/ServizioClientiPerServizio.cs, Servizi/ServizioProgrammaAttivita.cs, Views/Guide/_ClientiPerServizio.cshtml,
    wwwroot/js/moduli/clienti-programma.js.
  - docs: definizioni/definizione-clienti-per-servizio.md.

## 27/12/2026 — Portale: sicurezza di quello che c'è (tappa 1, prima parte; solo su Test, non pubblicato)
- **Vecchio accesso operatore «MAREA» con password spento.** Gli operatori entrano solo con Microsoft 365.
  - Il codice MAREA viene sempre rifiutato, anche se la credenziale è ancora impostata sul server; il tentativo resta in `portale.TentativiAccesso` («vecchio accesso operatore spento»).
  - Se la credenziale c'è ancora, all'avvio il log lo dice (senza il valore).
- **Ordini pubblicati: controllo dell'impronta a ogni scarico.** Se il PDF sul disco non ha più l'impronta SHA-256 registrata alla pubblicazione, non si consegna e il log lo segnala.
- **Limite di velocità generale** (limitatore di ASP.NET Core, per indirizzo IP reale inoltrato da Cloudflare), oltre il quale si risponde 429 «Troppe richieste in poco tempo: aspetta un minuto e riprova».
  - Limiti: 300 richieste al minuto per tutto; 20 per accesso, codici, password, /Firma, /Indica; 60 scarichi (PDF ed Excel).
  - Si cambiano con `Portale:RichiesteAlMinutoPerIp`, `AccessiAlMinutoPerIp`, `ScarichiAlMinutoPerIp`. I file statici e `/stato` non contano.
- **Codice di verifica dei browser nuovi**: le risposte all'email vanno a refertazione@mare-a.com (Reply-To; impostazione `Portale:RispondiA`).
  La verifica resta spenta di base (`Portale:VerificaBrowserNuovi`).
- Nessuna migrazione. 16 test nuovi (1281 superati). Provato sul portale di sviluppo: MAREA rifiutato, 429 dopo 20 tentativi di accesso in un minuto,
  codice via email deviato alla casella di sviluppo.
- File:
  - Core: PubblicazionePortale/LimiteVelocitaPortale.cs (nuovo).
  - Portale: Program.cs, appsettings.json (commento), Servizi/OpzioniPortale.cs, Servizi/ServizioAccessoPortale.cs, Servizi/ServizioOrdiniPortale.cs.
  - tests: LimiteVelocitaPortaleTest.cs (nuovo).

## 27/12/2026 — Portale: registro degli scarichi e accesso dei clienti senza email (tappa 1, seconda parte; solo su Test, non pubblicato)
- **Registro degli scarichi** (prova di consegna), tabella nuova `portale.ScarichiDocumenti`.
  - Ogni file del portale (documenti, offerte, Ordini di accettazione, **Excel della scheda Campioni**) viene registrato **prima** di essere consegnato.
  - Si registrano: chi (codice cliente, oppure operatore con la sua email 365), quando, indirizzo IP, browser, nome del file, dimensione, impronta SHA-256, esito (consegnato/rifiutato) e motivo.
  - Se la registrazione non riesce, il file non si consegna («Lo scarico non è disponibile in questo momento: riprova tra qualche minuto»).
  - Solo aggiunta: il trigger `TR_ScarichiDocumenti_SolaAggiunta` rifiuta modifiche e cancellazioni. Niente catena di impronte, per ora. Niente pulizia automatica (conservazione da decidere).
- **Clienti senza email** (con la verifica dei browser nuovi accesa): nuova impostazione `Portale:ClientiSenzaEmail`, «blocca» (valore di base) o «entra» (come prima).
  - Con «blocca»: chi non ha email in ArcLab non entra da un browser nuovo e vede «Per entrare da un nuovo browser serve un indirizzo email registrato presso MARE.A. Scrivi a refertazione@mare-a.com o chiama lo 0541 830442».
  - Con «blocca», anche se l'invio del codice non riesce non si entra: «Non siamo riusciti a inviare il codice di accesso: riprova tra qualche minuto».
  - Il tentativo resta in `portale.TentativiAccesso`.
- Il portale mostra il messaggio del server anche quando non riesce a scaricare l'Excel dei campioni o l'offerta (prima solo «Errore 503»).
- **Script `scripts\Imposta-SicurezzaPortale.ps1`**, sul modello di Imposta-CodicePortale.ps1.
  - Cambia solo `Portale:VerificaBrowserNuovi`, `Portale:ClientiSenzaEmail` e `Smtp:NomeMittente` nell'appsettings.Production.json del portale.
  - Mostra solo questi tre valori, fa una copia prima, controlla che il resto del file sia identico (altrimenti rimette la copia) e riavvia il portale con app_offline.htm.
  - Provato su un file finto, anche con le sezioni assenti.
- **Query `scripts\portale_senza_email.sql`** (sola lettura, da lanciare in SSMS sulla produzione): clienti entrati negli ultimi 6 mesi, quanti senza email e quanti con password personale.
- Guida «Pubblicazione nel portale»: nuove voci «Sapere chi ha scaricato un documento» e «Accesso dei clienti: codice via email dai browser nuovi».
- **Migrazione `RegistroScarichiPortale`**, applicata solo su LaboratorioAI_Test: una tabella nuova (`portale.ScarichiDocumenti`, 2 indici, trigger di sola aggiunta). Nessuna tabella esistente cambia.
- Provato sul portale di sviluppo:
  - Excel dei campioni e offerta registrati con l'impronta; documento non trovato registrato come rifiutato;
  - UPDATE e DELETE sul registro rifiutati dal trigger;
  - cliente senza email bloccato con il messaggio.
  - Test: 1281 superati (Core) e 162 (Tracciato).
- File:
  - Core: Entita/ScaricoDocumentoPortale.cs (nuovo), Modelli/ModelliPortale.cs.
  - Dati: ContestoLaboratorioAI.cs, Configurazioni/ConfigurazioneScaricoDocumentoPortale.cs (nuovo), Migrations/20261227125928_RegistroScarichiPortale.
  - Portale:
    - Program.cs, Servizi/ServizioRegistroScarichi.cs (nuovo), Servizi/ServizioAccessoPortale.cs, Servizi/OpzioniPortale.cs;
    - Controllers/AccessoController.cs, DocumentiController.cs, OfferteController.cs, OrdiniController.cs, CampioniController.cs;
    - wwwroot/js/portale.js.
  - Web: Views/Guide/_PubblicazionePortale.cshtml.
  - scripts: Imposta-SicurezzaPortale.ps1 (nuovo), portale_senza_email.sql (nuovo).

## 27/12/2026 — Pacchetti con vulnerabilità corretti (su .NET 8) e ramo «net10»
- Resta **.NET 8**: la tappa 1 della sicurezza del portale va in produzione prima, su .NET 8.
- **Vulnerabilità corrette senza cambiare framework:**
  - Microsoft.Identity.Web 2.19.1 → 3.16.1 (Web e Portale, accesso Microsoft 365; vulnerabilità moderata);
  - System.IO.Packaging 8.0.0 → 8.0.1 (Documenti; due vulnerabilità alte);
  - pacchetti indiretti bloccati alle versioni corrette in Dati e Tracciabilita.Dati: Microsoft.Extensions.Caching.Memory 8.0.1, System.Text.Json 8.0.6, Microsoft.Bcl.Cryptography 10.0.16, System.Security.Cryptography.Pkcs 10.0.16 (le ultime due funzionano anche con .NET 8).
  - `dotnet list package --vulnerable --include-transitive`: nessun pacchetto vulnerabile.
- **Passaggio a .NET 10** pronto e provato su Test nel **ramo git «net10»**, con un commit: tappa 1 + .NET 10 + `docs/Passaggio-NET10.md` (prove da fare e istruzioni per l'Hosting Bundle 10.0.16+).
  Si unisce a main quando l'amministratore della VM ha installato l'Hosting Bundle.
- Riprovato su .NET 8 con LaboratorioAI_Test:
  - test 1281 + 162 superati;
  - Portale: registro degli scarichi, codice via email deviato alla casella di sviluppo, cliente senza email bloccato, «MAREA» rifiutato;
  - Web: pagine, offerta e contratto in PDF;
  - nessun errore nei log.
- File: src/LaboratorioAI.Web/LaboratorioAI.Web.csproj, src/LaboratorioAI.Portale/LaboratorioAI.Portale.csproj, src/LaboratorioAI.Documenti/LaboratorioAI.Documenti.csproj,
  src/LaboratorioAI.Dati/LaboratorioAI.Dati.csproj, src/LaboratorioAI.Tracciabilita.Dati/LaboratorioAI.Tracciabilita.Dati.csproj, HANDOFF_LaboratorioAI.md (riga del runtime).

## 28/12/2026 — Ricette nutrizionali: nome breve dei file
- Il PDF del rapporto si salvava con un nome lunghissimo, con le stesse informazioni ripetute due volte.
  - Esempio di prima: «Rapporto_Nutrizionale_PIZZA_BASE_MARKET_BASKET_PA_R6_FROZEN_TO_AMBIENT_L23463_8_SERVING_PER_CONTAINER_1_4_CRUST__50G__20261228.pdf_ filename_=UTF-8''Rapporto_Nutrizionale_…pdf».
  - Due cause: il nome conteneva l'intera denominazione; la pagina leggeva male l'intestazione del file e prendeva anche la seconda forma del nome (`filename*=`).
- Ora il nome è «Ricetta_<nome ricetta>_<cliente>_<data>», es. «Ricetta_PIZZA_BASE_MARKET_BASKET_PA_R6_FROZEN_ALIMENTA_PRODUZIONI_20261228.pdf».
  - Ha solo lettere e cifre, senza accenti; il cliente perde la forma societaria (S.R.L., S.P.A. …) e non si ripete se è già nel nome.
  - Al massimo 80 caratteri: si accorcia prima il nome della ricetta, tra una parola e l'altra.
  - Vale per PDF, Word ed Excel del rapporto. Stessa regola per i pannelli USA e Canada («Nutrition_Facts_<nome>_<data>», «Valeur_Nutritive_<nome>_<data>»).
- Provato in Edge su LaboratorioAI_Test (rapporto PDF/Word/Excel e pannello USA); test 1289 superati.
- File: src/LaboratorioAI.Core/Modelli/NomeFileRicetta.cs (nuovo); src/LaboratorioAI.Documenti/GeneratoreRapportoNutrizionale.cs, EsportatoreRapportoNutrizionale.cs, GeneratoreEtichettaUsa.cs, GeneratoreEtichettaCanada.cs;
  src/LaboratorioAI.Web/wwwroot/js/moduli/ricette.js; src/LaboratorioAI.Web/Views/Guide/_Ricette.cshtml; tests/LaboratorioAI.Core.Tests/NomeFileRicettaTest.cs (nuovo). Nessuna migrazione.

## 28/12/2026 — Ricette nutrizionali: autore della ricetta
- **Elenco**: nuova colonna «Compilata da», con il nome di chi ha creato la ricetta; sotto compare «mod. Nome» se l'ultimo a modificarla è un'altra persona.
- **Scheda**: sotto il titolo compare «Compilata da X il gg/mm/aaaa · ultima modifica Y il gg/mm/aaaa», oppure «Autore non indicato (creata il …)».
- **Ricerca**: il testo libero trova anche il nome dell'autore o di chi ha modificato la ricetta. Nuovo menu «Autore», con le persone che hanno creato o modificato almeno una ricetta.
- Da ora ogni salvataggio registra chi crea la ricetta e chi la salva per ultimo.
- **Migrazione `AutoreRicette`** (applicata su LaboratorioAI_Test):
  - `nutri.Ricette` ha due colonne nuove, `IdUtenteCreazione` e `IdUtenteUltimaModifica`, collegate a `sec.Utenti` (senza cascata) e con un indice ciascuna;
  - le ricette esistenti si completano dal registro attività (`log.Audit`, «ricetta.salvata»), senza autori inventati:
    - autore = primo salvataggio registrato, solo se avvenuto entro 2 minuti dalla creazione;
    - ultima modifica = ultimo salvataggio registrato, solo se entro 2 minuti dall'ultima modifica;
    - le altre restano vuote = «non indicato».
  - Esito su Test: 3 ricette con l'autore recuperato e 3 «non indicato». Sono le ricette dal 12 al 14/08, salvate prima che il registro tracciasse le ricette (dal 27/08).
  - In produzione il recupero avviene da solo alla pubblicazione.
- Provato in Edge su Test: elenco, menu Autore (3 righe), ricerca «sviluppo» (3 righe), scheda; salvando una ricetta «non indicato» l'autore resta «non indicato» e l'ultima modifica diventa chi ha salvato. Test 1289 superati.
- File:
  - src/LaboratorioAI.Core/Entita/Ricetta.cs;
  - src/LaboratorioAI.Dati/LaboratorioAI/Configurazioni/ConfigurazioniNutrizionale.cs;
  - src/LaboratorioAI.Dati/Migrations/20261228175624_AutoreRicette (nuova) e lo snapshot;
  - src/LaboratorioAI.Web/Controllers/RicetteController.cs (elenco, ricerca, autori, scheda, salvataggio);
  - src/LaboratorioAI.Web/Views/Ricette/Index.cshtml; src/LaboratorioAI.Web/wwwroot/js/moduli/ricette.js; src/LaboratorioAI.Web/Views/Guide/_Ricette.cshtml.

## 29/12/2026 — Referti dei laboratori esterni, tappa 1 (arrivo e archivio)
- **Nuova pagina** «Referti dei lab esterni» (menu Ciclo analitico), con guida. Definizione: docs/definizioni/definizione-referti-laboratori-esterni.md.
  - Il programma legge le email dei laboratori esterni, riconosce il laboratorio dal **dominio del mittente** e salva email e PDF nell'archivio
    (`\SRVMAREA\marea\LaboratorioAI\RefertiEsterni\aaaa\mm\`), con l'impronta SHA-256. Stesso PDF arrivato due volte = «Duplicato», non salvato di nuovo.
  - Legge anche i referti firmati `.p7m` (pure in base64 o a più strati), le email inoltrate come allegato e i file `.msg` di Outlook.
  - Elenco dei referti con filtri; email senza PDF, con mittente non riconosciuto o non leggibili; caricamento a mano di un `.msg`/`.eml`.
  - Domini (o indirizzi precisi) dei mittenti e soglia di ritardo per ogni laboratorio, modificabili in pagina; salvando, le email non riconosciute si rileggono.
  - Annullamento di un referto con motivo obbligatorio e registro attività; nulla si cancella. Nessuna AI, ArcLab solo in lettura.
  - Per ora le email arrivano solo dalla **cartella di prova** (in sviluppo) o dal caricamento a mano. In produzione la lettura è spenta
    (`RefertiEsterni:Origine = Spento`) finché non c'è la casella condivisa (tappa 4). Abbinamento ai campioni: tappa 2.
- **Permesso nuovo `labesterni.referti`**, assegnato da solo al primo avvio (una volta, poi segnato in configurazione; aggiunge e non toglie):
  - ai ruoli Responsabile, Tecnico e Qualità, solo se contengono esclusivamente persone indicate da Mirko;
  - le altre persone indicate ricevono il ruolo nuovo **«Referti esterni»** (su Test: Ludovico Zatterin). Gli Amministratori hanno già tutto.
  - In produzione i ruoli possono essere diversi: l'esito dell'assegnazione è scritto nel log all'avvio.
- **Migrazione `RefertiEsterni`** (applicata su LaboratorioAI_Test): nuovo schema `esterni` con le tabelle `MessaggiPosta`, `Referti`,
  `AbbinamentiReferti`, `LettureCasella`; in `ContattiLaboratoriEsterni` due colonne nuove, `DominiMittente` e `GiorniSogliaRitardo`. Solo aggiunte.
- ALS in ArcLab si chiama «ALS Italia S.r.l»: è attivo ma senza righe metodo né campioni, quindi non compare ancora tra i laboratori.
- Documento per l'amministratore di Microsoft 365: docs/RefertiEsterni-Passaggi-Generoso.md (casella condivisa, regola di copia, app con lettura limitata a quella sola casella).
- Sistemato anche: due query dei dati iniziali usavano `array.Contains`, che EF Core 8 non traduce più con il compilatore nuovo; ora usano `List<>.Contains`.
- Provato in Edge su Test con email inventate (lettura, doppione, senza PDF, mittente sconosciuto poi riconosciuto, annullamento, apertura del PDF). Test 1306 superati.
- Librerie nuove in Dati: MsgReader 6.0.6 (file `.msg`) e OpenMcdf 3.4.0 (versione senza vulnerabilità note).
- File:
  - src/LaboratorioAI.Core/Costanti/Permessi.cs; src/LaboratorioAI.Core/Entita/RefertiEsterni.cs (nuovo), InviiLaboratoriEsterni.cs;
    src/LaboratorioAI.Core/LaboratoriEsterni/MittentiLaboratori.cs (nuovo);
  - src/LaboratorioAI.Dati/LaboratorioAI.Dati.csproj; RefertiEsterni/LettoreEmail.cs (nuovo); LaboratorioAI/ContestoLaboratorioAI.cs;
    Configurazioni/ConfigurazioniRefertiEsterni.cs (nuovo), ConfigurazioniInviiLaboratoriEsterni.cs; DatiIniziali/DatiIniziali.cs, ProfiliRuoli.cs;
    Migrations/20261229120552_RefertiEsterni (nuova) e lo snapshot;
  - src/LaboratorioAI.Web/Controllers/RefertiEsterniController.cs, Servizi/RefertiEsterni/ (nuovi), Views/RefertiEsterni/Index.cshtml,
    Views/Guide/_RefertiEsterni.cshtml, wwwroot/js/moduli/referti-esterni.js (nuovi); Navigazione/MenuApplicazione.cs, Guide.cs; Program.cs; appsettings.json;
  - tests/LaboratorioAI.Core.Tests/RefertiEsterniTest.cs (nuovo) e il .csproj dei test;
  - docs/definizioni/definizione-referti-laboratori-esterni.md (nuovo), docs/definizioni/LEGGIMI.md, docs/RefertiEsterni-Passaggi-Generoso.md (nuovo).

## 29/12/2026 — Pubblicazione nel portale: tolte le parentesi graffe a video
- In Impostazioni › Pubblicazione nel portale, ogni sezione mostrava una «{» isolata sopra «Clienti di prova» e una «}» dopo la ricerca dei clienti.
  Erano le graffe di un blocco di codice rimasto senza istruzione davanti, che la pagina scriveva come testo. Tolte; il resto della pagina non cambia.
- Provato in Edge su LaboratorioAI_Test: 5 sezioni, nessuna graffa nel testo, ricerca dei clienti di prova presente in tutte.
- File: src/LaboratorioAI.Web/Views/PubblicazionePortale/Index.cshtml. Nessuna migrazione.

## 29/12/2026 — Ordine di accettazione (Mod. Acc. 01): T° al prelievo, nome del file, email, impaginazione
Vale per il PDF del portale e per PDF e Word di LaboratorioAI (stesso generatore).
- **T° al prelievo**: nell'allegato tecnico, subito dopo «Data prelievo», c'è la riga «T° al prelievo» (es. «26 °C», «44,3 °C»).
  - Viene da ArcLab, campo `Campione.TempPrelievo` (numero), letto in sola lettura.
  - Se è vuoto: «Non comunicata dal Cliente».
  - Questo dato non entra nell'impronta degli Ordini già pubblicati, così nessun Ordine risulta «modificato dopo la pubblicazione».
- **Nome del file**: stessa regola delle Ricette (solo lettere e cifre, senza forma societaria, al massimo 80 caratteri),
  es. «Ordine_accettazione_11473_CBRE_GWS_TECHNICAL_DIVISION_20261202.pdf» (lotto, cliente, data di ricezione).
  - Prima: «20261202_OA_11473_179397_…».
  - Le versioni già pubblicate tengono il nome con cui sono state salvate.
  - Il titolo del PDF è uguale al nome del file.
- **Recapiti degli insediamenti**: colonna Email più larga (7 cm), un indirizzo per riga, senza spezzarlo a metà (prima «simone.maione@cbre. com»).
- **Impaginazione**: ogni campione (titolo, dati e analisi) resta sulla stessa pagina quando ci sta.
  - Se un campione è più lungo di una pagina (oltre 30 righe), restano insieme i dati con le prime analisi, e le ultime due righe tra loro.
  - Nel Word lo stesso con «mantieni con il successivo».
- Provato su LaboratorioAI_Test con il lotto CBRE 11473 (5 campioni) e il lotto 12000520 (12 campioni).
  - Ogni pagina comincia con un campione intero e le email sono intere.
  - Il lotto 12052 di oggi non è ancora nella copia di ArcLab usata in sviluppo.
- Test: OrdineAccettazioneCorrezioniTest (nuovo). 1315 test superati.
- File:
  - src/LaboratorioAI.Core/Modelli/ModelliOrdineAccettazione.cs; src/LaboratorioAI.Core/PubblicazionePortale/MotorePubblicazionePortale.cs;
  - src/LaboratorioAI.Dati/ArcLab/Repository/RepositoryOrdineAccettazione.cs;
  - src/LaboratorioAI.Documenti/GeneratoreOrdineAccettazione.cs, OrdineAccettazioneDocx.cs, RigheEmail.cs (nuovo);
  - src/LaboratorioAI.Web/Views/Guide/_OrdiniAccettazione.cshtml;
  - tests/LaboratorioAI.Core.Tests/OrdineAccettazioneCorrezioniTest.cs (nuovo).
- Nessuna migrazione. Da pubblicare sia LaboratorioAI sia il portale.

## 29/12/2026 — Ordine di accettazione (Mod. Acc. 01) allineato alle Condizioni Generali Rev. 19
Vale per il PDF del portale e per PDF e Word di LaboratorioAI.
- **Offerta di riferimento (art. 14.1)** (cambiato il 30/12, vedi la voce dopo): sotto i totali «Offerta di riferimento: n. 447 del 01/01/2026».
  - Numero = `commessa.NContratto`, data = `commessa.DataCommessa` (ArcLab, sola lettura): nelle commesse i campi dell'offerta (DataPrev, IdPreventivo, DocPrevRif) sono sempre vuoti.
  - Senza numero: «Prezzi da All. 1 Offerta analisi di laboratorio».
- **Comunicazione anticipata dei fuori limite (art. 7.3)**: la riga compare solo nei campioni con almeno una prova in subappalto.
- **Prelievo (art. 1.8)**: «unità, punti, quantità, modalità e momento del prelievo»; con almeno un campione di acqua (matrice che contiene «acqu»)
  dopo «modalità» si aggiunge «(per le acque, pre o post flussaggio)».
  - In ArcLab non c'è un campo per il flussaggio (ci sono solo «Calda/Fredda» e la tecnica IO 7/0x): nell'allegato tecnico non è stata aggiunta nessuna riga.
- **Autocontrollo (art. 7.2)**: nel paragrafo «Verifica dell'Ordine» le frasi sull'autocontrollo sono sostituite dal nuovo testo (si dichiara solo alla Consegna).
- **Avviso sulle nuove Condizioni (art. 3.2)**: facoltativo, spento di base. Quattro voci nuove in Impostazioni documenti
  (`OrdineAccettazione.AvvisoCondizioni.Attivo`, `.Revisione`, `.Dal`, `.Fino`), nella tabella `app.Configurazioni`; compare fino all'ultimo giorno indicato.
- Portale, pubblicazione e anteprima leggono revisione, modulo e avviso dallo stesso punto (`ImpostazioniOrdineAccettazione`, nuovo).
  Il 29/12 l'anteprima richiamava ancora la revisione di Impostazioni documenti; dal 30/12 segue la regola del portale (vedi la voce dopo).
- I dati nuovi non entrano nell'impronta: gli Ordini già pubblicati non risultano «modificati».
- Provato su LaboratorioAI_Test (PDF e Word): 11473 CBRE (acque, senza subappalto), 11446 (spezie, tutti in subappalto), 11443 (carne, senza subappalto),
  11567 (acqua in subappalto), 12000520. Flussaggio solo nei lotti con acque; comunicazione anticipata solo con subappalto; avviso acceso e rispento.
- Test: OrdineAccettazioneCondizioniRev19Test (nuovo). 1329 test superati.
- File:
  - src/LaboratorioAI.Core/Modelli/ModelliOrdineAccettazione.cs, AvvisoCondizioni.cs (nuovo); src/LaboratorioAI.Core/PubblicazionePortale/MotorePubblicazionePortale.cs;
  - src/LaboratorioAI.Dati/ArcLab/Repository/RepositoryOrdineAccettazione.cs; src/LaboratorioAI.Dati/OrdiniAccettazione/ImpostazioniOrdineAccettazione.cs (nuovo);
  - src/LaboratorioAI.Documenti/GeneratoreOrdineAccettazione.cs, OrdineAccettazioneDocx.cs, TestiCondizioniAccettazione.cs;
  - src/LaboratorioAI.Portale/Servizi/ServizioOrdiniPortale.cs; src/LaboratorioAI.Web/Servizi/ServizioPubblicazioneOrdini.cs;
  - src/LaboratorioAI.Web/Controllers/ImpostazioniController.cs, OrdiniAccettazioneController.cs; src/LaboratorioAI.Web/Views/Guide/_OrdiniAccettazione.cshtml;
  - tests/LaboratorioAI.Core.Tests/OrdineAccettazioneCondizioniRev19Test.cs (nuovo).
- Nessuna migrazione. Da pubblicare sia LaboratorioAI sia il portale.

## 30/12/2026 — Condizioni e firme: data di entrata in vigore delle revisioni pubblicate; Ordine di accettazione: revisione e prezzi
- **Condizioni e firme**: nella scheda di una revisione pubblicata, l'Amministratore può mettere o togliere la data di entrata in vigore
  (pulsante «Cambia data di entrata in vigore», con conferma e motivo obbligatorio).
  - Registrato nel registro attività (`condizioni.revisione.vigore`) e nel registro delle evidenze (`revisione.vigore`), con data prima, data dopo e motivo.
  - PDF, clausole e impronta non cambiano. Serve per togliere la data alla Rev. 19 in produzione finché non è sul sito, e rimetterla dopo.
  - «Salva bozza» ora rifiuta le date con l'anno non scritto per intero (era il caso della «Rev. 20» di Test, con l'anno 0026).
- **Ordine di accettazione**:
  - l'anteprima di LaboratorioAI segue la stessa regola del portale: revisione da «Condizioni e firme» in vigore alla data di ricezione del lotto, poi l'impostazione;
  - sotto i totali sempre «Prezzi da All. 1 Offerta analisi di laboratorio»: tolti numero contratto e data della commessa (non si leggono più da ArcLab).
- **Test (LaboratorioAI_Test)**: alla «Rev. 20 del 30/11/26» è stata tolta la data 10/12/0026 con il comando nuovo (ha richieste di approvazione, quindi non si poteva ritirare).
- Provato su LaboratorioAI_Test:
  - comando nella pagina (data tolta e rimessa alla Rev. 19 di prova, registro attività controllato);
  - anteprima PDF e Word del lotto 11473: Rev. 18 senza data, Rev. 19 con la data;
  - portale: lotto 11473 pubblicato, scaricato dal portale come operatore (stesso testo dell'anteprima) e ritirato (resta nello storico delle pubblicazioni di Test);
  - lotto 11443: «Prezzi da All. 1», niente flussaggio.
- Test: OrdineAccettazioneCondizioniRev19Test aggiornato. 1328 test superati.
- File:
  - src/LaboratorioAI.Web/Controllers/CondizioniController.cs, wwwroot/js/moduli/condizioni.js, Views/Condizioni/Index.cshtml, Views/Guide/_Condizioni.cshtml;
  - src/LaboratorioAI.Web/Controllers/OrdiniAccettazioneController.cs; src/LaboratorioAI.Dati/OrdiniAccettazione/ImpostazioniOrdineAccettazione.cs;
  - src/LaboratorioAI.Core/Modelli/ModelliOrdineAccettazione.cs; src/LaboratorioAI.Core/PubblicazionePortale/MotorePubblicazionePortale.cs;
  - src/LaboratorioAI.Dati/ArcLab/Repository/RepositoryOrdineAccettazione.cs; src/LaboratorioAI.Documenti/GeneratoreOrdineAccettazione.cs, OrdineAccettazioneDocx.cs;
  - src/LaboratorioAI.Web/Views/Guide/_OrdiniAccettazione.cshtml; tests/LaboratorioAI.Core.Tests/OrdineAccettazioneCondizioniRev19Test.cs.
- Nessuna migrazione. Da pubblicare sia LaboratorioAI sia il portale.

## 30/12/2026 — Invio campioni ai laboratori esterni: ricerca per cliente e periodo, con Excel
Richiesta di Mirko. Nella pagina **Invio campioni ai laboratori esterni** c'è un riquadro nuovo, **«Cerca negli invii: per cliente e periodo»**.
- **Cliente**: la casella condivisa delle altre pagine (`ricerca-cliente.js`, stesso motore di «Codice cliente portale»):
  pezzi di parole in qualunque ordine, ragione sociale, sede, comune, P.IVA, C.F., codice. Scelto un suggerimento si filtra quel
  cliente; con Invio senza scelta la ricerca vale come testo.
- **Periodo** dal/al, con le scorciatoie «Ultimo mese», «Ultimi 3 mesi», «Anno in corso» (sempre fino a oggi). Poi laboratorio (tutti o uno) e stato.
- **Vale per tutti**: inviati per e-mail, segnati a mano (anche annullati), arretrati e da inviare.
  - Per inviati e segnati a mano conta la data di invio.
  - Da inviare e arretrati non hanno una data di invio: conta la data di analisi. Sono le prove in attesa in ArcLab mai inviate a quel laboratorio.
    «Arretrato» = data di analisi prima di ieri.
- **Esporta in Excel** quello che si vede con i filtri: campione, cliente, sede, laboratorio, prove, data di invio, stato, più la data di analisi.
  Nella pagina al massimo 2000 righe; l'Excel le ha tutte. L'esportazione è nel registro attività (`labesterni.storico.excel`).
- La parte di invio (ricerca per data di analisi, Excel per il laboratorio, e-mail) non cambia.
- **ArcLab** in sola lettura: due SELECT nuove con cliente e sede separati. Cliente e sede si prendono dalla commessa o, se manca, dal contatto.
- Provato su LaboratorioAI_Test, in Edge:
  - «i.c.i» propone per primo I.C.I. INDUSTRIA CONSERVIERA ITTICA S.R.L. (Gradara);
  - scelto il cliente, ultimo mese: 17 campioni, tutti arretrati (su Test quasi nessun invio è registrato); 3 mesi 17, anno in corso 22;
  - stesso risultato cercando «gradara ici», la P.IVA o il codice AIS054; «i.c.i» premendo Invio trova anche altri clienti con «ici» nel nome
    (es. PANIFICIO), come nelle altre pagine;
  - i 10 campioni inviati per e-mail il 06/11 e la segnatura annullata del 15/12 escono con stato, sede e prove giuste;
  - l'Excel ha le stesse 17 righe.
- Test: StoricoInviiCampioniTest (nuovo, 15 casi). 1343 test superati.
- File:
  - src/LaboratorioAI.Core/LaboratoriEsterni/StoricoInviiCampioni.cs (nuovo), Modelli/ModelliLaboratoriEsterni.cs, Repository/IRepositoryLaboratoriEsterni.cs;
  - src/LaboratorioAI.Dati/ArcLab/Repository/RepositoryLaboratoriEsterni.cs; src/LaboratorioAI.Documenti/EsportatoreStoricoInviiEsterni.cs (nuovo);
  - src/LaboratorioAI.Web/Controllers/InviiLaboratoriEsterniController.cs, Views/InviiLaboratoriEsterni/Index.cshtml;
  - wwwroot/js/moduli/invii-lab-esterni.js, ricerca-cliente.js (indirizzo dei suggerimenti configurabile); Views/Guide/_InviiLaboratoriEsterni.cshtml;
  - tests/LaboratorioAI.Core.Tests/StoricoInviiCampioniTest.cs (nuovo).
- Nessuna migrazione, nessun permesso nuovo (vale `labesterni.invio`).

## 31/12/2026 — Invio campioni ai laboratori esterni: ricerca con gli esitati senza invio registrato e casella «Campione / lotto»
Segnalazione di Mirko: nella ricerca (I.C.I., dal 01/12 al 31/12/2026) mancava il campione 11811/01 (vongole sgusciate, lotto c6/214, «Ceneri insolubili in HCl» in subappalto).
- **Perché mancava** (controllato in ArcLab, sola lettura):
  - il «laboratorio n° 13 elenco regionale Veneto» è **EPTA NORD Srl** (Conselve PD): la frase è quella del laboratorio in ArcLab. È attivo, ha la Frase,
    quindi si può scegliere nella pagina. La riga del metodo «Ceneri insolubili EPTA» ha il laboratorio esterno;
  - la ricerca usa la **data di analisi** di ArcLab (ricezione + ritardo analisi = 14/12/2026), non le date reali di prova 16-18/12: era dentro il periodo;
  - la causa vera: la ricerca del 30/12 mostrava solo i campioni con un invio registrato in LaboratorioAI, oppure ancora in attesa (non certificati, prova non esitata).
    11811/01 non ha un invio registrato (è partito per altra strada) e il 30/12 la prova è stata esitata e il campione certificato (rapporto 11811-01-27A26):
    da quel momento spariva dalla ricerca;
  - su Test lo vedevo ancora come «arretrato» perché l'app di sviluppo legge una copia locale di ArcLab aggiornata al 18/12, dove il campione non è ancora certificato.
- **Correzione**: la ricerca legge da ArcLab tutte le prove dei laboratori esterni nel periodo, anche quelle già esitate o con il campione certificato
  (escluse solo le «escluse dal rapporto»). Quelle mai registrate come inviate a quel laboratorio compaiono con lo stato nuovo **«Esitato, invio non registrato»**,
  che si può anche scegliere come filtro.
- **Casella «Campione / lotto»**:
  - 11811 = tutti i campioni 11811/xx;
  - 11811/01 (o 11811/1) = quel campione;
  - altrimenti parole della descrizione, in qualunque ordine e senza badare a maiuscole o punteggiatura (es. «c6/214», «vongole sgusciate»).
  - Vale dentro il periodo scelto: il numero di accettazione si ripete negli anni (11811/01 esiste anche nel 2008).
- La descrizione del campione ora si vede sotto il numero e c'è anche nell'Excel (colonna «Descrizione»).
- **Quanti altri erano esclusi per lo stesso motivo**: prova su Test con l'ArcLab vero, ultimi 3 mesi (30/09–31/12/2026).
  Sono **465 campioni** «esitati, invio non registrato»: SICURAL 228, EPTA NORD 227, Centro Ricerche Marine 8, Chelab 1, Agribiosearch 1.
  Solo I.C.I. a dicembre: 8 su 23.
  Il registro degli invii di Test ha solo l'invio del 06/11, quindi in produzione il numero è più basso di quelli registrati lì:
  per vederlo, in produzione scegli «Ultimi 3 mesi» e lo stato «esitati, invio non registrato».
- Provato su LaboratorioAI_Test, con l'app avviata per la prova sull'ArcLab vero in sola lettura (come la produzione):
  - I.C.I. 01/12–31/12: 11811/01 compare come «Esitato, invio non registrato», laboratorio EPTA NORD Srl, analisi 14/12/2026;
  - «11811», «11811/01», «c6/214» trovano solo quel campione, anche in Edge;
  - l'Excel ha la riga con la descrizione;
  - ultimi 3 mesi senza filtri: 521 righe in meno di un secondo.
- Test: StoricoInviiCampioniTest aggiornato (esitati senza invio, filtro campione). 1360 test superati.
- File:
  - src/LaboratorioAI.Core/LaboratoriEsterni/StoricoInviiCampioni.cs, Modelli/ModelliLaboratoriEsterni.cs, Repository/IRepositoryLaboratoriEsterni.cs;
  - src/LaboratorioAI.Dati/ArcLab/Repository/RepositoryLaboratoriEsterni.cs; src/LaboratorioAI.Documenti/EsportatoreStoricoInviiEsterni.cs;
  - src/LaboratorioAI.Web/Controllers/InviiLaboratoriEsterniController.cs, Views/InviiLaboratoriEsterni/Index.cshtml, wwwroot/js/moduli/invii-lab-esterni.js;
  - Views/Guide/_InviiLaboratoriEsterni.cshtml; tests/LaboratorioAI.Core.Tests/StoricoInviiCampioniTest.cs.
- Nessuna migrazione, nessun permesso nuovo.
