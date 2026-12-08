# Definizione — Qualità: Procedure di prova (PP) consultabili in LaboratorioAI

Stato: **definizione del 07/12/2026, approvata; fase 1 realizzata il 07/12/2026** (vedi CHANGELOG.md).

## Scopo
Le PP (procedure di prova, es. PP07-70 Legionella spp, PP07-36 Conducibilità, PP07-35 pH) contengono i dettagli che il
metodo normato lascia al laboratorio e la storia della prima validazione (verifica prestazionale, stima dell'incertezza).
Sono circa **20**, in Word, in una raccolta documenti SharePoint. Obiettivo della fase 1: **consultarle in LaboratorioAI**,
cercarle, aprirle al punto giusto e richiamarle dalle altre pagine della sezione Qualità.

## Decisioni
- **Il Word in SharePoint resta il documento controllato** (ISO/IEC 17025 §8.3: redazione, approvazione, revisioni).
  LaboratorioAI ne tiene una **copia in dati, in sola lettura**, legata alla revisione; non si modifica in LaboratorioAI.
  Quando esce una revisione nuova si ricarica.
- **Caricamento in fase 1**: da una pagina di LaboratorioAI (uno o più .docx insieme). Lettura diretta da SharePoint
  (Microsoft Graph, permesso dell'app limitato a quella raccolta, da chiedere a Gen) in una fase successiva.
- **Priorità**: consultazione. Controlli di coerenza e domande con l'AI vengono dopo.
- Permessi esistenti: `qualita.consulta` per consultare, `qualita.gestisci` per caricare.

## Com'è fatta una PP (verificato su PP07-70 rev 05, PP07-36 rev 09, PP07-35 rev 08)
Stesso modello per microbiologia e chimica.
- **Intestazione** (header del Word): «PROCEDURA DI PROVA MARE.A srl», norma (es. «UNI EN 27888:1995», «ISO 11731»), codice
  (PP07-36), parametro e matrice (es. «Legionella spp (acque)», «pH (acqua)»), «REVISIONE: N° 09 del 24/03/25», pagine.
  Attenzione: nel Word i numeri sono spezzati in più pezzi di testo («N° 0 9 del 24 /0 3 /2 5»): vanno ricomposti togliendo
  gli spazi dentro numeri e date. A volte resta in fondo il vecchio percorso di rete del file: va ignorato.
- **Corpo**, titolo «Integrazioni e specifiche operative», sezioni introdotte da un paragrafo puntato in grassetto:
  1. **Rimandi fissi**: Condizioni ambientali, Manipolazione/trasporto/accettazione campioni, Gestione apparecchiature,
     Registrazione e presentazione dei dati, Misure di sicurezza, Procedura stima incertezza → quasi sempre «Vedi, IO N°xx-yy»
     o «Vedi, PRO N°xx», a volte con testo in più (es. avvertenze di sicurezza sul GVPC).
  2. **Materiale di riferimento** (es. ceppi ATCC), quando c'è.
  3. **Punti della norma**: «[Pagina N,] punto X.Y Titolo» seguito da testo oppure da «Non applicato» / «Applicato, come …».
  4. **Riferimenti bibliografici** (facoltativo).
  5. **VERIFICA PRESTAZIONALE** (testo, tabelle, formule, a volte immagini).
  6. **STIMA DELL'INCERTEZZA** (testo, formule, immagini).
- Immagini (foto di strumenti, tabelle della norma, formule) e tabelle Word vanno conservate.

## Dati (database LaboratorioAI, schema `qualita`, migrazione creata da Mirko)
- `ProcedureProva`: IdProceduraProva, Codice (univoco, es. PP07-36), Parametro, Matrice, Norma, Attiva, date.
- `RevisioniProcedureProva`: IdRevisioneProceduraProva, IdProceduraProva, NumeroRevisione, DataRevisione, Vigente,
  NomeFile, LinkSharePoint (facoltativo), ImprontaFile (SHA-256), copia del file .docx originale, DataCaricamentoUtc,
  CaricataDa, Note. Una sola revisione vigente per procedura; le precedenti restano consultabili (nessuna cancellazione).
- `SezioniProcedureProva`: IdSezioneProceduraProva, IdRevisioneProceduraProva, Ordine, Tipo (Rimando, Riferimento,
  PuntoNorma, Bibliografia, VerificaPrestazionale, Incertezza, Altro), Titolo (come nel Word), Punto (es. «8.4.6»),
  Pagina (se indicata), Applicato (sì / no / non indicato), Testo (HTML pulito con tabelle e immagini), Rimandi (codici
  IO/PRO/MOD trovati nel testo).
- `ImmaginiProcedureProva`: immagini estratte, collegate alla sezione.
- `ProcedureProvaMetodiArcLab`: collegamento ai metodi ArcLab (sola lettura su ArcLab), proposto in automatico per norma
  e parametro come nella matrice dei rischi (chiave `MotorePt.ChiaveMetodo`), confermato a mano.

## Decisioni del 07/12/2026 (dopo la lettura delle 21 PP)
- Tabelle approvate come sopra, con due differenze: le **immagini sono legate alla revisione** (numerate; le sezioni le
  richiamano col numero) e `ProcedureProva` ha il campo **Reparto** (Microbiologia/Chimica), proposto e confermato a mano.
- Tipo di sezione **Campionamento**: è il campionamento delle superfici (ISO 18593). Le PP che lo hanno sono le versioni
  «superfici» (coppie con la stessa norma: 46/50, 55/60, 56/59, 68/69; anche 51 e 67): matrice proposta **«Superfici»**, da
  confermare nell'anteprima. «Acqua»/«acque» dell'intestazione diventa «Acque».
- Collegamento ai metodi ArcLab: quando due PP hanno stessa norma e parametro, **si propongono tutte e due** e si sceglie a
  mano; dove ArcLab distingue alimenti e superfici si usa la matrice per proporre quella giusta.

## Come è stata realizzata la fase 1 (07/12/2026)
- Abbinamento metodo ArcLab → PP: stessa norma confrontata **senza l'anno** (es. ISO 4833-2:2013 nella PP = 4833-2:2022 in
  ArcLab) e almeno una parola del parametro in comune; matrice del metodo dal prefisso del parametro ArcLab («(Acqua)»,
  «(Superfici)», nessun prefisso = alimenti). Prima le PP con la stessa matrice, poi quelle senza matrice; se restano solo PP con
  un'altra matrice (es. metodo alimenti m 421 su ISO 4833-2, unica PP «Superfici») il metodo resta **da scegliere**.
- Una PP per metodo; i collegamenti tolti si disattivano. I link dalle pagine Qualità valgono anche per le altre revisioni dello
  stesso metodo (stesso parametro e riferimento normativo).
- Stessa revisione con file diverso, «sostituisci»: si riscrivono file e sezioni della revisione; le sezioni e le immagini in più
  della copia precedente restano nel database con ordine/numero negativo (nessuna cancellazione fisica) e una nota sulla revisione.
- I file in attesa tra anteprima e salvataggio stanno nella cartella temporanea del server per al massimo un giorno.

## Caricamento
- Pagina «Carica PP»: uno o più .docx. Per ogni file **anteprima prima di salvare**: codice, revisione, data, norma,
  sezioni riconosciute (con tipo e «non applicato»), avvisi (intestazione non letta, sezioni non riconosciute, file uguale
  già caricato, revisione più vecchia di quella vigente).
- Stessa procedura e stessa revisione con file uguale → saltata; revisione nuova → diventa vigente, la precedente resta in
  archivio; stessa revisione con file diverso → avviso, si sceglie se sostituire.
- Lettura del Word con OpenXml (nessuna AI necessaria per la struttura). Audit di ogni caricamento.

## Pagine
1. **Procedure di prova** (Qualità): elenco con codice, parametro, matrice, norma, revisione vigente e data, metodi ArcLab
   collegati, link al Word in SharePoint e scarico della copia. Filtri: testo, reparto (micro/chimica), matrice.
2. **Scheda PP**: indice delle sezioni a lato; testo con i «Non applicato» in grigio (filtro «solo applicati»); rimandi
   IO/PRO evidenziati; immagini; selettore della revisione e confronto con la precedente (sezioni cambiate, aggiunte, tolte).
   Stampa.
3. **Ricerca in tutte le PP**: una parola (es. «GVPC», «MM41», «Kp») → elenco di PP e sezioni che la contengono, con il
   punto evidenziato.
4. **Collegamenti** verso la PP del metodo da: matrice dei rischi (scheda), prove in doppio (intestazione del metodo),
   fascicolo operatore (riga del metodo), copertura PT.

## Fasi
1. Tabelle, caricamento con anteprima, elenco, scheda, ricerca, collegamento ai metodi ArcLab e link dalle pagine Qualità.
2. Lettura diretta da SharePoint (Graph) e avviso quando in SharePoint c'è una revisione più nuova di quella caricata.
3. Controlli di coerenza (es. limite r della PP rispetto alla «Precisione» del metodo in ArcLab usata dalle prove in doppio;
   apparecchiature della PP rispetto a quelle collegate al metodo) e domande sulle PP con l'AI, con citazione della sezione.

## Note dalla prima lettura (da valutare in Qualità, non riguardano LaboratorioAI)
- PP07-36 Conducibilità: la formula «Srmedio = RADQ(1.5^2+0.98^2+2,23^2) = 1.66» così scritta dà 2,86 (manca la divisione
  per 3); più avanti Srmedio = 1,71 usato per r = 5,47; «1151 mg/L» dovrebbe essere µS/cm.
- PP07-35 pH: la verifica prestazionale cita «modulo statistico 54 – Verifica taratura conducibilità» (copiato dalla
  conducibilità; per il pH è il mod. 53); cita «Annex B» mentre la tabella è dell'Annex E; il paragrafo della verifica della
  calibrazione è ripetuto due volte; potenziale di asimmetria «< ±15 mV» (7.4) e «≤ ±25 mV» (9.2) da chiarire.
- Limiti di ripetibilità dichiarati: Legionella r = 0,31; Conducibilità r = 5,47; pH r = 0,049 → da confrontare con la
  «Precisione» dei metodi in ArcLab (fase 3 lo farà in automatico).
