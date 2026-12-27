/* ═══════════════════════════════════════════════════════════
   Portale Clienti MARE.A
   ═══════════════════════════════════════════════════════════ */

const CHIAVE_TOKEN  = 'marea_sessione';
const CHIAVE_CODICE = 'marea_codice';
const INTESTAZIONE  = 'X-Sessione-Portale';

let sessione = null;
let insediamentiTutti = [];

// ── Comunicazione ──────────────────────────────────────────

/**
 * Il token viaggia in un'intestazione dedicata, non in un cookie:
 * evita la superficie di attacco delle richieste cross-site.
 */
async function api(url, opzioni = {}) {
    const token = sessionStorage.getItem(CHIAVE_TOKEN);

    const risposta = await fetch(url, {
        ...opzioni,
        headers: {
            'Accept': 'application/json',
            ...(opzioni.body ? { 'Content-Type': 'application/json' } : {}),
            ...(token ? { [INTESTAZIONE]: token } : {}),
            ...(opzioni.headers || {})
        }
    });

    // Una sessione scaduta si riconosce solo se un token era stato inviato:
    // in fase di accesso il 401 significa credenziali errate, non sessione
    // scaduta, e il messaggio del server va mostrato così com'è.
    if (risposta.status === 401 && token) {
        esci(false);
        throw new Error('Sessione scaduta.');
    }

    if (!risposta.ok) {
        let messaggio = `Errore ${risposta.status}`;
        try { messaggio = (await risposta.json()).messaggio ?? messaggio; } catch { }
        throw new Error(messaggio);
    }

    return risposta.status === 204 ? null : risposta.json();
}

const invia = (url, corpo) => api(url, { method: 'POST', body: JSON.stringify(corpo) });

function testo(valore) {
    if (valore === null || valore === undefined) return '';
    return String(valore)
        .replace(/&/g, '&amp;').replace(/</g, '&lt;')
        .replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

function etichettaStato(stato) {
    const mappa = {
        Certificato:      ['verde',   'Certificato'],
        InCorso:          ['arancio', 'In corso'],
        SpeditoOriginale: ['viola',   'Spedito in originale']
    };
    const [classe, etichetta] = mappa[stato] ?? ['grigio', stato];
    return `<span class="stato stato-${classe}">${etichetta}</span>`;
}

// ── Accesso ────────────────────────────────────────────────

async function entra(evento) {
    evento.preventDefault();

    const codice      = document.getElementById('codice').value.trim();
    const credenziale = document.getElementById('credenziale').value;
    const errore      = document.getElementById('errore-accesso');
    const pulsante    = document.getElementById('btn-entra');

    errore.classList.add('nascosto');
    pulsante.disabled = true;
    pulsante.textContent = 'Accesso in corso…';

    try {
        // Le credenziali viaggiano nel corpo della richiesta, mai nell'indirizzo
        const esito = await invia('/api/accesso/entra', {
            codiceContabilita: codice,
            credenziale,
            tokenDispositivo: leggiBrowser(codice)
        });

        // 18/11/2026: primo accesso da questo browser con la partita IVA → codice via email.
        if (esito.verifica) {
            document.getElementById('credenziale').value = '';
            apriVerifica(codice, esito);
            return;
        }

        sessionStorage.setItem(CHIAVE_TOKEN, esito.token);

        if (document.getElementById('ricorda').checked) {
            localStorage.setItem(CHIAVE_CODICE, codice);
        } else {
            localStorage.removeItem(CHIAVE_CODICE);
        }

        // Il campo viene svuotato subito: il valore non deve restare
        // nel documento più del necessario
        document.getElementById('credenziale').value = '';

        sessione = esito;
        await mostraApplicazione();

    } catch (e) {
        errore.textContent = e.message;
        errore.classList.remove('nascosto');
    } finally {
        pulsante.disabled = false;
        pulsante.textContent = 'Accedi';
    }
}

async function esci(chiamaServer = true) {
    if (chiamaServer) {
        try { await api('/api/accesso/esci', { method: 'POST' }); } catch { }
    }

    sessionStorage.removeItem(CHIAVE_TOKEN);
    sessione = null;

    document.getElementById('applicazione').classList.add('nascosto');
    document.getElementById('schermata-accesso').classList.remove('nascosto');
}

// ── Applicazione ───────────────────────────────────────────

async function mostraApplicazione() {
    document.getElementById('schermata-accesso').classList.add('nascosto');
    document.getElementById('applicazione').classList.remove('nascosto');
    document.getElementById('nome-cliente').textContent = sessione.ragioneSociale ?? '';
    // 17/11/2026: il cambio password è per i clienti, non per l'accesso operatore.
    document.getElementById('btn-password').classList.toggle('nascosto', !!sessione.operatore);

    if (sessione.operatore) {
        document.getElementById('barra-operatore').classList.remove('nascosto');
        await caricaClienti();
    }

    impostaPeriodoPredefinito();
    await caricaFiltri();
    // 20/12/2026: solo le sezioni accese per questo cliente; si apre la prima.
    const visibili = await caricaSezioni();
    document.getElementById('nessuna-sezione').classList.toggle('nascosto', visibili.length > 0);
    if (!visibili.length) {
        for (const id of ['sezione-campioni', 'sezione-offerte', 'sezione-ordini', 'sezione-documenti'])
            document.getElementById(id).classList.add('nascosto');
        return;
    }
    mostraScheda(visibili[0]);
    if (visibili[0] === 'sezione-campioni') await cerca();
}

// 20/12/2026 («Pubblicazione nel portale»): schede da mostrare. All'operatore tutte, con la nota «spenta per i clienti» /
// «solo clienti di prova». Se l'elenco non si legge, restano tutte (il portale risponde comunque «non disponibile»).
async function caricaSezioni() {
    let elenco = null;
    try { elenco = await api('/api/accesso/sezioni'); } catch { /* restano tutte */ }
    const visibili = [];
    document.querySelectorAll('.scheda').forEach(b => {
        if (!b.dataset.nome) b.dataset.nome = b.textContent.trim();
        const s = elenco?.find(x => x.codice === b.dataset.sezione);
        const vede = !s || s.visibile;
        b.classList.toggle('nascosto', !vede);
        b.textContent = b.dataset.nome + (s?.nota ? ` (${s.nota})` : '');
        if (vede) visibili.push(b.dataset.scheda);
    });
    return visibili;
}

function impostaPeriodoPredefinito() {
    const oggi = new Date();
    const seiMesiFa = new Date(oggi);
    seiMesiFa.setMonth(oggi.getMonth() - 6);

    document.getElementById('f-a').value  = oggi.toISOString().slice(0, 10);
    document.getElementById('f-da').value = seiMesiFa.toISOString().slice(0, 10);
}

async function caricaClienti() {
    const clienti = await api('/api/campioni/clienti');
    const select = document.getElementById('scelta-cliente');
    select.innerHTML = '<option value="">Tutti i clienti</option>' +
        clienti.map(c => `<option value="${c.id}">${testo(c.nome)}</option>`).join('');
}

async function caricaFiltri() {
    const idCliente = document.getElementById('scelta-cliente')?.value;
    const url = idCliente ? `/api/campioni/filtri?idCliente=${idCliente}` : '/api/campioni/filtri';

    const filtri = await api(url);
    insediamentiTutti = filtri.insediamenti;

    popola('f-insediamento', filtri.insediamenti, 'Tutte');
    popola('f-matrice',      filtri.matrici,      'Tutte');
    popola('f-controllo',    filtri.controlli,    'Tutti');
}

function popola(id, voci, etichettaVuota) {
    const select = document.getElementById(id);
    select.innerHTML = `<option value="">${etichettaVuota}</option>` +
        voci.map(v => `<option value="${v.id}">${testo(v.nome)}</option>`).join('');
}

// ── Ricerca ────────────────────────────────────────────────

function leggiCriteri() {
    const valore = id => document.getElementById(id).value || null;
    const numero = id => Number(document.getElementById(id).value) || null;

    return {
        dataDa: valore('f-da'),
        dataA:  valore('f-a'),
        idCliente:      numero('scelta-cliente'),
        idInsediamento: numero('f-insediamento'),
        idMatrice:      numero('f-matrice'),
        idControllo:    numero('f-controllo'),
        luogoPrelievo:   valore('f-luogo'),
        puntoPrelievo:   valore('f-punto'),
        verbalePrelievo: valore('f-verbale'),
        testoLibero:     valore('f-testo'),
        stato: valore('f-stato'),
        limite: 200
    };
}

async function cerca() {
    const pulsante = document.getElementById('btn-cerca');
    pulsante.disabled = true;

    try {
        const esito = await invia('/api/campioni/cerca', leggiCriteri());

        document.getElementById('s-totale').textContent      = esito.sintesi.totale;
        document.getElementById('s-certificati').textContent = esito.sintesi.certificati;
        document.getElementById('s-corso').textContent       = esito.sintesi.inCorso;

        document.getElementById('conteggio').textContent =
            esito.sintesi.totale === 0
                ? 'Nessun campione corrisponde ai criteri impostati.'
                : `${esito.sintesi.totale} campioni`;

        document.getElementById('avviso-troncato')
            .classList.toggle('nascosto', !esito.troncato);

        disegna(esito.campioni);

    } catch (e) {
        document.getElementById('conteggio').textContent = e.message;
    } finally {
        pulsante.disabled = false;
    }
}

async function esporta() {
    const pulsante = document.getElementById('btn-esporta');
    pulsante.disabled = true;
    try {
        const token = sessionStorage.getItem(CHIAVE_TOKEN);
        const risposta = await fetch('/api/campioni/esporta', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                ...(token ? { [INTESTAZIONE]: token } : {})
            },
            body: JSON.stringify(leggiCriteri())
        });
        if (risposta.status === 401 && token) { esci(false); throw new Error('Sessione scaduta.'); }
        // 27/12/2026: il messaggio del server (es. limite di velocità, registro degli scarichi non disponibile).
        if (!risposta.ok) { let msg = `Errore ${risposta.status}`; try { msg = (await risposta.json()).messaggio || msg; } catch { } throw new Error(msg); }

        const blob = await risposta.blob();
        const cd = risposta.headers.get('content-disposition') || '';
        const nome = (cd.match(/filename="?([^"]+)"?/) || [])[1] || 'Campioni.xlsx';
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = nome;
        a.click();
        URL.revokeObjectURL(a.href);
    } catch (e) {
        document.getElementById('conteggio').textContent = e.message;
    } finally {
        pulsante.disabled = false;
    }
}

function disegna(campioni) {
    const cliccabile = sessione?.operatore === true;

    document.querySelector('#tabella-campioni tbody').innerHTML = campioni.map(c => `
        <tr class="${cliccabile ? 'riga-cliccabile' : ''}"
            ${cliccabile ? `data-id="${c.idCampione}" data-numero="${testo(c.numeroCampione)}"` : ''}>
            <td>${etichettaStato(c.stato)}</td>
            <td class="codice">${testo(c.numeroCampione)}</td>
            <td>${testo(c.dataRicezione) || '—'}</td>
            <td>${testo(c.dataPrelievo) || '—'}</td>
            <td>${testo(c.nomeInsediamento) || '—'}</td>
            <td>${testo(c.denominazioneCampione)}</td>
            <td>${testo(c.matrice) || '—'}</td>
            <td>${testo(c.controllo) || '—'}</td>
            <td>${testo(c.luogoPrelievo) || '—'}</td>
            <td>${testo(c.puntoPrelievo) || '—'}</td>
            <td>${testo(c.verbalePrelievo) || '—'}</td>
        </tr>`).join('');

    if (cliccabile) {
        document.querySelectorAll('#tabella-campioni .riga-cliccabile').forEach(riga =>
            riga.addEventListener('click', () =>
                mostraProve(Number(riga.dataset.id), riga.dataset.numero)));
    }
}

// ── Dettaglio prove (solo operatore) ───────────────────────

async function mostraProve(idCampione, numero) {
    const pannello = document.getElementById('pannello-prove');
    pannello.classList.remove('nascosto');
    document.getElementById('titolo-prove').textContent = `Campione ${numero}`;
    pannello.scrollIntoView({ behavior: 'smooth', block: 'nearest' });

    const corpo = document.querySelector('#tabella-prove tbody');
    corpo.innerHTML = '<tr><td colspan="7" class="attesa">Caricamento…</td></tr>';

    try {
        const prove = await api(`/api/campioni/${idCampione}/prove`);

        corpo.innerHTML = prove.map(p => `
            <tr>
                <td><strong>${testo(p.parametro)}</strong>
                    ${p.accreditato ? '<span class="accreditato" title="Metodo accreditato">A</span>' : ''}</td>
                <td class="numerico">${testo(p.valore)}</td>
                <td>${testo(p.unitaMisura) || '—'}</td>
                <td class="numerico">${testo(p.intervallo) || '—'}</td>
                <td class="sottotesto">${testo(p.riferimentoNormativo) || '—'}</td>
                <td>${p.verificaValore === true  ? '<span class="ok">Verificato</span>'
                    : p.verificaValore === false ? '<span class="ko">Non verificato</span>'
                    : '<span class="neutro">—</span>'}</td>
                <td class="sottotesto">${testo(p.laboratorioEsterno) || 'MARE.A'}</td>
            </tr>`).join('');

    } catch (e) {
        corpo.innerHTML = `<tr><td colspan="7" class="errore">${testo(e.message)}</td></tr>`;
    }
}

// ── Avvio ──────────────────────────────────────────────────

// ── Offerte (17/11/2026) ───────────────────────────────────

const euro = (v) => Number(v || 0).toLocaleString('it-IT', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + ' €';

function mostraScheda(id) {
    document.querySelectorAll('.scheda').forEach(b => b.classList.toggle('attiva', b.dataset.scheda === id));
    for (const sezione of ['sezione-campioni', 'sezione-offerte', 'sezione-ordini', 'sezione-documenti'])
        document.getElementById(sezione).classList.toggle('nascosto', id !== sezione);
    if (id === 'sezione-offerte') caricaOfferta();
    if (id === 'sezione-ordini') apriOrdini();
    if (id === 'sezione-documenti') caricaDocumenti();
}

// ── Ordini di accettazione (18/11/2026) ────────────────────

let ordiniPreparati = false;

function apriOrdini() {
    if (!ordiniPreparati) {
        const oggi = new Date();
        const unAnnoFa = new Date(oggi.getFullYear() - 1, oggi.getMonth(), oggi.getDate());
        const iso = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
        document.getElementById('o-dal').value = iso(unAnnoFa);
        document.getElementById('o-al').value = iso(oggi);
        ordiniPreparati = true;
    }
    // Insediamenti: gli stessi dei filtri dei campioni (già caricati per il cliente corrente).
    popola('o-insediamento', insediamentiTutti ?? [], 'Tutti');
    cercaOrdini();
}

async function cercaOrdini() {
    const stato = document.getElementById('ordini-stato');
    const corpo = document.querySelector('#tabella-ordini tbody');
    corpo.innerHTML = '';
    const idCliente = clienteOfferta();
    if (sessione?.operatore && !idCliente) { stato.textContent = 'Accesso operatore: scegli un cliente in alto.'; return; }
    const p = new URLSearchParams();
    if (idCliente) p.set('idCliente', idCliente);
    for (const [chiave, id] of [['dal', 'o-dal'], ['al', 'o-al'], ['idInsediamento', 'o-insediamento'], ['lotto', 'o-lotto']]) {
        const v = document.getElementById(id).value.trim();
        if (v) p.set(chiave, v);
    }
    stato.textContent = 'Ricerca in corso…';
    try {
        const lotti = await api('/api/ordini?' + p.toString());
        stato.textContent = lotti.length ? `${lotti.length} lotti` + (lotti.length >= 2000 ? ' (i più recenti: restringi il periodo)' : '') : 'Nessun lotto nel periodo.';
        corpo.innerHTML = lotti.map(l => `<tr>
            <td><strong>${testo(l.codLotto)}</strong></td>
            <td>${testo(l.dataRicezione ?? '')}</td>
            <td>${testo(l.insediamento ?? '')}${l.insediamentoCitta ? ` <span class="piccolo-nota">${testo(l.insediamentoCitta)}</span>` : ''}</td>
            <td class="numerico">${l.numeroCampioni}</td>
            <td>${l.pronto
                ? `<button class="pulsante-tenue" data-lotto="${l.idLotto}" data-cod="${testo(l.codLotto)}" data-anteprima="1">Anteprima</button>
                   <button class="pulsante-tenue" data-lotto="${l.idLotto}" data-cod="${testo(l.codLotto)}">Scarica PDF</button>`
                : '<span class="stato stato-arancio">In preparazione</span>'}</td>
        </tr>`).join('');
    } catch (e) { stato.textContent = e.message; }
}

async function scaricaOrdine(pulsante) {
    // 18/11/2026: «Anteprima» apre il PDF in una nuova scheda del browser invece di scaricarlo. La scheda si apre
    // subito (dentro il clic, altrimenti il browser la blocca) e riceve il PDF quando è pronto.
    const anteprima = pulsante.dataset.anteprima === '1';
    const finestra = anteprima ? window.open('', '_blank') : null;
    if (finestra) finestra.document.title = 'Preparazione dell\'Ordine…';
    pulsante.disabled = true;
    const testoPrima = pulsante.textContent;
    pulsante.textContent = 'Preparazione…';
    try {
        const token = sessionStorage.getItem(CHIAVE_TOKEN);
        const id = clienteOfferta();
        const risposta = await fetch(`/api/ordini/${pulsante.dataset.lotto}/pdf` + (id ? `?idCliente=${id}` : ''), {
            headers: token ? { [INTESTAZIONE]: token } : {}
        });
        if (risposta.status === 401 && token) { esci(false); throw new Error('Sessione scaduta.'); }
        if (!risposta.ok) {
            let msg = `Errore ${risposta.status}`;
            try { msg = (await risposta.json()).messaggio || msg; } catch { /* corpo non JSON */ }
            throw new Error(msg);
        }
        const blob = new Blob([await risposta.blob()], { type: 'application/pdf' });
        const indirizzo = URL.createObjectURL(blob);
        if (anteprima) {
            if (finestra) finestra.location.href = indirizzo;
            else window.open(indirizzo, '_blank');
            setTimeout(() => URL.revokeObjectURL(indirizzo), 60000);
        } else {
            const cd = risposta.headers.get('content-disposition') || '';
            const nome = (cd.match(/filename="?([^";]+)"?/) || [])[1] || `Ordine_${pulsante.dataset.cod}.pdf`;
            const a = document.createElement('a');
            a.href = indirizzo;
            a.download = nome;
            a.click();
            URL.revokeObjectURL(indirizzo);
        }
    } catch (e) {
        if (finestra) finestra.close();
        document.getElementById('ordini-stato').textContent = e.message;
    } finally {
        pulsante.disabled = false;
        pulsante.textContent = testoPrima;
    }
}

// ── Documenti (19/11/2026) ─────────────────────────────────
// Tutti i documenti del cliente arrivano in una volta; i filtri lavorano nel browser. Area predefinita: Laboratorio.

const AREE_DOCUMENTI = ['Laboratorio', 'HACCP', 'Sicurezza', 'Formazione', 'Privacy', 'Legionella', 'Piscine', 'Altro'];
const MASSIMO_RIGHE_DOCUMENTI = 500;
let documenti = [];
let documentiCliente = undefined;

const dataIt = (iso) => iso ? iso.split('-').reverse().join('/') : '';

async function caricaDocumenti(forza = false) {
    const stato = document.getElementById('documenti-stato');
    const idCliente = clienteOfferta();
    if (sessione?.operatore && !idCliente) {
        documenti = []; documentiCliente = undefined;
        document.querySelector('#tabella-documenti tbody').innerHTML = '';
        stato.textContent = 'Accesso operatore: scegli un cliente in alto.';
        return;
    }
    if (!forza && documentiCliente === idCliente) { filtraDocumenti(); return; }
    stato.textContent = 'Caricamento dei documenti…';
    try {
        documenti = await api('/api/documenti' + (idCliente ? `?idCliente=${idCliente}` : ''));
        documentiCliente = idCliente;
        preparaFiltriDocumenti();
        filtraDocumenti();
    } catch (e) { stato.textContent = e.message; }
}

function preparaFiltriDocumenti() {
    const area = document.getElementById('d-area');
    const presenti = new Set(documenti.map(d => d.area));
    const scelta = area.value || 'Laboratorio';
    area.innerHTML = '<option value="">Tutte</option>' + AREE_DOCUMENTI
        .map(a => `<option value="${a}">${a}${presenti.has(a) ? '' : ' (nessuno)'}</option>`).join('');
    area.value = scelta;
    aggiornaTendineDocumenti();
}

// Insediamenti e tipi: quelli presenti nei documenti dell'area scelta.
function aggiornaTendineDocumenti() {
    const area = document.getElementById('d-area').value;
    const base = documenti.filter(d => !area || d.area === area);
    const riempi = (id, valori) => {
        const sel = document.getElementById(id);
        const prima = sel.value;
        const unici = [...new Set(valori.filter(v => v))].sort((a, b) => a.localeCompare(b, 'it'));
        sel.innerHTML = '<option value="">Tutti</option>' + unici.map(v => `<option value="${testo(v)}">${testo(v)}</option>`).join('');
        if (unici.includes(prima)) sel.value = prima;
    };
    riempi('d-insediamento', base.map(d => d.insediamento));
    riempi('d-tipo', base.map(d => d.tipo));
}

function filtraDocumenti() {
    const v = (id) => document.getElementById(id).value.trim();
    const contiene = (campo, cerca) => !cerca || (campo || '').toLowerCase().includes(cerca.toLowerCase());
    const traDate = (iso, dal, al) => (!dal || (iso && iso >= dal)) && (!al || (iso && iso <= al));
    const f = {
        area: v('d-area'), esito: v('d-esito'), letto: v('d-letto'), ins: v('d-insediamento'), tipo: v('d-tipo'),
        dal: v('d-dal'), al: v('d-al'), titolo: v('d-titolo'), campione: v('d-campione'), pdal: v('d-pdal'), pal: v('d-pal'),
        verbale: v('d-verbale'), luogo: v('d-luogo'), punto: v('d-punto'), sdal: v('d-sdal'), sal: v('d-sal'), tag: v('d-tag')
    };
    const righe = documenti.filter(d =>
        (!f.area || d.area === f.area) &&
        (f.esito === '' || (f.esito === '1' ? d.isPositivo === true : d.isPositivo === false)) &&
        (f.letto === '' || (f.letto === '1') === d.letto) &&
        (!f.ins || d.insediamento === f.ins) &&
        (!f.tipo || d.tipo === f.tipo) &&
        traDate(d.dataUpload, f.dal, f.al) && traDate(d.dataPrelievo, f.pdal, f.pal) && traDate(d.scadenza, f.sdal, f.sal) &&
        contiene(d.titolo, f.titolo) && contiene(d.campione, f.campione) && contiene(d.verbale, f.verbale) &&
        contiene(d.luogo, f.luogo) && contiene(d.punto, f.punto) && contiene(d.tag, f.tag));

    const daLeggere = righe.filter(d => !d.letto).length;
    document.getElementById('documenti-stato').textContent = righe.length
        ? `${righe.length} documenti` + (daLeggere ? ` · ${daLeggere} da leggere` : '') +
          (righe.length > MASSIMO_RIGHE_DOCUMENTI ? ` · mostrati i ${MASSIMO_RIGHE_DOCUMENTI} più recenti: restringi i filtri` : '')
        : (documenti.length ? 'Nessun documento con questi filtri.' : 'Nessun documento pubblicato.');

    const operatore = !!sessione?.operatore;
    document.querySelector('#tabella-documenti tbody').innerHTML = righe.slice(0, MASSIMO_RIGHE_DOCUMENTI).map(d => `
        <tr class="${d.letto ? '' : 'da-leggere'}">
            <td class="azioni-doc">
                <button class="pulsante-tenue" data-doc="${d.id}" data-azione="scarica" title="Scarica il file">Scarica${d.estensione ? ` <span class="piccolo-nota">.${testo(d.estensione)}</span>` : ''}</button>
                ${d.letto && !operatore ? `<button class="pulsante-tenue" data-doc="${d.id}" data-azione="non-letto" title="Segna di nuovo come da leggere">Non letto</button>` : ''}
            </td>
            <td>${testo(d.insediamento ?? '')}</td>
            <td class="numerico">${dataIt(d.dataUpload)}</td>
            <td>${testo(d.tipo ?? '')}${d.byCliente ? ' <span class="piccolo-nota">(caricato da voi)</span>' : ''}</td>
            <td class="titolo-doc">${testo(d.titolo ?? '')}${d.isPositivo ? ' <span class="stato stato-rosso">Non conforme</span>' : ''}</td>
            <td>${testo(d.campione ?? '')}</td>
            <td class="numerico">${dataIt(d.dataPrelievo)}</td>
            <td>${testo(d.verbale ?? '')}</td>
            <td>${testo(d.luogo ?? '')}</td>
            <td>${testo(d.punto ?? '')}</td>
            <td class="numerico">${d.certificato ? '' : dataIt(d.scadenza)}</td>
        </tr>`).join('');
}

async function scaricaDocumento(pulsante) {
    const stato = document.getElementById('documenti-stato');
    pulsante.disabled = true;
    try {
        const token = sessionStorage.getItem(CHIAVE_TOKEN);
        const idCliente = clienteOfferta();
        const risposta = await fetch(`/api/documenti/${pulsante.dataset.doc}/file` + (idCliente ? `?idCliente=${idCliente}` : ''), {
            headers: token ? { [INTESTAZIONE]: token } : {}
        });
        if (risposta.status === 401 && token) { esci(false); throw new Error('Sessione scaduta.'); }
        if (!risposta.ok) {
            let msg = `Errore ${risposta.status}`;
            try { msg = (await risposta.json()).messaggio || msg; } catch { /* corpo non JSON */ }
            throw new Error(msg);
        }
        const blob = await risposta.blob();
        const cd = risposta.headers.get('content-disposition') || '';
        const nome = decodeURIComponent((cd.match(/filename\*=UTF-8''([^;]+)/i) || [])[1] || '') ||
            (cd.match(/filename="?([^";]+)"?/) || [])[1] || `documento_${pulsante.dataset.doc}`;
        const indirizzo = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = indirizzo;
        a.download = nome;
        a.click();
        setTimeout(() => URL.revokeObjectURL(indirizzo), 10000);
        // Il cliente: il documento diventa «letto» anche a video.
        if (!sessione?.operatore) {
            const d = documenti.find(x => String(x.id) === pulsante.dataset.doc);
            if (d) { d.letto = true; filtraDocumenti(); }
        }
    } catch (e) {
        stato.textContent = e.message;
    } finally {
        pulsante.disabled = false;
    }
}

async function segnaNonLetto(pulsante) {
    pulsante.disabled = true;
    try {
        await invia(`/api/documenti/${pulsante.dataset.doc}/non-letto`, {});
        const d = documenti.find(x => String(x.id) === pulsante.dataset.doc);
        if (d) d.letto = false;
        filtraDocumenti();
    } catch (e) {
        document.getElementById('documenti-stato').textContent = e.message;
        pulsante.disabled = false;
    }
}

function azzeraFiltriDocumenti() {
    document.querySelectorAll('#filtri-documenti input').forEach(c => c.value = '');
    document.querySelectorAll('#filtri-documenti select').forEach(s => s.value = '');
    document.getElementById('d-area').value = 'Laboratorio';
    aggiornaTendineDocumenti();
    filtraDocumenti();
}

function clienteOfferta() {
    const v = document.getElementById('scelta-cliente')?.value;
    return sessione?.operatore ? (v || null) : null;
}

async function caricaOfferta() {
    const stato = document.getElementById('offerta-stato');
    const corpo = document.getElementById('offerta-contenuto');
    const pdf = document.getElementById('btn-offerta-pdf');
    pdf.disabled = true;
    corpo.innerHTML = '';
    if (sessione?.operatore && !clienteOfferta()) {
        stato.textContent = 'Accesso operatore: scegli un cliente in alto per vedere la sua offerta.';
        return;
    }
    stato.textContent = 'Caricamento dell\'offerta…';
    try {
        const id = clienteOfferta();
        const o = await api('/api/offerte' + (id ? `?idCliente=${id}` : ''));
        stato.textContent = `Offerta di ${o.cliente ?? ''} — situazione al ${o.generataIl}`;
        const t = o.testi;
        let html = `<p class="oggetto">${testo(t.oggetto)}</p>` + t.presentazione.map(p => `<p>${testo(p)}</p>`).join('');

        html += `<h2>${testo(t.titoloAllegato)}</h2>`;
        html += o.righe.length === 0 ? '<p>Nessun incarico di analisi attivo.</p>' : `
            <div class="tabella-scorrevole"><table class="tabella">
                <thead><tr><th>Cod.</th><th>Incarico</th><th>Costo</th><th>Data incarico</th><th>Ult. modifica</th></tr></thead>
                <tbody>${o.righe.map(r => `<tr>
                    <td>${r.idControllo}</td>
                    <td>${testo(r.incarico)}</td>
                    <td class="importo">${euro(r.prezzo)}</td>
                    <td>${testo(r.dataIncarico ?? '—')}</td>
                    <td>${testo(r.ultimaModifica ?? '—')}${r.etichettaModifica ? `<span class="etichetta-modifica">${testo(r.etichettaModifica)}</span>` : ''}</td>
                </tr>`).join('')}</tbody>
            </table></div>
            <p class="piccolo">Prezzi IVA esclusa.</p>`;

        html += `<h2>${testo(t.titoloDettaglio)}</h2>`;
        for (const c of o.dettagli.controlli) {
            // 11/12/2026 (Mirko): titolo per il cliente; il codice su una riga piccola a parte.
            html += `<h3 style="margin-bottom:0">${testo(c.titolo)}</h3><p class="piccolo" style="margin-top:.1rem">Cod. ${testo(c.idControllo)}</p>`;
            html += c.metodi.length === 0 ? '<p>Nessuna prova associata.</p>' : `
                <div class="tabella-scorrevole"><table class="tabella">
                    <thead><tr><th>Denominazione</th><th>Metodo</th><th>Accr.</th></tr></thead>
                    <tbody>${c.metodi.map(m => `<tr><td>${testo(m.denominazione)}</td><td>${testo(m.metodo)}</td><td>${testo(m.accr)}</td></tr>`).join('')}</tbody>
                </table></div>`;
        }
        html += o.dettagli.frasi.map(f => `<p class="piccolo">${testo(f)}</p>`).join('');
        if (o.dettagli.frasi.length) html += `<div class="nota-subappalto">${testo(t.notaSubappalto)}</div>`;

        // L'indirizzo delle Condizioni generali diventa un collegamento al sito (nuova scheda).
        const link = (p) => testo(p).replace(testo(t.indirizzoCondizioni),
            `<a href="${testo(t.indirizzoCondizioni)}" target="_blank" rel="noopener">${testo(t.indirizzoCondizioni)}</a>`);
        for (const c of t.condizioni)
            html += `<h3>${testo(c.titolo)}</h3>` + c.paragrafi.map(p => `<p>${link(p)}</p>`).join('');

        corpo.innerHTML = html;
        pdf.disabled = false;
    } catch (e) {
        stato.textContent = e.message;
    }
}

async function scaricaOffertaPdf() {
    const pulsante = document.getElementById('btn-offerta-pdf');
    pulsante.disabled = true;
    try {
        const token = sessionStorage.getItem(CHIAVE_TOKEN);
        const id = clienteOfferta();
        const risposta = await fetch('/api/offerte/pdf' + (id ? `?idCliente=${id}` : ''), {
            headers: token ? { [INTESTAZIONE]: token } : {}
        });
        if (risposta.status === 401 && token) { esci(false); throw new Error('Sessione scaduta.'); }
        // 27/12/2026: il messaggio del server (es. limite di velocità, registro degli scarichi non disponibile).
        if (!risposta.ok) { let msg = `Errore ${risposta.status}`; try { msg = (await risposta.json()).messaggio || msg; } catch { } throw new Error(msg); }
        const blob = await risposta.blob();
        const cd = risposta.headers.get('content-disposition') || '';
        const nome = (cd.match(/filename="?([^";]+)"?/) || [])[1] || 'Offerta_laboratorio.pdf';
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = nome;
        a.click();
        URL.revokeObjectURL(a.href);
    } catch (e) {
        document.getElementById('offerta-stato').textContent = e.message;
    } finally {
        pulsante.disabled = false;
    }
}

// ── Verifica del browser nuovo (18/11/2026) ────────────────

const CHIAVE_BROWSER = 'labai-portale-browser-';
let verificaInCorso = null;

function leggiBrowser(codice) {
    try { return localStorage.getItem(CHIAVE_BROWSER + codice.trim().toUpperCase()) || null; } catch { return null; }
}

function salvaBrowser(codice, token) {
    try { if (token) localStorage.setItem(CHIAVE_BROWSER + codice.trim().toUpperCase(), token); } catch { /* facoltativo */ }
}

function apriVerifica(codice, esito) {
    verificaInCorso = { codice, token: esito.tokenVerifica };
    document.getElementById('ver-avviso').textContent = esito.messaggio;
    document.getElementById('ver-codice').value = '';
    document.getElementById('btn-ver-conferma').disabled = false;
    messaggio('ver-messaggio', '');
    document.getElementById('dlg-verifica').showModal();
    document.getElementById('ver-codice').focus();
}

async function confermaVerifica() {
    if (!verificaInCorso) return;
    const pulsante = document.getElementById('btn-ver-conferma');
    pulsante.disabled = true;
    try {
        const esito = await invia('/api/accesso/verifica', {
            tokenVerifica: verificaInCorso.token,
            codice: document.getElementById('ver-codice').value.trim(),
            ricordaBrowser: document.getElementById('ver-ricorda').checked
        });
        salvaBrowser(verificaInCorso.codice, esito.tokenDispositivo);
        if (document.getElementById('ricorda').checked) localStorage.setItem(CHIAVE_CODICE, verificaInCorso.codice);
        sessionStorage.setItem(CHIAVE_TOKEN, esito.token);
        verificaInCorso = null;
        document.getElementById('dlg-verifica').close();
        sessione = esito;
        await mostraApplicazione();
        return;
    } catch (e) { messaggio('ver-messaggio', e.message); }
    pulsante.disabled = false;
}

// ── Password (17/11/2026) ──────────────────────────────────

function messaggio(id, testoMsg, ok) {
    const el = document.getElementById(id);
    el.textContent = testoMsg || '';
    el.className = 'messaggio-finestra ' + (ok ? 'ok-msg' : 'errore-msg');
}

function apriRecupero() {
    document.getElementById('rec-codice').value = document.getElementById('codice').value.trim();
    document.getElementById('recupero-passo1').classList.remove('nascosto');
    document.getElementById('recupero-passo2').classList.add('nascosto');
    ['rec-token', 'rec-nuova', 'rec-ripetuta'].forEach(id => document.getElementById(id).value = '');
    messaggio('rec-messaggio', '');
    document.getElementById('btn-rec-conferma').disabled = false;
    document.getElementById('dlg-recupero').showModal();
}

async function inviaCodiceRecupero() {
    const pulsante = document.getElementById('btn-rec-invia');
    pulsante.disabled = true;
    try {
        const r = await invia('/api/password/recupero/richiedi', { codiceContabilita: document.getElementById('rec-codice').value.trim() });
        document.getElementById('rec-avviso').textContent = r.messaggio;
        document.getElementById('recupero-passo1').classList.add('nascosto');
        document.getElementById('recupero-passo2').classList.remove('nascosto');
        messaggio('rec-messaggio', '');
        document.getElementById('rec-token').focus();
    } catch (e) { messaggio('rec-messaggio', e.message); }
    finally { pulsante.disabled = false; }
}

async function confermaRecupero() {
    const pulsante = document.getElementById('btn-rec-conferma');
    pulsante.disabled = true;
    try {
        const r = await invia('/api/password/recupero/conferma', {
            codiceContabilita: document.getElementById('rec-codice').value.trim(),
            tokenRecupero: document.getElementById('rec-token').value.trim(),
            passwordNuova: document.getElementById('rec-nuova').value,
            passwordRipetuta: document.getElementById('rec-ripetuta').value
        });
        ['rec-token', 'rec-nuova', 'rec-ripetuta'].forEach(id => document.getElementById(id).value = '');
        document.getElementById('codice').value = document.getElementById('rec-codice').value.trim();
        messaggio('rec-messaggio', r.messaggio, true);
        document.getElementById('btn-rec-conferma').disabled = true;
        setTimeout(() => { document.getElementById('dlg-recupero').close(); document.getElementById('credenziale').focus(); }, 2500);
        return;
    } catch (e) { messaggio('rec-messaggio', e.message); }
    pulsante.disabled = false;
}

function apriCambioPassword() {
    ['pw-attuale', 'pw-nuova', 'pw-ripetuta'].forEach(id => document.getElementById(id).value = '');
    messaggio('pw-messaggio', '');
    document.getElementById('btn-pw-salva').disabled = false;
    document.getElementById('dlg-password').showModal();
}

async function salvaPassword() {
    const pulsante = document.getElementById('btn-pw-salva');
    pulsante.disabled = true;
    try {
        const r = await invia('/api/password/cambia', {
            passwordAttuale: document.getElementById('pw-attuale').value,
            passwordNuova: document.getElementById('pw-nuova').value,
            passwordRipetuta: document.getElementById('pw-ripetuta').value
        });
        ['pw-attuale', 'pw-nuova', 'pw-ripetuta'].forEach(id => document.getElementById(id).value = '');
        messaggio('pw-messaggio', r.messaggio, true);
        return;
    } catch (e) { messaggio('pw-messaggio', e.message); }
    pulsante.disabled = false;
}

// Operatore: stato delle credenziali del cliente scelto e ripristino della partita IVA.
async function statoPasswordCliente() {
    const stato = document.getElementById('stato-password');
    const btn = document.getElementById('btn-ripristina');
    const id = document.getElementById('scelta-cliente')?.value;
    stato.classList.add('nascosto'); btn.classList.add('nascosto');
    if (!sessione?.operatore || !id) return;
    try {
        const r = await api(`/api/password/stato?idCliente=${id}`);
        stato.textContent = r.personale ? `Il cliente usa una password personale (dal ${r.dal}).` : 'Il cliente entra con la partita IVA.';
        stato.classList.remove('nascosto');
        btn.classList.toggle('nascosto', !r.personale);
    } catch { /* informazione facoltativa */ }
}

async function ripristinaCredenziali() {
    const id = document.getElementById('scelta-cliente')?.value;
    if (!id) return;
    const nome = document.getElementById('scelta-cliente').selectedOptions[0]?.textContent ?? '';
    if (!window.confirm(`Ripristinare le credenziali originali di ${nome}? Il cliente tornerà a entrare con la partita IVA e la sua password personale non varrà più.`)) return;
    try {
        const r = await invia('/api/password/ripristina', { idCliente: Number(id) });
        document.getElementById('stato-password').textContent = r.messaggio;
        document.getElementById('btn-ripristina').classList.add('nascosto');
    } catch (e) { document.getElementById('stato-password').textContent = e.message; }
}

document.addEventListener('DOMContentLoaded', async () => {
    const codiceSalvato = localStorage.getItem(CHIAVE_CODICE);
    if (codiceSalvato) {
        document.getElementById('codice').value = codiceSalvato;
        document.getElementById('ricorda').checked = true;
        document.getElementById('credenziale').focus();
    }

    // 19/11/2026: rientro dal login Microsoft 365 degli operatori. Il token arriva nel frammento dell'indirizzo
    // (#operatore=…, mai inviato al server): si salva e si toglie subito dall'indirizzo e dalla cronologia.
    const frammento = new URLSearchParams(location.hash.slice(1));
    if (frammento.has('operatore') || frammento.has('operatore-errore')) {
        history.replaceState(null, '', location.pathname + location.search);
        if (frammento.get('operatore')) sessionStorage.setItem(CHIAVE_TOKEN, frammento.get('operatore'));
        const errori = {
            'non-abilitato': 'Il tuo account Microsoft 365 non è abilitato: devi essere un utente attivo di LaboratorioAI.',
            'accesso': 'Accesso Microsoft 365 non riuscito. Riprova.',
            'configurazione': 'Accesso Microsoft 365 non ancora configurato sul portale.'
        };
        const codiceErrore = frammento.get('operatore-errore');
        if (codiceErrore) {
            const box = document.getElementById('errore-accesso');
            box.textContent = errori[codiceErrore] || 'Accesso Microsoft 365 non riuscito.';
            box.classList.remove('nascosto');
        }
    }

    // Ripristino della sessione dopo un ricaricamento della pagina
    if (sessionStorage.getItem(CHIAVE_TOKEN)) {
        try {
            sessione = await api('/api/accesso/stato');
            await mostraApplicazione();
        } catch { /* sessione non più valida: resta la schermata di accesso */ }
    }

    document.getElementById('modulo-accesso').addEventListener('submit', entra);
    document.getElementById('btn-esci').addEventListener('click', () => esci(true));
    document.getElementById('btn-cerca').addEventListener('click', cerca);
    document.getElementById('btn-esporta').addEventListener('click', esporta);

    document.getElementById('scelta-cliente')?.addEventListener('change', async () => {
        await caricaFiltri();
        await cerca();
        if (!document.getElementById('sezione-offerte').classList.contains('nascosto')) caricaOfferta();
        if (!document.getElementById('sezione-ordini').classList.contains('nascosto')) apriOrdini();
        if (!document.getElementById('sezione-documenti').classList.contains('nascosto')) caricaDocumenti();
        statoPasswordCliente();
    });

    // 09/12/2026: il pulsante c'è solo se il recupero via email è acceso (Portale:RecuperoPasswordEmail).
    document.getElementById('btn-dimenticata')?.addEventListener('click', apriRecupero);
    document.getElementById('btn-ver-conferma').addEventListener('click', confermaVerifica);
    document.getElementById('ver-codice').addEventListener('keydown', (e) => { if (e.key === 'Enter') { e.preventDefault(); confermaVerifica(); } });
    document.getElementById('btn-rec-invia').addEventListener('click', inviaCodiceRecupero);
    document.getElementById('btn-rec-conferma').addEventListener('click', confermaRecupero);
    document.getElementById('btn-password').addEventListener('click', apriCambioPassword);
    document.getElementById('btn-pw-salva').addEventListener('click', salvaPassword);
    document.getElementById('btn-ripristina').addEventListener('click', ripristinaCredenziali);
    document.querySelectorAll('dialog [data-chiudi]').forEach(b => b.addEventListener('click', () => b.closest('dialog').close()));

    document.querySelectorAll('.scheda').forEach(b => b.addEventListener('click', () => mostraScheda(b.dataset.scheda)));
    document.getElementById('btn-offerta-pdf').addEventListener('click', scaricaOffertaPdf);
    document.getElementById('btn-ordini-cerca').addEventListener('click', cercaOrdini);
    document.getElementById('o-lotto').addEventListener('keydown', (e) => { if (e.key === 'Enter') { e.preventDefault(); cercaOrdini(); } });
    document.querySelector('#tabella-ordini tbody').addEventListener('click', (e) => {
        const b = e.target.closest('button[data-lotto]');
        if (b) scaricaOrdine(b);
    });

    // 19/11/2026: Documenti
    document.getElementById('d-area').addEventListener('change', () => { aggiornaTendineDocumenti(); filtraDocumenti(); });
    document.querySelectorAll('#filtri-documenti select, #filtri-documenti input[type=date]').forEach(c =>
        c.addEventListener('change', filtraDocumenti));
    document.querySelectorAll('#filtri-documenti input[type=text]').forEach(c => c.addEventListener('input', filtraDocumenti));
    document.getElementById('btn-doc-azzera').addEventListener('click', azzeraFiltriDocumenti);
    document.querySelector('#tabella-documenti tbody').addEventListener('click', (e) => {
        const b = e.target.closest('button[data-doc]');
        if (!b) return;
        if (b.dataset.azione === 'non-letto') segnaNonLetto(b); else scaricaDocumento(b);
    });

    document.getElementById('chiudi-prove').addEventListener('click', () =>
        document.getElementById('pannello-prove').classList.add('nascosto'));

    document.getElementById('btn-azzera').addEventListener('click', async () => {
        document.querySelectorAll('.griglia-filtri input').forEach(c => c.value = '');
        document.querySelectorAll('.griglia-filtri select').forEach(s => s.value = '');
        impostaPeriodoPredefinito();
        await cerca();
    });

    document.querySelectorAll('.griglia-filtri input').forEach(campo =>
        campo.addEventListener('keydown', e => { if (e.key === 'Enter') cerca(); }));
});
