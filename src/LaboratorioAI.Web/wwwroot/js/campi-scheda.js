/* ═══════════════════════════════════════════════════════════
   Campi della scheda di taratura (21/12/2026)
   Termometri, incubatori, mappatura, bilance: si distingue a colpo d'occhio
     - campo da compilare: bianco;
     - campo obbligatorio: asterisco e bordo a sinistra; giallo chiaro finché è vuoto;
     - campo da NON modificare (calcolato, dalla pesiera/CDR, da ArcLab, rapporto emesso): grigio, non modificabile,
       cursore «non consentito» e suggerimento al passaggio del mouse.
   Come si usa, nella vista:
     <section data-scheda-campi>              contenitore della scheda (la legenda va in cima)
     data-obbligatorio                         sul campo obbligatorio
     data-fisso="dalla pesiera"                sul campo sempre calcolato (il testo è il suggerimento)
     data-fisso-se-salvato="assegnato dal programma"   fisso quando la scheda è salvata (#t-id pieno)
     data-motivo-fermo="..."                  suggerimento quando il campo è fermato da altro codice (es. Insediamento)
   Il blocco dopo l'emissione lo chiede rapporti-emessi.js con bloccaScheda(true/false).
   I valori li scrive sempre il codice della pagina: qui si cambia solo l'aspetto e la possibilità di scrivere.
   ═══════════════════════════════════════════════════════════ */

const MOTIVO_EMESSO = 'rapporto emesso: per modificare usa «Correggi (nuova revisione)»';
// Pulsanti che cambiano le letture: fermi quando il rapporto è emesso.
const PULSANTI_MODIFICA = 'table button, #btn-misura-riga, #btn-ripiano, #btn-ecc-riga, #btn-rip-riga, #btn-lin-riga, #btn-lin-gruppo';
// Restano sempre utilizzabili (scelte che non cambiano la taratura).
const SEMPRE_LIBERI = '#rapporti-emessi, #t-copia-letture, [data-scheda-libero]';

function radice() { return document.querySelector('[data-scheda-campi]'); }

/** Rende il campo fisso (motivo = suggerimento) o lo libera (motivo null). Tocca solo ciò che ha fissato lei. */
function fissa(el, motivo) {
    const usaDisabled = el.tagName === 'SELECT' || el.tagName === 'BUTTON' || el.type === 'checkbox' || el.type === 'radio';
    const etichetta = el.closest('label');
    if (motivo) {
        if (el.dataset.schedaFisso !== '1') {
            // già fermato da altro codice (es. Insediamento senza cliente): non lo si prende in carico
            if (usaDisabled ? el.disabled : el.readOnly) { el.classList.add('campo-fisso'); if (el.dataset.motivoFermo) el.title = el.dataset.motivoFermo; return; }
            el.dataset.schedaFisso = '1';
            el.dataset.schedaTitolo = el.getAttribute('title') ?? '';
            if (usaDisabled) el.disabled = true; else el.readOnly = true;
        }
        el.classList.add('campo-fisso');
        el.title = motivo;
        if (etichetta) {
            if (etichetta.dataset.schedaTitolo === undefined) etichetta.dataset.schedaTitolo = etichetta.getAttribute('title') ?? '';
            etichetta.title = motivo;
        }
    } else if (el.dataset.schedaFisso === '1') {
        if (usaDisabled) el.disabled = false; else el.readOnly = false;
        el.classList.remove('campo-fisso');
        if (el.dataset.schedaTitolo) el.title = el.dataset.schedaTitolo; else el.removeAttribute('title');
        if (etichetta && etichetta.dataset.schedaTitolo !== undefined) {
            if (etichetta.dataset.schedaTitolo) etichetta.title = etichetta.dataset.schedaTitolo; else etichetta.removeAttribute('title');
            delete etichetta.dataset.schedaTitolo;
        }
        delete el.dataset.schedaFisso; delete el.dataset.schedaTitolo;
    } else {
        const fermo = usaDisabled ? el.disabled : el.readOnly;
        el.classList.toggle('campo-fisso', fermo);
        if (el.dataset.motivoFermo) { if (fermo) el.title = el.dataset.motivoFermo; else if (el.title === el.dataset.motivoFermo) el.removeAttribute('title'); }
    }
}

function vuoto(el) {
    if (el.tagName === 'SELECT') return !el.value;
    return !String(el.value ?? '').trim() || (el.inputMode === 'decimal' && Number(String(el.value).replace(',', '.')) === 0);
}

function legenda(r) {
    if (r.querySelector('.legenda-campi')) return;
    const div = document.createElement('div');
    div.className = 'legenda-campi';
    div.innerHTML = '<span class="voce"><span class="campione bianco"></span>da compilare</span>'
        + '<span class="voce"><span class="campione obbligatorio"></span><span class="asterisco">*</span> obbligatorio (giallo finché è vuoto)</span>'
        + '<span class="voce"><span class="campione fisso"></span>non modificabile: passa il mouse per sapere perché</span>';
    const barra = r.querySelector('.barra-risultati');
    if (barra) barra.after(div); else r.prepend(div);
}

function asterischi(r) {
    r.querySelectorAll('[data-obbligatorio]').forEach(el => {
        const l = el.closest('label');
        if (!l || l.querySelector('.asterisco')) return;
        const a = document.createElement('span');
        a.className = 'asterisco'; a.textContent = ' *'; a.title = 'campo obbligatorio';
        // sulla stessa riga del testo dell'etichetta (l'etichetta è in colonna: testo e asterisco vanno insieme)
        const primo = [...l.childNodes].find(n => n.nodeType === 3 && n.textContent.trim());
        if (primo) {
            const riga = document.createElement('span');
            primo.replaceWith(riga);
            riga.append(primo, a);
        } else l.prepend(a);
    });
}

let bloccata = false;

/** Chiamata da rapporti-emessi.js: true = rapporto emesso (tutto fisso), false = modificabile. */
export function bloccaScheda(valore) {
    bloccata = !!valore;
    aggiorna();
}

export function aggiorna() {
    const r = radice();
    if (!r) return;
    r.classList.toggle('scheda-bloccata', bloccata);
    const salvata = !!document.getElementById('t-id')?.value;
    r.querySelectorAll('input, select, textarea').forEach(el => {
        if (el.type === 'hidden' || el.closest(SEMPRE_LIBERI)) return;
        const motivo = bloccata ? MOTIVO_EMESSO
            : el.dataset.fisso ? el.dataset.fisso
            : el.dataset.fissoSeSalvato && salvata ? el.dataset.fissoSeSalvato
            : null;
        fissa(el, motivo);
        if (el.hasAttribute('data-obbligatorio')) {
            el.classList.add('campo-obbligatorio');
            el.classList.toggle('campo-vuoto', !el.readOnly && !el.disabled && vuoto(el));
        }
    });
    r.querySelectorAll(PULSANTI_MODIFICA).forEach(b => { if (!b.closest(SEMPRE_LIBERI)) fissa(b, bloccata ? MOTIVO_EMESSO : null); });
}

function avvia() {
    const r = radice();
    if (!r) return;
    legenda(r);
    asterischi(r);
    r.addEventListener('input', aggiorna);
    r.addEventListener('change', aggiorna);
    aggiorna();
    // I valori arrivano anche dal codice (apertura di una taratura, righe ridisegnate): controllo leggero.
    setInterval(aggiorna, 700);
}

if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', avvia); else avvia();
