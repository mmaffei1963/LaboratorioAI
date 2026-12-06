> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-consuntivi.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Consuntivo per area — definizione (20/10/2026)

Sostituisce il report Access «Conteggio dei costi e dei ricavi per area» (frontend AZW, form F_PRECONSUNTIVI).

## Fonte dati
- Contabilità analitica AZW: tabella `dati_importati_preconsuntivo` di `AZW_07.accdb` (ricaricata ogni notte dalla macro `mcrAggiornaDBF`), che è la copia di **TESTANA + DETTANA** (query di accodamento fornita da Mirko). Verificato: le somme coincidono al centesimo leggendo TESTANA+DETTANA direttamente.
- Importo con segno: `IMPORTO_SEGNO` (DARE negativo, AVERE positivo).
- Periodo su `DATREG` (data di registrazione).
- Voci da `VOCICOST` (TIPO C/R), centri da `CENTCOST` (in LabAI: `dir.ClassificazioniVoci`, `dir.CentriCosto`).
- In LabAI: nuova tabella `dir.RegistrazioniAnalitiche`, una riga per riga AZW (senza somme), riscritta a ogni importazione AZW (stessa transazione del cruscotto Direzione).

## Verifica con il PDF di settembre 2026 (01/01–30/09/26, stampato il 14/10)
- Coincidono al centesimo: Amministrazione (−87.347,94, contributo 17.469,59 per area), Igiene (−9.131,98 con contributo), Consulenze (54.405,65 con contributo), costi Sicurezza.
- Differenze dovute a registrazioni fatte dopo il 14/10 (dettagli omessi in questa copia).

## Decisioni di Mirko (20/10/2026)
1. Visibile solo ai soci: permesso `consuntivi.consulta`, assegnato una volta al ruolo **Socio** quando nasce il permesso; gli Amministratori lo hanno come tutti i permessi. Menu: Amministrazione → «Consuntivo per area».
2. Risultato dell'amministrazione (centro 03, DARIPAR = S) ripartito **sempre in parti uguali** sulle altre aree (oggi 5).
3. FON (formazione accreditata) **sommata a Formazione** (FOR).
4. DARE e AVERE di una voce in **una riga sola** (netto), con dettaglio delle registrazioni al clic.
5. Tutte le funzioni in più: periodo dal/al scelto (predefinito 1/1 → fine mese scorso), confronto con lo stesso periodo dell'anno prima, andamento mese per mese per area (utile e ricavi), Excel (consuntivo, andamento, registrazioni) e stampa/PDF dal browser.

## Aree (colonne)
Amministrazione (03), Igiene (06), Formazione (FOR + FON), Laboratorio (04), Sicurezza (05), Consulenze (PRY). Un centro nuovo compare come colonna in più (descrizione da CENTCOST) e riceve la sua quota del contributo AMM.

## Calcolo
- Utile area = ricavi + costi (costi negativi).
- Contributo AMM: all'area 03 il suo risultato cambiato di segno; alle altre risultato 03 / numero di altre aree.
- Utile MARE.A = somma degli utili delle aree (uguale con o senza contributo).
- Voce non presente in VOCICOST: costo o ricavo secondo il segno dell'importo.
- Anno prima: stesse date −1 anno.

## Rettifica con i compensi soci ancora da pagare (22/10/2026)
Decisioni di Mirko:
1. Importo = **tutta la differenza ancora da pagare** del prospetto Compensi soci (compreso il debito degli anni prima), non solo il maturato dell'anno. Divisa per area come nel prospetto «Compensi ancora da pagare ai soci, per area» (ripartizione del socio; differenza di Vaccarini → Igiene).
2. Solo per un **anno intero** (dal 1/1 al 31/12 dello stesso anno); con altri periodi compare un avviso.
3. Anno non presente nei compensi soci: nessuna rettifica, con la nota «anno non presente nei compensi soci» (vale anche per l'anno prima del confronto).
- Spunta «Rettifica compensi soci» nei filtri, visibile solo ai soci (permesso `compensisoci.consulta` + e-mail di un socio attivo; in sviluppo anche l'utente di sviluppo). Il consuntivo normale non cambia.
- Righe: compensi soci ancora da pagare (come costo), utile rettificato, contributo AMM dei compensi da pagare (la parte dell'amministrazione divisa in parti uguali sulle altre aree), utile rettificato con contributo AMM, e lo stesso dell'anno prima se presente. Riquadro «Utile MARE.A rettificato». Anche nell'Excel.
- Limite noto: con la differenza intera, il debito che passa da un anno all'altro pesa sia nell'anno sia nell'anno prima del confronto.
- Codice: `MotoreAccessoriAree.DaPagarePerArea` e `MotoreAccessoriAree.Rettifica` (test `RettificaDelConsuntivoConICompensiDaPagare`), `ServizioCompensiSoci.DaPagarePerAreaAsync`, `ConsuntiviController` (parametro `rettifica`). Nessuna migrazione.

## File
- Core: `Direzione/MotoreConsuntivo.cs` (calcolo puro, test `MotoreConsuntivoTest`), entità `RegistrazioneAnalitica` in `Entita/Direzione.cs`.
- Dati: `Direzione/ServizioConsuntivi.cs`; lettura in `ImportatoreAzw.LeggiDirezione`.
- Web: `ConsuntiviController`, `Views/Consuntivi/Index.cshtml`, `_Dettaglio.cshtml`, `wwwroot/js/moduli/consuntivi.js`.

## Stato
- 20/10/2026: realizzato in sviluppo; da fare migrazione `ConsuntiviPerArea`, importazione AZW, prova, pubblicazione.
- 22/10/2026: aggiunta la rettifica con i compensi soci; da provare sul 2025.
