// Commerciale — Titoli dei controlli per il cliente (10/12/2026, docs/definizioni/analisi-titoli-cliente-controlli.md).
// Glossario (parametri e matrici) → proposte (regole + AI a lotti) → conferme. Nessuna cancellazione: si disattiva.
const $ = id => document.getElementById(id);
const esc = s => (s ?? '').toString().replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const MASSIMO = 80, OBIETTIVO = 60, PAGINA = 100;
const CATEGORIE = ['0 · non va nel titolo', '1 · patogeni e ricerche', '2 · indicatori fecali', '3 · altri microbiologici',
    '4 · chimici di sicurezza', '5 · chimico-fisici', '6 · organolettici e aspetto'];

async function api(url, opt) {
    const r = await fetch(url, opt);
    let j = null; try { j = await r.json(); } catch { }
    // 15/12/2026: senza messaggio dal server si dice almeno cosa è fallito e quando (prima compariva solo «Errore»)
    if (!r.ok) {
        const e = new Error(j?.messaggio || `Errore del programma (${r.status}${r.statusText ? ' ' + r.statusText : ''}) alle ${new Date().toLocaleTimeString('it-IT')}: ${url.split('?')[0]}. Il dettaglio è nel log.`);
        e.dati = j; throw e;
    }
    return j;
}
const post = (url, dati) => api(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(dati ?? {}) });
const piuUsati = () => Math.max(0, Number($('piu-usati').value) || 0);
function msg(el, testo, errore) { el.textContent = testo; el.style.color = errore ? '#b00' : ''; }

// ── Schede ──
let schedaAttiva = 'titoli';
document.querySelectorAll('.scheda').forEach(b => b.addEventListener('click', () => apri(b.dataset.scheda)));
function apri(nome) {
    schedaAttiva = nome;
    document.querySelectorAll('.pannello').forEach(p => p.style.display = p.id === 'pannello-' + nome ? '' : 'none');
    document.querySelectorAll('.scheda').forEach(b => b.classList.toggle('pulsante-tenue', b.dataset.scheda !== nome));
    ({ titoli: caricaTitoli, parametri: caricaParametri, matrici: caricaMatrici, invii: caricaInvii })[nome]()
        .catch(e => msg($('msg-generale'), e.message, true));
}

// ── Titoli ──
let titoli = [], mostrati = PAGINA;
function contatore(t) {
    const n = (t || '').trim().length;
    const colore = n > MASSIMO ? '#b00' : n > OBIETTIVO ? '#9a6700' : '#1a7f37';
    return `<span class="sottotesto" style="color:${colore}">${n} car.</span>`;
}
function esitiHtml(esiti) {
    if (!esiti || esiti.length === 0) return '<span style="color:#1a7f37">nessun problema</span>';
    return esiti.map(e => `<div style="color:${e.errore ? '#b00' : '#9a6700'}">${e.errore ? '✖' : '⚠'} ${esc(e.messaggio)}</div>`).join('');
}

// 14/12/2026: parametri del controllo accanto al titolo (nomi del glossario in ordine di importanza; in grassetto quelli citati)
function parametriHtml(par) {
    if (!par) return '';
    const righe = par.citabili.map(x => `<li${x.citato ? ' style="font-weight:600"' : ''}>${esc(x.nome)}</li>`)
        .concat(par.senzaGlossario.map(n => `<li style="color:#9a6700">${esc(n)} (manca glossario)</li>`));
    return `<div class="t-parametri" style="flex:0 1 15rem;min-width:11rem">
        <div class="sottotesto">Parametri${par.citabili.some(x => x.citato) ? ' (in grassetto quelli nel titolo)' : ''}</div>
        <ul style="margin:.2rem 0 0 1rem;padding:0">${righe.join('') || '<li class="sottotesto">nessuno da citare</li>'}</ul>
        ${par.nonNelTitolo ? `<div class="sottotesto">+ ${par.nonNelTitolo} che non vanno nel titolo</div>` : ''}</div>`;
}

function filtrati() {
    const stato = $('f-stato').value, matrice = $('f-matrice').value, motivo = $('f-motivo').value;
    const cerca = $('f-cerca').value.trim().toLowerCase(), conProposta = $('f-proposta').checked;
    // 15/12/2026: «Matrice cambiata» = titoli confermati che non iniziano più con la matrice del glossario.
    if (stato === 'matricecambiata') return titoli.filter(r => r.stato === 'confermato' && r.matriceCambiata
        && (!matrice || (r.matrice || '') === matrice)
        && (!cerca || String(r.idControllo) === cerca || (r.titoloArcLab + ' ' + (r.titoloConfermato || '')).toLowerCase().includes(cerca)));
    return titoli.filter(r => r.stato === stato
        && (!matrice || (r.matrice || '') === matrice)
        && (!motivo || r.motivi.includes(motivo))
        && (stato !== 'daconfermare' || !conProposta || r.titoloProposto)
        && (!cerca || String(r.idControllo) === cerca || (r.titoloArcLab + ' ' + (r.titoloProposto || '') + ' ' + (r.titoloConfermato || '')).toLowerCase().includes(cerca)));
}

function rigaTitolo(r) {
    const tr = document.createElement('tr');
    tr.dataset.id = r.idControllo;
    const testo = r.stato === 'confermato' ? r.titoloConfermato : (r.titoloProposto || '');
    const motivi = r.motivi.length ? `<div class="sottotesto">${r.motivi.map(esc).join(' · ')}</div>` : '';
    let colTitolo, colControlli, azioni;
    if (r.stato === 'mancaglossario') {
        colTitolo = `<div style="display:flex;gap:1rem;flex-wrap:wrap"><div style="flex:1 1 18rem"><div class="sottotesto">Al cliente ora: ${esc(r.titoloAlCliente)}</div></div>${parametriHtml(r.parametri)}</div>`;
        colControlli = r.mancaGlossario.map(m => `<div style="color:#9a6700">manca: ${esc(m)}</div>`).join('');
        azioni = '';
    } else {
        // 14/12/2026: titolo completo come testo che va a capo; la casella compare solo con «Modifica e conferma»
        colTitolo = `<div style="display:flex;gap:1rem;flex-wrap:wrap"><div style="flex:1 1 18rem">
            <div class="t-testo" style="font-size:1.05rem;font-weight:600;overflow-wrap:anywhere">${testo ? esc(testo) : '<span class="sottotesto">nessuna proposta</span>'}</div>
            <div class="t-editor" style="display:none;margin:.3rem 0">
                <textarea class="t-titolo" maxlength="100" rows="2" style="width:100%;font-size:1rem">${esc(testo)}</textarea>
                <button type="button" class="pulsante pulsante-tenue t-annulla">Annulla</button></div>
            <div><span class="t-conta">${contatore(testo)}</span> <span class="sottotesto">${r.stile ? 'stile ' + esc(r.stile) : ''}${r.origine ? ' · ' + esc(r.origine) : ''}</span></div>
            ${r.stato === 'confermato' && r.matriceCambiata ? `<div style="color:#9a6700">la matrice ora è «${esc(r.matrice || '')}»</div>` : ''}
            ${r.stato === 'confermato' ? `<div class="sottotesto">confermato da ${esc(r.confermatoDa || '')} ${r.dataConferma ? new Date(r.dataConferma).toLocaleDateString('it-IT') : ''}</div>`
              : `<div class="sottotesto">Al cliente ora: ${esc(r.titoloAlCliente)}</div>`}
            </div>${parametriHtml(r.parametri)}</div>`;
        colControlli = `<div class="t-esiti">${testo ? esitiHtml(r.esiti) : (r.mancaGlossario.length ? r.mancaGlossario.map(m => `<div style="color:#9a6700">manca: ${esc(m)}</div>`).join('') : '<span class="sottotesto">nessuna proposta</span>')}</div>`;
        azioni = (r.stato === 'daconfermare' && r.confermabile ? '<button type="button" class="pulsante t-conferma">Conferma</button> ' : '')
            + '<button type="button" class="pulsante pulsante-tenue t-modifica">Modifica e conferma</button>'
            + (r.stato === 'confermato' || r.titoloProposto ? ' <button type="button" class="pulsante pulsante-tenue t-auto" title="La riga si disattiva: al cliente va il titolo ArcLab ripulito">Riporta all\'automatico</button>' : '');
    }
    tr.innerHTML = `
        <td>${(r.stato === 'daconfermare' && r.confermabile) || ($('f-stato').value === 'matricecambiata' && r.matriceCambiata) ? '<input type="checkbox" class="t-sel" />' : ''}</td>
        <td class="numerico">${r.idControllo}</td>
        <td style="white-space:normal">${esc(r.titoloArcLab)}${motivi}<div class="sottotesto">${esc(r.matrice || r.matriceArcLab || '')}</div></td>
        <td class="numerico">${r.campioni2Anni}</td>
        <td style="white-space:normal">${colTitolo}</td>
        <td style="white-space:normal">${colControlli}</td>
        <td><span class="t-msg sottotesto"></span> ${azioni}</td>`;
    const input = tr.querySelector('.t-titolo');
    if (input) {
        let attesa;
        input.addEventListener('keydown', e => { if (e.key === 'Enter') e.preventDefault(); });   // il titolo è una riga sola
        input.addEventListener('input', () => {
            tr.querySelector('.t-conta').innerHTML = contatore(input.value);
            clearTimeout(attesa);
            attesa = setTimeout(async () => {
                try { tr.querySelector('.t-esiti').innerHTML = esitiHtml(await post(`/api/titoli-cliente/${r.idControllo}/verifica`, { titolo: input.value })); } catch { }
            }, 500);
        });
    }
    tr.querySelector('.t-conferma')?.addEventListener('click', () => conferma([r.idControllo]));
    const editor = tr.querySelector('.t-editor'), pulsanteModifica = tr.querySelector('.t-modifica');
    const chiudiEditor = () => {
        editor.style.display = 'none'; tr.querySelector('.t-testo').style.display = '';
        input.value = testo; tr.querySelector('.t-conta').innerHTML = contatore(testo);
        if (testo) tr.querySelector('.t-esiti').innerHTML = esitiHtml(r.esiti);
        pulsanteModifica.textContent = 'Modifica e conferma';
    };
    tr.querySelector('.t-annulla')?.addEventListener('click', chiudiEditor);
    pulsanteModifica?.addEventListener('click', async () => {
        const m = tr.querySelector('.t-msg');
        if (editor.style.display === 'none') {   // primo clic: apre la casella
            editor.style.display = ''; tr.querySelector('.t-testo').style.display = 'none';
            pulsanteModifica.textContent = 'Salva e conferma';
            input.focus(); input.setSelectionRange(input.value.length, input.value.length);
            return;
        }
        try {
            await post(`/api/titoli-cliente/${r.idControllo}/modifica`, { titolo: input.value });
            msg(m, 'confermato'); await caricaTitoli(false);
        } catch (e) {
            msg(m, e.message, true);
            if (e.dati?.esiti) tr.querySelector('.t-esiti').innerHTML = esitiHtml(e.dati.esiti);
        }
    });
    tr.querySelector('.t-auto')?.addEventListener('click', async () => {
        if (!confirm('Riportare all\'automatico? Al cliente andrà il titolo ArcLab ripulito.')) return;
        try { await post(`/api/titoli-cliente/${r.idControllo}/automatico`); await caricaTitoli(false); } catch (e) { msg(tr.querySelector('.t-msg'), e.message, true); }
    });
    return tr;
}

function disegnaTitoli() {
    const elenco = filtrati();
    const corpo = $('corpo-titoli');
    corpo.innerHTML = '';
    elenco.slice(0, mostrati).forEach(r => corpo.appendChild(rigaTitolo(r)));
    $('btn-altri').style.display = elenco.length > mostrati ? '' : 'none';
    const conta = s => titoli.filter(r => r.stato === s).length;
    const cambiate = titoli.filter(r => r.stato === 'confermato' && r.matriceCambiata).length;
    msg($('msg-titoli'), `${elenco.length} in questo elenco · da confermare ${conta('daconfermare')} · confermati ${conta('confermato')} · manca glossario ${conta('mancaglossario')}${cambiate ? ` · matrice cambiata ${cambiate}` : ''} · ${titoli.length} controlli attivi in ArcLab`);
    const inCambiate = $('f-stato').value === 'matricecambiata';
    $('btn-riproponi-sel').style.display = inCambiate ? '' : 'none';
    $('btn-conferma-sel').style.display = inCambiate ? 'none' : '';
    $('sel-tutti').checked = false;
}

async function caricaTitoli(rileggi) {
    msg($('msg-titoli'), 'Lettura di ArcLab in corso…');
    titoli = await api('/api/titoli-cliente/titoli' + (rileggi ? '?rileggi=true' : ''));
    const matrici = [...new Set(titoli.map(r => r.matrice).filter(Boolean))].sort((a, b) => a.localeCompare(b, 'it'));
    const motivi = [...new Set(titoli.flatMap(r => r.motivi))].sort();
    const scelta = (sel, valori) => { const v = sel.value; sel.innerHTML = sel.options[0].outerHTML + valori.map(x => `<option>${esc(x)}</option>`).join(''); sel.value = valori.includes(v) ? v : ''; };
    scelta($('f-matrice'), matrici);
    scelta($('f-motivo'), motivi);
    mostrati = PAGINA;
    disegnaTitoli();
}

async function conferma(ids) {
    if (ids.length === 0) { msg($('msg-titoli'), 'Seleziona almeno un titolo confermabile.', true); return; }
    try {
        const r = await post('/api/titoli-cliente/conferma', { ids });
        await caricaTitoli(false);
        msg($('msg-titoli'), `${r.riusciti} titoli confermati.` + (r.errori.length ? ' Non confermati: ' + r.errori.join(' · ') : ''), r.errori.length > 0);
    } catch (e) { msg($('msg-titoli'), e.message, true); }
}

['f-stato', 'f-matrice', 'f-motivo', 'f-proposta'].forEach(id => $(id).addEventListener('change', () => { mostrati = PAGINA; disegnaTitoli(); }));
$('f-cerca').addEventListener('input', () => { mostrati = PAGINA; disegnaTitoli(); });
$('btn-altri').addEventListener('click', () => { mostrati += PAGINA; disegnaTitoli(); });
$('sel-tutti').addEventListener('change', e => document.querySelectorAll('#corpo-titoli .t-sel').forEach(c => c.checked = e.target.checked));
// 15/12/2026: «Riproponi i selezionati» (elenco «Matrice cambiata»).
$('btn-riproponi-sel').addEventListener('click', async () => {
    const ids = [...document.querySelectorAll('#corpo-titoli .t-sel:checked')].map(c => Number(c.closest('tr').dataset.id));
    if (ids.length === 0) { msg($('msg-titoli'), 'Seleziona almeno un titolo.', true); return; }
    if (!confirm(`Riproporre ${ids.length} titoli? Tornano «Da confermare» e si ripropongono al prossimo «Proponi titoli con l'AI». Finché non li riconfermi, al cliente resta il titolo confermato di adesso.`)) return;
    try {
        const r = await post('/api/titoli-cliente/riproponi', { ids });
        await caricaTitoli(false);
        msg($('msg-titoli'), `${r.riusciti} titoli riproposti: ora sono in «Da confermare».` + (r.errori.length ? ' Non riproposti: ' + r.errori.join(' · ') : ''), r.errori.length > 0);
    } catch (e) { msg($('msg-titoli'), e.message, true); }
});
$('btn-conferma-sel').addEventListener('click', () =>
    conferma([...document.querySelectorAll('#corpo-titoli .t-sel:checked')].map(c => Number(c.closest('tr').dataset.id))));

// ── Glossario parametri ──
let parametri = [];
function disegnaParametri() {
    const stato = $('p-stato').value, giro = $('p-giro').checked, cerca = $('p-cerca').value.trim().toLowerCase();
    const elenco = parametri.filter(p => (!giro || p.neiPiuUsati)
        && (stato === '' || (stato === 'proposti' && p.nomeCliente && !p.confermato) || (stato === 'senza' && !p.nomeCliente) || (stato === 'confermati' && p.confermato))
        && (!cerca || String(p.idParametro) === cerca || (p.nomeArcLab + ' ' + (p.nomeCliente || '') + ' ' + p.denominazioni.join(' ')).toLowerCase().includes(cerca)));
    const corpo = $('corpo-parametri');
    corpo.innerHTML = '';
    for (const p of elenco.slice(0, 400)) {
        const tr = document.createElement('tr');
        tr.dataset.id = p.idParametro;
        const cat = p.categoria ?? (String(p.tipo || '').toLowerCase().includes('micro') ? 3 : 5);
        tr.innerHTML = `
            <td><input type="checkbox" class="p-sel" /></td>
            <td class="numerico">${p.idParametro}</td>
            <td style="white-space:normal">${esc(p.nomeArcLab)} <span class="sottotesto">${esc(p.tipo || '')}${p.acronimi.length ? ' · sigle ' + esc(p.acronimi.join(', ')) : ''}</span>
                <div class="sottotesto">${esc(p.denominazioni.slice(0, 3).join(' ; '))}</div></td>
            <td class="numerico">${p.controlli}</td>
            <td><input type="text" class="p-nome" value="${esc(p.nomeCliente || '')}" maxlength="60" style="width:100%" /></td>
            <td><select class="p-cat">${CATEGORIE.map((c, i) => `<option value="${i}" ${i === cat ? 'selected' : ''}>${c}</option>`).join('')}</select></td>
            <td><input type="number" class="p-prio" value="${p.priorita ?? 100}" min="0" max="999" style="width:4.5rem" /></td>
            <td>${p.confermato ? '<span style="color:#1a7f37">confermato</span>' : p.nomeCliente ? `proposto (${esc(p.origine || '')})` : '<span class="sottotesto">senza voce</span>'}</td>`;
        tr.querySelectorAll('input:not(.p-sel),select').forEach(el => el.addEventListener('input', () => tr.querySelector('.p-sel').checked = true));
        corpo.appendChild(tr);
    }
    msg($('msg-parametri'), `${elenco.length} parametri in questo elenco${elenco.length > 400 ? ' (mostrati i primi 400)' : ''} · confermati ${parametri.filter(p => p.confermato).length} su ${parametri.length}`);
    $('sel-par').checked = false;
}
async function caricaParametri() {
    msg($('msg-parametri'), 'Lettura in corso…');
    parametri = await api('/api/titoli-cliente/glossario/parametri?piuUsati=' + piuUsati());
    disegnaParametri();
}
['p-stato', 'p-giro'].forEach(id => $(id).addEventListener('change', disegnaParametri));
$('p-cerca').addEventListener('input', disegnaParametri);
$('sel-par').addEventListener('change', e => document.querySelectorAll('#corpo-parametri .p-sel').forEach(c => c.checked = e.target.checked));
$('btn-conferma-par').addEventListener('click', async () => {
    const voci = [...document.querySelectorAll('#corpo-parametri .p-sel:checked')].map(c => c.closest('tr')).map(tr => ({
        idParametro: Number(tr.dataset.id), nomeCliente: tr.querySelector('.p-nome').value.trim(),
        categoria: Number(tr.querySelector('.p-cat').value), priorita: Number(tr.querySelector('.p-prio').value) || 100
    }));
    if (voci.length === 0) { msg($('msg-parametri'), 'Seleziona almeno un parametro.', true); return; }
    try {
        const r = await post('/api/titoli-cliente/glossario/parametri', voci);
        await caricaParametri();
        msg($('msg-parametri'), `${r.riusciti} voci confermate.` + (r.errori.length ? ' Errori: ' + r.errori.join(' · ') : ''), r.errori.length > 0);
    } catch (e) { msg($('msg-parametri'), e.message, true); }
});

// ── Glossario matrici ──
let matrici = [];
function rigaMatrice(m) {
    const tr = document.createElement('tr');
    tr.dataset.idGlossario = m.idGlossario ?? '';
    tr.dataset.idMatrice = m.idMatrice ?? '';
    const famiglia = m.idMatrice == null;
    tr.innerHTML = `
        <td><input type="checkbox" class="m-sel" /></td>
        <td class="numerico">${m.idMatrice ?? ''}</td>
        <td>${famiglia ? '<em>famiglia</em>' : esc(m.nomeArcLab)}</td>
        <td class="numerico">${famiglia ? '' : m.controlli}</td>
        <td><input type="text" class="m-nome" value="${esc(m.nomeCliente || '')}" maxlength="40" style="width:100%" /></td>
        <td>${famiglia ? `<input type="text" class="m-parole" value="${esc(m.parole || '')}" maxlength="300" style="width:100%" />` : ''}</td>
        <td>${m.confermato ? '<span style="color:#1a7f37">confermata</span>' : m.nomeCliente ? `proposta (${esc(m.origine || '')})` : '<span class="sottotesto">senza voce</span>'}</td>
        <td>${m.idGlossario ? '<button type="button" class="pulsante pulsante-tenue m-disattiva">Disattiva</button>' : ''}</td>`;
    tr.querySelectorAll('input:not(.m-sel)').forEach(el => el.addEventListener('input', () => tr.querySelector('.m-sel').checked = true));
    tr.querySelector('.m-disattiva')?.addEventListener('click', async () => {
        if (!confirm('Disattivare questa voce del glossario?')) return;
        try { await post(`/api/titoli-cliente/glossario/matrici/${m.idGlossario}/disattiva`); await caricaMatrici(); } catch (e) { msg($('msg-matrici'), e.message, true); }
    });
    return tr;
}
function disegnaMatrici() {
    const giro = $('m-giro').checked;
    const elenco = matrici.filter(m => !giro || m.neiPiuUsati);
    const corpo = $('corpo-matrici');
    corpo.innerHTML = '';
    elenco.forEach(m => corpo.appendChild(rigaMatrice(m)));
    msg($('msg-matrici'), `${elenco.length} voci · confermate ${matrici.filter(m => m.confermato).length} su ${matrici.length}`);
    $('sel-mat').checked = false;
}
async function caricaMatrici() {
    msg($('msg-matrici'), 'Lettura in corso…');
    matrici = await api('/api/titoli-cliente/glossario/matrici?piuUsati=' + piuUsati());
    disegnaMatrici();
}
$('m-giro').addEventListener('change', disegnaMatrici);
$('sel-mat').addEventListener('change', e => document.querySelectorAll('#corpo-matrici .m-sel').forEach(c => c.checked = e.target.checked));
$('btn-nuova-famiglia').addEventListener('click', () => {
    const tr = rigaMatrice({ idGlossario: null, idMatrice: null, nomeCliente: '', parole: '', confermato: false });
    $('corpo-matrici').prepend(tr);
    tr.querySelector('.m-nome').focus();
});
$('btn-conferma-mat').addEventListener('click', async () => {
    const voci = [...document.querySelectorAll('#corpo-matrici .m-sel:checked')].map(c => c.closest('tr')).map(tr => ({
        idGlossario: tr.dataset.idGlossario ? Number(tr.dataset.idGlossario) : null,
        idMatrice: tr.dataset.idMatrice ? Number(tr.dataset.idMatrice) : null,
        nomeCliente: tr.querySelector('.m-nome').value.trim(),
        parole: tr.querySelector('.m-parole')?.value.trim() || null
    }));
    if (voci.length === 0) { msg($('msg-matrici'), 'Seleziona almeno una voce.', true); return; }
    try {
        const r = await post('/api/titoli-cliente/glossario/matrici', voci);
        await caricaMatrici();
        msg($('msg-matrici'), `${r.riusciti} voci confermate.` + (r.errori.length ? ' Errori: ' + r.errori.join(' · ') : ''), r.errori.length > 0);
    } catch (e) { msg($('msg-matrici'), e.message, true); }
});

// ── Invii all'AI: stima, conferma, elenco ──
let stimaInCorso = null;
async function mostraStima(tipo) {
    $('stima').style.display = 'none';
    msg($('msg-generale'), 'Calcolo del costo stimato…');
    try {
        const s = await api(`/api/titoli-cliente/stima?tipo=${tipo}&piuUsati=${piuUsati()}`);
        stimaInCorso = { tipo, piuUsati: piuUsati() };
        $('stima-testo').innerHTML = `<strong>${tipo === 'glossario' ? 'Glossario' : 'Titoli'}</strong>: ${esc(s.descrizione)}<br>`
            + `${s.richieste} richieste all'AI (${esc(s.modello)}, a lotti) · circa ${s.tokenIngresso.toLocaleString('it-IT')} token in ingresso e ${s.tokenUscita.toLocaleString('it-IT')} in uscita · `
            + `<strong>costo stimato $${s.costoUsd.toFixed(2)}</strong>`;
        $('stima-note').innerHTML = s.note.map(n => `<li>${esc(n)}</li>`).join('');
        $('btn-invia').style.display = s.richieste > 0 || s.voci > 0 ? '' : 'none';
        $('stima').style.display = '';
        msg($('msg-generale'), 'Controlla il costo stimato e premi «Invia all\'AI» per confermare.');
    } catch (e) { msg($('msg-generale'), e.message, true); }
}
$('btn-proponi-glossario').addEventListener('click', () => mostraStima('glossario'));
$('btn-proponi-titoli').addEventListener('click', () => mostraStima('titoli'));
$('btn-annulla-stima').addEventListener('click', () => { $('stima').style.display = 'none'; stimaInCorso = null; msg($('msg-generale'), ''); });
$('btn-invia').addEventListener('click', async () => {
    if (!stimaInCorso) return;
    $('btn-invia').disabled = true;
    try {
        const r = await post('/api/titoli-cliente/avvia', stimaInCorso);
        $('stima').style.display = 'none';
        msg($('msg-generale'), `Invio n. ${r.idGenerazione} partito. ${r.esito || ''} Le proposte arriveranno nella scheda «Invii all'AI».`);
        apri('invii');
    } catch (e) { msg($('msg-generale'), e.message, true); }
    finally { $('btn-invia').disabled = false; stimaInCorso = null; }
});
$('btn-rileggi').addEventListener('click', () => { if (schedaAttiva === 'titoli') caricaTitoli(true).catch(e => msg($('msg-generale'), e.message, true)); else apri(schedaAttiva); });

async function caricaInvii() {
    const invii = await api('/api/titoli-cliente/invii');
    const corpo = $('corpo-invii');
    corpo.innerHTML = invii.length ? '' : '<tr><td colspan="9" class="sottotesto">Nessun invio.</td></tr>';
    for (const g of invii) {
        const tr = document.createElement('tr');
        tr.innerHTML = `
            <td class="numerico">${g.idGenerazione}</td><td>${esc(g.tipo)}</td><td>${esc(g.stato)}</td>
            <td>${new Date(g.dataInvio).toLocaleString('it-IT')}<div class="sottotesto">${esc(g.nomeUtente || '')}</div></td>
            <td class="numerico">${g.numeroRichieste}</td>
            <td class="numerico">${g.costoStimatoUsd != null ? '$' + g.costoStimatoUsd.toFixed(2) : ''}</td>
            <td class="numerico">${g.costoUsd != null ? '$' + g.costoUsd.toFixed(2) : ''}</td>
            <td style="white-space:normal">${esc(g.esito || '')}</td>
            <td>${g.stato === 'In corso' ? '<button type="button" class="pulsante pulsante-tenue i-controlla">Controlla ora</button>' : ''}
                ${g.rileggibile ? '<button type="button" class="pulsante pulsante-tenue i-rileggi" title="Rilegge le risposte già ricevute da Anthropic e salva le proposte che mancano. Non è un nuovo invio: non costa nulla.">Rileggi risposte</button>' : ''}</td>`;
        tr.querySelector('.i-controlla')?.addEventListener('click', async () => {
            try { await post(`/api/titoli-cliente/invii/${g.idGenerazione}/controlla`); await caricaInvii(); } catch (e) { msg($('msg-generale'), e.message, true); }
        });
        // 14/12/2026: rilettura gratuita delle risposte di un invio completato
        tr.querySelector('.i-rileggi')?.addEventListener('click', async (ev) => {
            if (!confirm(`Rileggere le risposte dell'invio n. ${g.idGenerazione}? Si salvano solo le proposte che mancano; nessun nuovo invio, nessun costo.`)) return;
            ev.target.disabled = true;
            try { const r = await post(`/api/titoli-cliente/invii/${g.idGenerazione}/rileggi`); msg($('msg-generale'), r.esito); await caricaInvii(); }
            catch (e) { msg($('msg-generale'), e.message, true); ev.target.disabled = false; }
        });
        corpo.appendChild(tr);
    }
}

apri('titoli');
