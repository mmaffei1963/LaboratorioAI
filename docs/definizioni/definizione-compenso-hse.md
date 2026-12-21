# Compenso HSE — definizione (approvata da Mirko il 21/12/2026)

## Perché
HSE SRLS è un partner che ci porta clienti. Gli spetta un compenso in percentuale su quanto quei clienti ci pagano.
I suoi clienti sono quelli con **codice venditore `HSE`** in AZW (`ANACF.CODVET`). Serve una pagina che calcoli il compenso
per un periodo, lo documenti (clienti, fatture, incassi, righe) e registri i pagamenti, senza ricalcolare quelli già fatti.

## Decisioni
- **Pagina nuova** «Compenso HSE» (`/CompensoHse`), non il modulo Segnalatori: là la base è il solo perimetro analisi con
  trimestri chiusi insieme alle provvigioni; qui la base è **tutto il fatturato del cliente** (imponibile di tutti i servizi,
  `NettoTotale`), con periodi liberi.
- Intervallo di date a scelta; percentuale modificabile, **15% predefinito** (impostazione `CompensoHse.PercentualePredefinita`).
- Base a scelta, IVA esclusa:
  - **Riscosso** (predefinita): incassi con **data nel periodo**, qualunque sia la data della fattura, riportati a imponibile
    (incasso × imponibile ÷ totale fattura). Incasso parziale: conta la parte pagata; insoluti: zero (colonna «da incassare»
    solo informativa); storni e rimborsi riducono. Le note di credito **non** si tolgono (riducono già l'incassato).
  - **Fatturato**: imponibile delle fatture del periodo meno le note di credito del periodo.
- Se il totale IVA compresa di una fattura è stimato dall'importazione (imponibile × 1,22) si mostra un avviso.
- Compenso per cliente = base × percentuale arrotondato al centesimo; il totale è la somma.
- Dati: importazione notturna di AZW già in LaboratorioAI (`provv.AzwClienti/AzwFatture/AzwIncassi/AzwNoteCredito`,
  `dir.VociDocumentiVenditaAzw` per le righe). AZW e ArcLab in **sola lettura**.

## Clienti già presenti prima di HSE
- Inizio della collaborazione: impostazione `CompensoHse.InizioCollaborazione` (01/01/2026).
- Prima attività del cliente = la più vecchia fra prima fattura AZW e prima commessa ArcLab. Se è prima dell'inizio, la pagina
  mostra «cliente già presente prima di HSE» finché il cliente non ha un'eccezione o una conferma.
- Al 21/12/2026 sono 3293, 4945, 4952, 6296: **restano inclusi** senza eccezioni; Mirko decide dalla pagina prima del primo pagamento.

## Eccezioni per cliente (`provv.EccezioniCompensoPartner`)
- Tipi: **escluso** (resta in elenco a zero), **incluso dal** (contano fatture, loro incassi e note da quella data),
  **incluso confermato** (conta per intero, toglie l'avviso). Motivo obbligatorio.
- Una sola eccezione attiva per cliente; si modifica o si disattiva, mai si cancella. Audit su ogni modifica.

## Registro dei pagamenti (`provv.PagamentiCompensoPartner`)
- «Registra pagamento» salva periodo, base, percentuale, importo base, compenso, numero clienti, il dettaglio per cliente
  (JSON), riferimento, note, chi e quando. Solo periodi già conclusi e non sovrapposti ad altri pagamenti.
- Un periodo compreso in un pagamento mostra i dati registrati e **non si ricalcola**; un periodo sovrapposto in parte è solo
  informativo e non si registra. La pagina propone come inizio il giorno dopo l'ultimo periodo pagato.
- Errore: «Annulla» con motivo (resta barrato, audit); il periodo torna libero. Nessuna cancellazione.

## Permessi
`direzione.consulta` oppure `provvigioni.gestisci` (permessi esistenti). Menu «Amministrazione». Excel: clienti, fatture,
righe di fattura, totali (o il pagamento registrato).
