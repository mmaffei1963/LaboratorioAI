# Laboratorio AI — Documento di handoff
## Per riprendere il lavoro in una nuova sessione

| | |
|---|---|
| **Aggiornato** | 6 dicembre 2026 (aggiornamento della versione del 13 ottobre: sezione Qualità, stato attuale, modo di lavorare con Claude Code) |
| **Committente** | MARE.A srl — Mirko Maffei, Responsabile di Laboratorio |
| **Scopo** | Riprendere il lavoro senza aver letto le conversazioni precedenti |

> **Stato sintetico (06/12/2026).** Il sistema è **in produzione** dal 10/10/2026 (https://labai.mare-a.com per i colleghi, https://portale.mare-a.com per i clienti) e viene ripubblicato a ogni blocco di funzioni. **Ultima pubblicazione della Web: 06/12/2026 alle 18:16** (cartella `Produzione\Backup\BUP 06-12-26`), comprende la sezione **Qualità** con la matrice dei rischi. **Portale: ultima pubblicazione 16/12/2026** (verificato il 20/12/2026). Da ottobre sono arrivati: Qualità, Presenze, Manualistica, Limiti normativi, Compensi soci e Consuntivo per area, Tracciato (applicazione separata), approvazione dei prezzi sotto il minimo nei preventivi e il lavoro da due postazioni con GitHub. Lo storico dettagliato di ogni consegna è in `CHANGELOG.md` (le voci più recenti sono in fondo).

---

## 1. Nome, scopo e regole invarianti

**Laboratorio AI** (LabAI) è un applicativo **interno** di MARE.A srl, laboratorio accreditato ACCREDIA n° 00729 L (ISO/IEC 17025:2018), Cattolica (RN), con sede anche a Pesaro dal 2022. Affianca il gestionale **ArcLab** e la contabilità **AZW** con consultazioni, controlli, documenti, analisi AI, strumenti per commerciali e consulenti, cruscotto per la direzione, qualità del laboratorio, presenze e un portale per i clienti. Non è in vendita, non è multi-tenant, non sostituisce ArcLab.

**Regole che non si violano mai**
- **Mai scrivere su ArcLab** (`LabAnalisiDati`) né su AZW: sola lettura, nessuna eccezione. L'account di servizio ha solo `db_datareader` su ArcLab. Quello che va in ArcLab ci arriva tramite **Palomar** (cartelle di prelievo, XML per import supervisionato) o lo inseriscono le persone.
- **Nessuna cancellazione fisica**: campo `Attivo = false`, righe «Annullato» collegate, svuotamento/anonimizzazione dopo i termini.
- **Schema solo con migrazioni EF Core**, che **crea e applica Mirko** con i comandi che gli si danno. Mai toccare il database a mano.
- Tabelle in italiano al plurale, chiavi `Id<Entità>` `INT IDENTITY`, date **UTC** nel database.
- **Segreti** (password SMTP Brevo, `AgenteSegreto`, chiave Anthropic, credenziali `svc_labai` e SUPERUSER del portale): solo in `appsettings.Production.json` di produzione, negli user-secrets di sviluppo o nell'appsettings dell'agente. Mai nel repository, in chat o in memoria; chiedere a Mirko di non incollarli.
- Nessun dato economico personale (es. compensi dei soci) nei documenti o in memoria.

## 2. Come lavorare con Mirko

- Mirko non è uno sviluppatore: **italiano semplice, dandogli del tu**, spiegazioni brevi, **comandi PowerShell pronti da copiare** (sempre con il `cd C:\Sviluppo\LaboratorioAI` davanti).
- **«Prima definiamo bene, poi realizzi»**: per una funzione nuova si propone, si fanno le domande che servono, Mirko approva, poi si sviluppa.
- Priorità alla manutenibilità: strumenti .NET comuni, niente soluzioni esotiche.
- Colleghi poco informatizzati: testi delle pagine e delle guide chiari, brevi, «per situazioni».
- Persone di riferimento: Mirko Maffei (socio, responsabile di laboratorio, amministratore di LabAI); Davide Bertozzi (dirige il laboratorio con Mirko, non socio); soci Giuliana Giulini, Marco Sertori, Daniele Vaccarini, Stefano Scaramucci; commerciali Ludovico Zatterin «Ludo» (laboratorio, dal 2025) e Andrea Carloni (sicurezza, HACCP, formazione); **Gen** è il responsabile IT (server, IIS, firewall, permessi).

---

## 3. Funzioni (menu e home «a cartelle»)

Menu in testata e home sono generati dalla stessa lista (`Web\Navigazione\MenuApplicazione.cs`): una pagina nuova compare in entrambi. La home ha cartelle con icona, **contatori «cose da fare»** (`ContatoriHome.cs`), **preferiti** (stellina, `app.PreferitiUtenti`) e **ricerca delle funzioni**. Ogni pagina ha la sua **guida** («? Guida») e la casella **«Chiedi alla guida»** (§5).

| Cartella | Funzioni | Note |
|---|---|---|
| **Ciclo analitico** | Accettazione campioni · Prelievo vocale · Da Validare · Campioni in ritardo · Limiti normativi · Richieste analisi privati · Ordini di Accettazione · Certificati esterni · rinomina · Certificati esterni non ricertificati · Controllo pubblicazione certificati · Clienti e insediamenti · Laboratori Esterni · Invio campioni ai lab esterni · Ricerca errori · Anomalie offerte | Accettazione e Prelievo vocale pensati per telefono (Prelievo funziona anche offline). Ordini di Accettazione: anche per i privati (Mod. Com. 05A) e per i lotti MAF2. Certificati esterni: nome concordato con Palomar, «solo esterni» e «misti» in cartelle Palomar diverse, annullamento con motivo, registro di controllo. Laboratori esterni: accreditamenti monitorati con l'Agente ACCREDIA (§8). **Limiti normativi**: schede limite ricavate con l'AI dalle fonti ufficiali e validate dal laboratorio, base delle segnalazioni in «Da Validare» (anche «Avvisare il cliente»). |
| **Ricerche e statistiche** | Consultazione · Certificati emessi · Metodi e Controlli · Commesse · Statistiche | Export «risultati come sul rapporto di prova». Prove in subappalto: conta solo l'accreditamento del laboratorio esterno (mai «accreditato MARE.A»). |
| **Commerciale** | Clienti da seguire · Cambi di gestione · Preventivi analisi · Preventivi consulenza · Richieste a laboratori esterni · Condizioni e firme · Proposta controlli · Le mie provvigioni | Preventivi: **prezzi sotto il minimo da approvare** (chi ha `preventivi.approva`, contatore in home), Duplica, rinnovo tacito, insediamento per riga. Condizioni e firme: revisioni delle Condizioni Generali (Rev. 19 con le 21 clausole dell'Avv. Gaudenzi), Firmatario per cliente, firma con codice OTP, invio massivo (max 1000/giorno, Brevo). |
| **Consulenza** | Preventivi consulenza · Rapportini di consulenza · Attività e pacchetti consulenza · Le mie spettanze | Contratti Word/PDF con analisi di laboratorio nei pacchetti e blocchi di quotazione; rapporto di intervento (MOD. CF 05) inviato a Palomar; deleghe operative (Word/PDF, per sede). |
| **Manualistica** | Check list dei clienti · Modelli · Chi approva · Voci della check list | Documenti per i clienti dei consulenti (privacy come primo tipo): modelli Word versionati e approvati, check list compilata per cliente con salvataggio a ogni risposta, generazione del documento in C# (porto del motore di Vaccarini). In corso. |
| **Legionella e piscine** | DVR Legionella · DVR Piscine | DVR Legionellosi DOCX singolo e massivo; piscine: DVR, regolamento, manuale ER e registro Marche. |
| **Nutrizionale** | Materie prime · Ricette nutrizionali | Import USDA/CREA/CNF e da scheda tecnica PDF con AI; rapporto anche come scheda di verifica per il committente; Nutrition Facts USA/Canada. |
| **Strumenti e tarature** | Taratura termometri · Taratura incubatori · Mappatura incubatori · Taratura bilance · Scadenziario tarature | Motori validati con test sui fogli storici; carta intestata e committente; etichette termometri. Resta separata dalla cartella Qualità. |
| **Qualità** | Elenco strumenti · Proficiency test · Prove in doppio · Matrice dei rischi · Elenchi stampabili | Vedi §3-bis. |
| **Monitor Econorma** | Monitoraggio Econorma · Monitor generale / controllo / differenze / grafici · Sonde e sincronizzazione | Area MVC `MonitorTemperature` con database proprio `MonitorTemperature` (vedi `HANDOFF_MonitorTemperature.md`); limiti di taratura da ArcLab. |
| **Amministrazione e fatturazione** | Tamponi in contratto · Non fatturare · Provvigioni · Accordi provvigioni · Segnalatori · Compensi segnalatori · Spettanze consulenti · Consuntivo per area · Ricerca fatture per descrizione | Provvigioni calcolate sugli **incassi** AZW; vedi `claude/analisi-modulo-provvigioni.md` e `claude/regole-provvigioni-2027.md`. Consuntivo per area: costi e ricavi per area da AZW. |
| **Direzione** (solo ruolo Direzione) | Indicatori economici · Andamento territorio · Rendimento commerciali · Compensi soci · Classificazione voci | Vedi `claude/analisi-cruscotto-direzione.md` (Project) e `docs\definizioni\definizione-compensi-soci.md`. **Commento AI** sulle pagine degli indicatori, con archivio. I dati dei compensi non vanno riportati nei documenti. |
| **Presenze** | Timbra · Chi c'è adesso · Le mie presenze · Calendario ferie · Prospetto mensile · Riepilogo presenze · Calendario aziendale · Registro delle modifiche · Lavoratori delle presenze | Sostituisce l'app di Vaccarini (regole portate 1:1, motore in `Core\Presenze` con test). Timbrature e assenze non si cancellano: si annullano con motivo; registro solo in aggiunta. Permessi `presenze.timbra` (tutti) e `presenze.gestisci`. Conteggi dal 1/1/2027. |
| **Impostazioni e controllo** | Impostazioni documenti · Voci preventivi · Sigle laboratori esterni · Responsabili clienti · Consulenze: documenti e deleghe · Clienti da seguire: soglie e assegnazioni · Utenti e ruoli · Registro attività (audit) · Domande alla guida | Impostazioni documenti contiene cartelle (Palomar, arrivo, processati, archivi), testi, revisione delle Condizioni, e-mail degli approvatori, operatori esclusi dai PT. |

**Tracciato** (tracciabilità per produttori alimentari, a canone) è un'**applicazione separata** (`src\LaboratorioAI.Tracciabilita.*`, contesto `ContestoTracciabilita`, database `Tracciabilita` / `Tracciabilita_Test`): accesso con e-mail e password, inviti, importazione dal vecchio programma Access, lotti, ricette, rintracciabilità. Si avvia con `Avvia_Tracciato` e si pubblica con `Pubblica-Tracciato.bat`.

## 3-bis. Sezione Qualità (dicembre 2026)

Cartella «Qualità» del menu, permessi `qualita.consulta` (consultazione) e `qualita.gestisci` (modifiche alla matrice dei rischi); dati all'avvio a Responsabile, Responsabile Qualità, Qualità, Tecnico. Tutto quello che viene da ArcLab è in **sola lettura**; stampa/PDF ed Excel ovunque (gli Excel finiscono nel registro attività).

| Funzione | Cosa fa | Note |
|---|---|---|
| **Elenco strumenti** e **scheda strumento** (`/Qualita/Strumenti`) | Apparecchiature ArcLab con piani attivi, stato delle scadenze (scaduto, mai eseguito, in scadenza 30 giorni, in regola, senza piano), storico degli interventi filtrabile, rapporti di taratura fatti in LabAI | Contatore in home: strumenti in uso con piano scaduto o mai eseguito. |
| **Elenchi stampabili** (`/Qualita/Elenchi`) | Piani, limiti e scadenze; elenco strumentazione e strumentazione/operatori/piano (come Access EL.07); scadenze e tarature in scadenza entro un periodo | Tarature = attività 25 e 26. |
| **Proficiency test** (`/Qualita/Pt`) | Riepilogo per operatore con classe A/B/C (come `rPT_RiepilogoFinale_Operatori`), risultati metodo-operatore (EL.16), grafico z-score, copertura PT dei metodi accreditati, metodi scoperti per operatore | Dati dalla tabella CQ di ArcLab. Metodi con stesso parametro e norma = un solo metodo (`MotorePt.ChiaveMetodo`). Esclusi superfici, acque in 250 ml, metodi con più di 1 U.C., Salmonella diversa da 250. Impostazione `Qualita.PT.OperatoriEsclusi`. |
| **Prove in doppio** (`/Qualita/Doppi`) | Ripetibilità microbiologici (Kp, r), chimici (\|X1−X2\| contro r e r×0,3084), MPN (G, χ²), **χ² congruità delle diluizioni** (fuori se > 3,842); carte di controllo di Shewhart; sintesi per operatore con classe A/B/C e collegamento al dettaglio | Stessi filtri e calcoli delle query Access. Motore `Core\Qualita\MotoreDoppi.cs`. |
| **Matrice dei rischi** (`/Qualita/MatriceRischi`) | Sostituisce l'Excel **Mod. Q03_A**: import dal `.xlsm` (una scheda per foglio, PIANIFICAZIONE → aree di competenza PT); riesame bozza → approvata; collegamento dei metodi ArcLab; **ricalcolo** di frequenze, circuiti, doppi, contaminati e NC con P proposta (la gravità non cambia mai); **valutazione complessiva proposta con l'AI** (da rivedere); «Togli dalla matrice» per un metodo non più accreditato (disattivata, non cancellata) | Definizione: `docs\definizioni\definizione-qualita-matrice-rischi.md`. Schema `qualita`, migrazione `MatriceRischi`. File: `Core\Qualita\MotoreMatriceRischi.cs`, `Dati\Qualita\ServizioMatriceRischi.cs`, `Web\Servizi\ImportatoreMatriceRischiExcel.cs`, `Web\Controllers\MatriceRischiController.cs`. |

## 4. Portale clienti

Progetto separato `LaboratorioAI.Portale` (sviluppo `localhost:5081`, produzione https://portale.mare-a.com dietro Cloudflare).
- Accesso con codice contabilità + P.IVA (da ArcLab), poi **password personale** con recupero via e-mail; **verifica dei browser nuovi**; sessioni su database con token opaco (header `X-Sessione-Portale`), revocabili; protezione da tentativi ripetuti; credenziale esclusa dai log. Operatori MARE.A con **Microsoft 365** (la sessione registra l'e-mail dell'operatore).
- Consultazione di campioni e certificati, filtri e ricerca veloci; **Offerte**, **Ordini di accettazione** (con anteprima) e scheda **Documenti** (da Palomar / `Marea.Entries`, stato letto/non letto). Tolti i riferimenti all'accreditamento (17/11).
- **Condizioni e firme**: `/Firma/{codice}` (approvazione delle Condizioni Generali con codice OTP via e-mail, apertura obbligatoria dei PDF) e `/Indica/{codice}` (il cliente indica il Firmatario). Codici casuali a 256 bit, nel database solo l'impronta; percorsi mascherati nei log.
- Portale ripubblicato il 10/12, l'11/12 e il **16/12/2026** (cartelle `Produzione\Backup\Portale\BUP …`): le voci sopra dal 17/11 (offerte, password, verifica browser, ordini, documenti, Microsoft 365) sono in produzione (verificato il 20/12/2026). Dal 20/12 c'è anche la «Pubblicazione nel portale» (sezioni accese/spente/prova, Ordini manuali), da pubblicare.

## 5. L'AI nel sistema

API Anthropic via `HttpClient` (`IA\ClientAnthropic.cs`; modello predefinito in `OpzioniAnthropic`, configurabile; chiave in `Anthropic:ChiaveApi`). Principi comuni: **archivio prima di chiamare** dove ha senso; ogni chiamata registrata con modello, token e costo stimato; **l'AI commenta o estrae, i numeri li calcola il programma**.

| Dove | Cosa fa |
|---|---|
| Da Validare / Certificati emessi | Analisi dei risultati del campione (giudizio Conforme / Borderline / Non conforme) anche con i limiti di legge, archivio in `app.Analisi` |
| Limiti normativi | Estrazione delle schede limite dalle fonti ufficiali (con citazione verificata sul testo) e abbinamento matrici ArcLab ↔ categorie normative |
| Certificati esterni | Estrazione dei dati dal PDF del laboratorio esterno |
| Materie prime | Estrazione dei valori nutrizionali dalla scheda tecnica PDF |
| Ricette, tarature | Verifica anti-errore del calcolo |
| Proposta controlli | Proposta del nome del controllo con le sigle dei metodi |
| Prelievo vocale | Struttura il testo dettato in campi del prelievo |
| «Chiedi alla guida» | Risponde solo con il testo delle guide che la persona può vedere (prompt caching), registro `log.DomandeGuida` svuotato dopo 12 mesi |
| Direzione · Commento AI | Commenta i numeri della pagina (con i nomi dei primi 30 clienti per elenco), archivio `dir.CommentiAi` con i dati inviati |
| Qualità · Matrice dei rischi | Propone la valutazione complessiva di una scheda (o di tutte quelle ancora copiate dalla revisione precedente), coerente con le righe; da rivedere prima di approvare |

---

## 6. Architettura tecnica

| Livello | Tecnologia |
|---|---|
| Runtime | .NET 10 LTS (dal 27/12/2026 nel codice e su Test; in produzione dopo l'Hosting Bundle 10.0.16+ e le pubblicazioni: vedi `docs/Passaggio-NET10.md`) |
| Web | ASP.NET Core MVC, Razor + ES modules (nessuna pipeline di build, niente npm) |
| Dati | EF Core per il database proprio (migrazioni) + Dapper per ArcLab (sola lettura) |
| Database | SQL Server (produzione su 192.168.23.1 / SRVMAREA; sviluppo `.\SQLEXPRESS` su entrambe le postazioni) |
| Documenti | DocumentFormat.OpenXml (Word), PDFsharp/MigraDoc (PDF), ClosedXML (Excel), ExcelDataReader (.xls Econorma), `ConvertitoreWordPdf` comune |
| Log | Serilog su file (`log\laboratorioai-AAAAMMGG.log`) |
| Autenticazione | Entra ID (Microsoft.Identity.Web); in sviluppo «accesso di sviluppo» senza credenziali |
| E-mail | Brevo (SMTP, piano Starter 20.000/mese; dominio mare-a.com autenticato; Reply-To refertazione@) |
| Codice | Repository privato su GitHub (§11) |

**Soluzione** (`C:\Sviluppo\LaboratorioAI\LaboratorioAI.sln`):
```
src/LaboratorioAI.Core/        Entità, modelli, motori di calcolo puri (testati), costanti, interfacce
src/LaboratorioAI.Dati/        EF Core (ContestoLaboratorioAI, migrazioni), Dapper ArcLab, importatore AZW, servizi
src/LaboratorioAI.Web/         App per i colleghi (5080), Areas/MonitorTemperature
src/LaboratorioAI.Portale/     Portale clienti (5081)
src/LaboratorioAI.IA/          Client Anthropic ed estrattori
src/LaboratorioAI.Documenti/   Generatori Word/PDF/Excel (DVR, piscine, offerte, OdA, rapporti...)
src/LaboratorioAI.Tracciabilita.*  Applicazione «Tracciato», separata
tests/LaboratorioAI.Core.Tests/ Test xUnit dei motori
strumenti/AgenteAccredia/      Agente che legge la banca dati ACCREDIA e invia a LabAI (fuori dalla soluzione)
scripts/                       Script di postazione, inizio/fine lavoro, controlli
```

**Punti tecnici trasversali**
- Avvio della Web: `MigrateAsync` e poi `Popolamento.EseguiAsync` (permessi, ruoli, profili iniziali). Un errore qui ferma l'avvio (500.30), salvo le assegnazioni iniziali di ruolo che dal 13/10 finiscono solo come avviso nel log.
- **Permessi**: ogni permesso nuovo va aggiunto **sia** a `Permessi.Tutti` (`Core\Costanti\Permessi.cs`) **sia** a `DatiIniziali.Catalogo()`; l'Amministratore riceve in automatico tutto il catalogo. Attributi `[RichiedePermesso]`, `[RichiedeUnoDeiPermessi]`, `[SolaLetturaSenza]`. I permessi si rileggono dal database a ogni richiesta (cache 1 minuto).
- **Audit**: `IServizioAudit.RegistraAsync` in tutti i moduli operativi (`log.Audit`, append-only; IdEntita max 100 caratteri).
- **Registro di controllo** dei documenti consegnati a Palomar: `log.RegistroDocumenti` con verifica che il file sia davvero nella cartella.
- **Guide**: registro in `Web\Navigazione\Guide.cs` (le voci con percorso più specifico prima), testi in `Views\Guide\_<Codice>.cshtml`.
- Le trappole note (Razor `@@`, ArcLab `ntext` e numeri con la virgola, EF Core `array.Contains`, ClosedXML `null`, tuple in JSON) sono elencate in `CLAUDE.md`.

## 7. Modello dati

**Database**
| Database | Uso |
|---|---|
| `LabAnalisiDati` (ArcLab) | Sola lettura |
| `Marea` (portale storico) | Sola lettura (`Entries` dei certificati esterni e documenti pubblicati) |
| `LaboratorioAI` | Produzione, lettura e scrittura |
| `LaboratorioAI_Test` | Sviluppo e collaudo |
| `MonitorTemperature` | Monitor Econorma (mai `MigrateAsync` su quel contesto; si scrive solo la mappatura sonde) |
| `Tracciabilita` / `Tracciabilita_Test` | Applicazione Tracciato (contesto `ContestoTracciabilita`) |
| File AZW (`AZW_07.accdb`) | Letto da copia temporanea dall'importatore (sola lettura) |

**Schemi del database proprio**
| Schema | Contenuto |
|---|---|
| `sec` | Utenti, Ruoli, Permessi, UtentiRuoli, RuoliPermessi |
| `app` | Analisi AI, DVR, piscine, Configurazioni (Impostazioni documenti), preferiti, denominazioni metodi verificate, comuni ISTAT e CAP, campioni nascosti dai ritardi |
| `log` | Audit, RegistroDocumenti, DomandeGuida |
| `portale` | Sessioni, tentativi di accesso, dispositivi fidati, verifiche di accesso, letture documenti |
| `nutri` | Materie prime, ricette, verifiche nutrizionali |
| `taratura`, `bilance`, `tarature`, `templog` | Strumenti, scadenziario esterni, Monitoraggio Econorma |
| `accettazione`, `controlli` | Accettazione, proposta controlli, ordini privati, invii e richieste a laboratori esterni |
| `certificati` | Certificati esterni da importare, sigle laboratori, archivio estrazioni |
| `labesterni` | Accreditamenti monitorati, revisioni, stato ACCREDIA, prove sospese, verifica metodi |
| `preventivi` | Preventivi analisi, voci accessorie e di pagamento, prezzi minimi e approvazioni, richieste analisi privati |
| `cons` | Preventivi e pacchetti consulenza, rapportini, deleghe, documenti tipo, voci incarico, responsabili cliente |
| `provv` | Commerciali, codici venditore, copie AZW (clienti, fatture, righe, incassi, note), accordi, basi, convenzioni, trimestri, segnalatori |
| `clienti` | Clienti da seguire: azioni, assegnazioni, soglie, copie ArcLab, subentri, verifiche P.IVA |
| `contratti` | Condizioni Generali: revisioni, clausole, firmatari, richieste, eventi (catena di impronte, trigger contro UPDATE/DELETE), inviti |
| `dir` | Direzione: movimenti analitici, classificazione voci, fatturato per cliente, commenti AI, registrazioni analitiche (consuntivo), voci dei documenti di vendita AZW |
| `soci` | Compensi soci (dati riservati: non riportarli) |
| `limiti` | Fonti normative, versioni, schede limite, abbinamenti, categorie e matrici, tempi massimi di prova |
| `man` | Manualistica: modelli e revisioni, check list, compilazioni, sedi, autorizzati, archivi, gestionali, caselle e-mail |
| `presenze` | Sedi aziendali, lavoratori, timbrature, assenze, calendario aziendale, impostazioni, registro delle modifiche (solo aggiunta) |
| `qualita` | Matrice dei rischi: schede, metodi ArcLab collegati, revisioni, voci, valutazioni, diciture RdP, aree di competenza PT |

**Ultime migrazioni**: … `PasswordPortaleClienti`, `VerificaBrowserPortale`, `LettureDocumentiPortale`, `OperatoreMicrosoft365`, `Presenze`, `PresenzeRegistroSoloAggiunta`, `PrezziMinimiPreventivi`, `RichiesteAnalisiEsterne`, `MatriceRischi` (06/12/2026, ultima; in produzione con la pubblicazione del 06/12).

**Note di schema ArcLab da ricordare** (cause di errori 500 se ignorate)
- `CodLotto` / `CodCampione` sono testo: confronto con interi con `TRY_CONVERT(int, …)`.
- Prelevatore: `Campione.IdPrelevatore → mansione (IdAttività = 1) → Organico`; ricevitore: `Lotto.IdRicevitore → mansione (IdAttività = 2) → Organico`; operatore di una prova: `prove.OperatoreFine → mansione → Organico`.
- Contratto HACCP: commessa `IdTipoCommessa = 5`, `DescrIncarico LIKE 'Gestione ed assistenza autocontrol%HACCP%'`, con prestazioni; n° tamponi = `DurataPres`.
- Accreditamento esterno: vale solo se il metodo è accreditato presso il laboratorio che ha eseguito la prova (`labEstMetodo.IdLabEsterno = rigametodo.IdLabEsterno`), con `EXISTS`.
- Certificati esterni sul portale: CTE su `Marea` + LEFT JOIN (le EXISTS correlate vanno in timeout), `COLLATE DATABASE_DEFAULT`.
- Scadenziario: ultima taratura `MAX(SchedeIntervento.DataInt)` per piano, `IdAttività` 25/26. Econorma: limiti nel `PianoInterventi` «TARATURA».
- PT: tabella CQ (`Esterno_Interno` 1 = esterni, 0 = interni); precisione e max colonie del metodo possono essere scritte con la virgola.
- Tipi commessa: 3 analisi, 4 formazione, 5 consulenza; aree della consulenza dalla voce del tipo di incarico (`cons.VociIncarico`).
- In SSMS le query su ArcLab vanno precedute da `USE LabAnalisiDati;`, quelle su LabAI da `USE LaboratorioAI;` (le tabelle hanno lo schema davanti, es. `sec.Ruoli`).

## 8. Fonti e collegamenti esterni

- **AZW**: `Copia.bat` sul PC di Mirko, ogni notte prima delle copie notturne, aggiorna `AZW_07.accdb` (macro Access `mcrAggiornaDBF`) e lo copia in `\\SRVMAREA\marea\IT\MIRKO\Mirko\AZW_07.accdb` (produzione) e `D:\LabAnalisi\mirko.maffei\AZW_07.accdb` (sviluppo, `PercorsoAzw`). L'**importazione AZW** di LabAI (notturna alle 03:30, o con il pulsante «⟳ AZW» nella barra in alto) copia: clienti con zona, codice venditore e telefono, fatture, righe, incassi, note di credito, righe dei documenti di vendita dal 2019, commesse ArcLab, campioni mensili, insediamenti e prestazioni ArcLab, contabilità analitica e fatturato per cliente (Direzione). Se una parte non si legge, il resto procede e il messaggio lo dice.
- **Palomar**: cartelle di prelievo per certificati esterni (solo esterni e misti), Ordini di Accettazione, rapportini, giudizi da riportare (anche «Avvisare il cliente»); il codice del lotto e l'import in ArcLab restano a Palomar.
- **Agente ACCREDIA** (`strumenti\AgenteAccredia`): legge la banca dati ACCREDIA (revisioni, stato, prove sospese) e invia a LabAI con `AgenteSegreto`. Da programmare come attività pianificata di Windows.
- **Power BI**: modello `AZW_TS_VERSION.pbit` sullo stesso file AZW; gli indicatori della Direzione ne riproducono le regole.
- **Access storici della qualità**: report PT, prove in doppio e χ² diluizioni riprodotti in Qualità con le stesse regole.

## 9. Ruoli e permessi

Ruoli **per mestiere** (dall'11/10/2026, gestiti da **Impostazioni → Utenti e ruoli**): Amministratore, Responsabile, Responsabile Qualità, Qualità, Tecnico, Campionatore, Accettazione, Commerciale, Consulente, Socio, Consultazione, **Direzione** (soci + Bertozzi, permessi `direzione.consulta` e `direzione.gestisci`); Operatore disattivato. Chi entra la prima volta riceve Consultazione; le persone si possono registrare in anticipo per e-mail. Profili iniziali in `Dati\LaboratorioAI\DatiIniziali\ProfiliRuoli.cs` (applicati una sola volta). Almeno un Amministratore attivo; i permessi dei ruoli li cambia solo un Amministratore.

Permessi aggiunti da ottobre (tra gli altri): `qualita.consulta` / `qualita.gestisci`, `presenze.timbra` / `presenze.gestisci` (da dare a Mirko e Vaccarini), `manualistica.*`, `limiti.*`, `preventivi.approva`, `consuntivi.consulta`.

## 10. Ambienti, avvio e pubblicazione

| | Sviluppo | Produzione |
|---|---|---|
| Web | `http://localhost:5080` (`Avvia_LaboratorioAI.bat`) | https://labai.mare-a.com |
| Portale | `http://localhost:5081` (`Avvia_Portale.bat`) | https://portale.mare-a.com |
| Database | `LaboratorioAI_Test` | `LaboratorioAI` |
| Cartella | `C:\Sviluppo\LaboratorioAI` | `\\SRVMAREA\marea\LaboratorioAI\Produzione\Web` e `\Portale` (D:\MAREA\… sul server) |
| Log | console + `log\` | `\\SRVMAREA\marea\LaboratorioAI\Produzione\Web\log\` |

Gli script di avvio (`Avvia_*.ps1`) impostano `ASPNETCORE_ENVIRONMENT=Development` e **non partono** se manca `appsettings.Development.json` o se le stringhe di connessione puntano alla produzione.

**Pubblicare** (solo dal PC dell'ufficio `PCMAREA01`, con il codice allineato a GitHub e LaboratorioAI di sviluppo chiuso): `Pubblica-Produzione.bat` (Web), `Pubblica-Portale.bat`, `Pubblica-Tracciato.bat`. Lo script: mette offline l'app (`app_offline.htm`), aspetta che IIS rilasci i file, fa il backup datato in `Produzione\Backup\BUP gg-mm-aa (n)` (Portale e Tracciato nelle sottocartelle omonime), copia **esclusi gli `appsettings*.json`** (riprovando i file bloccati), riavvia, verifica il sito e, se non risponde, **ripristina da solo** il backup (senza toccare la cartella `log`). Dettagli in `docs\definizioni\procedura-deploy-produzione.md`. La data dell'ultima pubblicazione si ricava dall'ultima cartella `BUP` (o dalla data dei file in `Produzione\Web`).

**Lezioni del 13/10/2026**: il primo avvio dopo una migrazione può fallire o essere lento; se capita, il log resta e si legge in `Produzione\Web\log\`. Per una diagnosi senza toccare la produzione: avviare il pacchetto pubblicato sul PC contro il database di test (`$env:ASPNETCORE_ENVIRONMENT="Development"; dotnet LaboratorioAI.Web.dll --urls http://localhost:5090` dentro `C:\Sviluppo\Publish\Web`). Il registro `stdout` di IIS si attiva con `stdoutLogEnabled="true"` nel `web.config` del pacchetto (da rimettere a false).

## 11. Come si sviluppa e si consegna

- **Il codice vive su GitHub** (repository privato), che è la fonte di verità. Mirko lavora da due postazioni: ufficio `PCMAREA01` e portatile (vedi `LAVORARE_DA_DUE_POSTAZIONI.md`; `scripts\PostazioneComune.ps1` riconosce la postazione).
- **Inizio lavoro**: `INIZIO-LAVORO.bat` scarica le novità con dei controlli e, se sono arrivate migrazioni, propone di aggiornare il database locale.
- **Sviluppo**: Claude Code lavora **direttamente in `C:\Sviluppo\LaboratorioAI`** e segue `CLAUDE.md`. Per una funzione nuova prima propone e fa le domande, poi sviluppa; alla fine compila (`dotnet build`), lancia i test dei motori (`dotnet test tests\LaboratorioAI.Core.Tests`) e scrive la voce in `CHANGELOG.md` (data, cosa cambia per gli utenti, file toccati, eventuale migrazione). Commit, push e pubblicazioni **non li fa di sua iniziativa**.
- **Migrazioni** (regola di Mirko dell'08/12/2026): se cambiano le entità, **Claude crea e applica la migrazione da solo,
  solo sul database di sviluppo `LaboratorioAI_Test`**.
  - Prima dice a Mirko cosa cambia nelle tabelle (tabelle, colonne e indici nuovi o modificati).
  - Poi lancia i comandi con LaboratorioAI chiuso e `ASPNETCORE_ENVIRONMENT=Development`: la stringa «LaboratorioAI» di
    `appsettings.Development.json` punta a `LaboratorioAI_Test`.
  - Dopo la migrazione controlla il contenuto del file generato e che la tabella esista in `LaboratorioAI_Test`.
  - **Mai comandi verso il database di produzione**: niente `--connection` verso altri database, niente ambiente Production.
```powershell
cd C:\Sviluppo\LaboratorioAI
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef migrations add <Nome> --context ContestoLaboratorioAI --project src\LaboratorioAI.Dati --startup-project src\LaboratorioAI.Web
dotnet ef database update --context ContestoLaboratorioAI --project src\LaboratorioAI.Dati --startup-project src\LaboratorioAI.Web
dotnet build
```
  (`--context` è obbligatorio: nella soluzione ci sono più DbContext.) In produzione la migrazione si applica da sola all'avvio
  dopo la pubblicazione, che decide Mirko. Sull'altra postazione la applica `INIZIO-LAVORO.bat` dopo il pull.
- **Fine lavoro**: `FINE-LAVORO.bat` fa commit e push; si blocca se trova password in chiaro, configurazioni locali, database o file oltre 50 MB.
- **Pubblicazione**: solo dal PC dell'ufficio e solo quando Mirko lo decide (§10).
- I motori di calcolo stanno in Core come funzioni pure, con test in `tests\LaboratorioAI.Core.Tests`.
- I pacchetti `.tgz` con `md5.txt` servivano solo per le vecchie sessioni su claude.ai: non si usano più.
- Le definizioni approvate delle funzioni stanno in `docs\definizioni\` (leggere prima `LEGGIMI.md`; vedi §14): se manca una definizione, chiederla a Mirko.

## 12. Stato e punti aperti (06/12/2026)

**Produzione**
- Web pubblicata il **06/12/2026 alle 18:16**: comprende Qualità completa (strumenti, PT, prove in doppio, matrice dei rischi fasi 1-3), Presenze, preventivi sotto il minimo, Richieste a laboratori esterni, Compensi soci mese per mese.
- Portale pubblicato il **16/12/2026** (offerte, password personale, ordini di accettazione, scheda Documenti, accesso Microsoft 365 compresi). Da ripubblicare per la «Pubblicazione nel portale» (20/12), dopo la Web.

**Da fare**
1. Pubblicare Web e poi **Portale** per la «Pubblicazione nel portale» (20/12/2026).
2. Matrice dei rischi: collegare i metodi ArcLab, ricalcolare, rivedere le valutazioni proposte con l'AI e approvare il riesame.
3. Presenze: dare `presenze.gestisci` a Mirko e Vaccarini (da verificare); i conteggi partono dal 1/1/2027.
4. Manualistica: mancano gli editor dei blocchi ripetuti e la generazione oltre `CAMPO:` e `SE:`; da concordare con Vaccarini la modalità `SOLO_VISIONE`.

**Punti aperti di ottobre — da verificare**
- Ruolo **Direzione** assegnato alle 6 persone in produzione.
- Rendimento commerciali: provvigioni già comprese nelle voci di costo ZAT/CAR (doppio conteggio)?
- Voci AZW senza tipo **ALE** e **GAS** da classificare.
- Impostazioni documenti in produzione: cartella di arrivo dei certificati esterni, cartelle Palomar solo esterni / misti, processati.
- Condizioni Generali: prima del lancio parere legale, Rev. 19 definitiva, marca temporale giornaliera; niente campagne massive da aprile a luglio.

**Altri aperti** (da ottobre, da verificare)
- Mail di presentazione ai colleghi (bozza in `claude/ripartenza-2026-10-11.md`, appendice).
- Ricerca errori: incoerenze prelevatore/vettore (~1.084) e campioni non pronti (~131).
- Guide ancora da scrivere: DVR Legionella, Piscine, Monitor Econorma.
- Ordini di Accettazione dei clienti aziendali: sviluppo sospeso.
- Manuali DVR Sicurezza e HACCP: dopo il riscontro dei consulenti.
- Rimandati: riconciliazione Palomar, metodo ArcLab 12846, rotazione `AgenteSegreto`, attività pianificata per l'Agente ACCREDIA, punti aperti delle provvigioni, «clienti senza approvazione» in accettazione, chi ha accesso RDP al server IIS, ripartizione del costo dei commerciali per cliente.

## 13. Percorsi chiave

| Elemento | Percorso |
|---|---|
| Istruzioni per Claude Code | `CLAUDE.md` (radice) |
| Due postazioni | `LAVORARE_DA_DUE_POSTAZIONI.md`, `INIZIO-LAVORO.bat`, `FINE-LAVORO.bat`, `scripts\` |
| Soluzione | `C:\Sviluppo\LaboratorioAI\LaboratorioAI.sln` |
| Storico consegne | `CHANGELOG.md` (radice) |
| Menu e home | `src\LaboratorioAI.Web\Navigazione\MenuApplicazione.cs`, `ContatoriHome.cs` |
| Guide | `src\LaboratorioAI.Web\Navigazione\Guide.cs`, `Views\Guide\_*.cshtml` |
| Permessi | `src\LaboratorioAI.Core\Costanti\Permessi.cs` + `DatiIniziali.Catalogo()` |
| Ruoli iniziali | `src\LaboratorioAI.Dati\LaboratorioAI\DatiIniziali\ProfiliRuoli.cs` |
| Contesto EF e migrazioni | `src\LaboratorioAI.Dati\LaboratorioAI\ContestoLaboratorioAI.cs`, `src\LaboratorioAI.Dati\Migrations\` |
| Importazione AZW | `src\LaboratorioAI.Dati\Provvigioni\ImportatoreAzw.cs` |
| Provvigioni | `Dati\Provvigioni\ServizioProvvigioniLab.cs`, `Core\Provvigioni\Motore*.cs` |
| Direzione | `Core\Direzione\*`, `Dati\Direzione\ServizioRendimentoCommerciali.cs`, `Web\Controllers\DirezioneController.cs` |
| Qualità | `Core\Qualita\*` (MotorePt, MotoreDoppi, MotoreMatriceRischi), `Dati\Qualita\ServizioMatriceRischi.cs`, `Dati\ArcLab\Repository\RepositoryDoppi.cs`, `Web\Controllers\DoppiController.cs`, `MatriceRischiController.cs` |
| Presenze | `Core\Presenze\*`, `Dati\Presenze\ServizioPresenze.cs`, `Web\Controllers\PresenzeController.cs` |
| Client AI | `src\LaboratorioAI.IA\ClientAnthropic.cs` |
| Pubblicazione | `Pubblica-Produzione.bat` / `.ps1`, `Pubblica-Portale.bat`, `Pubblica-Tracciato.bat` |
| Avvio sviluppo | `Avvia_LaboratorioAI.bat`, `Avvia_Portale.bat`, `Avvia_Tracciato` |
| Runbook messa in esercizio iniziale | `DEPLOY_LaboratorioAI.md` |
| Monitor Econorma | `HANDOFF_MonitorTemperature.md` |
| Manualistica | `docs\Privacy\` (progetto, modello dati, specifica check list, motore v23) |

## 14. Documenti di riferimento

**Definizioni approvate delle funzioni: `docs\definizioni\`** (copie del 06/12/2026; l'originale resta nel Project «Laboratorio_IA» su claude.ai). **Leggere prima `docs\definizioni\LEGGIMI.md`**, che ha l'elenco dei file per argomento e le regole:
- la definizione dice *perché* una funzione è fatta così; se il codice o `CHANGELOG.md` dicono altro, vale lo stato reale;
- una funzione nuova si definisce prima nel Project, poi la definizione si copia in `docs\definizioni\` e si realizza;
- importi personali (compensi, pagamenti a persone) non vanno in quei file.

Argomenti presenti: Qualità (strumenti, PT, prove in doppio, matrice dei rischi), Presenze, compensi soci, consuntivo per area, ricerca documenti AZW, limiti normativi e validazione, richieste analisi privati, invio campioni e richieste ai laboratori esterni, Portale (offerte, password, operatori Microsoft 365 e Documenti), Condizioni e firme, procedura di pubblicazione in produzione.

**Solo nel Project su claude.ai** (analisi precedenti, non copiate nel repository):
- `claude/analisi-cruscotto-direzione.md` — Direzione (indicatori, territorio, commerciali, Commento AI).
- `claude/analisi-modulo-provvigioni.md`, `claude/regole-provvigioni-2027.md`, `Contesto_modulo_provvigioni.md` — provvigioni e segnalatori.
- `claude/analisi-clienti-da-seguire.md`, `claude/analisi-subentri-e-priorita-clienti.md` — clienti da seguire e cambi di gestione.
- `claude/analisi-preventivi-consulenza.md`, `claude/analisi-rapportino-consulenze.md` — consulenza.
- `claude/proposta-home-menu-registro-attivita.md` — home e menu.
- `claude/ripartenza-2026-10-11.md` — superato (resta per la bozza della mail ai colleghi).

Se serve una definizione che non si trova in `docs\definizioni\`, in `docs\` o in questo documento, chiederla a Mirko invece di indovinare.

Altro nel repository: `docs\` (progetti e analisi storiche, Manualistica in `docs\Privacy\`).

---

*MARE.A srl — Cattolica (RN) — dicembre 2026*
