> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/procedura-deploy-produzione.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Procedura di pubblicazione in produzione (Web)

Questa è la procedura effettivamente seguita da Mirko per pubblicare LaboratorioAI.Web in produzione. Aggiornata il 2026-09-28 dopo aver automatizzato i passi manuali con uno script.

## Percorsi
- Pubblicazione locale (staging): `C:\Sviluppo\Publish\Web`
- Produzione: `\\SRVMAREA\marea\LaboratorioAI\Produzione\Web`
- Backup: `\\SRVMAREA\marea\LaboratorioAI\Produzione\Backup` (cartelle `BUP gg-mm-aa`)
- Portale clienti: https://portale.mare-a.com/
- App interna (Web): https://labai.mare-a.com/

## Come pubblicare (procedura attuale, con script)

**Un solo doppio click**: `C:\Sviluppo\LaboratorioAI\Pubblica-Produzione.bat`

Fa tutto in sequenza:
1. `dotnet publish src\LaboratorioAI.Web -c Release -o C:\Sviluppo\Publish\Web`
2. `Pubblica-Produzione.ps1` (vedi sotto)
3. Si ferma a fine esecuzione con "premi un tasto" per poter leggere l'esito.

Se il passo 1 fallisce (errore di compilazione), si ferma subito e **non tocca la produzione**.

### `Pubblica-Produzione.ps1` (in `C:\Sviluppo\LaboratorioAI\`)

Parametri principali: `-Staging`, `-Produzione`, `-CartellaBackup`, `-UrlVerifica`, `-TentativiVerifica`, `-IntervalloVerificaSecondi`. Supporta `-WhatIf` per simulare senza modificare nulla.

Passi automatizzati:
1. Verifica che la cartella di staging esista e non sia vuota.
2. Rinomina `_app_offline.htm` → `app_offline.htm` (ferma l'app IIS).
3. Backup datato dell'intera cartella di produzione (`BUP gg-mm-aa`; se esiste già per oggi, aggiunge un progressivo).
4. Copia i file da staging a produzione, **esclusi i `.json`** (config locale/produzione, mai sovrascritta).
5. Rinomina `app_offline.htm` → `_app_offline.htm` (riavvia l'app).
6. **Verifica automatica**: interroga `-UrlVerifica` (default `https://labai.mare-a.com/`) fino a 12 volte ogni 10 secondi (~2 minuti). Se il sito non risponde entro il tempo massimo, **ripristina automaticamente** tutta la produzione dal backup appena creato, rimette l'app online, e segnala l'errore — non si resta mai con l'app rotta in produzione.

**Per il Portale**, passare esplicitamente `-Staging "C:\Sviluppo\Publish\Portale" -Produzione "\\SRVMAREA\marea\LaboratorioAI\Produzione\Portale" -UrlVerifica "https://portale.mare-a.com/"` (altrimenti lo script pubblica/verifica il Web per errore).

## Note operative
- In caso di errori in produzione via browser: aprire Ispeziona (F12) → schede **Network** e **Console** per diagnosticare (403/404/522/errori JS).
- **522 di Cloudflare dopo un deploy**: osservato il 2026-09-28, intermittente (non fisso), risoltosi da solo in pochi minuti. Ipotesi più probabile: il backup dell'intera cartella di produzione (passo 3) genera un picco di I/O su `SRVMAREA` che può saturare temporaneamente risorse condivise con IIS, se le due cose girano sulla stessa macchina — da verificare quando c'è modo di controllare Task Manager/IIS Manager sul server durante un deploy. Non è (finora) un problema del codice pubblicato.
- **Chi ha accesso RDP al server che ospita IIS non è ancora chiaro** (non identificato nella sessione del 2026-09-28) — da scoprire e annotare qui, utile per le prossime emergenze.
- Esiste un utente `svc_labai` con permessi di scrittura sul database LaboratorioAI (per le migrazioni EF) — credenziali non riportate qui, restano nel documento originale dell'utente (`Aggiornamenti_LABAI.docx`, caricato nel progetto).
- Esiste un accesso "SUPERUSER" al portale clienti (https://portale.mare-a.com) — credenziali non riportate qui per le stesse ragioni.
- Attenzione: `HANDOFF_LaboratorioAI.md` afferma che Laboratorio AI (Web) "non viene pubblicato su internet: accesso solo da LAN o VPN", ma in pratica `labai.mare-a.com` risulta oggi dietro Cloudflare (proxy attivo, si vedono pagine di errore Cloudflare) — la documentazione architetturale potrebbe essere disallineata dalla configurazione di rete reale. Da chiarire con chi gestisce la rete/Cloudflare.

## Riferimento incrociato
Il runbook formale `DEPLOY_LaboratorioAI.md` (sul PC di Mirko, non in questo progetto) descrive la messa in produzione iniziale (creazione DB, IIS, Entra ID, ecc.). Questa procedura qui sopra è invece quella usata per le **ripubblicazioni correnti** di codice già in produzione.
