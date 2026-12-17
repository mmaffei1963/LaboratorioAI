// Ricerche — Codice cliente portale (16/12/2026). Ricerca flessibile, scheda con il codice, invio del codice all'email
// del cliente. Portale clienti Palomar: lo stato della password e il ripristino non si vedono qui (si chiedono a refertazione).
const $ = id => document.getElementById(id);
const esc = s => (s ?? '').toString().replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

async function api(url, opt) {
    const r = await fetch(url, opt);
    let j = null; try { j = await r.json(); } catch { }
    if (!r.ok) throw new Error(j?.messaggio || `Errore del programma (${r.status}). Il dettaglio è nel log.`);
    return j;
}
const post = url => api(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{}' });
function msg(el, testo, errore) { el.textContent = testo; el.style.color = errore ? '#b00' : ''; }

// ── Ricerca con suggerimenti ──
let timer = null, ultima = 0;
$('cerca').addEventListener('input', () => { clearTimeout(timer); timer = setTimeout(cerca, 250); });
async function cerca() {
    const q = $('cerca').value.trim();
    const n = ++ultima;
    if (q.replace(/[^\p{L}\p{N}]/gu, '').length < 3) { $('risultati').innerHTML = ''; msg($('msg-ricerca'), ''); return; }
    msg($('msg-ricerca'), 'Cerco…');
    try {
        const r = await api('/api/codice-portale/cerca?q=' + encodeURIComponent(q));
        if (n !== ultima) return;
        msg($('msg-ricerca'), r.length === 0 ? 'Nessun cliente trovato.' : r.length >= 20 ? 'Primi 20 risultati: aggiungi una parola per restringere.' : '');
        $('risultati').innerHTML = r.length === 0 ? '' : `<table class="tabella"><thead><tr><th>Ragione sociale</th><th>Comuni</th><th>P.IVA</th><th>Stato</th><th></th></tr></thead><tbody>${
            r.map(c => `<tr><td>${esc(c.ragioneSociale)}</td><td>${esc(c.comuni)}</td><td>${esc(c.partitaIva)}${c.partitaIvaAssente && c.codiceFiscale ? '<br><span class="sottotesto">C.F. ' + esc(c.codiceFiscale) + '</span>' : ''}</td>
                <td>${c.attivo ? 'attivo' : '<span style="color:#b00">non attivo</span>'}</td>
                <td><button type="button" class="pulsante pulsante-tenue" data-id="${c.idCliente}">Apri</button></td></tr>`).join('')
        }</tbody></table>`;
        $('risultati').querySelectorAll('button[data-id]').forEach(b => b.addEventListener('click', () => apriScheda(+b.dataset.id)));
    } catch (e) { if (n === ultima) msg($('msg-ricerca'), e.message, true); }
}

// ── Scheda del cliente (l'apertura va nell'audit) ──
async function apriScheda(id) {
    const el = $('scheda');
    el.style.display = '';
    el.innerHTML = '<p>Carico…</p>';
    try {
        const s = await api('/api/codice-portale/' + id);
        const sedi = s.sediAttive.length === 0 ? '<p class="sottotesto">Nessuna sede attiva.</p>'
            : `<ul>${s.sediAttive.map(x => `<li>${esc(x.nome)}${x.indirizzo ? ' – ' + esc(x.indirizzo) : ''}${x.comune ? ', ' + esc([x.cap, x.comune].filter(Boolean).join(' ')) : ''}${x.provincia ? ' (' + esc(x.provincia) + ')' : ''}</li>`).join('')}</ul>`;
        // 17/12/2026: campo P.IVA vuoto: pulsante spento con la spiegazione.
        const email = s.invioSospeso
            ? `<p><button type="button" class="pulsante" disabled>Invia il codice all'email del cliente</button></p><p class="sottotesto">${esc(s.invioSospeso)}</p>`
            : s.emailMascherate.length === 0
            ? '<p class="sottotesto">Il cliente non ha un\'email valida (non PEC) in ArcLab: non si può inviare il codice. Aggiorna l\'email in ArcLab.</p>'
            : `<p><button type="button" class="pulsante" id="btn-invia">Invia il codice all'email del cliente</button> <span class="sottotesto">a ${esc(s.emailMascherate.join(', '))}</span></p>`;
        el.innerHTML = `
            <h2>${esc(s.ragioneSociale)} ${s.attivo ? '' : '<span style="color:#b00">(non attivo)</span>'}</h2>
            <p style="font-size:1.4rem">Codice cliente: <strong>${esc(s.codiceCliente ?? '—')}</strong></p>
            <p>P.IVA: ${esc(s.partitaIva ?? '—')}${s.invioSospeso ? ' <span style="color:#b00">(vuota)</span>' : ''} · Codice fiscale: <strong>${esc(s.codiceFiscale ?? '—')}</strong></p>
            <p>Portale clienti: ${s.urlPortale ? `<a href="${esc(s.urlPortale)}" target="_blank" rel="noopener">${esc(s.urlPortale)}</a>` : '<span style="color:#b00">indirizzo non impostato</span>'}.
               Password iniziale: ${s.passwordIniziale ? '<strong>' + esc(s.passwordIniziale) + '</strong>' : s.invioSospeso ? '<strong>da verificare con refertazione</strong>' : 'la partita IVA'}.</p>
            <p class="sottotesto">Il ripristino della password del portale Palomar si fa su richiesta del cliente a ${esc(s.rispondiA ?? 'refertazione')}.</p>
            ${s.avviso ? `<p class="avviso-sola-lettura">${esc(s.avviso)}</p>` : ''}
            ${email}
            <p class="sottotesto" id="msg-scheda"></p>
            <h3>Sedi attive</h3>${sedi}`;
        $('btn-invia')?.addEventListener('click', async () => {
            if (!confirm(`Inviare il codice cliente a ${s.emailMascherate.join(', ')}?`)) return;
            $('btn-invia').disabled = true;
            try { msg($('msg-scheda'), (await post(`/api/codice-portale/${id}/invia`)).messaggio); }
            catch (e) { msg($('msg-scheda'), e.message, true); }
            finally { $('btn-invia').disabled = false; }
        });
        el.scrollIntoView({ behavior: 'smooth' });
    } catch (e) { el.innerHTML = `<p style="color:#b00">${esc(e.message)}</p>`; }
}
