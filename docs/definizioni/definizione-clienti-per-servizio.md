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

## 11. Programma attività (22/12/2026, richiesta di Lara Ergascov (con Laura Bonci), approvata da Mirko)

### 11.1 Filtro consulente
- Con dei servizi spuntati, il cliente passa se il consulente segue **uno qualsiasi** dei suoi servizi (anche uno non spuntato);
  si mostrano solo i servizi spuntati. Caso di Lara: segue la Sicurezza di 31 clienti con RSPP esterno, dove la riga RSP la
  fattura un collega (MARCO, STEFAN); prima con «RSPP esterno» spuntato non li vedeva. Il consulente resta quello di AZW (§3).

### 11.2 Cicli ArcLab (tabella Prestazioni)
- Un ciclo = la prestazione annuale di una commessa di consulenza (5) o formazione (4). Copia notturna in sola lettura
  `clienti.PrestazioniServizioArcLab`: cicli aperti e cicli iniziati negli ultimi 3 anni (circa 7.900), con il controllo dell'80%
  come le altre copie (§6.1).
- **Data prevista = inizio del ciclo + `commessa.Durata`** (365 giorni se manca o è 0), come lo scadenzario Access.
- **Stato da ArcLab**: *fatturato* (data fattura), *chiuso, da fatturare* (data fine senza data fattura), *da fare* (aperto).
  Aperto con la data prevista di più di 12 mesi fa = **«da verificare in ArcLab»**: a parte, non in rosso (decisione di Mirko, opzione b).
- Responsabile = `Prestazioni.IdResponsabilePrestazione` → mansione → Organico. È un filtro della scheda.
- Restano le commesse con **scadenza futura** (Access mostra solo quelle senza scadenza). Non si mostrano i cicli aperti di
  commesse chiuse o scadute, di sedi non in uso o di clienti non attivi.
- **DurataPres = numero di TAMPONI compresi nel ciclo**, non i sopralluoghi (chiarimento di Mirko, 23/12/2026; vedi §12.7). Non serve a
  creare attività: il numero dei sopralluoghi si scrive a mano.
- **Mese previsto** = mese della data prevista del ciclo dell'anno. Nell'Elenco è il mese di lavorazione proposto; il mese
  scelto a mano (§9.4) lo corregge.

### 11.3 Tabelle di LaboratorioAI (schema clienti, migrazione `ProgrammaAttivitaClienti`)
- `AttivitaProgramma`: cliente, sede facoltativa, servizio, anno, commessa ArcLab facoltativa, tipo (Sopralluogo, Riunione periodica,
  Prova di evacuazione, Altro), descrizione, mese previsto, stato (da fare / svolta con data e consulente / annullata), note,
  origine (Automatica, Copia, Manuale). Non si cancella: si annulla.
- `ImpostazioniServizioCliente`: per cliente e servizio, sopralluoghi all'anno (a mano), riunione periodica e prova di evacuazione
  **comprese nel contratto** (sì/no).
- `DatiClienti`: numero dei lavoratori.
- `ContattiClienti`: nome, ruolo (Datore di lavoro, RLS, Referente, ASPP, Preposto, Addetto emergenze, Medico competente, Altro),
  sede facoltativa, telefono, email, note, attivo. Si disattiva, non si cancella. **Mai all'AI.** I contatti ArcLab si vedono in sola lettura.
- Audit su ogni modifica (per i contatti solo nome e ruolo).

### 11.4 Automatismi
- **«Crea il programma dell'anno»** (per le righe filtrate con il contratto compilato, o per una riga): crea solo le attività che
  mancano. N sopralluoghi distribuiti nell'anno dal mese di lavorazione (es. 2 da marzo = marzo e settembre); riunione periodica e
  prova di evacuazione solo se comprese nel contratto, nel mese di lavorazione. Un'attività annullata conta come presente.
- **«Copia il programma dell'anno precedente»** copia anche le attività non annullate, come «da fare», con lo stesso mese; per ogni
  tipo solo quelle che mancano.
- **In rosso**: attività da fare con il mese passato (senza mese: con l'anno passato) e cicli ArcLab da fare con il mese della data prevista passato.

### 11.5 Cicli da verificare
- Excel **«Cicli_ArcLab_da_verificare.xlsx»** (pulsante nella scheda; copia del 22/12/2026 in `docs`): cliente, codice AZW, sede,
  servizio, commessa, incarico, responsabile, inizio ciclo, data prevista e **«Fattura AZW dopo l'inizio del ciclo»** (sì/no, senza
  importi: fattura a quel cliente con una riga dello stesso servizio, regole del §1.1).
- Al 22/12/2026: 1.012 cicli (890 con fattura dopo l'inizio, 122 senza); 966 di Vaccarini e 38 di Giulini; quasi tutti Legionella
  (891). La scheda ne mostra 863: solo i clienti con un servizio nel periodo scelto.

## 12. Lavoro per sede (23/12/2026, richiesta di Lara Ergascov (con Laura Bonci), approvata da Mirko)

I consulenti lavorano per **insediamento (sede)**, non per cliente. Prova di confronto con lo scadenzario Access: Raganelli, 09/12/2026.
Questa sezione cambia in parte il §11 (righe per cliente) e il §9.4 (mese di lavorazione).

### 12.1 Righe per sede
- Elenco, vista «una riga per cliente e sede» (era «per cliente») e Programma attività: **una riga per cliente + sede + servizio**
  quando la sede è nota da ArcLab (commessa attiva del servizio su quella sede).
- I servizi che risultano **solo da AZW** (la fattura non dice la sede) vanno sull'unica sede del cliente; se il cliente ha più sedi
  diventano **«sede non indicata»** (sede 0). Per i clienti con una sola sede non cambia niente di visibile.
- Le fatture AZW di un servizio con commesse ArcLab valgono per tutte le sedi di quel servizio.
- Al 23/12/2026 (24 mesi): 4.310 righe (erano 3.910), 2.166 sedi, 1.804 clienti. Righe «sede non indicata»: 185, di cui 114 di Formazione.

### 12.2 Consulente della riga e filtro
1. Consulente di riferimento scelto a mano nel contratto della sede (codice della commessa AZW, es. LARA).
2. Altrimenti il **responsabile ArcLab dell'ultimo ciclo** della sede per quel servizio (Organico.Commessa, es. Ergascov Lara = LARA).
3. Altrimenti le commesse AZW del servizio (§3). La Formazione resta all'«Ufficio formazione».
- Filtro consulente **per sede**: la sede passa se il consulente ne segue un servizio (§11.1 applicato alla sede). Con Lara, di
  Raganelli escono Pesaro e Montelabbate, e solo la Sicurezza è sua (HACCP De Angelis, Privacy Bonci).
- Filtro e colonna **«Sede»** (nome, indirizzo o comune) nell'Elenco, nel Programma e negli Excel (colonna «Sede» in fondo).

### 12.3 Mese di lavorazione della riga
Per ogni sede vale, in quest'ordine:
1. la **prossima attività da fare** del programma (il mese più piccolo tra quelle da fare);
2. il **mese scelto a mano** (resta per cliente e servizio, tabella `MesiLavorazione`, vale per tutte le sedi);
3. il **ciclo ArcLab da fare** dell'anno (il primo); se nessun ciclo è da fare, il mese dell'ultimo ciclo con «(fatturato)»
   (o «(da fatturare)» se è chiuso e non ancora fatturato).
- Prima il mese ArcLab era il primo dell'anno anche se già fatturato (Raganelli mostrava «settembre»). Ora: Montelabbate Sicurezza
  «dicembre» (Planimetrie 09/12 da fare), HACCP «novembre» (05/11 da fare); Pesaro «settembre (fatturato)».

### 12.4 Cicli nella cella
- Ogni ciclo mostra data prevista, **incarico abbreviato** («Gestione sicurezza», «DVR», «Piano di emergenza», «Planimetrie»,
  «Manuale HACCP», «RSPP esterno», «Gestione privacy», «DUVRI», «MUD», «Rischio rumore»…; gli altri con i primi 30 caratteri),
  stato e responsabile. Il testo intero è nel suggerimento.
- Per intero i cicli **da fare** e **chiusi da fatturare** e l'**ultimo fatturato**; gli altri fatturati sotto «+ N fatturati», che si apre al clic.
- Doppioni tolti solo se identici (stesso incarico, data e stato). Le «doppie» date di Raganelli non erano doppioni: in ogni sede
  DVR e Piano di emergenza hanno la stessa data (Pesaro 23/09, Montelabbate 05/11).

### 12.5 Contatti ArcLab
- Si mostrano solo quelli con **telefono, cellulare o email** (al 23/12/2026: 456 su 7.058; 3.398 sono «X X»).
- Nome finto («X X», una lettera, vuoto) → «(senza nome)».

### 12.6 Tabelle (seconda migrazione `ProgrammaAttivitaPerSede`, solo su LaboratorioAI_Test; la prima resta com'è)
- `ImpostazioniServizioCliente` → **`ImpostazioniServizioSede`**: cliente, **sede** (0 = non indicata), servizio, sopralluoghi all'anno,
  riunione e prova di evacuazione nel contratto, **`CodiceConsulenteRiferimento`** (vuoto = automatico). Unica per cliente + sede + servizio.
- `DatiClienti` → **`DatiSedi`**: cliente, sede, numero dei lavoratori. Unica per cliente + sede.
- `AttivitaProgramma.IdInsediamento` diventa obbligatoria (0 = sede non indicata); indice cliente + sede + servizio + anno.
- `ContattiClienti` non cambia: la sede resta facoltativa (vuota = vale per tutte le sedi, es. il titolare).
- «Sede non indicata» = **0 e non vuoto**, perché con un campo vuoto l'indice unico lascerebbe passare dei doppioni.
- In produzione le due migrazioni si applicano insieme alla pubblicazione: le due tabelle vecchie nascono e vengono tolte vuote.

### 12.7 Tamponi compresi (Prestazioni.DurataPres, chiarimento di Mirko del 23/12/2026)
- `Prestazioni.DurataPres` è il **numero di tamponi compresi nell'attività** del ciclo, **non** il numero dei sopralluoghi.
  È lo stesso campo che il modulo «tamponi a contratto» HACCP già usa come numero dei tamponi.
- **Non** crea sopralluoghi né altre attività: i sopralluoghi restano scritti a mano nel contratto (§11.4).
- Si copia ogni notte nella copia `PrestazioniServizioArcLab`, colonna **`TamponiCompresi`** (terza migrazione `TamponiCompresiCicli`,
  solo su LaboratorioAI_Test).
- Si mostra nel ciclo come **«tamponi compresi: N»** solo se è maggiore di zero, e nell'Excel dei cicli da verificare (colonna
  **«Tamponi compresi»**, vuota se zero o mancante).
- Al 23/12/2026: compilato in 499 cicli su 7.882, quasi tutti «Gestione ed assistenza autocontrollo HACCP», con valori da 1 a 6.
  Nell'anno 2026 sono 244 cicli HACCP; tra i cicli da verificare nessuno ha i tamponi.

## 8. Fuori da questa fase (punti aperti)

- **Invio delle circolari** (es. liste e campagne Brevo con disiscrizione) e **verifica del consenso privacy**: rimandati
  a una fase successiva. Per ora solo l'Excel.
- Clienti con sole analisi di laboratorio: esclusi per decisione; da riconsiderare solo se Selene lo chiede.
