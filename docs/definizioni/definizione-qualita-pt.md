> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-qualita-pt.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Definizione — Qualità: Proficiency test (PT)

Bozza del 04/12/2026. In attesa di due conferme di Mirko (§7) prima di realizzare.

## Decisioni di Mirko (04/12/2026)
- I report Access da portare in LaboratorioAI sono due: «Riepilogo proficiency test per operatore» (rPT_RiepilogoFinale_Operatori) e «Proficiency Test – Metodo-Operatore» (EL.16 rev 00, CQestGen). Le pagine proposte vanno bene (1).
- Si aggiungono il grafico degli z-score nel tempo e la pagina di copertura PT (2).
- «Simoncelli Giulia» e «Simoncelli Giulia_L» sono due operatrici diverse e restano separate (3).
- L'anno di partenza si sceglie nella pagina (4).
- Sezione «Qualità» con gli stessi permessi degli strumenti (`qualita.consulta`). Dati di ArcLab in sola lettura.

## Fonte: ArcLab, tabella CQ (struttura letta il 04/12/2026)
- **Colonne:**
  - IDQM, NumeroQM, DataArrivo, NumeroCampione;
  - Tipocontrollo (→ TipoControllo: 1 = «Circuito Valutazione Esterna», unico valore);
  - IDmetodo, Risultato_trovato, Risultato_atteso, Z_Score (real), Commenti;
  - Esterno_Interno (int: 0 = 470 righe, 1 = 1401 righe);
  - RisultatoT1, T2, A1, A2, B1, B2, C1, C2, ZT1 (non usati dai report);
  - IdOperatore (→ Organico), Circuito, [Azioni Intraprese], [Esito delle azioni], Matrice.
- **Metodica** (come Access): CodMetodo – DettagliMetodo – rev. n. CodiceRevisione del DataRevisione RifBiblio. Join metodo → ProceduraMetodo (IdMetodi) → SigleProcedura; Parametro per il nome.
- **Filtri del report 2:**
  - CQ.DataArrivo > data scelta;
  - ProceduraMetodo.Attivo;
  - metodo.Accreditato;
  - TipoControllo = 1;
  - Esterno_Interno = scelta nella maschera.

## Regole del report 1 (come in Access, da confermare sulle query di base)
- **Esito della singola prova:**
  - OK se |z| ≤ 2;
  - WARN se 2 < |z| < 3;
  - FAIL se |z| ≥ 3.

  Prova valida = con Z_Score.
- **Periodo recente:** 36 mesi prima della data più recente disponibile per quel metodo. Se nel periodo recente l'operatore ha almeno 5 prove valide sul metodo, si usano quelle; altrimenti tutto lo storico dal periodo scelto.
- **Classe:**
  - C se %FAIL ≥ 5% oppure %OK < 85%;
  - B se %OK < 95%;
  - A negli altri casi;
  - «n.d.» senza prove valide.
- **Recupero:**
  - C diventa A se dopo l'ultimo FAIL ci sono almeno 3 prove OK;
  - C diventa B se ce n'è almeno 1;
  - altrimenti resta C.
- **Altri conteggi:** N. circuiti = circuiti distinti; Anni = anni distinti con prove.
- **Errore nel report Access:** la colonna «N_OK» mostra in realtà i recuperi (NRecOK). In LaboratorioAI si mostrano sia gli OK sia i recuperi.

## Pagine
1. **Riepilogo PT per operatore** (report 1):
   - per operatore e metodica: prove valide, circuiti, anni, OK, WARN e FAIL con le percentuali, base usata (recente / storico), recuperi, classe finale colorata (A verde, B giallo, C rosso);
   - filtri: anno di partenza, esterni/interni, operatore, metodo;
   - stampa/PDF ed Excel.
2. **Risultati PT per metodo e operatore** (EL.16):
   - per metodo i risultati con data, codice campione, accreditato, trovato, atteso, z-score, operatore, circuito, matrice, commenti, azioni intraprese ed esito;
   - |z| ≥ 3 in rosso (insoddisfacente), 2 < |z| < 3 in giallo (dubbio);
   - stessi filtri;
   - stampa/PDF ed Excel.
3. **Grafico degli z-score nel tempo per metodo:** punti per operatore e linee a ±2 e ±3.
4. **Copertura PT:**
   - metodi accreditati attivi senza PT nel periodo (12/24/36 mesi);
   - per ogni metodo, l'ultimo PT di ciascun operatore;
   - operatori in servizio (Organico.FineProf vuota) senza PT sul metodo.

## Da confermare (§7)
1. Esterno_Interno: quale valore (0 o 1) indica i circuiti esterni?
2. SQL delle query Access qPT_Riep_Trend_OpMet e qPT_RecOK_AfterFail_OpMet, per riprodurre al centesimo il report 1. In mancanza si usano le regole sopra.

## Metodi qualitativi: sensibilità e specificità (decisioni di Mirko, 08/12/2026)
- **Quali**: metodi con «Tipo metodo» = qualitativo in ArcLab (tabella TipoMetodo). Verificato sui dati: i loro PT hanno
  trovato e atteso 0/1 e z 0 o ±4. I PT con trovato 0/1 o il nome con «ricerca» non bastano a riconoscerli. Accreditati
  qualitativi: Salmonella (250 g, 100 g, 450 g, 2 e 5 U.C., superfici), Listeria (1 e 5 U.C., superfici); con PT solo
  Salmonella 250 g e Listeria 1 U.C.
- **Conteggi** (query Access CQQ, CQVP, CQVN, CQFN, CQFP del report CQest, EL 18), sulle prove del periodo e del filtro PT:
  - VP: trovato + atteso = 2;
  - VN: trovato + atteso = 0;
  - FN: z = −4;
  - FP: z = +4.
- **Formule**: S = VP / (VP + FN) × 100, Sp = VN / (VN + FP) × 100. Con denominatore 0 il valore è «n.d.».
  S o Sp sotto il 100% sono in rosso.
- **Righe non contate**: trovato ≠ atteso ma z = 0, come in Access. Sono elencate sotto il riquadro con data, metodo e
  commento.
- **Classe**: la classe A/B/C resta quella di MotorePt (|z| = 4 → insoddisfacente); S e Sp si aggiungono.
- **Esito di un PT**:
  - prima lo z;
  - se lo z manca, solo nei qualitativi (esterni e interni): trovato ≠ atteso = insoddisfacente, uguale = OK;
  - un quantitativo senza z non è valutabile.
- **Dove compare**:
  - PT › Risultati: un riquadro per ogni metodo ArcLab (IdMetodo, come Access);
  - fascicolo metodo e fascicoli in serie: sul metodo raggruppato;
  - fascicolo operatore: per metodo e operatore;
  - matrice dei rischi.
- **Verifica** con Access: Salmonella AFNOR BRD 07/11-12/05 (250 g), ultimi 4 anni → VP 38, VN 30, S 100%, Sp 100%,
  uguale al report.
