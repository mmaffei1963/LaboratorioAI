# Rapporti di taratura emessi con PDF fisso e revisioni

Definizione approvata da Mirko Maffei il 21/12/2026 (risposte B e 1–3 sulla taratura bilance). Vale per i quattro moduli di
taratura: **termometri, incubatori, mappatura, bilance**.

## Perché
Fino al 21/12/2026 il rapporto si rigenerava a ogni stampa dai dati della scheda. Una modifica fatta dopo la consegna
cambiava in silenzio il rapporto già in mano al cliente (caso B26-002/003 e B26-014…021). ISO/IEC 17025 §7.8.8: un rapporto
emesso si modifica solo con un nuovo documento identificato, che dice quale sostituisce e perché.

## Regole
1. **Emissione.** Il pulsante «Emetti rapporto» genera il PDF definitivo con i dati **salvati** e lo conserva **nel database**
   (tabella `tarature.RapportiEmessi`, con impronta SHA-256 del PDF e dei dati). Il PDF non cambia più.
2. **Documento ufficiale = solo il PDF emesso.** «Anteprima PDF» e «Anteprima Word» restano per controllo e portano la
   scritta rossa «ANTEPRIMA – non valido come rapporto di taratura».
3. **Dopo l'emissione la scheda è bloccata** (Salva rifiutato anche dal server).
4. **Correzione = nuova revisione.** «Correggi (nuova revisione)» chiede il motivo (almeno 5 caratteri), sblocca la scheda;
   si corregge, si salva e si emette la rev. n+1. Il PDF porta in testata «Rapporto n. … – revisione n – emesso il …» e
   all'inizio il riquadro «Revisione n. Sostituisce il rapporto n. … rev. m del … Motivo: …». La revisione precedente resta
   nello storico, con il suo PDF.
5. **Annulla correzione**: una correzione aperta per errore passa allo stato «Annullata» (nessuna cancellazione). Il suo
   numero di revisione non si riusa: lo storico mostra la riga barrata.
6. **«Rev. 0 emessa prima dell'archivio»**: solo per rapporti **già consegnati** al cliente prima del 21/12/2026, e solo se la
   taratura non ha ancora rapporti nell'archivio. Registra data di consegna e nota, senza PDF. Poi si corregge con la rev. 1.
   **Per le tarature mai consegnate niente rev. 0 fittizia**: si correggono e si emettono normalmente come rev. 0.
7. Chi, quando e perché: colonne della tabella + audit (`rapporti.emesso`, `rapporti.revisione.emessa`,
   `rapporti.correzione.aperta`, `rapporti.correzione.annullata`, `rapporti.precedente.registrato`).
8. Permessi: quelli «esegui» del modulo (TaraturaEsegui, IncubatoriEsegui, MappaturaEsegui, BilanceEsegui).

## Tabella `tarature.RapportiEmessi`
IdRapportoEmesso, Modulo (termometri/incubatori/mappatura/bilance), IdTaratura, NumeroRapporto, Revisione (0 = prima),
IdRapportoSostituito, Motivo, Stato (0 correzione in corso, 1 emesso, 2 annullata), Conforme (giudizio all'emissione; per la
mappatura «tutti i ripiani entro l'intervallo», per i termometri vuoto), PdfContenuto, NomeFile, HashPdf, ImprontaDati,
EmessoDa, IdUtente, DataEmissione (UTC). Indice unico (Modulo, IdTaratura, Revisione); indice su NumeroRapporto.

## Decisioni sui rapporti già esistenti (21/12/2026)
- **B26-014…B26-021** (I.C.I., 21/12/2026): **non consegnati**. Niente rev. 0 fittizia: si correggono (d reale e coefficiente
  termico) e si emettono come rev. 0 normale dopo la pubblicazione.
- **B26-002 e B26-003** (Riccione S.R.L., 05/10/2026): **consegnati**. Alla correzione: rev. 0 «emessa prima dell'archivio» con
  la data di consegna; poi rev. 1 con PDF, «sostituisce il rapporto n. … rev. 0» e motivo (carico dell'eccentricità errato;
  campi Bilancia e Committente corretti).

## Codice
Core: `Entita/RapportoEmesso.cs`, `Servizi/MotoreRapportiEmessi.cs` (regole pure, test in `RapportiEmessiTest.cs`).
Documenti: `CartaIntestataRapporti.Emissione`. Web: `Servizi/ServizioRapportiEmessi.cs`, `Controllers/RapportiEmessiController.cs`,
azioni `api/{modulo}/{id}/emetti` nei quattro controller, `wwwroot/js/moduli/rapporti-emessi.js`.
