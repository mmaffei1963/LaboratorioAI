// Proposta controlli — il proponente sceglie i metodi, il prezzo si somma da solo.
// 09/12/2026: ricerca dei metodi condivisa con Metodi e controlli e accorpamento di più controlli
// (docs/definizioni/definizione-proposta-controlli-preventivi.md §1).
import { collegaRicercaMetodi, idDaTestoControllo } from './ricerca-metodi.js';
import { collegaRicercaControlli } from '../ricerca-controlli.js';
const $ = id => document.getElementById(id);
const esc = s => (s ?? '').toString().replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const eur = n => (n == null ? '' : Number(n).toLocaleString('it-IT', { minimumFractionDigits: 2, maximumFractionDigits: 2 }));

async function api(url, opt) {
    const r = await fetch(url, opt);
    if (!r.ok) { let m = 'Errore'; try { m = (await r.json()).messaggio || m; } catch { } throw new Error(m); }
    return (r.headers.get('content-type') || '').includes('json') ? r.json() : r.text();
}

const chiave = m => m.nuovo
    ? `n|${(m.parametro || '').trim().toLowerCase()}|${(m.rifBiblio || '').trim().toLowerCase()}`   // 09/12/2026: metodo nuovo
    : `${m.id}|${(m.denominazioneRiga || '').trim().toLowerCase()}`;
function metodiPresenti() {
    return new Set([...$('tabella-metodi').tBodies[0].querySelectorAll('.metodo')].map(tr => tr.dataset.chiave));
}
function ricalcolaTotale() {
    let tot = 0;
    $('tabella-metodi').tBodies[0].querySelectorAll('.metodo').forEach(tr => {
        const c = parseFloat(tr.dataset.costo) || 0, s = parseFloat(tr.dataset.sconto) || 0;
        tot += c * (1 - s / 100);
    });
    $('totale-prezzo').textContent = eur(tot);
}
// 10/12/2026: perché un laboratorio esterno non si può usare (regola Attivo + Frase in ArcLab); null se si può.
function motivoLab(idLab) {
    const l = laboratori.find(x => x.id === +idLab);
    return l ? l.nonUsabile : (laboratori.length ? 'Laboratorio esterno non trovato in ArcLab' : null);
}
// Esito: 'aggiunto', 'doppio' (già presente), 'lab' (porterebbe un secondo laboratorio esterno) o 'nonusabile'
// (laboratorio non attivo o senza Frase in ArcLab). Con silenzioso = true (accorpamento) non mostra l'avviso: lo
// riassume chi chiama. controllaLab = false quando si riapre una proposta salvata o si parte da un controllo ArcLab.
function aggiungiMetodo(m, silenzioso = false, controllaLab = true) {
    if (metodiPresenti().has(chiave(m))) return 'doppio';
    if (controllaLab && m.idLabEsterno && motivoLab(m.idLabEsterno)) {
        if (!silenzioso) alert(`Metodo non aggiunto (${m.labEsterno || 'laboratorio esterno'}): ${motivoLab(m.idLabEsterno)}.`);
        return 'nonusabile';
    }
    // Un controllo può contenere metodi di un solo laboratorio esterno.
    if (m.idLabEsterno) {
        const labs = new Set([...$('tabella-metodi').tBodies[0].querySelectorAll('.metodo')]
            .map(tr => tr.dataset.idlab).filter(x => x));
        if (labs.size && !labs.has(String(m.idLabEsterno))) {
            if (!silenzioso)
                alert('Un controllo può contenere metodi di un solo laboratorio esterno.\nQuesto metodo è affidato a un laboratorio diverso da quello già presente nel controllo.');
            return 'lab';
        }
    }
    const tr = $('tpl-metodo').content.firstElementChild.cloneNode(true);
    tr.dataset.chiave = chiave(m);
    tr.dataset.idriga = m.idRiga ?? '';   // 09/12/2026: la riga salvata si aggiorna invece di essere riscritta
    tr.dataset.idmetodo = m.nuovo ? '' : m.id;
    tr.dataset.costo = m.costo ?? 0;
    tr.dataset.sconto = m.sconto ?? 0;
    tr.dataset.idunita = m.idUnita ?? '';
    tr.dataset.idlab = m.idLabEsterno ?? '';
    tr.dataset.cifre = m.cifreSignificative ?? '';
    tr.dataset.maxdec = m.maxDecimali ?? '';
    tr.dataset.acronimo = m.acronimo ?? '';
    tr.querySelector('.m-descr').textContent = m.descrizione || '';
    tr.querySelector('.m-denom').textContent = m.denominazioneRiga || '';
    tr.querySelector('.m-biblio').textContent = m.rifBiblio || '';
    tr.querySelector('.m-unita').textContent = m.unitaMisura || '';
    tr.querySelector('.m-lab').textContent = m.labEsterno || '';
    tr.querySelector('.m-cifre').textContent = m.cifreSignificative ?? '';
    tr.querySelector('.m-maxdec').textContent = m.maxDecimali ?? '';
    tr.querySelector('.m-costo').textContent = eur(m.costo);
    tr.querySelector('.m-sconto').textContent = (m.sconto ?? 0);
    if (m.nuovo) mostraMetodoNuovo(tr, m);
    tr.querySelector('.m-rimuovi').addEventListener('click', () => { tr.remove(); ricalcolaTotale(); aggiornaContenutiIn(); aggiornaPulsanteRichiesta(); });
    $('tabella-metodi').tBodies[0].appendChild(tr);
    ricalcolaTotale();
    aggiornaContenutiIn();
    aggiornaPulsanteRichiesta();
    return 'aggiunto';
}

// ── 09/12/2026: metodi non ancora in ArcLab (definizione-proposta-controlli-preventivi.md §2) ──
// Interno = «metodo interno da validare, non accreditato» (decisione 3). Esterno: «accreditato presso il laboratorio» solo
// scegliendo una riga dell'elenco prove ACCREDIA di quel laboratorio (decisione 4); il server lo ricontrolla al salvataggio.
function mostraMetodoNuovo(tr, m) {
    tr._metodo = m;
    tr.classList.add('metodo-nuovo');
    const avvisi = [...(m.avvisi || [])].filter(a => !a.startsWith('metodo interno'));
    tr.querySelector('.m-descr').innerHTML = `<strong style="color:#B42318">NUOVO</strong> ${esc(m.parametro)}${m.matrice ? ' (' + esc(m.matrice) + ')' : ''}`
        + (m.notaNuovo ? `<div class="sottotesto">${esc(m.notaNuovo)}</div>` : '')
        + (avvisi.length ? `<div class="sottotesto" style="color:#B45309">⚠ ${esc(avvisi.join('; '))}</div>` : '');
    tr.querySelector('.m-denom').textContent = m.parametro || '';
    tr.querySelector('.m-lab').innerHTML = m.idLabEsterno
        ? `${esc(m.labEsterno)}<div class="sottotesto">${m.accreditatoLab ? 'accreditato presso il laboratorio (elenco ACCREDIA)' : 'non accreditato presso il laboratorio'}</div>`
        : '<span style="color:#B42318;font-weight:600">interno – metodo da validare, non accreditato</span>';
    if (m.accreditatoLab && m.testoRigaAccredia) tr.querySelector('.m-lab').title = 'Riga ACCREDIA: ' + m.testoRigaAccredia;
    tr.querySelector('.m-cifre').textContent = '—';
    tr.querySelector('.m-maxdec').textContent = '—';
    const btn = tr.querySelector('.m-modifica');
    btn.classList.remove('nascosto');
    btn.addEventListener('click', () => modificaMetodoNuovo(tr));
}

let laboratori = [];            // [{id, nome, monitorato, sospeso, elenco, numeroRevisione}]
let sceltaAccredia = null;      // {idRevisione, riga} scelta dall'elenco ACCREDIA
let sospeseTrovate = [];        // prove sospese con la stessa norma (ultima ricerca)
let rigaInModifica = null;      // riga «metodo nuovo» che si sta modificando
async function caricaLaboratori() {
    try { laboratori = await api('/api/controlli/laboratori'); } catch (e) { console.error('laboratori', e); return; }
    const sel = $('n-lab');
    sel.innerHTML = '<option value="">Interno (MARE.A) – metodo da validare</option>' + laboratori
        .slice().sort((a, b) => a.nome.localeCompare(b.nome, 'it'))
        .map(l => l.nonUsabile
            ? `<option value="${l.id}" disabled>${esc(l.nome)} – ${esc(l.nonUsabile)}</option>`   // 10/12/2026: non si può scegliere
            : `<option value="${l.id}">${esc(l.nome)}${l.sospeso ? ' – SOSPESO' : ''}${!l.monitorato ? ' – non monitorato' : !l.elenco ? ' – senza elenco ACCREDIA' : ''}</option>`).join('');
}
function azzeraAccredia(testo) {
    sceltaAccredia = null; sospeseTrovate = [];
    $('n-accr-scelta').textContent = testo || 'Non accreditato presso il laboratorio (finché non scegli una riga dell\'elenco ACCREDIA).';
    $('n-accredia-esito').innerHTML = '';
}
function aggiornaTipoNuovo() {
    const esterno = !!$('n-lab').value;
    $('n-interno').classList.toggle('nascosto', esterno);
    $('n-accredia-box').classList.toggle('nascosto', !esterno);
    azzeraAccredia();
}
async function cercaAccredia() {
    const lab = +$('n-lab').value;
    if (!lab) return;
    const q = new URLSearchParams({ lab, norma: $('n-norma').value.trim(), parametro: $('n-parametro').value.trim() });
    let r;
    try { r = await api('/api/controlli/accredia?' + q); } catch (e) { alert(e.message); return; }
    const box = $('n-accredia-esito');
    if (r.messaggio) { box.textContent = r.messaggio; return; }
    sospeseTrovate = r.sospese || [];
    let html = `Elenco prove ACCREDIA, revisione ${r.numeroRevisione ?? '?'}${r.dataEmissione ? ' del ' + new Date(r.dataEmissione).toLocaleDateString('it-IT') : ''}.`;
    if (r.sospeso) html += ' <strong style="color:#B42318">Laboratorio con accreditamento SOSPESO.</strong>';
    if (sospeseTrovate.length) html += ` <strong style="color:#B45309">Prove sospese con questa norma: ${sospeseTrovate.map(x => esc([x.prova, x.norma, x.matrice].filter(Boolean).join(' · '))).join('; ')}.</strong>`;
    html += r.righe.length
        ? '<div style="max-height:14rem;overflow:auto;margin-top:0.3rem">' + r.righe.map((x, i) =>
            `<div style="display:flex;gap:0.4rem;align-items:flex-start;padding:2px 0"><button type="button" class="pulsante pulsante-tenue" data-riga="${i}" style="padding:0 .4rem">scegli</button><span>${esc(x.riga)}</span></div>`).join('') + '</div>'
        : '<div>Nessuna riga dell\'elenco somiglia a norma e parametro: il metodo resta «non accreditato».</div>';
    html += '<div style="margin-top:0.3rem"><button type="button" class="pulsante pulsante-tenue" id="n-nessuna">Nessuna riga corrisponde: non accreditato</button></div>';
    box.innerHTML = html;
    box.querySelectorAll('[data-riga]').forEach(b => b.addEventListener('click', () => {
        const x = r.righe[+b.dataset.riga];
        sceltaAccredia = { idRevisione: r.idRevisione, riga: x.riga };
        $('n-accr-scelta').innerHTML = `<strong style="color:#1a7f37">Accreditato presso il laboratorio</strong> (riga ACCREDIA: «${esc(x.riga)}»)`;
    }));
    $('n-nessuna').addEventListener('click', () => { sceltaAccredia = null; $('n-accr-scelta').textContent = 'Non accreditato presso il laboratorio.'; });
}
function svuotaNuovo() {
    for (const id of ['n-parametro', 'n-matrice', 'n-norma', 'n-unita', 'n-costo', 'n-note']) $(id).value = '';
    $('n-lab').value = '';
    rigaInModifica = null;
    $('n-aggiungi').textContent = 'Aggiungi metodo nuovo';
    aggiornaTipoNuovo();
}
function modificaMetodoNuovo(tr) {
    const m = tr._metodo;
    $('n-parametro').value = m.parametro || ''; $('n-matrice').value = m.matrice || ''; $('n-norma').value = m.rifBiblio || '';
    $('n-lab').value = m.idLabEsterno || ''; $('n-unita').value = m.unitaMisura || ''; $('n-costo').value = m.costo ?? ''; $('n-note').value = m.notaNuovo || '';
    aggiornaTipoNuovo();
    if (m.accreditatoLab) {
        sceltaAccredia = { idRevisione: m.idRevisioneAccredia, riga: m.testoRigaAccredia };
        $('n-accr-scelta').innerHTML = `<strong style="color:#1a7f37">Accreditato presso il laboratorio</strong> (riga ACCREDIA: «${esc(m.testoRigaAccredia)}»)`;
    }
    rigaInModifica = tr;
    $('n-aggiungi').textContent = 'Aggiorna metodo nuovo';
    $('dett-nuovo').open = true;
    $('dett-nuovo').scrollIntoView({ behavior: 'smooth', block: 'start' });
}
function aggiungiMetodoNuovo() {
    const parametro = $('n-parametro').value.trim(), norma = $('n-norma').value.trim(), costo = $('n-costo').value;
    if (!parametro || !norma || costo === '') { alert('Per un metodo nuovo servono parametro, norma/metodo e costo proposto.'); return; }
    const lab = laboratori.find(l => l.id === +$('n-lab').value);
    const avvisi = [];
    if (lab?.sospeso) avvisi.push('laboratorio con accreditamento sospeso (ACCREDIA)');
    if (lab && sospeseTrovate.length) avvisi.push('norma tra le prove sospese del laboratorio');
    if (lab && !lab.monitorato) avvisi.push('laboratorio non monitorato in Laboratori esterni: accreditamento non verificabile');
    const m = {
        nuovo: true, idRiga: rigaInModifica?._metodo?.idRiga ?? null,
        parametro, matrice: $('n-matrice').value.trim() || null, rifBiblio: norma,
        idLabEsterno: lab?.id ?? null, labEsterno: lab?.nome ?? null,
        unitaMisura: $('n-unita').value.trim() || null, costo: parseFloat(costo) || 0, sconto: 0,
        notaNuovo: $('n-note').value.trim() || null,
        accreditatoLab: !!(lab && sceltaAccredia), idRevisioneAccredia: lab && sceltaAccredia ? sceltaAccredia.idRevisione : null,
        testoRigaAccredia: lab && sceltaAccredia ? sceltaAccredia.riga : null, avvisi
    };
    const vecchia = rigaInModifica, dopo = vecchia?.nextSibling ?? null;
    if (vecchia) vecchia.remove();
    const esito = aggiungiMetodo(m);
    if (esito !== 'aggiunto') {
        if (vecchia) $('tabella-metodi').tBodies[0].insertBefore(vecchia, dopo);
        if (esito === 'doppio') alert('Questo metodo nuovo (stesso parametro e norma) è già nella proposta.');
        return;
    }
    if (vecchia) {   // la riga aggiornata torna al suo posto
        const nuova = $('tabella-metodi').tBodies[0].lastElementChild;
        $('tabella-metodi').tBodies[0].insertBefore(nuova, dopo);
    }
    svuotaNuovo();
}

// «Crea richiesta al laboratorio esterno» (decisione 6): solo con metodi nuovi esterni e proposta salvata.
function aggiornaPulsanteRichiesta() {
    const b = $('btn-richiesta');
    if (!b) return;
    const esterni = [...$('tabella-metodi').tBodies[0].querySelectorAll('.metodo')].some(tr => tr._metodo?.nuovo && tr._metodo.idLabEsterno);
    b.classList.toggle('nascosto', !esterni);
}
async function creaRichiesta() {
    const r = await salva();
    if (!r) return;
    location.href = '/RichiesteEsterne/Modifica?daProposta=' + r.idPropostaControllo;
}

// ── 09/12/2026: controlli ArcLab che contengono già tutti i metodi scelti (più altri) ──
let timerContenuti = null;
function aggiornaContenutiIn() {
    clearTimeout(timerContenuti);
    timerContenuti = setTimeout(async () => {
        const box = $('contenuti-in');
        const ids = [...new Set(idMetodiSelezionati())];
        if (!ids.length) { box.classList.add('nascosto'); return; }
        let trovati;
        try {
            trovati = await api('/api/controlli/contenuti-in', { method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ idMetodi: ids, escludiIdControllo: +$('p-id-esistente').value || null }) });
        } catch { box.classList.add('nascosto'); return; }
        if (!trovati.length) { box.classList.add('nascosto'); return; }
        box.innerHTML = '<strong>Controlli ArcLab che contengono già tutti questi metodi:</strong> ' + trovati.map(c =>
            `${esc(c.controllo)} (ID ${c.idControllo}, ${c.uguale ? 'stessi metodi' : c.numeroMetodi + ' metodi'})`).join(' · ');
        box.classList.remove('nascosto');
    }, 400);
}

// 09/12/2026: catalogo dei metodi attivi con la ricerca a suggerimenti di Metodi e controlli.
// Ogni voce del catalogo è riportata alla forma del modulo condiviso (idMetodo, riferimentoNormativo, …) e conserva
// i dati di riga della proposta (costo, unità, laboratorio, cifre significative).
let catalogo = [];
async function caricaCatalogo() {
    try {
        const cat = await api('/api/controlli/metodi');
        catalogo = cat.map(v => ({
            ...v, idMetodo: v.id, riferimentoNormativo: v.rifBiblio, laboratorioEsterno: v.labEsterno
        }));
    } catch (e) { console.error('catalogo metodi', e); }
}
collegaRicercaMetodi({
    campo: $('m-input'),
    box: $('m-suggerimenti'),
    metodi: () => catalogo,
    esclusi: () => new Set(idMetodiSelezionati()),
    scegli: m => aggiungiMetodo(m)
});

// ── Modifica di un controllo esistente (attivo) ──
let mappaControlli = {};
let nomeControlloDiPartenza = '';   // nome del controllo caricato: non riutilizzabile tale e quale
async function caricaControlliAttivi() {
    try {
        const attivi = await api('/api/controlli/attivi');
        mappaControlli = {};
        $('lista-controlli-attivi').innerHTML = attivi.map(c => {
            const label = `${c.idControllo} — ${c.controllo}`;
            mappaControlli[label.trim().toLowerCase()] = c;
            return `<option value="${esc(label)}"></option>`;
        }).join('');
    } catch (e) { console.error('controlli attivi', e); }
}
// Controllo scritto nel campo: scelto dalla tendina («123 — nome») oppure solo l'ID.
function controlloDaCampo(id) {
    const t = $(id).value.trim();
    const c = mappaControlli[t.toLowerCase()];
    if (c) return c;
    const n = idDaTestoControllo(t);
    return n ? (Object.values(mappaControlli).find(x => x.idControllo === n) ?? { idControllo: n, controllo: `controllo ${n}` }) : null;
}
const rigaInMetodo = r => ({
    id: r.id, descrizione: r.descrizione, acronimo: r.acronimo, denominazioneRiga: r.denominazioneRiga, rifBiblio: r.rifBiblio,
    unitaMisura: r.unitaMisura, idUnita: r.idUnita, costo: r.costo,
    idLabEsterno: r.idLabEsterno, labEsterno: r.labEsterno,
    cifreSignificative: r.cifreSignificative, maxDecimali: r.maxDecimali
});

async function caricaEsistente() {
    const c = controlloDaCampo('c-esistente');
    if (!c) return;
    const righe = await api('/api/controlli/righe-esistente?idControllo=' + c.idControllo);
    $('p-id-esistente').value = c.idControllo;
    $('p-nome').value = c.controllo;
    $('tabella-metodi').tBodies[0].innerHTML = '';
    righe.forEach(r => aggiungiMetodo(rigaInMetodo(r), false, false));
    const bloccati = [...new Set(righe.filter(r => r.idLabEsterno && motivoLab(r.idLabEsterno)).map(r => `${r.labEsterno}: ${motivoLab(r.idLabEsterno)}`))];
    if (bloccati.length) alert('Attenzione: la proposta si potrà salvare ma non approvare finché non cambi laboratorio o lo sistemi in ArcLab.\n' + bloccati.join('\n'));
    nomeControlloDiPartenza = c.controllo || '';
    $('c-esistente-info').textContent = `Stai partendo dal controllo ${c.idControllo} — ${c.controllo}. Aggiungi o rimuovi metodi; se ne crei uno nuovo cambia il nome, poi salva/genera.`;
    $('form-titolo').textContent = 'Modifica controllo ' + c.controllo;
}

// 09/12/2026 (Zatterin): accorpare. I metodi di un altro controllo si aggiungono a quelli in tabella, senza doppioni
// (stesso metodo già presente, anche con un'altra denominazione di riga); quelli di un secondo laboratorio esterno
// restano fuori e lo si dice. Nelle note si annota da quali controlli vengono i metodi.
async function accorpa() {
    const c = controlloDaCampo('c-accorpa');
    if (!c) { alert('Scegli il controllo dall\'elenco o scrivi il suo ID.'); return; }
    let righe;
    try { righe = await api('/api/controlli/righe-esistente?idControllo=' + c.idControllo); }
    catch (e) { alert(e.message); return; }
    if (!righe.length) { alert(`Il controllo ${c.idControllo} non ha metodi.`); return; }
    const presenti = new Set(idMetodiSelezionati());
    let aggiunti = 0, doppi = 0;
    const fuoriLab = [], nonUsabili = [];
    for (const r of righe) {
        if (presenti.has(r.id)) { doppi++; continue; }
        const esito = aggiungiMetodo(rigaInMetodo(r), true);
        if (esito === 'aggiunto') { aggiunti++; presenti.add(r.id); }
        else if (esito === 'lab') fuoriLab.push(`${r.denominazioneRiga || r.descrizione} (${r.labEsterno})`);
        else if (esito === 'nonusabile') nonUsabili.push(`${r.denominazioneRiga || r.descrizione} (${r.labEsterno}: ${motivoLab(r.idLabEsterno)})`);
        else doppi++;
    }
    const nota = `Accorpa: ${c.idControllo} ${c.controllo}`;
    if (aggiunti && !($('p-note').value || '').includes(nota))
        $('p-note').value = [$('p-note').value, nota].filter(x => x && x.trim()).join(' · ');
    $('c-accorpa').value = '';
    let msg = `Dal controllo ${c.idControllo} — ${c.controllo}: aggiunti ${aggiunti} metodi`;
    if (doppi) msg += `, ${doppi} già presenti`;
    msg += '.';
    if (fuoriLab.length) msg += `\n\nNon aggiunti perché affidati a un altro laboratorio esterno (un controllo può averne uno solo):\n• ${fuoriLab.join('\n• ')}`;
    if (nonUsabili.length) msg += `\n\nNon aggiunti perché il laboratorio esterno non si può usare:\n• ${nonUsabili.join('\n• ')}`;
    alert(msg);
}

function raccogli() {
    return {
        idPropostaControllo: +$('p-id').value || null,
        codiceLocale: $('p-codice').value || null,
        controllo: $('p-nome').value || null,
        note: $('p-note').value || null,
        origine: 'consulente',
        righe: [...$('tabella-metodi').tBodies[0].querySelectorAll('.metodo')].map((tr, i) => tr._metodo?.nuovo ? {
            // 09/12/2026: metodo nuovo
            idPropostaRigaMetodo: tr._metodo.idRiga ?? null, progressivo: i + 1, idMetodoArcLab: null, metodoNuovo: true,
            parametro: tr._metodo.parametro, matrice: tr._metodo.matrice, rifBiblio: tr._metodo.rifBiblio,
            denominazioneRiga: tr._metodo.parametro, costoMetodoEuro: tr._metodo.costo, scontoRiga: 0,
            unitaMisura: tr._metodo.unitaMisura, idLabEsternoArcLab: tr._metodo.idLabEsterno, labEsterno: tr._metodo.labEsterno,
            accreditatoLab: !!tr._metodo.accreditatoLab, idRevisioneAccredia: tr._metodo.idRevisioneAccredia, testoRigaAccredia: tr._metodo.testoRigaAccredia,
            noteMetodoNuovo: tr._metodo.notaNuovo, cifreSignificative: null, maxDecimali: null
        } : ({
            idPropostaRigaMetodo: tr.dataset.idriga ? +tr.dataset.idriga : null,   // 09/12/2026
            progressivo: i + 1,
            idMetodoArcLab: +tr.dataset.idmetodo,
            metodo: tr.querySelector('.m-descr').textContent || null,
            denominazioneRiga: tr.querySelector('.m-denom').textContent || null,
            rifBiblio: tr.querySelector('.m-biblio').textContent || null,
            costoMetodoEuro: parseFloat(tr.dataset.costo) || null,
            scontoRiga: parseFloat(tr.dataset.sconto) || 0,
            idUnitaArcLab: tr.dataset.idunita ? +tr.dataset.idunita : null,
            unitaMisura: tr.querySelector('.m-unita').textContent || null,
            idLabEsternoArcLab: tr.dataset.idlab ? +tr.dataset.idlab : null,
            labEsterno: tr.querySelector('.m-lab').textContent || null,
            cifreSignificative: tr.dataset.cifre !== '' ? +tr.dataset.cifre : null,
            maxDecimali: tr.dataset.maxdec !== '' ? +tr.dataset.maxdec : null
        }))
    };
}

// parametri (descrizioni + sigla) attualmente nel controllo, per la proposta del nome
const parametriSelezionati = () => [...$('tabella-metodi').tBodies[0].querySelectorAll('.metodo')]
    .map(tr => {
        if (tr._metodo?.nuovo) return tr._metodo.parametro;   // 09/12/2026
        const d = tr.querySelector('.m-descr').textContent, a = (tr.dataset.acronimo || '').trim();
        return a ? `${d} [${a}]` : d;
    }).filter(Boolean);
const idMetodiSelezionati = () => [...$('tabella-metodi').tBodies[0].querySelectorAll('.metodo')]
    .map(tr => +tr.dataset.idmetodo).filter(x => x > 0);   // 09/12/2026: i metodi nuovi non hanno ID ArcLab

// segnala se esiste già un controllo con lo stesso insieme di metodi
async function controllaDuplicati() {
    const ids = idMetodiSelezionati();
    if (!ids.length) return true;
    let dup;
    try { dup = await api('/api/controlli/duplicati', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ idMetodi: ids, escludiIdControllo: +$('p-id-esistente').value || null }) }); }
    catch { return true; }   // in caso di errore non blocco
    if (!dup.length) return true;
    const elenco = dup.map(d => `• ${d.controllo} (id ${d.idControllo})`).join('\n');
    return confirm(`Esiste già un controllo con gli stessi metodi:\n${elenco}\n\nVuoi salvare comunque la proposta?`);
}

async function proponiNome() {
    const parametri = parametriSelezionati();
    if (!parametri.length) { alert('Aggiungi prima qualche metodo.'); return; }
    const btn = $('btn-nome-ai'); btn.disabled = true; const t = btn.textContent; btn.textContent = '…';
    try {
        const r = await api('/api/controlli/proponi-nome', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ parametri }) });
        if (r.nome && confirm(`Nome proposto:\n\n"${r.nome}"\n\nVuoi usarlo?`)) $('p-nome').value = r.nome;
    } catch (e) { alert(e.message); }
    finally { btn.disabled = false; btn.textContent = t; }
}

async function salva() {
    const corpo = raccogli();
    if (!corpo.controllo) { alert('Indicare il nome del controllo.'); return null; }
    if (!corpo.righe.length) { alert('Aggiungi almeno un metodo.'); return null; }
    const senzaArrot = corpo.righe.filter(r => !r.metodoNuovo && (r.cifreSignificative == null || r.maxDecimali == null));
    if (senzaArrot.length) { alert('Cifre significative / MaxDecimali mancanti su:\n• ' + senzaArrot.map(r => r.denominazioneRiga || r.metodo).join('\n• ')); return null; }
    if (nomeControlloDiPartenza && corpo.controllo.trim().toLowerCase() === nomeControlloDiPartenza.trim().toLowerCase()) {
        alert(`Hai caricato il controllo "${nomeControlloDiPartenza}": per proporne uno nuovo devi cambiargli il nome.`);
        return null;
    }
    if (!await controllaDuplicati()) return null;
    try {
        const r = await api('/api/controlli/salva', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) });
        $('p-id').value = r.idPropostaControllo; $('p-codice').value = r.codiceLocale;
        $('form-stato').textContent = 'Stato: ' + r.stato;
        if (r.tornataDaApprovare)
            alert('Hai cambiato i metodi di una proposta approvata: torna «Da approvare» e va riapprovata. Finché non è riapprovata non si usa in preventivi nuovi; i preventivi già fatti restano sulla versione approvata.');
        await apri(r.idPropostaControllo, false);   // 09/12/2026: rilegge le righe con il loro ID (aggiornate, non riscritte)
        caricaRegistro();
        return r;
    } catch (e) { alert(e.message); return null; }
}

async function approva() {
    // 09/12/2026: metodi interni nuovi → approvazione obbligatoria del responsabile di laboratorio (decisione 3)
    const interni = [...$('tabella-metodi').tBodies[0].querySelectorAll('.metodo')].filter(tr => tr._metodo?.nuovo && !tr._metodo.idLabEsterno);
    if (interni.length && !confirm(`La proposta contiene ${interni.length} metodi interni da validare, non accreditati:\n• ${interni.map(tr => tr._metodo.parametro).join('\n• ')}\n\nLi approvi come responsabile di laboratorio?`)) return;
    const r = await salva();
    if (!r) return;
    try {
        const esito = await api(`/api/controlli/${r.idPropostaControllo}/approva`, { method: 'POST' });
        // In caso di errore l'endpoint risponde comunque con lo stato aggiornato (Approvato, non
        // Trasmesso): api() lo scarta perché la risposta è un errore HTTP, quindi lo si ricava qui.
        $('form-stato').textContent = 'Stato: ' + esito.stato;
    } catch (e) {
        alert(e.message);
        $('form-stato').textContent = 'Stato: Approvato';
        caricaRegistro();
        return;
    }
    alert('Proposta approvata: email con i dati per ArcLab inviata.');
    $('pannello-form').classList.add('nascosto');
    caricaRegistro();
}

function nuova() {
    $('p-id').value = ''; $('p-codice').value = ''; $('p-id-esistente').value = '';
    $('c-esistente').value = ''; $('c-esistente-info').textContent = ''; nomeControlloDiPartenza = '';
    $('p-nome').value = ''; $('p-note').value = '';
    $('m-input').value = ''; $('c-accorpa').value = '';
    $('tabella-metodi').tBodies[0].innerHTML = ''; ricalcolaTotale(); aggiornaContenutiIn();
    svuotaNuovo(); aggiornaPulsanteRichiesta();
    $('form-titolo').textContent = 'Nuova proposta'; $('form-stato').textContent = '';
    $('pannello-form').classList.remove('nascosto');
}

async function apri(id, scorri = true) {
    const p = await api('/api/controlli/' + id);
    $('p-id').value = p.idPropostaControllo; $('p-codice').value = p.codiceLocale;
    nomeControlloDiPartenza = '';
    $('p-id-esistente').value = p.idControlloEsistenteArcLab || '';
    $('c-esistente-info').textContent = p.idControlloEsistenteArcLab ? `Modifica del controllo ArcLab ${p.idControlloEsistenteArcLab}.` : '';
    $('p-nome').value = p.controllo || ''; $('p-note').value = p.note || '';
    $('tabella-metodi').tBodies[0].innerHTML = '';
    (p.righe || []).forEach(r => aggiungiMetodo(r.metodoNuovo ? {
        // 09/12/2026: metodo nuovo
        nuovo: true, idRiga: r.idPropostaRigaMetodo, parametro: r.parametro, matrice: r.matrice, rifBiblio: r.rifBiblio,
        idLabEsterno: r.idLabEsternoArcLab, labEsterno: r.labEsterno, unitaMisura: r.unitaMisura, costo: r.costoMetodoEuro, sconto: r.scontoRiga,
        notaNuovo: r.noteMetodoNuovo, accreditatoLab: r.accreditatoLab, idRevisioneAccredia: r.idRevisioneAccredia,
        testoRigaAccredia: r.testoRigaAccredia, avvisi: r.avvisi
    } : {
        idRiga: r.idPropostaRigaMetodo,
        id: r.idMetodoArcLab, descrizione: r.metodo, denominazioneRiga: r.denominazioneRiga, rifBiblio: r.rifBiblio,
        unitaMisura: r.unitaMisura, idUnita: r.idUnitaArcLab, costo: r.costoMetodoEuro, sconto: r.scontoRiga,
        idLabEsterno: r.idLabEsternoArcLab, labEsterno: r.labEsterno,
        cifreSignificative: r.cifreSignificative, maxDecimali: r.maxDecimali
    }, false, false));   // 10/12/2026: riaprendo una proposta salvata i suoi laboratori restano (non si approva finché non vanno bene)
    const labBloccati = [...new Set((p.righe || []).filter(r => r.idLabEsternoArcLab && motivoLab(r.idLabEsternoArcLab))
        .map(r => `${r.labEsterno}: ${motivoLab(r.idLabEsternoArcLab)}`))];
    if (labBloccati.length) $('c-esistente-info').textContent = ($('c-esistente-info').textContent + ' ⚠ Non approvabile finché non cambi laboratorio o lo sistemi in ArcLab: ' + labBloccati.join('; ')).trim();
    $('form-titolo').textContent = 'Proposta ' + (p.controllo || '');
    $('form-stato').textContent = 'Stato: ' + (p.daRiapprovare ? 'Da riapprovare (modificata dopo l\'approvazione)' : p.stato);
    $('pannello-form').classList.remove('nascosto');
    if (scorri) $('pannello-form').scrollIntoView({ behavior: 'smooth', block: 'start' });
}

const badge = s => ({ Bozza: '#666', DaApprovare: '#b26a00', Approvato: '#1741b3', Trasmesso: '#1a7f37', Importato: '#1741b3' }[s] || '#666');

// 09/12/2026: abbinamento della proposta al controllo creato davvero in ArcLab
// (definizione-proposta-controlli-preventivi.md §3). Si propongono i controlli con esattamente gli stessi metodi.
async function abbina(p) {
    if (!p) return;
    let candidati = [];
    try { candidati = await api(`/api/controlli/${p.idPropostaControllo}/abbinamenti`); } catch (e) { alert(e.message); return; }
    const titolo = p.metodiDaCreare
        ? 'Controlli ArcLab con tutti i metodi già esistenti e lo stesso numero di metodi (i nuovi hanno ora un ID ArcLab):'
        : 'Controlli ArcLab con esattamente gli stessi metodi:';
    const elenco = candidati.length
        ? titolo + '\n' + candidati.slice(0, 15).map(c => `• ${c.idControllo} — ${c.controllo}`).join('\n')
        : 'Nessun controllo ArcLab corrisponde ai metodi della proposta.';
    const risposta = prompt(`Proposta ${p.codice} «${p.controllo}».\n\n${elenco}\n\nScrivi l'ID del controllo ArcLab creato da questa proposta:`,
        candidati.length ? String(candidati[0].idControllo) : (p.idControlloArcLab ? String(p.idControlloArcLab) : ''));
    if (risposta == null) return;
    const id = +String(risposta).trim();
    if (!id) { alert('Scrivi un ID numerico.'); return; }
    try {
        const r = await api(`/api/controlli/${p.idPropostaControllo}/abbina`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ idControllo: id }) });
        alert(`Proposta abbinata al controllo ${r.idControlloArcLab} — ${r.controllo}.\nNei preventivi in bozza che la contengono comparirà «trasforma in controllo esistente».`);
        caricaRegistro();
    } catch (e) { alert(e.message); }
}

async function caricaRegistro() {
    const righe = await api('/api/controlli/elenco');
    $('conteggio').textContent = righe.length + ' proposte';
    $('tabella-registro').tBodies[0].innerHTML = righe.map(p => `<tr>
        <td style="color:${badge(p.stato)};font-weight:600">${p.daRiapprovare ? 'Da riapprovare' : esc(p.stato)}</td>
        <td>${esc(p.controllo)} <span class="sottotesto">${esc(p.codice)}</span></td><td class="numerico">${p.numeroMetodi}${p.metodiDaCreare ? `<div class="sottotesto" style="color:#B42318">${p.metodiDaCreare} da creare</div>` : ''}</td><td class="numerico">${eur(p.prezzo)}</td>
        <td>${esc(p.origine)}</td><td>${p.dataCreazione ? new Date(p.dataCreazione).toLocaleDateString('it-IT') : ''}</td>
        <td>${p.importato ? 'IdControllo ' + p.idControlloArcLab : ''}</td>
        <td>
            <button class="pulsante pulsante-tenue" data-apri="${p.idPropostaControllo}">Apri</button>
            ${p.stato === 'Bozza' || p.stato === 'DaApprovare' || p.stato === 'Approvato' ? `<button class="pulsante pulsante-tenue" data-del="${p.idPropostaControllo}">Elimina</button>` : ''}
            ${p.stato === 'Approvato' || p.stato === 'Trasmesso' || p.stato === 'Importato' ? `<button class="pulsante pulsante-tenue" data-abbina="${p.idPropostaControllo}" title="Collega la proposta al controllo creato in ArcLab">${p.idControlloArcLab ? 'Cambia abbinamento' : 'Abbina a ArcLab'}</button>` : ''}
        </td></tr>`).join('') || '<tr><td colspan="8">Nessuna proposta. Premi «Nuova proposta».</td></tr>';
    document.querySelectorAll('#tabella-registro [data-apri]').forEach(b => b.addEventListener('click', () => apri(+b.dataset.apri)));
    document.querySelectorAll('#tabella-registro [data-abbina]').forEach(b => b.addEventListener('click', () =>
        abbina(righe.find(x => x.idPropostaControllo === +b.dataset.abbina))));
    document.querySelectorAll('#tabella-registro [data-del]').forEach(b => b.addEventListener('click', async () => {
        if (!confirm('Eliminare la proposta?')) return;
        await api(`/api/controlli/${b.dataset.del}/elimina`, { method: 'POST' }); caricaRegistro();
    }));
}

$('btn-nuova')?.addEventListener('click', nuova);
$('btn-annulla')?.addEventListener('click', () => $('pannello-form').classList.add('nascosto'));
$('btn-accorpa')?.addEventListener('click', accorpa);
$('c-accorpa')?.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); accorpa(); } });
// 21/12/2026 (definizione-ricerca-controlli-parametri.md): ricerca anche dai parametri, i più usati prima.
collegaRicercaControlli($('c-esistente'));
collegaRicercaControlli($('c-accorpa'));
$('c-esistente')?.addEventListener('change', caricaEsistente);
$('btn-nome-ai')?.addEventListener('click', proponiNome);
$('btn-salva')?.addEventListener('click', salva);
$('btn-approva')?.addEventListener('click', approva);
// 09/12/2026: metodi nuovi e richiesta al laboratorio esterno
$('n-lab')?.addEventListener('change', aggiornaTipoNuovo);
$('n-cerca-accredia')?.addEventListener('click', cercaAccredia);
$('n-aggiungi')?.addEventListener('click', aggiungiMetodoNuovo);
$('n-annulla')?.addEventListener('click', svuotaNuovo);
$('btn-richiesta')?.addEventListener('click', creaRichiesta);
caricaLaboratori();
caricaCatalogo();
caricaControlliAttivi();
caricaRegistro();
