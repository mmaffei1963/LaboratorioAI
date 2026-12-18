// Committente dei rapporti di taratura (03/11/2026): cliente e insediamento ArcLab in campi propri,
// separati dallo strumento. Vuoto = taratura interna MARE.A. Comune a termometri, incubatori,
// mappatura e bilance. Propone anche gli strumenti del cliente già tarati in passato.
//
// 18/12/2026: la casella «Cliente» usa il motore di «Codice cliente portale» (`${base}/clienti/cerca`):
// parole parziali in qualunque ordine su ragione sociale, sedi, comune, P.IVA, C.F., codice cliente;
// suggerimenti dopo 3 caratteri. Il cliente si riconosce dalla scelta (id), non più dal testo: le ragioni
// sociali ArcLab con spazi in coda facevano perdere il cliente. Scegliendo una sede trovata dalla ricerca
// si imposta anche l'insediamento. Un nome scritto a mano resta possibile («non collegato ad ArcLab»).
//
// Nel modulo servono: <input id="{p}-cliente"> e <select id="{p}-insediamento">.
// «base» è il prefisso delle API del modulo (es. '/api/incubatori').
// 18/12/2026: la usano anche le Ricette (opzioni: campo = id della casella, strumenti = false; senza insediamento).

import { chiamaApi, testo } from '../comune.js';

export function creaCommittente(base, p = 'c', alCambio = null, opzioni = {}) {
    const $ = (id) => document.getElementById(id);
    const idCampo = opzioni.campo ?? (p + '-cliente');
    const conStrumenti = opzioni.strumenti !== false;
    let scelto = null;            // { id, nome } del cliente ArcLab scelto dai suggerimenti
    let strumentiCliente = [];
    let ultimoCliente = null;
    let box = null, nota = null, nRichiesta = 0, attesa = null;

    function cliente() {
        const nome = ($(idCampo)?.value ?? '').trim();
        return { nome, id: scelto && scelto.nome === nome ? scelto.id : null };
    }

    // 18/12/2026: la nota rossa si mostra solo uscendo dal campo (o aprendo un dato salvato), non mentre si scrive.
    function aggiornaNota() {
        if (!nota) return;
        const c = cliente();
        nota.textContent = c.nome && !c.id ? 'non collegato ad ArcLab: scegli il cliente dai suggerimenti' : '';
    }

    async function caricaInsediamenti(idSelezionato = null, nomeSelezionato = null) {
        const sel = $(p + '-insediamento');
        if (!sel) return;
        const c = cliente();
        let voci = [];
        if (c.id) { try { voci = await chiamaApi(`${base}/insediamenti/${c.id}`); } catch { voci = []; } }
        // Insediamento salvato (o scelto dai suggerimenti) ma non tra quelli dell'elenco: lo si mostra comunque.
        if (idSelezionato && !voci.some(v => v.id === idSelezionato) && nomeSelezionato)
            voci = [{ id: idSelezionato, nome: nomeSelezionato }, ...voci];
        sel.innerHTML = '<option value="">—</option>' +
            voci.map(v => `<option value="${v.id}">${testo(v.nome)}</option>`).join('');
        sel.disabled = !c.nome;
        if (idSelezionato) sel.value = String(idSelezionato);
        else if (voci.length === 1) sel.value = String(voci[0].id);
    }

    async function caricaStrumentiCliente() {
        const c = cliente();
        strumentiCliente = [];
        if (conStrumenti && (c.id || c.nome)) {
            const q = c.id ? `idCliente=${c.id}` : `committente=${encodeURIComponent(c.nome)}`;
            try { strumentiCliente = await chiamaApi(`${base}/strumenti-cliente?${q}`); } catch { strumentiCliente = []; }
        }
        if (alCambio) alCambio();
    }

    async function cambiato(idSede = null, nomeSede = null) {
        if (document.activeElement !== $(idCampo)) aggiornaNota();
        const c = cliente();
        const chiave = c.id ?? c.nome;
        if (chiave === ultimoCliente && !idSede) return;
        ultimoCliente = chiave;
        await caricaInsediamenti(idSede, nomeSede);
        await caricaStrumentiCliente();
    }

    // ── Suggerimenti ──
    function chiudi() { if (box) box.style.display = 'none'; nRichiesta++; }

    // Il riquadro sta nell'etichetta ma si apre subito sotto il campo, anche se l'etichetta è più alta.
    function posiziona(input) {
        const r = input.getBoundingClientRect(), c = box.parentElement.getBoundingClientRect();
        box.style.top = (r.bottom - c.top) + 'px';
        box.style.left = (r.left - c.left) + 'px';
    }

    async function suggerisci() {
        const input = $(idCampo);
        posiziona(input);
        const q = input.value.trim(), n = ++nRichiesta;
        if (q.replace(/[^\p{L}\p{N}]/gu, '').length < 3) { box.style.display = 'none'; return; }
        let r = [];
        try { r = await chiamaApi(`${base}/clienti/cerca?q=${encodeURIComponent(q)}`); } catch { r = []; }
        if (n !== nRichiesta) return;
        if (r.length === 0) {
            box.innerHTML = '<div class="sottotesto" style="padding:.25rem .4rem">Nessun cliente ArcLab trovato.</div>';
            box.style.display = '';
            return;
        }
        box.innerHTML = r.map(c => `
            <div class="sugg" data-id="${c.id}" data-nome="${testo(c.nome)}" style="padding:.25rem .4rem;cursor:pointer">
                <strong>${testo(c.nome)}</strong>${c.attivo ? '' : ' <span style="color:#b00">(non attivo)</span>'}
                <span class="sottotesto">${testo(c.codice || '')}${c.comuni ? ' · ' + testo(c.comuni) : ''}</span></div>
            ${c.sedi.map(s => `<div class="sugg" data-id="${c.id}" data-nome="${testo(c.nome)}" data-sede="${s.id}" data-sede-nome="${testo(s.nome)}"
                style="padding:.15rem .4rem .15rem 1.6rem;cursor:pointer">↳ sede: ${testo(s.nome)}${s.inUso ? '' : ' <span class="sottotesto">(non in uso)</span>'}</div>`).join('')}`).join('')
            + `<div class="sottotesto" style="padding:.25rem .4rem">${r.length >= 20 ? 'Primi 20: aggiungi una parola per restringere.' : ''}</div>`;
        box.querySelectorAll('.sugg').forEach(d => {
            d.addEventListener('mouseenter', () => d.style.background = '#eef3fb');
            d.addEventListener('mouseleave', () => d.style.background = '');
            d.addEventListener('mousedown', ev => {
                ev.preventDefault();
                scelto = { id: Number(d.dataset.id), nome: d.dataset.nome.trim() };
                input.value = scelto.nome;
                chiudi();
                cambiato(d.dataset.sede ? Number(d.dataset.sede) : null, d.dataset.sedeNome || null);
            });
        });
        box.style.display = '';
    }

    function prepara() {
        const input = $(idCampo);
        if (!input || box) return;
        input.removeAttribute('list');
        input.setAttribute('autocomplete', 'off');
        // 18/12/2026: riquadro e nota nell'etichetta, non nell'involucro del «×» (campi-azzerabili.js),
        // altrimenti la nota sposterebbe in basso il «×».
        const contenitore = input.closest('label') ?? input.parentElement;
        contenitore.style.position = 'relative';
        box = document.createElement('div');
        box.className = 'riquadro suggerimenti-cliente';   // 18/12/2026: stile proprio (sito.css), non quello dell'etichetta
        box.style.cssText = 'display:none;position:absolute;z-index:20;left:0;top:100%;width:30rem;max-width:90vw;max-height:22rem;overflow:auto;padding:.2rem;margin:0;background:#fff';
        contenitore.appendChild(box);
        nota = document.createElement('span');
        nota.className = 'sottotesto nota-cliente';
        nota.style.cssText = 'display:block;color:#b00';
        contenitore.appendChild(nota);
        input.addEventListener('input', () => {
            nota.textContent = '';
            clearTimeout(attesa);
            attesa = setTimeout(suggerisci, 250);
        });
        input.addEventListener('change', () => cambiato());
        input.addEventListener('blur', () => { setTimeout(chiudi, 150); aggiornaNota(); cambiato(); });
        input.addEventListener('keydown', ev => { if (ev.key === 'Escape') chiudi(); });
    }

    return {
        async carica() { prepara(); },
        /** Campi da mandare al salvataggio. */
        leggi() {
            const c = cliente();
            const sel = $(p + '-insediamento');
            const idIns = sel && sel.value ? Number(sel.value) : null;
            const nomeIns = idIns ? sel.options[sel.selectedIndex].text : null;
            return {
                idClienteArcLab: c.id, committente: c.nome || null,
                idInsediamentoArcLab: c.nome ? idIns : null, insediamento: c.nome ? nomeIns : null
            };
        },
        /** Riempie i campi da una taratura aperta. */
        async imposta(t) {
            prepara();
            const nome = (t?.committente ?? '').trim();
            $(idCampo).value = nome;
            scelto = t?.idClienteArcLab && nome ? { id: t.idClienteArcLab, nome } : null;
            ultimoCliente = cliente().id ?? cliente().nome;
            aggiornaNota();
            chiudi();
            await caricaInsediamenti(t?.idInsediamentoArcLab ?? null, t?.insediamento ?? null);
            await caricaStrumentiCliente();
        },
        async svuota() { await this.imposta(null); },
        /** C'è un cliente indicato? */
        haCliente() { return !!cliente().nome; },
        /** Strumenti del cliente già tarati: [{ identificazione, codice }]. */
        strumenti() { return strumentiCliente; }
    };
}
