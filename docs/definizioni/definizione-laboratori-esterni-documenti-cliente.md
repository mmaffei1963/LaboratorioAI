# Laboratori esterni: mai il nome nei documenti per il cliente, e solo laboratori usabili — definizione (10/12/2026)

Richiesta di Zatterin, decisioni di Mirko del 10/12/2026. Vale per proposte controlli, preventivi analisi, offerte del
portale, ordini di accettazione (anche privati), contratti di consulenza, richieste e invii ai laboratori esterni.
ArcLab si legge e basta: Attivo, Frase e nomi si cambiano in ArcLab da chi lo gestisce.

## 1. Mai il nome del laboratorio esterno per il cliente
- Dove il cliente vede una prova in subappalto ci sono solo il simbolo **§** (o §1, §2… se i laboratori sono più d'uno)
  e la nota.
- **Nota** = la **Frase** del laboratorio in ArcLab, esattamente com'è, più il testo fisso
  «– prova non accreditata dal nostro Laboratorio». Esempio: «§ prova in subappalto, presso laboratorio n° 13 elenco
  regionale laboratori Veneto – prova non accreditata dal nostro Laboratorio».
  - Si usa la Frase **attuale** di ArcLab, anche per righe salvate prima con una frase vecchia o vuota.
  - Il numero ACCREDIA non si aggiunge; non si compone altro testo.
  - Niente più ripiego «laboratorio esterno qualificato» né nome del laboratorio quando la Frase manca: un laboratorio
    senza Frase non si può usare (punto 2).
- Mai «accreditato MARE.A» per una prova in subappalto.
- **Pulizia automatica** dei nomi da titoli dei controlli, metodi, riferimenti e note in tutti i documenti per il cliente.
  Esempio: «Acque di piscina Vasca 2 (nostro + EPTA)» diventa «Acque di piscina Vasca 2 (nostro)».
  - Il nome si cerca a parola intera, con maiuscole e minuscole indifferenti, partendo dai nomi di ArcLab
    (es. «EPTA NORD Srl n 0282» → EPTA NORD, EPTANORD, EPTA; «Gruppo C.S.A.» → C.S.A., CSA) e dalle parole chiave
    della pagina «Sigle laboratori esterni».
  - Le parole che contengono la sigla ma non sono il laboratorio restano (Eptacloro, SEPTA).
  - Le parole comuni da sole restano (marine, centro, white…).
  - Non restano «( + )», «+ )», parentesi vuote o doppi spazi.
- **Righe in subappalto** (Mirko, 10/12/2026, prima della pubblicazione): dal titolo e dal metodo si tolgono anche
  «accreditata», «accreditato», «accreditate», «accreditati», «accr.», «accred.» (anche precedute da «non»), con la stessa
  pulizia di spazi e parentesi. L'unica indicazione di accreditamento per il subappalto è la nota § con la Frase.
  Es. 3426 «Acqua (Torbidità Accreditata Epta)» → «Acqua (Torbidità)».
  - Il titolo di un controllo è «in subappalto» se ha almeno una prova di un laboratorio esterno; un metodo se è esterno.
  - Le righe nostre restano come sono; parole come «accreditamento» non si toccano.
- Nel preventivo un **avviso all'operatore** dice dove c'è un nome (titolo, metodo, note) e quali laboratori non sono usabili.
- I 105 controlli attivi di ArcLab con un nome di laboratorio nel titolo (estratti il 10/12/2026) sono in
  `docs/Controlli_ArcLab_con_nome_laboratorio.xlsx`, da rinominare in ArcLab.
- Il nome resta nei documenti che vanno **al laboratorio** (richieste e invii) e nelle pagine interne.

## 2. Laboratorio usabile in subappalto = Attivo e Frase
- In ArcLab il laboratorio deve essere **Attivo** e avere la **Frase** non vuota.
- Messaggi:
  - «Laboratorio esterno non attivo in ArcLab»;
  - «Laboratorio non qualificato: manca la Frase in ArcLab».
- Un laboratorio non usabile si vede, con il motivo, ma **non si sceglie**:
  - nelle proposte controlli;
  - nei preventivi analisi;
  - nei contratti di consulenza;
  - nelle richieste a laboratori esterni;
  - negli invii di campioni.
- **Documenti esistenti** con un laboratorio non usabile si aprono e si modificano, ma **non si inviano**:
  - proposta: non si approva;
  - preventivo: non si segna inviato o accettato, e l'offerta esce «BOZZA»;
  - offerta del portale: non si approva;
  - contratto: non si segna inviato o accettato;
  - richiesta e invio al laboratorio: non partono.
- L'elenco con Attivo, Frase e «Usabile in subappalto» è nella pagina **Sigle laboratori esterni**.

## 3. Come è realizzato
- Un unico componente in Core: `LaboratoriEsterniPerCliente` con `RegolaLaboratorioSubappalto` e `LaboratoriNeiDocumenti`
  (`src/LaboratorioAI.Core/Offerte/LaboratoriEsterniPerCliente.cs`).
- I dati di ArcLab arrivano da `IFonteLaboratoriPerCliente`. Tutti i generatori di documenti per il cliente ricevono il
  componente come parametro obbligatorio.
- Test: `LaboratoriEsterniPerClienteTest` (regola, nota, parole, pulizia con i casi difficili) e
  `DocumentiSenzaNomeLaboratorioTest`. Il secondo genera i documenti veri e fallisce se il nome arriva al cliente:
  - offerta Word e PDF;
  - pagina e PDF del portale;
  - ordine Word e PDF;
  - ordine privati;
  - contratto.
