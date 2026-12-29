// Referti dei laboratori esterni (29/12/2026, tappa 1): referti arrivati per email, email senza referto o con mittente
// non riconosciuto, domini dei mittenti per laboratorio, caricamento a mano, annullamento con motivo.
import { chiamaApi, inviaJson, testo, avvisa, occupa } from '../comune.js';

const $ = (id) => document.getElementById(id);
let laboratori = [];
let refertoDaAnnullare = null;

async function caricaStato() {
    try {
        const s = await chiamaApi('/api/referti-esterni/stato');
        let t = `Lettura: <strong>${testo(s.origine)}</strong>`;
        if (s.dove) t += ` (${testo(s.dove)})`;
        t += s.ultimaLettura ? ` · ultima lettura ${testo(s.ultimaLettura)}, ${s.nuoveUltimaLettura ?? 0} email nuove` : ' · nessuna lettura ancora';
        t += ` · referti da abbinare: <strong>${s.daAbbinare}</strong> su ${s.totale}`;
        if (s.nonRiconosciute > 0) t += ` · <span style="color:#B45309">${s.nonRiconosciute} email con mittente non riconosciuto</span>`;
        if (s.ultimoErrore) t += `<br><span style="color:#B91C1C">Ultimo problema (${testo(s.dataUltimoErrore)}): ${testo(s.ultimoErrore)}</span>`;
        $('stato-lettura').innerHTML = t;
        $('btn-leggi').classList.toggle('nascosto', !s.puoLeggere);
    } catch (e) { $('stato-lettura').textContent = e.message; }
}

async function caricaReferti() {
    const p = new URLSearchParams({ giorni: $('f-giorni').value });
    if ($('f-lab').value) p.set('idLab', $('f-lab').value);
    if ($('f-stato').value) p.set('stato', $('f-stato').value);
    const corpo = $('tabella-referti').querySelector('tbody');
    try {
        const righe = await chiamaApi('/api/referti-esterni/elenco?' + p);
        $('conteggio').textContent = `(${righe.length})`;
        corpo.innerHTML = righe.length === 0
            ? '<tr><td colspan="7" class="vuoto">Nessun referto nel periodo.</td></tr>'
            : righe.map(r => `
                <tr>
                    <td>${testo(r.dataArrivo)}</td>
                    <td>${testo(r.nomeLaboratorio) || '—'}</td>
                    <td><a href="/api/referti-esterni/${r.idRefertoEsterno}/pdf" target="_blank" rel="noopener">${testo(r.nomeFile)}</a>
                        <br><span class="sottotesto">${r.kb} kB${r.firmatoP7m ? ' · firmato .p7m' : ''} · impronta ${testo(r.impronta)}…</span></td>
                    <td>${testo(r.oggetto) || '<span class="sottotesto">senza oggetto</span>'}<br><span class="sottotesto">${testo(r.mittente)}${r.origine === 'Caricamento' ? ' · caricata a mano' : ''}</span></td>
                    <td>${testo(r.stato)}${r.note ? `<br><span class="sottotesto">${testo(r.note)}</span>` : ''}${r.motivoAnnullamento ? `<br><span class="sottotesto">${testo(r.nomeUtenteAnnullamento || '')}: ${testo(r.motivoAnnullamento)}</span>` : ''}</td>
                    <td>${r.abbinati.length ? r.abbinati.map(testo).join(', ') : '<span class="sottotesto">—</span>'}</td>
                    <td>${r.codiceStato !== 'Annullato' ? `<button type="button" class="pulsante pulsante-tenue" data-annulla="${r.idRefertoEsterno}" data-file="${testo(r.nomeFile)}">Annulla</button>` : ''}</td>
                </tr>`).join('');
        corpo.querySelectorAll('[data-annulla]').forEach(b => b.addEventListener('click', () => apriAnnulla(Number(b.dataset.annulla), b.dataset.file)));
    } catch (e) { avvisa(e.message, 'errore'); }
}

async function caricaEmail() {
    const corpo = $('tabella-email').querySelector('tbody');
    try {
        const righe = await chiamaApi('/api/referti-esterni/email?giorni=' + $('f-giorni').value);
        $('conteggio-email').textContent = `(${righe.length})`;
        corpo.innerHTML = righe.length === 0
            ? '<tr><td colspan="5" class="vuoto">Nessuna.</td></tr>'
            : righe.map(m => `
                <tr>
                    <td>${testo(m.data)}</td>
                    <td>${testo(m.mittente) || '—'}</td>
                    <td>${testo(m.oggetto) || '—'}</td>
                    <td>${testo(m.nomeLaboratorio) || '—'}</td>
                    <td>${testo(m.esito)}${m.messaggio ? `<br><span class="sottotesto">${testo(m.messaggio)}</span>` : ''}</td>
                </tr>`).join('');
    } catch (e) { avvisa(e.message, 'errore'); }
}

async function caricaLaboratori() {
    try {
        laboratori = await chiamaApi('/api/referti-esterni/laboratori');
        const scelto = $('f-lab').value;
        $('f-lab').innerHTML = '<option value="">Tutti</option>' + laboratori.map(l => `<option value="${l.id}">${testo(l.nome)}</option>`).join('');
        $('f-lab').value = scelto;
        $('tabella-domini').querySelector('tbody').innerHTML = laboratori.map(l => `
            <tr data-id="${l.id}">
                <td>${testo(l.nome)}${l.attivo ? '' : ' <span class="sottotesto">(non attivo in ArcLab)</span>'}${l.numeroProve === 0 ? '<br><span class="sottotesto">nessuna prova collegata in ArcLab</span>' : ''}</td>
                <td><input type="text" data-campo="domini" value="${testo(l.dominiMittente || '')}" placeholder="es. eptanord.it" style="width:100%" maxlength="1000" /></td>
                <td><input type="number" data-campo="soglia" value="${l.giorniSogliaRitardo ?? ''}" min="1" max="365" style="width:5rem" /></td>
                <td><button type="button" class="pulsante pulsante-tenue" data-salva="${l.id}">Salva</button></td>
            </tr>`).join('');
        $('tabella-domini').querySelectorAll('[data-salva]').forEach(b => b.addEventListener('click', () => salvaDomini(b)));
    } catch (e) { avvisa(e.message, 'errore'); }
}

async function salvaDomini(pulsante) {
    const riga = pulsante.closest('tr');
    const id = Number(riga.dataset.id);
    const l = laboratori.find(x => x.id === id);
    const soglia = riga.querySelector('[data-campo="soglia"]').value;
    const libera = occupa(pulsante, 'Salvo…');
    try {
        const r = await inviaJson('/api/referti-esterni/laboratori', {
            idLabEsterno: id, nome: l?.nome, dominiMittente: riga.querySelector('[data-campo="domini"]').value,
            giorniSogliaRitardo: soglia ? Number(soglia) : null
        });
        riga.querySelector('[data-campo="domini"]').value = r.dominiMittente || '';
        if (l) { l.dominiMittente = r.dominiMittente; l.giorniSogliaRitardo = r.giorniSogliaRitardo; }
        avvisa(r.messaggio, 'successo');
        await Promise.all([caricaStato(), caricaReferti(), caricaEmail()]);
    } catch (e) { avvisa(e.message, 'errore'); }
    finally { libera(); }
}

async function leggiAdesso(pulsante) {
    const libera = occupa(pulsante, 'Leggo…');
    try {
        const r = await inviaJson('/api/referti-esterni/leggi', {});
        avvisa(r.messaggio, 'successo');
        await Promise.all([caricaStato(), caricaReferti(), caricaEmail()]);
    } catch (e) { avvisa(e.message, 'errore'); }
    finally { libera(); }
}

async function caricaFile() {
    const file = $('f-file').files[0];
    if (!file) return;
    const dati = new FormData();
    dati.append('file', file);
    const libera = occupa($('btn-carica'), 'Carico…');
    try {
        const risposta = await fetch('/api/referti-esterni/carica', { method: 'POST', body: dati, headers: { 'Accept': 'application/json' } });
        const corpo = await risposta.json().catch(() => ({}));
        if (!risposta.ok) throw new Error(corpo.messaggio || `Errore ${risposta.status}`);
        avvisa(corpo.messaggio, 'successo');
        await Promise.all([caricaStato(), caricaReferti(), caricaEmail()]);
    } catch (e) { avvisa(e.message, 'errore'); }
    finally { libera(); $('f-file').value = ''; }
}

function apriAnnulla(id, nomeFile) {
    refertoDaAnnullare = id;
    $('dlg-annulla-file').textContent = nomeFile;
    $('dlg-annulla-motivo').value = '';
    $('dlg-annulla').showModal();
}

async function confermaAnnulla(pulsante) {
    const libera = occupa(pulsante, 'Annullo…');
    try {
        const r = await inviaJson(`/api/referti-esterni/${refertoDaAnnullare}/annulla`, { motivo: $('dlg-annulla-motivo').value });
        $('dlg-annulla').close();
        avvisa(r.messaggio, 'successo');
        await Promise.all([caricaStato(), caricaReferti()]);
    } catch (e) { avvisa(e.message, 'errore'); }
    finally { libera(); }
}

$('btn-leggi').addEventListener('click', (e) => leggiAdesso(e.currentTarget));
$('btn-carica').addEventListener('click', () => $('f-file').click());
$('f-file').addEventListener('change', caricaFile);
['f-lab', 'f-stato'].forEach(id => $(id).addEventListener('change', caricaReferti));
$('f-giorni').addEventListener('change', () => { caricaReferti(); caricaEmail(); });
$('dlg-annulla-no').addEventListener('click', () => $('dlg-annulla').close());
$('dlg-annulla-si').addEventListener('click', (e) => confermaAnnulla(e.currentTarget));

caricaStato();
caricaLaboratori().then(caricaReferti);
caricaEmail();
