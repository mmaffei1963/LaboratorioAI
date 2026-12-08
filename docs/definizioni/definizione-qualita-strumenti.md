> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-qualita-strumenti.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Definizione — Sezione «Qualità»: strumenti (bozza 04/12/2026)

Stato: definizione completa, in attesa del via di Mirko per la fase 1.

## Decisioni di Mirko (04/12/2026)
- **Cartella:** nuova cartella **«Qualità»** in LaboratorioAI. Si parte dagli strumenti: schede strumento, elenchi e scadenziari.
- **Chi vede e chi aggiunge i dati in più:** Laboratorio e Qualità, cioè i ruoli Responsabile, Responsabile Qualità, Qualità, Tecnico, più Amministratore. Campionatore e Accettazione no. Permessi `qualita.consulta` e `qualita.gestisci`, presenti sia in `Permessi.Tutti` sia in `DatiIniziali.Catalogo()`.
- **Codici dei moduli** (schede ed elenchi stampabili): si decidono dopo, quando si vede cosa viene fuori. Le schede e gli elenchi saranno probabilmente più di uno.
- **«Strumenti e tarature»** (taratura termometri, incubatori, mappatura, bilance, scadenziario) resta una cartella a parte come adesso. Dalla scheda strumento si collegano i suoi rapporti.

## Regole
- **ArcLab** (`LabAnalisiDati`) è l'anagrafica ufficiale degli strumenti e si legge in **sola lettura**. Le correzioni si fanno in ArcLab; LaboratorioAI le segnala.
- **Dati che ArcLab non ha:** si tengono in LaboratorioAI, in tabelle proprie (schema `qualita`), con le convenzioni del progetto.
- **Campi binari di ArcLab:** non si leggono (Organico.Firma/Timbro, Procedure.DocumentoProcedura). Per le procedure si usa il link (Iperlink / IperlinkProcedura).
- **Riferimento normativo:** ISO/IEC 17025:2018 §6.4.13.

## Fonti ArcLab e decodifiche (strutture lette il 04/12/2026)
| Dato | Tabella e colonna | Decodifica |
|---|---|---|
| Esemplare fisico | Apparecchiature (DenApp, ModelloApp, NSerieApp, DataRicApp, DataCollApp, DataEsercizio, NonInUso, Associato1/2) | — |
| Tipo / nome | Apparecchiature.IdStrumento → Strumenti (CodiceStrum, NomeStrum, IstruzioneUso, Utilizzo, narchivio) | — |
| Collocazione | Strumenti.IdCollocazione | CollocazioneReagenti (CodColl, Collocazione) — da verificare che sia la stessa per gli strumenti |
| Costruttore | Apparecchiature.IdCostruttore | Costruttore.NomeCos |
| Fornitore / assistenza | Apparecchiature.IdFornitore / IdAssistenza | Fornitori (RagSocialeForn, critico) — IdAssistenza da verificare |
| Stato acquisto | Apparecchiature.IdStatoAcquisto | StatoAcquisto |
| Piani | PianoInterventi (attivi) | Attività; Unitadimisura (IdUnità); Procedure (IdProcedura: Procedura, CodiceRevisione, Iperlink, SigleProcedura) |
| Responsabili del piano | PianoInterventi.IdMansione1–3 (+ Nome1–3) | mansione → Organico (CognomeOrg, NomeOrg, Acronimo) |
| Storico | SchedeIntervento (DataInt, ValMis, Conforme, FattorediCorrezione, DataRientro, NotaScheda, Link) | IdMansione → mansione → Organico |
| Metodi che usano lo strumento | ProcMetodoAppar.IdApparecchiatura → ProceduraMetodo (CodiceRevisione, Attivo, IdMetodi, IdSiglaProcedura) | Metodi, SigleProcedura |

### Attività sugli strumenti (piani attivi al 04/12/2026)
| Id | Attività | Piani attivi |
|---|---|---|
| 26 | Taratura ordinaria apparecchiature | 198 |
| 7 | Controllo funzionamento | 74 |
| 24 | Pulizia apparecchiature | 59 |
| 6 | Manutenzione apparecchiature | 52 |
| 25 | Taratura primaria apparecchiature | 9 |
| | **Totale** | **392** |

Le altre attività (tipi 1, 2, 4) riguardano persone e processi, non gli strumenti.

## Pagine
1. **Elenco strumenti** (registro delle apparecchiature):
   - strumenti in uso, con un'opzione per mostrare anche i non in uso;
   - gruppo per tipo con il classificatore già usato dallo scadenziario (`ClassificatoreStrumento`): termometri, frigoriferi, termostati, bilance, pipette…;
   - filtri per gruppo, collocazione, costruttore, fornitore e stato dei piani (in regola / in scadenza / scaduto / senza piano);
   - colonne principali: codice, nome, modello, seriale, collocazione, prossima scadenza, stato;
   - **filtro «Tipo di piano»** (aggiunto il 08/12/2026), vedi sotto;
   - Excel e stampa. Altri elenchi stampabili si aggiungono quando si decidono i moduli.

### Filtro «Tipo di piano» nell'elenco strumenti (decisione di Mirko del 08/12/2026, realizzato)
- **Scelte:** tutte (predefinito), Taratura ordinaria (26), Taratura primaria (25), Controllo funzionamento (7),
  Manutenzione (6), Pulizia (24). La scelta è multipla, per esempio le due tarature insieme.
- **Dove sta nella pagina:** una riga di caselle «Tipo di piano» sopra gli altri filtri, insieme ad «Anche non in uso».
  La pagina si ricarica a ogni clic; «nessuno spuntato» vuol dire tutti.
- **Righe mostrate:** con un tipo scelto compaiono solo gli strumenti con almeno un piano attivo di quel tipo.
- **Colonne:** la prossima scadenza, lo stato (scaduto / in scadenza / in regola / mai eseguito) e i piani mostrati nella riga
  si riferiscono solo ai piani di quel tipo. La colonna «Piani» diventa «Piani del tipo»; «Ultima taratura» diventa
  «Ultima esecuzione», cioè l'ultima esecuzione dei piani di quel tipo.
- **«Senza piano»** con un tipo scelto sono gli strumenti in uso senza un piano attivo di quel tipo. Si vedono solo scegliendo
  quello stato.
- **Altri filtri:** il tipo si combina con ricerca, gruppo, collocazione, stato e «anche non in uso».
- **Excel:** usa gli stessi filtri della pagina e mette il tipo nel nome del file e in una riga sotto la tabella.
- **Stampa:** riporta «Tipo di piano: …» sotto il titolo.
- **Home:** il contatore non cambia, perché conta sempre tutti i piani.
- **Regole nel codice:** stanno in `MotoreScadenzeStrumenti.PerAttivita`, `FiltraPerAttivita` e `Visibile`
  (Core, con i test in `FiltroTipoPianoStrumentiTest`).
2. **Scheda strumento** (vista e PDF):
   - **Identificazione:** nome, denominazione, codice ArcLab e codice strumento, costruttore, modello, seriale, collocazione, fornitore e assistenza, stato acquisto, date di ricevimento, collaudo e messa in servizio, in uso / non in uso.
   - **Uso:** istruzioni d'uso, utilizzo, metodi di prova collegati con revisione.
   - **Collegamenti:** apparecchi associati (Associato1/2 con «Cod:»); sonde Econorma con range e andamento della temperatura (link al Monitor).
   - **Piani attivi:** uno per riga, con attività, limiti e unità, valore impostato/teorico, incertezza max ammessa, frequenza (giorni / ore / campioni / variabile), responsabili, procedura con link, azione correttiva, ultima esecuzione, scadenza e stato.
   - **Storico interventi:** data, attività, chi, valore misurato, conforme, fattore di correzione, rientro, note, link al certificato.
   - **Rapporti di taratura LaboratorioAI** (termometri, incubatori, mappature, bilance), con link al PDF.
   - **Dati in più LaboratorioAI:** documenti e registro eventi (fase 3).
3. **Scadenziario:**
   - tutti i piani attivi delle cinque attività, non più solo le tarature;
   - scadenza calcolata per i piani a giorni; quelli a ore, campioni o variabili compaiono con la frequenza ma senza data;
   - filtri per periodo, attività, gruppo e responsabile;
   - Excel e stampa.
4. **Controllo dei dati:** anomalie da correggere in ArcLab, con il link alla scheda:
   - seriali doppi;
   - strumenti in uso senza piano attivo;
   - piani senza frequenza o mai eseguiti;
   - incertezza max ammessa vuota o 0 sulle tarature;
   - nomi dei piani non uniformi a parità di strumento;
   - apparecchi associati solo come testo (senza «Cod:»);
   - sonde Econorma non collegate o non in uso;
   - interventi non conformi senza un intervento successivo.

## Dati in più in LaboratorioAI (fase 3, da confermare nei dettagli)
- **Documenti allegati** per strumento: manuale, certificati, dichiarazione di conformità, foto, contratto di assistenza.
- **Registro eventi** (17025 §6.4.13 g):
  - guasto, malfunzionamento, riparazione, modifica;
  - fuori servizio e rimessa in servizio, con verifica prima del riuso.

  Il «non in uso» resta in ArcLab.
- **Versione software/firmware** e note di qualità.

## Fasi
1. Cartella Qualità, permessi, elenco strumenti e scheda strumento in sola lettura (con PDF della scheda). Nessuna migrazione oltre ai permessi.
2. Scadenziario allargato e controllo dei dati.
3. Documenti e registro eventi (con migrazione).
4. Codici e revisioni dei moduli stampabili.
