// Taratura bilance (EURAMET cg-18): anagrafica pesiere, esecuzione (eccentricità,
// ripetibilità, linearità), calcolo, rapporto, duplica, analisi AI, validazione.

import { chiamaApi, inviaJson, testo, avvisa, occupa } from '../comune.js';
import { creaCommittente } from './committente-taratura.js';
import { urlElenco, conteggioRegistro, classeRiga, marcaEliminata, collegaRipristino, eliminaDalRegistro } from '../registro-strumenti.js';

const $ = (id) => document.getElementById(id);
const num = (v) => { const x = parseFloat(String(v).replace(',', '.')); return isNaN(x) ? 0 : x; };
const gg = (x, d = 5) => (x == null ? '—' : Number(x).toLocaleString('it-IT', { minimumFractionDigits: d, maximumFractionDigits: d }));

// 03/11/2026: il cliente sta nel committente; la bilancia del cliente si scrive (o si sceglie tra quelle già tarate).
const committente = creaCommittente('/api/bilance', 'c', () => aggiornaDatalist());
let pesiere = [], strumenti = [], masse = [], eccLetture = [], ripLetture = [], linPunti = [], masseSel = [];

// Pesiera predefinita MARE.A (pre-compilazione, da verificare e salvare).
// [nominale, v.convenzionale, U(mg), u(mg), mpe(mg), classe, cert, dataCert, scadenza, centro]
const PESIERA_MAREA = [
    [0.1, 0.099987, 0.0032, 0.0016, 0.016, 'E2', '22/M/2551', '2022-04-08', '2027-04-08', 117],
    [1, 0.9999984, 0.0045, 0.00225, 0.03, 'E2', '22/M/2551', '2022-04-08', '2027-04-08', 117],
    [10, 10.0000109, 0.0075, 0.00375, 0.06, 'E2', '22/M/2551', '2022-04-08', '2027-04-08', 117],
    [20, 20.000023, 0.011, 0.0055, 0.08, 'E2', '22/M/2551', '2022-04-08', '2027-04-08', 117],
    [100, 100.000014, 0.051, 0.0255, 0.16, 'E2', '25/M/2900', '2025-08-06', '2030-08-06', 117],
    [1000, 999.9969, 1.5, 0.75, 0.5, 'F1', '25/M/2899', '2025-08-06', '2030-08-06', 117],
    [2000, 2000.0031, 2.9, 1.45, 1.0, 'F1', '25/M/2899', '2025-08-06', '2030-08-06', 117],
    [2000, 2000.0056, 2.9, 1.45, 1.0, 'F1', '25/M/2899', '2025-08-06', '2030-08-06', 117]
];

// ══ Caricamenti ══
async function caricaRegistro() {
    try {
        const r = await chiamaApi(urlElenco('/api/bilance/elenco'));
        $('conteggio-registro').textContent = conteggioRegistro(r, 'tarature');
        $('tabella-registro').querySelector('tbody').innerHTML = r.length === 0
            ? '<tr><td colspan="5" class="vuoto">Nessuna taratura.</td></tr>'
            : r.map(t => `<tr class="riga-cliccabile${classeRiga(t)}" data-id="${t.idTaratura}"><td>${testo(t.numeroRapporto)}${marcaEliminata(t, t.idTaratura)}</td>
                <td>${testo(t.bilanciaIdentificazione)}</td><td class="numerico">${gg(t.portata, 2)}</td>
                <td>${testo(t.dataTaratura)}</td><td>${t.dataScadenza ? testo(t.dataScadenza) : '—'} ${t.scaduta ? '<strong style="color:#b3261e">scaduta</strong>' : ''}</td></tr>`).join('');
        $('tabella-registro').querySelectorAll('.riga-cliccabile').forEach(x => x.addEventListener('click', () => apri(Number(x.dataset.id))));
        collegaRipristino($('tabella-registro'), '/api/bilance', caricaRegistro);
    } catch (e) { avvisa(e.message, 'errore'); }
}

async function caricaPesiere() {
    try {
        pesiere = await chiamaApi('/api/bilance/pesiere');
        $('tabella-pesiere').querySelector('tbody').innerHTML = pesiere.length === 0
            ? '<tr><td colspan="2" class="vuoto">Nessuna pesiera.</td></tr>'
            : pesiere.map(p => `<tr class="riga-cliccabile" data-id="${p.idPesiera}"><td>${testo(p.identificazione)}</td><td class="numerico">${p.masse}</td></tr>`).join('');
        $('tabella-pesiere').querySelectorAll('.riga-cliccabile').forEach(x => x.addEventListener('click', () => apriPesiera(Number(x.dataset.id))));
        $('t-pesiera').innerHTML = '<option value="">— seleziona —</option>' + pesiere.map(p => `<option value="${p.idPesiera}">${testo(p.identificazione)}</option>`).join('');
    } catch (e) { avvisa(e.message, 'errore'); }
}

async function caricaAnagrafiche() {
    await committente.carica();
    try { strumenti = await chiamaApi('/api/bilance/strumenti'); } catch { strumenti = []; }
    aggiornaDatalist();
}
function aggiornaDatalist() {
    const voci = $('b-origine').value === 'interno'
        ? strumenti.map(v => v.nome)
        : committente.strumenti().map(v => v.identificazione);
    $('lista-b').innerHTML = voci.map(v => `<option value="${testo(v)}">`).join('');
    // Il termometro si sceglie sempre tra le apparecchiature interne ArcLab (valore libero comunque consentito)
    const lt = $('lista-termo');
    if (lt) lt.innerHTML = strumenti.map(v => `<option value="${testo(v.nome)}">`).join('');
}

// ══ Pesiera ══
function nuovaPesiera() {
    $('p-id').value = ''; $('p-identificazione').value = ''; $('p-note').value = '';
    masse = [massaVuota()]; renderMasse();
    $('pesiera-titolo').textContent = 'Nuova pesiera';
    $('pannello-pesiera').classList.remove('nascosto'); $('pannello-taratura').classList.add('nascosto');
    $('p-identificazione').focus();
}
function massaVuota() { return { valoreNominale: 0, valoreConvenzionale: 0, incertezzaEstesa: 0, incertezzaTipo: 0, mpe: 0, classeOiml: '', certificatoLat: '', dataCertificato: '', dataScadenza: '', centroLat: '' }; }
function caricaPesieraPredefinita() {
    if (!$('p-identificazione').value.trim()) $('p-identificazione').value = 'Pesiera MARE.A';
    masse = PESIERA_MAREA.map(m => ({ valoreNominale: m[0], valoreConvenzionale: m[1], incertezzaEstesa: m[2], incertezzaTipo: m[3], mpe: m[4], classeOiml: m[5], certificatoLat: m[6], dataCertificato: m[7], dataScadenza: m[8], centroLat: m[9] }));
    renderMasse();
    avvisa('Pesiera MARE.A pre-compilata: controlla i valori (in particolare mpe/classe) e salva.', 'successo');
}
function renderMasse() {
    const campi = [['valoreNominale', 0.0001], ['valoreConvenzionale', 0.0000001], ['incertezzaEstesa', 0.0001], ['incertezzaTipo', 0.0001], ['mpe', 0.0001]];
    $('tabella-masse').querySelector('tbody').innerHTML = masse.map((m, i) => `<tr>
        ${campi.map(([c, s]) => `<td><input type="text" inputmode="decimal" data-i="${i}" data-c="${c}" value="${m[c]}" style="width:6rem" /></td>`).join('')}
        <td><input type="text" data-i="${i}" data-c="classeOiml" value="${testo(m.classeOiml)}" style="width:3.5rem" /></td>
        <td><input type="text" data-i="${i}" data-c="certificatoLat" value="${testo(m.certificatoLat)}" style="width:6rem" /></td>
        <td><input type="date" data-i="${i}" data-c="dataCertificato" value="${(m.dataCertificato || '').substring(0, 10)}" /></td>
        <td><input type="date" data-i="${i}" data-c="dataScadenza" value="${(m.dataScadenza || '').substring(0, 10)}" /></td>
        <td><input type="number" data-i="${i}" data-c="centroLat" value="${m.centroLat}" style="width:4rem" /></td>
        <td><button type="button" class="pulsante pulsante-tenue massa-rm" data-i="${i}">×</button></td></tr>`).join('');
    $('tabella-masse').querySelectorAll('input').forEach(inp => inp.addEventListener('input', () => {
        const c = inp.dataset.c; const numerico = ['valoreNominale', 'valoreConvenzionale', 'incertezzaEstesa', 'incertezzaTipo', 'mpe', 'centroLat'].includes(c);
        masse[Number(inp.dataset.i)][c] = numerico ? num(inp.value) : inp.value;
    }));
    $('tabella-masse').querySelectorAll('.massa-rm').forEach(b => b.addEventListener('click', () => { masse.splice(Number(b.dataset.i), 1); renderMasse(); }));
}

// Carica le masse della pesiera selezionata (per la risoluzione dei carichi).
async function caricaMasseSelezionate() {
    const id = $('t-pesiera').value;
    masseSel = [];
    if (id) { try { const p = await chiamaApi('/api/bilance/pesiera/' + id); masseSel = p.masse ?? []; } catch { masseSel = []; } }
    linPunti.forEach(p => risolviPunto(p)); renderLin();
    risolviEccentricita(); risolviRipetibilita();
    applicaConsigli();
}

// Trova la combinazione di masse che somma al nominale (subset-sum, min numero di masse).
function risolviCarico(nominale) {
    if (nominale === 0) return { valoreConvenzionale: 0, incertezzaMassa: 0, mpeMassa: 0, composizione: 'zero' };
    if (!masseSel.length) return null;
    const tol = 1e-6; let best = null;
    const n = masseSel.length;
    // ricerca ricorsiva delle combinazioni (masse ≤ 12 → esaustiva)
    function cerca(idx, somma, scelte) {
        if (Math.abs(somma - nominale) <= tol && scelte.length) {
            if (!best || scelte.length < best.length) best = [...scelte];
            return;
        }
        if (idx >= n || somma - nominale > tol) return;
        cerca(idx + 1, somma + masseSel[idx].valoreNominale, [...scelte, idx]);
        cerca(idx + 1, somma, scelte);
    }
    cerca(0, 0, []);
    if (!best) return null;
    const sel = best.map(i => masseSel[i]);
    return {
        valoreConvenzionale: sel.reduce((a, m) => a + m.valoreConvenzionale, 0),
        incertezzaMassa: sel.reduce((a, m) => a + (m.incertezzaTipo || 0), 0) / 1000, // mg → g
        mpeMassa: sel.reduce((a, m) => a + (m.mpe || 0), 0) / 1000,                    // mg → g
        composizione: sel.map(m => gg(m.valoreNominale, m.valoreNominale < 1 ? 3 : 0)).join(' + '),
        masse: sel
    };
}
function risolviPunto(p) {
    const r = risolviCarico(p.caricoNominale);
    if (r) { p.valoreConvenzionale = r.valoreConvenzionale; p.incertezzaMassa = r.incertezzaMassa; p.mpeMassa = r.mpeMassa; p.composizione = r.composizione; }
    else { p.composizione = p.caricoNominale === 0 ? 'zero' : 'nessuna combinazione'; }
}
function risolviEccentricita() {
    const c = num($('e-carico').value);
    const r = risolviCarico(c);
    // 21/12/2026: campo fisso (dalla pesiera): se il carico non si ottiene con la pesiera resta vuoto, come nella ripetibilità.
    if (r) $('e-conv').value = r.valoreConvenzionale;
    else if (masseSel.length) $('e-conv').value = '';
    aggiornaAvvisoPesiera();
}
// 21/12/2026: massa della ripetibilità (valore convenzionale dalla pesiera; se la massa non è tarata resta vuoto).
function risolviRipetibilita() {
    const c = num($('r-carico').value);
    const r = risolviCarico(c);
    $('r-conv').value = r && c > 0 ? r.valoreConvenzionale : '';
    aggiornaAvvisoPesiera();
}

// 21/12/2026: avviso nella scheda se un carico non si ottiene con le masse della pesiera registrata
// (così si capisce che va aggiornata la pesiera, o corretto il carico).
function aggiornaAvvisoPesiera() {
    const box = $('avvisi-pesiera');
    if (!box) return;
    if (!masseSel.length) { box.innerHTML = ''; return; }
    const nome = $('t-pesiera').selectedOptions[0]?.text || 'scelta';
    const fuori = (c) => c > 0 && !risolviCarico(c);
    const gc = (c) => Number(c).toLocaleString('it-IT', { maximumFractionDigits: 4 });
    const msg = [];
    const lin = linPunti.map(p => p.caricoNominale).filter(fuori);
    if (lin.length)
        msg.push(`Linearità: ${lin.map(gc).join(', ')} g non ottenibili con le masse della pesiera «${nome}». Controlla il carico; se le masse usate ci sono davvero, aggiorna la pesiera (masse e certificati).`);
    const e = num($('e-carico').value), r = num($('r-carico').value);
    const altre = [fuori(e) ? `eccentricità ${gc(e)} g` : null, fuori(r) ? `ripetibilità ${gc(r)} g` : null].filter(Boolean);
    if (altre.length)
        msg.push(`Carico non ottenibile con la pesiera «${nome}» (${altre.join('; ')}): va bene solo se usi una massa non tarata; altrimenti aggiorna la pesiera.`);
    box.innerHTML = msg.map(m => `<li>⚠ ${testo(m)}</li>`).join('');
}

// ══ Carichi consigliati (21/12/2026) ══
// Ottenibili con la pesiera scelta: somme delle sue masse (solo masse «grandi» rispetto al carico, per avere numeri tondi).
// IO 4-05: eccentricità ≥ Max/3; ripetibilità tra 0,5 Max e Max; linearità zero, 25, 50, 75, 100% di Max.
function sommePesiera(soglia, massimo) {
    const masse = masseSel.filter(m => m.valoreNominale >= soglia).map(m => m.valoreNominale);
    const somme = new Set();
    const n = Math.min(masse.length, 14);
    for (let k = 1; k < (1 << n); k++) {
        let s = 0;
        for (let i = 0; i < n; i++) if (k & (1 << i)) s += masse[i];
        s = Math.round(s * 1e6) / 1e6;
        if (s <= massimo + 1e-9) somme.add(s);
    }
    return [...somme].sort((a, b) => a - b);
}
const totalePesiera = () => Math.round(masseSel.reduce((a, m) => a + m.valoreNominale, 0) * 1e6) / 1e6;
const arrotonda = (x, portata) => portata >= 20 ? Math.round(x) : Math.round(x * 1000) / 1000;

function consigliLinearita(portata) {
    if (portata <= 0) return null;
    if (!masseSel.length) return [0, ...QUOTE_LINEARITA.slice(1).map(q => arrotonda(portata * q, portata))];
    const base = Math.min(portata, totalePesiera());
    const somme = sommePesiera(base / 20, portata);
    const scelti = [0]; let prec = 0;
    for (const q of QUOTE_LINEARITA.slice(1)) {
        const t = base * q;
        const candidati = somme.filter(x => x > prec + 1e-9);
        if (!candidati.length) return null;
        const c = candidati.reduce((a, b) => Math.abs(b - t) < Math.abs(a - t) ? b : a);
        scelti.push(c); prec = c;
    }
    return scelti;
}
// Il carico più piccolo ottenibile ≥ minimo (entro massimo); se la pesiera non ci arriva, il più grande possibile.
function consiglioMinimo(minimo, massimo) {
    if (!masseSel.length || massimo <= 0) return null;
    const somme = sommePesiera(Math.max(minimo, 1e-9) / 20, massimo);
    if (!somme.length) return null;
    return somme.find(x => x >= minimo - 1e-9) ?? somme[somme.length - 1];
}
const CONSIGLIATO = 'Sono valori consigliati: puoi cambiarli in base ai pesi disponibili.';

// Applica i consigli ai campi vuoti o riempiti in automatico (data-auto); quelli scritti a mano non si toccano.
function applicaConsigli(forza = false) {
    const portata = num($('t-portata').value);
    const campo = num($('t-campo').value);
    const maxRip = campo > 0 ? campo : portata;
    const ecc = consiglioMinimo(portata / 3, portata);
    if (ecc != null && (forza || !$('e-carico').value || $('e-carico').dataset.auto === '1')) {
        $('e-carico').value = ecc; $('e-carico').dataset.auto = '1'; risolviEccentricita();
    }
    const rip = consiglioMinimo(maxRip / 2, maxRip);
    if (rip != null && (forza || !$('r-carico').value || $('r-carico').dataset.auto === '1')) {
        $('r-carico').value = rip; $('r-carico').dataset.auto = '1'; risolviRipetibilita();
    }
    const lin = consigliLinearita(portata);
    if (lin) {
        let cambiati = false;
        linPunti.forEach((p, i) => {
            if (i < lin.length && (p.auto || forza)) { p.caricoNominale = lin[i]; p.auto = true; risolviPunto(p); cambiati = true; }
        });
        if (cambiati) renderLin();
    }
    aggiornaHints();
}
// 21/12/2026: consigli ottenibili con la pesiera scelta, con la regola della IO 4-05 e la scritta «consigliati».
function aggiornaHints() {
    const portata = num($('t-portata').value);
    const campo = num($('t-campo').value);
    const maxRip = campo > 0 ? campo : portata;
    const g = (x) => gg(x, x < 1 ? 3 : x < 20 ? 1 : 0);
    const tot = totalePesiera();
    const notaPesiera = !masseSel.length ? ' Scegli la pesiera per avere carichi ottenibili con le nostre masse.'
        : (portata > tot ? ` La pesiera arriva al massimo a ${g(tot)} g: oltre servono altri pesi.` : '');
    if (portata > 0) {
        const ecc = consiglioMinimo(portata / 3, portata);
        $('hint-ecc').textContent = `Consigliato: ${ecc != null ? g(ecc) : 'circa ' + g(portata / 3)} g (IO 4-05: almeno portata/3 = ${g(portata / 3)} g; va bene anche una massa non tarata). ${CONSIGLIATO}`
            + (ecc != null && ecc < portata / 3 - 1e-9 ? ' Attenzione: con la pesiera non si arriva a portata/3.' : '');
        const lin = consigliLinearita(portata);
        $('hint-lin').textContent = (lin ? `Carichi consigliati: ${lin.slice(1).map(g).join(', ')} g, più lo zero (IO 4-05: 25, 50, 75 e 100% della portata). `
            : 'Con questa pesiera non trovo 4 carichi diversi: scrivili a mano. ') + CONSIGLIATO + notaPesiera;
    } else { $('hint-ecc').textContent = ''; $('hint-lin').textContent = ''; }
    if (maxRip > 0) {
        const rip = consiglioMinimo(maxRip / 2, maxRip);
        $('hint-rip').textContent = `Consigliata: ${rip != null ? g(rip) : 'tra ' + g(maxRip / 2) + ' e ' + g(maxRip)} g (IO 4-05: tra metà e il massimo del ${campo > 0 ? 'campo di applicazione' : 'campo, qui la portata'}, ${g(maxRip / 2)}–${g(maxRip)} g; va bene anche una massa non tarata). ${CONSIGLIATO}`
            + (rip != null && rip < maxRip / 2 - 1e-9 ? ' Attenzione: con la pesiera non si arriva a metà del massimo.' : '');
    } else $('hint-rip').textContent = '';
}
function autoCoeff() {
    const portata = num($('t-portata').value), uf = num($('t-uf').value);
    if (portata > 0 && uf > 0) {
        const nDiv = portata / uf;
        $('t-coeff').value = nDiv < 60000 ? 0.000008 : (nDiv > 300000 ? 0.000002 : 0.000005);
    }
    applicaConsigli();
}
async function apriPesiera(id) {
    try {
        const p = await chiamaApi('/api/bilance/pesiera/' + id);
        $('p-id').value = p.idPesiera; $('p-identificazione').value = p.identificazione ?? ''; $('p-note').value = p.note ?? '';
        masse = (p.masse ?? []).map(m => ({ ...m, dataCertificato: m.dataCertificato ?? '', dataScadenza: m.dataScadenza ?? '', certificatoLat: m.certificatoLat ?? '', centroLat: m.centroLat ?? '' }));
        if (masse.length === 0) masse = [massaVuota()];
        renderMasse();
        $('pesiera-titolo').textContent = 'Modifica pesiera';
        $('pannello-pesiera').classList.remove('nascosto');
        $('pannello-pesiera').scrollIntoView({ behavior: 'smooth', block: 'start' });
    } catch (e) { avvisa(e.message, 'errore'); }
}
async function salvaPesiera(pulsante) {
    if (!$('p-identificazione').value.trim()) { avvisa('Identificazione obbligatoria.', 'errore'); return; }
    const corpo = { id: $('p-id').value ? Number($('p-id').value) : null, identificazione: $('p-identificazione').value, note: $('p-note').value, masse: masse };
    const libera = occupa(pulsante, 'Salvataggio…');
    try { const e = await inviaJson('/api/bilance/pesiera/salva', corpo); $('p-id').value = e.idPesiera; avvisa('Pesiera salvata.', 'successo'); $('pannello-pesiera').classList.add('nascosto'); await caricaPesiere(); }
    catch (err) { avvisa(err.message, 'errore'); } finally { libera(); }
}

// ══ Taratura ══
function nuova() {
    ['t-id', 't-numero', 't-scadenza', 'b-identificazione', 'b-modello', 'b-tipo', 'b-sda', 't-termometro', 't-portata', 't-campo', 'e-carico', 'e-conv', 'r-carico', 'r-conv'].forEach(id => $(id).value = '');
    ['e-carico', 'r-carico'].forEach(id => delete $(id).dataset.auto);
    $('t-pesiera').value = ''; $('t-istruzione').value = 'IO 4-05'; $('b-origine').value = 'interno';
    committente.svuota();
    // 21/12/2026: nessun valore predefinito per d (obbligatoria): prima restava 0,0001 anche su bilance da chilogrammi.
    $('t-uf').value = ''; $('t-coeff').value = '0.0000015'; $('t-maxu').value = '2'; $('t-ttar').value = '21'; $('t-tuso').value = '22';
    $('t-stab').value = '2'; $('t-intervallo').value = '30'; $('t-maxvar').value = '0';
    $('t-data').value = new Date().toISOString().substring(0, 10);
    aggiornaDatalist();
    masseSel = [];
    // 21/12/2026: linearità sempre con 5 righe (zero + 4 carichi consigliati appena c'è la portata).
    eccLetture = [0, 0, 0, 0, 0]; ripLetture = [0, 0, 0, 0, 0];
    linPunti = QUOTE_LINEARITA.map(() => ({ ...puntoLin(0), auto: true }));
    renderEcc(); renderRip(); renderLin(); aggiornaHints(); aggiornaEsito();
    $('taratura-numero').textContent = '';
    $('pannello-risultati-taratura').classList.add('nascosto'); $('pannello-analisi-ai').classList.add('nascosto');
    $('taratura-titolo').textContent = 'Nuova taratura';
    $('pannello-taratura').classList.remove('nascosto'); $('pannello-pesiera').classList.add('nascosto');
    $('b-identificazione').focus();
}
// Quote della linearità (IO 4-05): zero, 25, 50, 75 e 100% della portata. 21/12/2026: «Aggiungi 5 punti» sostituito
// da «Usa carichi consigliati» (carichi ottenibili con la pesiera).
const QUOTE_LINEARITA = [0, 0.25, 0.5, 0.75, 1];
// 21/12/2026: «Usa carichi consigliati»: porta i punti ad almeno 5 e rimette i carichi consigliati (le letture restano).
function usaCarichiConsigliati() {
    while (linPunti.length < QUOTE_LINEARITA.length) linPunti.push({ ...puntoLin(0), auto: true });
    if (num($('t-portata').value) <= 0) { avvisa('Scrivi prima la portata.', 'errore'); renderLin(); return; }
    applicaConsigli(true);
    aggiornaEsito();
}
function puntoLin(c) { return { caricoNominale: c, valoreConvenzionale: 0, lettura: 0, incertezzaMassa: 0, mpeMassa: 0 }; }

function renderEcc() {
    $('tabella-ecc').querySelector('tbody').innerHTML = eccLetture.map((v, i) =>
        `<tr><td>Pos. ${i + 1}</td><td class="numerico"><input type="text" inputmode="decimal" data-i="${i}" value="${v}" style="width:8rem" /></td>
        <td><button type="button" class="pulsante pulsante-tenue ecc-rm" data-i="${i}">×</button></td></tr>`).join('');
    $('tabella-ecc').querySelectorAll('input').forEach(inp => inp.addEventListener('input', () => eccLetture[Number(inp.dataset.i)] = num(inp.value)));
    $('tabella-ecc').querySelectorAll('.ecc-rm').forEach(b => b.addEventListener('click', () => { eccLetture.splice(Number(b.dataset.i), 1); renderEcc(); }));
}
function renderRip() {
    $('tabella-rip').querySelector('tbody').innerHTML = ripLetture.map((v, i) =>
        `<tr><td>${i + 1}</td><td class="numerico"><input type="text" inputmode="decimal" data-i="${i}" value="${v}" style="width:8rem" /></td>
        <td><button type="button" class="pulsante pulsante-tenue rip-rm" data-i="${i}">×</button></td></tr>`).join('');
    $('tabella-rip').querySelectorAll('input').forEach(inp => inp.addEventListener('input', () => ripLetture[Number(inp.dataset.i)] = num(inp.value)));
    $('tabella-rip').querySelectorAll('.rip-rm').forEach(b => b.addEventListener('click', () => { ripLetture.splice(Number(b.dataset.i), 1); renderRip(); }));
}
function renderLin() {
    $('tabella-lin').querySelector('tbody').innerHTML = linPunti.map((p, i) => `<tr>
        <td class="numerico" style="color:#888">${i + 1}</td>
        <td><input type="text" inputmode="decimal" data-i="${i}" data-c="caricoNominale" value="${p.caricoNominale}" style="width:7rem" /></td>
        <td class="numerico"><input type="text" inputmode="decimal" data-i="${i}" data-c="lettura" value="${p.lettura}" style="width:8rem" /></td>
        <td class="numerico cella-fissa" title="dalla pesiera">${gg(p.valoreConvenzionale, 4)}</td>
        <td class="numerico cella-fissa" title="dalla pesiera">${gg(p.incertezzaMassa, 6)}</td>
        <td class="numerico cella-fissa" title="dalla pesiera">${gg(p.mpeMassa, 6)}</td>
        <td class="sottotesto cella-fissa" title="masse della pesiera scelte dal programma">${testo(p.composizione) || '—'}</td>
        <td><button type="button" class="pulsante pulsante-tenue lin-rm" data-i="${i}">×</button></td></tr>`).join('');
    aggiornaAvvisoPesiera();
    $('tabella-lin').querySelectorAll('input').forEach(inp => inp.addEventListener('input', () => {
        const p = linPunti[Number(inp.dataset.i)];
        p[inp.dataset.c] = num(inp.value);
        if (inp.dataset.c === 'caricoNominale') { p.auto = false; risolviPunto(p); renderLin(); }
    }));
    $('tabella-lin').querySelectorAll('.lin-rm').forEach(b => b.addEventListener('click', () => { linPunti.splice(Number(b.dataset.i), 1); renderLin(); }));
}

async function apri(id) {
    try {
        const t = await chiamaApi('/api/bilance/' + id);
        $('t-id').value = t.idTaratura; $('t-pesiera').value = t.idPesiera ?? '';
        $('b-origine').value = t.bilanciaInterna ? 'interno' : 'cliente';
        await committente.imposta(t); aggiornaDatalist();
        $('b-identificazione').value = t.bilanciaIdentificazione ?? ''; $('b-modello').value = t.bilanciaModello ?? '';
        $('b-tipo').value = t.tipo ?? ''; $('b-sda').value = t.sda ?? ''; $('t-termometro').value = t.termometroUtilizzato ?? '';
        $('t-portata').value = t.portata; $('t-campo').value = t.campoTaratura || ''; $('t-uf').value = t.unitaFormato; $('t-coeff').value = t.coefficienteSensibilitaTermica;
        $('t-maxu').value = t.maxIncertezzaAmmessa; $('t-ttar').value = t.temperaturaTaratura; $('t-tuso').value = t.temperaturaUtilizzo;
        $('t-stab').value = t.tempoStabilizzazione ?? 2; $('t-intervallo').value = t.tempoIntervalloLettura ?? 30; $('t-maxvar').value = t.maxVariazioneTemperatura ?? 0;
        $('t-istruzione').value = t.riferimentoIstruzione ?? ''; $('t-responsabile').value = t.responsabile ?? '';
        $('t-data').value = (t.dataTaratura ?? '').substring(0, 10); $('t-scadenza').value = (t.dataScadenza ?? '').substring(0, 10);
        $('t-numero').value = t.numeroRapporto ?? '';
        const pr = t.prove || {};
        $('e-carico').value = pr.eccentricita?.caricoNominale ?? '';
        $('e-conv').value = pr.eccentricita?.valoreConvenzionale ?? '';
        $('r-carico').value = pr.ripetibilitaCarico?.caricoNominale || '';
        $('r-conv').value = pr.ripetibilitaCarico?.valoreConvenzionale || '';
        ['e-carico', 'r-carico'].forEach(id => delete $(id).dataset.auto);
        eccLetture = pr.eccentricita?.letture ?? [0, 0, 0, 0, 0];
        ripLetture = pr.ripetibilita ?? [0, 0, 0, 0, 0];
        linPunti = (pr.linearita ?? [puntoLin(0)]).map(p => ({ ...p, auto: false }));
        renderEcc(); renderRip(); renderLin(); aggiornaHints();
        await caricaMasseSelezionate();
        $('taratura-numero').textContent = t.numeroRapporto ? 'N° ' + t.numeroRapporto : '';
        $('pannello-risultati-taratura').classList.add('nascosto'); $('pannello-analisi-ai').classList.add('nascosto');
        $('taratura-titolo').textContent = 'Modifica taratura';
        aggiornaEsito();
        $('pannello-taratura').classList.remove('nascosto'); $('pannello-pesiera').classList.add('nascosto');
        $('pannello-taratura').scrollIntoView({ behavior: 'smooth', block: 'start' });
    } catch (e) { avvisa(e.message, 'errore'); }
}

function proveDto() {
    return {
        eccentricita: { caricoNominale: num($('e-carico').value), valoreConvenzionale: num($('e-conv').value), letture: eccLetture },
        ripetibilita: ripLetture,
        ripetibilitaCarico: { caricoNominale: num($('r-carico').value), valoreConvenzionale: num($('r-conv').value) },
        linearita: linPunti.map(({ auto, composizione, ...p }) => p)
    };
}
function corpoBase() {
    return {
        portata: num($('t-portata').value), unitaFormato: num($('t-uf').value),
        coefficienteSensibilitaTermica: num($('t-coeff').value), maxIncertezzaAmmessa: num($('t-maxu').value),
        temperaturaTaratura: num($('t-ttar').value), temperaturaUtilizzo: num($('t-tuso').value),
        maxVariazioneTemperatura: num($('t-maxvar').value), prove: proveDto()
    };
}

function renderRisultato(r) {
    $('risultati-sintesi').innerHTML =
        `<p>Eccentricità: scostamento max ${gg(r.eccentricitaScostamentoMax)} g — <strong>${r.eccentricitaConforme ? 'conforme' : 'NON conforme'}</strong>. Ripetibilità: scarto tipo ${gg(r.ripetibilitaScartoTipo, 6)} g — <strong>${r.ripetibilitaConforme ? 'conforme' : 'NON conforme'}</strong>.</p>`
        + `<p>Incertezza estesa massima <strong>${gg(r.incertezzaEstesaMax)} g</strong>, limite ${gg(r.limiteIncertezza)} g (${r.percentualeAmmessa}% del carico minimo di linearità ${gg(r.caricoMinimoLinearita)} g) — <strong>${r.linearitaConforme ? 'conforme' : 'NON conforme'}</strong>.</p>`
        + `<p>Giudizio complessivo: <strong style="color:${r.conforme ? '#1a7f37' : '#b3261e'}">${r.conforme ? 'CONFORME' : 'NON CONFORME'}</strong></p>`;
    $('tabella-risultati').querySelector('tbody').innerHTML = r.punti.map(p =>
        `<tr><td>${gg(p.caricoNominale, 1)}</td><td class="numerico">${gg(p.errore)}</td><td class="numerico">${gg(p.incertezzaEstesa)}</td><td class="numerico">${gg(p.incertezzaEstesaUso)}</td></tr>`).join('');
    $('pannello-risultati-taratura').classList.remove('nascosto');
}
async function calcola(pulsante) {
    const libera = occupa(pulsante, 'Calcolo…');
    try {
        const e = await inviaJson('/api/bilance/calcola', corpoBase());
        if (e.incompleto) { avvisa(e.messaggio, 'errore'); return; }
        renderRisultato(e.risultato); mostraEsito(e);
    }
    catch (e) { avvisa(e.message, 'errore'); } finally { libera(); }
}

// ══ Esito subito (21/12/2026) ══
// Mentre si scrive, il server ricalcola (stesso calcolo validato del rapporto) e accanto a ogni prova compare
// CONFORME / NON CONFORME con il criterio; in alto il giudizio complessivo (conforme solo se lo sono tutte e tre).
let timerEsito = null, richiestaEsito = 0;
function aggiornaEsito() {
    clearTimeout(timerEsito);
    timerEsito = setTimeout(async () => {
        if ($('pannello-taratura').classList.contains('nascosto')) return;
        const n = ++richiestaEsito;
        try {
            const e = await inviaJson('/api/bilance/calcola', corpoBase());
            if (n === richiestaEsito) mostraEsito(e);
        } catch { /* non bloccante: resta l'esito precedente */ }
    }, 400);
}
function badge(id, esito) {
    const el = $('esito-' + id), cr = $('criterio-' + id);
    if (!esito) { el.className = 'esito-prova attesa'; el.textContent = '—'; cr.textContent = ''; return; }
    el.className = 'esito-prova ' + (esito.conforme ? 'ok' : 'ko');
    el.textContent = esito.conforme ? 'CONFORME' : 'NON CONFORME';
    cr.textContent = `${esito.dettaglio} — criterio: ${esito.criterio}.`;
}
function mostraEsito(e) {
    const box = $('giudizio-complessivo');
    if (!e || e.incompleto) {
        ['ecc', 'rip', 'lin'].forEach(id => badge(id, null));
        box.className = 'attesa'; box.textContent = 'Giudizio complessivo: ' + (e?.messaggio || 'inserisci i dati delle prove.');
        mostraAvvisi([]);
        return;
    }
    const r = e.risultato;
    badge('ecc', r.esitoEccentricita); badge('rip', r.esitoRipetibilita); badge('lin', r.esitoLinearita);
    const ko = [['eccentricità', r.esitoEccentricita], ['ripetibilità', r.esitoRipetibilita], ['linearità', r.esitoLinearita]]
        .filter(x => !x[1].conforme).map(x => x[0]);
    box.className = r.conforme ? 'ok' : 'ko';
    box.textContent = r.conforme
        ? 'Giudizio complessivo: CONFORME (eccentricità, ripetibilità e linearità conformi).'
        : `Giudizio complessivo: NON CONFORME — prove non conformi: ${ko.join(', ')}. Ripeti la prova; se resta fuori, avvisa il Responsabile.`;
    mostraAvvisi((e.avvisi || []).map(a => a.messaggio).concat(avvisiMasseScadute()));
}
function mostraAvvisi(lista) {
    $('avvisi-taratura').innerHTML = lista.map(m => `<li>⚠ ${testo(m)}</li>`).join('');
}
// Masse della pesiera usate nei carichi e scadute alla data della taratura.
function avvisiMasseScadute() {
    const data = $('t-data').value; if (!data || !masseSel.length) return [];
    const usate = new Set();
    [num($('e-carico').value), num($('r-carico').value), ...linPunti.map(p => p.caricoNominale)].forEach(c => {
        const r = c > 0 ? risolviCarico(c) : null;
        (r?.masse || []).forEach(m => usate.add(m));
    });
    const scadute = [...usate].filter(m => m.dataScadenza && String(m.dataScadenza).substring(0, 10) < data);
    return scadute.length ? [`Masse con certificato scaduto alla data della taratura: ${scadute.map(m => gg(m.valoreNominale, m.valoreNominale < 1 ? 1 : 0) + ' g').join(', ')}. Se le hai usate, la taratura non è valida.`] : [];
}

function risolviBilancia() {
    const interno = $('b-origine').value === 'interno'; const nome = $('b-identificazione').value.trim();
    const trovato = interno ? strumenti.find(v => (v.nome || '').toLowerCase() === nome.toLowerCase()) : null;
    return { interna: interno, idStrumentoArcLab: trovato ? trovato.id : null, idClienteArcLab: null };
}
async function salva(pulsante) {
    if (!$('b-identificazione').value.trim()) { avvisa('Identificazione bilancia obbligatoria.', 'errore'); return; }
    if (num($('t-uf').value) <= 0) { avvisa('Scrivi la divisione d (unità di formato): è obbligatoria.', 'errore'); $('t-uf').focus(); return; }
    const b = risolviBilancia();
    const corpo = Object.assign(corpoBase(), {
        id: $('t-id').value ? Number($('t-id').value) : null,
        idPesiera: $('t-pesiera').value ? Number($('t-pesiera').value) : null,
        bilanciaIdentificazione: $('b-identificazione').value, bilanciaModello: $('b-modello').value,
        tipo: $('b-tipo').value || null, sda: $('b-sda').value || null, termometroUtilizzato: $('t-termometro').value || null,
        campoTaratura: num($('t-campo').value), tempoStabilizzazione: num($('t-stab').value),
        tempoIntervalloLettura: num($('t-intervallo').value), maxVariazioneTemperatura: num($('t-maxvar').value),
        bilanciaInterna: b.interna, bilanciaIdStrumentoArcLab: b.idStrumentoArcLab, bilanciaIdClienteArcLab: b.idClienteArcLab,
        ...committente.leggi(),
        numeroRapporto: $('t-numero').value || null, dataTaratura: $('t-data').value, dataScadenza: $('t-scadenza').value || null,
        riferimentoIstruzione: $('t-istruzione').value, responsabile: $('t-responsabile').value || null
    });
    const libera = occupa(pulsante, 'Salvataggio…');
    try { const e = await inviaJson('/api/bilance/salva', corpo); $('t-id').value = e.idTaratura; $('t-numero').value = e.numeroRapporto; $('taratura-numero').textContent = 'N° ' + e.numeroRapporto; avvisa('Taratura salvata.', 'successo'); await caricaRegistro(); }
    catch (err) { avvisa(err.message, 'errore'); } finally { libera(); }
}

function duplica() {
    const copia = $('t-copia-letture')?.checked ?? true;
    const ripCarico = $('r-carico').value, ripConv = $('r-conv').value;
    const stato = { pesiera: $('t-pesiera').value, portata: $('t-portata').value, uf: $('t-uf').value, coeff: $('t-coeff').value, maxu: $('t-maxu').value, ttar: $('t-ttar').value, tuso: $('t-tuso').value, ist: $('t-istruzione').value, data: $('t-data').value, scad: $('t-scadenza').value, resp: $('t-responsabile').value, ecarico: $('e-carico').value, econv: $('e-conv').value };
    const ecc = copia ? [...eccLetture] : eccLetture.map(() => 0);
    const rip = copia ? [...ripLetture] : ripLetture.map(() => 0);
    const lin = linPunti.map(p => copia ? { ...p } : { ...p, lettura: 0 });
    ['t-id', 't-numero', 'b-identificazione', 'b-modello', 'b-tipo', 'b-sda'].forEach(id => $(id).value = '');
    $('t-pesiera').value = stato.pesiera; $('t-portata').value = stato.portata; $('t-uf').value = stato.uf; $('t-coeff').value = stato.coeff; $('t-maxu').value = stato.maxu; $('t-ttar').value = stato.ttar; $('t-tuso').value = stato.tuso; $('t-istruzione').value = stato.ist; $('t-data').value = stato.data; $('t-scadenza').value = stato.scad; $('t-responsabile').value = stato.resp; $('e-carico').value = stato.ecarico; $('e-conv').value = stato.econv;
    aggiornaDatalist();   // 03/11/2026: committente e origine restano quelli della taratura duplicata
    $('r-carico').value = ripCarico; $('r-conv').value = ripConv;
    eccLetture = ecc; ripLetture = rip; linPunti = lin; renderEcc(); renderRip(); renderLin(); aggiornaEsito();
    $('taratura-numero').textContent = ''; $('pannello-risultati-taratura').classList.add('nascosto'); $('pannello-analisi-ai').classList.add('nascosto');
    $('taratura-titolo').textContent = 'Nuova taratura (duplicata)'; $('b-identificazione').focus();
    avvisa('Duplicata: inserisci la nuova bilancia.', 'successo');
}

async function scaricaRapporto(pulsante, formato) {
    const id = $('t-id').value; if (!id) { avvisa('Salva prima la taratura.', 'errore'); return; }
    const libera = occupa(pulsante, 'Genero…');
    try {
        const risposta = await fetch(`/api/bilance/${id}/rapporto`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ formato, responsabile: $('t-responsabile').value }) });
        if (!risposta.ok) { let m = `Errore ${risposta.status}`; try { const c = await risposta.json(); if (c.messaggio) m = c.messaggio; } catch { } throw new Error(m); }
        const blob = await risposta.blob(); const cd = risposta.headers.get('Content-Disposition') || ''; const mm = cd.match(/filename="?([^"]+)"?/);
        const nome = mm ? mm[1] : (formato === 'word' ? 'Rapporto_Bilancia.rtf' : 'Rapporto_Bilancia.pdf');
        const url = URL.createObjectURL(blob); const a = document.createElement('a'); a.href = url; a.download = nome; document.body.appendChild(a); a.click(); a.remove(); URL.revokeObjectURL(url);
        avvisa('Rapporto generato.', 'successo');
    } catch (e) { avvisa(e.message, 'errore'); } finally { libera(); }
}

async function analizza(pulsante) {
    const id = $('t-id').value; if (!id) { avvisa('Salva prima la taratura.', 'errore'); return; }
    const libera = occupa(pulsante, 'Analisi…');
    try {
        const r = await inviaJson(`/api/bilance/${id}/analizza`, {});
        $('pannello-analisi-ai').classList.remove('nascosto');
        $('analisi-ai-badge').textContent = (r.daArchivio ? 'da archivio · ' : '') + (r.dataAnalisi || '');
        const an = r.anomalie || [];
        $('analisi-ai-anomalie').innerHTML = an.length === 0 ? '<p class="sottotesto">Nessuna anomalia dai controlli automatici.</p>'
            : '<ul>' + an.map(a => `<li><strong style="color:${a.livello === 'Errore' ? '#b3261e' : '#9a6700'}">${testo(a.livello)}</strong>${a.punto ? ' — ' + testo(a.punto) : ''}: ${testo(a.messaggio)}</li>`).join('') + '</ul>';
        $('analisi-ai-testo').textContent = r.testo || '';
    } catch (e) { avvisa(e.message, 'errore'); } finally { libera(); }
}

// ══ Validazione ══
async function caricaStatoValidazione() {
    const el = $('validazione-stato'); if (!el) return;
    try {
        const s = await chiamaApi('/api/bilance/validazione/stato'); const av = $('validazione-avviso');
        if (!s.eseguitaMai) { el.textContent = 'mai eseguita'; av.textContent = 'La validazione del calcolo non è mai stata eseguita.'; av.classList.remove('nascosto'); }
        else { el.textContent = `ultima: ${s.data} — ${s.validato ? 'VALIDATO' : 'NON VALIDATO'}`;
            if (s.scaduta) { av.textContent = `Ultima validazione del ${s.data}: oltre ${s.mesiValidita} mesi fa.`; av.classList.remove('nascosto'); }
            else if (!s.validato) { av.textContent = 'L\'ultima validazione risulta NON VALIDATA.'; av.classList.remove('nascosto'); }
            else av.classList.add('nascosto'); }
    } catch { /* non bloccante */ }
}
async function caricaRegistroValidazioni() {
    const tb = $('tabella-validazioni'); if (!tb) return;
    try {
        const r = await chiamaApi('/api/bilance/validazione/elenco');
        tb.querySelector('tbody').innerHTML = r.length === 0 ? '<tr><td colspan="7" class="vuoto">Nessuna validazione.</td></tr>'
            : r.map(v => `<tr><td>${testo(v.data)}</td><td>${v.validato ? '<strong style="color:#1a7f37">VALIDATO</strong>' : '<strong style="color:#b3261e">NON VALIDATO</strong>'}</td>
                <td class="numerico">${v.numeroOk}/${v.numeroKo}</td><td>${testo(v.versioneSet)}</td><td>${testo(v.versioneApplicazione) || '—'}</td><td>${testo(v.operatore) || '—'}</td>
                <td><a href="/api/bilance/validazione/${v.idEsito}/rapporto" target="_blank" rel="noopener">PDF</a></td></tr>`).join('');
    } catch { /* non bloccante */ }
}
async function valida(pulsante) {
    const libera = occupa(pulsante, 'Validazione…');
    try {
        const e = await inviaJson('/api/bilance/validazione/esegui', {});
        $('validazione-esito').classList.remove('nascosto');
        $('validazione-badge').innerHTML = e.validato ? `<p><strong style="color:#1a7f37">VALIDATO</strong> — ${e.numeroOk} confronti OK (${testo(e.data)})</p>` : `<p><strong style="color:#b3261e">NON VALIDATO</strong> — ${e.numeroKo} KO su ${e.numeroOk + e.numeroKo}</p>`;
        avvisa(e.validato ? 'Validazione superata.' : 'Validazione NON superata.', e.validato ? 'successo' : 'errore');
        await caricaStatoValidazione(); await caricaRegistroValidazioni();
    } catch (err) { avvisa(err.message, 'errore'); } finally { libera(); }
}

// ══ Avvio ══
$('b-origine')?.addEventListener('change', aggiornaDatalist);
// Bilancia del cliente scelta tra quelle già tarate: riprende il modello.
$('b-identificazione')?.addEventListener('change', () => {
    if ($('b-origine').value === 'interno' || $('b-modello').value.trim()) return;
    const nome = $('b-identificazione').value.trim().toLowerCase();
    const s = committente.strumenti().find(v => (v.identificazione || '').toLowerCase() === nome);
    if (s?.codice) $('b-modello').value = s.codice;
});
$('t-pesiera')?.addEventListener('change', caricaMasseSelezionate);
$('t-portata')?.addEventListener('input', autoCoeff);
$('t-uf')?.addEventListener('input', autoCoeff);
$('t-campo')?.addEventListener('input', applicaConsigli);
$('e-carico')?.addEventListener('input', () => { delete $('e-carico').dataset.auto; risolviEccentricita(); });
$('r-carico')?.addEventListener('input', () => { delete $('r-carico').dataset.auto; risolviRipetibilita(); });
// 21/12/2026: ogni modifica nella scheda ricalcola l'esito (con un attimo di attesa)
$('pannello-taratura')?.addEventListener('input', aggiornaEsito);
$('pannello-taratura')?.addEventListener('change', aggiornaEsito);
$('pannello-taratura')?.addEventListener('click', (ev) => { if (ev.target.closest('.ecc-rm, .rip-rm, .lin-rm, #btn-ecc-riga, #btn-rip-riga, #btn-lin-riga')) aggiornaEsito(); });
$('btn-nuova-pesiera')?.addEventListener('click', nuovaPesiera);
$('btn-massa-riga')?.addEventListener('click', () => { masse.push(massaVuota()); renderMasse(); });
$('btn-pesiera-predefinita')?.addEventListener('click', caricaPesieraPredefinita);
$('btn-pesiera-annulla')?.addEventListener('click', () => $('pannello-pesiera').classList.add('nascosto'));
$('btn-pesiera-salva')?.addEventListener('click', (e) => salvaPesiera(e.currentTarget));
$('mostra-eliminate')?.addEventListener('change', caricaRegistro);
$('btn-elimina-registro')?.addEventListener('click', async () => {
    const numero = $('t-numero')?.value?.trim();
    if (await eliminaDalRegistro('/api/bilance', $('t-id').value, numero ? 'la taratura ' + numero : 'la taratura aperta')) {
        $('pannello-taratura').classList.add('nascosto');
        await caricaRegistro();
    }
});
$('btn-nuova-taratura')?.addEventListener('click', nuova);
$('btn-taratura-annulla')?.addEventListener('click', () => $('pannello-taratura').classList.add('nascosto'));
$('btn-ecc-riga')?.addEventListener('click', () => { eccLetture.push(0); renderEcc(); });
$('btn-rip-riga')?.addEventListener('click', () => { ripLetture.push(0); renderRip(); });
$('btn-lin-riga')?.addEventListener('click', () => { linPunti.push(puntoLin(0)); renderLin(); });
$('btn-lin-gruppo')?.addEventListener('click', usaCarichiConsigliati);
$('btn-calcola')?.addEventListener('click', (e) => calcola(e.currentTarget));
$('btn-taratura-salva')?.addEventListener('click', (e) => salva(e.currentTarget));
$('btn-taratura-duplica')?.addEventListener('click', duplica);
$('btn-taratura-pdf')?.addEventListener('click', (e) => scaricaRapporto(e.currentTarget, 'pdf'));
$('btn-taratura-word')?.addEventListener('click', (e) => scaricaRapporto(e.currentTarget, 'word'));
$('btn-taratura-analizza')?.addEventListener('click', (e) => analizza(e.currentTarget));
$('btn-valida')?.addEventListener('click', (e) => valida(e.currentTarget));

caricaAnagrafiche();
caricaPesiere();
caricaRegistro();
caricaStatoValidazione();
caricaRegistroValidazioni();
