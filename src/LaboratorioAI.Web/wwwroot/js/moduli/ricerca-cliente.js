// Casella «Cliente» con suggerimenti per Clienti per servizio (21/12/2026; prima solo nella scheda Elenco, dal 16/12/2026).
// Stesso motore di «Codice cliente portale»: parole parziali in qualunque ordine, ragione sociale, sede, comune, P.IVA, C.F., codice.
// Suggerimenti dopo 3 caratteri (massimo 20). Scegliendo un suggerimento si filtra quel cliente; premendo Invio o «Cerca» senza
// sceglierne uno il filtro vale come testo.
const esc = s => (s ?? '').toString().replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
// Il C.F. si mostra quando è diverso dalla P.IVA (associazioni e A.S.D. con P.IVA «99999999999»).
const cfDiverso = x => !!x.codiceFiscale && x.codiceFiscale !== (x.partitaIva || '').trim().toUpperCase();

/**
 * @param {object} o
 * @param {HTMLInputElement} o.input casella di testo
 * @param {HTMLElement} o.box riquadro dei suggerimenti (posizionato sotto la casella)
 * @param {() => string} o.parametri parametri dell'indirizzo dei suggerimenti (es. «mesi=24&servizi=Sicurezza»)
 * @param {() => void} o.cerca ricarica l'elenco (dopo una scelta o con Invio)
 * @param {string} [o.url] indirizzo dei suggerimenti (30/12/2026; predefinito quello di Clienti per servizio)
 * @returns {{ idCliente: () => (string|null), chiudi: () => void }}
 */
export function casellaCliente({ input, box, parametri, cerca, url = '/api/clienti-servizio/clienti' }) {
    let scelto = null, timer = null, n = 0;
    // 21/12/2026: se la pagina è di una versione diversa e il riquadro manca, Invio filtra lo stesso (niente suggerimenti).
    if (!box) console.warn('Casella Cliente senza riquadro dei suggerimenti: ricarica la pagina (Ctrl+F5) o riavvia LaboratorioAI.');
    const chiudi = () => { if (box) box.style.display = 'none'; n++; };

    async function suggerisci() {
        if (!box) return;
        const q = input.value.trim(), mio = ++n;
        if (q.replace(/[^\p{L}\p{N}]/gu, '').length < 3) { box.style.display = 'none'; return; }
        try {
            const r = await fetch(`${url}?${parametri()}&q=${encodeURIComponent(q)}`).then(x => x.ok ? x.json() : []);
            if (mio !== n) return;
            if (!r.length) { box.style.display = 'none'; return; }
            box.innerHTML = r.map(c => `<div class="sugg" data-id="${c.idCliente}" data-nome="${esc(c.ragioneSociale)}" style="padding:.25rem .4rem;cursor:pointer">
                <strong>${esc(c.ragioneSociale)}</strong> <span class="sottotesto">${esc(c.codiceCliente || '')}${cfDiverso(c) ? ' · C.F. ' + esc(c.codiceFiscale) : ''}${c.comuni ? ' · ' + esc(c.comuni) : ''}</span></div>`).join('')
                + `<div class="sottotesto" style="padding:.25rem .4rem">${r.length >= 20 ? 'Primi 20. ' : ''}Oppure premi Invio o «Cerca» per tutti i clienti con queste parole.</div>`;
            box.querySelectorAll('.sugg').forEach(d => {
                d.addEventListener('mouseenter', () => d.style.background = '#eef3fb');
                d.addEventListener('mouseleave', () => d.style.background = '');
                d.addEventListener('mousedown', ev => {
                    ev.preventDefault();
                    scelto = d.dataset.id;
                    input.value = d.dataset.nome;
                    chiudi();
                    cerca();
                });
            });
            box.style.display = '';
        } catch { box.style.display = 'none'; }
    }

    input.addEventListener('input', () => {
        scelto = null;
        clearTimeout(timer);
        timer = setTimeout(suggerisci, 250);
    });
    input.addEventListener('blur', () => setTimeout(chiudi, 200));
    input.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); chiudi(); cerca(); } });
    // La «x» della casella (type=search) svuota: si torna a tutti i clienti.
    input.addEventListener('search', () => { if (input.value === '') { scelto = null; chiudi(); cerca(); } });
    return { idCliente: () => scelto, chiudi };
}
