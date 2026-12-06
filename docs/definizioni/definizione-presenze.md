> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-presenze.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Definizione — Presenze (modulo di LaboratorioAI)

Stato: **definizione approvata nelle linee generali** (19/11/2026, versione 4: **residui ferie/permessi tolti dal perimetro**, li fornisce Contabilcoop; patroni delle sedi). Nessun codice scritto in LaboratorioAI oltre al motore di calcolo (fase 1, solo Core e test).

## Scopo
Rendere disponibile a tutti gli operatori MARE.A la gestione delle presenze oggi realizzata da Vaccarini come app separata (Python/Flask + SQLite, versione di prova «Presenze_prova_Windows»). Decisioni di Mirko (19/11/2026):
- **Niente app Python: si riscrive come modulo .NET dentro LaboratorioAI**, usando l'app di Vaccarini come specifica funzionale (stack unico, Entra ID già esistente, SQL Server con migrazioni EF Core, stesso deploy).
- **Niente Excel di riferimento**: i dati stanno solo nel database; al posto dell'Excel c'è un prospetto mensile nell'app (con esportazione in Excel).
- **Niente postazione all'ingresso e niente PIN**: ognuno timbra dal proprio terminale (PC o telefono) con l'accesso Microsoft 365.
- **L'app parte dal 1° gennaio 2027.** I dati precedenti restano dove sono (CALENDARIO_2026); eventualmente si caricheranno più avanti, ma non è previsto.
- **`presenze.gestisci` solo a Mirko e Vaccarini** per ora.
- **Calendario per sede**: Cattolica e Pesaro hanno patroni diversi (Cattolica: San Pio V, 30 aprile; Pesaro: San Terenzio, 24 settembre).
- **L'esportazione in Excel serve** (resta nel modulo).
- **Nessun turno notturno**: un'uscita prima dell'entrata resta un'anomalia.
- **Residui di ferie e permessi: NON si gestiscono** (Vaccarini, 19/11/2026: «niente residui perché me li dà Contabilcoop»). L'app registra solo le ore di assenza, come l'originale.

Regola invariante: il modulo non tocca ArcLab né AZW. Legge solo il proprio schema `presenze` (e `sec` per gli utenti).

## Cosa fa l'app di Vaccarini (da riprodurre)
1. **Timbratura** Entrata/Uscita da telefono o PC, con «luogo» facoltativo (testo libero, es. nome del cliente). Nessuna geolocalizzazione.
2. **Le mie presenze** (mese): per ogni giorno ore lavorate, assenze, straordinario, ore non lavorate, anomalie; totali del mese.
3. **Dettaglio giorno**: correzione di timbrature (aggiungi/modifica/annulla) con **motivo obbligatorio**; storico delle modifiche del giorno.
4. **Assenze**: Ferie, Permesso, Permesso L. 104, Seggio elettorale, Malattia, Congedo matrimoniale, Donazione sangue, Altro (note obbligatorie). Giornata intera su più giorni (max 2 mesi, salta festivi, chiusure e giorni senza ore da contratto) oppure ore.
5. **Registro modifiche**: chi, quando, su chi, valore prima e dopo, motivo. Il lavoratore vede il proprio, chi gestisce tutto.
6. **Amministrazione**: lavoratori (cognome come nel prospetto, colore, ordine, «attivo dal», sede, ore da contratto per giorno della settimana), calendario aziendale per sede (festività nazionali precaricate + patrono + chiusure, con ore opzionali), riepilogo mensile di tutti e chi è presente oggi.

**Non si porta**: l'Excel di riferimento con scrittura selettiva e conflitti, la postazione all'ingresso («chiosco»), il PIN, il pianificatore periodico.

## Regole di calcolo (da portare 1:1, con test)
- Ogni timbratura è arrotondata al **quarto d'ora più vicino**: 8:07 → 8:00, 8:08 → 8:15 (aritmetica intera sui minuti; 23:53 → 24:00).
- Ore lavorate = somma delle coppie Entrata→Uscita dopo l'arrotondamento (la pausa pranzo si timbra).
- Anomalie: entrata senza uscita precedente, uscita senza entrata, uscita prima dell'entrata, «manca la timbratura di uscita» (non per la giornata di oggi ancora in corso).
- Ore da contratto del giorno = ore del giorno della settimana del lavoratore; **0** se festivo, se prima di «attivo dal», se prima della data «l'app conta le ore dal» (**1/1/2027**).
- Chiusura aziendale: se il lavoratore ha ore da contratto quel giorno, conta come ore coperte (tutte, o il minimo tra le ore indicate e il contratto).
- `saldo = lavorate + assenze + chiusura − contratto`. Saldo > 0 → **straordinario**. Saldo < 0 → **ore non lavorate** (da giustificare), ma **mai per oggi e per i giorni futuri**.
- Sabato/domenica/festivi senza contratto: tutto ciò che si lavora è straordinario.
- Festività nazionali: Capodanno, Epifania, Pasqua, Lunedì dell'Angelo, 25 aprile, 1 maggio, 2 giugno, Ferragosto, Ognissanti, Immacolata, Natale, Santo Stefano; **dal 2026 anche San Francesco (4 ottobre)**, festa nazionale per la L. 151/2025 (in vigore dal 1/1/2026; nel 2027 cade di lunedì). Il patrono si aggiunge **per sede**: Cattolica San Pio V, **30 aprile**; Pesaro San Terenzio, **24 settembre** (nel 2027 sono due venerdì). Da confermare con il consulente del lavoro/CCNL che il patrono sia riposo retribuito per ciascuna sede.

## Prospetto mensile (al posto dell'Excel)
Pagina con i lavoratori in riga e i giorni in colonna, come il CALENDARIO attuale, più colonna Totali e riga Ore totali. Si apre sul mese corrente; chi non gestisce vede solo se stesso, chi gestisce vede tutti (anche per sede). Cliccando una cella si va al dettaglio del giorno.

Contenuto e colori delle celle (stessa legenda dell'originale, priorità in questo ordine): prima della data di avvio conteggi solo FS/FE giallo; chiusura aziendale → ore (chiusura + assenze) su rosso, grassetto; assenza → ore nel colore del lavoratore con il motivo nel commento (anche malattia); straordinario → ore con carattere rosso, senza colore cella; ore non lavorate → ore grigio corsivo; festivo → «FE» giallo; weekend senza contratto → «FS» giallo. Commenti: motivo assenza, «Fuori sede: …», «Da controllare: …».

**Esportazione in Excel** (ClosedXML): pulsante per mese o per anno, per chi gestisce (e per ciascuno per le proprie presenze), con lo stesso schema del CALENDARIO (un foglio, mesi uno sotto l'altro, colonne C..AG giorni, AH totali). È solo un'esportazione di sola lettura: modificare il file non cambia i dati.

## Residui ferie e permessi — fuori perimetro
Decisione (19/11/2026, su indicazione di Vaccarini): i saldi di ferie e permessi li fornisce **Contabilcoop**, quindi l'app non li calcola né li mantiene. Restano solo le assenze registrate (causale, ore, note), che servono al prospetto e ai totali del mese. Nessuna quota annuale, nessuna scadenza, nessuna rettifica di saldo. Se in futuro servisse, si potrà aggiungere come modulo a parte.

## Come si integra in LaboratorioAI
- **Menu/home**: nuova cartella **Presenze** in `MenuApplicazione.cs` (pagine: Timbra · Le mie presenze · Registro; per chi gestisce: Prospetto mensile · Lavoratori · Calendario aziendale · Riepilogo). Contatore home «da controllare» (anomalie del mese) per chi gestisce. Guida in `Guide.cs` + `Views\Guide\_Presenze.cshtml`.
- **Accesso**: Entra ID di LabAI, nessuna seconda registrazione. Il lavoratore è collegato all'utente `sec.Utenti` per e-mail (si possono registrare in anticipo, come già previsto per i ruoli).
- **Permessi** (da aggiungere a `Permessi.Tutti` **e** `DatiIniziali.Catalogo()`):
  - `presenze.timbra`: timbrare e vedere/correggere le proprie presenze e assenze. Proposta: a tutti i ruoli di chi lavora in MARE.A.
  - `presenze.gestisci`: lavoratori, calendari, prospetto e correzioni di tutti. **Per ora solo Mirko e Vaccarini** (l'Amministratore riceve comunque tutto il catalogo; i due vanno abilitati esplicitamente). Si potrà estendere.
  - Tutte le correzioni passano per il registro; nessuna cancellazione fisica.
- **Progetti**: `Core\Presenze` (motore di calcolo puro, causali, festività, Pasqua, contenuto delle celle), `Dati\Presenze` (servizi), `Documenti` (esportazione Excel), `Web` (controller e viste Razor), `tests` (xUnit).
- **Deploy**: quello esistente. Nessun servizio, nessun Python, nessuna regola IIS, nessun file da condividere.

## Modello dati — schema `presenze` (tabelle in italiano al plurale, chiavi `Id<Entità>`)
| Tabella | Contenuto |
|---|---|
| `Sedi` | IdSede, Nome (Cattolica, Pesaro), Attiva |
| `Lavoratori` | IdLavoratore, IdUtente (→ `sec.Utenti`), IdSede, Cognome (come nel prospetto, univoco), Colore, Ordine, AttivoDal, ore da contratto Lun..Dom (decimal), Attivo |
| `Timbrature` | IdTimbratura, IdLavoratore, DataOraUtc (al minuto), Giorno (date locale Europe/Rome, per indice), Tipo E/U, Luogo, Origine (App / Manuale), Annullata, creazione (quando, da chi) |
| `Assenze` | IdAssenza, IdLavoratore, Giorno, Causale, Ore, Note, Annullata + motivo, creazione. *(Nell'originale le assenze si cancellano fisicamente: qui si annullano.)* |
| `CalendarioAziendale` | IdSede (null = tutte le sedi), Giorno, Tipo FE/CH, Descrizione, Ore (null = intera giornata); chiave (IdSede, Giorno) |
| `Impostazioni` | InizioConteggi (2027-01-01) (oppure `app.Configurazioni` se più coerente: da verificare nel codice) |
| `RegistroModifiche` | IdRegistro, QuandoUtc, IdUtenteAutore, IdLavoratore, Azione, **Giorno** (colonna vera: l'originale lo cerca con LIKE nel JSON), Prima, Dopo (JSON), Motivo. Append-only (trigger contro UPDATE/DELETE, come `contratti`). |

Convenzioni: istanti in UTC; i giorni di calendario sono `date` (il giorno di una timbratura è quello di Europe/Rome). Il registro si registra anche in `log.Audit` (`IServizioAudit`).

Rispetto all'originale spariscono `excel_celle`, `excel_conflitti`, PIN, tentativi falliti, blocco.

## Sicurezza
- Nessuna pagina senza login: ogni operazione richiede l'accesso Microsoft 365 e il permesso.
- Un lavoratore agisce solo sui propri dati; correggere gli altri richiede `presenze.gestisci`. Motivo sempre obbligatorio nelle correzioni; protezione antiforgery su ogni POST.
- Timbrare da telefono fuori sede funziona come qualsiasi pagina di LabAI.

## Prova di equivalenza con l'app di Vaccarini
Il motore .NET deve dare **gli stessi risultati** dell'originale. Dal codice Python si generano centinaia di giornate di esempio (timbrature, assenze, festivi, part-time, anomalie) con il risultato atteso, che diventano test xUnit; in più si portano i test di `test_presenze.py` sul calcolo (arrotondamento, Pasqua, giornata con pausa, permessi, chiusura, festivo, part-time, weekend, anomalie, giorno in corso, assunzione). Anche il contenuto delle celle del prospetto si confronta con quello dell'originale. Poi prova in parallelo con 2–3 persone prima dell'avvio.

## Fasi
1. **Motore e test** (Core): calcolo, causali, festività, contenuto cella; test di equivalenza. Nessun database.
2. **Dati**: entità, migrazione `Presenze` (la crea e applica Mirko con i comandi pronti), permessi, ruoli.
3. **Lavoratori**: Timbra, Le mie presenze, giorno e correzioni, assenze, registro.
4. **Gestione**: lavoratori, sedi e calendari, riepilogo, prospetto mensile, esportazione Excel.
5. **Guida, menu e contatore**.
6. **Collaudo** con Vaccarini, prova in parallelo con alcune persone (anche prima del 2027, con la data di avvio spostata in avanti), poi tutti gli operatori dal 1/1/2027.

## Cosa serve da Gen
Nulla di nuovo: nessuna installazione, nessuna regola IIS, nessuna cartella, nessun IP, nessun permesso Graph. Solo l'abilitazione dei due utenti con `presenze.gestisci` tramite **Utenti e ruoli**, che fa già Mirko come Amministratore.

## Da fare a cura di MARE.A (non tecnico)
- **Privacy**: informativa ai lavoratori sul trattamento dei dati di presenza; parere del consulente del lavoro o del DPO sull'art. 4, comma 2, L. 300/1970 (indicato anche da Vaccarini). Definire il **periodo di conservazione** dei dati (poi svuotamento/anonimizzazione, come per gli altri moduli).
- Conferma con il consulente del lavoro delle festività 2027 e dei due patroni (30 aprile Cattolica, 24 settembre Pesaro) come riposo retribuito.
- Dire al consulente del lavoro/amministrazione che dal 2027 i dati non sono più in un Excel da correggere a mano, ma nel prospetto dell'app (esportabile).

## Punti aperti
1. **Patroni come riposo retribuito**: conferma del consulente del lavoro per Cattolica (30/4) e Pesaro (24/9).
2. **Elenco dei lavoratori per sede** (cognome come nel prospetto, colore, ore da contratto, data di assunzione se nel 2027).
3. **Data di avvio**: 1/1/2027. La prova in parallelo prima di quella data richiede di spostare in avanti la data avvio conteggi sui dati di prova.

## Riferimenti
- App originale: `C:\Users\mirko.maffei\Downloads\OneDrive_1_19-11-2026\Presenze_prova_Windows\Presenze\app` (`calcoli.py`, `app.py`, `excel_master.py`, `db.py`, `test_presenze.py`, `INSTALLAZIONE.md`).
- Pubblicazione: `claude/procedura-deploy-produzione.md`. Permessi, menu, guide: `HANDOFF_LaboratorioAI.md` §6 e §9.
