// Richieste di analisi ai laboratori esterni (02/12/2026): elenco con filtro e modulo con righe dinamiche.
const $ = id => document.getElementById(id);

async function api(url) {
    const r = await fetch(url, { headers: { 'Accept': 'application/json' } });
    if (!r.ok) {
        let msg = `Errore ${r.status}`;
        try { msg = (await r.json()).messaggio || msg; } catch { /* non JSON */ }
        throw new Error(msg);
    }
    return r.json();
}

// ── Elenco: filtro ───────────────────────────────────────────────
const filtro = $('filtro-richieste');
const tabellaElenco = $('tabella-richieste');
if (filtro && tabellaElenco) {
    const righe = Array.from(tabellaElenco.tBodies[0].rows);
    filtro.addEventListener('input', () => {
        const t = filtro.value.trim().toLowerCase();
        for (const r of righe) r.style.display = t === '' || r.textContent.toLowerCase().includes(t) ? '' : 'none';
    });
}

// ── Modulo ───────────────────────────────────────────────────────
const modulo = $('modulo-richiesta');
if (modulo) {
    const corpo = id => $(id).tBodies[0];

    // Nuova riga copiando la prima (svuotata).
    function nuovaRiga(idTabella, valori = {}) {
        const tb = corpo(idTabella);
        const tr = tb.rows[0].cloneNode(true);
        tr.querySelectorAll('[data-campo]').forEach(i => { i.value = valori[i.dataset.campo] ?? ''; });
        tb.appendChild(tr);
        return tr;
    }

    // Riga vuota da riusare (la prima senza testo), altrimenti nuova.
    function rigaLibera(idTabella, campoChiave) {
        const vuota = Array.from(corpo(idTabella).rows)
            .find(tr => !tr.querySelector(`[data-campo="${campoChiave}"]`).value.trim());
        return vuota ?? nuovaRiga(idTabella);
    }

    function riempi(tr, valori) {
        tr.querySelectorAll('[data-campo]').forEach(i => { if (valori[i.dataset.campo] !== undefined) i.value = valori[i.dataset.campo] ?? ''; });
    }

    // Togli riga (se è l'ultima, la svuota).
    modulo.addEventListener('click', e => {
        const b = e.target.closest('.togli-riga');
        if (!b) return;
        const tr = b.closest('tr');
        if (tr.parentElement.rows.length > 1) tr.remove();
        else tr.querySelectorAll('[data-campo]').forEach(i => { i.value = ''; });
    });

    $('aggiungi-campione').addEventListener('click', () => nuovaRiga('tabella-campioni').querySelector('[data-campo="Protocollo"]').focus());
    $('aggiungi-parametro').addEventListener('click', () => nuovaRiga('tabella-parametri').querySelector('[data-campo="Parametro"]').focus());

    // Lotto ArcLab → campioni, cliente e insediamento.
    $('carica-lotto').addEventListener('click', async () => {
        const esito = $('esito-lotto');
        const cod = $('cod-lotto').value.trim();
        if (!cod) { esito.textContent = 'Scrivi il codice del lotto.'; return; }
        esito.textContent = 'Cerco il lotto in ArcLab…';
        try {
            const campioni = await api('/api/richieste-esterne/lotto?cod=' + encodeURIComponent(cod));
            if (!campioni.length) { esito.textContent = 'Nessun campione trovato per il lotto ' + cod + '.'; return; }
            for (const c of campioni) {
                const gia = Array.from(corpo('tabella-campioni').rows)
                    .some(tr => tr.querySelector('[data-campo="Protocollo"]').value.trim() === c.numeroCampione);
                if (gia) continue;
                riempi(rigaLibera('tabella-campioni', 'Protocollo'), {
                    IdCampioneArcLab: c.idCampione, Protocollo: c.numeroCampione,
                    Denominazione: [c.matrice, c.denominazioneCampione].filter(x => x).join(' – '),
                    DataRicevimento: c.dataRicezione ?? ''
                });
            }
            const primo = campioni[0];
            if (!$('cliente').value.trim() && primo.ragioneSociale) {
                $('id-cliente').value = primo.idCliente ?? '';
                $('cliente').value = primo.ragioneSociale ?? '';
                $('insediamento').value = primo.nomeInsediamento ?? '';
                $('indirizzo-insediamento').value = (primo.indirizzoInsediamento ?? '').replace(/^\s*-\s*|\s*-\s*$/g, '');
            }
            esito.textContent = `Lotto ${cod}: ${campioni.length} ${campioni.length === 1 ? 'campione' : 'campioni'}. Puoi togliere quelli che non servono.`;
        } catch (e) { esito.textContent = e.message; }
    });

    // Catalogo metodi: suggerimenti; scelto un suggerimento, diventa una riga dei parametri.
    const cerca = $('cerca-metodo');
    const elenco = $('elenco-metodi');
    let trovati = [];
    let attesa;
    const etichetta = m => `${m.parametro ?? ''} — ${m.metodo ?? ''}${m.delLaboratorio ? ' ★' : ''} [${m.id}]`;
    cerca.addEventListener('input', () => {
        const scelto = trovati.find(m => etichetta(m) === cerca.value);
        if (scelto) {
            riempi(rigaLibera('tabella-parametri', 'Parametro'),
                { IdMetodoArcLab: scelto.id, Parametro: scelto.parametro ?? '', Metodo: scelto.metodo ?? '', Note: '' });
            cerca.value = '';
            return;
        }
        clearTimeout(attesa);
        const q = cerca.value.trim();
        if (q.length < 2) return;
        attesa = setTimeout(async () => {
            try {
                trovati = await api(`/api/richieste-esterne/metodi?q=${encodeURIComponent(q)}&lab=${$('lab').value}`);
                elenco.innerHTML = '';
                for (const m of trovati) {
                    const o = document.createElement('option');
                    o.value = etichetta(m);
                    elenco.appendChild(o);
                }
            } catch (e) { console.error(e); }
        }, 250);
    });

    // Cambio laboratorio: ripropone l'indirizzo dell'ultima richiesta e mostra le sue e-mail.
    $('lab').addEventListener('change', async () => {
        try {
            const d = await api('/api/richieste-esterne/indirizzo?lab=' + $('lab').value);
            if (d.indirizzo) $('indirizzo-lab').value = d.indirizzo;
            $('destinatari-lab').textContent = 'E-mail del laboratorio: ' +
                (d.destinatari || 'nessuna (si aggiungono in «Invio campioni ai laboratori esterni»)');
        } catch (e) { console.error(e); }
    });

    // Conferma per gli invii; prima dell'invio del modulo, i nomi delle righe diventano Campioni[i].… e Parametri[i].…
    let azioneScelta = null;
    modulo.querySelectorAll('button[type=submit]').forEach(b => b.addEventListener('click', () => { azioneScelta = b; }));
    modulo.addEventListener('submit', e => {
        if (azioneScelta?.dataset.conferma && !confirm(azioneScelta.dataset.conferma)) { e.preventDefault(); return; }
        for (const [idTabella, prefisso] of [['tabella-campioni', 'Campioni'], ['tabella-parametri', 'Parametri']]) {
            Array.from(corpo(idTabella).rows).forEach((tr, i) => {
                tr.querySelectorAll('[data-campo]').forEach(inp => { inp.name = `${prefisso}[${i}].${inp.dataset.campo}`; });
            });
        }
    });
}
