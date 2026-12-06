> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-qualita-doppi.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Definizione — Qualità: prove in doppio (carte di controllo)

Bozza del 05/12/2026. In attesa delle definizioni delle sorgenti dati (§5).

## Richiesta di Mirko (05/12/2026)
Portare in LaboratorioAI i tre report Access delle prove in doppio:
1. **Controllo Qualità Metodi MICROBIOLOGICI** (CarteControllo). Sorgente DatiAnalisiXCQ; filtri: metodo.IdTipoMetodo = 1, metodo, DataFineProva tra due date, Valore1 e Valore2 < MaxColonie.
2. **Controllo Qualità Metodi CHIMICI** (CarteControlloCHNew). Sorgente DatiAnalisiXCQChimicaMPN; filtri: TipoParametro = 1, metodo, DataInizioProva tra due date, MinoreDi = No.
3. **Controllo Qualità Metodi MPN** (CarteControlloMPN_stileTab). Sorgente DatiAnalisiXCQMPN; filtri: TipoParametro = 2, G non nullo, metodo, DataInizioProva tra due date.

In più:
- filtro per operatore, oltre a metodo e periodo;
- tabella di sintesi per operatore: prove in doppio per metodo e sintesi delle prestazioni.

## Cosa mostrano i report (dai PDF)
- **Micro.** Colonne:
  - campione, tipo matrice 19036, data ricevimento;
  - Val 1, Val 2 e loro log;
  - Kp = |C1 − C2| / √(C1 + C2) (verificato sulle righe del PDF);
  - r = |logC1 − logC2|;
  - operatore.

  In testata c'è il limite di ripetibilità del metodo (es. 0,19). Riquadro rosso tratteggiato = superamento del limite di ripetibilità.
- **Chimici.** Colonne: campione, data inizio prova, Val 1, Val 2, |X1 − X2|, limite di attenzione, limite di accettabilità (r), operatore. Riquadro rosso = differenza maggiore di r.
- **MPN.** Colonne:
  - campione, data ricevimento;
  - risultato 1 e 2, tubi positivi 1 e 2;
  - G, χ² e χ² al 95% (3,841);
  - operatore.

  Riquadro rosso tratteggiato = χ² calcolato maggiore del χ² al 95%.

## Proposta di pagine (da confermare)
- **«Prove in doppio»** nella cartella Qualità, permesso qualita.consulta. Tre schede: microbiologici, chimici, MPN.
  - Filtri: metodo, periodo, operatore.
  - Righe fuori limite in rosso.
  - Stampa/PDF ed Excel.
- **Sintesi per operatore e metodo:**
  - numero di prove in doppio, entro limite, fuori limite, % entro limite;
  - ultima prova, classe;
  - filtri: periodo, tipo, operatore.

## Da avere prima di realizzare (§5)
- Che cosa sono DatiAnalisiXCQ, DatiAnalisiXCQChimicaMPN e DatiAnalisiXCQMPN: viste di SQL Server su ArcLab o query di Access. In entrambi i casi serve il loro SQL, per i calcoli (Kp, limiti, G, χ²) e per i limiti per metodo.
- Dove sta MaxColonie (parametro o campo).
- Regole della classe nella sintesi.
