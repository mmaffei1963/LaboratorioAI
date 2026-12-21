# Costo e fatturato per operatore (Direzione)

Definizione approvata da Mirko il 21/12/2026. Pagina `/Direzione/Operatori`, menu Direzione. Solo analisi: AZW è letto
(copie notturne in `dir.*`), mai scritto. In questo file e nel CHANGELOG non si scrivono importi.

## 1. Scopo
Per ogni persona e periodo: costo aziendale, fatturato attribuito, differenza e rapporto ricavi/costo.

## 2. Da dove vengono i dati (analisi del 21/12/2026)
- In AZW il **costo del personale è legato alla VOCE** intestata alla persona (es. CAR, BAC), nella macrocategoria
  «Personale»: stipendi, contributi, ferie, TFR, INAIL, previdenza complementare, welfare, buoni pasto; per collaboratori e
  soci le loro fatture. Per i dipendenti la COMMESSA di queste righe è vuota.
- **Rimborsi auto**: voce RV con la COMMESSA della persona (CARAND, BONLA, …). La tabella Trasferte (Viaggi) di AZW si ferma
  al 2020 e non si usa.
- **Fatturato**: righe di ricavo (voci di tipo R) con la COMMESSA = chi ha svolto il lavoro.
- Serve quindi una tabella che dica che voce e commesse sono la stessa persona: `dir.OperatoriCosti`.

## 3. Tabella delle corrispondenze `dir.OperatoriCosti`
Nome, tipo, voce di costo AZW (una per persona attiva), commesse AZW separate da «;» (una commessa per persona attiva), nota
mostrata come avviso, attiva. Modifica con `direzione.gestisci`, audit prima/dopo, nessuna cancellazione (si disattiva).
Corrispondenze iniziali inserite una sola volta alla pubblicazione (tabella vuota), dall'analisi dei dati 2025.

Tipi: **Consulente** (dipendente o collaboratore con fatturato proprio), **Socio**, **Percentuale**, **Commerciale**,
**Laboratorio**, **Struttura**.

## 4. Regole di calcolo
1. Riga di costo con la voce di una persona → sua, colonna **Personale**. Per i commerciali le righe con «premi e incentivi»
   (anche «incentibi») vanno nella colonna **Provvigioni**: le provvigioni di Carloni passano dalla busta paga, quindi sono già
   nel costo AZW e non si sommano di nuovo.
2. Altrimenti, riga con la commessa di una persona che ha una voce di costo → voce RV = **Rimborsi**, altre voci = **Altre spese**.
   Chi non ha una voce di costo (es. «Fatturato laboratorio») ha solo righe di ricavo: le spese con le sue commesse (es.
   formazione con commessa MIRKO) vanno fra i non attribuiti (Mirko, 21/12/2026). Il fatturato è sempre fatto solo di righe di ricavo.
3. Riga di ricavo con la commessa di una persona → suo **Fatturato**, tranne i commerciali.
4. **Commerciali**: fatturato dei clienti con il loro codice venditore in AZW (codici del modulo Provvigioni, come in
   «Rendimento commerciali»), più il fatturato fuori dal laboratorio (centro ≠ 04) dei clienti delle commesse ArcLab di
   consulenza e formazione di cui sono riferimento, dal mese della prima commessa. Non le commesse delle righe di fattura.
   Il loro fatturato si sovrappone a quello dei consulenti: i totali non si sommano.
   Le provvigioni **maturate** del modulo Provvigioni nel periodo (più il premio annuale, se anno intero) sono mostrate solo
   come confronto: in produzione nessun trimestre è chiuso, quindi non esistono provvigioni «pagate» nel modulo.
5. **Soci** e **percentuale**: costo AZW (fatture, acconti) con avviso «socio → Compensi soci», «percentuale → Spettanze».
   Opzione **costo di competenza**, solo per l'anno intero: al posto della colonna Personale si usa il compenso di Compensi soci
   (totale meno il recupero dall'anno prima) o il maturato delle Spettanze più le docenze a ore dovute; si aggiungono rimborsi e
   altre spese AZW.
6. **Laboratorio**: persone a parte, solo costo. Confronto per area: costo delle persone contro fatturato delle commesse di
   laboratorio (riga «Fatturato laboratorio»: MIRKO, PRE, DARIA, più le commesse delle persone di laboratorio, es. BUSCAG);
   costo complessivo dell'area 04 (tutte le voci) contro il fatturato dell'area 04.
7. **Struttura** (amministrazione: Volponi, Migani): solo costo.
8. **Non attribuito**, in fondo: costi delle voci «Personale» e delle voci RV, AGG, AUT senza persona (es. COM, AUT), per voce;
   ricavi senza commessa o con una commessa senza persona (o di un commerciale), per area e commessa.
9. Avvisi per persona: costo della voce che parte dopo l'inizio del periodo (es. Zatterin, da agosto 2025: ha iniziato
   allora); voce senza registrazioni; nota della tabella. Avvisi generali: voce o commessa su più persone, codici che non
   esistono in AZW.

## 5. Pagina
- Periodo: anno intero, oppure da gennaio alla fine di un mese. Filtro per area (centro di costo). Casella «costo di
  competenza» (solo anno intero).
- Elenco operatori con Personale, Provvigioni, Rimborsi, Altre spese, Costo, Fatturato, Differenza, Ricavi/costo,
  Provvigioni maturate (confronto). Clic su una riga: dettaglio per colonna, voce, conto e area (numero di righe e importo).
- Blocchi Laboratorio e Struttura, righe non attribuite, tabella delle corrispondenze.
- Excel: foglio «Elenco» (tutti i blocchi) e foglio «Dettaglio».
- Permessi: `direzione.consulta` per vedere, `direzione.gestisci` per modificare le corrispondenze.
- Attenzione: ferie, TFR, INAIL e quattordicesima si registrano a fine anno o a trimestre.

## 6. Scheda «Consulenti» (Clienti per servizio), correzioni del 21/12/2026
ANDREA = «Massi Andrea» (non Carloni; non è un consulente). SIMONC = «Simoncelli Giulia (1995)». Nuove: GSIMON «Simoncelli
Giulia (2001)», CARAND «Carloni Andrea» (commerciale, non consulente), GIOELE «Guidi Gioele», SABRIN «Mussoni Sabrina»,
SCHERP «Scherpiani Lorenzo». CHIARA = Prioli Chiara. In produzione una sola volta all'avvio, con audit; i nomi già cambiati a
mano non si toccano.

## 7. Rendimento commerciali: provvigioni non contate due volte (21/12/2026)
Le provvigioni di Carloni pagate in busta paga (righe «premi e incentivi» della voce CAR) sono già nel costo AZW. In
«Rendimento commerciali» si tolgono dallo stipendio; per ogni anno valgono le provvigioni calcolate dal modulo Provvigioni se
quell'anno ha un calcolo (movimenti o premio), altrimenti quelle pagate in busta. Mai tutte e due.
