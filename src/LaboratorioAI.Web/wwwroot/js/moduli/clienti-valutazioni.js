// Clienti per servizio → «Valutazioni specifiche» (21/12/2026, richiesta di Selene;
// docs/definizioni/definizione-valutazioni-specifiche.md). Clienti di Sicurezza e RSPP esterno: ultima valutazione per tipo
// (dai dati o scritta a mano), «compresa nel DVR», «non dovuta», scadenza; riepilogo per anno e tipo; Excel da compilare e
// import con anteprima; tipi con periodicità. Nessuna cancellazione.
import { casellaCliente } from './ricerca-cliente.js';
const $ = id => document.getElementById(id);
const esc = s => (s ?? '').toString().replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const data = d => d ? new Date(d).toLocaleDateString('it-IT') : '';
const dataOra = d => d ? new Date(d).toLocaleString('it-IT', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' }) : '';
const iso = d => d ? d.substring(0, 10) : '';

async function api(url, opt) {
    const r = await fetch(url, opt);
    let j = null; try { j = await r.json(); } catch { }
    if (!r.ok) throw new Error(j?.messaggio || `Errore del programma (${r.status}) alle ${new Date().toLocaleTimeString('it-IT')}: ${url.split('?')[0]}. Il dettaglio è nel log.`);
    return j;
}
const post = (url, dati) => api(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(dati ?? {}) });
function msg(testo, errore) { const el = $('msg-valutazioni'); el.textContent = testo; el.style.color = errore ? '#b00' : ''; }

const COLORE = { 'Scaduta': '#b00', "Scade quest'anno": '#b36b00', 'In regola': '#2e7d32', 'Non dovuta': '#777', 'Senza data': '#555', 'Senza periodicità': '#555' };
const stato = s => `<span style="color:${COLORE[s] || ''}">${esc(s)}</span>`;
const nomeAnno = a => a === null || a === undefined ? 'Da completare' : a === 0 ? 'Già scadute' : String(a);

let ultimo = null;          // ultima risposta dell'elenco
let aperti = new Set();     // clienti con il dettaglio aperto
let anteprima = null;       // modifiche dell'import in attesa di conferma
let avviato = false;
let casella = null;        // 21/12/2026: casella «Cliente» con suggerimenti, come nell'Elenco

function parametri() {
    const p = new URLSearchParams({ mesi: $('v-mesi').value });
    for (const [k, id] of [['consulente', 'v-consulente'], ['idTipo', 'v-tipo'], ['anno', 'v-anno'], ['stato', 'v-stato']])
        if ($(id).value !== '') p.set(k, $(id).value);
    filtroCliente(p);
    return p;
}

// 21/12/2026: filtro Cliente (cliente scelto dai suggerimenti, altrimenti il testo): vale per elenco, riepilogo ed Excel.
function filtroCliente(p) {
    if (casella?.idCliente()) p.set('idCliente', casella.idCliente());
    else if ($('v-testo').value.trim()) p.set('testo', $('v-testo').value.trim());
}

export async function caricaValutazioni() {
    if (!avviato) {
        avviato = true;
        $('btn-v-cerca').addEventListener('click', () => { casella?.chiudi(); cerca().catch(e => msg(e.message, true)); });
        casella = casellaCliente({
            input: $('v-testo'), box: $('v-suggerimenti'),
            parametri: () => `mesi=${$('v-mesi').value}&servizi=${encodeURIComponent('Sicurezza,RSPP esterno')}`,
            cerca: () => cerca().catch(x => msg(x.message, true))
        });
        for (const id of ['v-mesi', 'v-consulente', 'v-tipo', 'v-anno', 'v-stato']) $(id).addEventListener('change', () => cerca().catch(e => msg(e.message, true)));
        $('btn-v-excel').addEventListener('click', e => {
            e.preventDefault();
            const p = new URLSearchParams({ mesi: $('v-mesi').value });
            if ($('v-consulente').value) p.set('consulente', $('v-consulente').value);
            filtroCliente(p);
            location.href = '/ClientiPerServizio/ValutazioniExcel?' + p;
        });
        $('btn-v-anteprima').addEventListener('click', () => mostraAnteprima().catch(e => msg(e.message, true)));
        $('btn-tv-aggiungi').addEventListener('click', () => nuovoTipo());
        $('corpo-valutazioni').addEventListener('click', clicElenco);
        $('v-riepilogo').addEventListener('click', clicRiepilogo);
    }
    await cerca();
}

async function cerca() {
    msg('Caricamento…');
    const j = await api('/api/clienti-servizio/valutazioni?' + parametri());
    ultimo = j;
    riempiFiltri(j);
    disegnaRiepilogo(j);
    disegnaElenco();
    disegnaTipi(j.tipi);
    msg(`Dati dal ${data(j.dal)} (periodo dei servizi).`);
}

function opzioni(sel, valori, prima) {
    const v = sel.value;
    sel.innerHTML = prima + valori.map(([k, t]) => `<option value="${esc(k)}">${esc(t)}</option>`).join('');
    if ([...sel.options].some(o => o.value === v)) sel.value = v;
}

function riempiFiltri(j) {
    opzioni($('v-consulente'), j.consulenti.map(c => [c, c]), '<option value="">tutti</option>');
    opzioni($('v-tipo'), j.tipi.filter(t => t.attivo).map(t => [t.idTipoValutazione, t.nome]), '<option value="">tutti</option>');
    opzioni($('v-stato'), j.stati.map(s => [s, s]), '<option value="">tutti</option>');
    const anno = new Date().getFullYear();
    const anni = new Set(j.riepilogo.anni.filter(a => a !== null && a > 0));
    for (let a = anno; a <= anno + 5; a++) anni.add(a);
    opzioni($('v-anno'), [['0', 'già scadute'], ...[...anni].sort().map(a => [String(a), `nel ${a}`]), ['-1', 'da completare']], '<option value="">tutte</option>');
}

function disegnaRiepilogo(j) {
    const r = j.riepilogo;
    if (!r.anni.length) { $('v-riepilogo').innerHTML = '<p class="sottotesto">Nessuna valutazione con questi filtri.</p>'; return; }
    const chiave = (a, t) => `${a === null ? '' : a}|${t}`;
    const tot = a => r.tipi.reduce((s, t) => s + (r.conteggi[chiave(a, t)] || 0), 0);
    let h = '<table class="tabella"><thead><tr><th>Tipo</th>' + r.anni.map(a => `<th class="numerico">${esc(nomeAnno(a))}</th>`).join('') + '</tr></thead><tbody>';
    for (const t of r.tipi) {
        if (!r.anni.some(a => r.conteggi[chiave(a, t)])) continue;
        const id = j.tipi.find(x => x.nome === t)?.idTipoValutazione ?? '';
        h += `<tr><td>${esc(t)}</td>` + r.anni.map(a => {
            const n = r.conteggi[chiave(a, t)];
            return `<td class="numerico">${n ? `<a href="#" data-anno="${a === null ? -1 : a}" data-tipo="${id}">${n}</a>` : ''}</td>`;
        }).join('') + '</tr>';
    }
    h += '<tr><td><strong>Totale</strong></td>' + r.anni.map(a => `<td class="numerico"><strong>${tot(a) || ''}</strong></td>`).join('') + '</tr></tbody></table>';
    $('v-riepilogo').innerHTML = h;
}

function clicRiepilogo(e) {
    const a = e.target.closest('a[data-anno]');
    if (!a) return;
    e.preventDefault();
    $('v-anno').value = a.dataset.anno;
    $('v-tipo').value = a.dataset.tipo;
    cerca().catch(x => msg(x.message, true));
}

function disegnaElenco() {
    const clienti = ultimo.clienti;
    $('v-conteggio').textContent = `${clienti.length} clienti.`;
    $('corpo-valutazioni').innerHTML = clienti.map(c => {
        const mostrate = c.valutazioni.filter(v => c.inElenco.includes(v.idTipo));
        const testo = mostrate.map(v => `<div><strong>${esc(v.tipo)}</strong>: ${v.data ? data(v.data) : '—'}${v.scadenza ? ' → ' + data(v.scadenza) : ''} ${stato(v.stato)}</div>`).join('');
        return `<tr><td><a href="#" data-cliente="${c.idCliente}">${esc(c.ragioneSociale)}</a> <span class="sottotesto">${esc(c.codiceCliente)}</span></td>
            <td>${esc(c.servizi)}</td><td>${esc(c.consulenti)}</td><td>${data(c.dataDvr)}</td><td>${testo}</td></tr>`
            + (aperti.has(c.idCliente) ? `<tr class="dettaglio"><td colspan="5">${dettaglio(c)}</td></tr>` : '');
    }).join('');
}

function dettaglio(c) {
    const righe = c.valutazioni.map(v => `<tr data-tipo="${v.idTipo}">
        <td>${esc(v.tipo)}</td>
        <td>${v.dataTrovata ? data(v.dataTrovata) + `<div class="sottotesto">${esc(v.fonteTrovata)}</div>` : '—'}</td>
        <td><input type="date" class="v-data" value="${iso(v.dataManuale)}" max="${new Date().toISOString().substring(0, 10)}" /></td>
        <td style="text-align:center">${v.dvr ? '' : `<input type="checkbox" class="v-compresa" ${v.compresaNelDvr ? 'checked' : ''} />`}</td>
        <td style="text-align:center"><input type="checkbox" class="v-nondovuta" ${v.nonDovuta ? 'checked' : ''} /></td>
        <td><input class="v-nota" maxlength="300" value="${esc(v.nota)}" style="width:12rem" /></td>
        <td>${v.data ? data(v.data) + `<div class="sottotesto">${esc(v.fonte)}</div>` : ''}</td>
        <td class="numerico">${v.periodicitaAnni ?? ''}</td>
        <td>${data(v.scadenza)}</td>
        <td>${stato(v.stato)}</td>
        <td class="sottotesto">${v.modificatoDa ? esc(v.modificatoDa) + '<br>' + dataOra(v.modificato) : ''}</td>
        <td><button type="button" class="pulsante pulsante-tenue v-salva">Salva</button></td></tr>`).join('');
    return `<div data-dettaglio="${c.idCliente}">
        <table class="tabella"><thead><tr><th>Tipo</th><th>Trovata nei dati</th><th>Data a mano</th><th>Compresa nel DVR</th><th>Non dovuta</th><th>Nota</th>
        <th>Data usata</th><th>Periodicità</th><th>Scadenza</th><th>Stato</th><th>Ultima modifica</th><th></th></tr></thead><tbody>${righe}</tbody></table>
        <button type="button" class="pulsante v-dvr">Le valutazioni spuntate prendono la data del DVR</button>
        <span class="sottotesto">Salva le spunte «Compresa nel DVR» di tutte le righe del cliente.</span></div>`;
}

async function clicElenco(e) {
    const a = e.target.closest('a[data-cliente]');
    if (a) {
        e.preventDefault();
        const id = Number(a.dataset.cliente);
        aperti.has(id) ? aperti.delete(id) : aperti.add(id);
        disegnaElenco();
        return;
    }
    const box = e.target.closest('[data-dettaglio]');
    if (!box) return;
    const idCliente = Number(box.dataset.dettaglio);
    try {
        if (e.target.classList.contains('v-salva')) {
            const tr = e.target.closest('tr');
            await post('/api/clienti-servizio/valutazioni/salva', {
                idCliente, idTipo: Number(tr.dataset.tipo),
                data: tr.querySelector('.v-data').value || null,
                compresaNelDvr: tr.querySelector('.v-compresa')?.checked ?? false,
                nonDovuta: tr.querySelector('.v-nondovuta').checked,
                nota: tr.querySelector('.v-nota').value
            });
            await cerca();
            msg('Salvato.');
        } else if (e.target.classList.contains('v-dvr')) {
            const idTipi = [...box.querySelectorAll('tr[data-tipo]')].filter(tr => tr.querySelector('.v-compresa')?.checked).map(tr => Number(tr.dataset.tipo));
            const j = await post('/api/clienti-servizio/valutazioni/dvr', { idCliente, idTipi });
            await cerca();
            msg(j.modificate ? `Salvate ${j.modificate} righe: le valutazioni spuntate prendono la data del DVR.` : 'Nessuna modifica.');
        }
    } catch (x) { msg(x.message, true); }
}

// ── Import con anteprima ──
async function mostraAnteprima() {
    const f = $('v-file').files[0];
    if (!f) { msg('Scegli il file Excel compilato.', true); return; }
    const fd = new FormData();
    fd.append('file', f);
    msg('Lettura del file…');
    const j = await api('/api/clienti-servizio/valutazioni/anteprima?mesi=' + $('v-mesi').value, { method: 'POST', body: fd });
    anteprima = j.modifiche;
    const b = (v) => v ? 'sì' : '';
    const cambio = (p, d) => p === d ? esc(d) : `<s>${esc(p)}</s> → <strong>${esc(d)}</strong>`;
    let h = `<h3>Anteprima dell'import: ${j.modifiche.length} modifiche</h3>`;
    if (j.errori.length) h += `<p style="color:#b00">${j.errori.length} righe non importate:</p><ul>${j.errori.slice(0, 100).map(x => `<li>${esc(x)}</li>`).join('')}</ul>`;
    if (j.modifiche.length) {
        h += '<div class="tabella-scorrevole" style="max-height:24rem"><table class="tabella"><thead><tr><th>Riga</th><th>Cliente</th><th>Tipo</th><th>Data a mano</th><th>Compresa nel DVR</th><th>Non dovuta</th><th>Nota</th></tr></thead><tbody>'
            + j.modifiche.map(m => `<tr><td>${m.riga}</td><td>${esc(m.cliente)}</td><td>${esc(m.tipo)}</td>
                <td>${cambio(data(m.dataPrima), data(m.data))}</td><td>${cambio(b(m.compresaPrima), b(m.compresa))}</td>
                <td>${cambio(b(m.nonDovutaPrima), b(m.nonDovuta))}</td><td>${cambio(m.notaPrima ?? '', m.nota ?? '')}</td></tr>`).join('')
            + '</tbody></table></div>'
            + `<button type="button" class="pulsante" id="btn-v-importa">Salva le ${j.modifiche.length} modifiche</button> `;
    }
    h += '<button type="button" class="pulsante pulsante-tenue" id="btn-v-annulla">Chiudi</button>';
    $('v-import').innerHTML = h;
    $('v-import').style.display = '';
    msg(j.modifiche.length ? 'Controlla le modifiche, poi salva.' : 'Nessuna modifica da salvare.');
    $('btn-v-annulla').addEventListener('click', () => { $('v-import').style.display = 'none'; anteprima = null; });
    $('btn-v-importa')?.addEventListener('click', async () => {
        try {
            const r = await post('/api/clienti-servizio/valutazioni/importa?mesi=' + $('v-mesi').value, anteprima);
            $('v-import').innerHTML = `<p>Salvate ${r.salvate} modifiche.</p>` + (r.errori.length ? `<ul>${r.errori.map(x => `<li>${esc(x)}</li>`).join('')}</ul>` : '');
            anteprima = null;
            $('v-file').value = '';
            await cerca();
        } catch (x) { msg(x.message, true); }
    });
}

// ── Tipi ──
function rigaTipo(t) {
    const id = t?.idTipoValutazione ?? '';
    return `<tr data-id="${id}" style="${t && !t.attivo ? 'opacity:.5' : ''}">
        <td><input class="tv-nome" maxlength="100" value="${esc(t?.nome)}" style="width:16rem" /></td>
        <td><input class="tv-per" type="number" min="1" max="20" value="${t?.periodicitaAnni ?? ''}" style="width:4rem" /></td>
        <td><input class="tv-parole" maxlength="300" value="${esc(t?.parole)}" style="width:14rem" /></td>
        <td><input class="tv-inc" type="number" min="1" value="${t?.idTipoIncaricoArcLab ?? ''}" style="width:5rem" /></td>
        <td style="text-align:center"><input class="tv-dvr" type="checkbox" ${t?.dvr ? 'checked' : ''} /></td>
        <td><input class="tv-ordine" type="number" value="${t?.ordine ?? ''}" style="width:4rem" /></td>
        <td class="sottotesto">${t?.modificatoDa ? esc(t.modificatoDa) + '<br>' + dataOra(t.modificato) : ''}</td>
        <td><button type="button" class="pulsante pulsante-tenue tv-salva">Salva</button>
            ${t ? `<button type="button" class="pulsante pulsante-tenue tv-attivo">${t.attivo ? 'Disattiva' : 'Riattiva'}</button>` : ''}</td></tr>`;
}

let tipiAgganciati = false;
function disegnaTipi(tipi) {
    $('corpo-tipi-valutazione').innerHTML = tipi.map(rigaTipo).join('');
    if (tipiAgganciati) return;
    tipiAgganciati = true;
    $('corpo-tipi-valutazione').addEventListener('click', async e => {
        const tr = e.target.closest('tr');
        if (!tr) return;
        const id = tr.dataset.id;
        try {
            if (e.target.classList.contains('tv-salva')) {
                const num = s => tr.querySelector(s).value === '' ? null : Number(tr.querySelector(s).value);
                await post('/api/clienti-servizio/valutazioni/tipi' + (id ? '?id=' + id : ''), {
                    nome: tr.querySelector('.tv-nome').value, periodicitaAnni: num('.tv-per'), parole: tr.querySelector('.tv-parole').value,
                    idTipoIncaricoArcLab: num('.tv-inc'), dvr: tr.querySelector('.tv-dvr').checked, ordine: num('.tv-ordine')
                });
                await cerca();
                msg('Tipo salvato.');
            } else if (e.target.classList.contains('tv-attivo')) {
                const attivo = e.target.textContent === 'Riattiva';
                await api(`/api/clienti-servizio/valutazioni/tipi/${id}/attivo?attivo=${attivo}`, { method: 'POST' });
                await cerca();
                msg(attivo ? 'Tipo riattivato.' : 'Tipo disattivato.');
            }
        } catch (x) { msg(x.message, true); }
    });
}

function nuovoTipo() {
    $('corpo-tipi-valutazione').insertAdjacentHTML('beforeend', rigaTipo(null));
}
