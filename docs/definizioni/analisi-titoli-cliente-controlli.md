# Titoli dei controlli per il cliente — analisi e proposta (10/12/2026)

Stato: **approvata** il 10/12/2026 (ok di Mirko alla migrazione e al codice, con le precisazioni del §7). Prima parte
realizzata (glossario, proposte, conferme); seconda parte da fare prima della pubblicazione: i titoli confermati nei
documenti per il cliente e il codice «Cod.» a parte (§5.2).

## 0. Punti fermi (dal messaggio di Mirko)
- In ArcLab i titoli **non si rinominano**: il nome del laboratorio serve a noi. Nelle pagine interne resta il titolo
  ArcLab completo.
- La pulizia automatica (nomi dei laboratori, «accredit…») resta sempre attiva come rete di sicurezza.
- Ci sarà un **titolo per il cliente** per ogni controllo, legato all'IdControllo ArcLab. Si usa in tutti i documenti
  per il cliente:
  - offerta Word e PDF;
  - portale, compresa la tabella prezzi;
  - ordine di accettazione;
  - ordine privati;
  - contratto.
- **Priorità**:
  1. titolo confermato;
  2. il titolo proposto non va mai al cliente;
  3. ripiego: titolo ArcLab ripulito, togliendo anche le parentesi rimaste con «nostro» o «tutto».
- **Regole del titolo**:
  - al massimo 80 caratteri, obiettivo 60;
  - al massimo 4 parametri, poi «e altri N»;
  - con un solo parametro: «Matrice – Parametro»;
  - mai nomi di laboratori, «accredit…», codici interni o norme citate come conformità;
  - il codice va a parte: «Cod. 3532».
- **Nessun import dall'Excel** (decisione di Mirko del 10/12/2026): nemmeno gli 8 titoli corretti a mano. Tutti i
  controlli partono «Da confermare» e ricevono il titolo proposto dalla generazione con l'AI, secondo le regole del
  titolo. Il file `docs\Controlli_ArcLab_con_nome_laboratorio.xlsx` resta solo come elenco di consultazione.

## 1. Quanti controlli e quanto si usano

| | Controlli attivi |
|---|---|
| **Totale in ArcLab** | **1829** |
| con campioni negli ultimi 2 anni (dal 10/12/2024) | 712 |
| con commesse nuove negli ultimi 2 anni | 540 |
| **usati in ArcLab negli ultimi 2 anni** (campioni o commesse) | **769** |
| nei preventivi e contratti di LaboratorioAI (database di sviluppo) | 10, di cui 3 non usati in ArcLab |
| **usati in tutto** | **772** |

«Ordini» qui vuol dire lotti di ArcLab (ordine di accettazione = lotto). I preventivi sono quelli di LaboratorioAI. I
preventivi vecchi di ArcLab (`AttivitaPrevista`) non hanno controlli collegati.

**Per tipo di matrice.** Ogni controllo è assegnato alla matrice prevalente dei suoi campioni, contando tutti gli anni.

| Tipo matrice (ArcLab) | Controlli attivi | usati in 2 anni | campioni in 2 anni |
|---|---|---|---|
| alimenti (comprende le acque potabili, di pozzo e di piscina) | 1258 | 550 | 25.909 |
| mai usati: matrice non nota | 239 | 0 | 0 |
| ambientale | 136 | 52 | 201 |
| contaminazione microbica su superfici | 94 | 69 | 6.301 |
| industriale | 90 | 32 | 132 |
| contaminazione microbica su aria ambiente | 12 | 9 | 146 |

**Matrici prevalenti con più controlli**:

| Matrice prevalente | Controlli | usati in 2 anni |
|---|---|---|
| acqua destinata al consumo umano | 232 | 100 |
| piadina | 125 | 59 |
| contaminazione microbica su superfici | 94 | 69 |
| prodotto da forno | 94 | 57 |
| prodotto di gastronomia | 94 | 49 |
| farina | 64 | 36 |
| prodotti della pesca | 63 | 12 |
| molluschi bivalvi vivi | 50 | 22 |
| insaccati e salumi crudi stagionati | 48 | 28 |
| acqua di pozzo | 46 | 19 |
| acqua reflua | 40 | 21 |
| acqua di piscina – in vasca | 31 | 15 |

**Parametri per controllo**:

| Parametri | Controlli |
|---|---|
| 1 | 378 |
| 2–4 | 547 |
| 5–10 | 625 |
| più di 10 | 252 |

## 2. Quali dati di ArcLab descrivono un controllo

| Dato | Dove | Utile per il titolo? |
|---|---|---|
| Titolo | `Controllo.Controllo` (più `Attivo`, `Listino`, `Esterna`, `ScontoControllo`) | è il punto di partenza; non c'è nessun campo «descrizione per il cliente» |
| Prove del controllo | `rigametodo` (una riga per prova: metodo, `IdLabEsterno`, `DenominazioneRiga`, `DescrAliquota`, `Annotazione`) | **sì**: `DenominazioneRiga` è il nome leggibile della prova e c'è sempre (10.026 righe su 10.026) |
| Parametro | `metodo.IdParametro` → `Parametro.NomeParametro` → `TipoParametro` | sì: 405 parametri diversi nei controlli attivi. Il nome ha prefissi («(Acqua) pH») e unità campionarie («1 U.C.»), quindi serve un glossario. `TipoParametro` vale microbiologico, chimico/fisico, sensoriale… |
| Acronimo | `metodo.Acronimo` (5.467 righe su 10.026) | da **riconoscere e togliere**: è la fonte dei codici interni nei titoli (CBT30-1, SF-1, Lric-1, Ecmpn). Attenzione: «COL» è sia Colore sia Coliformi |
| Altri campi del metodo | `metodo.DettagliMetodo` (quasi sempre uguale alla denominazione), `DescrMetodo` (contiene percorsi di file PDF), `TitoloMetodo` e `DescrAggiuntiva` (quasi vuoti) | no |
| Matrice | il controllo **non** ha una matrice. `ControlloPerMatrice` copre 597 controlli su 1829, con in media 11 matrici l'uno | debole |
| Matrice d'uso | `Campione.IdMatrice`, attraverso `Lotto` e `commessa` | sì, ma è netta (almeno 80% dei campioni e almeno 10 campioni) solo in 259 controlli, su 40 matrici diverse |
| Prefisso del parametro | «(Acqua)», «(Superfici)», «(aria)» in `NomeParametro` | sì, come ripiego per la famiglia di matrice |
| `DescrAttivitaPrev` | 193 righe con IdControllo | no: sono copie del titolo |
| Subappalto | `rigametodo.IdLabEsterno` | sì: serve a togliere «accredit…» e per la nota § |

## 3. Quindici controlli reali e tre stili di titolo

Stili:
- **A**: «Matrice – Tipo di analisi (parametri principali)»;
- **B**: «Matrice – Tipo di analisi», senza parametri;
- **C**: solo parametri, raggruppati.

I titoli qui sotto li ho scritti a mano applicando le regole del §4; il numero tra parentesi è la lunghezza.
La colonna **A è stata rifatta il 10/12/2026** con le decisioni di Mirko (§6): «Microbiologica e chimica» con almeno un
parametro per tipo, niente parole vaghe, minuscole per i nomi comuni. B e C restano come confronto.
I nomi dei parametri vengono dal glossario proposto (es. C22 → «Carica batterica a 22 °C», Escherichia coli → «E. coli»).

| Cod. | Titolo ArcLab | Matrice usata | Prove (in ordine di importanza) | A (stile normale) | B | C |
|---|---|---|---|---|---|---|
| 3747 | Acque consumo umano Microbiologico 100ml (EC,ENC,COL,C22)+D.Lgs 18(Chimico routine) No Pb | acqua potabile (95%, 307 campioni in 2 anni) | E. coli, enterococchi, coliformi, carica batterica a 22 °C, ammonio, pH, conducibilità, torbidità, colore, odore, sapore | Acqua potabile – Microbiologica e chimica (E. coli, enterococchi, pH e altri 8) (79: con 4 parametri erano 90) | Acqua potabile – Controllo di routine microbiologico e chimico (62) | Microbiologici: E. coli, enterococchi e altri 2; chimici: ammonio, pH e altri 5 (79) |
| 2513 | Acque destinate al consumo umano (EC, ENC) | acqua potabile (91%) | E. coli, enterococchi | Acqua potabile – Microbiologica (E. coli, enterococchi) (55) | Acqua potabile – Microbiologica (31) | Microbiologici: E. coli, enterococchi (37) |
| 4000 | Acque destinate al consumo umano - (profilo ULSS5 rev 2023) SIC | acqua potabile (100%) | E. coli, enterococchi, coliformi, Clostridium perfringens, carica batterica a 22 °C, nitriti, nitrati, ammonio… (20 prove, 7 in subappalto) | Acqua potabile – Microbiologica e chimica (E. coli, nitriti e altri 18) (71: con 3 parametri erano 85) | Acqua potabile – Profilo microbiologico e chimico completo (58) | Microbiologici: E. coli, enterococchi e altri 3; chimici: nitriti e altri 14 (76) |
| 3458 | Acqua di piscina Vasca - 2021 | acqua di piscina in vasca (96%) | Pseudomonas, Staphylococcus aureus, E. coli, enterococchi, carica batterica a 36 °C e a 22 °C, cloro libero, cloro combinato, pH… (14 prove) | → stile B: «Acqua di piscina in vasca – Microbiologica e chimica» (52). Con 2 parametri, uno per tipo, erano 91 | Acqua di piscina in vasca – Microbiologica e chimica (52) | Microbiologici: Pseudomonas e altri 5; chimici: cloro libero e altri 7 (70) |
| 4027 | Acqua di piscina solo micro RSM (CBT36, EC, ENC, PS, SF) | dal titolo: acqua di piscina (4 campioni soli) | Pseudomonas, Staphylococcus aureus, E. coli, enterococchi, carica batterica a 36 °C | Acqua di piscina – Microbiologica (Pseudomonas, Staphylococcus aureus e altri 3) (80) | Acqua di piscina – Microbiologica (33) | Pseudomonas, Staphylococcus aureus, E. coli, enterococchi e 1 altro (64) |
| 3394 | Legionella ISO 11731 | dal prefisso «(Acqua)»: acqua sanitaria al 73%, quota non netta | Legionella | Acqua – Legionella (18) | = A (un solo parametro) | = A |
| 4102 | Contaminaziome microbica su aria (legionella spp) SAS | dal titolo: aria ambiente | Legionella | Aria ambiente – Legionella (26) | = A | = A |
| 203 | Superfici C. Slide (CBT,EB) | superfici (99%) | Carica batterica a 30 °C, enterobatteri | Superfici – Microbiologica (enterobatteri, carica batterica a 30 °C) (68) | Superfici – Microbiologica (26) | Carica batterica a 30 °C, enterobatteri (39) |
| 3873 | Superfici swab (CBT, EB, MF, LV) 900 cm2 | superfici (100%) | Enterobatteri, carica batterica a 30 °C, lieviti, muffe | Superfici – Microbiologica (enterobatteri, carica batterica a 30 °C e altri 2) (78: con 4 parametri erano 84) | Superfici – Microbiologica su tampone (37) | Enterobatteri, carica batterica a 30 °C, lieviti, muffe (55) |
| 3833 | Alimenti chimico (pH, Aw, umidità) EPTA | dal titolo: alimenti (prodotto da forno solo al 63%) | Attività dell'acqua, pH, umidità (tutte in subappalto) | Alimenti – Chimico-fisica (attività dell'acqua, pH, umidità) (60) | Alimenti – Chimico-fisica (25) | Attività dell'acqua, pH, umidità (32) |
| 4001 | Alimenti chimico (Hg, Pb, Cd) + preparativa SIC - "METALLI" | dal titolo: alimenti (molluschi solo al 30%) | Mercurio, piombo, cadmio | Alimenti – Metalli (mercurio, piombo, cadmio) (45) | Alimenti – Metalli pesanti (26) | Mercurio, piombo, cadmio (24) |
| 2851 | Alimenti Microbiologico (Ecmpn- 5 U.C., S-5-25) | molluschi bivalvi vivi (94%) | Salmonella, E. coli, su 5 unità campionarie (in ArcLab sono 10 righe) | Molluschi bivalvi vivi – Microbiologica (Salmonella, E. coli) su 5 unità (72) | Molluschi bivalvi vivi – Microbiologica su 5 unità campionarie (62) | Salmonella, E. coli (5 unità campionarie) (41) |
| 2917 | Alimenti Microbiologico (CBT30-1,Lric-1,S-1-25,SF1,EC-1) | dal titolo: alimenti (gastronomia al 75%) | Salmonella, Listeria monocytogenes, E. coli, stafilococchi coagulasi positivi, carica batterica a 30 °C | Alimenti – Microbiologica (Salmonella, Listeria monocytogenes e altri 3) (72: con 3 parametri erano 81) | Alimenti – Microbiologica (25) | Salmonella, Listeria monocytogenes, E. coli e altri 2 (53) |
| 3982 | Acque reflue (profilo ICR) | dal titolo: acque reflue | COD, BOD5, solidi sospesi, fosforo totale, metalli… (25 prove, tutte in subappalto) | Acque reflue – Chimica (COD, BOD5, solidi sospesi, fosforo totale e altri 21) (77) | Acque reflue – Profilo chimico per lo scarico (45) | COD, BOD5, solidi sospesi, fosforo totale e altri 21 (52) |
| 3960 | Alimenti chimico allergeni (crostacei, lupino, molluschi, nocciole, noci, pesce, sedano, senape, solfiti, uova) | dal titolo: alimenti (2 campioni soli) | 10 allergeni, tutti in subappalto | Alimenti – Allergeni (crostacei, molluschi, pesce, uova e altri 6) (66) | Alimenti – Allergeni (20) | Allergeni: crostacei, molluschi, pesce, uova e altri 6 (54) |

**Cosa insegnano gli esempi**
- **Stile A normale, B solo come ripiego** (deciso): B quando A non riesce a citare almeno 2 parametri in 80
  caratteri. Succede per 3458: la matrice «Acqua di piscina in vasca» è lunga e, con la parte microbiologica e
  chimica, servono almeno 2 parametri (uno per tipo).
  - Lo stile C non si usa nei documenti: resta solo come confronto.
- **Profili, enti e clienti** («profilo ULSS5», «profilo ICR», «RSM», «Comune di …»): **sempre tolti dalla
  proposta** (deciso). Chi conferma può rimetterli a mano.
- **Unità campionarie** (2851): **sì nel titolo** (deciso), «su 5 unità», contando le prove ripetute una volta sola.
- **Matrice incerta**: se il controllo si usa su più matrici (3394, 3833, 4001) uso la famiglia, «Acqua» o «Alimenti»,
  così il titolo non sbaglia mai.
- **Sigle conosciute da tutti** (COD, BOD5, pH): restano, perché sono il nome comune del parametro. Sono nel glossario,
  quindi i controlli automatici non le scambiano per codici interni.

## 4. Come generarli

### 4.1 Regole (codice, in Core: motore puro e testabile)
1. **Matrice**, nell'ordine:
   1. matrice prevalente dei campioni, se copre almeno l'80% su almeno 10 campioni (nome breve dal glossario matrici);
   2. altrimenti un nome di matrice del glossario trovato nel titolo ArcLab («Acqua di piscina», «Superfici»,
      «Acque reflue», «Alimenti»);
   3. altrimenti la famiglia dal prefisso dei parametri («(Acqua)» → Acqua, «(Superfici)», «(aria)» → Aria ambiente);
   4. altrimenti il tipo di matrice («Alimenti», «Ambientale»…).
2. **Parametri**:
   - nome dal glossario (uno solo per parametro);
   - le righe dello stesso parametro (unità campionarie) contano una volta, con «su N unità».
3. **Ordine dei parametri** (approvato il 10/12/2026). Per ogni parametro il glossario ha una **categoria** e una **priorità**
   modificabile:
   1. patogeni e ricerche (Legionella, Salmonella, Listeria monocytogenes, E. coli STEC, Campylobacter, Pseudomonas
      e Staphylococcus aureus nelle piscine);
   2. indicatori di contaminazione fecale (E. coli, enterococchi, coliformi, Clostridium perfringens);
   3. altri microbiologici (cariche batteriche, enterobatteri, lieviti, muffe);
   4. chimici di sicurezza (metalli, nitriti e nitrati, allergeni, istamina, micotossine, fitofarmaci);
   5. chimico-fisici di processo o di composizione (pH, aw, umidità, cloro, COD, BOD);
   6. organolettici e di aspetto (colore, odore, sapore, torbidità).

   A parità di categoria va prima il parametro con un **limite di legge** per quella matrice, dai limiti normativi
   già presenti in LaboratorioAI; poi la priorità del glossario; poi l'ordine di ArcLab.
4. **Tipo di analisi**:
   - «Microbiologica» o «Chimica» o «Chimico-fisica», dalla maggioranza dei `TipoParametro`;
   - **«Microbiologica e chimica»** se il controllo ha parametri di tutti e due i tipi (categorie 1–3 e 4–6), e tra
     i parametri citati ce n'è **almeno uno per tipo** (es. 3747: «… (E. coli, enterococchi, pH e altri 8)»);
   - nomi fissi per gruppi riconoscibili (Allergeni, Metalli, Legionella);
   - **mai parole vaghe o che sembrano promesse**: «completo», «routine», «di legge», «conforme», «a norma»,
     «standard». Si descrive cosa contiene.
5. **Composizione**:
   - si parte da 4 parametri, poi «e altri N»; con 1 parametro in più, «e 1 altro»;
   - se il controllo è misto, tra i 4 c'è sempre il primo parametro chimico;
   - si toglie un parametro alla volta, dal fondo, finché il titolo sta in 80 caratteri; nei misti l'ultimo chimico e
     l'ultimo microbiologico non si tolgono;
   - se ne restano meno di 2, si passa allo stile B;
   - le unità campionarie vanno in fondo: «su 5 unità».
6. **Nomi di profili, enti e clienti**: mai nella proposta (l'AI non riceve il titolo ArcLab, quindi non li conosce).
7. **Maiuscole e minuscole**: il nome di ogni parametro si scrive come nel glossario: minuscolo per i nomi comuni
   (enterococchi, coliformi, carica batterica a 30 °C, muffe), maiuscola per i nomi scientifici (E. coli, Salmonella,
   Listeria monocytogenes, Pseudomonas, Legionella). La matrice e il tipo di analisi iniziano con la maiuscola.

### 4.2 AI (Anthropic, client già nel progetto)
Le regole danno matrice, parametri ordinati e tipo di analisi. L'AI riceve **solo** quei dati strutturati e scrive il
titolo in italiano scorrevole, nello stile scelto. Non riceve né il titolo ArcLab né il nome dei laboratori. Questo
serve per:
- casi dove la frase fissa suona male (es. «Routine», «Profilo completo»);
- la prima proposta del glossario (405 parametri, 40 matrici).

Ogni proposta dell'AI resta «proposta» finché qualcuno non la conferma.

### 4.3 Controlli automatici sul risultato (anche sui titoli scritti o corretti a mano)
- nessun nome di laboratorio (stesso riconoscimento di oggi);
- niente «accredit…», «accr.», «accred.»;
- niente norme citate come conformità («conforme a», «secondo il D.Lgs», «D.Lgs 18»);
- nessun acronimo di ArcLab e nessun codice di offerta («0436/2025», «off.»);
- **ogni parametro citato è presente nel controllo**, confrontato con i nomi del glossario;
- **maiuscole giuste**: ogni parametro citato è scritto come nel glossario (es. «Enterococchi» o «e. coli» danno
  errore);
- **misto**: se il controllo ha parte microbiologica e chimica, il tipo è «Microbiologica e chimica» e c'è almeno un
  parametro citato per tipo;
- **niente parole vaghe**: «completo/a», «routine», «di legge», «conforme», «a norma», «standard» (elenco modificabile
  dall'amministratore);
- **niente profili, enti e clienti** nella proposta: «profilo», «ULSS», «ASL», «AUSL», «Comune di», «Regione» e i
  nomi dei clienti di ArcLab;
- **unità campionarie**: se il controllo le ha, il titolo dice «su N unità» con il numero giusto;
- «e altri N» corrisponde al numero vero;
- lunghezza fino a 80, con un avviso sopra 60;
- se un controllo non passa, la riga mostra il motivo e il titolo non si può confermare finché non è corretto. Fa
  eccezione chi conferma rimettendo a mano un profilo o un ente: in quel caso basta un avviso, non un blocco.

### 4.4 Glossario
- **Parametri**: uno per `IdParametro` di ArcLab (405 nei controlli attivi), con nome per il cliente, categoria e
  priorità. Esempi:
  - CBT22, C22 → «Carica batterica a 22 °C»;
  - «Escherichia coli beta glucoronidasi positiva» → «E. coli»;
  - «(Acqua) Conta Enterococchi in 100 ml» → «Enterococchi».
- **Matrici**: nome breve per le circa 40 matrici prevalenti, più le famiglie. Esempi:
  - «acqua destinata al consumo umano» → «Acqua potabile»;
  - «contaminazione microbica su superfici» → «Superfici».
- Prima proposta fatta dall'AI, poi la conferma una persona. È una pagina nella stessa sezione dei titoli.

### 4.5 Costo dell'AI (stima, prezzi ufficiali Anthropic per milione di token)
Ipotesi per controllo:
- circa 2.000 token in ingresso: istruzioni e glossario, ripetuti e quindi in cache, più i dati del controllo;
- circa 1.000 token in uscita, compreso il ragionamento.

Per **tutti i 1829 controlli** fanno circa 3,7 milioni di token in ingresso e 1,8 milioni in uscita.

| Modello | Prezzo ingresso / uscita | Costo stimato | Con l'invio «a lotti» (Batch, −50%) |
|---|---|---|---|
| Claude Opus 5.5 (il più capace della fascia normale) | $4 / $20 | circa $50 | **circa $25** |
| Claude Sonnet 5.5 | $2 / $10 | circa $25 | circa $13 |
| Claude Sonnet 4.6 (quello configurato oggi in LaboratorioAI) | $3 / $15 | circa $38 | circa $19 |
| Claude Haiku 5.5 | $0,10 / $0,50 | circa $1,5 | meno di $1 |

- Il glossario (405 parametri e 40 matrici) costa meno di $2.
- Dopo il primo giro, i controlli nuovi costano pochi centesimi al mese.
- La cache abbassa ancora la parte in ingresso.
- Il Batch risponde entro 24 ore: va bene per il primo giro, non per la pagina.
- **Deciso il 10/12/2026: Claude Opus 5.5 con l'invio a lotti** (circa $25 per il primo giro), poi i controlli nuovi
  uno per volta quando compaiono.
- **Nessuna chiamata all'AI sui 1829 controlli finché Mirko non dà l'ok anche a quella**, dopo la migrazione e la
  pagina. Prima si prova su circa 50 controlli scelti tra i più usati, con il costo reale mostrato a Mirko.

## 5. Pagina, codice nei documenti e migrazione

### 5.1 Pagina «Titoli per il cliente»
- **Dove**: menu Commerciale, con il permesso `controlli.titolicliente` («Titoli dei controlli per il cliente»).
  All'inizio lo ha solo l'amministratore; Mirko lo assegna dalla pagina Utenti.
- **Da confermare**: controlli ArcLab attivi senza titolo confermato, ordinati così:
  1. quelli con nome di laboratorio o «accredit»;
  2. quelli usati negli ultimi 2 anni;
  3. gli altri.

  Il motivo può essere: nome laboratorio, accredit, nuovo, titolo ArcLab cambiato, da Proposta controlli. Si filtra
  per matrice e per motivo.
- **Su ogni riga**: titolo ArcLab, titolo proposto modificabile con il contatore dei caratteri, stile A/B, esito dei
  controlli automatici, **Conferma** e **Modifica e conferma**.
- **Conferma per gruppi**: spunta più righe (es. tutte quelle senza avvisi di una matrice) e **Conferma i selezionati**.
- **Confermati**: si possono modificare o riportare all'automatico (la riga si disattiva, non si cancella).
- **Controlli nuovi in ArcLab**: compaiono da soli, perché l'elenco si calcola leggendo ArcLab quando si apre la
  pagina; il titolo proposto si calcola in quel momento.
- **Abbinamento di una Proposta controlli ad ArcLab**: nasce una riga proposta con il nome della proposta ripulito.
- **Titolo ArcLab cambiato dopo la conferma**: il controllo torna «Da confermare», con il vecchio titolo per il
  cliente come proposta. Nel frattempo al cliente va il ripiego 3.
- **Numero accanto alla voce di menu**: solo per chi ha il permesso, ricalcolato al massimo ogni 10 minuti (leggere
  ArcLab a ogni pagina rallenterebbe) e subito dopo una conferma.

### 5.2 Dove va il codice «Cod. 3532»
- **Offerta Word e PDF, contratto**: nella barra grigia «ANALISI DI LABORATORIO — Titolo», con «Cod. 3532» allineato
  a destra nella stessa barra. Per le righe raggruppate: «Cod. 3532, 3533». Oggi il titolo finisce con «(ID 3532)».
- **Portale**:
  - tabella prezzi: nuova prima colonna «Cod.»;
  - dettaglio incarico: «Cod. 3532» in piccolo, in grigio, sotto il titolo.
- **Ordine di accettazione**: riga «Controllo: Titolo» e, nella stessa riga a destra, «Cod. 3532». Oggi è
  «(ID controllo 3532)» dentro il testo.
- **Ordine privati**: colonna «Cod.» nel riepilogo; «Cod. 3532» accanto al titolo nell'allegato.
- **Preventivo e contratto**: la riga ha una sua copia del testo che l'operatore può cambiare.
  - Se il testo è ancora il titolo ArcLab, va il titolo confermato.
  - Se l'operatore l'ha cambiato, o la riga raggruppa più controlli, va il suo testo, ripulito, e il preventivo lo
    segnala.

### 5.3 Migrazione `TitoliControlliPerCliente` (solo su LaboratorioAI_Test)
Quattro tabelle nuove nello schema `controlli`. **Nessuna tabella esistente cambia** e nessun dato viene caricato
dalla migrazione: le tabelle nascono vuote.

**`controlli.TitoliPerCliente`**, una riga per controllo ArcLab:

| Colonna | Tipo | Note |
|---|---|---|
| `IdTitoloPerCliente` | int identity | chiave |
| `IdControlloArcLab` | int, obbligatorio | **indice unico** |
| `TitoloCliente` | nvarchar(100), obbligatorio | massimo 80 controllato dal programma |
| `Stile` | char(1), facoltativo | A / B / M (scritto a mano) |
| `Confermato` | bit, predefinito 0 | |
| `Origine` | nvarchar(30) | Manuale / Proposta controlli / Regole / AI |
| `DataProposta` | datetime2, facoltativo | quando è stata fatta l'ultima proposta (UTC) |
| `IdGenerazione` | int, facoltativo | da quale invio all'AI viene la proposta |
| `TitoloArcLabAllaConferma` | nvarchar(1000), facoltativo | se diverso dal titolo attuale, il controllo torna «Da confermare» |
| `AvvisiControlli` | nvarchar(500), facoltativo | esito dei controlli automatici, es. «cambiato dalla pulizia: tolto "EPTA"» |
| `IdPropostaControllo` | int, facoltativo | solo traccia |
| `IdUtenteConferma`, `NomeUtenteConferma`, `DataConferma` | int / nvarchar(100) / datetime2, facoltativi | data in UTC |
| `Attivo` | bit, predefinito 1 | nessuna cancellazione |
| `DataCreazione`, `DataUltimaModifica` | datetime2 | UTC |

Indici: unico su `IdControlloArcLab`, più uno su (`Confermato`, `Attivo`).

**`controlli.GlossarioParametri`**:

| Colonna | Tipo | Note |
|---|---|---|
| `IdGlossarioParametro` | int identity | chiave |
| `IdParametroArcLab` | int, obbligatorio | **indice unico** |
| `NomeCliente` | nvarchar(60), obbligatorio | es. «carica batterica a 22 °C», «E. coli»: maiuscole e minuscole come vanno nel titolo |
| `Categoria` | tinyint | 1 patogeni … 6 organolettici (§4.1); 1–3 = microbiologico, 4–6 = chimico, per la regola «misto» |
| `Priorita` | smallint, predefinito 100 | più basso = prima |
| `Confermato`, `Origine` | bit / nvarchar(30) | |
| `Attivo`, `DataCreazione`, `DataUltimaModifica`, `IdUtenteModifica` | | |

**`controlli.GlossarioMatrici`**:

| Colonna | Tipo | Note |
|---|---|---|
| `IdGlossarioMatrice` | int identity | chiave |
| `IdMatriceArcLab` | int, facoltativo | indice unico filtrato sui non nulli; vuoto per le famiglie («Acqua», «Alimenti», «Aria ambiente») |
| `NomeCliente` | nvarchar(40), obbligatorio | es. «Acqua potabile» |
| `ParoleNelTitolo` | nvarchar(300), facoltativo | per riconoscere la matrice nel titolo ArcLab |
| `Confermato`, `Attivo`, `DataCreazione`, `DataUltimaModifica`, `IdUtenteModifica` | | |

**`controlli.GenerazioniTitoli`**, una riga per ogni invio all'AI (traccia e costo):

| Colonna | Tipo | Note |
|---|---|---|
| `IdGenerazione` | int identity | chiave |
| `IdLottoAnthropic` | nvarchar(100), facoltativo | identificativo dell'invio a lotti, per riprendere i risultati (fino a 24 ore) |
| `Modello` | nvarchar(50) | es. `claude-opus-5-5` |
| `Stato` | nvarchar(20) | In corso / Completata / Annullata / Errore |
| `NumeroControlli`, `NumeroRiusciti`, `NumeroScartati` | int | scartati = proposte che non passano i controlli automatici |
| `TokenIngresso`, `TokenUscita` | int, facoltativi | dal resoconto di Anthropic |
| `CostoStimatoUsd` | decimal(10,2), facoltativo | calcolato dai token |
| `IdUtente`, `NomeUtente` | int / nvarchar(100) | chi ha lanciato l'invio |
| `DataInvio`, `DataFine` | datetime2 | UTC |

**Altro, nel codice e non nello schema**:
- permesso nuovo `Permessi.TitoliClienteControlli = "controlli.titolicliente"`, da aggiungere sia in
  `Permessi.Tutti` sia in `DatiIniziali.Catalogo()`;
- voce di menu e guida;
- audit `controlli.titolo.confermato`, `.modificato`, `.automatico`, `glossario.*`, `controlli.titoli.generazione`;
- elenco delle parole vaghe e delle parole di enti in un'impostazione modificabile, non nel database;
- il pulsante «Genera proposte con l'AI» nella pagina chiede conferma mostrando quanti controlli e il costo stimato;
  il primo giro sui 1829 controlli parte solo dopo l'ok di Mirko;
- i generatori dei documenti ricevono i titoli insieme al componente dei laboratori esterni (un unico punto, come oggi
  per la pulizia).

## 6. Decisioni di Mirko (10/12/2026)
1. **Stile**: A normale; B solo quando A non cita almeno 2 parametri in 80 caratteri. Nello stile A:
   - controllo misto → «Microbiologica e chimica», con almeno un parametro per tipo;
   - niente parole vaghe o che sembrano promesse («completo», «routine», «di legge», «conforme»): si descrive cosa
     contiene;
   - minuscole per i nomi comuni, maiuscola solo per i nomi scientifici.
2. **Profili, enti e clienti** (ULSS5, Comune di Gabicce…): sempre tolti dalla proposta; chi conferma può rimetterli.
3. **Unità campionarie**: sì nel titolo («su 5 unità»).
4. **Modello**: Claude Opus 5.5 con l'invio a lotti.
5. **Ordine dei parametri**: approvato come al §4.1.
6. **Excel**: nessun import (§0).
7. **AI sui 1829 controlli**: solo dopo un ok a parte.

## 7. Precisazioni di Mirko all'ok (10/12/2026) e realizzazione
1. **Glossario matrici con nomi brevi** (es. «Acqua di piscina»), così lo stile A sta in 80 caratteri. Con l'ordine dei
   parametri approvato, 3458 torna stile A: «Acqua di piscina – Microbiologica e chimica (Pseudomonas, nitrati e altri
   12)», 77 caratteri (i nitrati, chimici di sicurezza, vengono prima del cloro).
2. **Prima il glossario, poi i titoli.**
   - Pulsante «Proponi glossario con l'AI»: nome per il cliente, categoria e priorità dei parametri usati nei controlli
     attivi (più il nome breve delle matrici prevalenti nette). Il programma aggiunge anche 9 famiglie di matrici da
     confermare (Acqua potabile, Acqua di piscina, Acque reflue, Acqua di pozzo, Acqua, Superfici, Aria ambiente,
     Alimenti, Imballaggi), senza AI.
   - Pagina per rivedere e confermare il glossario, anche per gruppi.
   - La generazione dei titoli usa solo voci confermate. Un controllo con parametri o matrice non confermati non si genera
     e va nell'elenco «Manca glossario».
   - Categoria 0 = il parametro non va nel titolo (prestazioni non analitiche, preparativa).
3. **Dove si lavora**: in LaboratorioAI_Test solo la prova su circa 50 controlli tra i più usati (glossario e titoli),
   per vedere qualità e costo reale. Il giro completo e le conferme si fanno in produzione dopo la pubblicazione. Le
   conferme fatte in test non vanno in produzione: i database sono separati e la migrazione crea tabelle vuote.
4. **Permesso `controlli.titolicliente`**: in nessun ruolo predefinito, lo assegna Mirko. Come tutti i permessi,
   l'Amministratore lo ha comunque (regola del programma: «l'Amministratore ha sempre tutti i permessi»).
5. **Prima di ogni invio all'AI** la pagina mostra il costo stimato e aspetta la conferma.

Scelte di realizzazione:
- **L'AI dei titoli sceglie, il programma scrive.** L'AI riceve matrice, tipo predefinito e parametri (nomi del
  glossario, in ordine) e risponde solo con il tipo di analisi e quali parametri citare. Il titolo lo compone il
  programma con le regole del §4.1 e lo verificano i controlli del §4.3. Se la scelta dell'AI non passa, resta la
  proposta del programma con un avviso. Così le risposte sono brevi e il costo scende molto rispetto alla stima del
  §4.5 (che contava anche il ragionamento).
- **Glossario per `IdParametro`**: in ArcLab lo stesso parametro copre a volte prove diverse (es. «Allergene Noce» vale
  per noce, pecan, macadamia e noce del Brasile; «Grassi» anche per i grassi saturi). Nel titolo conta come un solo
  parametro con il nome del glossario.
- **Unità campionarie**: si riconoscono da «U.C.» o «unità campionaria» nel nome della prova o del parametro; N = righe
  di quel parametro.
- **Avviso sopra 60 caratteri**: non è un avviso dei controlli (avrebbe segnato quasi tutti i titoli), ma il contatore
  della pagina diventa arancione sopra 60 e rosso sopra 80.
- **Nomi dei clienti** nei controlli automatici: non cercati (l'AI non vede il titolo ArcLab, quindi non li conosce); si
  cercano le parole di profili ed enti («profilo», «ULSS», «ASL», «AUSL», «Comune di», «Regione»).
- **Stima del costo** (dati veri del 10/12/2026, Claude Opus 5.5 a lotti):
  - prova sui 50 controlli più usati: glossario circa $0,04 (73 parametri e 10 matrici, 3 richieste); titoli circa
    $0,06 (33 controlli con più di un parametro). In tutto circa **$0,10**. I 50 controlli coprono 25.741 dei 31.866
    campioni degli ultimi 2 anni;
  - giro completo in produzione: circa $3–5, invece dei $25 del §4.5.
- **Ripiego**: il titolo ArcLab ripulito toglie nomi dei laboratori, parole di accreditamento e (dal 10/12/2026, su
  richiesta di Mirko) numero ACCREDIA dei laboratori esterni e frasi come «presso laboratorio n°…» o «(numero
  accreditamento)». Per 2715, 2803, 2810 e 3136 resta «Alimenti Chimico Olio profilo N - prove eseguite in subappalto».

## 8. Titoli confermati e «Cod.» nei documenti per il cliente (ok di Mirko, 11/12/2026)
Decisioni:
1. Il titolo si scrive così com'è (niente maiuscolo). Nel preventivo l'intestazione è «Analisi di laboratorio – *titolo*»,
   in grassetto.
2. Si usa il titolo confermato solo se il testo nel documento è ancora quello di ArcLab (uguale al titolo ArcLab al
   momento della conferma, a meno di maiuscole e spazi) o è vuoto. Se l'operatore ha scritto una descrizione sua, resta
   la sua, sempre con la pulizia automatica. I gruppi di controlli tengono sempre la descrizione dell'operatore.
3. Vale per i documenti generati da ora. Le offerte firmate sono salvate come PDF con impronta e non cambiano. Un
   documento scaricato di nuovo dall'app (preventivo, ordine) esce con le regole del giorno, come già per la pulizia
   dei laboratori.

Dove va il codice (sempre «Cod. NNNN»):
| Documento | Titolo | Codice |
|---|---|---|
| Preventivo Word e PDF | intestazione «Analisi di laboratorio – titolo» | riga piccola grigia sotto: «Cod. 3532», gruppo «Cod. 3532, 3600» (solo i codici ArcLab); proposte e controlli liberi: nessun codice |
| Offerta laboratorio PDF e portale | colonna «Incarico» e intestazione del dettaglio | colonna «Cod.»; riga piccola sotto l'intestazione del dettaglio |
| Ordine di accettazione Word e PDF | riga «Controllo» | riga «Cod.» subito sotto |
| Ordine dei privati | riepilogo e «Analisi – titolo»; Allegato 1 | colonna «Cod.» nel riepilogo; riga piccola grigia sotto l'intestazione e sotto la casella dell'Allegato 1 |
| Contratto di consulenza | intestazione dell'analisi | riga piccola grigia sotto |

Realizzazione: i titoli confermati arrivano ai documenti con lo stesso oggetto della pulizia dei laboratori
(`LaboratoriEsterniPerCliente.TitoloControllo`), letto una volta per richiesta; le regole del codice sono in
`Core/TitoliCliente/TitoliNeiDocumenti.cs`. Le pagine interne dei colleghi tengono «(ID …)».

Precisazioni dell'11/12/2026 (Mirko):
- Un controllo non ancora in ArcLab (proposta «P0012», controllo libero «L00001») nei documenti per il cliente non ha
  codice; in un gruppo si citano solo i codici ArcLab. Le pagine interne continuano a mostrare P… e L…. Questo cambia
  quanto detto in definizione-proposta-controlli-preventivi.md §3 («proposta P0012» nell'intestazione dell'offerta).

### Punto aperto: copia salvata dei documenti inviati (da fare, non ancora deciso quando)
Quando un preventivo o un ordine passa a «Inviato», il programma salva una copia PDF con impronta, come fa già per le
offerte firmate (`ApprovazioneCondizioni.OffertaPdf` e `OffertaImpronta`). Da quel momento lo scaricamento restituisce
quella copia e non un documento rigenerato, così titoli, pulizia e testi cambiati dopo non toccano un documento già
mandato. Da definire prima di realizzarlo: dove salvare la copia (servirà una migrazione), come si chiama lo stato
«Inviato» per gli ordini, cosa succede se l'operatore deve correggere un documento già inviato (nuova versione con
storico).

### Numeri ACCREDIA dei laboratori esterni (11/12/2026)
- Il numero ACCREDIA di un laboratorio esterno non deve mai comparire nei documenti per il cliente, anche senza marchio.
- Dall'11/12/2026 in ArcLab i nomi dei laboratori non hanno più numeri: il numero attuale sta solo in
  `LabEsterno.NumeroAccredia`. La pulizia usa quella colonna più una lista fissa nel codice dei numeri vecchi (prima del
  2025), presi dai nomi ArcLab del 10/12/2026 (`Core/Offerte/NumeriAccreditamentoStorici.cs`). Nessun'altra parte del
  programma leggeva il numero dal nome.
- Verifica dell'11/12/2026 su tutti i 1829 controlli attivi (1019 con prove in subappalto): dopo la pulizia nessun titolo
  contiene un numero ACCREDIA, vecchio o nuovo. Restano 10 «23» che sono numeri di profilo (es. «profilo 23»).

### Punti aperti per il futuro
- **Documenti in inglese**: oggi nessun documento per il cliente è in inglese. Quando ci saranno, la nota § userà
  `LabEsterno.FraseInglese`, tolto l'eventuale punto finale, seguita da «– test not accredited by our Laboratory».
- **Excel «certificato» della Consultazione**: resta un'esportazione interna; contiene nome e numero ACCREDIA del
  laboratorio esterno e non va mandato al cliente. Non si tocca.

### Risposte dell'AI tagliate (14/12/2026)
- Il limite di lunghezza delle risposte è un tetto, non un costo: va largo (100 token per parametro, 40 per matrice).
- Se una risposta arriva tagliata si salvano le voci complete e l'esito lo dice; le altre restano da proporre al prossimo invio.
- Le risposte dei lotti non si conservano nel database: Anthropic le tiene 29 giorni e il pulsante «Rileggi risposte» le
  rilegge gratis.
