> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-limiti-fase1.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Limiti normativi e segnalazioni in Da Validare — definizione tecnica fase 1 (17/10/2026, approvata)

Riferimenti: claude/limiti-normativi-validazione.md (decisioni), Procedura_limiti_normativi_Rev0.docx.
Perimetro fase 1: Legionella (acqua sanitaria), acque destinate al consumo umano (rete, pozzo, ghiaccio, processo), molluschi bivalvi/gasteropodi vivi = 42% delle prove 2023-2026.
Invariante: ArcLab solo lettura. Tutto il nuovo sta in LaboratorioAI (schema `limiti`), con migrazione EF Core.

## 1. Dati (nuove tabelle, schema `limiti`)
| Tabella | A cosa serve | Campi principali |
|---|---|---|
| FontiNormative | una riga per fonte ufficiale | Famiglia, Titolo, Ente, Url, TipoFonte (EUR-Lex, Normattiva, Ministero, BUR), Attiva, DataUltimaVerifica, StatoSorveglianza |
| VersioniFonti | ogni versione letta di una fonte | IdFonteNormativa, DataAggiornamentoDichiarata («consolidato al», «vigente al»), DataConsultazione, ImprontaSha256, TestoEstratto, FileArchivio |
| LimitiNormativi | la «scheda limite», una riga per versione | CodiceScheda + Versione, IdVersioneFonte, Famiglia, Parametro e Matrice/categoria come nella norma, Operatore (≤, <, assente in…, intervallo), Valore, ValoreMax, Unità, n/c/m/M, TipoLimite (Sicurezza, IgieneProcesso, Indicatore, LineaGuida, Riferimento), RegolaValutazione (puntuale / piano n-c), Condizioni, Riferimento (art./all./punto), Citazione testuale, TestoSegnalazione, ValidoDal/ValidoAl, Stato (Proposta, Validata, DaRiverificare, Respinta, Superata), PropostaDa/Il, ValidataDa/Il, NoteValidazione |
| AbbinamentiLimiti | collega la scheda ai dati ArcLab | CodiceScheda, IdParametro ArcLab, IdMatrice e/o IdControllo ArcLab (facoltativi), conversione di unità, Validato da/il |
| EccezioniSegnalazioni | segnalazioni da non ripetere in un ambito | CodiceRilievo, ambito (IdParametro, IdMetodo, IdControllo, IdCliente), Motivo, Autore, Data, Attiva |
| RilieviVisti | «Visto, va bene così» sul singolo campione | IdCampione, CodiceRilievo, Utente, Data, Nota |
Nessuna cancellazione fisica; ogni azione anche nel registro attività (audit).

## 2. Permessi
- `limiti.consulta`: vedere schede e fonti (laboratorio, qualità).
- `limiti.valida`: proporre, estrarre con AI, validare, correggere, respingere, gestire eccezioni (Mirko, Bertozzi, Qualità, Giulia Simoncelli). Non valida chi ha creato/modificato la scheda.

## 3. Pagine (menu Laboratorio → «Limiti normativi»)
1. **Schede limite**: elenco per famiglia e stato; dettaglio con citazione, link e copia della fonte, differenze rispetto alla versione precedente e rispetto al vecchio limite ArcLab (solo informativo); pulsanti Valida / Correggi / Respingi.
2. **Fonti**: elenco fonti con data ultima verifica e stato; «Verifica ora»; «Estrai con AI» → crea schede «Proposta».
3. **Eccezioni**: elenco, creazione e disattivazione con motivo.
4. Home: contatore «limiti da validare / da riverificare» per i validatori; avviso se una rivalidazione supera i 7 giorni lavorativi.

## 4. Estrazione con AI
Il server scarica il testo ufficiale (EUR-Lex HTML consolidato, Normattiva testo vigente, PDF del Ministero), salva VersioneFonte (testo + impronta), lo passa al modello con risposta strutturata (JSON con i campi della scheda + citazione) e crea schede «Proposta» con abbinamenti suggeriti ai parametri ArcLab (nomi, perimetro, vecchia tabella ArcLab `Limiti` come indizio). Ogni scheda deve avere la citazione presente nel testo salvato (controllo automatico: citazione non trovata → scheda scartata).

## 5. Motore delle segnalazioni (Core, funzioni pure, con test)
Input: campione, prove (ArcLab), schede validate abbinate, eccezioni, «visti». Output: rilievi {Categoria, Codice, Testo breve, IdProva}.
- Scelta del limite: abbinamento per parametro (+ matrice/controllo se indicati), vigente alla data di prelievo (o ricezione); stato Validata (o DaRiverificare con avviso). Prove con EsclusodaRdp escluse.
- Confronto: valore puntuale (decisione 16/10) salvo RegolaValutazione diversa; «< x» = sotto x; se x (LOQ) > limite → viola «LOQ superiore al limite»; «> x» = sopra x.
- Presenza/assenza: `prove.ValoreCalcolato` 0 = assente, 1 = presente; quantità di campione nell'unità di misura (es. «in 25 g»). Scheda «assente in X g»: 1 = superamento se la quantità coincide; quantità diversa → grigio «quantità non confrontabile».
- Unità diversa da quella della scheda senza conversione → grigio «unità non confrontabile», nessun confronto.
- Colori: Sicurezza oltre limite → rosso; altri tipi oltre limite o valore ≥ 80% di un limite di legge → arancione; Legionella → arancione con il livello (100 / 1.000 / 10.000 UFC/L) e il testo della scheda. Superfici/aria: mai rosso.
- Eccezioni e «visti» tolgono il rilievo (restano consultabili).

## 6. Controlli tecnici (viola) della fase 1
Candidati: unità di misura mancante; risultato mancante (grigio); metodo senza regole di arrotondamento (Cifre_significative / Decimali_Max nulli); decimali oltre Decimali_Max; E. coli > coliformi totali (acque); parametro ripetuto sullo stesso campione; prova in subappalto senza frase del laboratorio; data di prelievo successiva alla ricezione; inizio prova oltre i tempi massimi dalla ricezione (DataInizioProva).
Campi `prove` utili: DataInizioProva/DataFineProva, U e Incertezzav, EsclusodaRdp, LimFidInf/LimFidSup (MPN), IdUnitaProva, NotaProva, IdLabEsterno.

## 7. Elenco «Da Validare»
Calcolo delle etichette lato server per tutto l'elenco (solo regole + SQL, niente AI: veloce, nessun limite dei 100 s). Ogni riga: etichette (viola, rosso, arancione, grigio, verde) + fino a 3 frasi; filtro per colore; ordinamento viola → rosso → arancione → grigio → verde. Il giudizio AI attuale resta in colonna a parte; il riordino dell'AI (rilievi classificati) è la fase 3.

## 8. Sorveglianza
Servizio settimanale: per ogni fonte scarica e confronta data di aggiornamento/impronta; se cambia → nuova VersioneFonte, schede della famiglia «DaRiverificare», e-mail ai validatori, proposte AI delle differenze. Scadenza 7 giorni lavorativi. (Aggiornamento 18/10: realizzata con l'agente fonti sul PC dell'ufficio, vedi in fondo.)

## 9. Ordine di realizzazione
1a tabelle + pagine schede/fonti + estrazione AI (Legionella, acque, molluschi) → 1b motore + etichette in Da Validare + controlli viola → 1c sorveglianza automatica.

## Risposte alle domande (17/10/2026)
1. ArcLab ha le tabelle `Limiti` e `LimitiAnaliti` (IdParametro, IdRifNorme, ComeLimite, LimiteAcc, LimiteInferiore/Superiore, ValoreGuida, IdUnita, n, c, NoteLimite) ma **non sono più aggiornate**: non sono fonte, solo indizio per gli abbinamenti e confronto informativo in validazione.
2. Presenza/assenza in `prove.ValoreCalcolato` (0/1), quantità nell'unità di misura.
3. Menu: non esiste un gruppo «Laboratorio»: la voce è in «Ciclo analitico», subito dopo «Da Validare».

## Stato realizzazione fase 1a (17/10/2026, consegnata in sviluppo)
- Fatto: tabelle FontiNormative, VersioniFonti, LimitiNormativi, AbbinamentiLimiti (EccezioniSegnalazioni e RilieviVisti rimandate alla 1b, dove servono); pagina /LimitiNormativi con schede «Schede limite» e «Fonti»; estrazione AI in background (ServizioEstrazioneLimiti, max 10 min per giro, 16k token in uscita, testi oltre 500.000 caratteri rifiutati); controllo automatico della citazione; Valida/Correggi/Respingi con versioni; contatore Home per chi ha limiti.valida; guida; test LimitiNormativiTest.
- Scelte di realizzazione: gli abbinamenti AI sono per solo IdParametro (la famiglia della scheda, ricavata dalla matrice ArcLab come nell'analisi del perimetro, delimita le matrici); il confronto informativo con le vecchie tabelle `Limiti` ArcLab è rimandato alla 1b; ClientAnthropic applica il tempo massimo per chiamata.

## Stato al 18/10/2026: fase 1a in produzione
- Pubblicata in produzione il 18/10 (migrazione 20261017165207_LimitiNormativi applicata all'avvio).
- Fonti e canali (EUR-Lex, Normattiva web e Ministero bloccano il server; anche dal PC dell'ufficio il Ministero e EUR-Lex web bloccano i programmi):
  - EUR-Lex → Cellar (publications.europa.eu: SPARQL per l'ultimo consolidato + XHTML italiano): Reg. 2073/2005, 2019/627, 853/2004, 2023/915, Direttiva 2020/2184.
  - Normattiva → API Open Data (api.normattiva.it, atto/dettaglio-atto-urn, un articolo o allegato per chiamata): D.Lgs. 18/2023. L'Allegato I (valori di parametro) è un'immagine: non si estrae con l'AI; i valori acque si prendono dalla Direttiva 2020/2184 e si verificano sul PDF della Gazzetta. Il D.Lgs. serve solo a sorvegliare le modifiche.
  - Linee guida Legionella 2015: caricamento a mano; copia ufficiale su EpiCentro ISS: https://www.epicentro.iss.it/legionellosi/pdf/C_17_pubblicazioni_2362_allegato.pdf
- strumenti/AgenteFonti (console .NET senza pacchetti, stesso schema dell'agente ACCREDIA): api/fonti-agente/fonti e .../{id}/testo, segreto LimitiNormativi:AgenteSegreto o in mancanza AccreditamentiEsterni:AgenteSegreto; in sviluppo basta localhost. Attività pianificata «LaboratorioAI - Agente fonti» ogni lunedì 7:30 (StartWhenAvailable), installata con Installa-AttivitaPianificata.ps1; log in strumenti/AgenteFonti/pubblicato/agente.log. Collaudata verso produzione il 18/10 (6 fonti).
- Fonte cambiata → le schede validate di quella fonte passano a «Da riverificare» (anticipo della 1c; e-mail ai validatori ancora da fare).
- Estrazione AI: fino a 4 giri se la risposta supera 16k token; citazioni controllate su testo normalizzato, forma compatta e a tratti (righe di tabella con « | »); citazioni corte valide se ≥10 caratteri utili con cifra e nome, oppure ≥7 con l'unità dopo il valore; escluse le tabelle di prestazione dei metodi; doppioni saltati nella stessa fonte, nota se lo stesso valore è in un'altra fonte; parametri ArcLab in memoria 6 ore; se ArcLab non risponde si prosegue senza abbinamenti.
- Testo HTML: righe di tabella su una riga con « | », tolti i segni del consolidato EUR-Lex (►M9, ◄) e i richiami «( 7 )»; pagine anti-bot riconosciute e rifiutate.
- Pagina Schede: ordinamento per parametro con segno ×N sui possibili doppioni, colonna Fonte, selezione multipla e «Respingi le selezionate».
- Prossimi passi: in produzione Estrai con AI su Legionella, Direttiva, 2073, 2019/627, 853, 2023/915 (non sul D.Lgs.), pulizia doppioni e validazione; poi fase 1b (motore + etichette in Da Validare + controlli viola + eccezioni/visti).
