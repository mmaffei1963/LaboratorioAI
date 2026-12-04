// Sezione Qualità – strumenti (04/12/2026).
// Elenco: filtri sul lato client (testo, gruppo, collocazione, stato). Scheda: scarico dei rapporti di taratura
// fatti in LaboratorioAI (stessa chiamata dei moduli di taratura, che genera il PDF senza modificare nulla).

const $ = id => document.getElementById(id);

function filtraElenco() {
    const tabella = $('qs-tabella');
    if (!tabella) return;
    const testo = ($('qs-testo').value || '').trim().toLowerCase();
    const gruppo = $('qs-gruppo').value, stato = $('qs-stato').value, coll = $('qs-collocazione').value;
    const parole = testo.split(/\s+/).filter(Boolean);
    let visibili = 0;
    for (const tr of tabella.tBodies[0].rows) {
        const ok = parole.every(p => tr.dataset.cerca.includes(p))
            && (!gruppo || tr.dataset.gruppo === gruppo)
            && (!stato || tr.dataset.stato === stato)
            && (!coll || tr.dataset.collocazione === coll);
        tr.hidden = !ok;
        if (ok) visibili++;
    }
    const tot = tabella.tBodies[0].rows.length;
    $('qs-conteggio').textContent = visibili === tot ? `${tot} strumenti` : `${visibili} di ${tot} strumenti`;
}

function avviaElenco() {
    if (!$('qs-tabella')) return;
    ['qs-testo'].forEach(id => $(id).addEventListener('input', filtraElenco));
    ['qs-gruppo', 'qs-stato', 'qs-collocazione'].forEach(id => $(id).addEventListener('change', filtraElenco));
    document.querySelectorAll('#qs-riepilogo [data-stato]').forEach(b => b.addEventListener('click', () => {
        $('qs-stato').value = b.dataset.stato;
        filtraElenco();
    }));
    filtraElenco();
}

async function scaricaRapporto(pulsante) {
    const testo = pulsante.textContent;
    pulsante.disabled = true; pulsante.textContent = 'Genero…';
    try {
        const r = await fetch(pulsante.dataset.rapporto, {
            method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ formato: 'pdf' })
        });
        if (!r.ok) {
            let msg = `Errore ${r.status}`;
            try { const c = await r.json(); if (c.messaggio) msg = c.messaggio; } catch { }
            throw new Error(msg);
        }
        const blob = await r.blob();
        const m = (r.headers.get('Content-Disposition') || '').match(/filename="?([^";]+)"?/);
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url; a.download = m ? m[1] : 'Rapporto.pdf';
        document.body.appendChild(a); a.click(); a.remove(); URL.revokeObjectURL(url);
    } catch (e) {
        alert(e.message);
    } finally {
        pulsante.disabled = false; pulsante.textContent = testo;
    }
}

// Storico degli interventi: filtro per tipo di intervento (attività), piano ed esito.
function filtraInterventi() {
    const t = $('qs-interventi');
    if (!t) return;
    const att = $('qs-int-attivita').value, piano = $('qs-int-piano').value, esito = $('qs-int-esito').value;
    let n = 0;
    for (const tr of t.tBodies[0].rows) {
        const ok = (!att || tr.dataset.attivita === att) && (!piano || tr.dataset.piano === piano) && (!esito || tr.dataset.esito === esito);
        tr.hidden = !ok;
        if (ok) n++;
    }
    const tot = t.tBodies[0].rows.length;
    $('qs-int-conteggio').textContent = n === tot ? `${tot} interventi` : `${n} di ${tot} interventi`;
}

function avviaScheda() {
    document.querySelectorAll('[data-rapporto]').forEach(b => b.addEventListener('click', () => scaricaRapporto(b)));
    if ($('qs-interventi')) {
        ['qs-int-attivita', 'qs-int-piano', 'qs-int-esito'].forEach(id => $(id).addEventListener('change', filtraInterventi));
        filtraInterventi();
    }
}

// Elenchi stampabili: «tutti» / «nessuno» sui tipi di strumento.
function avviaElenchi() {
    const segna = v => document.querySelectorAll('#el-form input[name="gruppi"]').forEach(c => c.checked = v);
    $('el-tutti-tipi')?.addEventListener('click', e => { e.preventDefault(); segna(true); });
    $('el-nessun-tipo')?.addEventListener('click', e => { e.preventDefault(); segna(false); });
}

avviaElenco();
avviaScheda();
avviaElenchi();
