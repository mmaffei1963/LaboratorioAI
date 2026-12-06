> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-richieste-analisi-privati.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Richieste analisi privati (Mod. Com. 05B) — definizione e stato

Data: 05/11/2026. Realizzata e installata sul PC di sviluppo. Manca la migrazione EF (`RichiesteAnalisiPrivati`).

## Scopo
Questa pagina raccoglie al banco i dati del modulo «Richiesta di analisi e accettazione delle condizioni – Clienti privati». Il modulo si stampa in Word, compilato oppure in bianco, insieme alle Condizioni di Fornitura per i privati.

È una maschera a sé e non un'opzione dei Preventivi, perché documento, dati e flusso sono diversi. Riusa però le commesse ArcLab e il catalogo dei metodi.

## Decisioni di Mirko
- **Codici dei documenti:**
  - il modulo di richiesta è il **Mod. Com. 05B Rev. 0**;
  - le Condizioni di Fornitura per i privati sono il **Mod. Com. 05A Rev. 0** (la bozza diceva 06);
  - l'informativa privacy per i privati è il **Mod. Com. 05C Rev. 0** (da redigere).
- **Condizioni fuori dal modulo:** il modulo non le contiene più ma le richiama con codice e revisione, nella frase iniziale e nei riquadri 4 e 5. Al banco si consegnano sempre al cliente, stampate, le Condizioni 05A e l'informativa 05C; si firma solo il modulo. Quando cambia la revisione delle Condizioni va aggiornato anche il richiamo nel modulo.
- **Pagamento:** campo «alla consegna del Campione / alla consegna del Rapporto di Prova». L'Art. 8.2 diventa: «Il pagamento avviene alla consegna del Campione oppure, se indicato nel modulo, alla consegna del Rapporto di Prova.»
- **Prezzi:** sono quelli delle commesse in vigore del cliente con codice contabilità MAF2 («Spettabile cliente») e si stampano IVA inclusa (22%).
- **Contenitore:** tipo dalla tabella ArcLab Imballaggio, più la casella «fornito dal Laboratorio / del Cliente».
- **Legionella:** riconosciuta dal nome del controllo o del metodo che contiene «legionell».
- **Tempi proposti:**
  - 10 giorni lavorativi per le prove interne;
  - 20 se c'è Legionella o una prova esterna.
  - Vale il tempo più lungo tra i controlli e il campo si può correggere a mano.
- **Numerazione:** PRIV-anno/numero.
- **Temperatura di ricevimento:** si compila nella maschera.
- **Giudizio di conformità:**
  - si stampa sempre, anche «non richiesto», così resta traccia della scelta del cliente (Art. 5.2);
  - se è richiesto, servono la norma e il supplemento di 50 € IVA inclusa, che si aggiunge al totale;
  - la tendina propone le norme che hanno limiti validati per quella matrice in Limiti normativi; si può anche scrivere a mano.
- **Privacy:** l'accesso è limitato al permesso `richiesteprivati.gestione`. I dati si tengono quanto i rapporti di prova (5 anni).

## Dati
- Tabelle `preventivi.RichiesteAnalisiPrivati` e `preventivi.RigheRichiestaAnalisiPrivati`.
- Per ogni riga si conserva una copia del prezzo e dei metodi al momento dell'inserimento: le righe già salvate non cambiano se cambia la commessa.
- Cancellazione solo logica (Attivo / DataCancellazione).

## Modello Word
- Le Condizioni separate sono nel file docs/Condizioni_Fornitura_Clienti_Privati_Mod_Com_05A_Rev0_BOZZA.docx, con l'Art. 8.2 corretto e l'art. 11.1 che richiama il 05C.
- Il modulo è `wwwroot/docx/Modulo_Richiesta_Analisi_Privati.docx` e contiene solo il modulo, con i segnaposto {{NOME}}, {{PROVE}} ecc.
- Si può modificare con Word lasciando i segnaposto come sono.
- Dalla bozza sono stati tolti l'allegato interno (confronto con la Rev. 19 e domande per l'Avv. Gaudenzi) e i segni di revisione.
- In intestazione resta «del __/__/2026 – BOZZA»: va aggiornato quando il testo è approvato.

## Punti aperti
- Redigere l'informativa privacy Mod. Com. 05C.
- Chiedere all'Avv. Gaudenzi se la consegna delle Condizioni in copia separata basta.
- Sovrapposizione con «Ordini di Accettazione → Stampa da firmare» per i privati: decidere se il nuovo modulo la sostituisce.
- Parere dell'Avv. Gaudenzi sulle Condizioni (bozza).

## Aggiornamento 06/11/2026 — Ordine di Accettazione per i privati
- Il documento stampato è ora l'**Ordine di Accettazione per i privati** (Mod. Com. 05B), con lo stesso aspetto degli Ordini di Accettazione. Il modello con i segnaposto non è più usato.
- **Contenuto dell'Ordine:**
  - riepilogo dei controlli con prezzo IVA inclusa, poi totale, di cui imponibile e di cui IVA;
  - pagamento e consegna del Rapporto di Prova;
  - riquadro delle condizioni (verifica, prelievo e rappresentatività, rapporto/giudizi/tempi, condizioni di fornitura), riscritto sulle Condizioni per i privati Mod. Com. 05A;
  - allegato tecnico con: prelievo eseguito da Cliente, comunicazione anticipata dei fuori limite, giudizio di conformità e pareri, tempi, prove per controllo con il simbolo §;
  - sottoscrizione (Cliente e MARE.A), approvazione specifica (artt. 1341-1342 c.c.) e consenso facoltativo alle comunicazioni commerciali.
- **Predefiniti nella maschera:** fuori limite «no», giudizio e pareri «no». Il consenso lo sceglie il cliente, oppure si registra sì/no. L'autocontrollo per i privati non si indica.
- **Nuovi campi** ComunicazioneFuoriLimite e ConsensoComunicazioni: serve la migrazione `RichiestePrivatiOrdine`.
- **Supplemento del giudizio:** è IVA inclusa e nel totale imponibile entra scorporato (50 € = 40,98 € + IVA).
