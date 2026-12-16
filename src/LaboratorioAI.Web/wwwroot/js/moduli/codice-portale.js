// Ricerche — Codice cliente portale (16/12/2026). Ricerca flessibile, scheda con codice e stato del portale,
// invio del codice all'email del cliente, ripristino delle credenziali originali. La password non si vede mai.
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
            r.map(c => `<tr><td>${esc(c.ragioneSociale)}</td><td>${esc(c.comuni)}</td><td>${esc(c.partitaIva)}</td>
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
        const accesso = !s.abilitato ? '<strong style="color:#b00">non può entrare</strong>'
            : s.passwordPersonale ? `con la <strong>password cambiata dal cliente</strong>${s.passwordDal ? ' il ' + new Date(s.passwordDal).toLocaleDateString('it-IT') : ''}`
            : 'con le <strong>credenziali originali</strong> (codice cliente + partita IVA)';
        const email = s.emailMascherate.length === 0
            ? '<p class="sottotesto">Il cliente non ha un\'email valida (non PEC) in ArcLab: non si può inviare il codice. Aggiorna l\'email in ArcLab.</p>'
            : `<p><button type="button" class="pulsante" id="btn-invia">Invia il codice all'email del cliente</button> <span class="sottotesto">a ${esc(s.emailMascherate.join(', '))}</span></p>`;
        el.innerHTML = `
            <h2>${esc(s.ragioneSociale)} ${s.attivo ? '' : '<span style="color:#b00">(non attivo)</span>'}</h2>
            <p style="font-size:1.4rem">Codice cliente: <strong>${esc(s.codiceCliente ?? '—')}</strong></p>
            <p>P.IVA: ${esc(s.partitaIva ?? '—')} · Codice fiscale: ${esc(s.codiceFiscale ?? '—')}</p>
            <p>Portale (${esc(s.urlPortale)}): ${s.abilitato ? 'abilitato' : 'non abilitato'}; entra ${accesso}. La password non si vede mai.</p>
            ${s.motivoNonAbilitato ? `<p class="avviso-sola-lettura">${esc(s.motivoNonAbilitato)}</p>` : ''}
            ${email}
            ${s.passwordPersonale ? '<p><button type="button" class="pulsante pulsante-tenue" id="btn-ripristina">Ripristina credenziali originali</button></p>' : ''}
            <p class="sottotesto" id="msg-scheda"></p>
            <h3>Sedi attive</h3>${sedi}`;
        $('btn-invia')?.addEventListener('click', async () => {
            if (!confirm(`Inviare il codice cliente a ${s.emailMascherate.join(', ')}?`)) return;
            $('btn-invia').disabled = true;
            try { msg($('msg-scheda'), (await post(`/api/codice-portale/${id}/invia`)).messaggio); }
            catch (e) { msg($('msg-scheda'), e.message, true); }
            finally { $('btn-invia').disabled = false; }
        });
        $('btn-ripristina')?.addEventListener('click', async () => {
            if (!confirm(`Ripristinare le credenziali originali di ${s.ragioneSociale}? Il cliente tornerà a entrare con la partita IVA e la sua password personale non varrà più.`)) return;
            try { msg($('msg-scheda'), (await post(`/api/codice-portale/${id}/ripristina`)).messaggio); setTimeout(() => apriScheda(id), 1500); }
            catch (e) { msg($('msg-scheda'), e.message, true); }
        });
        el.scrollIntoView({ behavior: 'smooth' });
    } catch (e) { el.innerHTML = `<p style="color:#b00">${esc(e.message)}</p>`; }
}
