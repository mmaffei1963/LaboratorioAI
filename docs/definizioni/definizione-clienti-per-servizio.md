# Clienti per servizio — definizione (16/12/2026)

Decisioni di Mirko del 16/12/2026 sulla richiesta di Selene. L'analisi con i dati, i conteggi e le alternative scartate
è in `analisi-clienti-per-servizio.md`: questa definizione prevale dove le due dicono cose diverse.

**Scopo:** una pagina «Clienti per servizio» per trovare i clienti per servizio acquistato, chi esegue il lavoro,
responsabile del cliente e macrosettore di attività, ed esportare l'elenco in Excel (base per circolari mirate).

**Regole fisse:** ArcLab e AZW **solo lettura** (solo SELECT; AZW tramite l'import notturno già esistente). Nessuna
email inviata dalla funzione. Prove solo su `LaboratorioAI_Test`.

## 1. Macrocategorie di servizio

Sei, fisse nel codice: **Legionella, Formazione, Sicurezza, HACCP, Privacy, Ambiente**.

- **Laboratorio escluso sempre**: commesse ArcLab con `IdTipoCommessa = 3` e righe di fattura AZW con voci di
  laboratorio. Nessuna macrocategoria «Analisi». **Legionella = solo consulenza** (non i campioni).
- **Manuale piscine** (Tipi_Incarico 117, voce AZW MAP, voce AT con «piscina» nella descrizione) va in **Legionella**.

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

## 3. Chi esegue il lavoro e responsabile del cliente

- **Chi esegue** = COMMESSA AZW delle righe di fattura del periodo per quella macrocategoria (nome da COMMESSE AZW); se
  la riga non ce l'ha, quella della contabilità analitica dello stesso documento (stesso centro se unica, se no del
  documento se unica), come nella Ricerca documenti AZW. Più commesse: tutte, prima quella con più righe.
- **Formazione**: «chi esegue» è sempre **«Ufficio formazione»**.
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

- **Filtri:** ragione sociale o P.IVA; macrocategoria (una o più); chi esegue il lavoro; responsabile del cliente;
  macrosettore/settore (principale o anche aggiuntivi); provincia e comune della sede; periodo 12/24/36/48 mesi
  (predefinito 24); solo clienti con email utilizzabile.
- **Elenco:** una riga per cliente e macrocategoria: ragione sociale, P.IVA, sedi attive (indirizzo), contatti, chi esegue,
  responsabile del cliente, data dell'ultima fattura o prestazione, incongruenze, macrosettore principale (e aggiuntivi),
  email da usare.
- **Email da usare:** email del cliente in ArcLab, delle sedi attive e dell'anagrafica AZW; tolte le PEC (campo PEC AZW
  non usato; scartati indirizzi PEC: «pec», legalmail, postacert, arubapec, cert.) e gli indirizzi malformati; senza
  doppioni.
- Schede: Elenco · Macrosettori dei clienti (proposte e conferme, invio AI) · Abbinamenti (macrocategorie) ·
  Macrosettori e settori.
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

## 8. Fuori da questa fase (punti aperti)

- **Invio delle circolari** (es. liste e campagne Brevo con disiscrizione) e **verifica del consenso privacy**: rimandati
  a una fase successiva. Per ora solo l'Excel.
- Clienti con sole analisi di laboratorio: esclusi per decisione; da riconsiderare solo se Selene lo chiede.
