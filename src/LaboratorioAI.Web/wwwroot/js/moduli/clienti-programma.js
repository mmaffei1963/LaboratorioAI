// Clienti per servizio → «Programma attività» (22/12/2026, richiesta di Lara Ergascov con Laura Bonci, approvata da Mirko;
// docs/definizioni/definizione-clienti-per-servizio.md §11). Ciclo ArcLab dell'anno (data prevista = inizio + durata della
// commessa, stato da ArcLab, sola lettura), attività scritte qui, contratto (sopralluoghi, riunione periodica, prova di
// evacuazione), numero lavoratori e contatti. In rosso = da fare con il mese passato. Nessuna cancellazione: si annulla o disattiva.
import { casellaCliente } from './ricerca-cliente.js';
const $ = id => document.getElementById(id);
const esc = s => (s ?? '').toString().replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const data = d => d ? new Date(d).toLocaleDateString('it-IT') : '';
const iso = d => d ? d.substring(0, 10) : '';
const MESI = ['gennaio', 'febbraio', 'marzo', 'aprile', 'maggio', 'giugno', 'luglio', 'agosto', 'settembre', 'ottobre', 'novembre', 'dicembre'];
const nomeMese = m => m ? MESI[m - 1] : '';
const MACRO = ['Legionella', 'Piscine', 'Formazione', 'Sicurezza', 'RSPP esterno', 'HACCP', 'Privacy', 'Ambiente'];
const ROSSO = '#b00';
const PAGINA = 150;

async function api(url, opt) {
    const r = await fetch(url, opt);
    let j = null; try { j = await r.json(); } catch { }
    if (!r.ok) throw new Error(j?.messaggio || `Errore del programma (${r.status}) alle ${new Date().toLocaleTimeString('it-IT')}: ${url.split('?')[0]}. Il dettaglio è nel log.`);
    return j;
}
const post = (url, dati) => api(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(dati ?? {}) });
function msg(testo, errore) { const el = $('msg-programma'); el.textContent = testo; el.style.color = errore ? ROSSO : ''; }

let ultimo = null;           // ultima risposta
let mostrate = PAGINA;
let aperte = new Set();      // righe con il dettaglio aperto («idCliente|servizio»)
let schede = new Map();      // idCliente → scheda (lavoratori, contatti, sedi)
let avviato = false;
let casella = null;
const chiave = r => `${r.idCliente}|${r.servizio}`;

function parametri() {
    const p = new URLSearchParams({ anno: $('p-anno').value || new Date().getFullYear(), mesi: $('p-mesi').value });
    for (const [k, id] of [['servizi', 'p-servizio'], ['consulente', 'p-consulente'], ['responsabile', 'p-responsabile'], ['stato', 'p-stato'], ['mese', 'p-mese']])
        if ($(id).value !== '') p.set(k, $(id).value);
    if (casella?.idCliente()) p.set('idCliente', casella.idCliente());
    else if ($('p-testo').value.trim()) p.set('testo', $('p-testo').value.trim());
    return p;
}

export async function caricaProgramma() {
    if (!avviato) {
        avviato = true;
        const anno = new Date().getFullYear();
        $('p-anno').innerHTML = [anno - 1, anno, anno + 1].map(a => `<option${a === anno ? ' selected' : ''}>${a}</option>`).join('');
        $('p-servizio').innerHTML += MACRO.map(m => `<option>${m}</option>`).join('');
        $('p-mese').innerHTML += MESI.map((m, i) => `<option value="${i + 1}">${m}</option>`).join('');
        casella = casellaCliente({
            input: $('p-testo'), box: $('p-suggerimenti'), parametri: () => `mesi=${$('p-mesi').value}`,
            cerca: () => cerca().catch(x => msg(x.message, true))
        });
        $('btn-p-cerca').addEventListener('click', () => { casella?.chiudi(); cerca().catch(e => msg(e.message, true)); });
        for (const id of ['p-anno', 'p-mesi', 'p-servizio', 'p-consulente', 'p-responsabile', 'p-stato', 'p-mese'])
            $(id).addEventListener('change', () => cerca().catch(e => msg(e.message, true)));
        $('btn-p-crea').addEventListener('click', () => crea().catch(e => msg(e.message, true)));
        $('btn-p-altri').addEventListener('click', () => { mostrate += PAGINA; disegna(); });
        $('corpo-programma').addEventListener('click', e => clic(e).catch(x => msg(x.message, true)));
    }
    await cerca();
}

async function cerca() {
    msg('Caricamento…');
    const j = await api('/api/clienti-servizio/programma?' + parametri());
    ultimo = j;
    mostrate = PAGINA;
    opzioni($('p-consulente'), j.consulenti);
    opzioni($('p-responsabile'), j.responsabili);
    const c = j.contatori;
    $('p-riepilogo').innerHTML = `${c.clienti} clienti, ${c.righe} righe cliente × servizio. Attività: ${c.attivitaDaFare} da fare`
        + (c.attivitaInRitardo ? ` (<span style="color:${ROSSO}">${c.attivitaInRitardo} in ritardo</span>)` : '') + `, ${c.attivitaSvolte} svolte. `
        + `Cicli ArcLab dell'anno: ${c.cicliDaFare} da fare` + (c.cicliInRitardo ? ` (<span style="color:${ROSSO}">${c.cicliInRitardo} in ritardo</span>)` : '')
        + `, ${c.cicliDaFatturare} chiusi da fatturare. ${c.senzaImpostazioni} righe senza contratto compilato.`;
    msg(j.cicliLetti ? `Cicli letti da ArcLab il ${new Date(j.cicliLetti).toLocaleString('it-IT')}. Servizi dal ${data(j.dal)}.`
        : 'I cicli ArcLab non sono ancora stati letti: arrivano con l\'aggiornamento notturno.');
    disegna();
    $('p-n-verificare').textContent = `(${j.daVerificare.length})`;
    $('corpo-verificare').innerHTML = j.daVerificare.map(v => `<tr><td>${esc(v.ragioneSociale)} <span class="sottotesto">${esc(v.codiceCliente)}</span></td>
        <td>${esc(v.sede)}</td><td>${esc(v.servizio)}</td><td>${v.idCommessa}</td><td>${esc(v.incarico)}</td><td>${esc(v.responsabile)}</td>
        <td>${data(v.dataInizio)}</td><td>${data(v.dataPrevista)}</td></tr>`).join('');
}

function opzioni(sel, valori) {
    const v = sel.value;
    sel.innerHTML = '<option value="">tutti</option>' + valori.map(x => `<option>${esc(x)}</option>`).join('');
    if ([...sel.options].some(o => o.value === v)) sel.value = v;
}

const colore = rosso => rosso ? ` style="color:${ROSSO}"` : '';

function testoCicli(r) {
    if (!r.cicli.length) return '<span class="sottotesto">nessun ciclo con la data prevista in quest\'anno</span>';
    return r.cicli.map(c => `<div${colore(c.inRitardo)} title="Commessa ${c.idCommessa}${c.sede ? ' – ' + esc(c.sede) : ''}. Inizio ${data(c.dataInizio)}">
        ${data(c.dataPrevista)} · ${esc(c.stato)}${c.responsabile ? ` <span class="sottotesto">${esc(c.responsabile)}</span>` : ''}</div>`).join('');
}

function testoContratto(r) {
    const p = [];
    if (r.sopralluoghi != null) p.push(`${r.sopralluoghi} sopralluoghi/anno`);
    if (r.riunione) p.push('riunione periodica');
    if (r.prova) p.push('prova di evacuazione');
    return p.length ? esc(p.join(', ')) : '<span class="sottotesto">da compilare</span>';
}

function testoAttivita(r) {
    const a = r.attivita.filter(x => x.stato !== 2);
    if (!a.length) return '<span class="sottotesto">—</span>';
    return a.map(x => `<div${colore(x.inRitardo)}>${esc(x.nomeTipo)}${x.descrizione ? ': ' + esc(x.descrizione) : ''} – ${x.mese ? nomeMese(x.mese) : 'senza mese'}
        · ${x.stato === 1 ? 'svolta il ' + data(x.dataSvolta) : 'da fare'}</div>`).join('');
}

function disegna() {
    const righe = ultimo.righe;
    $('corpo-programma').innerHTML = righe.slice(0, mostrate).map(r => {
        const k = chiave(r);
        return `<tr data-k="${esc(k)}"><td><a href="#" class="p-apri">${esc(r.ragioneSociale)}</a> <span class="sottotesto">${esc(r.codiceCliente)}</span></td>
            <td>${esc(r.servizio)}</td><td>${esc(r.consulenti)}</td><td>${nomeMese(r.meseBase)}</td>
            <td>${testoCicli(r)}</td><td>${testoContratto(r)}</td><td>${testoAttivita(r)}</td></tr>`
            + (aperte.has(k) ? `<tr class="dettaglio"><td colspan="7">${dettaglio(r)}</td></tr>` : '');
    }).join('') || '<tr><td colspan="7" class="sottotesto">Nessuna riga con questi filtri.</td></tr>';
    $('btn-p-altri').style.display = righe.length > mostrate ? '' : 'none';
}

const selMese = (cls, m) => `<select class="${cls}"><option value="">—</option>${MESI.map((x, i) => `<option value="${i + 1}"${m === i + 1 ? ' selected' : ''}>${x}</option>`).join('')}</select>`;
const selTipo = t => `<select class="a-tipo">${ultimo.tipi.map(x => `<option value="${x.id}"${x.id === t ? ' selected' : ''}>${esc(x.nome)}</option>`).join('')}</select>`;
const selStato = s => `<select class="a-stato">${ultimo.stati.map(x => `<option value="${x.id}"${x.id === s ? ' selected' : ''}>${esc(x.nome)}</option>`).join('')}</select>`;
function selSede(idCliente, id) {
    const sc = schede.get(idCliente);
    if (!sc) return '';
    return `<select class="a-sede"><option value="">—</option>${sc.sedi.map(s => `<option value="${s.idInsediamento}"${s.idInsediamento === id ? ' selected' : ''}>${esc(s.nome || s.citta || ('sede ' + s.idInsediamento))}${s.conCommessa ? ' (con commessa)' : ''}${s.nonInUso ? ' (non in uso)' : ''}</option>`).join('')}</select>`;
}

function rigaAttivita(r, a) {
    const oggi = new Date().toISOString().substring(0, 10);
    return `<tr data-att="${a?.id ?? ''}"${a?.stato === 2 ? ' style="color:#888"' : ''}>
        <td>${selTipo(a?.tipo ?? 1)}</td>
        <td><input class="a-descr" maxlength="300" value="${esc(a?.descrizione)}" style="width:12rem" /></td>
        <td>${selMese('a-mese', a?.mese ?? r.meseBase)}</td>
        <td>${selSede(r.idCliente, a?.idInsediamento)}</td>
        <td>${selStato(a?.stato ?? 0)}</td>
        <td><input type="date" class="a-data" value="${iso(a?.dataSvolta)}" max="${oggi}" /></td>
        <td><input class="a-cons" maxlength="100" value="${esc(a?.consulente)}" style="width:9rem" placeholder="(chi salva)" /></td>
        <td><input class="a-note" maxlength="500" value="${esc(a?.note)}" style="width:12rem" /></td>
        <td class="sottotesto">${a ? esc(a.origine) + (a.modificatoDa ? '<br>' + esc(a.modificatoDa) : '') : ''}</td>
        <td><button type="button" class="pulsante pulsante-tenue a-salva">${a ? 'Salva' : 'Aggiungi'}</button></td></tr>`;
}

function dettaglio(r) {
    const sc = schede.get(r.idCliente);
    const sicurezza = r.servizio === 'Sicurezza' || r.servizio === 'RSPP esterno';
    let h = `<div data-dett="${esc(chiave(r))}" style="padding:.4rem 0">
        <h4 style="margin:.2rem 0">Contratto (${esc(r.servizio)})</h4>
        <div style="display:flex;gap:1rem;align-items:center;flex-wrap:wrap">
            <label>Sopralluoghi all'anno <input type="number" class="i-sopr" min="0" max="12" value="${r.sopralluoghi ?? ''}" style="width:4rem" /></label>
            <label${sicurezza ? '' : ' class="sottotesto"'}><input type="checkbox" class="i-riun" ${r.riunione ? 'checked' : ''} /> riunione periodica compresa nel contratto</label>
            <label${sicurezza ? '' : ' class="sottotesto"'}><input type="checkbox" class="i-prova" ${r.prova ? 'checked' : ''} /> prova di evacuazione compresa nel contratto</label>
            <button type="button" class="pulsante pulsante-tenue i-salva">Salva il contratto</button>
            <button type="button" class="pulsante pulsante-tenue i-crea">Crea le attività che mancano</button>
        </div>
        <h4 style="margin:.6rem 0 .2rem">Attività del ${ultimo.anno}</h4>
        <table class="tabella tabella-stretta"><thead><tr><th>Tipo</th><th>Descrizione</th><th>Mese</th><th>Sede</th><th>Stato</th><th>Svolta il</th>
            <th>Da chi</th><th>Note</th><th></th><th></th></tr></thead>
        <tbody>${r.attivita.map(a => rigaAttivita(r, a)).join('')}${rigaAttivita(r, null)}</tbody></table>
        <p class="sottotesto">Un'attività non si cancella: si mette «annullata».</p>`;
    if (!sc) return h + '<p class="sottotesto">Caricamento della scheda del cliente…</p></div>';
    h += `<h4 style="margin:.6rem 0 .2rem">Cliente</h4>
        <label>Numero lavoratori <input type="number" class="c-lav" min="0" value="${sc.numeroLavoratori ?? ''}" style="width:6rem" /></label>
        <button type="button" class="pulsante pulsante-tenue c-lav-salva">Salva</button>
        <div class="sottotesto" style="margin-top:.3rem">Sedi: ${sc.sedi.map(s => `${esc(s.nome || s.citta)}${s.conCommessa ? ' <strong>(con commessa ArcLab)</strong>' : ''}${s.nonInUso ? ' (non in uso)' : ''}`).join(' · ')}</div>
        <h4 style="margin:.6rem 0 .2rem">Contatti</h4>
        <p class="sottotesto">Quelli di ArcLab si vedono soltanto (si cambiano in ArcLab). Quelli scritti qui non vanno mai all'AI.</p>
        <table class="tabella tabella-stretta"><thead><tr><th>Nome</th><th>Ruolo</th><th>Sede</th><th>Telefono</th><th>Email</th><th>Note</th><th></th></tr></thead><tbody>
        ${sc.contatti.filter(c => !c.daArcLab).map(c => rigaContatto(r.idCliente, c)).join('')}${rigaContatto(r.idCliente, null)}
        ${sc.contatti.filter(c => c.daArcLab).map(c => `<tr class="sottotesto"><td>${esc(c.nome)}</td><td>${esc(c.ruolo)}</td><td>${esc(c.sede)}</td>
            <td>${esc(c.telefono)}</td><td>${esc(c.email)}</td><td>da ArcLab</td><td></td></tr>`).join('')}
        </tbody></table></div>`;
    return h;
}

function rigaContatto(idCliente, c) {
    const sc = schede.get(idCliente);
    return `<tr data-cont="${c?.id ?? ''}"${c && !c.attivo ? ' style="color:#888"' : ''}>
        <td><input class="k-nome" maxlength="150" value="${esc(c?.nome)}" style="width:10rem" /></td>
        <td><select class="k-ruolo"><option value=""></option>${sc.ruoli.map(x => `<option${c?.ruolo === x ? ' selected' : ''}>${esc(x)}</option>`).join('')}</select></td>
        <td>${selSede(idCliente, c?.idInsediamento).replace('a-sede', 'k-sede')}</td>
        <td><input class="k-tel" maxlength="50" value="${esc(c?.telefono)}" style="width:8rem" /></td>
        <td><input class="k-email" maxlength="150" value="${esc(c?.email)}" style="width:11rem" /></td>
        <td><input class="k-note" maxlength="300" value="${esc(c?.note)}" style="width:10rem" /></td>
        <td><button type="button" class="pulsante pulsante-tenue k-salva">${c ? 'Salva' : 'Aggiungi'}</button>
            ${c ? `<button type="button" class="pulsante pulsante-tenue k-attivo" data-attivo="${c.attivo}">${c.attivo ? 'Disattiva' : 'Riattiva'}</button>` : ''}</td></tr>`;
}

async function caricaScheda(idCliente) {
    schede.set(idCliente, await api(`/api/clienti-servizio/programma/cliente/${idCliente}`));
}

async function ricarica(testo) {
    const aperteOra = new Set(aperte);
    await cerca();
    aperte = aperteOra;
    disegna();
    msg(testo);
}

async function clic(e) {
    const tr = e.target.closest('tr');
    if (e.target.classList.contains('p-apri')) {
        e.preventDefault();
        const k = tr.dataset.k;
        const r = ultimo.righe.find(x => chiave(x) === k);
        if (aperte.has(k)) { aperte.delete(k); disegna(); return; }
        aperte.add(k);
        disegna();
        await caricaScheda(r.idCliente);
        disegna();
        return;
    }
    const box = e.target.closest('[data-dett]');
    if (!box) return;
    const r = ultimo.righe.find(x => chiave(x) === box.dataset.dett);
    const v = cls => tr.querySelector('.' + cls)?.value ?? '';
    const num = cls => v(cls) === '' ? null : Number(v(cls));
    if (e.target.classList.contains('i-salva') || e.target.classList.contains('i-crea')) {
        await post('/api/clienti-servizio/programma/impostazioni', {
            idCliente: r.idCliente, servizio: r.servizio, sopralluoghi: box.querySelector('.i-sopr').value === '' ? null : Number(box.querySelector('.i-sopr').value),
            riunione: box.querySelector('.i-riun').checked, prova: box.querySelector('.i-prova').checked
        });
        if (e.target.classList.contains('i-crea')) {
            const p = new URLSearchParams({ anno: ultimo.anno, mesi: $('p-mesi').value, idCliente: r.idCliente, servizi: r.servizio });
            const j = await post('/api/clienti-servizio/programma/crea?' + p);
            await ricarica(j.create ? `Create ${j.create} attività per ${r.ragioneSociale} (${r.servizio}).` : 'Non manca nessuna attività rispetto al contratto.');
        } else await ricarica('Contratto salvato.');
    } else if (e.target.classList.contains('a-salva')) {
        const id = tr.dataset.att;
        await post('/api/clienti-servizio/programma/attivita' + (id ? '?id=' + id : ''), {
            idCliente: r.idCliente, servizio: r.servizio, anno: ultimo.anno, tipo: num('a-tipo'), descrizione: v('a-descr'), mese: num('a-mese'),
            stato: num('a-stato'), dataSvolta: v('a-data') || null, consulente: v('a-cons'), note: v('a-note'), idInsediamento: num('a-sede')
        });
        await ricarica(id ? 'Attività salvata.' : 'Attività aggiunta.');
    } else if (e.target.classList.contains('c-lav-salva')) {
        await post(`/api/clienti-servizio/programma/cliente/${r.idCliente}/lavoratori`, { numero: box.querySelector('.c-lav').value === '' ? null : Number(box.querySelector('.c-lav').value) });
        await caricaScheda(r.idCliente);
        await ricarica('Numero lavoratori salvato.');
    } else if (e.target.classList.contains('k-salva')) {
        const id = tr.dataset.cont;
        await post('/api/clienti-servizio/programma/contatti' + (id ? '?id=' + id : ''), {
            idCliente: r.idCliente, nome: v('k-nome'), ruolo: v('k-ruolo'), idInsediamento: num('k-sede'), telefono: v('k-tel'), email: v('k-email'), note: v('k-note')
        });
        await caricaScheda(r.idCliente);
        disegna();
        msg(id ? 'Contatto salvato.' : 'Contatto aggiunto.');
    } else if (e.target.classList.contains('k-attivo')) {
        await post(`/api/clienti-servizio/programma/contatti/${tr.dataset.cont}/attivo?attivo=${e.target.dataset.attivo !== 'true'}`);
        await caricaScheda(r.idCliente);
        disegna();
        msg('Contatto aggiornato.');
    }
}

async function crea() {
    const anno = ultimo?.anno ?? $('p-anno').value;
    const n = ultimo ? ultimo.righe.filter(r => r.sopralluoghi != null || r.riunione || r.prova).length : 0;
    if (!n) { msg('Nessuna riga dell\'elenco ha il contratto compilato: apri un cliente e compila «Contratto».', true); return; }
    if (!confirm(`Creo le attività che mancano del ${anno} per le ${n} righe dell'elenco con il contratto compilato? Quelle che ci sono già non cambiano.`)) return;
    const j = await post('/api/clienti-servizio/programma/crea?' + parametri());
    await ricarica(`Create ${j.create} attività in ${j.righe} righe.`);
}
