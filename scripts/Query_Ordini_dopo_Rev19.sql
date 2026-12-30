-- 30/12/2026 — SOLA LETTURA. Da lanciare in SSMS sul database di produzione di LaboratorioAI.
-- Quali Ordini di accettazione sono arrivati ai clienti da quando la Rev. 19 risulta «Pubblicata».
-- NB: LaboratorioAI e il portale NON mandano email con gli Ordini (né allegati né collegamenti):
--     il cliente li vede e li scarica dal portale. Le email di Palomar non sono in questo database.

DECLARE @dal datetime2, @vigore date;
SELECT TOP 1 @dal = DataPubblicazione, @vigore = DataEntrataVigore
FROM contratti.RevisioniCondizioni
WHERE Attivo = 1 AND Stato = 2 AND NumeroRevisione = 19
ORDER BY DataPubblicazione DESC;
SELECT @dal AS Rev19_pubblicata_il_UTC, @vigore AS Rev19_in_vigore_dal;

-- 1) Riepilogo per cliente: Ordini aperti o scaricati dal portale (solo i clienti, non gli operatori MARE.A)
SELECT s.IdClienteArcLab, s.CodiceSessione AS CodiceCliente,
       COUNT(*) AS Scarichi, COUNT(DISTINCT s.Riferimento) AS OrdiniDiversi,
       MIN(s.DataOraUtc) AS Primo_UTC, MAX(s.DataOraUtc) AS Ultimo_UTC
FROM portale.ScarichiDocumenti s
WHERE s.Tipo = 'Ordine' AND s.Esito = 'Consegnato' AND s.Operatore = 0 AND s.DataOraUtc >= @dal
GROUP BY s.IdClienteArcLab, s.CodiceSessione
ORDER BY Scarichi DESC;

-- 2) Dettaglio degli stessi scarichi (lotto e nome del file)
SELECT s.DataOraUtc, s.IdClienteArcLab, s.CodiceSessione AS CodiceCliente, s.Riferimento, s.NomeFile
FROM portale.ScarichiDocumenti s
WHERE s.Tipo = 'Ordine' AND s.Esito = 'Consegnato' AND s.Operatore = 0 AND s.DataOraUtc >= @dal
ORDER BY s.DataOraUtc;

-- 3) Ordini pubblicati a mano nel portale (modo manuale) da quel giorno: il PDF salvato è fisso
SELECT p.DataPubblicazione, p.CodLotto, p.Versione, p.Cliente, p.DataRicezione, p.NomeFile, p.PubblicatoDa, p.Ritirato
FROM portale.PubblicazioniOrdini p
WHERE p.DataPubblicazione >= @dal
ORDER BY p.DataPubblicazione;

-- 4) Ordini da firmare stampati per i privati da quel giorno (consegnati a mano, non per email)
SELECT o.DataStampa, o.CodLotto, o.Cliente, o.EmailRapporto, o.Consegna, o.Stampe
FROM accettazione.OrdiniPrivati o
WHERE o.DataStampa >= @dal
ORDER BY o.DataStampa;
