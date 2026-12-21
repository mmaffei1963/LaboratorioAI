# Ricerca dei controlli anche dai parametri

Definizione approvata da Mirko Maffei il 21/12/2026. Vale in **Preventivi** («Aggiungi controllo esistente»),
**Preventivi consulenza** (analisi di laboratorio, anche nei pacchetti) e **Proposta controlli** («Parti da un controllo» e
«Aggiungi i metodi di un altro controllo»).

## Perché
Il commerciale cerca spesso per quello che il cliente chiede («legionella», «istamina», «ph cloro»), mentre la ricerca
guardava solo il titolo ArcLab e l'ID. Misure del 21/12/2026 sui controlli attivi: legionella 9 → 11 controlli, cloro 21 → 74,
coli 27 → 748, istamina 14 → 14. Per questo contano l'ordine (i più usati prima) e i parametri mostrati nel suggerimento.

## Regole
1. **Dove cerca**: ID del controllo, titolo ArcLab, titolo per il cliente (quello che va al cliente), nomi dei parametri
   (ArcLab, denominazione della riga, glossario dei parametri), metodo e norma (RifMetodo, RifBiblio, sigla), matrici del
   controllo (ArcLab `ControlloPerMatrice`, escluse le righe «Esclusione»).
2. **Come**: senza maiuscole, accenti e punteggiatura (stessa normalizzazione di `RicercaNomi`); tutte le parole scritte
   devono esserci, in qualunque ordine e anche in campi diversi («legionella acqua»).
   Le parole di 1–2 caratteri valgono solo come **inizio di parola** («e. coli» → «Escherichia coli», «ph»); le più lunghe
   anche dentro la parola («coli» trova anche «coliformi»).
3. **Ordine**: prima l'ID scritto per intero, poi i controlli più usati negli ultimi 2 anni (campioni distinti), poi il titolo.
   Al massimo 30 suggerimenti (50 in Preventivi consulenza).
4. **Suggerimento**: «ID · titolo · matrice (+n) · usato N volte in 2 anni», il titolo per il cliente se diverso, e fino a 3
   parametri trovati con le parole evidenziate (prima uno per ogni parola cercata). In Preventivi resta la fascia di prezzo
   delle commesse attive.
5. **Solo controlli attivi** (`Controllo.Attivo = 1`).
6. In Preventivi la casella «cerca solo per ID» resta com'è (filtro locale). Se il server non risponde, le pagine tornano al
   filtro sul solo titolo.

## Codice
Core: `Servizi/RicercaControlli.cs` (motore puro, test `RicercaControlliTest.cs`). Dati: `RepositoryControlli.DatiIndiceRicercaAsync`
(ArcLab, solo SELECT). Web: `Servizi/ServizioRicercaControlli.cs` (indice in memoria per 10 minuti, con titoli per il cliente e
glossario), `Controllers/RicercaControlliController.cs` (`api/controlli-ricerca`), `wwwroot/js/ricerca-controlli.js`, usato da
`preventivi.js`, `preventivi-consulenza.js`, `controlli.js`. Nessuna migrazione.
