# Import notturno AZW/ArcLab in produzione — istruzioni (17/12/2026)

Perché: fino al 17/12/2026 in produzione l'import notturno era **spento** (`Provvigioni:ImportazioneNotturna` assente/false,
il log lo dice a ogni avvio) e in più IIS **spegne l'app quando nessuno la usa** (es. 17/12: spenta alle 03:22, riaccesa alle
07:47 al primo accesso). Servono entrambe le cose qui sotto. Si fanno **dopo** aver pubblicato la versione del 17/12/2026.

**Quando parte e quanto dura.** Alle **03:30** (ora del server), salvo che `Provvigioni:OraImportazione` dica altro: lo script del
passo 1 mostra l'ora impostata. Dura circa **1–2 minuti** (16/12 in produzione: 45 s con la versione vecchia; 17/12 in sviluppo:
67 s con le copie ArcLab nuove). Nel log compaiono «Importazione notturna AZW avviata.» e «… riuscita in N s …».
Il file AZW lo prepara `Copia.bat` sul PC di Mirko: deve girare **prima delle 03:30**, altrimenti si importano i dati del giorno prima.

## 1. Accendere l'import notturno (solo la chiave, senza vedere il resto del file)

Dal PC dell'ufficio, PowerShell:

```powershell
cd C:\Sviluppo\LaboratorioAI
.\scripts\Imposta-ImportazioneNotturna.ps1 -SoloControlla
.\scripts\Imposta-ImportazioneNotturna.ps1
```

- Il primo comando mostra solo il valore attuale e l'ora. Il secondo mette `true`.
- Lo script cambia **solo** `Provvigioni:ImportazioneNotturna` in
  `\\SRVMAREA\marea\LaboratorioAI\Produzione\Web\appsettings.Production.json`, fa prima una copia
  (`appsettings.Production.json.bak-AAAAMMGG-hhmmss`) e se il file non risultasse valido rimette la copia da solo.
- Per spegnerlo: `.\scripts\Imposta-ImportazioneNotturna.ps1 -Spegni`.
- L'app legge la chiave **all'avvio**: dopo serve il passo 2 (riciclo del pool).

## 2. IIS: tenere l'app sempre accesa

Sul server, **Gestione Internet Information Services (IIS)**:

1. A sinistra apri il server → **Siti** → il sito di LaboratorioAI (quello di labai.mare-a.com). A destra **Impostazioni di base…**:
   il campo **Pool di applicazioni** dice il nome del pool. Annotalo e chiudi.
2. A sinistra **Pool di applicazioni** → clic sul pool annotato → a destra **Impostazioni avanzate…**:
   - **Generale → Modalità di avvio**: `AlwaysRunning`.
   - **Modello di processo → Timeout di inattività (minuti)**: `0`.
   - (consigliato) **Riciclo → Intervallo di tempo regolare (minuti)**: `0`, e in **Orari specifici** un'ora tranquilla, es. `05:00`.
     Il riciclo predefinito ogni 29 ore cade a orari diversi e prima o poi interromperebbe l'import delle 03:30.
   - OK.
3. Torna al **sito** → a destra **Impostazioni avanzate…** → **Generale → Precarica abilitata**: `True` → OK.
   Serve perché, dopo un riciclo o una pubblicazione, l'app riparta da sola senza aspettare il primo utente.
4. **Pool di applicazioni** → clic sul pool → a destra **Ricicla…**. L'app riparte e legge la chiave del passo 1.

Se «Precarica abilitata» non c'è, manca la funzione di Windows **Inizializzazione applicazioni** (Server Manager → Aggiungi
ruoli e funzionalità → Server Web (IIS) → Server Web → Sviluppo applicazioni → Inizializzazione applicazioni).

## 3. Controllo

- Subito dopo il riciclo, nel log `\\SRVMAREA\marea\LaboratorioAI\Produzione\Web\log\laboratorioai-AAAAMMGG.log` **non** deve più
  comparire «Importazione notturna AZW non attiva».
- La mattina dopo: nel log «Importazione notturna AZW riuscita in N s», e nella pagina Clienti per servizio «Dati aggiornati: ArcLab
  al …, fatture AZW al …» con la data della notte.
- Nel log di notte non deve comparire «Application is shutting down» prima delle 03:30.
