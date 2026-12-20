# Pubblicazione nel portale

Definizione approvata da Mirko il 20/12/2026 (analisi e proposta dello stesso giorno), realizzata lo stesso giorno.

## 1. Perché
Decidere da LaboratorioAI cosa vedono i clienti nel portale (portale.mare-a.com), sezione per sezione, e provare una
sezione nuova con pochi clienti prima di accenderla per tutti. Gli Ordini di accettazione non compaiono più da soli:
ognuno si pubblica a mano, con un PDF fisso e la traccia di chi e quando.

## 2. Le sezioni e come decidevano prima
| Sezione | Codice | Prima della pagina |
|---|---|---|
| Campioni | `campioni` | sempre accesa; campioni del cliente da ArcLab |
| Offerte | `offerte` | sempre accesa; calcolata al momento dalle commesse attive |
| Ordini di accettazione | `ordini` | automatica: tutti i lotti ricevuti; PDF generato al momento, se il lotto è pronto |
| Documenti | `documenti` | sempre accesa; documenti pubblicati su Palomar (regole fisse) |
| Condizioni e firme | `condizioni` | pagine «Indica il Firmatario» e «Firma», solo con il link personale (non nel menu) |

Tracciabilità non è nel portale (Tracciato è un'applicazione separata).

## 3. Regole
- Pagina **Impostazioni → «Pubblicazione nel portale»** (`/PubblicazionePortale`), permesso nuovo **`portale.pubblicazione`**.
- Per ogni sezione: **Spenta** / **Solo clienti di prova** / **Accesa per tutti**.
  - Spenta: la scheda non compare nel menu; gli indirizzi rispondono «Sezione non disponibile» (le pagine di Condizioni e
    firme: «Pagina non disponibile»). Il controllo lo fa il portale sul server, non solo il menu.
  - Solo clienti di prova: elenco per sezione, scelto con la ricerca clienti di «Codice cliente portale». Togliere un
    cliente lo disattiva (resta nello storico). L'elenco si può preparare prima di passare a «prova».
- Gli **operatori MARE.A** (Microsoft 365) vedono sempre tutte le sezioni, con la nota «spenta per i clienti» / «solo
  clienti di prova».
- I cambi valgono nel portale **entro 30 secondi** (memoria breve dello stato). Se le tabelle non ci sono ancora
  (portale pubblicato prima della Web), il portale si comporta come prima: tutto acceso, Ordini automatici.
- Conferme: spegnere una sezione; togliere «Condizioni e firme» da «accesa per tutti» (i link già mandati smettono di
  funzionare per i clienti fuori dall'elenco); cambiare il modo degli Ordini.
- **Stati iniziali** (decisione di Mirko): tutte le sezioni accese per tutti; solo gli Ordini in modo **manuale**.

## 4. Ordini di accettazione: automatica o manuale
- **Automatica**: come prima.
- **Manuale**: il cliente vede l'Ordine di un lotto solo dopo **«Pubblica»** nella pagina Ordini di Accettazione
  (permesso nuovo **`ordini.pubblica`**, separato da quello delle impostazioni).
  - «Pubblica» genera il PDF dell'Ordine (stesso documento del portale: revisione delle Condizioni in vigore alla data di
    ricezione) e lo salva **fisso** su disco: una versione, con chi e quando. Solo lotti pronti; mai i privati (MAF2).
  - Con la versione si salva l'**impronta dei dati del lotto** (testata, cliente, insediamento, controllo e prezzo,
    campioni e analisi letti da ArcLab). Se in seguito l'impronta cambia, la pagina segnala **«⚠ modificato dopo la
    pubblicazione»** e permette **«Ripubblica»**: nuova versione, la precedente resta nello storico. Il controllo si fa
    sui lotti mostrati (al massimo 300 per volta).
  - **«Ritira»** con motivo obbligatorio: il cliente non vede più l'Ordine (nessun ritorno alla versione precedente).
    Si può pubblicare di nuovo (nuova versione).
  - Storico per lotto: versioni, chi ha pubblicato o ritirato, quando, motivo, PDF di ogni versione.
  - **«Pubblica tutti i lotti pronti»** (solo modo manuale, con conferma): lotti pronti del periodo che il cliente oggi
    non vede, a blocchi di 10 con avanzamento e «Ferma»; i lotti già pubblicati con gli stessi dati si saltano. Da fare
    una volta dopo la pubblicazione (periodo proposto: dal 16/09/2026, data del Mod. Acc. 01 Rev. 0).
- Nessuna email al cliente alla pubblicazione (per ora).

## 5. PDF su disco, non nel database
Un PDF di Ordine pesa circa 220 KB e i lotti sono circa 13.000 l'anno (quasi 3 GB l'anno): il database di produzione è
SQL Server Express (limite 10 GB). I PDF stanno nella cartella dell'impostazione **`Portale.CartellaOrdiniPubblicati`**
(Impostazioni documenti), con nel database percorso, nome e SHA-256. La cartella:
- va fuori da `Produzione\Web` e `Produzione\Portale` (i backup della pubblicazione copiano quelle cartelle);
- LaboratorioAI ci scrive, il portale ci legge: tutti e due i siti devono avere accesso;
- vuota: in produzione non si pubblica (messaggio chiaro); in sviluppo `App_Data\OrdiniPortale`.
Ogni file ha nel nome lotto e versione e non si sovrascrive mai.

## 6. Audit
- `portale.sezione.stato` (prima/dopo), `portale.ordini.modo`, `portale.prova.aggiunto`, `portale.prova.tolto`;
- `portale.ordine.pubblicato`, `portale.ordine.ripubblicato` (con versione precedente e «modificato dopo la
  pubblicazione»), `portale.ordine.ritirato` (con motivo).

## 7. Dati
Migrazione `20261220180824_PubblicazionePortale` (schema `portale`, solo tabelle nuove):
- `portale.SezioniPortale`: IdSezionePortale, Codice (univoco), Stato (0 spenta, 1 prova, 2 tutti), OrdiniManuali,
  ModificatoDa, DataModifica; 5 righe iniziali.
- `portale.ClientiProvaPortale`: IdClienteProvaPortale, IdSezionePortale, IdClienteArcLab, RagioneSociale, Attivo,
  AggiuntoDa, DataAggiunta, RimossoDa, DataRimozione; univoco (sezione, cliente) sulle righe attive.
- `portale.PubblicazioniOrdini`: IdPubblicazioneOrdine, IdLotto, Versione (univoco con IdLotto), CodLotto,
  IdClienteArcLab, Cliente, DataRicezione, NumeroCampioni, ImprontaDati, HashPdf, PercorsoFile, NomeFile, PubblicatoDa,
  DataPubblicazione, Ritirato, RitiratoDa, DataRitiro, MotivoRitiro.

## 8. Pubblicazione in produzione
Prima `Pubblica-Produzione.bat` (Web: pagina e migrazione, che si applica all'avvio), poi `Pubblica-Portale.bat`
(controlli del portale). Prima di pubblicare gli Ordini: impostare la cartella dei PDF e verificare che il portale la
legga; assegnare i permessi; poi «Pubblica tutti i lotti pronti».
