> Copia del 06/12/2026 dal Project «Laboratorio_IA» su claude.ai (documento `claude/limiti-normativi-validazione.md`). Le definizioni descrivono le decisioni prese prima di realizzare: dove il codice o `CHANGELOG.md` dicono altro, vale lo stato reale del codice. Importi personali omessi.

# Limiti normativi per la validazione dei Rapporti di Prova — decisioni (aggiornato 16/10/2026)

## Obiettivo
Nella validazione (Da Validare / analisi massiva) dare il massimo di informazione già nell'elenco dei campioni: etichette colorate e frasi brevi, prima di aprire il dettaglio.

## Etichette (decise con Mirko)
- Viola «Da correggere prima dell'invio»: errori tecnici sul RdP (decimali, unità, LOQ, incoerenze tra parametri, date, temperatura, subappalto senza frase, …).
- Rosso «Superamento limiti di legge»: solo limiti normativi di tipo sicurezza, da schede VALIDATE.
- Arancione «Da segnalare al Cliente»: igiene di processo, indicatori, linee guida, riferimenti del Cliente, valori ≥ 80% del limite di legge. Legionella: arancione con il livello raggiunto.
- Grigio «Dati incompleti», Verde «Nessun rilievo».
- Possibili due etichette insieme (es. rosso + viola). Ordinamento: viola, rosso, arancione, grigio, verde.
- Tabella delle eccezioni mirate (parametro/metodo/controllo/cliente) con motivo, autore, data + «Visto» sul singolo RdP.

## Limiti di legge: procedura (Rev. 0 del 16/10/2026, Procedura_limiti_normativi_Rev0.docx)
- Non a mano e non dalla «memoria» dell'AI: l'AI cerca ed estrae dalle fonti ufficiali (EUR-Lex consolidato, Normattiva, GU, Ministero Salute, BUR), propone schede con citazione testuale; un Validatore umano approva. Solo schede validate fanno scattare rosso/arancione.
- Versioni con valida dal/al, mai sovrascritture; campione giudicato col limite vigente alla data di prelievo.
- Sorveglianza automatica settimanale delle fonti → «Da riverificare» → rivalidazione entro 7 giorni lavorativi (deciso 16/10).
- Soglia di attenzione: 80% del limite (deciso 16/10).
- Regola decisionale per la segnalazione interna: valore puntuale, salvo che la norma indichi diversamente (deciso 16/10).
- Accesso internet del server: possibile, come già avviene verso ACCREDIA per i laboratori in subappalto (16/10).
- Codice procedura ed elenco documenti: a cura di Maura (Qualità).
- Validatori: Mirko, Bertozzi, Qualità, Giulia Simoncelli (permesso «Limiti normativi – validazione»); non valida chi ha creato/modificato la riga.

## Perimetro (ArcLab, ultimi 3 anni: 110.873 prove, 122 matrici, 1.886 combinazioni matrice×parametro; 143 = 80%)
1. Legionella acqua sanitaria 18,3% — LG 2015
2. Acque destinate al consumo umano (rete, pozzo, ghiaccio, processo) 15,0% — D.Lgs. 18/2023
3. Molluschi bivalvi/gasteropodi vivi 8,5% — Reg. 2073, 2019/627, 853/2004, 2023/915
4. Alimenti 41,7% — Reg. 2073 per categoria (serve abbinamento matrice→categoria), 2023/915; ~metà prove su parametri senza limite di legge (CBT, muffe, lieviti, pH, aw)
5. Piscine 1,7%; 6. Scarichi 1,4% (dipende dal recapito)
- Superfici e aria 13,0%: nessun limite di legge (solo riferimenti interni/Cliente).
Prima fase proposta: famiglie 1-3 (42% delle prove).

## Prossimo passo
Definizione tecnica della prima fase (tabelle, pagine, ruoli, controlli tecnici viola) da approvare prima di realizzare.
