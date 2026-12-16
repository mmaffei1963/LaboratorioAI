# Clienti per servizio, chi esegue il lavoro, responsabile e macrosettore — analisi

**Periodo (decisione di Mirko, 16/12/2026):** un servizio del cliente è «attivo» se ha attività nel periodo scelto
**dalla pagina: 12, 24 o 36 mesi, predefinito 24**. Lo stesso periodo vale per le **fatture AZW** (da cui si prendono
chi esegue il lavoro e l'attività fatturata) e per le **prestazioni** ArcLab.

**Stato:** SOLO ANALISI, da discutere con Mirko e Selene. Non è una definizione approvata: niente è stato realizzato,
nessuna migrazione. Prima versione 16/12/2026; **rivista lo stesso giorno con le correzioni di Mirko** (chi esegue il
lavoro e responsabile da AZW, esclusioni). Dati letti in sola lettura da ArcLab (`LabAnalisiDati`), da AZW (già
importato ogni notte in LaboratorioAI; per i campi dell'anagrafica anche una copia del file `AZW_07.accdb`) e dal
database LaboratorioAI di produzione. Numeri al 16/12/2026.

## 0. La richiesta di Selene

Una pagina per filtrare i clienti per:
1. ragione sociale, con sedi operative e contatti;
2. servizi del cliente in macrocategorie: Legionella, Formazione (senza dettaglio dei corsi), Consulenza Sicurezza,
   Consulenza HACCP, Consulenza Privacy, Consulenza Ambiente (Analisi: vedi §2, esclusa);
3. per ogni servizio **chi esegue il lavoro** e il **responsabile del cliente**;
4. macrosettore di attività (Strutture ricettive; Ristoranti, bar e gastronomie; Uffici; Estetiste e parrucchieri;
   Magazzini e logistica; Studi dentistici; Aziende agricole; …) per mandare circolari mirate.

## 1. Chi esegue il lavoro e responsabile del cliente (correzione di Mirko)

Il «gestore/consulente» **non** è `commessa.RespCommessa` di ArcLab. Si prende da AZW, con le stesse regole della
pagina **Ricerca documenti AZW** (`docs/definizioni/definizione-ricerca-documenti-azw.md`):

- **Chi esegue il lavoro** = la **COMMESSA AZW della riga di fattura** (`TABFST02.COMMESSA`, in LaboratorioAI
  `dir.VociDocumentiVenditaAzw.Commessa`), nome dalla tabella AZW `COMMESSE` (`dir.CommesseAzw`, 68 codici). Se la riga
  non ce l'ha: la commessa della **contabilità analitica dello stesso documento** (`provv.AzwRigheFattura`, chiave
  cliente|anno|numero), quella dello stesso centro di costo se è una sola, altrimenti quella del documento se è una sola
  (funzione già esistente `RicercaDocumentiAzw.CommessaDiRiserva`). Altrimenti «senza commessa».
- **Responsabile del cliente** = la **ZONA AZW** del cliente (`ANACF.ZONA`, in LaboratorioAI `provv.AzwClienti.Zona`),
  nome da **Amministrazione → Responsabili clienti** (`cons.ResponsabiliCliente`, 34 sigle, tutte con il nome). AZW
  tiene solo la zona attuale; LaboratorioAI ne conserva lo storico (`provv.StoricoZoneClienti`): per la pagina basta la
  zona attuale.
- Per ogni cliente e macrocategoria si mostrano **le commesse AZW che hanno eseguito il lavoro nel periodo** (di solito
  una; se più d'una, tutte, la prima quella con più righe) e il responsabile del cliente.

Righe di fattura AZW (fatture FE, importo diverso da zero) nel periodo, laboratorio escluso:

| | 12 mesi | 24 mesi | 36 mesi |
|---|---|---|---|
| commessa sulla riga | 3.069 | 6.091 | 9.033 |
| commessa dalla contabilità analitica | 67 | 130 | 181 |
| commessa non trovata | 1.899 | 2.959 | 4.032 |
| righe di laboratorio escluse | 4.999 | 9.752 | 13.957 |

Le righe senza commessa sono quasi tutte di **formazione** (centro FOR): lì chi esegue il lavoro manca spesso (vedi §4).

## 2. Esclusioni (sempre)

| Esclusione | Come si riconosce | Effetto (commesse ArcLab di consulenza e formazione, con data) |
|---|---|---|
| Laboratorio | ArcLab: **tutte le commesse con `IdTipoCommessa = 3`**. AZW: righe con voci di laboratorio (ANA, ANE, AMB, LEV, LEC, LEG, LEB, LEP, LPR, LBA, AND, ANR, TAR, TSO, TGA, VFI, PRO) | escluse 9.752 righe di fattura in 24 mesi |
| Commesse segnaposto | `commessa.DataCommessa IS NULL` (550.474 commesse create in anticipo da ArcLab, una per sede e tipo di incarico) | non considerate |
| Commesse chiuse | `commessa.Chiuso = 1` | 0 (il campo non si usa nella consulenza) |
| Commesse scadute | `commessa.DataScadenzaInc < oggi` | 1.305 |
| Commesse non attive | nessuna attività nel periodo: vedi sotto | 670 (12 mesi) · 282 (24 mesi) · 200 (36 mesi) |
| Clienti non attivi | `Clienti.Attivo = 0` | insieme alla riga sotto: 369 |
| Sedi non attive | `Insediamento.NonInUso = 1` | (compresa sopra) |

**Commessa attiva** (le scadenze future non sono compilate: nessuna commessa ha `DataScadenzaInc` nel futuro, e
`DataUltimoRinnovo` non è mai compilata). Campi usati:
1. `DataCommessa` presente (non segnaposto), `Chiuso` diverso da 1, `DataScadenzaInc` vuota o non passata;
2. cliente `Clienti.Attivo = 1` e sede `Insediamento.NonInUso` diverso da 1;
3. **attività nel periodo** (12, 24 o 36 mesi, scelto nella pagina, predefinito 24), almeno una tra:
   - una prestazione: `Prestazioni.DataFattura`, se no `DataFinePres`, se no `DataInizioPres`;
   - `DataCommessa` nel periodo (commessa nuova);
   - **una fattura AZW della stessa macrocategoria allo stesso cliente** nel periodo. Serve perché molti incarichi
     continuativi (es. Legionellosi, HACCP) sono fatturati ma non hanno prestazioni registrate in ArcLab: in 24 mesi
     1.050 commesse sono attive solo per questo motivo.

Commesse attive con questa regola:

| | 12 mesi | 24 mesi | 36 mesi |
|---|---|---|---|
| per prestazioni o data della commessa | 2.331 | 2.637 | 3.114 |
| solo per fattura AZW della stessa macrocategoria | 968 | 1.050 | 655 |
| **totale commesse attive** | **3.299** | **3.687** | **3.769** |

`TipoCommessa` (da `commessa.IdTipoCommessa`): 3 Analisi (escluso), 4 Formazione (3 commesse con data: la formazione non
si registra più in ArcLab), 5 Consulenza; gli altri valori («Nulla», «Controllo Qualità Interno») non hanno commesse.
Serve solo per separare il laboratorio (escluso) dalla consulenza; **non contiene il settore del cliente**.

**Analisi**: con l'esclusione del laboratorio la macrocategoria «Analisi» resta vuota, e «Legionella» comprende solo la
**consulenza** Legionellosi (documento di valutazione del rischio, assistenza, manuale piscine), non i campioni. Se Selene
vuole anche i clienti che fanno solo analisi, va deciso (domanda 1).

## 3. Da dove viene la macrocategoria

### 3.1 Commesse ArcLab (consulenza): `Tipi_Incarico`
La commessa non ha l'Id del tipo di incarico: si collega per testo, `commessa.DescrIncarico = Tipi_Incarico.DescrIncarico`.

| Tipi_Incarico (Id) | Macrocategoria |
|---|---|
| 93–111 (DVR, gestione sicurezza, RSPP, valutazioni specifiche, piano di emergenza, antincendio) | Sicurezza |
| 112–114 (manuale HACCP, gestione HACCP, consulenza igiene oraria) | HACCP |
| 115–116 (documento e gestione autocontrollo Legionellosi) | Legionella |
| 117 (manuale autocontrollo piscine) | Legionella (proposta: in AZW è fatturato con la stessa voce AT; da confermare) |
| 118–119 (consulenza analisi, analisi laboratorio) | esclusi (laboratorio) |
| 120–123 (scarichi, registri rifiuti, MUD) | Ambiente |
| 124–125 (privacy GDPR) | Privacy |
| 126–183 (corsi) | Formazione |

Le commesse con una descrizione scritta a mano (109 dal 2022: «DUVRI», «Piano di emergenza e planimetrie»,
«Valutazione rischio rumore e vibrazioni», «Videosorveglianza», «Malattia professionale», «Pratica Bollo CE»…) si
assegnano con **parole chiave** (DUVRI, emergenza, planimetr, rumore, fonometr, malattia professionale, POS → Sicurezza;
videosorv, telecamer, GPS → Privacy; HACCP, autocontrol → HACCP; rifiut, scarich → Ambiente; legionell → Legionella).
Ne restano senza macrocategoria 10: si assegnano a mano una volta. L'abbinamento va tenuto in una **tabella modificabile
dalla pagina** (tipo incarico o parola → macrocategoria).

L'elenco completo dei Tipi_Incarico con il numero di commesse è nella prima versione di questa analisi (16/12/2026); i
più usati dal 2022: gestione sicurezza 1.258, gestione HACCP 1.164, Legionellosi 915, RSPP 538, DVR 408, piano di
emergenza 248, manuale HACCP 228, privacy 172.

### 3.2 Righe di fattura AZW: voce, centro di costo, `cons.VociIncarico`
La riga di fattura (`dir.VociDocumentiVenditaAzw`) ha **voce**, **centro di costo** e **commessa**. La macrocategoria si
ricava **dalla voce**; il centro serve solo per la formazione; la descrizione solo per la voce AT e per le righe senza voce.

| Regola (in quest'ordine) | Macrocategoria |
|---|---|
| centro FOR o FON, oppure voce del gruppo Formazione (F62, FHA, FON, CFG, FSM, FPS, FOA, OHA, O62, OAN, CBA, CAA, SFU, HFU) | Formazione |
| voce di laboratorio (ANA, ANE, AMB, LEV, LEC, LEG, …, TAR, TSO, TGA, VFI, PRO) | esclusa (laboratorio) |
| 626, RSP | Sicurezza |
| HAC | HACCP |
| AT, ATR, MAP: se la descrizione contiene «legionell» o «piscin» (o voce MAP, manuale piscina) | Legionella |
| AT, ATR negli altri casi (consulenza igienica Reg. 852/853, biotossine, aggiornamento manuale) | HACCP |
| RIF | Ambiente |
| PRY | Privacy |
| senza voce (righe con articolo LMP, descrizione libera) | parole chiave come §3.1 |

- Il **centro di costo da solo non basta**: 05 «Sicurezza-HACCP-Ambiente» mescola tre macrocategorie, la consulenza
  Legionellosi (AT) è nel centro 04 «Laboratorio», e il centro PRY «Consulenti esterni» contiene 626, HAC, PRY e AT.
- **`cons.VociIncarico`** (fasce di Tipi_Incarico → voce AZW: 93–111 → 626/RSP, 112–113 → HAC, 114–117 → AT,
  120–123 → RIF, 124–125 → PRY, 126–183 → F62/FHA/FON) è il ponte tra le due fonti: dice quale voce di fattura
  corrisponde a una commessa ArcLab. È coerente con le regole sopra. Unica attenzione: AT copre sia Legionellosi
  (115–116) sia piscine (117) sia consulenza igiene (114), per questo per AT serve la descrizione.
- Le macrocategorie della pagina «Clienti da seguire» (`AmbitiSubentri.AreaDaVoce`) mettono AT in «igiene alimentare»:
  per questa pagina Legionella va separata, come chiede Selene.

## 4. Quanti clienti restano

Clienti **attivi** in ArcLab: 3.570, sedi attive 3.991. Un cliente ha un servizio se ha, per quella macrocategoria, una
**commessa ArcLab attiva** oppure **righe di fattura AZW nel periodo** (collegamento cliente: `Clienti.CODContabilita` =
codice cliente AZW). I codici AZW fatturati che non corrispondono a un cliente attivo di ArcLab sono esclusi (114 in 24
mesi, 28 in 12 mesi).

**Clienti con almeno un servizio: 1.495 (12 mesi) · 1.811 (24 mesi, predefinito) · 1.940 (36 mesi).**

| Macrocategoria | 12 mesi | **24 mesi** | 36 mesi |
|---|---|---|---|
| Legionella (solo consulenza) | 554 | **878** | 900 |
| Formazione (solo da AZW) | 695 | **929** | 1.083 |
| Sicurezza | 778 | **828** | 863 |
| HACCP | 754 | **821** | 865 |
| Privacy | 58 | **82** | 115 |
| Ambiente | 4 | **8** | 9 |
| **Clienti con almeno un servizio** | **1.495** | **1.811** | **1.940** |

Un cliente conta in più macrocategorie se ha più servizi. Chi esegue il lavoro (dalle fatture del periodo) trovato:

| Macrocategoria | 12 mesi | 24 mesi | 36 mesi |
|---|---|---|---|
| Legionella | 551 | 877 | 899 |
| Formazione | 81 | 266 | 340 |
| Sicurezza | 756 | 803 | 845 |
| HACCP | 736 | 802 | 854 |
| Privacy | 56 | 80 | 111 |
| Ambiente | 4 | 8 | 9 |

Dettaglio a 24 mesi (commessa ArcLab attiva / fatture nel periodo): Legionella 651 / 877, Formazione 2 / 927,
Sicurezza 803 / 804, HACCP 710 / 802, Privacy 46 / 81, Ambiente 4 / 8. Codici AZW fatturati senza un cliente attivo in
ArcLab, esclusi: 28 (12 mesi), 114 (24), 224 (36).

- Il **responsabile del cliente** (zona AZW con nome) c'è per quasi tutti: mancano solo 1–2 clienti per macrocategoria.
- **Legionella** scende molto da 24 a 12 mesi (878 → 554): la valutazione del rischio si rinnova di solito ogni due
  anni. Da 24 a 36 mesi cresce poco (900): il predefinito a 24 mesi è adatto.
- **Formazione**: esiste solo in AZW. Sulle righe dei corsi la commessa manca spesso e la contabilità analitica non la
  risolve: «chi esegue» si trova per 266 clienti su 929 (24 mesi). Per la formazione forse basta il responsabile del cliente
  (domanda 4).
- Per ogni servizio la pagina può segnalare le incongruenze: commessa attiva ma nessuna fattura nel periodo (es. 24
  Sicurezza, 19 HACCP) e fatture senza commessa ArcLab attiva (es. 227 Legionella, 111 HACCP, 36 Privacy).

## 5. Email utilizzabili per le circolari (non PEC)

Email valida = indirizzo ben formato, non PEC (scartati domini con «pec», legalmail, postacert, arubapec, cert.).
Fonti: email del cliente in ArcLab (`Clienti.email`), email delle sedi attive (`Insediamento.Email`), email AZW
(`ANACF.EMAIL`; la PEC AZW sta in un campo a parte, `PEC`/`PEC_FE`, non usato). I contatti (`ContattoCliente`) non
servono: quasi nessuno ha l'email (61 su 7.057).

| | 12 mesi | 24 mesi | 36 mesi |
|---|---|---|---|
| clienti con almeno un servizio | 1.495 | 1.811 | 1.940 |
| **con almeno un'email utilizzabile** | **1.486** | **1.795** | **1.915** |
| di cui email del cliente ArcLab | 1.480 | 1.789 | 1.909 |
| email di una sede | 1.431 | 1.733 | 1.841 |
| email AZW | 1.477 | 1.785 | 1.905 |

Spesso le tre email coincidono; vanno tolti i doppioni prima dell'invio. Restano senza email 9 clienti (12 mesi), 16 (24 mesi), 25 (36 mesi).

## 6. Codice ATECO o settore del cliente

- **AZW** (`ANACF`, 176 colonne): nessun ATECO. I campi possibili (`TIPATT`, `CATPRO`, `LIBERC01–04`, `LUOGOATT`, `NUMDIP`)
  sono vuoti per tutti i 4.997 clienti; `CLASSE` vale sempre «C».
- **ArcLab**: nessun ATECO. `Clienti.IDTipoCliente` → `TipoCliente` ha anche nomi di settore (Albergo, Ristorazione,
  Gelateria…) ma 6.024 clienti su 6.045 sono «azienda»: inutile. `TipoCommessa` non ha settori.
- **LaboratorioAI**: `man.Compilazioni.CodiceAteco` vuota; `cons.PreventiviConsulenza.SettoreAttivita` solo 7 preventivi.
- Conclusione: il settore va **ricavato** (regole + AI + conferma) e tenuto in LaboratorioAI.

## 7. Macrosettore con l'AI, con conferma umana

Stesso schema dei titoli dei controlli: proposta a lotti, controllo, conferma di una persona, dato salvato in
LaboratorioAI (mai in ArcLab o AZW).

**Elenco a due livelli** — macrosettore (quello di Selene, per le circolari) e settore (quello dei 25 pacchetti di
consulenza). Pacchetti attivi: A.s.d. o s.s.d.; Albergo; Albergo con legionella; Azienda agricola; Bar; Base; Dentista;
Estetista; Falegnameria; Forno; Gastronomia; Gelateria; Laboratorio odontotecnico; Parrucchiera; Pasticceria; Pescheria;
Piadineria, pizzerie d'asporto, kebab; Piccola tappezzeria; Piccolo alimentari; Ristorante; Stabilimento balneare con
spiaggia e bar; Stabilimento balneare solo spiaggia; Supermercato; Toelettatore cani e gatti; Ufficio. Proposta:
- Strutture ricettive ← Albergo, Albergo con legionella, Stabilimenti balneari, A.s.d./s.s.d. (?)
- Ristoranti, bar e gastronomie ← Ristorante, Bar, Gastronomia, Piadineria, Gelateria, Pasticceria, Forno
- Commercio alimentare ← Pescheria, Piccolo alimentari, Supermercato (da aggiungere alla lista di Selene o unire)
- Estetiste e parrucchieri ← Estetista, Parrucchiera (+ Toelettatore?)
- Studi dentistici ← Dentista, Laboratorio odontotecnico
- Aziende agricole ← Azienda agricola · Uffici ← Ufficio · Artigiani ← Falegnameria, Piccola tappezzeria (?)
- Magazzini e logistica ← nessun pacchetto oggi · «Base» non è un settore.

**Prima le regole** (gratis): parole nella ragione sociale o nel nome della sede (hotel, albergo, bagno, ristorante, bar,
pizzeria, parrucch, estetic, dentist, odontoiatr, soc. agr.…) e pacchetto dell'ultimo preventivo di consulenza.
**Poi l'AI** solo per i clienti rimasti. Dati inviati (solo aziendali, niente nomi di persone né importi): ragione
sociale, nomi e città delle sedi, macrocategorie di servizio, descrizioni degli incarichi, pacchetto del preventivo.
Risposta: settore e macrosettore dall'elenco chiuso, sicurezza (alta/media/bassa), una riga di motivazione.

**Costo stimato** (modello e prezzi impostati oggi in LaboratorioAI per i titoli, a lotti): circa 1.800 clienti (24 mesi; 1.940 a 36) ×
(~1.800 token in ingresso + ~80 in uscita) ≈ **8–12 $ una tantum**, meno se le regole risolvono una parte. Poi pochi
centesimi al mese. La stima precisa si mostra prima dell'invio.

**Conferma:** elenco con proposta, motivazione e dati usati; «Conferma i selezionati», «Modifica e conferma»; filtro per
sicurezza. Il settore confermato resta finché qualcuno non lo cambia (con audit).

## 8. La pagina (proposta)

- Filtri: ragione sociale o P.IVA; macrocategoria (una o più); chi esegue il lavoro; responsabile del cliente;
  macrosettore/settore; provincia o comune della sede; **periodo 12, 24 o 36 mesi (predefinito 24)**, che vale per
  fatture AZW e prestazioni; con email.
- Una riga per cliente, con le sedi attive sotto (indirizzo, email della sede); per ogni macrocategoria: chi esegue
  (commesse AZW del periodo), data dell'ultima fattura o prestazione, eventuale incongruenza; responsabile del cliente;
  macrosettore; email da usare.
- Permesso nuovo (es. «Clienti per servizio»), in `Permessi.Tutti` e `DatiIniziali.Catalogo()`.
- Dati: AZW è già in LaboratorioAI (import notturno); da ArcLab servono clienti, sedi, commesse di consulenza e
  prestazioni: conviene leggerli nello stesso import notturno («Clienti da seguire» ne legge già una parte), non a ogni
  apertura della pagina.

## 9. Esportazione in Excel

Facile: ClosedXML è già usato (es. `EsportatoreClientiDaSeguire`). «Scarica Excel» con l'elenco filtrato, una riga per
cliente e macrocategoria, più la colonna «email da usare» (senza doppioni). Nessuna modifica al database.

## 10. Circolari via Brevo con disiscrizione

Oggi LaboratorioAI usa Brevo solo come **SMTP relay** per email di servizio. Per le circolari:
- **Privacy**: comunicazioni ai clienti su servizi analoghi sono possibili, ma ogni email deve avere la **disiscrizione**
  e serve un registro dei disiscritti; il consenso effettivo va verificato (l'informativa delle offerte parla di
  newsletter previo consenso).
- **Strada consigliata: liste e campagne Brevo.** Dalla pagina si crea o aggiorna una lista Brevo con i contatti filtrati
  (API contatti); la circolare si scrive e si invia da Brevo, che gestisce disiscrizione, rimbalzi, statistiche e lista
  nera. LaboratorioAI legge da Brevo i disiscritti per segnalarli nella pagina. Serve una **chiave API Brevo** (segreto:
  user-secrets in sviluppo, variabile d'ambiente in produzione, mai nel codice). In sviluppo solo una lista di prova.
- Alternativa sconsigliata: invio dall'SMTP con disiscrizione fatta da noi (più codice, rischio spam, niente statistiche).

## 11. Domande aperte per Selene e Mirko

1. Con il laboratorio escluso, «Analisi» sparisce e «Legionella» è solo consulenza: va bene, o servono anche i clienti
   con sole analisi (dai campioni ArcLab)?
2. Manuale piscine (Tipi_Incarico 117, voce MAP, AT «piscina»): in Legionella, in HACCP o in una voce a parte?
3. ~~Periodo predefinito~~ Deciso da Mirko il 16/12/2026: 12, 24 o 36 mesi dalla pagina, predefinito 24.
4. Formazione: chi esegue manca per due clienti su tre; basta il responsabile del cliente?
5. Elenco definitivo dei macrosettori e abbinamento con i 25 pacchetti (§7).
6. Circolari: Brevo con liste e campagne (consigliato) o per ora solo Excel?
7. Consenso privacy per le circolari: chi lo verifica?

## 12. Cosa servirebbe da realizzare (quando approvato)

- Tabelle nuove in LaboratorioAI (con migrazione): abbinamento tipo incarico/voce/parole → macrocategoria; settori e
  macrosettori; settore confermato per cliente (origine, chi ha confermato, data); eventuale registro invii Brevo.
- Lettura notturna da ArcLab di clienti, sedi, commesse e prestazioni di consulenza (solo SELECT).
- Pagina, Excel, invio AI a lotti con conferma, guida, permesso.
- ArcLab e AZW **solo lettura**, come sempre.
