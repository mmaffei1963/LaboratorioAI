/* ═══════════════════════════════════════════════════════════
   Ricerca dei metodi a suggerimenti, condivisa (09/12/2026)
   Usata da Ricerche › Metodi e controlli e da Commerciale › Proposta controlli
   (docs/definizioni/definizione-proposta-controlli-preventivi.md §1).
   Ogni metodo ha la forma: { idMetodo, riferimentoNormativo, nomeParametro, denominazioneRiga, acronimo,
   rifMetodo, dettagliMetodo, unitaMisura, accreditato, laboratorioEsterno, testoRicerca }.
   ═══════════════════════════════════════════════════════════ */
import { testo } from '../comune.js';

// 05/11/2026 (Zatterin): metodi con la stessa norma e lo stesso parametro (es. prove su superfici) sembravano uguali.
// Sotto si mostrano ID del metodo, denominazione della riga (se diversa dal parametro), sigla, unità di misura e dettagli.
export function dettagliMetodo(m) {
    const parti = [`ID ${m.idMetodo}`];
    if (m.denominazioneRiga && m.denominazioneRiga !== m.nomeParametro) parti.push(testo(m.denominazioneRiga));
    if (m.acronimo) parti.push(testo(m.acronimo));
    if (m.rifMetodo && m.rifMetodo !== m.riferimentoNormativo) parti.push(testo(m.rifMetodo));
    if (m.unitaMisura) parti.push(testo(m.unitaMisura));
    if (m.dettagliMetodo) parti.push(testo(m.dettagliMetodo.length > 90 ? m.dettagliMetodo.slice(0, 90) + '…' : m.dettagliMetodo));
    return `<div class="sottotesto" style="opacity:.85">${parti.join(' · ')}</div>`;
}

/** ID del controllo scritto come «nome (ID 123)», «123 — nome» o solo «123». */
export function idDaTestoControllo(testoScelto) {
    const t = (testoScelto || '').trim();
    const m = t.match(/\(ID\s*(\d+)\)\s*$/i) || t.match(/^(\d+)\s*[—-]/);
    if (m) return Number(m[1]);
    return /^\d+$/.test(t) ? Number(t) : null;
}

/**
 * Collega la ricerca a suggerimenti a un campo di testo.
 * @param {object} o
 * @param {HTMLInputElement} o.campo   campo in cui si scrive
 * @param {HTMLElement} o.box          contenitore dei suggerimenti (classe «suggerimenti»)
 * @param {() => object[]} o.metodi    metodi disponibili
 * @param {() => Set<number>} [o.esclusi]  ID già scelti, da non proporre
 * @param {(m: object) => void} o.scegli   chiamata alla scelta
 */
export function collegaRicercaMetodi({ campo, box, metodi, esclusi = () => new Set(), scegli }) {
    function suggerisci() {
        const query = campo.value.trim().toLowerCase();
        if (query.length < 2) { box.classList.add('nascosto'); return; }

        const giaScelti = esclusi();
        const trovati = metodi()
            .filter(m => !giaScelti.has(m.idMetodo) && (m.testoRicerca || '').toLowerCase().includes(query))
            .slice(0, 25);

        if (trovati.length === 0) { box.classList.add('nascosto'); return; }

        box.innerHTML = trovati.map((m, i) => `
            <div class="suggerimento" data-indice="${i}">
                <strong>${testo(m.riferimentoNormativo) || '(senza riferimento)'}</strong>
                ${m.accreditato ? '<span class="accreditato" title="Accreditato MARE.A">A</span>' : ''}
                ${m.laboratorioEsterno
                    ? `<span class="etichetta etichetta-outsourcing">${testo(m.laboratorioEsterno)}</span>` : ''}
                <div class="sottotesto">${testo(m.nomeParametro) || testo(m.denominazioneRiga)}</div>
                ${dettagliMetodo(m)}
            </div>`).join('');
        box.classList.remove('nascosto');

        box.querySelectorAll('.suggerimento').forEach(nodo =>
            nodo.addEventListener('mousedown', e => {
                e.preventDefault();
                campo.value = '';
                box.classList.add('nascosto');
                scegli(trovati[Number(nodo.dataset.indice)]);
            }));
    }

    campo.addEventListener('input', suggerisci);
    campo.addEventListener('blur', () => setTimeout(() => box.classList.add('nascosto'), 150));
}
