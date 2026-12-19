// Commerciale — Clienti per servizio (16/12/2026, docs/definizioni/definizione-clienti-per-servizio.md).
// Elenco per servizio con chi esegue e responsabile; Excel; macrosettori dei clienti (regole, AI a lotti, conferme);
// abbinamenti ai servizi; macrosettori e settori. Nessuna cancellazione: si disattiva.
const $ = id => document.getElementById(id);
const esc = s => (s ?? '').toString().replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const PAGINA = 200;
// 19/12/2026: Piscine (separata da Legionella); vista per cliente, servizio mancante, filtro consulente (richieste di Selene).
const MACRO = ['Legionella', 'Piscine', 'Formazione', 'Sicurezza', 'HACCP', 'Privacy', 'Ambiente'];
const SCELTE = [...MACRO, 'Esclusa'];
const TIPI = { TipoIncarico: 'Tipo incarico ArcLab', VoceAzw: 'Voce AZW', CentroAzw: 'Centro di costo AZW', Parola: 'Parola nella descrizione' };

async function api(url, opt) {
    const r = await fetch(url, opt);
    let j = null; try { j = await r.json(); } catch { }
    if (!r.ok) throw new Error(j?.messaggio || `Errore del programma (${r.status}) alle ${new Date().toLocaleTimeString('it-IT')}: ${url.split('?')[0]}. Il dettaglio è nel log.`);
    return j;
}
const post = (url, dati) => api(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(dati ?? {}) });
function msg(el, testo, errore) { el.textContent = testo; el.style.color = errore ? '#b00' : ''; }
const data = d => d ? new Date(d).toLocaleDateString('it-IT') : '';
const dataOra = d => d ? new Date(d).toLocaleString('it-IT', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' }) : '';
const meseAnno = d => d ? new Date(d).toLocaleDateString('it-IT', { month: 'long', year: 'numeric' }) : '';
const dollari = n => n == null ? '' : '$' + Number(n).toFixed(2);

// ── Schede ──
document.querySelectorAll('.scheda').forEach(b => b.addEventListener('click', () => apri(b.dataset.scheda)));
function apri(nome) {
    document.querySelectorAll('.pannello').forEach(p => p.style.display = p.id === 'pannello-' + nome ? '' : 'none');
    document.querySelectorAll('.scheda').forEach(b => b.classList.toggle('pulsante-tenue', b.dataset.scheda !== nome));
    ({ elenco: caricaElenco, macroclienti: caricaMacroClienti, abbinamenti: caricaAbbinamenti, consulenti: caricaConsulenti, macrosettori: caricaMacrosettori })[nome]()
        .catch(e => msg($('msg-generale'), e.message, true));
}

// ── Macrosettori (servono a filtri e schede) ──
let macrosettori = [];
async function leggiMacrosettori() {
    const j = await api('/api/clienti-servizio/macrosettori');
    macrosettori = j.macrosettori;
    pacchetti = j.pacchetti;
    const attivi = macrosettori.filter(m => m.attivo);
    const prima = $('f-macrosettore').value;
    $('f-macrosettore').innerHTML = '<option value="">tutti</option>' + attivi.map(m => `<option value="${m.idMacrosettore}">${esc(m.nome)}</option>`).join('');
    $('f-macrosettore').value = prima;
    aggiornaSettori();
}
function aggiornaSettori() {
    const id = Number($('f-macrosettore').value) || 0;
    const settori = macrosettori.filter(m => m.attivo && (!id || m.idMacrosettore === id)).flatMap(m => m.settori.filter(s => s.attivo));
    $('f-settore').innerHTML = '<option value="">tutti</option>' + settori.map(s => `<option value="${s.idSettore}">${esc(s.nome)}</option>`).join('');
}
$('f-macrosettore').addEventListener('change', aggiornaSettori);

// ── Elenco ──
$('f-macro').innerHTML = MACRO.map(m => `<label style="margin-right:.6rem"><input type="checkbox" class="f-macro" value="${m}" /> ${m}</label>`).join('');
$('f-manca').innerHTML = '<option value="">—</option>' + MACRO.map(m => `<option>${m}</option>`).join('');
let righe = [], perCliente = [], mostrati = PAGINA, opzioniCaricate = false;
const vista = () => document.querySelector('input[name="f-vista"]:checked').value;
document.querySelectorAll('input[name="f-vista"]').forEach(r => r.addEventListener('change', () => {
    $('l-ordine').style.display = vista() === 'cliente' ? '' : 'none';
    caricaElenco().catch(e => msg($('riepilogo'), e.message, true));
}));
$('f-ordine').addEventListener('change', () => caricaElenco().catch(e => msg($('riepilogo'), e.message, true)));
let clienteScelto = null;   // 16/12/2026: cliente scelto dai suggerimenti del filtro «Cliente»

function parametri() {
    const p = new URLSearchParams();
    p.set('mesi', $('f-mesi').value);
    const v = (k, el) => { if ($(el).value.trim()) p.set(k, $(el).value.trim()); };
    if (clienteScelto) p.set('idCliente', clienteScelto); else v('testo', 'f-testo');
    v('esecutore', 'f-esecutore'); v('responsabile', 'f-responsabile');
    if ($('f-esecutore').value && $('f-solo-consulente').checked) p.set('soloConsulente', 'true');   // 19/12/2026 v('idMacrosettore', 'f-macrosettore');
    v('idSettore', 'f-settore'); v('provincia', 'f-provincia'); v('comune', 'f-comune'); v('manca', 'f-manca');
    if (vista() === 'cliente') { p.set('vista', 'cliente'); p.set('ordine', $('f-ordine').value); }
    const macro = [...document.querySelectorAll('.f-macro:checked')].map(x => x.value);
    if (macro.length) p.set('macro', macro.join(','));
    if ($('f-aggiuntivi').checked) p.set('aggiuntivi', 'true');
    if ($('f-email').checked) p.set('soloEmail', 'true');
    return p.toString();
}

async function caricaElenco() {
    if (macrosettori.length === 0) await leggiMacrosettori();
    msg($('riepilogo'), 'Caricamento…');
    const j = await api('/api/clienti-servizio/elenco?' + parametri());
    righe = j.righe; perCliente = j.perCliente; mostrati = PAGINA;
    if (!opzioniCaricate) {
        $('f-esecutore').innerHTML = '<option value="">tutti</option>' + j.opzioni.esecutori.map(e => `<option value="${esc(e.nome)}">${esc(e.nome)}${e.codice ? ' (' + esc(e.codice) + ')' : ''}</option>`).join('');
        $('f-responsabile').innerHTML = '<option value="">tutti</option>' + j.opzioni.responsabili.map(r => `<option value="${esc(r.sigla)}">${esc(r.nome)}</option>`).join('');
        $('f-provincia').innerHTML = '<option value="">tutte</option>' + j.opzioni.province.map(p => `<option>${esc(p)}</option>`).join('');
        opzioniCaricate = true;
    }
    info(j);
    const perMacro = MACRO.map(m => `${m} ${j.perMacro[m] ?? 0}`).join(' · ');
    msg($('riepilogo'), vista() === 'cliente'
        ? `${j.clienti} clienti, periodo dal ${data(j.dal)}. Per servizio: ${perMacro}. In ogni servizio: consulente e data dell'ultima fattura o attività; «—» = servizio assente.`
        : `${j.clienti} clienti, ${righe.length} righe (cliente × servizio), periodo dal ${data(j.dal)}. Per servizio: ${perMacro}.`);
    $('btn-excel').href = '/ClientiPerServizio/Excel?' + parametri();
    disegnaElenco();
    $('n-abbinare').textContent = `(${j.daAbbinare.length})`;
    $('corpo-abbinare').innerHTML = j.daAbbinare.slice(0, 200).map(d =>
        `<tr><td>${esc(d.fonte)}</td><td>${esc(d.valore)}</td><td class="sottotesto">${esc(d.esempio)}</td><td class="numerico">${d.quante}</td></tr>`).join('');
}

// Da quando ci sono i dati e quando sono stati aggiornati (richiesta di Mirko del 16/12/2026).
function info(j) {
    const i = j.info, parti = [];
    parti.push(`Dati aggiornati: ArcLab ${i.arcLabAggiornato ? 'al ' + dataOra(i.arcLabAggiornato) : 'mai (aspetta il primo aggiornamento notturno)'}, fatture AZW ${i.azwAggiornato ? 'al ' + dataOra(i.azwAggiornato) : 'mai'}.`);
    const dal = new Date(j.dal);
    if (i.primaFatturaAzw && new Date(i.primaFatturaAzw) > dal) parti.push(`Attenzione: le fatture AZW ci sono solo dal ${data(i.primaFatturaAzw)}.`);
    if (i.prestazioniRegolariDal && new Date(i.prestazioniRegolariDal) > dal)
        parti.push(`Attenzione: in ArcLab le prestazioni di consulenza sono registrate con regolarità solo da ${meseAnno(i.prestazioniRegolariDal)}; prima conta soprattutto la fattura AZW.`);
    $('info-dati').textContent = parti.join(' ');
    $('avviso-import').style.display = i.avvisoImport ? '' : 'none';
    $('avviso-import').textContent = i.avvisoImport || '';
}

// 19/12/2026: con il filtro «Consulente» si evidenziano i servizi che segue lui (gli altri sono di altri consulenti).
const conConsulente = () => !!$('f-esecutore').value;
// 19/12/2026: «solo i servizi del consulente» si usa solo con un consulente scelto.
function aggiornaSoloConsulente() {
    const c = $('f-solo-consulente');
    c.disabled = !conConsulente();
    if (c.disabled) c.checked = false;
    c.closest('label').title = c.disabled ? 'Scegli prima un consulente' : 'Solo le righe (cliente × servizio) seguite da questo consulente';
}
$('f-esecutore').addEventListener('change', aggiornaSoloConsulente);
// 19/12/2026: commesse ArcLab con la data nel futuro: si mostra la data con il segno «data futura» (nell'ordine conta come oggi).
function dataSegno(d) {
    if (!d) return '';
    const oggi = new Date(); oggi.setHours(23, 59, 59, 999);
    return data(d) + (new Date(d) > oggi ? ' <span style="color:#9a6700" title="Data nel futuro in ArcLab: nell’ordine «attività più recente prima» conta come oggi">⏳ data futura</span>' : '');
}
const evidenza = 'background:#FFF7D6;font-weight:600';

function disegnaElenco() {
    const cliente = vista() === 'cliente';
    $('tab-percliente').style.display = cliente ? '' : 'none';
    $('tab-perservizio').style.display = cliente ? 'none' : '';
    if (cliente) { disegnaPerCliente(); return; }
    const corpo = $('corpo-elenco');
    corpo.innerHTML = righe.slice(0, mostrati).map(r => {
        const sedi = r.sedi.map(s => `<li>${esc([s.nome, s.indirizzo, [s.cap, s.citta, s.provincia ? '(' + s.provincia + ')' : ''].filter(Boolean).join(' ')].filter(Boolean).join(', '))}${s.email ? ' · ' + esc(s.email) : ''}</li>`).join('');
        const contatti = r.contatti.map(c => `<li>${esc([c.nome, c.mansione, c.telefono, c.cellulare, c.email].filter(Boolean).join(' · '))}</li>`).join('');
        const macro = r.macrosettore ? esc(r.macrosettore) + (r.settore ? `<div class="sottotesto">${esc(r.settore)}</div>` : '')
            : r.macrosettoreProposto ? `<span class="sottotesto">proposto: ${esc(r.macrosettoreProposto)}</span>` : '';
        return `<tr>
            <td><strong>${esc(r.ragioneSociale)}</strong> <span class="sottotesto">${esc(r.codiceCliente || '')}${r.partitaIva ? ' · P.IVA ' + esc(r.partitaIva) : ''}${cfDiverso(r) ? ' · C.F. ' + esc(r.codiceFiscale) : ''}</span>
                <details><summary class="sottotesto">${r.sedi.length} sedi, ${r.contatti.length} contatti</summary>
                <ul style="margin:.2rem 0 0 1rem;padding:0">${sedi}</ul>${contatti ? `<div class="sottotesto">Contatti</div><ul style="margin:.2rem 0 0 1rem;padding:0">${contatti}</ul>` : ''}</details></td>
            <td>${esc(r.macrocategoria)}</td>
            <td${conConsulente() && r.delConsulente ? ` style="${evidenza}"` : ''}>${esc(r.esecutori) || '<span class="sottotesto">non trovato</span>'}${r.incongruenza ? `<div style="color:#9a6700">⚠ ${esc(r.incongruenza)}</div>` : ''}</td>
            <td>${esc(r.responsabile || '')}</td>
            <td>${data(r.ultimaFattura)}</td><td>${dataSegno(r.ultimaAttivitaArcLab)}</td>
            <td>${macro}${r.altriMacrosettori ? `<div class="sottotesto">+ ${esc(r.altriMacrosettori)}</div>` : ''}</td>
            <td style="word-break:break-all">${esc(r.email) || '<span style="color:#b00">nessuna</span>'}</td></tr>`;
    }).join('') || '<tr><td colspan="8" class="sottotesto">Nessun cliente con questi filtri.</td></tr>';
    $('btn-altri').style.display = righe.length > mostrati ? '' : 'none';
}

// 19/12/2026: vista per cliente: una colonna per servizio con consulente e data, «—» se manca.
function disegnaPerCliente() {
    $('testa-percliente').innerHTML = '<th>Cliente</th><th>Responsabile del cliente (zona AZW)</th><th>Macrosettore</th>'
        + MACRO.map(m => `<th style="min-width:8rem">${m}</th>`).join('') + '<th>Email da usare</th>';
    $('corpo-percliente').innerHTML = perCliente.slice(0, mostrati).map(r => `<tr>
        <td><strong>${esc(r.ragioneSociale)}</strong> <span class="sottotesto">${esc(r.codiceCliente || '')}${r.comuni ? ' · ' + esc(r.comuni) : ''}</span></td>
        <td>${esc(r.responsabile || '')}</td>
        <td>${esc(r.macrosettore || '')}${r.settore ? `<div class="sottotesto">${esc(r.settore)}</div>` : ''}</td>
        ${MACRO.map(m => {
            const c = r.servizi[m];
            if (!c) return '<td class="sottotesto" style="text-align:center">—</td>';
            if (c.diAltri) return '<td class="sottotesto" style="text-align:center" title="Servizio seguito da un altro consulente">·</td>';
            return `<td${conConsulente() && c.delConsulente ? ` style="${evidenza}"` : ''}>${esc(c.consulenti) || '<span class="sottotesto">non trovato</span>'}
                <div class="sottotesto">${dataSegno(c.ultima)}</div>${c.incongruenza ? `<div style="color:#9a6700" title="${esc(c.incongruenza)}">⚠</div>` : ''}</td>`;
        }).join('')}
        <td style="word-break:break-all">${esc(r.email) || '<span style="color:#b00">nessuna</span>'}</td></tr>`).join('')
        || `<tr><td colspan="${MACRO.length + 4}" class="sottotesto">Nessun cliente con questi filtri.</td></tr>`;
    $('btn-altri').style.display = perCliente.length > mostrati ? '' : 'none';
}
$('btn-altri').addEventListener('click', () => { mostrati += PAGINA; disegnaElenco(); });
$('btn-cerca').addEventListener('click', () => caricaElenco().catch(e => msg($('riepilogo'), e.message, true)));
$('f-mesi').addEventListener('change', () => caricaElenco().catch(e => msg($('riepilogo'), e.message, true)));
['f-testo', 'f-comune'].forEach(id => $(id).addEventListener('keydown', e => { if (e.key === 'Enter') { chiudiSuggerimenti(); $('btn-cerca').click(); } }));

// 17/12/2026: il C.F. si mostra quando è diverso dalla P.IVA (associazioni e A.S.D. con P.IVA «99999999999»); nell'Excel c'è sempre.
function cfDiverso(x) { return !!x.codiceFiscale && x.codiceFiscale !== (x.partitaIva || '').trim().toUpperCase(); }

// ── Filtro «Cliente» con suggerimenti (16/12/2026, stesso motore di «Codice cliente portale») ──
// Scegliendo un suggerimento si filtra quel cliente; premendo «Cerca» senza sceglierne uno, il filtro vale come testo.
let timerSugg = null, nSugg = 0;
function chiudiSuggerimenti() { $('f-suggerimenti').style.display = 'none'; nSugg++; }
$('f-testo').addEventListener('input', () => {
    clienteScelto = null;
    clearTimeout(timerSugg);
    timerSugg = setTimeout(suggerisci, 250);
});
$('f-testo').addEventListener('blur', () => setTimeout(chiudiSuggerimenti, 200));
$('btn-cerca').addEventListener('click', chiudiSuggerimenti);
async function suggerisci() {
    const q = $('f-testo').value.trim(), box = $('f-suggerimenti'), n = ++nSugg;
    if (q.replace(/[^\p{L}\p{N}]/gu, '').length < 3) { box.style.display = 'none'; return; }
    try {
        const r = await api(`/api/clienti-servizio/clienti?mesi=${$('f-mesi').value}&q=${encodeURIComponent(q)}`);
        if (n !== nSugg) return;
        if (r.length === 0) { box.style.display = 'none'; return; }
        box.innerHTML = r.map(c => `<div class="sugg" data-id="${c.idCliente}" data-nome="${esc(c.ragioneSociale)}" style="padding:.25rem .4rem;cursor:pointer">
            <strong>${esc(c.ragioneSociale)}</strong> <span class="sottotesto">${esc(c.codiceCliente || '')}${cfDiverso(c) ? ' · C.F. ' + esc(c.codiceFiscale) : ''}${c.comuni ? ' · ' + esc(c.comuni) : ''}</span></div>`).join('')
            + `<div class="sottotesto" style="padding:.25rem .4rem">${r.length >= 20 ? 'Primi 20. ' : ''}Oppure premi «Cerca» per tutti i clienti con queste parole.</div>`;
        box.querySelectorAll('.sugg').forEach(d => {
            d.addEventListener('mouseenter', () => d.style.background = '#eef3fb');
            d.addEventListener('mouseleave', () => d.style.background = '');
            d.addEventListener('mousedown', ev => {
                ev.preventDefault();
                clienteScelto = d.dataset.id;
                $('f-testo').value = d.dataset.nome;
                chiudiSuggerimenti();
                caricaElenco().catch(e => msg($('riepilogo'), e.message, true));
            });
        });
        box.style.display = '';
    } catch { box.style.display = 'none'; }
}

// ── Macrosettori dei clienti ──
let macroClienti = [], mostratiMacro = PAGINA;
async function caricaMacroClienti() {
    if (macrosettori.length === 0) await leggiMacrosettori();
    const p = new URLSearchParams({ stato: $('m-stato').value, cerca: $('m-cerca').value.trim() });
    msg($('msg-macro'), 'Caricamento…');
    macroClienti = await api('/api/clienti-servizio/macrosettori-clienti?' + p);
    mostratiMacro = PAGINA;
    disegnaMacroClienti();
    await caricaInvii();
}
function filtratiMacro() {
    const o = $('m-origine').value, s = $('m-sicurezza').value;
    return macroClienti.filter(r => (!o || r.origine === o) && (!s || r.sicurezza === s));
}
function opzioniMacro(sel) {
    return '<option value="">—</option>' + macrosettori.filter(m => m.attivo).map(m => `<option value="${m.idMacrosettore}"${m.idMacrosettore === sel ? ' selected' : ''}>${esc(m.nome)}</option>`).join('');
}
function opzioniSettore(idMacro, sel) {
    const m = macrosettori.find(x => x.idMacrosettore === idMacro);
    return '<option value="">(nessun settore)</option>' + (m ? m.settori.filter(s => s.attivo).map(s => `<option value="${s.idSettore}"${s.idSettore === sel ? ' selected' : ''}>${esc(s.nome)}</option>`).join('') : '');
}
function disegnaMacroClienti() {
    const elenco = filtratiMacro();
    $('corpo-macro').innerHTML = elenco.slice(0, mostratiMacro).map(r => {
        const stato = !r.idRiga ? '<span class="sottotesto">nessuno</span>'
            : `${esc(r.macrosettore)}${r.settore ? ` <span class="sottotesto">· ${esc(r.settore)}</span>` : ''}
               <div class="sottotesto">${r.confermato ? `confermato da ${esc(r.confermatoDa || '')} il ${data(r.dataConferma)}` : `proposta ${esc(r.origine)}${r.sicurezza ? ', sicurezza ' + esc(r.sicurezza) : ''}`}</div>`;
        const aggiuntivi = r.aggiuntivi.map(a => `<div>${esc(a.nome)} <button type="button" class="pulsante pulsante-tenue btn-togli" data-riga="${a.idRiga}" title="Togli">×</button></div>`).join('');
        return `<tr data-cliente="${r.idCliente}" data-riga="${r.idRiga ?? ''}">
            <td>${r.idRiga && !r.confermato ? '<input type="checkbox" class="sel-m" />' : ''}</td>
            <td><strong>${esc(r.ragioneSociale)}</strong><div class="sottotesto">${esc(r.sedi)}</div></td>
            <td>${esc(r.servizi)}</td><td>${stato}</td><td class="sottotesto">${esc(r.motivazione || '')}</td><td>${aggiuntivi}</td>
            <td><div style="display:flex;flex-direction:column;gap:.2rem">
                <select class="m-macro">${opzioniMacro(r.idMacrosettore)}</select>
                <select class="m-settore">${opzioniSettore(r.idMacrosettore, r.idSettore)}</select>
                <div style="display:flex;gap:.3rem;flex-wrap:wrap">
                    <button type="button" class="pulsante btn-imposta">${r.idRiga ? 'Modifica e conferma' : 'Imposta'}</button>
                    <button type="button" class="pulsante pulsante-tenue btn-aggiungi" title="Aggiunge il macrosettore scelto come aggiuntivo">+ aggiuntivo</button>
                    ${r.idRiga && !r.confermato ? '<button type="button" class="pulsante pulsante-tenue btn-scarta">Scarta</button>' : ''}
                </div></div></td></tr>`;
    }).join('') || '<tr><td colspan="7" class="sottotesto">Nessun cliente in questo elenco.</td></tr>';
    $('btn-altri-macro').style.display = elenco.length > mostratiMacro ? '' : 'none';
    msg($('msg-macro'), `${elenco.length} clienti.`);
}
$('btn-altri-macro').addEventListener('click', () => { mostratiMacro += PAGINA; disegnaMacroClienti(); });
['m-stato'].forEach(id => $(id).addEventListener('change', () => caricaMacroClienti().catch(e => msg($('msg-macro'), e.message, true))));
['m-origine', 'm-sicurezza'].forEach(id => $(id).addEventListener('change', disegnaMacroClienti));
$('m-cerca').addEventListener('keydown', e => { if (e.key === 'Enter') caricaMacroClienti().catch(x => msg($('msg-macro'), x.message, true)); });
$('sel-macro').addEventListener('change', e => document.querySelectorAll('.sel-m').forEach(c => c.checked = e.target.checked));

$('corpo-macro').addEventListener('change', e => {
    if (!e.target.classList.contains('m-macro')) return;
    const tr = e.target.closest('tr');
    tr.querySelector('.m-settore').innerHTML = opzioniSettore(Number(e.target.value) || 0, null);
});
$('corpo-macro').addEventListener('click', async e => {
    const tr = e.target.closest('tr');
    if (!tr) return;
    try {
        if (e.target.classList.contains('btn-imposta') || e.target.classList.contains('btn-aggiungi')) {
            const idMacrosettore = Number(tr.querySelector('.m-macro').value) || 0;
            if (!idMacrosettore) { msg($('msg-macro'), 'Scegli un macrosettore.', true); return; }
            const idSettore = Number(tr.querySelector('.m-settore').value) || null;
            const url = e.target.classList.contains('btn-imposta') ? 'imposta' : 'aggiungi';
            await post('/api/clienti-servizio/macrosettori-clienti/' + url, { idCliente: Number(tr.dataset.cliente), idMacrosettore, idSettore });
            await caricaMacroClienti();
        } else if (e.target.classList.contains('btn-scarta')) {
            await post(`/api/clienti-servizio/macrosettori-clienti/${tr.dataset.riga}/togli`);
            await caricaMacroClienti();
        } else if (e.target.classList.contains('btn-togli')) {
            await post(`/api/clienti-servizio/macrosettori-clienti/${e.target.dataset.riga}/togli`);
            await caricaMacroClienti();
        }
    } catch (x) { msg($('msg-macro'), x.message, true); }
});
$('btn-conferma-macro').addEventListener('click', async () => {
    const ids = [...document.querySelectorAll('.sel-m:checked')].map(c => Number(c.closest('tr').dataset.riga));
    if (ids.length === 0) { msg($('msg-macro'), 'Seleziona almeno una proposta.', true); return; }
    try {
        const j = await post('/api/clienti-servizio/macrosettori-clienti/conferma', { ids });
        await caricaMacroClienti();
        msg($('msg-macro'), `${j.confermati} confermati.`);
    } catch (x) { msg($('msg-macro'), x.message, true); }
});
$('btn-regole').addEventListener('click', async () => {
    try {
        msg($('msg-macro'), 'Proposta con le regole in corso…');
        const j = await post('/api/clienti-servizio/macrosettori-clienti/regole');
        await caricaMacroClienti();
        msg($('msg-macro'), `${j.proposti} proposte dalle regole, da confermare. ${j.rimasti} clienti restano senza proposta: per loro si può usare l'AI.`);
    } catch (x) { msg($('msg-macro'), x.message, true); }
});

// AI: prima la stima del costo, poi l'invio (richiesta di Mirko: costo stimato prima dell'invio).
const massimo = () => Math.max(0, Number($('ai-massimo').value) || 0);
$('btn-stima').addEventListener('click', async () => {
    try {
        msg($('msg-macro'), 'Calcolo della stima…');
        const s = await api('/api/clienti-servizio/ai/stima?massimo=' + massimo());
        $('stima-testo').innerHTML = s.clienti === 0 ? 'Nessun cliente da mandare all\'AI: hanno tutti un macrosettore proposto o confermato.'
            : `Si mandano all'AI <strong>${s.clienti}</strong> clienti in ${s.richieste} richieste (${esc(s.modello)}, a lotti). Costo stimato: <strong>${dollari(s.costoUsd)}</strong> (token circa ${s.tokenIngresso.toLocaleString('it-IT')} + ${s.tokenUscita.toLocaleString('it-IT')}).`;
        $('stima-note').innerHTML = s.note.map(n => `<li>${esc(n)}</li>`).join('');
        $('btn-invia').style.display = s.clienti > 0 ? '' : 'none';
        $('stima').style.display = '';
        msg($('msg-macro'), '');
    } catch (x) { msg($('msg-macro'), x.message, true); }
});
$('btn-annulla-stima').addEventListener('click', () => $('stima').style.display = 'none');
$('btn-invia').addEventListener('click', async () => {
    try {
        $('btn-invia').disabled = true;
        const j = await post('/api/clienti-servizio/ai/invia?massimo=' + massimo());
        $('stima').style.display = 'none';
        msg($('msg-macro'), `Invio n. ${j.idInvio} partito: ${j.numeroClienti} clienti. Le proposte arrivano qui «da confermare».`);
        await caricaInvii();
    } catch (x) { msg($('msg-macro'), x.message, true); }
    finally { $('btn-invia').disabled = false; }
});
async function caricaInvii() {
    const invii = await api('/api/clienti-servizio/ai/invii');
    $('corpo-invii').innerHTML = invii.map(g => `<tr><td class="numerico">${g.idInvio}</td><td>${esc(g.stato)}</td><td>${dataOra(g.dataInvio)}<div class="sottotesto">${esc(g.nomeUtente || '')}</div></td>
        <td class="numerico">${g.numeroClienti}</td><td class="numerico">${dollari(g.costoStimatoUsd)}</td><td class="numerico">${dollari(g.costoUsd)}</td><td class="sottotesto">${esc(g.esito || '')}</td></tr>`).join('')
        || '<tr><td colspan="7" class="sottotesto">Nessun invio.</td></tr>';
}

// ── Abbinamenti ──
let abbinamenti = [];
$('a-macro').innerHTML = SCELTE.map(m => `<option>${m}</option>`).join('');
async function caricaAbbinamenti() {
    abbinamenti = await api('/api/clienti-servizio/abbinamenti');
    disegnaAbbinamenti();
}
function disegnaAbbinamenti() {
    const tutti = $('a-disattivi').checked;
    $('corpo-abbinamenti').innerHTML = abbinamenti.filter(a => tutti || a.attivo).map(a => `<tr data-id="${a.id}"${a.attivo ? '' : ' style="opacity:.5"'}>
        <td>${esc(TIPI[a.tipo] || a.tipo)}</td>
        <td><input class="ab-valore" value="${esc(a.valore)}" style="width:8rem" /></td>
        <td>${a.tipo === 'VoceAzw' ? `<input class="ab-parole" value="${esc(a.paroleDescrizione || '')}" placeholder="(sempre)" style="width:11rem" />` : '<span class="sottotesto">—</span>'}</td>
        <td><select class="ab-macro">${SCELTE.map(m => `<option${m === a.macrocategoria ? ' selected' : ''}>${m}</option>`).join('')}</select></td>
        <td class="sottotesto">${esc(a.modificatoDa || '')} ${dataOra(a.modificato)}</td>
        <td><button type="button" class="pulsante btn-ab-salva">Salva</button>
            <button type="button" class="pulsante pulsante-tenue btn-ab-attivo">${a.attivo ? 'Disattiva' : 'Riattiva'}</button></td></tr>`).join('');
}
$('a-disattivi').addEventListener('change', disegnaAbbinamenti);
$('btn-a-aggiungi').addEventListener('click', async () => {
    try {
        await post('/api/clienti-servizio/abbinamenti', { tipo: $('a-tipo').value, valore: $('a-valore').value, paroleDescrizione: $('a-parole').value, macrocategoria: $('a-macro').value });
        $('a-valore').value = ''; $('a-parole').value = '';
        await caricaAbbinamenti();
        msg($('msg-abbinamenti'), 'Abbinamento aggiunto. L\'elenco dei clienti si ricalcola.');
    } catch (x) { msg($('msg-abbinamenti'), x.message, true); }
});
$('corpo-abbinamenti').addEventListener('click', async e => {
    const tr = e.target.closest('tr'); if (!tr) return;
    const a = abbinamenti.find(x => x.id === Number(tr.dataset.id));
    try {
        if (e.target.classList.contains('btn-ab-salva')) {
            await post('/api/clienti-servizio/abbinamenti?id=' + a.id, {
                tipo: a.tipo, valore: tr.querySelector('.ab-valore').value,
                paroleDescrizione: tr.querySelector('.ab-parole')?.value ?? null, macrocategoria: tr.querySelector('.ab-macro').value
            });
        } else if (e.target.classList.contains('btn-ab-attivo')) {
            await post(`/api/clienti-servizio/abbinamenti/${a.id}/attivo?attivo=${!a.attivo}`);
        } else return;
        await caricaAbbinamenti();
        msg($('msg-abbinamenti'), 'Salvato.');
    } catch (x) { msg($('msg-abbinamenti'), x.message, true); }
});

// ── Consulenti (19/12/2026): nome da mostrare per commessa AZW ──
let consulenti = [];
async function caricaConsulenti() {
    consulenti = await api('/api/clienti-servizio/consulenti');
    $('corpo-consulenti').innerHTML = consulenti.map(c => `<tr data-codice="${esc(c.codice)}"${c.attivo ? '' : ' style="opacity:.5"'}>
        <td><strong>${esc(c.codice)}</strong></td>
        <td>${esc(c.nomeAzw || '')}</td>
        <td><input class="co-nome" value="${esc(c.nomeDaMostrare || '')}" placeholder="${esc(c.nomeAzw || '')}" maxlength="100" style="width:13rem" /></td>
        <td style="text-align:center"><input type="checkbox" class="co-non"${c.nonConsulente ? ' checked' : ''} /></td>
        <td class="sottotesto">${c.righe ? `${c.righe} righe, ${c.clienti} clienti, ultima ${data(c.ultimaFattura)}` : 'nessuna'}</td>
        <td class="sottotesto">${esc(c.modificatoDa || '')} ${dataOra(c.modificato)}</td>
        <td><button type="button" class="pulsante btn-co-salva">Salva</button>
            <button type="button" class="pulsante pulsante-tenue btn-co-attivo">${c.attivo ? 'Disattiva' : 'Riattiva'}</button></td></tr>`).join('')
        || '<tr><td colspan="7" class="sottotesto">Nessuna commessa AZW nelle fatture degli ultimi 48 mesi.</td></tr>';
}
$('corpo-consulenti').addEventListener('click', async e => {
    const tr = e.target.closest('tr'); if (!tr || !tr.dataset.codice) return;
    const c = consulenti.find(x => x.codice === tr.dataset.codice);
    let attivo = c.attivo;
    if (e.target.classList.contains('btn-co-attivo')) attivo = !c.attivo;
    else if (!e.target.classList.contains('btn-co-salva')) return;
    try {
        await post('/api/clienti-servizio/consulenti/' + encodeURIComponent(c.codice),
            { nomeDaMostrare: tr.querySelector('.co-nome').value, nonConsulente: tr.querySelector('.co-non').checked, attivo });
        await caricaConsulenti();
        opzioniCaricate = false;   // il menu Consulente dell'elenco si ricarica con i nomi nuovi
        msg($('msg-consulenti'), `Salvato (${c.codice}). L’elenco dei clienti si ricalcola.`);
    } catch (x) { msg($('msg-consulenti'), x.message, true); }
});

// ── Macrosettori e settori ──
let pacchetti = [];
async function caricaMacrosettori() {
    await leggiMacrosettori();
    const opzPacchetti = sel => '<option value="">(nessun pacchetto)</option>' + pacchetti.map(p => `<option value="${p.id}"${p.id === sel ? ' selected' : ''}>${esc(p.nome)}</option>`).join('');
    $('corpo-macrosettori').innerHTML = macrosettori.map(m => `
        <div class="riquadro" data-macro="${m.idMacrosettore}" style="margin-bottom:.8rem${m.attivo ? '' : ';opacity:.5'}">
            <div style="display:flex;gap:.6rem;flex-wrap:wrap;align-items:end">
                <label>Macrosettore <input class="ms-nome" value="${esc(m.nome)}" /></label>
                <label>Parole <input class="ms-parole" value="${esc(m.parole || '')}" style="width:24rem" /></label>
                <label>Ordine <input type="number" class="ms-ordine" value="${m.ordine}" style="width:5rem" /></label>
                <button type="button" class="pulsante btn-ms-salva">Salva</button>
                <button type="button" class="pulsante pulsante-tenue btn-ms-attivo">${m.attivo ? 'Disattiva' : 'Riattiva'}</button>
            </div>
            <table class="tabella" style="margin-top:.5rem"><thead><tr><th>Settore</th><th>Pacchetto di consulenza</th><th>Parole</th><th style="width:5rem">Ordine</th><th style="width:12rem"></th></tr></thead><tbody>
            ${m.settori.map(s => `<tr data-settore="${s.idSettore}"${s.attivo ? '' : ' style="opacity:.5"'}>
                <td><input class="s-nome" value="${esc(s.nome)}" /></td>
                <td><select class="s-pacchetto">${opzPacchetti(s.idPacchetto)}</select></td>
                <td><input class="s-parole" value="${esc(s.parole || '')}" style="width:16rem" /></td>
                <td><input type="number" class="s-ordine" value="${s.ordine}" style="width:4.5rem" /></td>
                <td><button type="button" class="pulsante btn-s-salva">Salva</button>
                    <button type="button" class="pulsante pulsante-tenue btn-s-attivo" data-attivo="${s.attivo}">${s.attivo ? 'Disattiva' : 'Riattiva'}</button></td></tr>`).join('')}
            <tr data-settore=""><td><input class="s-nome" placeholder="nuovo settore" /></td><td><select class="s-pacchetto">${opzPacchetti(null)}</select></td>
                <td><input class="s-parole" style="width:16rem" /></td><td></td><td><button type="button" class="pulsante pulsante-tenue btn-s-salva">Aggiungi</button></td></tr>
            </tbody></table>
        </div>`).join('');
}
$('btn-ms-aggiungi').addEventListener('click', async () => {
    try {
        await post('/api/clienti-servizio/macrosettori', { nome: $('ms-nome').value, parole: $('ms-parole').value });
        $('ms-nome').value = ''; $('ms-parole').value = '';
        await caricaMacrosettori();
        msg($('msg-macrosettori'), 'Macrosettore aggiunto.');
    } catch (x) { msg($('msg-macrosettori'), x.message, true); }
});
$('corpo-macrosettori').addEventListener('click', async e => {
    const box = e.target.closest('[data-macro]'); if (!box) return;
    const idMacro = Number(box.dataset.macro);
    const m = macrosettori.find(x => x.idMacrosettore === idMacro);
    const tr = e.target.closest('tr');
    try {
        if (e.target.classList.contains('btn-ms-salva')) {
            await post('/api/clienti-servizio/macrosettori?id=' + idMacro, {
                nome: box.querySelector('.ms-nome').value, parole: box.querySelector('.ms-parole').value, ordine: Number(box.querySelector('.ms-ordine').value) || null
            });
        } else if (e.target.classList.contains('btn-ms-attivo')) {
            await post(`/api/clienti-servizio/macrosettori/${idMacro}/attivo?attivo=${!m.attivo}`);
        } else if (e.target.classList.contains('btn-s-salva')) {
            const id = tr.dataset.settore;
            await post('/api/clienti-servizio/settori' + (id ? '?id=' + id : ''), {
                idMacrosettore: idMacro, nome: tr.querySelector('.s-nome').value, parole: tr.querySelector('.s-parole').value,
                ordine: Number(tr.querySelector('.s-ordine')?.value) || null, idPacchetto: Number(tr.querySelector('.s-pacchetto').value) || null
            });
        } else if (e.target.classList.contains('btn-s-attivo')) {
            await post(`/api/clienti-servizio/settori/${tr.dataset.settore}/attivo?attivo=${e.target.dataset.attivo !== 'true'}`);
        } else return;
        await caricaMacrosettori();
        msg($('msg-macrosettori'), 'Salvato.');
    } catch (x) { msg($('msg-macrosettori'), x.message, true); }
});

apri('elenco');
