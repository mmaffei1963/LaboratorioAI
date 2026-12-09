> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-password-portale.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Password del portale clienti — definizione (17/11/2026)

Progetto: permettere al cliente di scegliere una password personale per il Portale clienti al posto della partita IVA, con recupero via email e ripristino da parte di MARE.A. Decisioni di Mirko del 17/11/2026. Stato: **realizzata il 17/11/2026 (pacchetto password_portale.tgz), migrazione `PasswordPortaleClienti` da creare e da provare**. **Aggiornata il 09/12/2026**: recupero via email e verifica dei browser nuovi spenti di base (§6).

## 1. Situazione di partenza
- Accesso cliente: **codice cliente** (codice contabilità ArcLab) + **partita IVA** come password, lette da ArcLab in sola lettura (`ServizioAccessoPortale` / `RepositoryPortale.CercaPerAccessoAsync`).
- La partita IVA è un dato pubblico: cambiarla alza la sicurezza dell'area riservata.
- Regola invariante: **nessuna scrittura su ArcLab**. Tutto quello che è nuovo sta nel database LaboratorioAI.

## 2. Cosa si realizza
1. **Cambio password** (pulsante «Password» nell'intestazione, solo sessione cliente): password attuale + nuova password ripetuta due volte.
   - Regole minime (`RegolePasswordPortale`): almeno 8 caratteri, al massimo 128, niente spazi iniziali/finali, diversa dalla partita IVA e dal codice cliente.
   - **Nessun obbligo e nessun suggerimento insistente**: nella finestra si dice solo che c'è la possibilità di scegliere una password personale (decisione di Mirko).
2. **«Password dimenticata?»** nella pagina di accesso (dal 09/12/2026 **spento di base**, vedi §6):
   - il cliente inserisce il codice cliente; il portale manda un **codice temporaneo all'email del cliente in ArcLab** (`Clienti.email`); se il campo ha più indirizzi (separati da ; , spazi o a capo), a tutti;
   - la risposta a video è **sempre la stessa** (senza indirizzo mascherato), anche se il codice cliente non esiste o non ha email, per non rivelare quali codici sono validi; l'indirizzo mascherato resta solo nel registro eventi;
   - codice di 6 cifre (`CodiceOtp`), valido 15 minuti, al massimo 5 tentativi; attesa di 60 secondi tra due invii, al massimo 5 invii l'ora per cliente e 10 per indirizzo IP;
   - invio con la stessa configurazione email già usata dal portale per l'OTP della firma delle Condizioni.
3. **«Ripristina credenziali originali»** per l'operatore MARE.A (accesso superuser del portale): scelto il cliente, si vede se entra con la partita IVA o con una password personale (e da quando); il pulsante annulla la password personale (cancellazione logica) e il cliente torna a entrare con la partita IVA.

## 3. Come funziona
- Finché il cliente non sceglie una password personale vale la **partita IVA**, come oggi.
- Con una password personale attiva, la partita IVA **non vale più** per entrare.
- La password personale si conserva solo come **impronta con sale** (`PasswordHasher` di ASP.NET Core Identity): nessuno può leggerla, neanche MARE.A.
- Si registrano cambi, recuperi e ripristini (cliente, quando, indirizzo IP, browser), senza mai salvare password o codici in chiaro.
- Restano la protezione esistente dai tentativi ripetuti e il confronto a tempo costante. Nel log i campi con «password» o «token» nel nome sono omessi.

## 4. Dati (LaboratorioAI, schema `portale`, migrazione `PasswordPortaleClienti`)
- `PasswordClienti`: IdPasswordCliente, IdClienteArcLab, ImprontaPassword, Origine (cambio/recupero), DataImpostazioneUtc, Annullata, DataAnnullamentoUtc, MotivoAnnullamento (sostituita / ripristino operatore).
- `CodiciRecuperoPassword`: IdCodiceRecuperoPassword, IdClienteArcLab, Sale, ImprontaCodice, DataCreazioneUtc, ScadenzaUtc, Tentativi, Usato, IndirizzoIp.
- `EventiPasswordClienti`: IdEventoPasswordCliente, IdClienteArcLab, CodiceContabilita, Evento, DataUtc, IndirizzoIp, UserAgent, Dettaglio.
- Le entità si usano con `ctx.Set<T>()` (configurazioni in `ConfigurazioniPasswordClienti.cs`), senza DbSet nel contesto.

## 5. File
- Core: `Entita/PasswordClienti.cs`, `Repository/IRepositoryCredenzialiClienti.cs`, `Servizi/RegolePasswordPortale.cs`.
- Dati: `ArcLab/Repository/RepositoryCredenzialiClienti.cs` (codice, P.IVA, email del cliente, sola lettura), `LaboratorioAI/Configurazioni/ConfigurazioniPasswordClienti.cs`.
- Portale: `Servizi/ServizioPasswordPortale.cs`, `Servizi/ServizioAccessoPortale.cs` (verifica della password personale), `Controllers/PasswordController.cs` (`api/password/...`), `Views/Home/Index.cshtml`, `wwwroot/js/portale.js`, `wwwroot/css/portale.css`.
- Test: `RegolePasswordPortaleTest`.

## 6. Funzioni spente di base (decisione di Mirko del 09/12/2026)
Per ora **niente codici via email all'accesso**. Il modello è:
- si entra con **codice cliente + partita IVA**, come prima;
- il cliente può scegliere una **password personale** (pulsante «Password»): da quel momento vale solo quella e la partita IVA no;
- se la dimentica, **telefona o scrive a MARE.A**: l'operatore usa «Ripristina credenziali originali» e il cliente torna a entrare con la partita IVA.

Due funzioni restano nel codice ma sono **spente**. Si riaccendono dal file `appsettings.json` del Portale, sezione `"Portale"`
(oppure in `appsettings.Production.json` del server), mettendo `true` e riavviando il portale:

| Impostazione | Cosa fa se accesa | Di base |
|---|---|---|
| `VerificaBrowserNuovi` | al primo accesso con la partita IVA da un browser nuovo manda un codice all'email del cliente (dal 18/11/2026) | `false` |
| `RecuperoPasswordEmail` | mostra «Password dimenticata?» e il recupero con codice via email (§2.2) | `false` |

Con `RecuperoPasswordEmail` spento:
- nella pagina di accesso, al posto del pulsante, c'è la frase «Hai dimenticato la password? Contatta il laboratorio
  (tel. 0541 830442, info@mare-a.com) e la riportiamo alla partita IVA.»;
- la finestra «Password personale» dice di contattare MARE.A invece del recupero via email;
- gli indirizzi `api/password/recupero/...` rispondono «non attivo».

Restano invariati: l'OTP della firma delle Condizioni Generali, la protezione dai tentativi ripetuti, l'impronta della password,
il registro degli eventi.
