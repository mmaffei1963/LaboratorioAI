**RISPONDI SEMPRE IN ITALIANO, con linguaggio semplice e breve, dando del tu a Mirko. Anche nei riepiloghi finali e dopo un riassunto della conversazione: nessuna eccezione.**

# CLAUDE.md — Laboratorio AI (LabAI)

Istruzioni per Claude Code in questo repository. Leggile a ogni sessione; per il quadro completo leggi anche
`HANDOFF_LaboratorioAI.md` (architettura, modello dati, ambienti, percorsi) e, per lo storico delle consegne, `CHANGELOG.md`.

## Chi è l'utente e come rispondere
- Mirko Maffei, Responsabile di Laboratorio di MARE.A srl (laboratorio accreditato ACCREDIA n° 00729, ISO/IEC 17025:2018,
  Cattolica RN). **Non è uno sviluppatore**: rispondi **sempre in italiano**, semplice e breve, spiega le scelte tecniche.
- Quando gli dai comandi: **PowerShell** (non cmd), pronti da copiare, sempre preceduti da `cd C:\Sviluppo\LaboratorioAI`.
- **«Prima definiamo bene, poi realizzi»**: per una funzione nuova proponi, fai le domande che servono, aspetta l'ok, poi sviluppa.
  Non cambiare l'architettura senza averne parlato.
- Manutenibilità prima di tutto: strumenti e linguaggi comuni tra sviluppatori .NET, niente soluzioni esotiche, niente npm/bundler.

## Regole che non si violano mai
1. **Mai scrivere su ArcLab** (database `LabAnalisiDati`) né su AZW: **sola lettura**, nessuna eccezione. In produzione
   l'account di servizio ha solo `db_datareader`. Le query ArcLab sono solo `SELECT` (Dapper, `IFabbricaConnessioniArcLab`).
   **Mai agganciarsi a un'istanza di Access già aperta né al front-end ArcLab: per le prove crea sempre un file .accdb nuovo
   nello scratchpad, con tabelle copiate e non collegate.**
2. **Nessuna cancellazione fisica**: si disattiva (`Attivo`/`Attiva = false`), si annulla (stato «Annullata»), si marca.
3. **Schema del database solo con migrazioni EF Core**. Dall'08/12/2026 **le crei e le applichi tu, solo sul database di
   sviluppo `LaboratorioAI_Test`**, dopo aver detto a Mirko cosa cambia nelle tabelle (tabelle, colonne, indici).
   **Mai comandi verso il database di produzione** (niente `--connection` verso altri database, niente ambiente Production).
   Mai SQL a mano per cambiare lo schema. In produzione la migrazione si applica da sola alla pubblicazione, che decide Mirko.
4. **Segreti** (chiave Anthropic, password SMTP Brevo, `AgenteSegreto`, credenziali `svc_labai`, `sa`, password del portale):
   mai nel codice, nel repository, nei log o in chat. Non leggere né riportare `appsettings.Production.json`. Se Mirko sta per
   incollare una password, fermalo. In sviluppo i segreti stanno negli user-secrets.
5. Non scrivere in memoria o nei documenti i compensi dei soci o altri dati economici personali.
6. **Le prove non devono mai mandare email vere.** Fuori dalla produzione ogni email passa da `ServizioEmailSviluppo`:
   va solo all'indirizzo `EmailSviluppo:DeviaTutteA` di `appsettings.Development.json` (Web e Portale), con i destinatari
   veri in cima al testo; se l'impostazione manca, l'email non parte e resta nel log. Tracciato fa lo stesso con
   `InvioEmailSviluppo` e `Posta:DeviaTutteA`. La produzione si riconosce da `ASPNETCORE_ENVIRONMENT=Production` nel
   `web.config` dei tre siti. Non aggirarlo.

## Convenzioni di codice
- Tabelle **in italiano al plurale**, chiavi **`Id<Entità>` INT IDENTITY**, date **UTC** nel database (`DateTime.UtcNow`);
  le date «giorno» (es. data di riesame) come `date`.
- Ogni modulo nuovo ha il suo schema SQL quando ha senso (es. `qualita`, `soci`, `presenze`); configurazioni EF in
  `src/LaboratorioAI.Dati/LaboratorioAI/Configurazioni/`, `DbSet` in `ContestoLaboratorioAI.cs`.
- **Motori di calcolo puri in Core** (`src/LaboratorioAI.Core/...`, senza accesso ai dati), test in `tests/LaboratorioAI.Core.Tests`.
  Accesso ai dati in `LaboratorioAI.Dati` (EF per il db proprio, Dapper per ArcLab). Controller e viste in `LaboratorioAI.Web`.
- **Permessi**: ogni permesso nuovo va aggiunto **sia** in `Permessi.Tutti` (`Core/Costanti/Permessi.cs`) **sia** in
  `DatiIniziali.Catalogo()`. Controller con `[RichiedePermesso(...)]`.
- **Audit**: le operazioni che modificano dati chiamano `IServizioAudit.RegistraAsync(AreaFunzionale.X, "modulo.azione", ...)`.
- **Menu**: `src/LaboratorioAI.Web/Navigazione/MenuApplicazione.cs`; guide in `Navigazione/Guide.cs` + `Views/Guide/_*.cshtml`.
- **DI**: i servizi nuovi si registrano in `src/LaboratorioAI.Web/Program.cs` vicino a quelli simili.
- Commenti nel codice in italiano, con la data della modifica e il riferimento alla definizione quando c'è.
- Testi delle pagine chiari e brevi: li usano colleghi poco informatizzati.

### Trappole note
- **Razor**: una `@` nel testo va scritta `@@` (anche in `@@media`, `@@page`). `parola@(` viene preso per un indirizzo e-mail:
  scrivi `@(espressione)` o `@($"testo {x}")`. Dentro un `<svg>` il tag `<text>` è riservato a Razor: usa `Html.Raw`.
  Evita `@if` attaccato subito dopo un'espressione (`@x.Nome@if`): vai a capo.
- **ArcLab**: molti campi sono `ntext`/testo: convertili (`CONVERT(nvarchar(300), ...)`); numeri salvati come testo con la virgola
  si leggono con `TRY_CONVERT(float, REPLACE(LTRIM(RTRIM(CONVERT(nvarchar(50), x))), ',', '.'))`.
  Operatore di una prova = `prove.OperatoreFine → mansione → Organico`.
- **EF Core 8**: evitare `array.Contains` in query (usa `List<>.Contains`); transazioni con `CreateExecutionStrategy()`.
- **ClosedXML**: non assegnare `null` a `cell.Value` (usa `?? ""`).
- **JSON**: le tuple non si serializzano: proietta su oggetti anonimi.

## Comandi
```powershell
cd C:\Sviluppo\LaboratorioAI
dotnet build                                   # compila tutta la soluzione
dotnet test tests\LaboratorioAI.Core.Tests     # test dei motori
.\Avvia_LaboratorioAI.bat                      # app per i colleghi su http://localhost:5080 (db LaboratorioAI_Test)
.\Avvia_Portale.bat                            # portale clienti su http://localhost:5081
```
Migrazione, solo su `LaboratorioAI_Test`: la lanci tu con LaboratorioAI chiuso e l'ambiente Development, che in
`appsettings.Development.json` punta a `LaboratorioAI_Test`. `--context` è obbligatorio, perché nella soluzione ci sono
più DbContext. Dopo, controlla il file generato e che la modifica sia arrivata in `LaboratorioAI_Test`.
```powershell
cd C:\Sviluppo\LaboratorioAI
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef migrations add <Nome> --context ContestoLaboratorioAI --project src\LaboratorioAI.Dati --startup-project src\LaboratorioAI.Web
dotnet ef database update --context ContestoLaboratorioAI --project src\LaboratorioAI.Dati --startup-project src\LaboratorioAI.Web
```
In produzione la migrazione si applica da sola all'avvio (`MigrateAsync`).

## Git, fine lavoro e produzione
- Il repository GitHub è la fonte di verità; Mirko lavora da due postazioni (`LAVORARE_DA_DUE_POSTAZIONI.md`).
  `INIZIO-LAVORO.bat` fa il pull, `FINE-LAVORO.bat` fa commit e push.
- **Non fare commit, push, pull o pubblicazioni di tua iniziativa**: proponili, li lancia Mirko (o li fai solo se te lo chiede).
  Prima di un commit controlla che non ci siano file con segreti (`appsettings.*.json` locali, `*.user`, `secrets.json`).
- Ogni modifica consegnata ha una voce in **`CHANGELOG.md`** (data, cosa cambia per gli utenti, file toccati, eventuale migrazione).
- **Produzione**: `Pubblica-Produzione.bat` (Web) e `Pubblica-Portale.bat`, solo dal PC dell'ufficio e solo quando Mirko lo decide.
  Lo script fa backup e ripristino automatico; dettagli in `HANDOFF_LaboratorioAI.md` §10.

## Struttura
```
src/LaboratorioAI.Core/        entità, modelli, motori di calcolo puri, costanti, interfacce
src/LaboratorioAI.Dati/        EF Core (ContestoLaboratorioAI, Migrations), repository Dapper ArcLab, importatore AZW, servizi
src/LaboratorioAI.Web/         app per i colleghi (controller, viste Razor, Navigazione, Servizi)
src/LaboratorioAI.Portale/     portale clienti
src/LaboratorioAI.IA/          client Anthropic (IClientAnthropic)
src/LaboratorioAI.Documenti/   generatori Word/PDF/Excel
src/LaboratorioAI.Tracciabilita.*  applicazione «Tracciato» (tracciabilità a canone), separata
tests/                         test xUnit
strumenti/AgenteAccredia/      agente ACCREDIA (fuori dalla soluzione)
docs/                          progetti e analisi storiche; docs/definizioni/ = definizioni approvate delle funzioni
```

## Dove stanno le definizioni delle funzioni
Le definizioni approvate da Mirko sono copiate in **`docs\definizioni\`** (copie del 06/12/2026; l'originale resta nel
**Project «Laboratorio_IA» su claude.ai**). **Leggi prima `docs\definizioni\LEGGIMI.md`**: ha l'elenco dei file per
argomento (Qualità, Presenze, compensi soci, consuntivi, limiti normativi, validazione, portale, condizioni e firme,
procedura di pubblicazione…) e le regole:
- la definizione dice *perché* una funzione è fatta così; se il codice o `CHANGELOG.md` dicono altro, vale lo stato reale;
- una funzione nuova si definisce prima nel Project, poi la definizione si copia in `docs\definizioni\` e si realizza;
- importi personali (compensi, pagamenti a persone) non vanno in quei file.

Se ti serve una definizione che non trovi lì, in `docs/` o nell'handoff, chiedila a Mirko invece di indovinare.

## Stato recente (dicembre 2026)
Sezione **Qualità** (menu «Qualità»): strumenti e scadenze, proficiency test (PT), prove in doppio (ripetibilità micro, chimici,
MPN, χ² diluizioni), **matrice dei rischi per metodo** (Mod. Q03_A: import dall'Excel, riesame bozza → approvata, ricalcolo da
ArcLab/PT/doppi, valutazione complessiva con AI). Altri moduli: Direzione e compensi soci, provvigioni, consulenza, presenze,
Tracciato. Per i dettagli e i punti aperti vedi `CHANGELOG.md` (le voci più recenti sono in fondo).
