# Valutazioni specifiche con le scadenze (Clienti per servizio)

Richiesta di Selene (consulenti Sicurezza), analisi e proposta del 21/12/2026, approvata da Mirko il 21/12/2026.
Realizzata nella pagina **Commerciale → Clienti per servizio**, scheda **«Valutazioni specifiche»**.

## 1. Scopo
All'inizio dell'anno il consulente vede quante valutazioni specifiche scadono, per tipo
(«nel 2027: N stress lavoro correlato, N rumore, N vibrazioni…»), e per ogni cliente quali.

## 2. Cosa c'è nei dati (analisi del 21/12/2026, sola lettura)
- **ArcLab, tipi di incarico**: 93 DVR, 109 piano di emergenza, 96–108 valutazioni specifiche (gestanti, minori, chimico,
  cancerogeni, rumore, vibrazioni, biologico, MMC, movimenti ripetuti, stress, videoterminali, microclima, ATEX).
  ROA e CEM non esistono. Le specifiche sono quasi inutilizzate (da 0 a 9 commesse per tipo); DVR ~400, emergenza ~250.
  Commesse con data affidabile dal 2022.
- **Fatture AZW (voce 626, dal 2019)**: DVR ~360 clienti, emergenza ~260; specifiche da 1 a 9 clienti per tipo; ROA e CEM nessuno.
- Fuori dalla voce 626 «chimico» e «biologico» sono quasi sempre analisi o produzione biologica: **si cerca solo nella voce 626**.
- Molte valutazioni sono **dentro il DVR** o nella gestione annuale senza una riga a parte: per questo servono la data a mano
  e «compresa nel DVR».

## 3. Regole
1. **Clienti**: quelli con Sicurezza o RSPP esterno nel periodo scelto (stesso calcolo dell'elenco). Filtro per consulente
   = consulente che segue Sicurezza o RSPP esterno. Filtro **Cliente** come nell'Elenco (suggerimenti dopo 3 caratteri, parole
   parziali, sede, comune, P.IVA, C.F., codice; solo clienti di Sicurezza/RSPP): vale per elenco, riepilogo ed Excel da compilare
   (correzione del 21/12/2026).
2. **Tipi** (tabella `clienti.TipiValutazione`): nome, periodicità in anni, parole, tipo di incarico ArcLab, «è il DVR», ordine,
   attivo. Iniziali: DVR, piano di emergenza, i tipi ArcLab 96–108, ROA, CEM. **Periodicità tutte vuote**: le compilano i consulenti
   (1–20 anni; vuota = non decisa). Modificabili dalla pagina, con audit; non si cancellano, si disattivano.
3. **Data trovata nei dati** (si ricalcola, non si salva), la più recente fra:
   - commesse ArcLab del tipo di incarico collegato: data dell'ultima prestazione già fatta, altrimenti data della commessa;
   - fatture AZW della voce 626 la cui descrizione contiene una delle parole del tipo. Le parole fino a 4 lettere (DVR, MMC,
     ROA, CEM, ATEX) valgono come parola intera («cem» non trova «cemento»); le altre all'inizio di una parola («rumor» → «rumore»).
   - Date future e date prima del 2005 (valori di comodo in ArcLab) non contano.
   - Una riga «DVR rumore» conta sia per il DVR sia per il rumore: se serve, il consulente corregge a mano.
4. **Per cliente e tipo** (tabella `clienti.ValutazioniCliente`, una riga per cliente e tipo):
   - **data a mano**: vale più di quella trovata nei dati (valutazioni fatte prima dei dati o fuori fattura); vuota = dati;
   - **compresa nel DVR**: la valutazione prende la data dell'ultimo DVR del cliente quando questa è più recente
     (anche per i DVR futuri); se la data a mano è più recente del DVR, resta quella. Il DVR non può essere compreso in sé stesso.
     Azione rapida per cliente: «Le valutazioni spuntate prendono la data del DVR» (salva tutte le spunte insieme);
   - **non dovuta**, con nota facoltativa: nessuna scadenza, non conta nel riepilogo.
   - Data a mano: non futura. Audit prima/dopo su ogni modifica; nessuna cancellazione (si svuotano i campi).
5. **Scadenza** = data + periodicità. Stato: Scaduta, Scade quest'anno, In regola, Senza data, Senza periodicità, Non dovuta.
6. **Riepilogo** per anno di scadenza e tipo: «già scadute», poi gli anni, in fondo «da completare» (manca data o periodicità).
   Un clic su un numero filtra l'elenco.

## 4. Prima compilazione con Excel
- «Scarica Excel da compilare» (per il consulente scelto): una riga per cliente × tipo con data trovata e fonte;
  colonne gialle da compilare: data a mano, compresa nel DVR (sì/no), non dovuta (sì/no), nota.
- «Importa Excel»: **anteprima** delle sole righe che cambiano (prima → dopo) e delle righe con errori (cliente o tipo sconosciuto,
  data non valida o futura, righe ripetute), poi «Salva le modifiche». Al salvataggio si ricontrolla tutto; **audit su ogni riga**
  più un riepilogo dell'import.

## 5. Dove sta nel codice
- Motore puro: `src/LaboratorioAI.Core/ClientiPerServizio/ValutazioniSpecifiche.cs` (test `ValutazioniSpecificheTest`).
- Servizio: `src/LaboratorioAI.Web/Servizi/ServizioValutazioniSpecifiche.cs`; controller `ValutazioniSpecificheController.cs`.
- Pagina: scheda in `Views/ClientiPerServizio/Index.cshtml`, script `wwwroot/js/moduli/clienti-valutazioni.js`
  (`/ClientiPerServizio#valutazioni` apre direttamente la scheda).
- Permesso: lo stesso della pagina (`clienti.perservizio`). ArcLab e AZW in sola lettura (copie notturne).
- Migrazione `ValutazioniSpecifiche` (21/12/2026): tabelle `clienti.TipiValutazione` e `clienti.ValutazioniCliente`.
