> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-operatori-365-portale.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Portale clienti: accesso operatori con Microsoft 365 e scheda Documenti

Aggiornato 19/11/2026. Stato: realizzati in sviluppo (pacchetti `documenti_portale.tgz` e `operatori365_portale.tgz`), da pubblicare dopo le richieste a Gen.

## Accesso operatori con Microsoft 365 (decisioni di Mirko, 19/11/2026)
- 365 sostituisce il «superuser» (codice MAREA + password condivisa). Per i clienti non cambia niente.
- Pulsante «Accesso personale MARE.A (Microsoft 365)» nella pagina di accesso → login Microsoft → sessione operatore del portale.
- Abilitati: **tutti** gli utenti attivi di LaboratorioAI con almeno un ruolo attivo (nessun permesso dedicato: per l'operatore il portale è sola consultazione).
- Ripristino credenziali del cliente: **tutti gli operatori**; l'evento registra l'e-mail di chi l'ha fatto.
- Vecchio accesso con password: **spento ma riattivabile in emergenza** (si spegne togliendo `Portale:CredenzialeOperatore` dalla configurazione di produzione, si riattiva rimettendola).
- Stessa registrazione Entra ID di LaboratorioAI: sezione `EntraId` copiata dalla Web al Portale; a Gen si chiede l'URI di reindirizzamento `https://portale.mare-a.com/signin-oidc`.
- Tecnica: token della sessione nel frammento `#operatore=…` (mai al server né nei log), cookie Microsoft cancellato al rientro; colonna `portale.SessioniPortale.EmailOperatore` (migrazione `OperatoreMicrosoft365`). In sviluppo accesso come «Utente di sviluppo» senza Microsoft.

## Scheda Documenti (da Palomar, Marea.Entries)
- Tutti i documenti del cliente, filtro predefinito area Laboratorio; area ricavata dal Tipo (Certificato*/Offerta → Laboratorio, HACCP, SICUREZZA → Sicurezza, Attestato → Formazione, PRIVACY, PREVENZIONE LEGIONELLOSI → Legionella, PISCINE, resto → Altro).
- Regole fisse: esclusi i bloccati e i **certificati senza DataFirma**. Documenti caricati dal cliente mostrati, ma dal portale non si carica.
- Filtro esito: tutti / conformi (IsPositivo = 0) / non conformi (= 1). Filtri su tutti i campi.
- Letto/non letto in `portale.LettureDocumenti` (default letto se `DataUltimoDownload` valorizzata); l'operatore non cambia lo stato del cliente.
- File: `Percorso` (cartella, es. `d:\web\upload\4516`) + `NomeFile`, su SRVMAREA; nessuna condivisione di `D:\web`.

## Richieste a Gen (19/11/2026)
1. Entra ID: assegnazione obbligatoria sull'app LaboratorioAI e gruppi Amministratori, Laboratorio, Consulenti, Amministrazione; URI di reindirizzamento del portale.
2. Lettura NTFS su `D:\web\upload` per l'utente del portale in IIS; `db_datareader` su Marea per l'utente SQL del portale.
3. Facoltativo: condivisione in sola lettura di `D:\web` per i test di Mirko.
