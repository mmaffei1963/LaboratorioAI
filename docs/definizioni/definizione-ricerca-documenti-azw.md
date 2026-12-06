> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-ricerca-documenti-azw.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Ricerca documenti AZW per descrizione — estensione (definizione 11/11/2026)

Evoluzione della pagina «Ricerca fatture per descrizione» (Amministrazione, /RicercaFatture, 10/11/2026).
Fonte: AZW (Access), sola lettura, tramite l'importazione AZW esistente.

## Decisioni di Mirko
- Tipo: Ricavi (fatture FE e note di credito CE, testo riga per riga da TABFST01/TABFST02) · Costi (registrazioni
  contabili delle fatture fornitori: in AZW non hanno righe descrittive) · Tutti.
- Testo facoltativo: si può cercare anche senza descrizione. Ricavi → testo della fattura; costi → descrizione della
  registrazione (DESCRIGA) e nome del fornitore.
- Filtri facoltativi e combinabili: periodo; area (centro di costo, stesse aree del Consuntivo per area, scelta multipla);
  cliente/fornitore (con suggerimenti dall'anagrafica AZW); **chi ha fatto il lavoro** = COMMESSA AZW della riga
  (nome dalla tabella COMMESSE); **chi gestisce il cliente** = ZONA AZW del cliente (nome da Amministrazione →
  Responsabili clienti).
- Riquadri riassuntivi sui dati filtrati (tutti, non solo quelli a video): ricavi netti (fatture − note, n. documenti),
  costi, differenza (solo con «Tutti»), clienti/fornitori distinti; riga di totali per area.
- A video al massimo 5.000 righe; riquadri ed Excel sempre completi (Excel con foglio dei totali).
- Permessi invariati: `ricercafatture.consulta` (Mirko, soci, Migani, Volponi), che vedono anche i costi.

## Zona del cliente nel tempo
AZW conserva solo la zona attuale (ANACF.ZONA). Mirko: «periodicamente sarebbe bene aggiornarla».
Proposta: a ogni importazione AZW LaboratorioAI registra le variazioni di zona per cliente (storico con data dal/al);
ogni documento prende la zona valida alla sua data. Per i documenti precedenti alla prima rilevazione si usa la prima
zona conosciuta (dato non disponibile prima). Da confermare con Mirko.

## Note tecniche
- Commessa sulle righe di vendita: TABFST02.COMMESSA; se vuota, la commessa della contabilità analitica dello stesso
  documento (AzwRigheFattura) se unica; altrimenti «senza commessa».
- Fornitore dei costi: nuovo campo sulle registrazioni analitiche (TESTANA.CLFR/CODCF via ANNREG+NUMREG, nome da ANACF).
  Lettura in try/catch: se il collegamento non riesce, l'importazione prosegue con fornitore vuoto. Serve una migrazione.
- Costi = registrazioni con voce di tipo costo (ClassificazioneVoce.Ricavo = false), importo mostrato in positivo.
