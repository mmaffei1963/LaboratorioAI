> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-offerte-portale.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Offerte sul portale clienti — definizione (17/11/2026)

Progetto: nuova sezione **«Offerte»** nel Portale clienti (LaboratorioAI.Portale), con l'offerta di laboratorio del cliente costruita dalle sue commesse ArcLab. Decisioni di Mirko del 17/11/2026. Stato: **definita, da realizzare**.

## 1. Fonte dati e regole fisse
- **Sola lettura su ArcLab** (`LabAnalisiDati`): `commessa`, `controllo`, insediamenti/clienti, metodi del controllo. Nessuna scrittura.
- Commesse considerate: **di laboratorio** (`IdTipoCommessa = 3`, `CostantiArcLab.TipoCommessaLaboratorio`), **attive** (`DataScadenzaInc IS NULL`), con `IDControllo` valorizzato e `PrezzoControllo > 0`. **Comprese le «non fatturare»** (`NonFatturare = 1`).
- L'offerta è **per cliente** (ArcLab `IDCliente`), mentre in ArcLab le commesse sono per insediamento: si raggruppano tutte le commesse degli insediamenti del cliente per `IDControllo`.
- Il portale lavora già per cliente ArcLab (sessione cliente; l'operatore sceglie il cliente).
- La tabella `commessa` non ha una data di modifica (colonne verificate il 17/11: c'è `DataUltimoRinnovo`, non una data di variazione) → serve lo storico in LaboratorioAI (§4).

## 2. Stesso controllo su più insediamenti (regole A-D)
Chiave: `IDControllo`. Confronto tra le commesse del cliente su `PrezzoControllo` e `DescrIncarico`:

| Caso | Prezzo | Descrizione incarico | Sul portale | Anomalia |
|---|---|---|---|---|
| A | uguale | uguale | una sola riga | no |
| B | uguale | diversa | tutte le righe | **sì** |
| C | diverso | diversa | tutte le righe | no |
| D | diverso | uguale | una riga, **prezzo più alto** | **sì** |

Le anomalie B e D si mostrano sul portale secondo le regole e intanto si segnalano per correggerle (§5).

## 3. Struttura della pagina «Offerte» (e del PDF)
1. **OGGETTO: Analisi di laboratorio su Vs. prodotti**
2. Testo: «A seguito della Vs. gentile richiesta Vi sottoponiamo la nostra migliore offerta. Per ogni contatto relativo alle offerte il rif. è l'Amministratore Unico: Dott. Daniele Vaccarini, email: dvaccarini@mare-a.com. Per ogni contatto relativo ad aspetti tecnici il rif. è il Direttore del Laboratorio: Dott. Mirko Maffei, email: mmaffei@mare-a.com».
3. **ALL.1 OFFERTA ANALISI DI LABORATORIO**: tabella con colonne
   - **Cod. Controllo** = `commessa.IDControllo`
   - **Incarico** = `commessa.DescrIncarico`
   - **Costo** = `commessa.PrezzoControllo` (€, IVA esclusa)
   - **Data incarico** = `commessa.DataCommessa`
   - **Ult. modifica** = all'inizio `DataCommessa`, poi la data dell'ultima variazione registrata (§4), con **etichetta** che dice quale variazione.
4. **DETTAGLIO INCARICO**: una tabella per ogni controllo (titolo «Cod. – Incarico»), colonne **Denominazione / Metodo / Accr.**, con «§» per le prove in subappalto, nota sotto la tabella e riquadro giallo sul subappalto: **stessa resa dell'allegato tecnico, sezione Analisi, degli Ordini di accettazione** (riusare lo stesso codice).
5. Sotto il dettaglio, testi fissi:
   - **Modalità e termini di accettazione offerta:** «Si fa riferimento alle condizioni generali di fornitura vigenti».
   - **Condizioni economiche:** «I prezzi si intendono al netto di IVA»; «L'offerta è valida fino alla scadenza dell'anno solare. All'inizio di ogni anno solare, se non interviene una nuova offerta, questa si intende tacitamente rinnovata e i prezzi vengono adeguati secondo l'indice nazionale ISTAT dei prezzi al consumo.»; «I campioni si intendono franco ns. laboratorio».
   - **Modalità e termini di pagamento:** «Rimessa diretta o RiBA».
   - **Condizioni generali di fornitura:** Vedi «Condizioni generali di fornitura» all'indirizzo http://www.mare-a.com/laboratorio-analisi
- **Scarico in PDF** dal portale, con il formato delle offerte già esistente (GeneratoreOffertaPreventivo / TestiOfferta).

## 4. Storico delle variazioni (in LaboratorioAI, non in ArcLab)
- LaboratorioAI tiene una **fotografia** di ogni commessa considerata: prezzo, descrizione incarico, controllo, elenco metodi/prove del controllo.
- Prima lettura = situazione di partenza, «Ult. modifica» = `DataCommessa`. Le variazioni precedenti all'attivazione non sono ricostruibili.
- **Confronto notturno** con ArcLab; per ogni differenza si registra una **variazione** con data ed etichetta. Tipi (tutti fanno scattare il popup):
  - prezzo cambiato («Prezzo aggiornato: da X a Y € (+n%)»);
  - descrizione incarico cambiata;
  - metodi del controllo cambiati;
  - controllo nuovo (commessa nuova) o tolto (commessa scaduta/rimossa).
- **Aggiornamento ISTAT**: se a gennaio tutti i prezzi del cliente cambiano della stessa percentuale, l'etichetta diventa «Aggiornamento ISTAT <anno>».
- Tabelle nuove in LaboratorioAI con migrazione EF Core (nomi in italiano al plurale, `Id<Entità>`, date UTC, nessuna cancellazione fisica).

## 5. Popup e anomalie
- **Popup sul portale** per ogni variazione non ancora vista: resta finché il cliente non lo chiude; chiuso non ricompare per quella variazione. Si registra chi l'ha chiuso, quando, IP e browser (come per le firme), come prova della comunicazione.
- **Anomalie B e D**: pagina interna in LaboratorioAI «Anomalie offerte» con l'elenco di tutti i clienti, e **mail a refertazione@mare-a.com** solo con le anomalie **nuove** (riepilogo periodico, invio con Brevo).

## 6. Da verificare in realizzazione
- Se escludere anche `Chiuso = 1` oltre a `DataScadenzaInc IS NULL`.
- `ScontoCommessa`: oggi non considerato (Costo = `PrezzoControllo` come chiesto).
- Permesso interno per la pagina «Anomalie offerte» (nuovo permesso in `Permessi.Tutti` e `DatiIniziali.Catalogo()`).
- Frequenza della mail delle anomalie (giornaliera o settimanale).
