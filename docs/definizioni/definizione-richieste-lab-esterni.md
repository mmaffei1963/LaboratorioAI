> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-richieste-lab-esterni.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Richieste a laboratori esterni — definizione e stato

Data: 02/12/2026. Richiesta di Ludo: affidare analisi nuove a un laboratorio esterno (es. CSA) senza passare dalla «richiesta analisi lab ext» di ArcLab, che non si può usare quando i parametri non sono ancora in commessa. Realizzata (pacchetto richieste_lab_esterni.tgz); migrazione `RichiesteAnalisiEsterne` da creare.

## Decisioni di Mirko
- Vale per tutti i laboratori esterni dell'elenco ArcLab (CSA compreso).
- Richiesta al laboratorio: PDF scaricabile o inviato per e-mail dal programma ai contatti del laboratorio (tabella ContattiLaboratoriEsterni), copia e risposte a refertazione@. Schema sul modello ArcLab (esempio EPTA): Spettabile + indirizzo, data, oggetto, cliente/insediamento, campioni, parametri e metodo, consegna entro N giorni lavorativi, firma del Direttore del Laboratorio.
- Richiesta di inserimento commessa: a Bertozzi (Impostazioni documenti «RichiesteEsterne.EmailCommessa»).
- Nessun costo del laboratorio esterno nella richiesta.
- La usa chi fa le offerte (permesso preventivi.gestione); menu Commerciale, dopo «Proposta controlli».

## Campi
Laboratorio (preselezionato l'ultimo usato), indirizzo (si ripropone quello dell'ultima richiesta allo stesso laboratorio), data, offerta del laboratorio, giorni di consegna (10), e-mail risultati (refertazione@), campioni (dal codice lotto ArcLab: protocollo lotto/campione, matrice e denominazione, data ricevimento; o a mano), parametri (catalogo metodi ArcLab con quelli del laboratorio per primi, o liberi), cliente/insediamento (dal lotto o a mano; casella «mostra il cliente al laboratorio»), note per il laboratorio, note per la commessa.

## Stati
Bozza → Inviata (al laboratorio) → Commessa inserita; Annullata. Duplica crea una copia senza campioni.
