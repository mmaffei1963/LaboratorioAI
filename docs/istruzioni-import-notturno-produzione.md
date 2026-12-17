# Import notturno AZW/ArcLab in produzione — istruzioni (17/12/2026, aggiornate in giornata)

Perché: fino al 17/12/2026 in produzione l'import notturno era **spento** (`Provvigioni:ImportazioneNotturna` assente/false) e
IIS **spegne l'app quando nessuno la usa** (17/12: spenta alle 03:22, riaccesa alle 07:47 al primo accesso). Decisione di Mirko
(17/12): **niente modifiche a IIS**, l'affidabilità la dà il codice:

- **Ora 03:05** (predefinita dal 17/12/2026): l'agente ACCREDIA sveglia l'app alle 03:00 e IIS la spegne circa 20 minuti dopo.
- **Attesa del file AZW**: `Copia.bat` sul PC di Mirko (operazione pianificata «AZW - Aggiornamento DB Access + Power BI _ 1»)
  parte alle **03:00** e finisce di solito tra le 03:02 e le 03:05 (dicembre 2026; l'11/12 alle 03:05:21). L'import aspetta che il
  file sia fermo da 1 minuto, al massimo 8 minuti, poi parte.
- **Recupero all'avvio**: quando l'app parte (con IIS, alla prima richiesta della mattina) e dopo le 03:05 di oggi non c'è nessuna
  importazione riuscita, la lancia da sola in background, una volta. Copre le notti in cui l'app non era sveglia, l'import è fallito
  o il PC di Mirko era spento.
- Dura circa **1–2 minuti** (17/12 in sviluppo: 67–72 s).

## Accendere l'import notturno e mettere l'ora

Dal PC dell'ufficio, PowerShell, **prima** di pubblicare (la pubblicazione riavvia l'app, che così legge le chiavi nuove):

```powershell
cd C:\Sviluppo\LaboratorioAI
.\scripts\Imposta-ImportazioneNotturna.ps1 -SoloControlla
.\scripts\Imposta-ImportazioneNotturna.ps1 -Ora 03:05
```

- Il primo comando mostra solo i due valori. Il secondo mette `ImportazioneNotturna = true` e `OraImportazione = "03:05"`.
- Lo script cambia **solo** quelle due chiavi in `\\SRVMAREA\marea\LaboratorioAI\Produzione\Web\appsettings.Production.json`, fa prima
  una copia (`….bak-AAAAMMGG-hhmmss`) e se il file non risultasse valido rimette la copia da solo. Il resto del file non si vede.
- Per spegnerlo: `.\scripts\Imposta-ImportazioneNotturna.ps1 -Spegni`.
- Se lo lanci dopo aver pubblicato, l'app lo legge al prossimo riavvio (prossima pubblicazione o riciclo del pool).

## Cosa si vede nel log

`\\SRVMAREA\marea\LaboratorioAI\Produzione\Web\log\laboratorioai-AAAAMMGG.log`:

- all'avvio: «Importazione notturna AZW attiva alle 03:05; prossima: …» (non più «non attiva»);
- 30 secondi dopo l'avvio: «Recupero all'avvio non necessario: …» oppure «Recupero all'avvio: l'import notturno di oggi … non risulta
  fatto … Lo lancio in background.»;
- di notte: eventualmente «Il file AZW è stato modificato alle …: aspetto che sia fermo (Copia.bat)», poi
  «Importazione AZW avviata in background (import notturno)» e «Importazione AZW finita in N s (import notturno): Dati aggiornati …».

## IIS (facoltativo, non deciso)

Se un giorno si vorrà l'app sempre accesa: pool con «Modalità di avvio» = AlwaysRunning, «Timeout di inattività» = 0, riciclo a orario
fisso (es. 05:00) e «Precarica abilitata» = True sul sito. Con il recupero all'avvio non è necessario.
