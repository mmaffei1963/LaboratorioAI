# Analisi interne ed esterne: valori reali

Definizione approvata da Mirko il 21/12/2026 (analisi del 21/12/2026 + risposte alle domande). Nessun importo in questo file.

## Perché
ArcLab classifica ogni controllo come esterno o interno e lo fattura tutto con una voce sola: ANE se `Controllo.Esterna` è almeno
0,5, altrimenti ANA. `Esterna` è già la frazione del prezzo di listino dei metodi esterni, ma è salvata una volta e non si aggiorna
(201 dei 519 controlli usati nel 2025 avevano un valore diverso da quello dei loro metodi; 471 controlli attivi l'avevano vuoto).
Un controllo misto finisce quindi tutto da una parte. Il **Consuntivo per area non cambia**: serve una pagina a parte con i valori reali.

## Quota esterna di un controllo
- Quota esterna = prezzo di listino (`metodo.CostoMetodoEuro`) dei metodi con un laboratorio esterno (`rigametodo.IdLabEsterno` ≠ 0,
  anche negativo) ÷ prezzo di tutti i metodi del controllo. Lo sconto di riga non si usa.
- Divisa per laboratorio esterno (quota di ciascuno sul totale del controllo).
- Metodi senza prezzo: la quota si calcola sugli altri; se nessun metodo ha il prezzo, si contano i metodi.
- Tabelle `dir.QuoteEsterneControlli` (una riga per controllo e periodo di validità: ValidaDal/ValidaAl, quota, quota calcolata,
  prezzo di listino totale usato come peso, metodi, metodi senza prezzo, impronta dei metodi, origine Calcolata/Manuale, motivo,
  decaduta) e `dir.QuoteEsterneControlliLab` (quota di ogni laboratorio).
- **Ricalcolo ogni notte** (03:15, con recupero all'avvio se manca quello del giorno; pulsante «Ricalcola adesso da ArcLab»):
  riga nuova da oggi solo se cambiano metodi, laboratori, quota o prezzo totale (oltre l'1 per mille); la precedente si chiude a ieri.
  La prima quota di ogni controllo vale «da sempre» (dal 01/01/2000), così anche i periodi passati hanno una quota.
- **Correzione manuale** (permesso `direzione.gestisci`): percentuale per laboratorio, data da cui vale (non prima dell'inizio della
  quota in vigore), motivo obbligatorio, audit con prima/dopo. Decade da sola quando cambiano i metodi o i loro laboratori (non i
  prezzi): la notte la chiude, la segna «decaduta» e riapre la quota calcolata; la pagina principale lo segnala negli avvisi (90 giorni).
  «Togli la correzione»: la chiude a ieri e rifà il calcolo da oggi.
- Nessuna cancellazione: le righe si chiudono.

## Ricavi
- Voci di analisi = gruppo «Analisi» delle Spettanze consulenti (ANA, ANE, AMB, LEC, LEG, LEV, LEB, LEP, LPR, LBA, AND, ANR; si
  cambia lì). Ricavo di ogni voce = lo stesso del Consuntivo per area (tutte le aree), mostrato voce per voce.
- Ogni riga di fattura di vendita AZW (`dir.VociDocumentiVenditaAzw`) cita i certificati («Rif cert. n. 1416-01-89A25», anche
  Legionella «12000134-04-54A25»). Certificato → campione → lotto → commessa → controllo; quota valida alla **data del certificato**.
  Più certificati nella stessa riga: media pesata sul prezzo di listino del controllo.
- Righe senza certificati che **nominano un laboratorio esterno** (21/12/2026, Mirko: «Rif. rapporto di prova Gruppo CSA n. …»,
  «Epta Nord», «Istituto Italiano dei plastici»…): riga tutta esterna e tutta di quel laboratorio, per tutte le voci di analisi
  (anche AMB). Si riconosce la prima parola significativa del nome del laboratorio ArcLab o del fornitore AZW abbinato, come parola
  intera; se ne compaiono più, vince quello con più parole trovate.
- Le altre righe senza certificati (forfait): **quota media delle righe con certificati della stessa voce nel periodo**,
  segnate «stimato» con il loro peso in %. Voce senza nessuna riga collegata: 100% se è una voce esterna oggi (ANE), altrimenti 0.
- Quota della voce = media delle righe pesata sull'importo, applicata al ricavo del Consuntivo. Le esterne si dividono per laboratorio
  in proporzione; se il laboratorio non si sa → «Laboratorio non determinato».

- **Voci tutte di un laboratorio** (21/12/2026, Mirko): nella tabella degli abbinamenti la colonna «Voci tutte sue» (`VociAzw`)
  indica voci AZW il cui ricavo è tutto esterno e tutto di quel fornitore, senza guardare i certificati. Prima regola:
  **AND (analisi droghe) → Omega** (fornitore 0335, non è in ArcLab). Una voce può stare in un solo abbinamento attivo.

## Costi e margini
- Costi esterni = fatture dei laboratori, voce AZW **EST**, per fornitore (data di registrazione).
- Costi interni = tutti i costi dell'area Laboratorio (04) tranne EST.
- Margine interne, esterne, per laboratorio; confronto con la divisione di oggi (voci del gruppo «Analisi esterne» = esterne, il resto interne).
- **Costo atteso** (confronto con le fatture, per laboratorio e mese): prove esterne dei campioni accettati nel mese (`Lotto.DataRic`)
  × costo del metodo nel listino del laboratorio (`LabEstMetodo.CostoLabEsterno`). Al 21/12/2026 quel listino ha il costo solo per
  pochissime righe: la pagina mostra quante prove sono senza costo.

## Laboratori e fornitori
- `LabEsterno.IdFornitore` in ArcLab è vuoto: tabella `dir.LaboratoriEsterniFornitori` (laboratorio ArcLab facoltativo, codice e nome
  fornitore AZW, da verificare, note, attivo). Laboratori e fornitori collegati (anche a catena) diventano un gruppo solo nella pagina.
- Riempita una volta per nome (parole significative uguali, sigle IZS e ARPAM sciolte), solo con i fornitori della voce EST.
  «Da verificare» se un fornitore va a più laboratori o un laboratorio a più fornitori; i fornitori EST dal 2024 senza laboratorio
  ArcLab entrano senza laboratorio. Casi segnalati: IZS (due laboratori ArcLab e due codici AZW), White Lab (due laboratori ArcLab,
  due codici AZW con L.A.V.), Protex (due laboratori ArcLab), Omega (non è in ArcLab). ALS è in ArcLab ma nessun metodo lo usa.

## Pagina
Menu Direzione → «Analisi interne ed esterne: valori reali» (`/Direzione/AnalisiInterneEsterne`, permesso `direzione.consulta`):
periodo, avvisi, riepilogo, per voce, per laboratorio, fatture e costo atteso per mese, Excel (4 fogli). Pagine collegate «Quote dei
controlli» (ricerca, storico, correzione) e «Laboratori e fornitori» (modifica con `direzione.gestisci`). ArcLab e AZW in sola lettura.

## Verifiche del 21/12/2026 (sola lettura)
- Molte righe ANE non citano certificati ArcLab ma il **rapporto di prova del laboratorio esterno con il suo nome**
  («Rif. rapporto di prova Gruppo CSA n. …», anche EPTA, Sicural, ALS, IZS, Istituto Italiano dei Plastici): ora attribuite dal nome.
- Controlli 4000, 4098, 4091 (Sicural) e 2732 (CSA): verificati metodo per metodo, la configurazione in ArcLab è giusta
  (i metodi senza laboratorio sono nostri; 2732 ha solo metodi CSA). Per 2732 solo 2 campioni del 2025 hanno White Lab sul campione.
- La voce AMB (analisi chimico-ambientali) cita rapporti fuori da ArcLab (es. «250605ALI01S»): quota 0%, tutta stimata.
- Istituto Italiano dei Plastici: fatturato in ANE con il loro rapporto di prova (una riga nel 2024). DM Europe: nessuna riga
  di vendita collegabile.

