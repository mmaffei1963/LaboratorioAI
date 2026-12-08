# Definizione — Qualità: fascicolo metodo

Definizione approvata da Mirko l'08/12/2026: richiesta in chat con Claude Code e risposte «come consigli» alle cinque domande.
Realizzata l'08/12/2026, vedi `CHANGELOG.md`. Dove il codice dice altro, vale il codice. È il gemello del fascicolo operatore
(`definizione-qualita-fascicolo-operatore.md`).

## Scopo
Scelto un metodo accreditato, vedere in una sola pagina tutta la sua storia di controllo qualità:
- PT esterni e interni;
- prove in doppio;
- congruità delle diluizioni (χ²);
- la procedura di prova (PP) del metodo.

Serve per i riesami, per la matrice dei rischi e per le visite ACCREDIA.

## Pagina
Qualità › **Fascicolo metodo** (`/Qualita/FascicoloMetodo`), permesso `qualita.consulta`, nel menu dopo «Fascicolo operatore».

### Filtri
- **Metodo** (obbligatorio):
  - metodi accreditati con procedura attiva (`IRepositoryPt.MetodiAccreditatiAsync`);
  - le revisioni sono raggruppate con `MotorePt.ChiaveMetodo` (stesso parametro e riferimento normativo = stesso metodo);
  - il parametro della pagina è `metodo=<chiave>`;
  - dalle altre pagine si arriva con `id=<IdMetodo ArcLab>`, che porta al metodo con tutte le revisioni;
  - un IdMetodo non accreditato mostra un avviso.
- **Periodo**:
  - predefinito i 4 anni fino a oggi (`dal` = oggi − 4 anni + 1 giorno);
  - un periodo unico per tutte le sezioni;
  - sotto «Periodi diversi per sezione» si può dare un periodo a PT (`ptDal`/`ptAl`), prove in doppio (`dpDal`/`dpAl`) e
    χ² diluizioni (`dlDal`/`dlAl`); un campo vuoto usa il periodo unico.
- **PT**: tutti / solo esterni / solo interni; predefinito tutti.
- **Operatore** (facoltativo): chi ha PT, prove in doppio, χ² o prove eseguite sul metodo nei periodi.
  - Decisione 4: si mostrano anche gli operatori non più in servizio, con «(non in servizio)».
  - Restano fuori solo i nomi dell'impostazione `Qualita.PT.OperatoriEsclusi`.
  - Con un operatore scelto, tutte le sezioni riguardano solo lui.

### Contenuto
1. **Intestazione**:
   - parametro, codici e riferimento normativo, revisioni ArcLab unite (codice, revisione, data);
   - periodo di ogni sezione e tipo di PT;
   - **PP vigente collegata** (codice, revisione, data, link alla scheda), dai collegamenti delle procedure di prova estesi
     alle altre revisioni (`LinkProcedureProva`); se manca, «nessuna PP collegata».
2. **Riepilogo** per sezione: prove, entro limite/OK, attenzione/dubbie, fuori limite/insoddisfacenti, senza limite, classe A/B/C.
   - Con «tutti» i PT si dividono in esterni, interni e totale.
   - Una sezione vuota è gialla, con «nessun controllo nel periodo».
   - Accanto ai conti, il numero di PT OK dopo l'ultimo insoddisfacente.
3. **Andamento nel tempo**:
   - grafico degli z-score dei PT, con i punti colorati per operatore e le linee ±2 e ±3 (uno solo, perché lo z non dipende
     dalla revisione);
   - carta di controllo delle prove in doppio e del χ², **una per revisione** (decisione 3), perché i limiti stanno sulla
     revisione ArcLab;
   - entrambi sono le stesse viste di PT › Grafico e Prove in doppio: `Views/Shared/_GraficoZPt.cshtml` e
     `_CartaControlloDoppi.cshtml`.
4. **Per operatore**: una riga per operatore.
   - Colonne: prove eseguite sul metodo nel periodo unico (decisione 5: query di sola lettura su ArcLab, operatore di fine
     prova), PT (prove, esterni/interni, dubbi, insoddisfacenti, classe), prove in doppio (prove, attenzione, fuori, classe),
     χ² (prove, oltre 3,842, classe).
   - Righe rosse con almeno un esito fuori; righe gialle con prove eseguite ma nessun controllo.
   - Il nome apre il Fascicolo operatore filtrato sul metodo, con il **periodo unico** (decisione 2).
5. **Dettaglio**:
   - tabella dei PT: data, esterno/interno, circuito, campione, matrice, trovato, atteso, z, esito, operatore, commenti e azioni;
   - i numeri di dubbi e insoddisfacenti dei PT mostrano nella stessa pagina solo quei PT (decisione 1);
   - i numeri di attenzione e fuori delle prove in doppio e del χ² aprono `/Qualita/Doppi` con tipo, periodo della sezione,
     tutte le revisioni del metodo, esito ed eventuale operatore.

### Regole
- Esiti e classe sono quelli del fascicolo operatore:
  - PT con z: OK se |z| ≤ 2, dubbio se 2 < |z| < 3, insoddisfacente se |z| ≥ 3;
  - PT senza z: solo nei metodi qualitativi (esterni e interni) trovato diverso da atteso = insoddisfacente; quantitativi senza z non valutabili (08/12/2026);
  - prove in doppio e χ²: esiti della pagina Prove in doppio, e le MPN contano solo con G calcolabile;
  - classe con `MotorePt.Classe` sulle prove del periodo, senza recupero.
- Nei totali del metodo contano tutte le prove, anche quelle degli operatori esclusi dalla ripartizione.

### Stampa ed Excel
- **Stampa/PDF**: A4 orizzontale.
  - Prima pagina: intestazione, PP e riepilogo.
  - PT, prove in doppio, χ² diluizioni e operatori iniziano ciascuno su una pagina nuova.
  - Piè di pagina con il metodo a sinistra e «Pagina X di Y» a destra.
  - In fondo il riquadro «Note / esito della valutazione» e la firma del Responsabile di laboratorio con data.
  - Il piè di pagina con i numeri di pagina funziona con Edge e Chrome.
- **Excel**:
  - fogli Riepilogo (con i periodi, le revisioni e la PP), PT, Doppi, Diluizioni, Operatori;
  - nei fogli Doppi e Diluizioni ci sono tutte le prove del metodo nel periodo, non solo le NC;
  - l'export è registrato in audit (`qualita.fascicolometodo.esporta`).

### Collegamenti verso il fascicolo metodo
- Fascicolo operatore: nome del metodo nella tabella per metodo.
- Prove in doppio › sintesi: nome del metodo.
- PT › copertura: nome del metodo.
- Matrice dei rischi › scheda: nome del metodo (primo metodo ArcLab collegato).
- Procedure di prova › scheda: ogni metodo ArcLab collegato.

## Vincoli
- ArcLab solo in lettura, nessuna migrazione.
- Calcoli in Core (`MotoreFascicoloMetodo`), con i test in `MotoreFascicoloMetodoTest`.

## Metodi qualitativi (08/12/2026)
- Nella sezione PT dei metodi qualitativi (Tipo metodo di ArcLab) c'è il riquadro «Metodo qualitativo»: VP, FN, VN, FP,
  sensibilità e specificità sui PT della sezione (periodo, tipo, operatore). Sotto ci sono le righe non contate.
  Regole in `definizione-qualita-pt.md`.
- Nel foglio Riepilogo dell'Excel c'è una riga con conteggi e S / Sp.
