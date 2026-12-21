// 21/12/2026 (definizione-rapporti-taratura-emessi.md): riquadro «Rapporto emesso» comune a termometri, incubatori,
// mappatura e bilance. Mostra lo stato e lo storico delle revisioni (con il PDF definitivo) e i pulsanti
// Emetti / Correggi (nuova revisione) / Annulla correzione / Già consegnato prima dell'archivio.
// Si aggancia al div #rapporti-emessi (data-modulo, data-api) e segue il campo nascosto #t-id della scheda.
import { chiamaApi, inviaJson, testo, avvisa, occupa } from '../comune.js';
// 21/12/2026: colori dei campi della scheda; a rapporto emesso tutti i campi diventano grigi e non modificabili.
import { bloccaScheda } from '../campi-scheda.js';

const box = document.getElementById('rapporti-emessi');
if (box) avvia(box);

function avvia(box) {
    const modulo = box.dataset.modulo, api = box.dataset.api;
    const $ = (id) => document.getElementById(id);
    const salva = $('btn-taratura-salva');
    let idCorrente = '', stato = null;

    const idTaratura = () => ($('t-id')?.value || '').trim();

    async function aggiorna() {
        const id = idTaratura();
        idCorrente = id;
        if (!id) { stato = null; disegna(); return; }
        try { stato = await chiamaApi(`/api/rapporti-emessi/${modulo}/${id}`); }
        catch (e) { stato = null; box.innerHTML = `<p class="nota">${testo(e.message)}</p>`; return; }
        if (idTaratura() === id) disegna();
    }

    function disegna() {
        const id = idTaratura();
        if (salva) {
            const bloccata = !!stato?.bloccata;
            salva.disabled = bloccata;
            salva.title = bloccata ? 'Rapporto già emesso: per modificare usa «Correggi (nuova revisione)».' : '';
        }
        bloccaScheda(!!stato?.bloccata);
        if (!id) { box.innerHTML = '<p class="nota">Salva la taratura: poi potrai emettere il rapporto.</p>'; return; }
        if (!stato) { box.innerHTML = ''; return; }

        const pulsanti = [];
        if (!stato.bloccata) pulsanti.push(`<button type="button" class="pulsante" data-az="emetti">${stato.correzioneAperta ? `Emetti la rev. ${stato.revisioneAperta}` : 'Emetti rapporto'}</button>`);
        if (stato.bloccata) pulsanti.push('<button type="button" class="pulsante pulsante-secondario" data-az="correggi">Correggi (nuova revisione)</button>');
        if (stato.correzioneAperta) pulsanti.push('<button type="button" class="pulsante pulsante-tenue" data-az="annulla">Annulla correzione</button>');
        if (stato.maiEmesso && stato.revisioni.length === 0)
            pulsanti.push('<button type="button" class="pulsante pulsante-tenue" data-az="precedente" title="Solo per un rapporto già consegnato al cliente prima del 21/12/2026">Già consegnato prima dell\'archivio…</button>');

        const righe = stato.revisioni.map(r => `<tr${r.stato === 'Annullata' ? ' style="color:var(--grigio-500, #777);text-decoration:line-through"' : ''}>
            <td>rev. ${r.revisione}</td>
            <td>${r.stato === 'Emesso' ? (r.primaDellArchivio ? 'Emesso prima dell\'archivio' : 'Emesso') : r.stato === 'Annullata' ? 'Correzione annullata' : 'Correzione in corso'}</td>
            <td>${testo(r.data ?? '')}</td><td>${testo(r.emessoDa ?? '')}</td>
            <td>${r.conforme === true ? 'conforme' : r.conforme === false ? 'NON conforme' : ''}</td>
            <td>${testo(r.motivo ?? '')}</td>
            <td>${r.haPdf ? `<a href="/api/rapporti-emessi/pdf/${r.idRapportoEmesso}" target="_blank" rel="noopener">PDF</a>` : ''}</td></tr>`).join('');

        box.innerHTML = `
            <p style="margin:0 0 .4rem"><strong>${testo(stato.descrizione)}</strong>
               ${stato.bloccata ? '<br><span class="nota">La taratura è bloccata: il rapporto ufficiale è il PDF emesso. I pulsanti «Anteprima» servono solo da controllo.</span>' : ''}
               ${stato.correzioneAperta ? '<br><span class="nota">Correggi i dati, premi «Salva taratura», poi «Emetti».</span>' : ''}</p>
            <div class="azioni-filtri" style="margin-bottom:.4rem">${pulsanti.join(' ')}</div>
            ${righe ? `<table class="tabella"><thead><tr><th>Revisione</th><th>Stato</th><th>Data</th><th>Da</th><th>Esito</th><th>Motivo / nota</th><th></th></tr></thead><tbody>${righe}</tbody></table>` : ''}`;
    }

    box.addEventListener('click', async (ev) => {
        const b = ev.target.closest('button[data-az]');
        if (!b) return;
        const id = idTaratura();
        if (!id) return;
        const az = b.dataset.az;
        try {
            if (az === 'emetti') {
                if (!confirm('Il rapporto si emette con i dati SALVATI. Dopo l\'emissione la taratura non si può più modificare '
                    + '(si corregge solo con una nuova revisione).\n\nHai salvato le ultime modifiche? Emetto il rapporto?')) return;
                const libera = occupa(b, 'Emissione…');
                try {
                    const e = await inviaJson(`/api/${api}/${id}/emetti`, { responsabile: $('t-responsabile')?.value || null });
                    avvisa(e.messaggio, 'successo');
                    window.open(`/api/rapporti-emessi/pdf/${e.idRapportoEmesso}`, '_blank', 'noopener');
                } finally { libera(); }
            } else if (az === 'correggi') {
                const motivo = prompt('Motivo della correzione (comparirà nel nuovo rapporto, es. «divisione d errata: 1 g invece di 0,0001 g»):');
                if (motivo === null) return;
                avvisa((await inviaJson(`/api/rapporti-emessi/${modulo}/${id}/correggi`, { motivo })).messaggio, 'successo');
            } else if (az === 'annulla') {
                if (!confirm('Annullo la correzione aperta? Resta valida la revisione già emessa.')) return;
                avvisa((await inviaJson(`/api/rapporti-emessi/${modulo}/${id}/annulla-correzione`, {})).messaggio, 'successo');
            } else if (az === 'precedente') {
                const data = prompt('Solo se il rapporto è GIÀ STATO CONSEGNATO al cliente.\nData di consegna (gg/mm/aaaa):');
                if (data === null) return;
                const m = /^\s*(\d{1,2})\/(\d{1,2})\/(\d{4})\s*$/.exec(data);
                if (!m) { avvisa('Scrivi la data come gg/mm/aaaa.', 'errore'); return; }
                const nota = prompt('Nota (facoltativa, es. «consegnato via email»):') ?? '';
                const dataConsegna = `${m[3]}-${m[2].padStart(2, '0')}-${m[1].padStart(2, '0')}`;
                avvisa((await inviaJson(`/api/rapporti-emessi/${modulo}/${id}/gia-consegnato`, { dataConsegna, nota })).messaggio, 'successo');
            }
        } catch (e) { avvisa(e.message, 'errore'); }
        await aggiorna();
    });

    // La scheda cambia taratura (apri, nuova, salva) impostando #t-id da codice: si controlla ogni secondo.
    setInterval(() => { if (idTaratura() !== idCorrente) aggiorna(); }, 1000);
    aggiorna();
}
