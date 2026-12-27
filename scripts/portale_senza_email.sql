-- 27/12/2026 (tappa 1 della sicurezza del portale): prima di accendere la verifica dei browser nuovi.
-- SOLA LETTURA. Da lanciare in SSMS sul server di produzione (database LaboratorioAI).
-- Clienti entrati nel portale negli ultimi 6 mesi e quanti non hanno un'email in ArcLab (Clienti.email).
WITH Entrati AS (
    SELECT DISTINCT LTRIM(RTRIM(t.CodiceContabilita)) AS Codice
    FROM portale.TentativiAccesso t
    WHERE t.Riuscito = 1 AND t.DataOra >= DATEADD(month, -6, SYSUTCDATETIME())
      AND t.CodiceContabilita NOT LIKE '365:%' AND t.CodiceContabilita <> 'MAREA'
), Clienti AS (
    SELECT e.Codice, cl.IDCliente,
           CASE WHEN CAST(cl.email AS nvarchar(400)) LIKE '%_@_%._%' THEN 1 ELSE 0 END AS ConEmail,
           CASE WHEN EXISTS (SELECT 1 FROM portale.PasswordClienti p WHERE p.IdClienteArcLab = cl.IDCliente AND p.Annullata = 0) THEN 1 ELSE 0 END AS ConPassword
    FROM Entrati e
    LEFT JOIN LabAnalisiDati.dbo.Clienti cl ON LTRIM(RTRIM(cl.CodContabilita)) = e.Codice AND cl.RagioneSociale IS NOT NULL
)
SELECT COUNT(*) AS clienti_entrati_6_mesi,
       SUM(ConEmail) AS con_email,
       SUM(CASE WHEN ConEmail = 0 THEN 1 ELSE 0 END) AS senza_email,
       SUM(CASE WHEN ConEmail = 0 AND ConPassword = 1 THEN 1 ELSE 0 END) AS senza_email_ma_con_password,
       SUM(CASE WHEN ConEmail = 0 AND ConPassword = 0 THEN 1 ELSE 0 END) AS senza_email_e_senza_password
FROM Clienti;
