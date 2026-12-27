# Passaggio da .NET 8 a .NET 10 (tappa 2)

*Lara Ergascov (con Laura Bonci), 27/12/2026. Preparato e provato su LaboratorioAI_Test; in produzione arriva con le pubblicazioni, che decide Mirko.*

## Perché
- .NET 8 non riceve più aggiornamenti di sicurezza dal 10/11/2026.
- .NET 10 è LTS: supportato fino a novembre 2028. (.NET 11, uscito a novembre 2026, ha un supporto più breve.)

## Cosa è cambiato nel codice
- **Tutti i 15 progetti** passano a `net10.0`: Web, Portale, Tracciato (Web, Dati, Core, Importazione), le librerie comuni (Core, Dati, Documenti, IA), i test e gli strumenti AgenteAccredia, AgenteFonti e VerificaEstrazionePdf, che usano la libreria Dati.
- **Pacchetti aggiornati:**
  - EF Core e Microsoft.Extensions 8.0.x → 10.0.16;
  - Microsoft.Data.SqlClient 5.2.2 → 6.1.8 (quella richiesta da EF Core 10);
  - System.Data.OleDb e System.Data.Odbc (lettura di Access/AZW) → 10.0.16;
  - Serilog.AspNetCore → 10.0.0, Serilog.Sinks.File → 7.0.0.
- **Vulnerabilità corrette:**
  - Microsoft.Identity.Web 2.19.1 → 3.16.1 (accesso Microsoft 365, vulnerabilità moderata);
  - System.IO.Packaging bloccato a 10.0.16 (la 8.0.0 portata da OpenXml ha due vulnerabilità alte);
  - Microsoft.Bcl.Cryptography bloccato a 10.0.16 (vulnerabilità alta CVE-2026-128145).
  - Queste vulnerabilità c'erano già con .NET 8.
- System.Text.Encoding.CodePages tolto: in .NET 10 è già compreso.
- Portale: l'elenco delle reti fidate (Cloudflare) usa la nuova classe `System.Net.IPNetwork` (`KnownIPNetworks`). Il comportamento non cambia.
- Nessuna migrazione: EF Core 10 non trova differenze tra il modello e le migrazioni, né per LaboratorioAI né per Tracciato. Questo controllo è importante: dalla versione 9, con differenze l'avvio in produzione si bloccherebbe.
- Gli script di pubblicazione non cambiano: `dotnet publish` prende il framework dai progetti.

## Cosa deve installare l'amministratore sulla VM (SRVMAREA, IIS)
1. **ASP.NET Core 10.0 Hosting Bundle, versione 10.0.16 o più recente**, dalla pagina ufficiale Microsoft «Download .NET 10.0» (voce «Hosting Bundle» sotto Windows).
   Le versioni fino alla 10.0.15 hanno la vulnerabilità alta CVE-2026-128145.
2. **Va installato PRIMA di pubblicare** la prima applicazione su .NET 10.
   - Convive con .NET 8: i siti ancora su .NET 8 continuano a funzionare. Si possono quindi passare uno alla volta.
3. **L'installazione riavvia IIS**: per qualche secondo si fermano **tutti i siti della VM**, anche quelli di Palomar se sono sullo stesso IIS. Va fatta in un momento tranquillo e avvisando Palomar.
4. Dopo l'installazione, da un prompt dei comandi sulla VM: `dotnet --list-runtimes`. Deve comparire `Microsoft.AspNetCore.App 10.0.x` con x ≥ 16.
5. Non serve cambiare i pool di applicazioni: restano «Nessun codice gestito».
6. **Su ogni PC dove girano AgenteAccredia o l'Importazione di Tracciato** serve il runtime .NET 10 (10.0.16 o più recente). L'Hosting Bundle lo comprende.
7. **Seconda postazione di sviluppo**: serve l'SDK .NET 10 (su PCMAREA01 c'è la 10.0.401), più `dotnet tool update --global dotnet-ef --version 10.0.16` su tutte e due le postazioni.
   - Con lo strumento 8.0.8 le migrazioni funzionano ancora, ma con un avviso.

## Ordine consigliato
1. L'amministratore installa l'Hosting Bundle 10.0.16+ (punto sopra).
2. Prima della prima pubblicazione su .NET 10, svuota le cartelle di staging (`C:\Sviluppo\Publish\Web`, `\Portale`, `\Tracciato`), così non restano DLL vecchie.
3. Pubblica **Tracciato** e provalo.
4. Poi il **Portale**: `Pubblica-Portale.bat`. Porta con sé anche la tappa 1 della sicurezza e la migrazione `RegistroScarichiPortale`.
5. Poi la **Web**: `Pubblica-Produzione.bat`. La Web applica le migrazioni all'avvio: la prima volta può essere lenta.
   - Attenzione all'ordine: la tabella `portale.ScarichiDocumenti` la crea la Web, all'avvio. **Pubblica la Web prima del Portale**, oppure accetta che fino ad allora gli scarichi del portale rispondano «non disponibile» (il registro manca e il file non si consegna).
   - Ordine sicuro: Tracciato → **Web → Portale**.
6. Se una pubblicazione non risponde, lo script rimette da solo il backup. Il backup è su .NET 8 e funziona, perché il .NET 8 resta installato.

## Prove fatte su Test (27/12/2026)
- Compilazione di tutta la soluzione e degli strumenti: 0 errori.
- Test automatici: 1281 superati (Core) e 162 (Tracciato).
- **Web** su .NET 10:
  - pagine principali, Clienti per servizio, programma attività;
  - Excel (elenco e cicli da verificare);
  - offerta di analisi in PDF e Word, contratto di consulenza in Word e PDF;
  - nessun errore nel log.
- **Portale** su .NET 10:
  - accesso cliente, Excel dei campioni, offerta in PDF, registro degli scarichi, documento non trovato;
  - accesso «MAREA» rifiutato;
  - nessun errore nel log.
- **Tracciato** su .NET 10: si avvia, la pagina di accesso e `/stato` rispondono, nessun errore nel log.

## Prove da fare (Mirko, dopo ogni pubblicazione)
**Tracciato**
- [ ] Accesso con utente e password; scelta dell'azienda.
- [ ] Articoli, fornitori, categorie, profili: apri un elenco e una scheda.
- [ ] Registro: un'operazione di prova su un'azienda di prova.
- [ ] L'importazione (se pianificata) gira la notte dopo senza errori.

**Portale** (https://portale.mare-a.com)
- [ ] Accesso di un cliente di prova; scheda Campioni, ricerca ed Excel.
- [ ] Accesso del personale con **Microsoft 365** (in sviluppo è simulato: va provato qui).
- [ ] Offerte e Ordini, se accesi per i clienti di prova: scarico del PDF.
- [ ] Una riga nuova in `portale.ScarichiDocumenti` per ogni scarico.
- [ ] `/stato` risponde; il log `log\portale-*.log` non ha errori.
- [ ] Se la verifica dei browser nuovi è accesa: da un browser nuovo arriva il codice, con risposta a refertazione@mare-a.com.

**Web** (https://labai.mare-a.com)
- [ ] Accesso con Microsoft 365.
- [ ] Home e contatori; un preventivo di analisi in PDF e Word; un contratto di consulenza in Word e PDF.
- [ ] Clienti per servizio: elenco, Excel, programma attività.
- [ ] Importazione AZW («⟳ AZW»): legge Access (OleDb) senza errori.
- [ ] Una pagina della Qualità (es. matrice dei rischi) e le Presenze.
- [ ] Invio di un'email reale da un punto non critico (es. codice OTP delle Condizioni a un indirizzo interno).
- [ ] Il log `log\` non ha errori dopo un giorno di lavoro.

**Strumenti**
- [ ] AgenteAccredia: un giro manuale.

## Avvisi che restano (non bloccano)
- **EF1002** (Tracciato, 3 punti): `ExecuteSqlRawAsync` con testo composto. Sono istruzioni interne, senza dati degli utenti, ma vanno ricontrollate.
- **CS0618** nei test di Tracciato: `GetQueryFilter()` è superato (in EF Core 10 i filtri hanno un nome). Solo nei test.
- In sviluppo il runtime installato è il 10.0.12: aggiornarlo con l'SDK più recente quando capita.

## Come tornare indietro
Le modifiche di .NET 10 stanno solo nei file `.csproj` e in 3 righe di `src\LaboratorioAI.Portale\Program.cs` (reti fidate).
Per tornare a .NET 8 basta ripristinare quei file; le funzioni della tappa 1 non ne dipendono.
