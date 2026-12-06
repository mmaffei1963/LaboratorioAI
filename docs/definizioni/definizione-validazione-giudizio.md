> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-validazione-giudizio.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Validazione del campione da LaboratorioAI — giudizio e chiusura analisi (definizione 18/10/2026)

Stato (13/11/2026): ciclo completo provato con esito positivo sul portatile (LabAI sviluppo + copia ArcLab con l'importazione di Michele), compresa la creazione del certificato. LabAI non richiede modifiche. Da riportare in produzione le correzioni di ArcLab elencate sotto (file Modifiche_ArcLab_validazioni_LabAI.txt mandato a Michele).

## Obiettivo
Mirko o Davide Bertozzi validano il campione dalla pagina «Da Validare» di LaboratorioAI: scelgono il giudizio, e ArcLab riceve GiudCamp.IdGiudizio + Campione.AnalisiChiusa = 1 + il certificato (Campione.IdCertificato), come quando il giudizio si mette a mano.
Regola invariante: LaboratorioAI non scrive mai su LabAnalisiDati. Scrive nella propria tabella di scambio; Palomar (Michele) importa in ArcLab.

## Dati ArcLab (verificati il 18/10/2026)
- GiudCamp (IdGiudCamp int, IdCampione int NOT NULL, IdGiudizio int NULL). Regola: un campione, un solo giudizio, mai più di uno (Mirko, 18/10). Negli ultimi anni è già così.
  Situazione attuale: 176.924 righe, 177 senza giudizio, 542 campioni con più righe (storico).
- TipoGiudizi (IdGiudizio, CodGiudizio, Giudizio, Giudizio_conformita bit, Sospeso bit, GiudizioInglese). Sospeso = 1 → giudizio non più in uso, non proposto. 212 = «1 - Senza Giudizio professionale» (testo «.»), Sospeso = 0.
- GiudizioMatrice (IdGiudizioMatrice, IdGiudizio, IdMatrice): giudizi proponibili per matrice.
- Campione.AnalisiChiusa bit NOT NULL. Clienti.GiudizioConf bit NOT NULL.
- Responsabile: prove.IdResponsabile, già inserito da ArcLab (di fatto sempre Mirko, 1006762618). LaboratorioAI traccia chi tra Mirko e Davide ha validato.
- Server di produzione: LaboratorioAI e LabAnalisiDati sullo stesso SQL Server (192.168.23.1).
- I campioni di Legionella (riga metodo 18963) non passano da LaboratorioAI: esclusi da «Da Validare» di proposito (confermato da Mirko il 12/11/2026; in ArcLab c'è «Valida Legionelle»).
- Giudizio messo a mano in Risultati (CodGiudizio_Click, Mirko 28/06/2022): chiude l'analisi se non ci sono prove da completare e, se Campione.IdCertificato è nullo, crea il certificato con AggiungiCertificato(Codicenew).
  Codicenew = CodLotto & "-" & CodCampione & "-" & Right(IdCampione, 2) & "A" & (Year(DataRic) - 2000).
  Tipo certificato = TipoCertificatoPredefinito(idLingua): inglese (idLingua = 1) TempVars!CertificatoTipoInglese (base 9), altrimenti TempVars!CertificatoTipo (base 1).

## Regole (realizzate in Core/Validazione/RegoleGiudizio.cs, 5 test)
- Giudizi proposti = quelli di GiudizioMatrice per la matrice del campione con Sospeso = 0, + sempre il 212.
- Cliente con GiudizioConf = 0: se non si sceglie, 212 in automatico (Automatico = 1).
- Cliente con GiudizioConf = 1: scelta obbligatoria; il 212 resta possibile solo scelto a mano.
- Non si valida se: analisi già chiusa, giudizio già presente in GiudCamp, certificato già emesso, nessuna prova, prove con VerificaValore ≠ 1.
- Campione con colore limiti rosso o viola: conferma in più.
- Permesso «validazione.conferma» (da assegnare a Mirko e Davide in Utenti).
- Collegamento da ArcLab: pulsante nella maschera del campione → https://labai.mare-a.com/Validazione?campione=<IdCampione>.

## Tabella di scambio (database LaboratorioAI, schema scambio)
scambio.GiudiziDaRiportare: IdGiudizioDaRiportare (PK), IdCampione, NumeroCampione, IdGiudizio, CodGiudizio, GiudizioTesto, Automatico, ColoreLimiti, ConfermaColore, ValidatoDa, IdUtenteValidazione, DataValidazione (UTC), Stato (1 Da riportare, 2 Riportato, 3 Annullato, 4 Conflitto), DataRiportato, AnnullatoDa, DataAnnullamento, Nota.
- Indice univoco filtrato su IdCampione WHERE Stato <> 3.
- Palomar legge la tabella con WHERE Stato = 1. L'utente SQL di Palomar deve avere solo SELECT su questa tabella.
- Riportato/Conflitto li imposta LaboratorioAI rileggendo ArcLab (all'apertura del campione e all'elenco).
- Annullamento solo finché è «Da riportare» (nessuna cancellazione fisica).

## Importazione in ArcLab (Access) — versione corretta il 12-13/11/2026
Pulsanti nella maschera Risultati: «Importa validazioni da LaboratorioAI», «Campioni da validare (LaboratorioAI)», «Valida in LaboratorioAI».
- Tabella collegata `scambio_GiudiziDaRiportare` (DSN MareaAI → database LaboratorioAI). Sul portatile, solo per la prova, ricollegata al DSN utente `MareaAI_Test` → `.\SQLEXPRESS` / LaboratorioAI_Test.
- Query `GiudiziEsterni`: `WHERE Stato = 1` (prima Stato = 0: non trovava mai niente).
- Query `GiudiziEsterniDaAggiornare`: GiudiziEsterni INNER JOIN Campione, LEFT JOIN GiudCamp, `WHERE Campione.AnalisiChiusa = 0`.
- Funzione VBA `AggiornaGiudizioCampioni()`:
  - `OpenRecordset(..., dbOpenDynaset, dbSeeChanges)` (errore 3622);
  - INSERT corretto `INSERT INTO GiudCamp (IdCampione, IdGiudizio) VALUES (...)` (c'era `SELECT VALUES`);
  - chiusura dell'analisi solo se la scrittura del giudizio riesce; prove incomplete = VerificaValore 0 o NULL;
  - dopo la chiusura chiama la nuova `CreaCertificatoCampione(IdCampione)` (13/11/2026): crea il certificato se manca, stesso codice di Codicenew e stesso tipo, senza maschera aperta.
  - Logica: nessuna riga GiudCamp → inserisce; una riga uguale → chiude; una riga 212 o vuota → aggiorna e chiude; giudizio diverso o più righe → non fa nulla.
- `EseguiSQL` ha già dbSeeChanges di default.
- Difetto segnalato in AggiungiCertificato della maschera: DMax con condizione `"'" + CodiceCertificato + "'"` (restituisce l'ultimo certificato in assoluto); andrebbe `"NCertificato='" & CodiceCertificato & "'"`.

## Prove (portatile)
- 12/11/2026: 10320/01 (IdCampione 360192, giudizio 212) e 10321/04 (360196, giudizio 247) → giudizio e chiusura importati, LabAI Stato = 2. Certificato non creato (difetto poi corretto): rimediato ricliccando il giudizio in Risultati.
- 13/11/2026: nuova prova con CreaCertificatoCampione → campione tra i certificati da stampare. Esito positivo.

## Aperti
- Michele: riportare in produzione le due query e le due funzioni.
- Sicurezza: i collegamenti ArcLab usano l'utente `sa` con password salvata nel file (DSN Marea/MareaAI). Serve un utente SQL dedicato con solo SELECT su LaboratorioAI.scambio.GiudiziDaRiportare (IT/Gen); valutare il cambio della password di `sa`.
- Michele: i 542 campioni storici con più giudizi e l'indice univoco.
- Produzione LabAI: verificare che la pagina di validazione e la migrazione GiudiziDaRiportare siano pubblicate e che Mirko e Davide abbiano «validazione.conferma».
