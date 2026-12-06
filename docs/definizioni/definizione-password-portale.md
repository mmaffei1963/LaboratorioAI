> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-password-portale.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Password del portale clienti — definizione (17/11/2026)

Progetto: permettere al cliente di scegliere una password personale per il Portale clienti al posto della partita IVA, con recupero via email e ripristino da parte di MARE.A. Decisioni di Mirko del 17/11/2026. Stato: **realizzata il 17/11/2026 (pacchetto password_portale.tgz), migrazione `PasswordPortaleClienti` da creare e da provare**.

## 1. Situazione di partenza
- Accesso cliente: **codice cliente** (codice contabilità ArcLab) + **partita IVA** come password, lette da ArcLab in sola lettura (`ServizioAccessoPortale` / `RepositoryPortale.CercaPerAccessoAsync`).
- La partita IVA è un dato pubblico: cambiarla alza la sicurezza dell'area riservata.
- Regola invariante: **nessuna scrittura su ArcLab**. Tutto quello che è nuovo sta nel database LaboratorioAI.

## 2. Cosa si realizza
1. **Cambio password** (pulsante «Password» nell'intestazione, solo sessione cliente): password attuale + nuova password ripetuta due volte.
   - Regole minime (`RegolePasswordPortale`): almeno 8 caratteri, al massimo 128, niente spazi iniziali/finali, diversa dalla partita IVA e dal codice cliente.
   - **Nessun obbligo e nessun suggerimento insistente**: nella finestra si dice solo che c'è la possibilità di scegliere una password personale (decisione di Mirko).
2. **«Password dimenticata?»** nella pagina di accesso:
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
