> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/definizione-invio-campioni-lab-esterni.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Invio campioni ai laboratori esterni — definizione e stato

Data: 06/11/2026. Realizzata e installata sul PC di sviluppo. Manca la migrazione `InviiLaboratoriEsterni`.

## Scopo
Quando si spediscono campioni a un laboratorio esterno, si invia per e-mail un Excel con i dati dei campioni. I dati vanno sul certificato del laboratorio esterno, che MARE.A non ricertifica più; per questo il cliente e l'insediamento restano nel file.

## Regole (decise da Mirko)
- **Origine dei dati:** la query Access di MARE.A, tradotta per SQL Server. ArcLab si legge soltanto.
- **Laboratorio:** si sceglie dalla tendina. È preselezionato Centro Ricerche Marine (IdLabEsterno -867474552).
- **Periodo:** filtra la data analisi, cioè data di ricevimento + ritardo analisi.
- **Campioni esclusi:** quelli già certificati.
- **Prove escluse:**
  - già esitate (con un valore o verificate);
  - escluse dal RdP;
  - la riga di servizio.
- **Prove annullate:** in ArcLab non c'è un indicatore, perché le prove annullate vengono cancellate (conferma di Mirko, 06/11/2026). Quindi non compaiono e non serve un filtro.
- **Excel:** colonne Cliente/Insediamento, Lotto/Campione, Denominazione campione, Prova, Rif. bibliografico, Metodo, Data analisi, Temp. prelievo, Data e ora ricevimento, Laboratorio esterno. Una riga per campione e prova; le aliquote uguali diventano una riga sola.
- **E-mail:**
  - destinatari presi dalla tabella `ContattiLaboratoriEsterni`;
  - copia e risposte (Reply-To) a refertazione@mare-a.com;
  - oggetto «MARE.A – Campioni inviati il gg/mm/aaaa»;
  - testo standard, modificabile prima dell'invio.
- **Registro (`InviiLaboratoriEsterni` con le righe):**
  - conserva l'Excel inviato;
  - nell'anteprima segnala i campioni «già inviati»;
  - un invio non riuscito resta registrato e si può ripetere.
- **Permesso:** `labesterni.invio`, che vale anche per la gestione degli indirizzi.

## Da verificare al primo uso
- Che la query trovi gli stessi campioni dell'Access, a parità di periodo e laboratorio.
- L'esclusione delle prove «escluse dal RdP» non c'è nella query Access: se crea differenze nel confronto, decidere se tenerla.
