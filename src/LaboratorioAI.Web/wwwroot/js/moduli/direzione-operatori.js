// 21/12/2026 (Mirko): «Costo e fatturato per operatore» (menu Direzione).
// Definizione: docs/definizioni/definizione-costo-fatturato-operatori.md
const $ = id => document.getElementById(id);
const esc = s => (s ?? '').toString().replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const euro = v => v == null ? '—' : Math.round(Number(v)).toLocaleString('it-IT') + ' €';
const num = v => v == null ? '—' : Number(v).toLocaleString('it-IT', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
const dataOra = s => s ? new Date(s).toLocaleString('it-IT', { dateStyle: 'short', timeStyle: 'short' }) : '—';
const colore = v => v == null ? '' : `color:${v >= 0 ? '#1a7f37' : '#b3261e'};font-weight:600`;
let primaVolta = true;

function parametri() {
    const p = new URLSearchParams();
    if ($('f-anno').value) p.set('anno', $('f-anno').value);
    p.set('mese', $('f-mese').value);
    if ($('f-centro').value) p.set('centro', $('f-centro').value);
    if ($('f-competenza').checked) p.set('competenza', 'true');
    return p;
}

async function carica() {
    $('t-principali').innerHTML = '<tr><td class="sottotesto">Calcolo in corso… (le provvigioni maturate richiedono qualche secondo)</td></tr>';
    try {
        const r = await fetch('/api/direzione/operatori?' + parametri().toString());
        const j = await r.json();
        if (!r.ok) throw new Error(j.messaggio || 'Errore');
        if (primaVolta) {
            $('f-anno').innerHTML = j.anni.map(a => `<option ${a === j.anno ? 'selected' : ''}>${a}</option>`).join('');
            $('f-centro').innerHTML = '<option value="">Tutte</option>' + j.centri.map(c => `<option value="${esc(c.codice)}">${esc(c.codice)} ${esc(c.descrizione)}</option>`).join('');
            primaVolta = false;
        }
        $('f-competenza').disabled = $('f-mese').value !== '12';
        $('aggiornamento').innerHTML = j.importazione
            ? `Dati AZW importati il <strong>${esc(dataOra(j.importazione))}</strong>.` : '<span style="color:#b00">Nessuna importazione AZW riuscita.</span>';
        $('avvisi').innerHTML = j.avvisi.length
            ? '<ul class="nota" style="color:#7a5b00">' + j.avvisi.map(a => `<li>⚠ ${esc(a)}</li>`).join('') + '</ul>' : '';
        disegnaPrincipali(j.principali);
        disegnaLaboratorio(j.laboratorio, j.bloccoLaboratorio, j.centro);
        disegnaStruttura(j.struttura);
        disegnaNonAttribuiti(j.costiNonAttribuiti, j.ricaviNonAttribuiti);
    } catch (e) {
        $('t-principali').innerHTML = `<tr><td style="color:#b00">${esc(e.message)}</td></tr>`;
    }
}

function avvisi(o) {
    return o.avvisi.length ? ` <span title="${esc(o.avvisi.join('\n'))}" style="cursor:help">⚠</span>` : '';
}

function righeTabella(tab, intest, elenco, cella, totale) {
    const t = $(tab);
    if (!elenco.length) { t.innerHTML = '<tr><td class="sottotesto">Nessuna persona.</td></tr>'; return; }
    t.innerHTML = `<thead><tr>${intest.map(h => `<th class="${h.n ? 'numerico' : ''}">${h.t}</th>`).join('')}</tr></thead><tbody></tbody>`
        + (totale ? `<tfoot><tr>${totale}</tr></tfoot>` : '');
    const tb = t.tBodies[0];
    for (const o of elenco) {
        const tr = document.createElement('tr');
        tr.style.cursor = 'pointer';
        tr.title = 'Clicca per il dettaglio';
        tr.innerHTML = cella(o);
        tr.addEventListener('click', () => dettaglio(tr, o, intest.length));
        tb.appendChild(tr);
    }
}

function dettaglio(tr, o, colonne) {
    const succ = tr.nextElementSibling;
    if (succ?.classList.contains('riga-dettaglio')) { succ.remove(); return; }
    const d = document.createElement('tr');
    d.className = 'riga-dettaglio';
    const righe = o.dettaglio.map(x => `<tr><td>${esc(x.colonna)}</td><td><strong>${esc(x.voce)}</strong> ${esc(x.descrizioneVoce)}</td>
        <td>${esc(x.conto)}</td><td>${esc(x.centro)}</td><td class="numerico">${x.righe}</td><td class="numerico">${num(x.importo)}</td></tr>`).join('');
    d.innerHTML = `<td colspan="${colonne}" style="background:#f7f7f9">
        ${o.avvisi.length ? '<ul class="nota" style="color:#7a5b00;margin:.2rem 0">' + o.avvisi.map(a => `<li>${esc(a)}</li>`).join('') + '</ul>' : ''}
        <p class="nota">Voce ${esc(o.voce || '—')} · commesse ${esc(o.commesse || '—')} · ${o.righeCosto} righe di costo, ${o.righeRicavo} di ricavo</p>
        ${righe ? `<table class="tabella"><thead><tr><th>Colonna</th><th>Voce</th><th>Conto / origine</th><th>Area</th><th class="numerico">Righe</th><th class="numerico">Importo</th></tr></thead><tbody>${righe}</tbody></table>`
                : '<p class="sottotesto">Nessuna riga nel periodo.</p>'}</td>`;
    tr.after(d);
}

const somma = (l, k) => l.reduce((s, o) => s + Number(o[k] || 0), 0);

function disegnaPrincipali(l) {
    const intest = [{ t: 'Operatore' }, { t: 'Tipo' }, { t: 'Personale', n: 1 }, { t: 'Provvigioni', n: 1 }, { t: 'Rimborsi', n: 1 }, { t: 'Altre spese', n: 1 },
        { t: 'Costo', n: 1 }, { t: 'Fatturato', n: 1 }, { t: 'Differenza', n: 1 }, { t: 'Ricavi / costo', n: 1 }, { t: 'Provv. maturate (confronto)', n: 1 }];
    righeTabella('t-principali', intest, l, o => `<td><strong>${esc(o.nome)}</strong>${avvisi(o)}</td><td>${esc(o.tipo)}</td>
        <td class="numerico">${euro(o.personale)}</td><td class="numerico">${o.tipo === 'Commerciale' ? euro(o.provvigioni) : ''}</td>
        <td class="numerico">${euro(o.rimborsi)}</td><td class="numerico">${euro(o.altreSpese)}</td>
        <td class="numerico"><strong>${euro(o.costo)}</strong>${o.usaCompetenza && o.costoCompetenza != null ? ' <span class="sottotesto" title="costo di competenza">(c)</span>' : ''}</td>
        <td class="numerico"><strong>${euro(o.fatturato)}</strong></td>
        <td class="numerico" style="${colore(o.differenza)}">${euro(o.differenza)}</td><td class="numerico">${num(o.rapporto)}</td>
        <td class="numerico sottotesto">${o.tipo === 'Commerciale' ? euro(o.provvigioniMaturate) : ''}</td>`,
        `<td colspan="2"><strong>Totale</strong></td><td class="numerico">${euro(somma(l, 'personale'))}</td><td class="numerico">${euro(somma(l, 'provvigioni'))}</td>
         <td class="numerico">${euro(somma(l, 'rimborsi'))}</td><td class="numerico">${euro(somma(l, 'altreSpese'))}</td><td class="numerico"><strong>${euro(somma(l, 'costo'))}</strong></td>
         <td class="numerico"><strong>${euro(somma(l, 'fatturato'))}</strong></td><td colspan="3" class="sottotesto">Il fatturato dei commerciali si sovrappone a quello di chi ha svolto il lavoro.</td>`);
}

function disegnaLaboratorio(l, b, centro) {
    const area = !centro || centro === '04';
    $('blocco-lab').innerHTML = `<table class="tabella" style="max-width:48rem"><tbody>
        <tr><td>Costo delle persone del laboratorio</td><td class="numerico">${euro(b.costoPersone)}</td></tr>
        <tr><td>Fatturato delle commesse di laboratorio</td><td class="numerico">${euro(b.fatturatoCommesse)}</td></tr>
        <tr><td>Fatturato commesse / costo persone</td><td class="numerico">${num(b.rapportoCommesseSuPersone)}</td></tr>
        ${area ? `<tr><td>Costo complessivo dell'area 04 (tutte le voci: personale, materiali, analisi esterne…)</td><td class="numerico">${euro(b.costoArea)}</td></tr>
        <tr><td>Fatturato complessivo dell'area 04</td><td class="numerico">${euro(b.fatturatoArea)}</td></tr>
        <tr><td><strong>Differenza dell'area</strong></td><td class="numerico" style="${colore(b.differenzaArea)}">${euro(b.differenzaArea)}</td></tr>
        <tr><td>Ricavi / costo dell'area</td><td class="numerico">${num(b.rapportoArea)}</td></tr>` : ''}
        </tbody></table>`;
    const intest = [{ t: 'Persona' }, { t: 'Personale', n: 1 }, { t: 'Rimborsi', n: 1 }, { t: 'Altre spese', n: 1 }, { t: 'Costo', n: 1 }, { t: 'Fatturato commesse', n: 1 }];
    righeTabella('t-laboratorio', intest, l, o => `<td><strong>${esc(o.nome)}</strong>${avvisi(o)}</td>
        <td class="numerico">${euro(o.personale)}</td><td class="numerico">${euro(o.rimborsi)}</td><td class="numerico">${euro(o.altreSpese)}</td>
        <td class="numerico"><strong>${euro(o.costo)}</strong></td><td class="numerico">${euro(o.fatturato)}</td>`);
}

function disegnaStruttura(l) {
    const intest = [{ t: 'Persona' }, { t: 'Personale', n: 1 }, { t: 'Rimborsi', n: 1 }, { t: 'Altre spese', n: 1 }, { t: 'Costo', n: 1 }];
    righeTabella('t-struttura', intest, l, o => `<td><strong>${esc(o.nome)}</strong>${avvisi(o)}</td>
        <td class="numerico">${euro(o.personale)}</td><td class="numerico">${euro(o.rimborsi)}</td><td class="numerico">${euro(o.altreSpese)}</td>
        <td class="numerico"><strong>${euro(o.costo)}</strong></td>`,
        `<td><strong>Totale</strong></td><td colspan="3"></td><td class="numerico"><strong>${euro(somma(l, 'costo'))}</strong></td>`);
}

function disegnaNonAttribuiti(costi, ricavi) {
    const t = (l, etichetta) => l.length
        ? `<thead><tr><th>${etichetta}</th><th></th><th class="numerico">Righe</th><th class="numerico">Importo</th></tr></thead><tbody>`
          + l.map(x => `<tr><td><strong>${esc(x.codice)}</strong></td><td>${esc(x.descrizione)}</td><td class="numerico">${x.righe}</td><td class="numerico">${euro(x.importo)}</td></tr>`).join('')
          + `</tbody><tfoot><tr><td colspan="2"><strong>Totale</strong></td><td class="numerico">${l.reduce((s, x) => s + x.righe, 0)}</td><td class="numerico"><strong>${euro(somma(l, 'importo'))}</strong></td></tr></tfoot>`
        : '<tr><td class="sottotesto">Nessuna riga.</td></tr>';
    $('t-costi-na').innerHTML = t(costi, 'Voce');
    $('t-ricavi-na').innerHTML = t(ricavi, 'Area');
}

// ── Corrispondenze ──
const modifica = $('t-corrispondenze').dataset.modifica === '1';
let tipi = [];

async function caricaCorrispondenze() {
    const r = await fetch('/api/direzione/operatori/corrispondenze');
    const j = await r.json();
    tipi = j.tipi;
    $('dl-voci').innerHTML = j.vociPersonale.map(v => `<option value="${esc(v.codice)}">${esc(v.descrizione)}</option>`).join('');
    const t = $('t-corrispondenze');
    t.innerHTML = `<thead><tr><th>Persona</th><th>Tipo</th><th>Voce di costo</th><th>Commesse AZW</th><th>Nota (avviso)</th><th>Attiva</th><th>Ultima modifica</th>${modifica ? '<th></th>' : ''}</tr></thead><tbody></tbody>`;
    for (const o of j.operatori) t.tBodies[0].appendChild(rigaCorrispondenza(o));
}

function rigaCorrispondenza(o) {
    const tr = document.createElement('tr');
    if (o.attivo === false) tr.style.opacity = '.55';
    if (!modifica) {
        tr.innerHTML = `<td>${esc(o.nome)}</td><td>${esc(o.tipo)}</td><td>${esc(o.voceCostoAzw)}</td><td>${esc(o.commesseAzw)}</td><td>${esc(o.note)}</td>
            <td>${o.attivo ? 'sì' : 'no'}</td><td class="sottotesto">${esc(o.nomeUtenteModifica)} ${o.dataUltimaModifica ? dataOra(o.dataUltimaModifica) : ''}</td>`;
        return tr;
    }
    tr.innerHTML = `<td><input class="c-nome" maxlength="100" style="width:13rem" value="${esc(o.nome)}" /></td>
        <td><select class="c-tipo">${tipi.map(t => `<option ${o.tipo === t ? 'selected' : ''}>${t}</option>`).join('')}</select></td>
        <td><input class="c-voce" list="dl-voci" maxlength="10" style="width:5rem" value="${esc(o.voceCostoAzw)}" /></td>
        <td><input class="c-commesse" maxlength="200" style="width:11rem" value="${esc(o.commesseAzw)}" placeholder="es. LUDO;ZATT" /></td>
        <td><input class="c-note" maxlength="300" style="width:14rem" value="${esc(o.note)}" /></td>
        <td><input type="checkbox" class="c-attivo" ${o.attivo !== false ? 'checked' : ''} /></td>
        <td class="sottotesto">${esc(o.nomeUtenteModifica)} ${o.dataUltimaModifica ? dataOra(o.dataUltimaModifica) : ''}</td>
        <td><button type="button" class="pulsante pulsante-tenue c-salva">Salva</button> <span class="sottotesto c-esito"></span></td>`;
    tr.querySelector('.c-salva').addEventListener('click', async () => {
        const corpo = {
            id: o.idOperatoreCosti ?? null, nome: tr.querySelector('.c-nome').value, tipo: tr.querySelector('.c-tipo').value,
            voceCostoAzw: tr.querySelector('.c-voce').value, commesseAzw: tr.querySelector('.c-commesse').value,
            note: tr.querySelector('.c-note').value, attivo: tr.querySelector('.c-attivo').checked
        };
        const esito = tr.querySelector('.c-esito');
        esito.textContent = 'Salvataggio…'; esito.style.color = '';
        const r = await fetch('/api/direzione/operatori/corrispondenze', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(corpo) });
        const j = await r.json().catch(() => ({}));
        if (!r.ok) { esito.textContent = j.messaggio || 'Errore'; esito.style.color = '#b00'; return; }
        await caricaCorrispondenze();
        await carica();
    });
    return tr;
}

$('btn-cerca').addEventListener('click', carica);
$('f-mese').addEventListener('change', () => { $('f-competenza').disabled = $('f-mese').value !== '12'; if ($('f-competenza').disabled) $('f-competenza').checked = false; });
$('btn-excel').addEventListener('click', () => { window.location.href = '/api/direzione/operatori/excel?' + parametri().toString(); });
$('btn-nuovo')?.addEventListener('click', () => {
    const tr = rigaCorrispondenza({ nome: '', tipo: 'Consulente', attivo: true });
    $('t-corrispondenze').tBodies[0].prepend(tr);
    tr.querySelector('.c-nome').focus();
});
carica();
caricaCorrispondenze();
