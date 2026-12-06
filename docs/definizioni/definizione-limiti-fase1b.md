> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-limiti-fase1b.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Limiti normativi — fase 1b: categorie, motore e colori in «Da Validare» (definizione approvata 18/10/2026)

Riferimenti: claude/definizione-limiti-fase1.md (§5-7), claude/limiti-normativi-validazione.md.

## Decisioni di Mirko (18/10/2026)
- A. Criteri che dipendono dalla fase (es. Listeria 100 UFC/g in commercio / assente in 25 g alla produzione): ArcLab non conosce la fase. Supera entrambi → rosso; supera solo il più severo → arancione «dipende dalla fase: verificare produzione o commercio».
- B. Abbinamento solo per matrice ArcLab (non per controllo), controllo eventualmente in seguito.
- C. Controlli viola: tutti — 1 unità mancante, 2 risultato mancante (grigio), 3 regole di arrotondamento/decimali del metodo, 4 E. coli > coliformi totali (acque), 5 parametro ripetuto, 6 subappalto senza frase del laboratorio esterno, 7 prelievo dopo la ricezione, 8 inizio prova oltre i tempi massimi dalla ricezione.
- Subappalto: la frase si legge dall'anagrafica LabEsterno di ArcLab (confermato).
- Tempi massimi: valori confermati (Acque 24, Legionella 48, Molluschi 24, Alimenti 48, Piscine 24 ore) e da gestire in una tabella modificabile, per famiglia o per singolo parametro ArcLab (il parametro prevale).

## Decisioni di Mirko (19-20/10/2026)
- Tempi massimi solo per le prove eseguite internamente (escluse quelle in subappalto, IdLabEsterno valorizzato); si conta dalla ricezione + Campione.RitardoAnalisi (shelf life).
- Parametro ripetuto: ammesso se compare esattamente 5 volte (5 unità campionarie, micro) o 9 volte per l'istamina; viola se il numero è diverso (es. 2, 4, 6).
- Parametri indicatori (acque D.Lgs. 18/2023, piscine) sopra il valore di parametro (es. coliformi in acqua, campione 9278): **rosso, non conforme** (regola «indicatore»), non più arancione. Arancione resta per igiene di processo, linee guida e riferimenti.

## Ordine di realizzazione
1. Categorie normative e abbinamento matrici ArcLab → categorie. — FATTO (18/10, migrazione CategorieLimiti creata).
2. Motore delle segnalazioni + etichette e filtro colore in «Da Validare». — FATTO (18/10).
2b. Tabella tempi massimi (scheda «Tempi massimi» in Limiti normativi). — FATTO (18/10, migrazione TempiMassimiProva).
3. Eccezioni e «Visto, va bene così».

## Passo 2 — come funziona (18/10/2026, aggiornato 20/10)
- Core/Limiti/MotoreSegnalazioni.cs (regole pure, test in MotoreSegnalazioniTest); Dati/Limiti/ServizioSegnalazioniLimiti.cs (cache 2 minuti); endpoint GET api/validazione/segnalazioni (?aggiorna=true).
- Schede usate: Validata o DaRiverificare, abbinamento attivo per IdParametro (e matrice se indicata), stessa famiglia, in vigore alla data di prelievo (o ricezione). Alimenti: solo schede della categoria confermata per la matrice; matrice non abbinata → grigio; «nessuna categoria» → nessun confronto.
- Colori: viola > rosso > arancione > grigio > verde. Rosso = limite di sicurezza superato o valore di parametro di un indicatore (acque/piscine) superato; arancione = fase, tra m e M, ≥ 80% di un limite di sicurezza puntuale, igiene di processo/riferimento superato, Legionella (solo la soglia più alta superata); grigio = risultato mancante, unità o quantità non confrontabile, matrice senza categoria; viola = controlli tecnici e LOQ sopra il limite.
- «< x» = non rilevato (verde per «assente in»); «assente in»: presenza = valore ≥ 1.
- Unità mancante non segnalata per pH, caratteri organolettici o parametri con schede senza unità.
- Tempi massimi: tabella limiti.TempiMassimiProva (Famiglia, IdParametroArcLab facoltativo, Ore 1–720, Attivo, Nota, chi/quando). Riga del parametro prevale su quella della famiglia; nessuna riga attiva = nessun controllo. Al primo uso la tabella si crea con i valori confermati. Modifica: permesso limiti.valida; endpoint GET/POST api/limiti/tempi. Ricezione senza ora: si conta dalla fine del giorno.
- Ogni rilievo ha Regola + IdParametro + CodiceScheda: servirà al passo 3 (visti ed eccezioni).

## Note tecniche
- Campi ArcLab utili: rigametodo.MaxDecimali / Arrotonda, LabEsterno.Frase, prove.DataInizioProva / DataFineProva / EsclusodaRdp, Lotto.DataRic / DataPrelievo, Campione.RitardoAnalisi.
