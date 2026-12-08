# Qualità – Fascicoli metodo in serie

Definizione approvata da Mirko l'08/12/2026 e realizzata lo stesso giorno. Vedi anche `definizione-qualita-fascicolo-metodo.md`
(contenuto del singolo fascicolo) e la voce del CHANGELOG del 08/12/2026.

## Scopo
Preparare in una volta i fascicoli di molti metodi accreditati, per il riesame della direzione e le visite ACCREDIA, ognuno
con i suoi periodi, e stamparli in **un unico PDF**.

## Pagina di scelta (Qualità › Fascicoli metodo in serie, permesso `qualita.consulta`)
- **Impostazioni generali** in alto:
  - periodo PT, periodo prove in doppio, periodo χ² diluizioni: ultimi 4 / 6 / 8 / 10 anni fino a oggi (predefinito 4);
  - tipo di PT: tutti / solo esterni / solo interni.
- **Elenco** dei metodi accreditati. Le revisioni con lo stesso parametro e riferimento normativo sono unite, come nel
  Fascicolo metodo. Colonne:
  - spunta, parametro / metodo, reparto (della PP, altrimenti proposto), matrice (Acque / Alimenti / Superfici), PP collegata;
  - ultimo PT di sempre secondo il tipo scelto, con **E** (esterno) o **I** (interno) accanto alla data;
  - numero di PT, prove in doppio e χ² nei periodi predefiniti;
  - per ogni sezione una tendina: «predefinito», 4 / 6 / 8 / 10 anni, «date a mano» (dal / al; un estremo vuoto prende quello
    del predefinito, date invertite si scambiano).
- Filtri per reparto, matrice e testo libero. «Spunta tutti» e «Nessuno» agiscono sulle righe visibili. Le righe con periodi
  diversi dal predefinito sono evidenziate.
- **Ricorda queste impostazioni** (solo con `qualita.gestisci`): salva predefiniti e tipo (`Configurazioni`, chiave
  `Qualita.FascicoliSerie.Predefiniti`), le spunte e i periodi di ogni metodo (tabella `qualita.ImpostazioniFascicoloMetodo`).
  Non si cancella nulla: le righe si aggiornano.

## Risultato («Prepara i fascicoli», nuova scheda)
- **Copertina**: data e ora, chi l'ha prodotta (utente collegato), tipo di PT, numero di metodi. Tabella riassuntiva con:
  - PP e revisione, i tre periodi;
  - per PT, prove in doppio e χ²: prove, dubbi / attenzione, fuori / insoddisfacenti, classe;
  - totale NC.
  - Righe rosse con almeno un NC, gialle senza controlli; il numero porta al fascicolo.
- Poi il **fascicolo di ogni metodo**, in ordine di parametro, identico alla pagina Fascicolo metodo (stessa vista
  condivisa), con il titolo «Fascicolo n di N – parametro». Il periodo unico del metodo (prove eseguite, link al fascicolo
  operatore) è quello che contiene i suoi tre periodi.
- **Excel riassuntivo**: la tabella della copertina.

## Stampa / PDF
- Scelta a): una pagina sola stampata dal browser con «Salva come PDF», niente generazione lato server.
- A4 orizzontale; ogni fascicolo ha la sua «pagina con nome» CSS, quindi parte su una pagina nuova e ha il piè di pagina
  «Fascicolo n di N – metodo». La copertina porta «Fascicoli metodo in serie – riepilogo».
- «Pagina X di Y» conta tutto il documento. Dentro ogni fascicolo le sezioni partono su una pagina nuova; ognuno ha il suo
  riquadro note e firma.
- Numerazione **continua** (decisione di Mirko, 08/12/2026). Con la stampa del browser «Pagina X di Y» non può ricominciare per
  ogni fascicolo: è stato verificato con Edge. Le alternative (PDF generato dall'app con Edge e PDFsharp, oppure una pagina
  «Numera PDF») sono state scartate per ora.
- Gli avvisi della pagina (AZW, ritardi, sola lettura) non si stampano.

## Regole
- ArcLab solo in lettura. I dati si leggono **una volta sola** per tutti i metodi, sul periodo che contiene tutti i periodi
  scelti; poi ogni fascicolo si calcola con i suoi periodi.
- Elaborazione immediata, senza lavoro in background.
- Classi ed esiti come nel Fascicolo metodo: classe senza recupero; gli operatori esclusi (`Qualita.PT.OperatoriEsclusi`)
  mancano solo dal dettaglio per operatore.
- Audit: `qualita.fascicoliserie.genera` ed `.esporta` (metodi e periodi), `.ricorda` (predefiniti, spunte, periodi diversi).

## Metodi qualitativi (08/12/2026)
- In copertina c'è la colonna **S / Sp** (sensibilità / specificità dei qualitativi, «—» per gli altri). La riga è rossa se
  uno dei due è sotto il 100%.
- Stesse colonne nell'Excel riassuntivo. Nel fascicolo di ogni qualitativo c'è il riquadro «Metodo qualitativo».
