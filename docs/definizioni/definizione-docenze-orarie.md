# Docenze a ore dei consulenti nei corsi pubblici

Definizione approvata da Mirko il 19/12/2026 (segnalazione di Remedia: mancavano le docenze nei corsi pubblici,
ore confermate da Selene). Realizzata lo stesso giorno. **Nessun importo personale in questo file**: le tariffe
stanno solo nei contratti, nel database.

## 1. Perché
- Le righe di fattura dei **corsi pubblici** (voci O62, OHA, FPS, FOA…, centro FOR) **non hanno la COMMESSA**: non
  entrano nella voce f) «docenze sue», che prende solo le righe di formazione con la commessa del consulente.
- Anche con la commessa, la f) (percentuale del fatturato del corso) non va bene per un corso pubblico con più docenti.
- Le docenze a ore pagate finora erano visibili solo come fatture del consulente sul centro FOR (De Angelis,
  Bacchiani, docenze HACCP). Remedia nel 2026 non ha fatture FOR.

## 2. Regole
- **Corsi aziendali** con la commessa del consulente: restano nella voce f) come prima.
- **Corsi pubblici** (righe senza commessa): le ore si registrano a mano nella pagina **«Docenze a ore»**
  (`/DocenzeOrarie`): data, corso, tipo (**Sicurezza** nei luoghi di lavoro / **Altro**), ore (una riga per giorno,
  al massimo 24), tariffa, note. Vale per tutti i consulenti a percentuale attivi.
- **Tariffa**: dal contratto valido alla data della docenza (due tariffe orarie nel contratto: sicurezza e altro).
  Si può cambiare sulla singola riga solo con **nota obbligatoria**, registrata nell'audit (con la tariffa del
  contratto e il segno «diversa dal contratto»). Se il contratto non indica la tariffa, serve la nota.
- **Importo** = ore × tariffa. Nell'anno della data della docenza.
- **Riepilogo** (Spettanze consulenti e Le mie spettanze, vista dell'anno): **dovuto** (ore registrate non annullate),
  **già fatturato** (sue fatture sui centri «docenze a ore», es. FOR), **da fatturare** = dovuto − già fatturato.
  Il conguaglio a percentuale (maturato − acconti) non cambia. Excel: tre righe nel riepilogo e foglio «Docenze a ore».
- **Doppio conteggio**: la pagina avvisa (non blocca) se
  - la stessa docenza (stessa data, stesso corso) è inserita due volte;
  - ci sono fatture di formazione con la commessa del consulente (voce f) da 7 giorni prima a 60 giorni dopo la
    docenza: se è lo stesso corso, le ore vanno annullate.
- **Nessuna cancellazione**: si annulla con motivo obbligatorio (la riga resta, barrata, e non conta). Ogni
  inserimento, modifica e annullamento nell'audit («spettanze.docenza.nuova / modifica / annullata»).
- **Anno chiuso** (chiusura delle spettanze): le docenze di quell'anno non si cambiano; il dovuto si congela in
  `AnniSpettanzeChiusi.DocenzeOrarieRegistrate`.

## 3. Permessi
- Permesso nuovo **«spettanze.docenze»**: solo inserire, modificare e annullare le docenze a ore. Chi lo ha vede solo
  la pagina «Docenze a ore» (docenze, ore, tariffa, importo delle righe), **non** compensi, contratti o riepiloghi.
  Lo assegna Mirko (a sé e a Selene).
- Le tariffe nei contratti le gestisce chi ha il permesso di gestione delle spettanze.

## 4. Dati
- Tabella `provv.DocenzeOrarieConsulenti` (consulente, data, corso, tipo, ore, tariffa, note, annullamento, modifica).
- `provv.ContrattiConsulenti`: `TariffaDocenzaSicurezza`, `TariffaDocenzaAltro` (vuote = non indicate).
- `provv.AnniSpettanzeChiusi`: `DocenzeOrarieRegistrate`.
- Migrazione `20261219184557_DocenzeOrarieConsulenti`.
