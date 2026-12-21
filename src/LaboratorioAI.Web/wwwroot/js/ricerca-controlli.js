// 21/12/2026 (definizione-ricerca-controlli-parametri.md): ricerca dei controlli ArcLab attivi anche dai parametri,
// comune a Preventivi, Preventivi consulenza e Proposta controlli. Il server cerca (api/controlli-ricerca); qui si
// chiama il server e si disegna la voce del suggerimento con i parametri trovati evidenziati.

const esc = s => (s ?? '').toString().replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

let ultimaRichiesta = 0;

/** Cerca sul server. Restituisce null se nel frattempo è partita una ricerca più recente (risultato da scartare). */
export async function cercaControlliServer(testo, massimo = 30) {
    const mia = ++ultimaRichiesta;
    const r = await fetch(`/api/controlli-ricerca?q=${encodeURIComponent(testo)}&massimo=${massimo}`, { headers: { Accept: 'application/json' } });
    if (r.status === 401) { location.reload(); return null; }
    if (!r.ok) throw new Error('Ricerca dei controlli non riuscita (ArcLab non raggiungibile?)');
    const dati = await r.json();
    return mia === ultimaRichiesta ? dati : null;
}

/** Testo con i tratti evidenziati (<mark>), al sicuro dall'HTML. */
export function evidenzia(testo, tratti) {
    let html = '', da = 0;
    for (const [inizio, lung] of [...(tratti || [])].sort((a, b) => a[0] - b[0])) {
        if (inizio < da) continue;
        html += esc(testo.slice(da, inizio)) + '<mark>' + esc(testo.slice(inizio, inizio + lung)) + '</mark>';
        da = inizio + lung;
    }
    return html + esc(testo.slice(da));
}

/** HTML della voce: «ID 123 · titolo · matrice · parametri trovati · usato N volte in 2 anni» (+ testo extra). */
export function htmlVoceControllo(r, extra = '') {
    const matrici = r.matrici?.length ? ` · <span class="sottotesto">${esc(r.matrici.join(', '))}${r.altreMatrici ? ` +${r.altreMatrici}` : ''}</span>` : '';
    const cliente = r.titoloCliente && r.titoloCliente.trim().toLowerCase() !== (r.controllo || '').trim().toLowerCase()
        ? `<div class="sottotesto">per il cliente: ${esc(r.titoloCliente)}</div>` : '';
    const parametri = r.parametri?.length
        ? `<div class="sottotesto">parametri: ${r.parametri.map(p => evidenzia(p.testo, p.tratti)).join(' · ')}</div>` : '';
    const uso = r.uso ? ` · <span class="sottotesto">usato ${r.uso} volte in 2 anni</span>` : '';
    return `<strong>ID ${r.id}</strong> — ${esc(r.controllo)}${matrici}${uso}${extra ? ' · ' + extra : ''}${cliente}${parametri}`;
}

/**
 * Collega a un campo di testo i suggerimenti della ricerca (Proposta controlli). Scelto un controllo, il campo diventa
 * «ID — titolo» e parte l'evento change (come con la vecchia tendina). Frecce, Invio ed Esc funzionano da tastiera.
 */
export function collegaRicercaControlli(input) {
    if (!input) return;
    input.removeAttribute('list');
    input.setAttribute('autocomplete', 'off');
    const contenitore = input.parentElement;
    contenitore.classList.add('campo-con-suggerimenti');
    const box = document.createElement('div');
    box.className = 'elenco-suggerimenti nascosto';
    input.insertAdjacentElement('afterend', box);
    let risultati = [], evid = -1, attesa = null;

    const chiudi = () => box.classList.add('nascosto');
    const scegli = r => {
        input.value = `${r.id} — ${r.controllo}`;
        chiudi();
        input.dispatchEvent(new Event('change', { bubbles: true }));
    };
    const segna = i => {
        const voci = box.querySelectorAll('.voce-suggerimento[data-i]');
        voci.forEach(v => v.classList.remove('evidenziata'));
        evid = Math.max(-1, Math.min(i, voci.length - 1));
        if (evid >= 0) { voci[evid].classList.add('evidenziata'); voci[evid].scrollIntoView({ block: 'nearest' }); }
    };
    const cerca = async () => {
        const q = input.value.trim();
        if (!q || /^\d+ — /.test(q)) { chiudi(); return; }
        let dati;
        try { dati = await cercaControlliServer(q); } catch (e) { box.innerHTML = `<div class="voce-suggerimento">${esc(e.message)}</div>`; box.classList.remove('nascosto'); return; }
        if (dati === null) return;
        risultati = dati; evid = -1;
        box.innerHTML = risultati.length
            ? risultati.map((r, i) => `<div class="voce-suggerimento" data-i="${i}">${htmlVoceControllo(r)}</div>`).join('')
            : '<div class="voce-suggerimento">Nessun controllo attivo trovato.</div>';
        box.querySelectorAll('.voce-suggerimento[data-i]').forEach(el =>
            el.addEventListener('mousedown', ev => { ev.preventDefault(); scegli(risultati[+el.dataset.i]); }));
        box.classList.remove('nascosto');
    };
    input.addEventListener('input', () => { clearTimeout(attesa); attesa = setTimeout(cerca, 200); });
    input.addEventListener('blur', () => setTimeout(chiudi, 150));
    input.addEventListener('keydown', e => {
        if (box.classList.contains('nascosto')) return;
        if (e.key === 'ArrowDown') { e.preventDefault(); segna(evid + 1); }
        else if (e.key === 'ArrowUp') { e.preventDefault(); segna(evid - 1); }
        else if (e.key === 'Enter' && evid >= 0) { e.preventDefault(); scegli(risultati[evid]); }
        else if (e.key === 'Escape') chiudi();
    });
}
