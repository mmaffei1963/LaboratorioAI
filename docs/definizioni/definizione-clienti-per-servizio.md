# Clienti per servizio — definizione (16/12/2026)

Decisioni di Mirko del 16/12/2026 sulla richiesta di Selene. L'analisi con i dati, i conteggi e le alternative scartate
è in `analisi-clienti-per-servizio.md`: questa definizione prevale dove le due dicono cose diverse.

**Scopo:** una pagina «Clienti per servizio» per trovare i clienti per servizio acquistato, chi esegue il lavoro,
responsabile del cliente e macrosettore di attività, ed esportare l'elenco in Excel (base per circolari mirate).

**Regole fisse:** ArcLab e AZW **solo lettura** (solo SELECT; AZW tramite l'import notturno già esistente). Nessuna
email inviata dalla funzione. Prove solo su `LaboratorioAI_Test`.

## 1. Macrocategorie di servizio

Otto, fisse nel codice: **Legionella, Piscine, Formazione, Sicurezza, RSPP esterno, HACCP, Privacy, Ambiente**
(Piscine aggiunta il 19/12/2026, richiesta di Selene approvata da Mirko; RSPP esterno aggiunta il 21/12/2026, vedi §9.1).

- **Laboratorio escluso sempre**: commesse ArcLab con `IdTipoCommessa = 3` e righe di fattura AZW con voci di
  laboratorio. Nessuna macrocategoria «Analisi». **Legionella = solo consulenza** (non i campioni).
- ~~**Manuale piscine** … va in **Legionella**~~ (fino al 18/12/2026).
- **Piscine** (gestione piscine, Decreto Piscine; dal 19/12/2026): Tipi_Incarico **117** «Manuale autocontrollo Piscine»,
  voce AZW **MAP**, voci **AT**, **ATR** e **HAC** con «piscin» nella descrizione, parola **«piscin»** (commesse senza tipo e
  righe senza voce). Legionella resta: tipi 115-116, AT/ATR con «legionell», parola «legionell».
  Al 19/12/2026, in 24 mesi: 74 clienti in Piscine, di cui 8 non più in Legionella e 66 in tutte e due.
  Nessuna riga con voce 626/RSP contiene «piscin» (verificato su 48 mesi): nessuna regola per i DVR piscine.
- Sul database già in uso, gli abbinamenti si aggiornano **una sola volta alla pubblicazione**
  (`AggiornamentoAbbinamentiPiscine`): solo le righe ancora come nei valori iniziali, nessuna cancellazione, audit
  prima/dopo, riepilogo nel log.

### 1.1 Abbinamento alla macrocategoria (tabella modificabile dalla pagina)

Ogni riga dell'abbinamento ha: tipo (**tipo incarico ArcLab**, **voce AZW**, **centro di costo AZW**, **parola**), valore,
eventuale parola che deve comparire nella descrizione, macrocategoria oppure **Esclusa** (laboratorio). Righe attive o
disattivate, mai cancellate; ogni modifica nell'audit. Valori iniziali:

| Tipo | Valore | Condizione | Macrocategoria |
|---|---|---|---|
| tipo incarico | 93–111 | | Sicurezza |
| tipo incarico | 112–114 | | HACCP |
| tipo incarico | 115–117 | | Legionella |
| tipo incarico | 118–119 | | Esclusa |
| tipo incarico | 120–123 | | Ambiente |
| tipo incarico | 124–125 | | Privacy |
| tipo incarico | 126–183 | | Formazione |
| centro AZW | FOR, FON | | Formazione |
| voce AZW | F62, FHA, FON, CFG, FSM, FPS, FOA, OHA, O62, OAN, CBA, CAA, SFU, HFU | | Formazione |
| voce AZW | ANA, ANE, AMB, LEV, LEC, LEG, LEB, LEP, LPR, LBA, AND, ANR, TAR, TSO, TGA, VFI, PRO | | Esclusa |
| voce AZW | 626, RSP | | Sicurezza |
| voce AZW | HAC | | HACCP |
| voce AZW | MAP | | Legionella |
| voce AZW | AT, ATR | descrizione con «legionell» o «piscin» | Legionella |
| voce AZW | AT, ATR | altrimenti | HACCP |
| voce AZW | RIF | | Ambiente |
| voce AZW | PRY | | Privacy |
| parola | legionell, piscin | | Legionella |
| parola | videosorv, telecamer, GPS, privacy, GDPR | | Privacy |
| parola | rifiut, scarich, MUD | | Ambiente |
| parola | HACCP, autocontrol, igien | | HACCP |
| parola | DUVRI, emergenza, planimetr, valutazione rischi, rumore, fonometr, vibrazion, malattia professionale, POS, 81/08, RSPP | | Sicurezza |
| parola | corso, formazione, attestat | | Formazione |

Ordine di applicazione:
- **Commessa ArcLab**: tipo incarico (collegato per testo, `commessa.DescrIncarico = Tipi_Incarico.DescrIncarico`); se la
  descrizione è scritta a mano, le parole. Commesse tipo 4 (formazione) → Formazione.
- **Riga di fattura AZW**: centro di costo, poi voce (con la sua condizione sulla descrizione), poi, per le righe senza
  voce, le parole.
- Ciò che resta senza macrocategoria compare in un elenco «da abbinare» nella pagina.
- `cons.VociIncarico` resta com'è (serve ai rapportini e a Clienti da seguire): la nuova tabella è separata.

## 2. Periodo e servizi attivi

- Periodo scelto dalla pagina: **12, 24, 36 o 48 mesi, predefinito 24**. Vale per le fatture AZW e per le prestazioni.
- **Commessa ArcLab attiva** (consulenza e formazione, tipi 4 e 5) se:
  1. `DataCommessa` presente (le commesse segnaposto senza data non contano);
  2. `Chiuso` diverso da 1 e `DataScadenzaInc` vuota o non passata;
  3. cliente `Clienti.Attivo = 1` e sede `Insediamento.NonInUso` diverso da 1;
  4. attività nel periodo: ultima prestazione (`Prestazioni.DataFattura`, se no `DataFinePres`, se no `DataInizioPres`)
     nel periodo, oppure `DataCommessa` nel periodo, oppure una fattura AZW della stessa macrocategoria allo stesso
     cliente nel periodo.
- **Servizio del cliente** in una macrocategoria = almeno una commessa ArcLab attiva **oppure** righe di fattura AZW
  (fatture FE, importo diverso da zero) nel periodo. Il cliente deve essere attivo in ArcLab con almeno una sede attiva;
  collegamento ArcLab ↔ AZW: `Clienti.CODContabilita` = codice cliente AZW.
- La pagina segnala le incongruenze: commessa attiva ma nessuna fattura nel periodo; fatture senza commessa attiva.

## 3. Consulente e responsabile del cliente (zona AZW)

Nomi nella pagina dal 19/12/2026: «Chi esegue il lavoro» → **«Consulente»**; «Responsabile» → **«Responsabile del cliente
(zona AZW)»** (filtri, colonne, Excel, guida).

- **Consulente** (prima «chi esegue») = COMMESSA AZW delle righe di fattura del periodo per quella macrocategoria (nome da COMMESSE AZW); se
  la riga non ce l'ha, quella della contabilità analitica dello stesso documento (stesso centro se unica, se no del
  documento se unica), come nella Ricerca documenti AZW. Più commesse: tutte, prima quella con più righe.
- **Formazione**: il consulente è sempre **«Ufficio formazione»**.
- **Nome da mostrare** (dal 19/12/2026): tabella `clienti.NomiConsulenti` (commessa AZW → nome, «non è un consulente»,
  attivo), modificabile dalla scheda «Consulenti»; AZW resta in sola lettura. Nome vuoto o riga disattivata = nome AZW.
  Commesse con lo stesso nome = un solo consulente nel filtro (es. GIANLU e REMEDI = «Remedia Gianluca»).
  «Non è un consulente» (commerciali LUDO, ZATT, ANDREA; campionatore BUSCAG; laboratorio CHIARA, PRE): non è nel
  filtro Consulente; se un servizio ha solo loro, la cella dice «nessun consulente». Il nome vale anche in Ricerca
  documenti AZW («chi ha fatto il lavoro»). Nomi iniziali dati da Mirko, inseriti una volta sola alla pubblicazione con audit.
- **Responsabile del cliente** = ZONA AZW attuale del cliente, con il nome da Amministrazione → Responsabili clienti.
  Mostrato per tutte le macrocategorie.

## 4. Macrosettori e settori

Due livelli, elenco **modificabile dalla pagina** (nomi, ordine, parole per le regole, attivo/disattivato; mai
cancellazioni). I settori sono collegati, dove c'è, al pacchetto di consulenza.

| Macrosettore | Settori (pacchetti di consulenza) |
|---|---|
| Strutture ricettive | Albergo; Albergo con legionella |
| Stabilimenti balneari | Stabilimento balneare CON spiaggia + bar; Stabilimento balneare SOLO spiaggia |
| Ristoranti, bar e gastronomie | Ristorante; Bar; Gastronomia; Piadineria, pizzerie d'asporto-kebab; Gelateria; Pasticceria; Forno |
| Produzione alimentare | (nuovo: industrie e laboratori alimentari; nessun pacchetto) |
| Commercio alimentare | Pescheria; PICCOLO alimentari; Supermercato |
| Estetiste e parrucchieri | Estetista; Parrucchiera |
| Studi dentistici | Dentista; Laboratorio odontotecnico |
| Aziende agricole | Azienda agricola |
| Uffici | Ufficio |
| Magazzini e logistica | (nessun pacchetto) |
| Artigiani | Falegnameria; Piccola tappezzeria |
| Sport e associazioni | A.s.d. o s.s.d. |
| Altro | Toelettatore cani e gatti; tutto ciò che non rientra |

«Base» non è un settore. Un pacchetto nuovo, finché non è abbinato, compare come «settore da abbinare».

**Per cliente:** un macrosettore **principale** (con settore facoltativo) e, se serve, altri macrosettori aggiuntivi.
Ogni scelta ha origine (Regole, AI, Manuale), stato (proposta o confermata), chi ha confermato e quando; audit per
proposta, conferma, modifica e disattivazione. Solo i confermati valgono nei filtri (le proposte si vedono a parte).

**Proposta:**
1. **Regole** (gratis): parole del settore/macrosettore nella ragione sociale o nel nome delle sedi (es. hotel, albergo,
   bagno, ristorante, pizzeria, parrucch, estetic, dentist, odontoiatr, soc. agr.), poi pacchetto dell'ultimo preventivo
   di consulenza del cliente.
2. **AI a lotti** per i clienti rimasti (stesso meccanismo dei titoli dei controlli), con **costo stimato mostrato prima
   dell'invio** e conferma. Dati inviati: solo aziendali (ragione sociale, nomi e città delle sedi, macrocategorie,
   descrizioni degli incarichi, pacchetto del preventivo); niente nomi di persone, email o importi. Risposta: macrosettore
   e settore dall'elenco chiuso, sicurezza (alta/media/bassa), motivazione di una riga.
3. **Conferma umana** sempre: «Conferma i selezionati», «Modifica e conferma», filtro per sicurezza e per origine.

## 5. La pagina «Clienti per servizio»

- **Filtri:** ragione sociale o P.IVA; macrocategoria (una o più); **servizio mancante** (il cliente non ha quel servizio,
  es. Sicurezza sì e Privacy no; dal 19/12/2026); **consulente** (dal 19/12/2026: escono i clienti in cui segue almeno un
  servizio, con TUTTI i loro servizi, anche di altri consulenti; i suoi sono evidenziati); casella **«solo i servizi del
  consulente»** (dal 19/12/2026, spenta di default, attiva solo con un consulente scelto): solo le righe che segue lui; nella
  vista per cliente i servizi di altri consulenti mostrano «·» (diverso da «—» = servizio assente); vale anche per l'Excel; responsabile del cliente (zona AZW);
  macrosettore/settore (principale o anche aggiuntivi); provincia e comune della sede; periodo 12/24/36/48 mesi
  (predefinito 24); solo clienti con email utilizzabile.
- **Vista per cliente** (dal 19/12/2026, accanto all'elenco): una riga per cliente, una colonna per servizio (Legionella,
  Piscine, Formazione, Sicurezza, HACCP, Privacy, Ambiente); in ogni cella il consulente e la data più recente tra ultima
  fattura e ultima attività ArcLab, «—» se il servizio manca. Ordine per ragione sociale o **attività più recente prima**
  (con il filtro Settore: il cliente simile elaborato più di recente). Anche in Excel.
- **Elenco:** una riga per cliente e macrocategoria: ragione sociale, P.IVA, sedi attive (indirizzo), contatti, chi esegue,
  responsabile del cliente, data dell'ultima fattura o prestazione, incongruenze, macrosettore principale (e aggiuntivi),
  email da usare.
- **Email da usare:** email del cliente in ArcLab, delle sedi attive e dell'anagrafica AZW; tolte le PEC (campo PEC AZW
  non usato; scartati indirizzi PEC: «pec», legalmail, postacert, arubapec, cert.) e gli indirizzi malformati; senza
  doppioni.
- Schede: Elenco · Macrosettori dei clienti (proposte e conferme, invio AI) · Abbinamenti (macrocategorie) ·
  Consulenti (dal 19/12/2026) · Macrosettori e settori.
- **Esportazione Excel** dell'elenco filtrato: una riga per cliente e macrocategoria, con la colonna «email da usare».
- Guida della pagina (Navigazione/Guide.cs + vista).

## 6. Dati e import notturno

- ArcLab (solo SELECT) letto **nello stesso import notturno di AZW**: clienti, sedi (con email e «non in uso»), contatti,
  commesse di consulenza e formazione con data (tipo incarico, date, chiuso, scadenza) con la data dell'ultima prestazione.
  Tabelle di lavoro riscritte a ogni import, come quelle di Clienti da seguire.
- AZW: già importato (righe di fattura con voce, centro e commessa; contabilità analitica; COMMESSE; anagrafica con zona).
- Il calcolo dei servizi (regole delle §1–3) è un motore puro in Core, con i test.

### 6.1 Precisazioni di Mirko all'ok della migrazione (16/12/2026)
- Import delle copie ArcLab: se una lettura fallisce o è incompleta (meno dell'80% delle righe della notte prima) quella
  tabella non si svuota, restano i dati della notte prima; l'errore va nel log e la pagina mostra «dati aggiornati al …».
- I contatti (`clienti.ContattiArcLab`) servono solo alla pagina e all'Excel: **mai** all'AI.
- Copertura per i 48 mesi (verificata il 16/12/2026): fatture AZW dal 10/01/2019, coperte; prestazioni di consulenza in ArcLab
  registrate con regolarità solo da marzo 2023 (prima poche decine al mese). La pagina lo mostra quando il periodo inizia prima.

## 7. Permesso

Permesso nuovo (es. `clienti.perservizio`, «Clienti per servizio»: consultazione, esportazione, abbinamenti, macrosettori),
in `Permessi.Tutti` e `DatiIniziali.Catalogo()`, **non assegnato a nessun ruolo**: lo assegna Mirko.

## 9. Aggiunte del 21/12/2026 (richieste di Laura e Selene, approvate da Mirko)

### 9.1 RSPP esterno
- Nuova macrocategoria **«RSPP esterno»**, separata da Sicurezza: Tipi_Incarico **95** (RSPP), voce AZW **RSP**, parole
  **«RSPP»** e **«responsabile del servizio prevenzione»**. Sicurezza tiene i tipi 93-94 e 96-111, la voce 626 e le altre
  parole (lavoro documentale).
- Le parole di RSPP esterno si guardano **dopo** quelle di Formazione: «corso RSPP» e i corsi RSPP-DL (voce O62) restano Formazione.
- Il consulente di RSPP esterno è la commessa AZW delle righe RSP (l'RSPP nominato); in Sicurezza resta chi fa il lavoro documentale.
- Sul database già in uso gli abbinamenti si aggiornano **una sola volta alla pubblicazione** (`AggiornamentoRsppECommerciali`),
  come per Piscine: «93-111» → «93-94», RSP e «RSPP» → RSPP esterno; aggiunte «95», «96-111» e «responsabile del servizio
  prevenzione». Solo le righe ancora come nei valori iniziali, nessuna cancellazione, audit prima/dopo.
- Stima al 21/12/2026 (24 mesi): 311 clienti con RSPP esterno; 512 clienti con Sicurezza senza RSPP esterno.
- «Clienti senza RSPP esterno» = servizio **Sicurezza** spuntato + **Servizio mancante: RSPP esterno**. Serve per il corso
  Datore di lavoro (RSPP-DL) entro il 24/05/2027.

### 9.2 Commerciale
- Colonna e filtro **«Commerciale»** nell'elenco, nella vista per cliente e nell'Excel. Vale il **codice venditore di AZW**
  (ANACF.CODVET, copia notturna `provv.AzwClienti.CodiceVenditore`).
- Se in AZW il codice manca, il commerciale sceglie **«lo seguo io»** dalla colonna (tabella `clienti.AssegnazioniCommerciale`,
  una sola assegnazione attiva per cliente; cambiando, la vecchia si disattiva; audit). Se poi AZW ha un codice **diverso**,
  vale AZW e la pagina lo segnala con ⚠. Con un codice AZW l'assegnazione non si può fare.
- Nomi da mostrare nella tabella `clienti.NomiCommerciali`, modificabile dalla scheda **«Commerciali»** (anche codici nuovi
  non ancora in AZW); nome vuoto o riga disattivata = si vede il codice; nessun codice = «nessun commerciale».
- Nomi iniziali (inseriti una volta sola alla pubblicazione, con audit): CAR Carloni Andrea, ZAT Zatterin Ludovico,
  HSE «HSE (partner)»; gli altri dalla tabella CODVET di AZW (GIUSCA, GIUSER, MAF, MAFSER, MAS, MASER, MICCI, PAS, PASSER,
  SCA, SER, VAC). TPA, GIU, FAG, MIC, VACSER, MAFSCA, MICSER li scrive Mirko dalla scheda.
- Non si usa la tabella dei codici venditore delle provvigioni (lì HSE è collegato a Zatterin).

### 9.3 Consulente sicurezza
- Nella scheda «Macrosettori dei clienti»: colonna e filtro **«Consulente sicurezza»** = consulente del servizio Sicurezza,
  con la stessa regola della colonna Consulente (§3). «senza servizio Sicurezza» nel filtro. Nessuna tabella nuova.

### 9.4 Mese di lavorazione
- Per ogni riga cliente × servizio un **mese di lavorazione** facoltativo (1–12), **legato all'anno** (tabella
  `clienti.MesiLavorazione`: cliente, servizio, anno, mese; univoco per cliente, servizio e anno). Si sceglie nell'elenco e
  si salva subito; svuotare = salvare il valore vuoto (nessuna cancellazione). Ogni modifica ha l'audit (prima/dopo).
- La pagina ha l'**anno del programma** (anno prima, in corso, successivo; predefinito l'anno in corso), il filtro per mese
  (anche «nessun mese»), l'ordine «mese di lavorazione» (prima gennaio, in fondo chi non ha il mese; nella vista per cliente
  conta il mese più vicino). Nella vista per cliente il mese è nella cella del servizio; nell'Excel c'è la colonna
  «Mese di lavorazione» (vista per cliente: nella cella).
- Pulsante **«Copia il programma dell'anno precedente»**: copia i mesi dell'anno prima solo dove nell'anno scelto non c'è
  ancora niente (né un mese né un valore svuotato). Una voce d'audit con l'elenco delle righe copiate.
- Compilano tutti quelli che hanno il permesso «Clienti per servizio».

## 8. Fuori da questa fase (punti aperti)

- **Invio delle circolari** (es. liste e campagne Brevo con disiscrizione) e **verifica del consenso privacy**: rimandati
  a una fase successiva. Per ora solo l'Excel.
- Clienti con sole analisi di laboratorio: esclusi per decisione; da riconsiderare solo se Selene lo chiede.
