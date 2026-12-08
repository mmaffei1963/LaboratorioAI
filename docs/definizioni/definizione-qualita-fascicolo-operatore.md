# Definizione — Qualità: fascicolo operatore

Definizione approvata da Mirko il 07/12/2026 (richiesta in chat con Claude Code, risposte alle domande nello stesso giorno).
Realizzata il 07/12/2026: vedi `CHANGELOG.md`. Dove il codice dice altro, vale il codice.

## Scopo
Scelto un operatore e un periodo, vedere in una sola pagina tutto il suo controllo qualità sui metodi **accreditati**:
1. proficiency test / circuiti (PT esterni e interni);
2. prove in doppio (ripetibilità microbiologici, chimici, MPN);
3. prove di congruità delle diluizioni (χ²).

Serve per la valutazione periodica del personale (ISO/IEC 17025 §6.2) e per i riesami.

## Pagina
Qualità › **Fascicolo operatore** (`/Qualita/FascicoloOperatore`), permesso `qualita.consulta`, dopo «Prove in doppio».

### Filtri
- **Operatore** (obbligatorio): in servizio (Organico.FineProf vuota o futura) e non elencato nell'impostazione
  `Qualita.PT.OperatoriEsclusi`. L'elenco comprende chi nel periodo ha eseguito prove (operatore di fine prova) o PT.
- **Dal / Al**: predefinito ultimi 12 mesi fino a oggi.
- **PT**: tutti / solo esterni / solo interni (CQ.Esterno_Interno: 1 = esterni, 0 = interni); predefinito «tutti».
- **Metodo** (facoltativo): un metodo accreditato, con le revisioni unite.

### Metodi
Solo metodi accreditati con procedura attiva (`IRepositoryPt.MetodiAccreditatiAsync`), raggruppati con
`MotorePt.ChiaveMetodo(parametro, RifBiblio)`: le revisioni dello stesso metodo (stesso parametro e riferimento) stanno insieme.
PT, prove in doppio e prove eseguite sono abbinati al metodo con la stessa chiave; quelli di metodi non accreditati non contano.

### Contenuto
1. **Riepilogo** per sezione: prove, entro limite/OK, attenzione/dubbie, fuori limite/insoddisfacenti, senza limite, classe A/B/C.
   Per i PT con filtro «tutti»: esterni, interni e totale.
2. **Tabella per metodo**: un metodo accreditato per riga se nel periodo l'operatore ha eseguito prove, PT o prove in doppio su quel metodo.
   - Colonne:
     - prove eseguite (decisione 1: query di sola lettura su ArcLab, `prove.OperatoreFine → mansione → Organico`,
       data di fine prova o, se manca, di inizio);
     - PT: prove, esterne/interne, dubbi, insoddisfacenti, OK dopo l'ultimo insoddisfacente, classe;
     - prove in doppio: tipo, prove (con quelle senza limite), attenzione, fuori, classe;
     - χ²: prove, oltre 3,842, classe.
   - Colori: righe rosse con almeno un esito fuori/insoddisfacente; righe gialle con prove eseguite ma nessun controllo nel periodo.
3. **Dettaglio dei PT** per metodo (espandibile): data, esterno/interno, circuito, campione, matrice, trovato, atteso, z, esito,
   commenti e azioni.

### Regole
- **Esito PT**:
  - OK se |z| ≤ 2;
  - dubbio se 2 < |z| < 3;
  - insoddisfacente se |z| ≥ 3.

  PT **senza z-score**: dal 08/12/2026 solo nei metodi qualitativi (esterni e interni) trovato diverso da atteso =
  insoddisfacente, uguale = OK; i quantitativi senza z non sono valutabili. Prima la regola valeva per tutti i PT interni.
- **Esito prove in doppio e χ²**: quelli della pagina Prove in doppio (`ProvaDoppio.Esito`). Le prove MPN contano solo se G è calcolabile.
- **Classe**: `MotorePt.Classe` sulle sole prove del periodo, **senza recupero** (decisione 2):
  - C se fuori ≥ 5% oppure OK < 85%;
  - B se OK < 95%;
  - A negli altri casi.

  Dubbi e «attenzione» pesano come WARN. A parte si mostra il numero di PT OK dopo l'ultimo insoddisfacente.

### Collegamenti
- **Dubbi/attenzione e insoddisfacenti/fuori**: sono due colonne separate, entrambe cliccabili (decisione 4).
  - Per le prove in doppio e il χ² il clic apre `/Qualita/Doppi` con tipo, periodo, operatore, esito e **tutti gli IdMetodo**
    delle revisioni coinvolte. `/Qualita/Doppi` ora accetta più metodi: `metodo=1,2` oppure `metodo=1&metodo=2` (decisione 5).
  - Per i PT il clic apre il dettaglio del metodo nella pagina.
- **Dal nome dell'operatore**:
  - nella sintesi Prove in doppio: link al fascicolo con lo stesso periodo;
  - nel riepilogo PT: link al fascicolo dal 1° gennaio dell'anno scelto a oggi, con lo stesso tipo di PT.

### Stampa ed Excel
- **Stampa/PDF**: A4 orizzontale. Intestazione con operatore, periodo, tipo di PT e data di estrazione. In fondo il riquadro
  «Note / esito della valutazione» e la firma del Responsabile di laboratorio con data (decisione 6).
- **Excel**: fogli Riepilogo, Per metodo, PT, Doppi NC. L'export viene registrato in audit (`qualita.fascicolo.esporta`).

## Vincoli
- ArcLab solo in lettura, nessuna migrazione.
- Calcoli in Core (`MotoreFascicoloOperatore`) con test (`MotoreFascicoloOperatoreTest`).

## Metodi qualitativi (08/12/2026)
- Per i metodi qualitativi il fascicolo mostra VP, FN, VN, FP, sensibilità e specificità **dell'operatore**:
  - nella tabella «Per metodo», sotto il nome (in rosso se sotto il 100%);
  - nel riquadro dentro il dettaglio dei PT;
  - nelle colonne del foglio «Per metodo» dell'Excel.
- Regole in `definizione-qualita-pt.md`.
