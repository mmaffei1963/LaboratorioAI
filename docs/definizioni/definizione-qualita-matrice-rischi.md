> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-qualita-matrice-rischi.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Definizione — Qualità › Matrice dei rischi per metodo (Mod. Q03_A)

Stato: **fasi 1 (05/12), 2 e 3 (06/12/2026) realizzate** (vedi «Stato realizzazione» in fondo). Sostituisce il file `MOD_Q03_A_Matrice_dei_Rischi_Per_Metodo2026_4.xlsm` (rev 00 del 22/12/23, ultimo aggiornamento 22/12/2025).
Sezione: menu «Qualità», permessi esistenti `QualitaConsulta` (vedere/stampare) e `QualitaGestisci` (modificare/approvare). Nessuna scrittura su ArcLab.

## 1. Cosa c'è nel file Excel (analisi)
- 26 fogli «scheda» (25 + IONE AMMONIO), uno per **parametro/metodo accreditato**: più schede possono condividere la stessa norma (Lieviti / Muffe / Lieviti e muffe; Salmonella alimenti / superfici).
- Ogni scheda ha:
  - intestazione: metodo (Q1), matrice (Acque / Alimenti / Superfici alimentari sanificate), reparto (Chimica / Microbiologia), settore/utilizzo del dato;
  - **10 righe di rischio** (aspetti fissi), ciascuna con: tipo (rischio/opportunità), 8 dimensioni di contesto (Aziendale, Competitivo-Mercato, Normativo-Legale-Istituzionale, Economico/Finanziario, Scientifico/Tecnologico, Ambientale/Territoriale, Sociale/Culturale, Di filiera), descrizione del rischio (testo fisso), **dettaglio scostamento** (testo con i numeri), Probabilità 0–3, Gravità 1–3, PxG, azioni/riferimento procedura;
  - **attribuzione area di competenza PT**: riferibilità metrologica, stabilità/robustezza, richieste clienti, disponibilità PT, idoneità PT, documentazione, decisione, n° area;
  - **indicazioni da riportare sul RdP** (fino a 7 righe);
  - **valutazione complessiva** (testo).
- Fogli di servizio: PIANIFICAZIONE (aree di competenza PT con procedimento, metodi, frequenza), DICITURE RDP (raccolta delle indicazioni RdP), Aggiornamenti (data).
- Legenda livelli: 1–2 Trascurabile (monitoraggio triennale), 3–4 ALARP (annuale, priorità media), 6–9 Inaccettabile (trimestrale/azioni urgenti, priorità alta).

Aspetti (righe):
1. Frequenza esecuzione prova
2. Complessità tecnica della prova
3. Complessità tecnica strumentale
4. Valutazione circuiti interlaboratorio
5. Valutazione prove in doppio — oppure, per i qualitativi (Salmonella, Listeria alimenti/superfici), Valutazione prove su campioni artificialmente contaminati
6. NC da clienti
7. Presenza di limiti normativi cogenti per il parametro
8. Il parametro ricercato è un patogeno
9. N analisi per anno per metodo
10. Valutazione incertezza

## 2. Decisioni di Mirko (05/12/2026)
1. Metodi: **le schede del file** (= gli accreditati). Ogni scheda si collega a uno o più IdMetodo di ArcLab (per le revisioni dello stesso metodo).
2. Soglie per la Probabilità proposta: **le imposta Claude** (§4), modificabili da Impostazioni.
3. NC da clienti: registrate su carta → inserimento manuale del numero, **preimpostato 0**.
4. Campioni artificialmente contaminati: sono nei **PT interni** (CQ, Esterno_Interno = 0).
5. Primo caricamento: **import dal file .xlsm** di testi, punteggi, decisioni, diciture, valutazioni, aree PT.

## 3. Dati calcolati da LabAI (finestra di riferimento: anno del riesame)
| Aspetto | Fonte | Testo generato (esempio) |
|---|---|---|
| Frequenza | ArcLab prove del metodo, per trimestre | «Nell'ultimo anno la minima frequenza in un trimestre è stata di 54 determinazioni (3° trimestre), la massima di 113 (2° trimestre)» |
| N analisi/anno | ArcLab prove del metodo | «Nell'ultimo anno l'analisi è stata eseguita 285 volte» |
| Circuiti interlaboratorio | modulo PT (esterni), ultimi N anni | «Su 16 prove relative a 6 circuiti negli ultimi 13 anni nessuno z-score ≥ 2» |
| Prove in doppio | modulo Prove in doppio (ripetibilità micro, chimici, MPN; χ² diluizioni come informazione aggiuntiva) | «Su 50 prove in doppio negli ultimi 3 anni nessun superamento del limite r» |
| Campioni contaminati | modulo PT, interni | «Su 36 prove negli ultimi 3 anni nessun esito non soddisfacente» |
| NC da clienti | manuale (default 0) | «Non sono state registrate NC da cliente per questo metodo» |
Gli altri aspetti (complessità, limiti cogenti, patogeno, incertezza) sono testi e punteggi manuali, ripresi dalla revisione precedente.
Il testo calcolato si può sempre modificare a mano; LabAI conserva sia il proposto sia il definitivo.

## 4. Soglie della Probabilità proposta (prima impostazione)
La proposta è solo un suggerimento: la Probabilità definitiva la conferma l'utente. La Gravità è sempre manuale.
- **Frequenza** (minimo trimestrale): ≥ 30 → 1; 10–29 → 2; < 10 → 3.
- **N analisi/anno**: < 5.000 → 1; 5.000–15.000 → 2; > 15.000 → 3.
- **Circuiti interlaboratorio** (ultimi 4 anni): almeno un |z| ≥ 3 → 3; almeno due 2 ≤ |z| < 3 oppure > 10% discutibili → 2; altrimenti 1; nessun PT nel periodo → 2.
- **Prove in doppio** (ultimi 3 anni): fuori limite ≤ 5% → 1; 5–10% → 2; > 10% → 3; meno di 10 prove → 2.
- **Campioni contaminati** (PT interni, ultimi 3 anni): nessun insoddisfacente → 1; uno → 2; più di uno o > 10% → 3.
- **NC da clienti** (anno): 0 → 1; 1 → 2; ≥ 2 → 3.
Le soglie stanno in Impostazioni (`Qualita.MatriceRischi.*`).

## 5. Riesame e revisioni
- Una **revisione** della matrice per riesame (di norma annuale): Bozza → Approvata.
- «Nuovo riesame» copia la revisione approvata precedente (testi, punteggi, decisioni, diciture) e **ricalcola** i dati del §3 con le nuove proposte; evidenzia dove la Probabilità proposta differisce da quella precedente.
- L'approvazione congela la revisione (data, utente); le revisioni approvate non si modificano più. Nessuna cancellazione fisica.
- Data «Aggiornato il» = data di approvazione.

## 6. Pagine
1. **Matrice rischi – elenco schede**: metodo, matrice, reparto, area PT, PxG massimo con colore del livello, n° righe ALARP/Inaccettabili, filtri per matrice/reparto/livello. Selettore della revisione.
2. **Scheda metodo**: le 10 righe (dimensioni come spunte, dettaglio proposto/definitivo, P proposta/P/G/PxG colorato, azioni), attribuzione area PT, indicazioni RdP, valutazione complessiva (con pulsante «Proponi testo con AI» che parte dai punteggi). Collegamenti ai dettagli: PT, Prove in doppio, conteggi ArcLab.
3. **Stampa / PDF** nel formato Mod. Q03_A (una scheda per pagina, A4 orizzontale, legenda in calce) ed **Excel** (un foglio per scheda + riepilogo).
4. **Aree di competenza PT** (ex PIANIFICAZIONE): n° area, procedimento, metodi collegati, frequenza di partecipazione; collegamento alla Copertura PT.
5. **Diciture RdP**: elenco unico per metodo, stampabile ed esportabile.
6. **Collega metodi ArcLab** (una volta): per ogni scheda la scelta degli IdMetodo; l'import propone l'abbinamento per norma (RifBiblio) e parametro.

## 7. Modello dati (db LaboratorioAI, migrazione EF creata da Mirko)
- `SchedeRischioMetodo` (IdSchedaRischioMetodo, Nome, Metodo, Matrice, Reparto, Settore, Patogeno, Qualitativo, Ordine, Attiva)
- `SchedeRischioMetodiArcLab` (IdSchedaRischioMetodoArcLab, IdSchedaRischioMetodo, IdMetodoArcLab)
- `RevisioniMatriceRischi` (IdRevisioneMatriceRischi, Titolo, DataRiesame, Stato, DataApprovazioneUtc, ApprovataDa, Note)
- `VociMatriceRischi` (IdVoceMatriceRischi, IdRevisioneMatriceRischi, IdSchedaRischioMetodo, Aspetto, Tipo, 8 flag dimensioni, DescrizioneRischio, DettaglioProposto, Dettaglio, ProbabilitaProposta, Probabilita, Gravita, Azioni, DatiCalcolatiJson)
- `ValutazioniSchedaRischio` (IdValutazioneSchedaRischio, IdRevisione, IdScheda, riferibilità, stabilità, richieste clienti, disponibilità PT, idoneità PT, documentazione, decisione, NAreaCompetenza, NcClienti, ValutazioneComplessiva, DicitureRdp)
- `AreeCompetenzaPt` (IdAreaCompetenzaPt, Numero, Procedimento, Frequenza, Note, Attiva)
PxG e livello non si salvano: si calcolano in Core (`MotoreMatriceRischi`).

## 8. Fasi
1. Modello + import dal file + elenco/scheda/stampa (revisione 2025 importata come «Approvata»).
2. Calcoli automatici (§3–4) e «Nuovo riesame 2026».
3. Proposta AI della valutazione complessiva; aree PT e diciture RdP.

## Punti aperti
- Verificare in ArcLab come riconoscere i metodi qualitativi e la «prova» da contare per frequenza/N analisi (prove con DataFineProva nell'anno).
- Abbinamento IdMetodo per le schede che condividono la norma (es. Lieviti / Muffe): per parametro.

## Stato realizzazione
- **05/12/2026 – fase 1 realizzata** (pacchetto `matrice_rischi.tgz`, migrazione `MatriceRischi`). Differenze rispetto al §7:
  - tabelle nello schema `qualita`: SchedeRischioMetodo (con Codice = nome del foglio Excel, chiave dei reimport), SchedeRischioMetodiArcLab, RevisioniMatriceRischi (Stato Bozza/Approvata/Annullata, flag Importata), VociMatriceRischi, ValutazioniSchedeRischio, **DicitureRdpSchede** (tabella a parte, per revisione, con Verificata), AreeCompetenzaPt;
  - le 8 dimensioni di contesto nel file sono quasi vuote: un solo campo testo `Contesto`;
  - «Nuovo riesame» in fase 1 copia l'ultima approvata senza ricalcoli (i ricalcoli arrivano in fase 2); una sola bozza alla volta; la bozza si approva o si annulla;
  - il reimport dal file è possibile finché non esiste una revisione fatta in LabAI (le importazioni precedenti vengono annullate).
- Nel file: area di competenza n. 11 usata sia per pH sia per Spettrofotometria (Ione Ammonio, che nella sua scheda ha area 14) → da correggere.
- **06/12/2026 – fase 2 realizzata** (pacchetto `matrice_rischi_fase2.tgz`, nessuna migrazione):
  - pagina «Collega metodi ArcLab» (proposta automatica per norma contenuta nel testo della scheda + parametro = nome della scheda); le prove si uniscono per chiave parametro|norma (`MotorePt.ChiaveMetodo`), quindi tutte le revisioni dello stesso metodo;
  - anno di riferimento = anno della data del riesame (gennaio–marzo: anno prima); frequenza solo sui trimestri conclusi; conteggio prove su data fine prova (o inizio se manca);
  - circuiti: storico + ultimi 4 anni (P sugli ultimi 4 anni), ultimo circuito indicato; doppi: ripetibilità micro/chimici/MPN ultimi 3 anni, χ² diluizioni solo informativo; contaminati: PT interni, non soddisfacente = |z| ≥ 3 o trovato ≠ atteso (da verificare con i dati reali);
  - «Ricalcola» con opzione «aggiorna anche dettaglio e P»; il nuovo riesame si ricalcola subito; la gravità non viene mai toccata;
  - soglie per ora fisse nel codice (`SoglieMatriceRischi`), non ancora da Impostazioni.
  - Limite: Salmonella/Listeria alimenti e superfici condividono lo stesso metodo ArcLab → stessi conteggi (manca la distinzione per matrice).
- **06/12/2026 – fase 3 (valutazione complessiva con AI)**: pulsante per scheda (usa i valori del form, non salva) e «per tutte» nell'elenco (solo schede con valutazione ancora identica alla revisione precedente, 4 richieste in parallelo, testi salvati in bozza); istruzioni in `ValutazioneMatriceAi.Sistema` (solo dati forniti, citare righe ALARP/inaccettabili, niente «sempre positivi» con esiti negativi, stile dell'anno prima). Avviso «valutazione da rivedere» = testo uguale alla revisione precedente e almeno una P cambiata. Schede tolte dalla matrice: disattivate, restano nelle revisioni approvate.

## Metodi qualitativi: sensibilità e specificità (decisioni di Mirko, 08/12/2026)
- Per i metodi qualitativi (Tipo metodo di ArcLab) il dettaglio proposto riporta VP, FN, VN, FP, sensibilità e specificità:
  - riga «circuiti interlaboratorio»: PT esterni degli ultimi 4 anni;
  - riga «campioni artificialmente contaminati»: PT interni degli ultimi 3 anni.
- S o Sp sotto il 100% → probabilità proposta almeno 2.
- «n.d.» non cambia la probabilità, ma il dettaglio lo dice esplicitamente:
  - «Nessun campione positivo nei circuiti esterni del periodo: sensibilità non valutabile»;
  - lo stesso per i negativi e la specificità, e per i campioni contaminati.
- Campioni contaminati, non soddisfacente:
  - |z| ≥ 3;
  - senza z, solo nei qualitativi: trovato ≠ atteso (prima valeva per tutti).
- Esempio, Salmonella 250 g sulla bozza del 06/12/2026:
  - circuiti: VN 3, sensibilità n.d.;
  - contaminati: VP 28, VN 22, S e Sp 100%.
