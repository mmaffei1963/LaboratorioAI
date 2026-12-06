> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-compensi-soci.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Definizione — Compensi soci (Direzione)

Stato: realizzata (21–22/10/2026), da provare in sviluppo.
- Aggiunte il 22/10/2026: rimborsi trasferte da AZW; accessori e maturato non pagato per area.
- Aggiunta il 03/12/2026: situazione mese per mese, previsione di fine anno e rettifica del consuntivo su periodi parziali.

## Scopo
Sostituire il file Excel «Compensi_Soci» con una sezione di LaboratorioAI sotto Direzione:
- calcolo annuale del compenso dovuto a ogni socio;
- confronto con quanto percepito (da AZW);
- riporto della differenza all'anno dopo.

I calcoli restano quelli dell'Excel.

## Accesso
- **«compensisoci.consulta»** (nuovo permesso): i cinque soci (ruolo Socio). Bertozzi NO: vede il Cruscotto ma non questa sezione. La pagina richiede anche un socio attivo collegato all'e-mail dell'utente; in sviluppo l'utente di sviluppo vede come il socio gestore.
- **«compensisoci.gestisci»** (nuovo permesso) + socio «gestore»: solo Mirko. Serve per parametri, percentuali, dati per socio, premi area lab e chiusura anno.
- **Rimborsi spese**: ogni socio inserisce e modifica solo i propri; tutti i soci li vedono in lettura.
- **Trasferte**: tutti i soci le vedono; si modificano in AZW.
- Entrambi i permessi sono in `Permessi.Tutti` e `DatiIniziali.Catalogo()`.

## Tabelle (schema soci)
Tutto è per anno: se una regola cambia, gli anni passati restano com'erano.

1. **Soci**:
   - nome ed e-mail dell'utente;
   - voce AZW dei compensi (MAR, MIR, STE, GIU, DAN);
   - commessa RSPP in AZW (MARCO, STEFAN);
   - nome nelle trasferte AZW (vuoto = nome del socio);
   - gestore, attivo.
2. **Parametri dell'anno**:
   - base a tempo pieno (40 ore/settimana);
   - compenso amministratore annuo, compenso responsabile d'area;
   - assicurazione auto propria, premio;
   - % RSPP, % indennità direzione laboratorio;
   - base laboratorio manuale (facoltativa, con nota obbligatoria);
   - trasferte da AZW sì/no, anno chiuso sì/no.
3. **Percentuali voci per la base laboratorio** (per anno, modificabili da Mirko):
   - partenza: ANA 100%, LEV 100%, LEC 100%, LEG 100%, AMB 100%, ANE 50%, AND 50%, TAR 50%;
   - VFI (filtri legionella) esclusa.
4. **Dati del socio per l'anno**:
   - ore settimanali: base × ore/40 (es. 34 ore = 85%, 20 ore = 50%);
   - mesi da amministratore;
   - responsabile d'area sì/no;
   - % uso auto propria (0–100%);
   - riceve quota RSPP sì/no, riceve indennità laboratorio sì/no;
   - premio, se diverso dal parametro;
   - recupero anno precedente (solo per il primo anno caricato, poi automatico);
   - rettifica del percepito, con nota;
   - ripartizione per area (quota fissa all'amministrazione + percentuali del resto);
   - note.
5. **Premi area laboratorio**: nome, importo ed eventuale socio collegato.
   - Il premio collegato finisce nella colonna indennità del socio, come Daniele nell'Excel.
   - Il totale si sottrae dall'indennità del direttore di laboratorio.
6. **Altri rimborsi spese**: socio, data, categoria, descrizione, importo, km (facoltativo), ricevuta allegata (facoltativa, PDF/foto).
   - Categorie amministrabili da Mirko con **maggiorazione %** per categoria (es. «acquisti esteri senza fattura» +30%).
   - Le trasferte con auto propria NON si inseriscono qui: vengono da AZW.
7. **Trasferte AZW**: copia di lavoro riscritta a ogni importazione AZW.

## Dati da AZW (sola lettura)
- **Quota RSPP**: voce RSP, commessa del socio (MARCO / STEFAN), anno di registrazione. Verificato: 2025 e 2024 tornano esattamente con l'Excel.
- **Base indennità laboratorio**: somma delle voci × percentuale della tabella 3, anno di registrazione, tutti i centri.
  - Con la regola il 2025 non torna con la cifra dell'Excel (importi omessi in questa copia).
  - Per il 2025 si usa la base manuale dell'Excel; dal 2026 la regola.
- **Compensi percepiti**: voci di costo per socio (MAR, MIR, STE, GIU, DAN), anno di registrazione, con dettaglio per mese. Verificato: il 2025 torna per tutti e cinque con il file corretto del 21/10/2026.
- **Rimborsi trasferte**: tabella Viaggi (collegata in AZW_07 ad AZW_07_Dati.accdb) con MEZZI e Operatori_commerciale, come la query «Trasferte» della maschera ConteggioKm.
  - Solo mezzo privato (MEZZI.TipoMezzo = 2, «Privato»).
  - Rimborso = km × costo al km + autostrada + vitto e alloggio + costi diversi.
  - Anno = data della trasferta. Socio abbinato per nome dell'operatore.

## Calcolo (come l'Excel)
- Base = base tempo pieno × ore settimanali / 40
- Amministratore = compenso annuo / 12 × mesi
- Responsabile d'area
- RSPP = % RSPP × fatturato RSP del socio
- Indennità laboratorio = % × base laboratorio − totale premi area lab, al direttore di laboratorio. I premi collegati a un socio vanno nella colonna di quel socio.
- Fisso + accessori = somma delle righe sopra
- TOTALE = fisso + accessori + rimborsi trasferte (AZW) + altri rimborsi (con maggiorazioni) + assicurazione auto × % uso + recupero anno precedente + premio
- Differenza = TOTALE − percepito. Diventa automaticamente il recupero dell'anno dopo.

## Analisi per area (22/10/2026)
- **Ripartizione dei soci** (valori di partenza, modificabili per anno):
  - Maffei: quota fissa all'amministrazione, il resto al Laboratorio (importo nei dati del socio in LabAI);
  - Vaccarini: quota fissa all'amministrazione, il resto al Laboratorio (importo nei dati del socio in LabAI);
  - Sertori: 50% Sicurezza e 50% Formazione;
  - Scaramucci: tutto Sicurezza;
  - Giulini: tutto Igiene (AIS, centro 06).

  La quota fissa diventa una percentuale del compenso maturato dell'anno (totale − recupero − rimborsi).
- **Regole fisse**:
  - indennità di laboratorio e premi dell'area laboratorio → Laboratorio;
  - quota RSPP → Sicurezza (anche per Sertori).
- **Prospetto «Accessori dei soci e marginalità per area»**:
  - fatturato e margine dal consuntivo dell'anno;
  - accessori: indennità, premi area lab, RSPP, responsabile d'area, premio, assicurazione, amministratore;
  - incidenza su fatturato e margine, prima e dopo il contributo dell'amministrazione. La quota all'amministrazione si divide in parti uguali sulle altre aree, come nel consuntivo;
  - rimborsi in colonna a parte.
- **Prospetto «Compensi maturati e non pagati» per area**:
  - maturato non pagato = differenza − recupero: è il costo di competenza dell'anno non ancora pagato; il debito degli anni prima non si riconta;
  - margine rettificato prima e dopo AMM;
  - solo analisi: la contabilità non cambia.
- **Rettifica nel Consuntivo per area**: fatta, anche per periodi parziali (vedi sotto).

## Mese per mese e previsione (03/12/2026)
Decisioni di Mirko del 03/12/2026.
- **Situazione a fine mese** (pagina «Mese per mese e previsione»): maturato, percepito e saldo progressivi dal 1° gennaio, per socio e in totale.
  - Le voci annuali maturano per dodicesimi: base, amministratore, responsabile d'area, assicurazione, premio e premi area laboratorio.
  - RSPP, base laboratorio, rimborsi, trasferte e percepiti vengono da AZW fino a fine mese.
  - Il recupero dell'anno prima conta per intero.
  - Le cifre di chiusura valgono solo per l'anno intero.
- **Previsione di fine anno** (anno in corso): cifre AZW fino al mese in corso, più la stima dei mesi che mancano. Le voci annuali contano per intero. Ci sono due metodi:
  - stagionale: RSPP e voci base laboratorio dei mesi che mancano come gli stessi mesi dell'anno prima;
  - lineare: media dei mesi fatti.
- Per entrambi i metodi:
  - percepito dei mesi che mancano = percepito totale dell'anno prima / 12 per mese;
  - rimborsi e trasferte: solo quelli registrati;
  - rata mensile = (totale previsto − percepito a oggi) / mesi che mancano.
- **Consuntivo per area**: la rettifica «compensi soci ancora da pagare» si fa anche su periodi dal 1° gennaio alla fine di un mese. Usa la situazione a fine di quel mese, confrontata con lo stesso mese dell'anno prima.

## Chiusura dell'anno
«Chiudi anno» salva le cifre AZW usate (RSPP, base laboratorio, percepiti, trasferte) e blocca rimborsi e dati. Mirko può riaprirlo.

## Partenza
- **Anno 2025** (calcolato nel 2026): caricato per controllo dal foglio «2026x2025» del file «Compensi_Soci_2025_corretto_21-10-26.xlsx».
  - Caricati: parametri, ore, mesi, premi area lab.
  - Rimborsi come totale unico per socio, comprese le trasferte (per il 2025 «trasferte da AZW» = no).
  - Recuperi dal foglio «2025x2024».
  - Base laboratorio manuale = cifra dell'Excel.
  - Verifica che i totali tornino.
- **Anno 2026** operativo: recuperi = differenze 2025; trasferte da AZW.
- Nessuno storico prima del 2025.
