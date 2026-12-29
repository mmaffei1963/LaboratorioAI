# Referti dei laboratori esterni — definizione

Approvata da Mirko il 29/12/2026 (analisi e proposta in chat; tappa 1 realizzata lo stesso giorno, solo su LaboratorioAI_Test).
Pagina: **Ciclo analitico › Referti dei lab esterni** (`/RefertiEsterni`), permesso `labesterni.referti`.

## Perché
I laboratori esterni mandano i referti per email. Oggi si cercano a mano nella casella e si confrontano con i campioni spediti.
Serve sapere, per ogni campione inviato, se il referto è arrivato, quale è, se è in ritardo, senza dipendere dalla memoria di qualcuno.

## Regole fisse
- **ArcLab solo in lettura.** Il campione e le prove del laboratorio esterno si leggono da ArcLab; nulla si scrive.
- **Le email non si modificano** (non si spostano, non si segnano come lette). Si legge una copia.
- **Nessuna cancellazione**: un referto si annulla con motivo, chi e quando, con registro attività.
- **Lettura dei PDF senza AI**: sono dati dei clienti. Regole fisse per laboratorio (PdfPig) dalla tappa 2.
  Il modulo «Certificati esterni» (che usa l'AI) resta com'è finché funziona; le regole fisse valgono per i referti nuovi.
- Il **laboratorio si riconosce dal dominio del mittente** (o da un indirizzo preciso), impostato in pagina per ogni laboratorio,
  modificabile senza ripubblicare. Indirizzo preciso prima del dominio; sottodomini compresi; se due laboratori hanno la stessa voce, nessuno vince.
- Ogni PDF si salva con la sua **impronta SHA-256**: stesso file = duplicato, non si salva due volte. I `.p7m` si aprono (anche in base64
  o a più strati) per estrarre il PDF; la firma non viene verificata.
- Archivio dei file: `\\SRVMAREA\marea\LaboratorioAI\RefertiEsterni\aaaa\mm\` (email originale + PDF).
- Le prove non mandano email vere (deviazione di sviluppo). Gli esempi veri stanno in `C:\Sviluppo\Esempi_referti_esterni`,
  fuori dal progetto; nei test solo testi inventati.

## Da dove arrivano le email
- **Produzione (tappa 4)**: casella condivisa `laboratori-esterni@mare-a.com`, alimentata da una regola di Exchange che mette in copia
  nascosta le email dei domini dei laboratori. Lettura con Microsoft Graph (applicazione, `Mail.Read` limitato a quella sola casella con
  RBAC di Exchange). Passaggi per l'amministratore: `docs/RefertiEsterni-Passaggi-Generoso.md`.
  Lettura ogni 15 minuti dalle 7 alle 20 da lunedì a sabato, ogni ora negli altri momenti, più un ricontrollo notturno degli ultimi 14 giorni.
- **Sviluppo**: cartella di file `.eml`/`.msg` (impostazione `RefertiEsterni:Origine = Cartella`, vietata in produzione).
- **A mano**: caricamento di un `.msg`/`.eml` dalla pagina, per i referti arrivati in un'altra casella.

## Tappe
1. **(fatta 29/12/2026)** Tabelle (schema `esterni`), lettura dalla cartella e caricamento a mano, archivio con impronta, riconoscimento
   del laboratorio, elenco dei referti, email senza PDF / mittente non riconosciuto / errori, domini e soglia per laboratorio, annullamento.
2. Abbinamento ai campioni: numero `NNNN/NN` cercato in oggetto, testo e PDF, confermato su ArcLab (campione ricevuto negli ultimi 12 mesi
   e con prove di quel laboratorio). Regole per laboratorio, a partire da EPTA NORD e Sicural. «Certo» o «da confermare».
   Revisioni di un referto (stesso numero di rapporto) → la nuova sostituisce la vecchia.
3. Pagine dei ritardi e dello stato degli invii: soglia = valore del laboratorio, altrimenti `Campione.ConsegnaPrevistaLabEst` di ArcLab, altrimenti 10 giorni.
4. Casella condivisa con Microsoft Graph.
5. Avvisi email: ogni mattina feriale a Davide Bertozzi e refertazione@mare-a.com (referti da abbinare, ritardi); il lunedì un riepilogo a Mirko.
6. (da valutare) Passaggio dei Certificati esterni alle regole fisse.

## Chi la usa
Permesso `labesterni.referti`: Mirko Maffei (Amministratore), Davide Bertozzi (Responsabile, sostituto), tecnici di laboratorio
(Chiara Prioli, Angelica Teodorani e Giulia Simoncelli L tramite «Staff laboratorio»), qualità (Giulia Simoncelli), commerciale (Ludovico Zatterin).
Il permesso va al ruolo solo se il ruolo contiene soltanto queste persone; altrimenti alle persone tramite il ruolo «Referti esterni».

## Dati
- `esterni.MessaggiPosta`: ogni email letta (mittente, oggetto, data, laboratorio, esito, impronta, percorso dell'originale).
- `esterni.Referti`: ogni PDF (laboratorio, file, impronta, firmato, stato, sostituito/originale, annullamento).
- `esterni.AbbinamentiReferti`: referto ↔ campione ArcLab (dalla tappa 2).
- `esterni.LettureCasella`: stato dell'ultima lettura (segnalibro delta di Graph, errori).
- `ContattiLaboratoriEsterni`: in più `DominiMittente` e `GiorniSogliaRitardo`.

## Note
- ALS: in ArcLab è «ALS Italia S.r.l» (attivo, ma senza righe metodo né campioni): non compare finché non ha prove collegate.
