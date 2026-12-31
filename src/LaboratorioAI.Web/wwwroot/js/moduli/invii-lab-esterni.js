// Invio campioni ai laboratori esterni (06/11/2026): Excel dei campioni spediti, per e-mail con copia a refertazione@.
// 19/12/2026: casella «anche gli arretrati non ancora inviati» (attiva): campioni con data di analisi prima del periodo,
// prove in attesa e nessun invio registrato (fino a 90 giorni prima); il loro numero è in cima alla pagina.
// 19/12/2026: «Segna come già inviato» sugli arretrati spediti per altra strada (data di invio, chi e quando) e
// «Annulla segnatura» nel registro, con motivo obbligatorio. Non si cancella nulla.
// 30/12/2026: «Cerca negli invii»: filtri Cliente (ricerca clienti condivisa), laboratorio, periodo di invio con scorciatoie
// e stato, su inviati, segnati a mano, arretrati e da inviare; «Esporta in Excel» di quello che si vede.
import { chiamaApi, inviaJson, testo, avvisa, occupa } from '../comune.js';
// 31/12/2026: casella «Campione / lotto» (numero di accettazione, numero del campione o testo della descrizione) e stato
// «Esitato, invio non registrato».
import { casellaCliente } from './ricerca-cliente.js';

const $ = (id) => document.getElementById(id);
const data = (d) => d ? new Date(d).toLocaleDateString('it-IT') : '—';
const dataOra = (d) => d ? new Date(d).toLocaleString('it-IT', { dateStyle: 'short', timeStyle: 'short' }) : '—';
const iso = (d) => d.toISOString().slice(0, 10);

let labs = [];
let campioni = [];
let copiaFissa = 'refertazione@mare-a.com';

async function avvia() {
    const oggi = new Date();
    const ieri = new Date(oggi); ieri.setDate(oggi.getDate() - 1);
    $('f-dal').value = iso(ieri); $('f-al').value = iso(oggi);
    try {
        const r = await chiamaApi('/api/invii-lab-esterni/laboratori');
        labs = r.laboratori; copiaFissa = r.copiaFissa;
        // 10/12/2026: laboratori non attivi o senza Frase in ArcLab: si vedono ma non si scelgono.
        $('f-lab').innerHTML = labs.map(l => `<option value="${l.id}"${l.nonUsabile ? ' disabled' : ''}>${testo(l.nome)}${l.nonUsabile ? ' – ' + testo(l.nonUsabile) : ''}</option>`).join('');
        if (labs.some(l => l.id === r.predefinito)) $('f-lab').value = String(r.predefinito);
        const t = await chiamaApi('/api/invii-lab-esterni/testi');
        $('f-oggetto').value = t.oggetto; $('f-testo').value = t.testo;
    } catch (e) { avvisa(e.message, 'errore'); }
    mostraIndirizzi();
    disegnaContatti();
    $('f-lab').addEventListener('change', () => { mostraIndirizzi(); $('pannello-risultati').classList.add('nascosto'); contaArretrati(); });
    $('f-dal').addEventListener('change', contaArretrati);
    $('f-arretrati').addEventListener('change', () => $('pannello-risultati').classList.add('nascosto'));
    contaArretrati();
    $('btn-cerca').addEventListener('click', cerca);
    $('btn-tutti').addEventListener('click', () => seleziona(true));
    $('btn-nessuno').addEventListener('click', () => seleziona(false));
    $('btn-excel').addEventListener('click', scaricaExcel);
    $('btn-invia').addEventListener('click', invia);
    $('btn-segna').addEventListener('click', () => apriSegna(scelti().filter(id => campioni.find(c => c.idCampione === id)?.arretrato)));
    $('segna-no').addEventListener('click', () => $('dlg-segna').close());
    $('segna-si').addEventListener('click', segna);
    $('annulla-no').addEventListener('click', () => $('dlg-annulla').close());
    $('annulla-si').addEventListener('click', annulla);
    $('dett-registro').addEventListener('toggle', () => { if ($('dett-registro').open) caricaRegistro(); });
    avviaStorico();
}

const conArretrati = () => $('f-arretrati').checked;
const filtri = () => `idLab=${$('f-lab').value}&dal=${$('f-dal').value}&al=${$('f-al').value}&arretrati=${conArretrati()}`;

// Numero degli arretrati del laboratorio scelto, in cima alla pagina.
let nConta = 0;
async function contaArretrati() {
    const el = $('avviso-arretrati'), n = ++nConta;
    if (!$('f-lab').value || !$('f-dal').value) { el.classList.add('nascosto'); return; }
    try {
        const r = await chiamaApi(`/api/invii-lab-esterni/arretrati?idLab=${$('f-lab').value}&dal=${$('f-dal').value}`);
        if (n !== nConta) return;
        el.innerHTML = r.campioni === 0
            ? `Nessun arretrato per ${testo(labCorrente()?.nome ?? 'questo laboratorio')}.`
            : `<strong>Arretrati non ancora inviati: ${r.campioni} ${r.campioni === 1 ? 'campione' : 'campioni'}</strong> per ${testo(labCorrente()?.nome ?? 'questo laboratorio')}
               <span class="sottotesto">(data di analisi prima del ${data($('f-dal').value)}, negli ultimi ${r.giorniIndietro} giorni, prove in attesa, nessun invio registrato qui)</span>`;
        el.style.borderLeftColor = r.campioni === 0 ? '#22C55E' : '#DC2626';
        el.style.background = r.campioni === 0 ? '#F0FDF4' : '#FEF2F2';
        el.classList.remove('nascosto');
    } catch { if (n === nConta) el.classList.add('nascosto'); }
}

const labCorrente = () => labs.find(l => l.id === Number($('f-lab').value));

function mostraIndirizzi() {
    const l = labCorrente();
    $('f-indirizzi').innerHTML = !l ? '' : l.emailDestinatari
        ? `Destinatari: <strong>${testo(l.emailDestinatari)}</strong> · in copia: ${testo([l.emailCopia, copiaFissa].filter(Boolean).join('; '))}`
        : `<span style="color:#b00">Per questo laboratorio non ci sono indirizzi e-mail: inseriscili in «Indirizzi dei laboratori» qui sotto.</span>`;
}

async function cerca() {
    const fine = occupa($('btn-cerca'), 'Ricerca…');
    try {
        campioni = await chiamaApi(`/api/invii-lab-esterni/anteprima?${filtri()}`);
        disegnaCampioni();
        $('pannello-risultati').classList.remove('nascosto');
    } catch (e) { avvisa(e.message, 'errore'); }
    finally { fine(); }
}

function disegnaCampioni() {
    const nArr = campioni.filter(c => c.arretrato).length;
    $('conteggio').textContent = `(${campioni.length}${nArr ? `, di cui ${nArr} arretrati` : ''})`;
    $('tabella-campioni').querySelector('tbody').innerHTML = campioni.map(c => `<tr>
        <td><input type="checkbox" data-id="${c.idCampione}" ${c.tutteInviate ? '' : 'checked'} /></td>
        <td><strong>${testo(c.numeroCampione)}</strong></td>
        <td style="white-space:normal">${testo(c.clienteInsediamento ?? '')}</td>
        <td style="white-space:normal">${testo(c.denominazioneCampione ?? '')}</td>
        <td style="white-space:normal" class="sottotesto">${c.prove.map(p => testo(p.prova ?? '') + (p.rifMetodo ? ' – ' + testo(p.rifMetodo) : '')).join('<br>')}</td>
        <td>${data(c.dataAnalisi)}${c.arretrato ? ' <span class="etichetta" style="background:#FEE2E2;color:#B91C1C">arretrato</span>' : ''}</td>
        <td>${c.giaInviato ? `<span class="etichetta" title="${c.tutteInviate ? 'Tutte le prove già inviate' : 'Alcune prove già inviate'}">${c.perAltraStrada ? data(c.giaInviato) + ' per altra strada' : dataOra(c.giaInviato)}</span>` : '—'}
            ${c.arretrato ? `<br><button type="button" class="pulsante pulsante-tenue" data-segna="${c.idCampione}" style="margin-top:.2rem;font-size:.75rem;padding:.15rem .5rem">Segna come già inviato</button>` : ''}</td></tr>`).join('')
        || '<tr><td colspan="7" class="sottotesto">Nessun campione da inviare nel periodo.</td></tr>';
    $('tabella-campioni').querySelectorAll('[data-segna]').forEach(b => b.addEventListener('click', () => apriSegna([Number(b.dataset.segna)])));
    contaArretrati();
}

// ── Segna come già inviato (solo arretrati) ──
let daSegnare = [];
function apriSegna(ids) {
    if (ids.length === 0) { avvisa('Seleziona almeno un campione con l\'etichetta «arretrato».', 'errore'); return; }
    daSegnare = ids;
    const numeri = ids.map(id => campioni.find(c => c.idCampione === id)?.numeroCampione).filter(Boolean);
    $('segna-campioni').innerHTML = `${ids.length === 1 ? 'Campione' : ids.length + ' campioni'}: <strong>${testo(numeri.join(', '))}</strong>
        <br>Laboratorio: ${testo(labCorrente()?.nome ?? '')}`;
    $('segna-data').value = iso(new Date());
    $('segna-data').max = iso(new Date());
    $('dlg-segna').showModal();
}

async function segna() {
    if (!$('segna-data').value) { avvisa('Indica la data di invio.', 'errore'); return; }
    const fine = occupa($('segna-si'), 'Registro…');
    try {
        const r = await inviaJson('/api/invii-lab-esterni/segna-inviato', {
            idLab: Number($('f-lab').value), dal: $('f-dal').value, campioni: daSegnare, dataInvio: $('segna-data').value
        });
        $('dlg-segna').close();
        avvisa(`Segnati come già inviati: ${r.numeroCampioni} campioni (${r.numeroProve} prove).`);
        await cerca();
        if ($('dett-registro').open) caricaRegistro();
    } catch (e) { avvisa(e.message, 'errore'); }
    finally { fine(); }
}

// ── Annulla segnatura (solo «Segnato a mano» nel registro) ──
let daAnnullare = null;
function apriAnnulla(r) {
    daAnnullare = r.idInvioLaboratorioEsterno;
    $('annulla-testo').innerHTML = `Segnatura del ${data(r.dataInvio)} per <strong>${testo(r.nomeLaboratorio)}</strong>: ${r.numeroCampioni} campioni, ${r.numeroProve} prove.`;
    $('annulla-motivo').value = '';
    $('dlg-annulla').showModal();
}

async function annulla() {
    const motivo = $('annulla-motivo').value.trim();
    if (!motivo) { avvisa('Scrivi il motivo dell\'annullamento.', 'errore'); return; }
    const fine = occupa($('annulla-si'), 'Annullo…');
    try {
        await inviaJson(`/api/invii-lab-esterni/registro/${daAnnullare}/annulla`, { motivo });
        $('dlg-annulla').close();
        avvisa('Segnatura annullata: i campioni tornano tra gli arretrati.');
        caricaRegistro();
        contaArretrati();
        if (!$('pannello-risultati').classList.contains('nascosto')) await cerca();
    } catch (e) { avvisa(e.message, 'errore'); }
    finally { fine(); }
}

function seleziona(v) { $('tabella-campioni').querySelectorAll('input[type=checkbox]').forEach(x => x.checked = v); }
const scelti = () => [...$('tabella-campioni').querySelectorAll('input[type=checkbox]:checked')].map(x => Number(x.dataset.id));

function scaricaExcel() {
    const ids = scelti();
    if (ids.length === 0) { avvisa('Nessun campione selezionato.', 'errore'); return; }
    window.location.href = `/api/invii-lab-esterni/excel?${filtri()}&campioni=${ids.join(',')}`;
}

async function invia() {
    const ids = scelti();
    if (ids.length === 0) { avvisa('Nessun campione selezionato.', 'errore'); return; }
    const l = labCorrente();
    if (!l?.emailDestinatari) { avvisa('Inserisci prima gli indirizzi del laboratorio.', 'errore'); return; }
    if (!confirm(`Inviare a ${l.nome} l'Excel di ${ids.length} campioni?\nDestinatari: ${l.emailDestinatari}\nIn copia: ${[l.emailCopia, copiaFissa].filter(Boolean).join('; ')}`)) return;
    const fine = occupa($('btn-invia'), 'Invio…');
    try {
        const r = await inviaJson('/api/invii-lab-esterni/invia', {
            idLab: Number($('f-lab').value), dal: $('f-dal').value, al: $('f-al').value, campioni: ids,
            oggetto: $('f-oggetto').value, testo: $('f-testo').value, arretrati: conArretrati()
        });
        avvisa(`Inviati ${r.numeroCampioni} campioni (${r.numeroProve} prove) a ${r.destinatari}.`);
        await cerca();
        if ($('dett-registro').open) caricaRegistro();
    } catch (e) { avvisa(e.message, 'errore'); }
    finally { fine(); }
}

// ── Indirizzi dei laboratori ──
function disegnaContatti() {
    const corpo = $('tabella-contatti').querySelector('tbody');
    corpo.innerHTML = labs.map(l => `<tr data-id="${l.id}">
        <td style="white-space:normal"><strong>${testo(l.nome)}</strong> <span class="sottotesto">(${l.id})</span></td>
        <td><input type="text" data-campo="dest" value="${testo(l.emailDestinatari ?? '')}" placeholder="es. accettazione@lab.it" style="min-width:16rem" /></td>
        <td><input type="text" data-campo="copia" value="${testo(l.emailCopia ?? '')}" style="min-width:12rem" /></td>
        <td><input type="text" data-campo="note" value="${testo(l.note ?? '')}" /></td>
        <td><button type="button" class="pulsante pulsante-tenue" data-salva>Salva</button></td></tr>`).join('');
    corpo.querySelectorAll('[data-salva]').forEach(b => b.addEventListener('click', async () => {
        const tr = b.closest('tr'); const id = Number(tr.dataset.id); const l = labs.find(x => x.id === id);
        const v = (c) => tr.querySelector(`[data-campo="${c}"]`).value;
        const fine = occupa(b);
        try {
            const r = await inviaJson('/api/invii-lab-esterni/contatti', { idLabEsterno: id, nome: l.nome, emailDestinatari: v('dest'), emailCopia: v('copia'), note: v('note') });
            l.emailDestinatari = r.emailDestinatari; l.emailCopia = r.emailCopia; l.note = v('note');
            avvisa(`Indirizzi di ${l.nome} salvati.`);
            mostraIndirizzi();
        } catch (e) { avvisa(e.message, 'errore'); }
        finally { fine(); }
    }));
}

// ── Registro ──
async function caricaRegistro() {
    let righe = [];
    try { righe = await chiamaApi('/api/invii-lab-esterni/registro'); } catch (e) { avvisa(e.message, 'errore'); }
    const esito = (r) => !r.perAltraStrada
        ? (r.riuscito ? 'Inviato' : `<span style="color:#b00" title="${testo(r.errore ?? '')}">Non riuscito</span>`)
        : r.annullato
            ? `<span style="color:#b00">Segnato a mano – annullato</span><div class="sottotesto">${dataOra(r.dataAnnullamento)} da ${testo(r.nomeUtenteAnnullamento ?? '')}: ${testo(r.motivoAnnullamento ?? '')}</div>`
            : `Segnato a mano<div class="sottotesto">il ${dataOra(r.dataRegistrazione)}</div>`;
    const azione = (r) => !r.perAltraStrada
        ? `<a class="pulsante pulsante-tenue" href="/api/invii-lab-esterni/registro/${r.idInvioLaboratorioEsterno}/excel">Excel</a>`
        : r.annullato ? '' : `<button type="button" class="pulsante pulsante-tenue" data-annulla="${r.idInvioLaboratorioEsterno}">Annulla segnatura</button>`;
    $('tabella-registro').querySelector('tbody').innerHTML = righe.map(r => `<tr${r.annullato ? ' style="opacity:.6"' : ''}>
        <td>${r.perAltraStrada ? data(r.dataInvio) : dataOra(r.dataInvio)}</td><td>${testo(r.nomeLaboratorio)}</td><td>${data(r.dal)} – ${data(r.al)}</td>
        <td class="numerico">${r.numeroCampioni}</td><td class="numerico">${r.numeroProve}</td>
        <td style="white-space:normal">${testo(r.destinatari)}</td><td>${testo(r.nomeUtente ?? '')}</td>
        <td style="white-space:normal">${esito(r)}</td>
        <td>${azione(r)}</td></tr>`).join('')
        || '<tr><td colspan="9" class="sottotesto">Nessun invio.</td></tr>';
    $('tabella-registro').querySelectorAll('[data-annulla]').forEach(b => b.addEventListener('click', () =>
        apriAnnulla(righe.find(r => r.idInvioLaboratorioEsterno === Number(b.dataset.annulla)))));
}

// ── Cerca negli invii (30/12/2026) ──
let casella = null;
function avviaStorico() {
    $('s-lab').innerHTML = '<option value="">tutti</option>' + labs.map(l => `<option value="${l.id}">${testo(l.nome)}</option>`).join('');
    impostaPeriodo('mese');
    casella = casellaCliente({ input: $('s-cliente'), box: $('s-suggerimenti'), parametri: () => '', cerca: cercaStorico, url: '/api/invii-lab-esterni/clienti' });
    document.querySelectorAll('[data-periodo]').forEach(b => b.addEventListener('click', () => { impostaPeriodo(b.dataset.periodo); cercaStorico(); }));
    $('s-cerca').addEventListener('click', cercaStorico);
    $('s-campione').addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); cercaStorico(); } });
    $('s-campione').addEventListener('search', () => { if ($('s-campione').value === '') cercaStorico(); });
    $('s-excel').addEventListener('click', () => { window.location.href = `/api/invii-lab-esterni/storico/excel?${filtriStorico()}`; });
    $('dett-storico').addEventListener('toggle', () => { if ($('dett-storico').open && !caricato) cercaStorico(); });
}

// Ultimo mese = da oggi a un mese fa; ultimi 3 mesi = da tre mesi fa; anno in corso = dal 1° gennaio. Sempre fino a oggi.
function impostaPeriodo(tipo) {
    const oggi = new Date(), dal = new Date(oggi);
    if (tipo === 'anno') { dal.setMonth(0, 1); }
    else dal.setMonth(oggi.getMonth() - (tipo === '3mesi' ? 3 : 1));
    $('s-dal').value = isoLocale(dal); $('s-al').value = isoLocale(oggi);
}
const isoLocale = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

function filtriStorico() {
    const p = new URLSearchParams({ dal: $('s-dal').value, al: $('s-al').value });
    if ($('s-lab').value) p.set('idLab', $('s-lab').value);
    if ($('s-stato').value) p.set('stato', $('s-stato').value);
    if ($('s-campione').value.trim()) p.set('campione', $('s-campione').value.trim());
    const id = casella?.idCliente();
    if (id) p.set('idCliente', id); else if ($('s-cliente').value.trim()) p.set('cliente', $('s-cliente').value.trim());
    return p.toString();
}

let caricato = false, nStorico = 0;
const coloreStato = { Arretrato: 'background:#FEE2E2;color:#B91C1C', DaInviare: 'background:#FEF3C7;color:#92400E',
    SegnaturaAnnullata: 'background:#F3F4F6;color:#6B7280;text-decoration:line-through',
    EsitatoSenzaInvio: 'background:#E0E7FF;color:#3730A3', NonRiuscito: 'background:#FEE2E2;color:#B91C1C' };
async function cercaStorico() {
    if (!$('s-dal').value || !$('s-al').value) { avvisa('Indica il periodo.', 'errore'); return; }
    const mio = ++nStorico, fine = occupa($('s-cerca'), 'Ricerca…');
    try {
        const r = await chiamaApi(`/api/invii-lab-esterni/storico?${filtriStorico()}`);
        if (mio !== nStorico) return;
        caricato = true;
        $('s-conteggio').textContent = `${r.totale} righe, ${r.campioni} campioni` + (r.troncato ? ` (in pagina le prime ${r.righe.length}: l'Excel le ha tutte)` : '');
        $('tabella-storico').querySelector('tbody').innerHTML = r.righe.map(x => `<tr>
            <td><strong>${testo(x.numeroCampione)}</strong>${x.denominazione ? `<div class="sottotesto" style="white-space:normal;max-width:16rem">${testo(x.denominazione)}</div>` : ''}</td>
            <td style="white-space:normal">${testo(x.cliente)}</td>
            <td style="white-space:normal">${testo(x.sede)}</td>
            <td style="white-space:normal">${testo(x.laboratorio)}</td>
            <td style="white-space:normal" class="sottotesto">${x.prove.map(testo).join('<br>')}</td>
            <td>${x.dataInvio ? (x.stato === 'SegnatoAMano' || x.stato === 'SegnaturaAnnullata' ? data(x.dataInvio) : dataOra(x.dataInvio))
                : `<span class="sottotesto">analisi ${data(x.dataAnalisi)}</span>`}</td>
            <td><span class="etichetta" style="${coloreStato[x.stato] ?? ''}">${testo(x.etichetta)}</span></td></tr>`).join('')
            || '<tr><td colspan="7" class="sottotesto">Nessun campione con questi filtri.</td></tr>';
    } catch (e) { if (mio === nStorico) avvisa(e.message, 'errore'); }
    finally { fine(); }
}

avvia();
