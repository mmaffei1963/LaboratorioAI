# Referti dei laboratori esterni — passaggi per l'amministratore di Microsoft 365

*Da inoltrare a Generoso (29/12/2026). Nessuna password va scritta in questo documento né mandata per email.*

## Cosa serve e perché
LaboratorioAI deve **leggere** (solo leggere) le email con i referti che arrivano dai laboratori esterni.
Per non dargli accesso a tutta la posta aziendale chiediamo:
1. una **casella condivisa** dedicata;
2. una **regola di Exchange** che ci metta una copia delle email dei laboratori;
3. una **registrazione dell'app** in Entra ID che possa leggere **solo quella casella**.

LaboratorioAI non invia email da questa casella, non sposta né cancella messaggi e non li segna come letti.

## 1. Casella condivisa
- Interfaccia di amministrazione di Exchange › Destinatari › Cassette postali › **Aggiungi una cassetta postale condivisa**.
- Nome: `Laboratori esterni`; indirizzo: **`laboratori-esterni@mare-a.com`**.
- Membri (per vederla in Outlook): Mirko Maffei, Davide Bertozzi. Non serve licenza.

## 2. Regola di copia (flusso di posta)
- Exchange › Flusso di posta › Regole › **Aggiungi una regola** › «Crea una nuova regola».
- Nome: `Copia referti laboratori esterni`.
- Applica se: **Il mittente** › *il dominio è* → i domini dei laboratori (elenco che manda Mirko, es. `eptanord.it`, `sicural.it` …).
- Esegui: **Aggiungi destinatari** › *nella casella Ccn* → `laboratori-esterni@mare-a.com`.
- Lasciare attiva «Arresta l'elaborazione di altre regole» **disattivata**. Le email continuano ad arrivare anche ai destinatari originali.
- Quando Mirko manda un dominio nuovo, va aggiunto qui.

## 3. Registrazione dell'app (Entra ID)
1. Entra ID › Registrazioni app › **Nuova registrazione**: nome `LaboratorioAI - Referti esterni`, solo questo tenant, nessun URI di reindirizzamento.
2. Annotare: **ID applicazione (client)**, **ID directory (tenant)** e, da «Applicazioni aziendali», l'**ID oggetto** dell'app aziendale
   (attenzione: è l'ID dell'*applicazione aziendale*, non quello della registrazione).
3. Certificati e segreti › **Nuovo segreto client**, scadenza **12 mesi**. Il valore si vede una volta sola:
   **non mandarlo per email né in chat**; lo inserisce Mirko direttamente sul server (o lo si inserisce insieme, a voce o di persona).
4. **Non aggiungere** permessi `Mail.Read` / `Mail.*` in «Autorizzazioni API»: i permessi Entra si sommano a quelli di Exchange e
   darebbero accesso a tutte le caselle. L'accesso si dà solo con il punto 4.

## 4. Permesso limitato alla sola casella (RBAC per le applicazioni di Exchange Online)
In PowerShell, con il modulo ExchangeOnlineManagement e un account amministratore:
```powershell
Connect-ExchangeOnline

# Collega l'app a Exchange (AppId = ID applicazione client; ObjectId = ID oggetto dell'applicazione aziendale)
New-ServicePrincipal -AppId <ID-client> -ObjectId <ID-oggetto-app-aziendale> -DisplayName "LaboratorioAI - Referti esterni"

# Ambito: solo la casella condivisa
New-ManagementScope -Name "Solo casella laboratori esterni" -RecipientRestrictionFilter "PrimarySmtpAddress -eq 'laboratori-esterni@mare-a.com'"

# Permesso di sola lettura della posta, limitato a quell'ambito
New-ManagementRoleAssignment -App <ID-client> -Role "Application Mail.Read" -CustomResourceScope "Solo casella laboratori esterni"
```

## 5. Verifica
```powershell
# Deve dare InScope = True
Test-ServicePrincipalAuthorization -Identity <ID-client> -Resource laboratori-esterni@mare-a.com
# Deve dare InScope = False (una casella qualsiasi diversa)
Test-ServicePrincipalAuthorization -Identity <ID-client> -Resource <un'altra casella>@mare-a.com
```
Il permesso può impiegare **fino a 2 ore** per essere attivo.

## Cosa mandare a Mirko
- ID applicazione (client) e ID directory (tenant) — non sono segreti;
- conferma che la verifica del punto 5 dà True / False;
- data di scadenza del segreto client (andrà rinnovato prima della scadenza).
