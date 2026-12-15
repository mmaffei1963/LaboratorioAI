using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Offerte;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Core.TitoliCliente;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.IA;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Titoli dei controlli per il cliente (10/12/2026, docs/definizioni/analisi-titoli-cliente-controlli.md).
/// Legge ArcLab (solo SELECT, dati tenuti in memoria 10 minuti), applica le regole di <see cref="RegoleTitoliCliente"/>, gestisce
/// glossario e conferme nel database di LabAI e prepara/legge gli invii «a lotti» all'AI. Ordine di lavoro (decisione di Mirko):
/// prima il glossario, poi i titoli; i titoli si generano solo con voci di glossario confermate.
/// </summary>
public sealed class ServizioTitoliCliente
{
    private static readonly TimeSpan DurataArcLab = TimeSpan.FromMinutes(10);
    private const string ChiaveArcLab = "titoli-cliente|arclab";
    // 14/12/2026: 45 e 20 erano troppo pochi (invii 1 e 2 di produzione: risposte dei parametri tagliate a metà, circa 65-85
    // token per voce con il riquadro ```json e gli spazi). Il limite è solo un tetto: si paga quello che l'AI scrive davvero.
    private const int TokenUscitaPerParametro = 100, TokenUscitaPerMatrice = 40, TokenUscitaTitolo = 80;

    private readonly ContestoLaboratorioAI _ctx;
    private readonly IRepositoryTitoliControlli _arclab;
    private readonly IFonteLaboratoriPerCliente _laboratori;
    private readonly IClientLottiAnthropic _lotti;
    private readonly OpzioniAnthropic _ai;
    private readonly IMemoryCache _cache;
    private readonly IServizioAudit _audit;
    private readonly IContestoUtente _utente;

    public ServizioTitoliCliente(ContestoLaboratorioAI ctx, IRepositoryTitoliControlli arclab, IFonteLaboratoriPerCliente laboratori,
        IClientLottiAnthropic lotti, IOptions<OpzioniAnthropic> ai, IMemoryCache cache, IServizioAudit audit, IContestoUtente utente)
    {
        _ctx = ctx; _arclab = arclab; _laboratori = laboratori; _lotti = lotti; _ai = ai.Value; _cache = cache; _audit = audit; _utente = utente;
    }

    // ── Dati ArcLab in memoria ────────────────────────────────────────

    public sealed record ParametroArcLab(int IdParametro, string Nome, string? Tipo, IReadOnlyList<string> Acronimi, IReadOnlyList<string> Denominazioni, int Controlli);

    public sealed class QuadroArcLab
    {
        public required IReadOnlyList<ControlloArcLabTitolo> Controlli { get; init; }
        public required IReadOnlyDictionary<int, IReadOnlyList<RigaParametroControllo>> Righe { get; init; }
        public required IReadOnlyDictionary<int, MatricePrevalenteControllo> Matrici { get; init; }
        public required IReadOnlyDictionary<int, int> Campioni2Anni { get; init; }
        public required IReadOnlySet<string> Acronimi { get; init; }
        public required IReadOnlyDictionary<int, ParametroArcLab> Parametri { get; init; }
        public DateTime Letto { get; init; } = DateTime.Now;

        public int Uso(int idControllo) => Campioni2Anni.TryGetValue(idControllo, out var n) ? n : 0;

        /// <summary>I controlli attivi più usati (campioni negli ultimi 2 anni); 0 = tutti.</summary>
        public IReadOnlyList<ControlloArcLabTitolo> PiuUsati(int quanti) =>
            (quanti <= 0 ? Controlli : Controlli.Where(c => Uso(c.IdControllo) > 0).OrderByDescending(c => Uso(c.IdControllo)).ThenBy(c => c.IdControllo).Take(quanti)).ToList();
    }

    public async Task<QuadroArcLab> QuadroAsync(bool rileggi = false, CancellationToken ct = default)
    {
        if (!rileggi && _cache.TryGetValue(ChiaveArcLab, out QuadroArcLab? q) && q is not null) return q;
        var controlli = await _arclab.ControlliAttiviAsync(ct);
        var righe = await _arclab.RigheAsync(null, ct);
        var matrici = await _arclab.MatriciPrevalentiAsync(ct);
        var campioni = await _arclab.CampioniDalAsync(DateTime.Today.AddYears(-2), ct);
        var acronimi = await _arclab.AcronimiAsync(ct);

        var perControllo = righe.GroupBy(r => r.IdControllo).ToDictionary(g => g.Key, g => (IReadOnlyList<RigaParametroControllo>)g.ToList());
        var parametri = righe.GroupBy(r => r.IdParametro).ToDictionary(g => g.Key, g => new ParametroArcLab(g.Key, g.First().NomeParametro, g.First().TipoParametro,
            g.Select(r => r.Acronimo).Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a!).Distinct().ToList(),
            g.Select(r => r.DenominazioneRiga).Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a!).Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToList(),
            g.Select(r => r.IdControllo).Distinct().Count()));
        q = new QuadroArcLab
        {
            Controlli = controlli,
            Righe = perControllo,
            Matrici = matrici.ToDictionary(m => m.IdControllo),
            Campioni2Anni = campioni,
            Acronimi = acronimi.ToHashSet(StringComparer.Ordinal),
            Parametri = parametri,
        };
        _cache.Set(ChiaveArcLab, q, DurataArcLab);
        return q;
    }

    public static DatiControlloTitolo Dati(QuadroArcLab q, ControlloArcLabTitolo c)
    {
        var righe = q.Righe.TryGetValue(c.IdControllo, out var r) ? r : [];
        var parametri = righe.Select((x, i) => (x, i)).GroupBy(x => x.x.IdParametro).Select(g => new ParametroControllo(g.Key, g.First().x.NomeParametro,
                g.First().x.TipoParametro, g.Count(),
                g.Any(x => RegoleTitoliCliente.SembraUnitaCampionaria(x.x.DenominazioneRiga) || RegoleTitoliCliente.SembraUnitaCampionaria(x.x.NomeParametro)),
                g.Min(x => x.i)))
            .ToList();
        q.Matrici.TryGetValue(c.IdControllo, out var m);
        return new DatiControlloTitolo(c.IdControllo, c.Titolo, parametri, m?.IdMatrice, m?.Matrice,
            m is null || m.Totale == 0 ? 0 : (double)m.Campioni / m.Totale, m?.Totale ?? 0);
    }

    // ── Glossario confermato e preparazione ───────────────────────────

    public sealed class Contesto
    {
        public required QuadroArcLab Quadro { get; init; }
        public required IReadOnlyDictionary<int, VoceGlossarioParametro> Glossario { get; init; }
        public required IReadOnlyList<VoceGlossarioMatrice> Matrici { get; init; }
        public required ILookup<int, int?> Limiti { get; init; }
        public required LaboratoriEsterniPerCliente Laboratori { get; init; }

        public bool HaLimite(int idParametro, int? idMatrice) =>
            Limiti.Contains(idParametro) && Limiti[idParametro].Any(m => m is null || m == idMatrice);

        public PreparazioneTitolo Prepara(ControlloArcLabTitolo c) => RegoleTitoliCliente.Prepara(Dati(Quadro, c), Glossario, Matrici, HaLimite);

        public IReadOnlyList<EsitoVerifica> Verifica(string titolo, PreparazioneTitolo p, bool manuale) =>
            RegoleTitoliCliente.Verifica(titolo, p, Laboratori, Quadro.Acronimi, manuale);
    }

    public async Task<Contesto> ContestoAsync(bool rileggiArcLab = false, CancellationToken ct = default)
    {
        var quadro = await QuadroAsync(rileggiArcLab, ct);
        var glossario = await _ctx.GlossarioParametri.AsNoTracking().Where(g => g.Attivo && g.Confermato)
            .ToDictionaryAsync(g => g.IdParametroArcLab, g => new VoceGlossarioParametro(g.IdParametroArcLab, g.NomeCliente, g.Categoria, g.Priorita), ct);
        var matrici = (await _ctx.GlossarioMatrici.AsNoTracking().Where(g => g.Attivo && g.Confermato).ToListAsync(ct))
            .Select(g => new VoceGlossarioMatrice(g.IdMatriceArcLab, g.NomeCliente, RegoleTitoliCliente.ParoleDa(g.ParoleNelTitolo))).ToList();
        var limiti = (await _ctx.AbbinamentiLimiti.AsNoTracking().Where(a => a.Attivo).Select(a => new { a.IdParametroArcLab, a.IdMatriceArcLab }).ToListAsync(ct))
            .ToLookup(a => a.IdParametroArcLab, a => a.IdMatriceArcLab);
        return new Contesto
        {
            Quadro = quadro, Glossario = glossario, Matrici = matrici, Limiti = limiti, Laboratori = await _laboratori.CaricaAsync(ct)
        };
    }

    // ── Elenco dei titoli per la pagina ───────────────────────────────

    public sealed record RigaTitolo(
        int IdControllo, string TitoloArcLab, int Campioni2Anni, string? MatriceArcLab, string? Matrice,
        string Stato, IReadOnlyList<string> Motivi, string? TitoloProposto, string? Stile, string? Origine,
        IReadOnlyList<EsitoVerifica> Esiti, bool Confermabile, string? TitoloConfermato, string? ConfermatoDa, DateTime? DataConferma,
        IReadOnlyList<string> MancaGlossario, string TitoloAlCliente, ParametriDaRivedere Parametri,
        bool MatriceCambiata = false, string? TitoloPrecedente = null);

    public const string StatoDaConfermare = "daconfermare", StatoConfermato = "confermato", StatoMancaGlossario = "mancaglossario";

    /// <summary>
    /// Una riga per controllo ArcLab attivo. Prima di elencare, i titoli confermati il cui titolo ArcLab è cambiato tornano
    /// «Da confermare» con il vecchio titolo come proposta (§5.1).
    /// </summary>
    public async Task<IReadOnlyList<RigaTitolo>> ElencoAsync(bool rileggiArcLab = false, CancellationToken ct = default)
    {
        var c = await ContestoAsync(rileggiArcLab, ct);
        var titoli = await _ctx.TitoliPerCliente.Where(t => t.Attivo).ToDictionaryAsync(t => t.IdControlloArcLab, ct);
        await RiapriCambiatiAsync(c.Quadro, titoli.Values, ct);

        var righe = new List<RigaTitolo>(c.Quadro.Controlli.Count);
        foreach (var ctrl in c.Quadro.Controlli)
        {
            var p = c.Prepara(ctrl);
            titoli.TryGetValue(ctrl.IdControllo, out var t);
            var motivi = new List<string>();
            if (c.Laboratori.Contiene(ctrl.Titolo)) motivi.Add("nome laboratorio");
            if (LaboratoriEsterniPerCliente.ContieneAccreditamento(ctrl.Titolo) || ctrl.Titolo.Contains("accredit", StringComparison.OrdinalIgnoreCase)) motivi.Add("accredit");
            if (t is null) motivi.Add("nuovo");
            else if (t.TitoloConfermatoPrecedente is not null && !t.Confermato) motivi.Add("riproposto");
            else if (!t.Confermato && t.TitoloArcLabAllaConferma is not null) motivi.Add("titolo ArcLab cambiato");
            if (t?.Origine == OriginiTitolo.PropostaControlli && !t.Confermato) motivi.Add("da Proposta controlli");

            var manca = new List<string>();
            foreach (var s in p.ParametriSenzaGlossario) manca.Add($"parametro {s.IdParametro} «{s.NomeArcLab}»");
            if (p.MatriceSenzaGlossario is { } ms) manca.Add($"matrice {ms.Id} «{ms.Nome}»");
            if (p.MatriceNonTrovata) manca.Add("matrice non riconosciuta: aggiungi una famiglia con le parole giuste");
            if (p.Parametri.Count == 0 && p.ParametriSenzaGlossario.Count == 0) manca.Add("nessun parametro da citare (tutti «non va nel titolo»)");

            var stato = t?.Confermato == true ? StatoConfermato : manca.Count > 0 && t is null ? StatoMancaGlossario : StatoDaConfermare;
            var esiti = t is null ? [] : c.Verifica(t.TitoloCliente, p, t.Origine == OriginiTitolo.Manuale);
            var confermabile = t is not null && !t.Confermato && esiti.All(e => e.Gravita != GravitaVerifica.Errore);
            c.Quadro.Matrici.TryGetValue(ctrl.IdControllo, out var mp);
            righe.Add(new RigaTitolo(ctrl.IdControllo, ctrl.Titolo, c.Quadro.Uso(ctrl.IdControllo), mp?.Matrice, p.Matrice, stato, motivi,
                t?.Confermato == false ? t.TitoloCliente : null, t?.Stile, t?.Origine, esiti, confermabile,
                t?.Confermato == true ? t.TitoloCliente : null, t?.NomeUtenteConferma, t?.DataConferma, manca,
                TitoloAlCliente(t, ctrl.Titolo, c.Laboratori),
                RegoleTitoliCliente.PerRevisione(p, Dati(c.Quadro, ctrl).Parametri.Count, t?.TitoloCliente),
                t?.Confermato == true && RegoleTitoliCliente.MatriceCambiata(t.TitoloCliente, p, t.Origine == OriginiTitolo.Manuale),
                t?.Confermato == false ? t.TitoloConfermatoPrecedente : null));
        }
        return righe;
    }

    /// <summary>
    /// Titolo che va oggi al cliente: confermato (ripulito), oppure quello confermato prima di «Riproponi» (15/12/2026),
    /// oppure il ripiego, titolo ArcLab ripulito (§0, priorità).
    /// </summary>
    public static string TitoloAlCliente(TitoloPerCliente? t, string titoloArcLab, LaboratoriEsterniPerCliente lab) =>
        t?.TitoloCheVaAlCliente() is { } valido ? lab.Pulisci(valido) ?? valido : Ripiego(titoloArcLab, lab);

    /// <summary>Ripiego: titolo ArcLab senza nomi di laboratori né «accredit…», e senza parentesi rimaste con «nostro» o «tutto».</summary>
    public static string Ripiego(string titoloArcLab, LaboratoriEsterniPerCliente lab)
    {
        var t = lab.Pulisci(titoloArcLab, subappalto: true) ?? titoloArcLab;
        t = System.Text.RegularExpressions.Regex.Replace(t, @"\(\s*(?:nostro|nostra|tutto|tutti)\s*\)", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return string.Join(' ', t.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim();
    }

    private async Task RiapriCambiatiAsync(QuadroArcLab q, IEnumerable<TitoloPerCliente> titoli, CancellationToken ct)
    {
        var attuali = q.Controlli.ToDictionary(c => c.IdControllo, c => c.Titolo);
        var cambiati = titoli.Where(t => t.Confermato && t.TitoloArcLabAllaConferma is not null
            && attuali.TryGetValue(t.IdControlloArcLab, out var a) && !string.Equals(a.Trim(), t.TitoloArcLabAllaConferma.Trim(), StringComparison.Ordinal)).ToList();
        foreach (var t in cambiati)
        {
            t.Confermato = false;
            t.AvvisiControlli = $"Avviso: titolo ArcLab cambiato dopo la conferma (prima: «{Taglia(t.TitoloArcLabAllaConferma, 300)}»).";
            t.DataUltimaModifica = DateTime.UtcNow;
        }
        if (cambiati.Count == 0) return;
        await _ctx.SaveChangesAsync(ct);
        foreach (var t in cambiati)
            await _audit.RegistraAsync(AreaFunzionale.Controlli, "controlli.titolo.riaperto", EsitoOperazione.Successo, "TitoloPerCliente",
                t.IdControlloArcLab.ToString(), new { t.TitoloCliente, Prima = t.TitoloArcLabAllaConferma, Ora = attuali[t.IdControlloArcLab] }, ct);
    }

    /// <summary>Controlli attivi senza titolo confermato valido (numero sulla voce di menu della home).</summary>
    public async Task<int> ContaDaConfermareAsync(CancellationToken ct)
    {
        var controlli = await _arclab.ControlliAttiviAsync(ct);
        var confermati = (await _ctx.TitoliPerCliente.AsNoTracking().Where(t => t.Attivo && t.Confermato)
            .Select(t => new { t.IdControlloArcLab, t.TitoloArcLabAllaConferma }).ToListAsync(ct)).ToDictionary(t => t.IdControlloArcLab, t => t.TitoloArcLabAllaConferma);
        return controlli.Count(c => !confermati.TryGetValue(c.IdControllo, out var prima) || (prima is not null && prima.Trim() != c.Titolo.Trim()));
    }

    // ── Conferme dei titoli ───────────────────────────────────────────

    public sealed record EsitoOperazioneTitoli(int Riusciti, IReadOnlyList<string> Errori);

    /// <summary>Conferma i titoli proposti indicati: solo quelli senza errori nei controlli automatici.</summary>
    public async Task<EsitoOperazioneTitoli> ConfermaAsync(IReadOnlyCollection<int> idControlli, CancellationToken ct)
    {
        var c = await ContestoAsync(false, ct);
        var perId = c.Quadro.Controlli.ToDictionary(x => x.IdControllo);
        var lista = idControlli.ToList();
        var titoli = await _ctx.TitoliPerCliente.Where(t => t.Attivo && !t.Confermato && lista.Contains(t.IdControlloArcLab)).ToListAsync(ct);
        var errori = new List<string>();
        var fatti = new List<TitoloPerCliente>();
        foreach (var t in titoli)
        {
            if (!perId.TryGetValue(t.IdControlloArcLab, out var ctrl)) { errori.Add($"{t.IdControlloArcLab}: controllo non attivo in ArcLab."); continue; }
            var esiti = c.Verifica(t.TitoloCliente, c.Prepara(ctrl), t.Origine == OriginiTitolo.Manuale);
            if (esiti.Any(e => e.Gravita == GravitaVerifica.Errore)) { errori.Add($"{t.IdControlloArcLab}: {esiti.First(e => e.Gravita == GravitaVerifica.Errore).Messaggio}"); continue; }
            Conferma(t, ctrl.Titolo, esiti);
            fatti.Add(t);
        }
        await _ctx.SaveChangesAsync(ct);
        foreach (var t in fatti)
            await _audit.RegistraAsync(AreaFunzionale.Controlli, "controlli.titolo.confermato", EsitoOperazione.Successo, "TitoloPerCliente",
                t.IdControlloArcLab.ToString(), new { t.TitoloCliente, t.Stile, t.Origine }, ct);
        return new EsitoOperazioneTitoli(fatti.Count, errori);
    }

    /// <summary>Titolo scritto o corretto a mano e confermato. Errori bloccano; profili ed enti rimessi a mano sono solo un avviso.</summary>
    public async Task<(bool Ok, IReadOnlyList<EsitoVerifica> Esiti)> ModificaEConfermaAsync(int idControllo, string titolo, CancellationToken ct)
    {
        var c = await ContestoAsync(false, ct);
        var ctrl = c.Quadro.Controlli.FirstOrDefault(x => x.IdControllo == idControllo);
        if (ctrl is null) return (false, [new EsitoVerifica(GravitaVerifica.Errore, "Controllo non attivo in ArcLab.")]);
        titolo = string.Join(' ', (titolo ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var p = c.Prepara(ctrl);
        var esiti = c.Verifica(titolo, p, manuale: true);
        if (esiti.Any(e => e.Gravita == GravitaVerifica.Errore)) return (false, esiti);

        var t = await _ctx.TitoliPerCliente.FirstOrDefaultAsync(x => x.IdControlloArcLab == idControllo, ct);
        var prima = t?.TitoloCliente;
        if (t is null) { t = new TitoloPerCliente { IdControlloArcLab = idControllo }; _ctx.TitoliPerCliente.Add(t); }
        t.Attivo = true;
        t.TitoloCliente = titolo;
        t.Stile = "M";
        t.Origine = OriginiTitolo.Manuale;
        Conferma(t, ctrl.Titolo, esiti);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Controlli, "controlli.titolo.modificato", EsitoOperazione.Successo, "TitoloPerCliente",
            idControllo.ToString(), new { Prima = prima, Titolo = titolo }, ct);
        return (true, esiti);
    }

    /// <summary>Controlli automatici su un titolo scritto a mano, mentre lo si scrive (nessun salvataggio).</summary>
    public async Task<IReadOnlyList<EsitoVerifica>> VerificaAsync(int idControllo, string titolo, CancellationToken ct)
    {
        var c = await ContestoAsync(false, ct);
        var ctrl = c.Quadro.Controlli.FirstOrDefault(x => x.IdControllo == idControllo);
        return ctrl is null ? [new EsitoVerifica(GravitaVerifica.Errore, "Controllo non attivo in ArcLab.")]
            : c.Verifica(string.Join(' ', (titolo ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)), c.Prepara(ctrl), manuale: true);
    }

    /// <summary>Riporta all'automatico: la riga si disattiva (nessuna cancellazione) e al cliente torna il ripiego.</summary>
    public async Task<bool> RiportaAutomaticoAsync(int idControllo, CancellationToken ct)
    {
        var t = await _ctx.TitoliPerCliente.FirstOrDefaultAsync(x => x.IdControlloArcLab == idControllo && x.Attivo, ct);
        if (t is null) return false;
        t.Attivo = false;
        t.Confermato = false;
        t.TitoloConfermatoPrecedente = null;
        t.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Controlli, "controlli.titolo.automatico", EsitoOperazione.Successo, "TitoloPerCliente",
            idControllo.ToString(), new { t.TitoloCliente }, ct);
        return true;
    }

    /// <summary>
    /// 15/12/2026: «Riproponi i selezionati». I titoli confermati tornano «Da confermare» e il prossimo «Proponi titoli con
    /// l'AI» li ripropone; finché non si riconfermano, al cliente va il titolo confermato di prima.
    /// </summary>
    public async Task<EsitoOperazioneTitoli> RiproponiAsync(IReadOnlyCollection<int> idControlli, CancellationToken ct)
    {
        var lista = idControlli.ToList();
        var titoli = await _ctx.TitoliPerCliente.Where(t => t.Attivo && t.Confermato && lista.Contains(t.IdControlloArcLab)).ToListAsync(ct);
        foreach (var t in titoli)
        {
            t.TitoloConfermatoPrecedente = t.TitoloCliente;
            t.Confermato = false;
            t.AvvisiControlli = "Riproposto: finché non si riconferma, al cliente va il titolo confermato di prima.";
            t.DataUltimaModifica = DateTime.UtcNow;
        }
        await _ctx.SaveChangesAsync(ct);
        foreach (var t in titoli)
            await _audit.RegistraAsync(AreaFunzionale.Controlli, "controlli.titolo.riproposto", EsitoOperazione.Successo, "TitoloPerCliente",
                t.IdControlloArcLab.ToString(), new { t.TitoloCliente }, ct);
        var nonTrovati = lista.Except(titoli.Select(t => t.IdControlloArcLab)).Select(id => $"{id}: non ha un titolo confermato.").ToList();
        return new EsitoOperazioneTitoli(titoli.Count, nonTrovati);
    }

    private void Conferma(TitoloPerCliente t, string titoloArcLab, IReadOnlyList<EsitoVerifica> esiti)
    {
        t.Confermato = true;
        t.TitoloConfermatoPrecedente = null;
        t.TitoloArcLabAllaConferma = Taglia(titoloArcLab, 1000);
        t.AvvisiControlli = RegoleTitoliCliente.Testo(esiti);
        t.IdUtenteConferma = _utente.IdUtente;
        t.NomeUtenteConferma = Taglia(_utente.NomeCompleto ?? _utente.Email, 100);
        t.DataConferma = DateTime.UtcNow;
        t.DataUltimaModifica = DateTime.UtcNow;
    }

    /// <summary>
    /// Abbinamento di una Proposta controlli ad ArcLab (§5.1): nasce una riga proposta con il nome della proposta ripulito,
    /// se il controllo non ha già un titolo confermato.
    /// </summary>
    public async Task ProponiDaPropostaAsync(int idControllo, int idProposta, string? nomeProposta, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(nomeProposta)) return;
        var lab = await _laboratori.CaricaAsync(ct);
        var nome = Taglia(Ripiego(nomeProposta, lab), 100)!;
        var t = await _ctx.TitoliPerCliente.FirstOrDefaultAsync(x => x.IdControlloArcLab == idControllo, ct);
        if (t is { Attivo: true, Confermato: true }) return;
        if (t is null) { t = new TitoloPerCliente { IdControlloArcLab = idControllo }; _ctx.TitoliPerCliente.Add(t); }
        t.Attivo = true;
        t.Confermato = false;
        t.TitoloCliente = nome;
        t.Stile = "M";
        t.Origine = OriginiTitolo.PropostaControlli;
        t.IdPropostaControllo = idProposta;
        t.DataProposta = DateTime.UtcNow;
        if (t.TitoloConfermatoPrecedente is null) t.TitoloArcLabAllaConferma = null;   // riproposto: serve ai documenti
        t.AvvisiControlli = null;
        t.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
    }

    // ── Glossario ─────────────────────────────────────────────────────

    public sealed record RigaGlossarioParametro(int IdParametro, string NomeArcLab, string? Tipo, IReadOnlyList<string> Acronimi, IReadOnlyList<string> Denominazioni,
        int Controlli, bool NeiPiuUsati, string? NomeCliente, byte? Categoria, short? Priorita, bool Confermato, string? Origine);

    public sealed record RigaGlossarioMatrice(int? IdGlossario, int? IdMatrice, string? NomeArcLab, int Controlli, bool NeiPiuUsati,
        string? NomeCliente, string? Parole, bool Confermato, string? Origine);

    public async Task<IReadOnlyList<RigaGlossarioParametro>> GlossarioParametriAsync(int piuUsati, CancellationToken ct)
    {
        var q = await QuadroAsync(false, ct);
        var nelGiro = ParametriDi(q, q.PiuUsati(piuUsati));
        var voci = await _ctx.GlossarioParametri.AsNoTracking().Where(g => g.Attivo).ToDictionaryAsync(g => g.IdParametroArcLab, ct);
        return q.Parametri.Values.OrderByDescending(p => nelGiro.Contains(p.IdParametro)).ThenByDescending(p => p.Controlli).Select(p =>
        {
            voci.TryGetValue(p.IdParametro, out var v);
            return new RigaGlossarioParametro(p.IdParametro, p.Nome, p.Tipo, p.Acronimi, p.Denominazioni, p.Controlli, nelGiro.Contains(p.IdParametro),
                v?.NomeCliente, v?.Categoria, v?.Priorita, v?.Confermato ?? false, v?.Origine);
        }).ToList();
    }

    public async Task<IReadOnlyList<RigaGlossarioMatrice>> GlossarioMatriciAsync(int piuUsati, CancellationToken ct)
    {
        var q = await QuadroAsync(false, ct);
        var nette = MatriciNette(q, q.Controlli);
        var nelGiro = MatriciNette(q, q.PiuUsati(piuUsati)).Select(m => m.IdMatrice).ToHashSet();
        var voci = await _ctx.GlossarioMatrici.AsNoTracking().Where(g => g.Attivo).ToListAsync(ct);
        var perMatrice = voci.Where(v => v.IdMatriceArcLab is not null).ToDictionary(v => v.IdMatriceArcLab!.Value);
        var righe = nette.GroupBy(m => m.IdMatrice).Select(g =>
        {
            perMatrice.TryGetValue(g.Key, out var v);
            return new RigaGlossarioMatrice(v?.IdGlossarioMatrice, g.Key, g.First().Matrice, g.Count(), nelGiro.Contains(g.Key), v?.NomeCliente, null, v?.Confermato ?? false, v?.Origine);
        }).OrderByDescending(r => r.NeiPiuUsati).ThenByDescending(r => r.Controlli).ToList();
        righe.InsertRange(0, voci.Where(v => v.IdMatriceArcLab is null).OrderBy(v => v.NomeCliente)
            .Select(v => new RigaGlossarioMatrice(v.IdGlossarioMatrice, null, null, 0, true, v.NomeCliente, v.ParoleNelTitolo, v.Confermato, v.Origine)));
        return righe;
    }

    public sealed record VoceParametroDaSalvare(int IdParametro, string? NomeCliente, int Categoria, int Priorita);

    /// <summary>Salva e conferma voci del glossario dei parametri (anche più insieme).</summary>
    public async Task<EsitoOperazioneTitoli> ConfermaParametriAsync(IReadOnlyList<VoceParametroDaSalvare> voci, CancellationToken ct)
    {
        var q = await QuadroAsync(false, ct);
        var ids = voci.Select(v => v.IdParametro).ToList();
        var esistenti = await _ctx.GlossarioParametri.Where(g => ids.Contains(g.IdParametroArcLab)).ToDictionaryAsync(g => g.IdParametroArcLab, ct);
        var errori = new List<string>();
        var fatti = 0;
        foreach (var v in voci)
        {
            var nome = IstruzioniAiTitoli.NomePulito(v.NomeCliente, IstruzioniAiTitoli.LunghezzaNomeParametro);
            if (nome is null) { errori.Add($"{v.IdParametro}: nome vuoto o oltre {IstruzioniAiTitoli.LunghezzaNomeParametro} caratteri."); continue; }
            if (!CategorieParametro.Valida(v.Categoria)) { errori.Add($"{v.IdParametro}: categoria non valida."); continue; }
            if (!esistenti.TryGetValue(v.IdParametro, out var g))
            {
                g = new GlossarioParametro { IdParametroArcLab = v.IdParametro, Origine = OriginiTitolo.Manuale };
                _ctx.GlossarioParametri.Add(g);
            }
            g.NomeArcLab ??= q.Parametri.TryGetValue(v.IdParametro, out var pa) ? Taglia(pa.Nome, 300) : null;
            g.NomeCliente = nome;
            g.Categoria = (byte)v.Categoria;
            g.Priorita = (short)Math.Clamp(v.Priorita, 0, 999);
            g.Confermato = true;
            g.Attivo = true;
            g.IdUtenteModifica = _utente.IdUtente;
            g.DataUltimaModifica = DateTime.UtcNow;
            fatti++;
        }
        await _ctx.SaveChangesAsync(ct);
        if (fatti > 0)
            await _audit.RegistraAsync(AreaFunzionale.Controlli, "glossario.parametri.confermati", EsitoOperazione.Successo, "GlossarioParametro", null,
                new { Voci = voci.Select(v => new { v.IdParametro, v.NomeCliente, v.Categoria, v.Priorita }) }, ct);
        return new EsitoOperazioneTitoli(fatti, errori);
    }

    public sealed record VoceMatriceDaSalvare(int? IdGlossario, int? IdMatrice, string? NomeCliente, string? Parole);

    /// <summary>Salva e conferma voci del glossario delle matrici; senza IdMatrice è una famiglia (servono le parole).</summary>
    public async Task<EsitoOperazioneTitoli> ConfermaMatriciAsync(IReadOnlyList<VoceMatriceDaSalvare> voci, CancellationToken ct)
    {
        var q = await QuadroAsync(false, ct);
        var nomiArcLab = q.Matrici.Values.GroupBy(m => m.IdMatrice).ToDictionary(g => g.Key, g => g.First().Matrice);
        var errori = new List<string>();
        var fatti = 0;
        foreach (var v in voci)
        {
            var nome = IstruzioniAiTitoli.NomePulito(v.NomeCliente, IstruzioniAiTitoli.LunghezzaNomeMatrice);
            var etichetta = v.IdMatrice?.ToString() ?? v.NomeCliente ?? "famiglia";
            if (nome is null) { errori.Add($"{etichetta}: nome vuoto o oltre {IstruzioniAiTitoli.LunghezzaNomeMatrice} caratteri."); continue; }
            var parole = string.Join(";", RegoleTitoliCliente.ParoleDa(v.Parole));
            if (v.IdMatrice is null && parole.Length == 0) { errori.Add($"{etichetta}: una famiglia ha bisogno delle parole da cercare nel titolo."); continue; }
            GlossarioMatrice? g = v.IdGlossario is int idg ? await _ctx.GlossarioMatrici.FirstOrDefaultAsync(x => x.IdGlossarioMatrice == idg, ct)
                : v.IdMatrice is int idm ? await _ctx.GlossarioMatrici.FirstOrDefaultAsync(x => x.IdMatriceArcLab == idm, ct) : null;
            if (g is null)
            {
                g = new GlossarioMatrice { IdMatriceArcLab = v.IdMatrice, Origine = OriginiTitolo.Manuale };
                _ctx.GlossarioMatrici.Add(g);
            }
            if (g.IdMatriceArcLab is int m && nomiArcLab.TryGetValue(m, out var na)) g.NomeArcLab ??= Taglia(na, 300);
            g.NomeCliente = nome;
            g.ParoleNelTitolo = g.IdMatriceArcLab is null ? Taglia(parole, 300) : null;
            g.Confermato = true;
            g.Attivo = true;
            g.IdUtenteModifica = _utente.IdUtente;
            g.DataUltimaModifica = DateTime.UtcNow;
            fatti++;
        }
        await _ctx.SaveChangesAsync(ct);
        if (fatti > 0)
            await _audit.RegistraAsync(AreaFunzionale.Controlli, "glossario.matrici.confermate", EsitoOperazione.Successo, "GlossarioMatrice", null,
                new { Voci = voci }, ct);
        return new EsitoOperazioneTitoli(fatti, errori);
    }

    public async Task<bool> DisattivaMatriceAsync(int idGlossario, CancellationToken ct)
    {
        var g = await _ctx.GlossarioMatrici.FirstOrDefaultAsync(x => x.IdGlossarioMatrice == idGlossario && x.Attivo, ct);
        if (g is null) return false;
        g.Attivo = false;
        g.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Controlli, "glossario.matrice.disattivata", EsitoOperazione.Successo, "GlossarioMatrice",
            idGlossario.ToString(), new { g.NomeCliente, g.IdMatriceArcLab }, ct);
        return true;
    }

    private static HashSet<int> ParametriDi(QuadroArcLab q, IEnumerable<ControlloArcLabTitolo> controlli) =>
        controlli.SelectMany(c => q.Righe.TryGetValue(c.IdControllo, out var r) ? r : []).Select(r => r.IdParametro).ToHashSet();

    private static List<MatricePrevalenteControllo> MatriciNette(QuadroArcLab q, IEnumerable<ControlloArcLabTitolo> controlli) =>
        controlli.Select(c => q.Matrici.TryGetValue(c.IdControllo, out var m) ? m : null)
            .Where(m => m is not null && m.Totale >= RegoleTitoliCliente.CampioniMatriceNetta && (double)m.Campioni / m.Totale >= RegoleTitoliCliente.QuotaMatriceNetta)
            .Select(m => m!).ToList();

    // ── Invii all'AI (a lotti) ────────────────────────────────────────

    public sealed record StimaInvio(TipoGenerazioneTitoli Tipo, int Controlli, int Richieste, int Voci, long TokenIngresso, long TokenUscita,
        decimal CostoUsd, string Modello, string Descrizione, IReadOnlyList<string> Note);

    private sealed record Pacchetto(StimaInvio Stima, List<RichiestaLotto> Richieste, Func<Task> PrimaDiInviare);

    /// <summary>Costo stimato prima dell'invio: nessuna chiamata all'AI.</summary>
    public async Task<StimaInvio> StimaAsync(TipoGenerazioneTitoli tipo, int piuUsati, CancellationToken ct) =>
        (tipo == TipoGenerazioneTitoli.Glossario ? await PreparaGlossarioAsync(piuUsati, ct) : await PreparaTitoliAsync(piuUsati, ct)).Stima;

    private async Task<Pacchetto> PreparaGlossarioAsync(int piuUsati, CancellationToken ct)
    {
        var q = await QuadroAsync(false, ct);
        var controlli = q.PiuUsati(piuUsati);
        var giaParametri = await _ctx.GlossarioParametri.AsNoTracking().Where(g => g.Attivo).Select(g => g.IdParametroArcLab).ToListAsync(ct);
        var giaMatrici = await _ctx.GlossarioMatrici.AsNoTracking().Where(g => g.Attivo && g.IdMatriceArcLab != null).Select(g => g.IdMatriceArcLab!.Value).ToListAsync(ct);
        var famiglie = await _ctx.GlossarioMatrici.AsNoTracking().AnyAsync(g => g.Attivo && g.IdMatriceArcLab == null, ct);

        var parametri = ParametriDi(q, controlli).Except(giaParametri).Where(q.Parametri.ContainsKey).OrderBy(x => x)
            .Select(id => q.Parametri[id]).Select(p => new ParametroDaProporre(p.IdParametro, p.Nome, p.Tipo, p.Acronimi, p.Denominazioni)).ToList();
        var matrici = MatriciNette(q, controlli).GroupBy(m => m.IdMatrice).Where(g => !giaMatrici.Contains(g.Key))
            .Select(g => new MatriceDaProporre(g.Key, g.First().Matrice)).OrderBy(m => m.IdMatrice).ToList();

        var richieste = new List<RichiestaLotto>();
        foreach (var (blocco, i) in parametri.Chunk(IstruzioniAiTitoli.ParametriPerRichiesta).Select((b, i) => (b, i)))
            richieste.Add(new RichiestaLotto($"par-{i}", IstruzioniAiTitoli.SistemaGlossarioParametri, IstruzioniAiTitoli.MessaggioParametri(blocco),
                blocco.Length * TokenUscitaPerParametro + 300));
        foreach (var (blocco, i) in matrici.Chunk(IstruzioniAiTitoli.MatriciPerRichiesta).Select((b, i) => (b, i)))
            richieste.Add(new RichiestaLotto($"mat-{i}", IstruzioniAiTitoli.SistemaGlossarioMatrici, IstruzioniAiTitoli.MessaggioMatrici(blocco),
                blocco.Length * TokenUscitaPerMatrice + 200));

        var note = new List<string>();
        if (!famiglie) note.Add($"Il programma aggiunge anche {RegoleTitoliCliente.FamiglieSuggerite.Count} famiglie di matrici da confermare (Acqua potabile, Superfici, Alimenti…), senza AI.");
        var stima = Stima(TipoGenerazioneTitoli.Glossario, controlli.Count, richieste, parametri.Count + matrici.Count,
            $"{parametri.Count} parametri e {matrici.Count} matrici senza voce nel glossario, dai {(piuUsati <= 0 ? "controlli attivi" : $"{controlli.Count} controlli più usati")}.",
            note);
        return new Pacchetto(stima, richieste, async () =>
        {
            if (famiglie) return;
            foreach (var (nome, parole) in RegoleTitoliCliente.FamiglieSuggerite)
                _ctx.GlossarioMatrici.Add(new GlossarioMatrice { NomeCliente = nome, ParoleNelTitolo = parole, Origine = OriginiTitolo.Regole });
            await _ctx.SaveChangesAsync(ct);
        });
    }

    private async Task<Pacchetto> PreparaTitoliAsync(int piuUsati, CancellationToken ct)
    {
        var c = await ContestoAsync(false, ct);
        var controlli = c.Quadro.PiuUsati(piuUsati);
        var confermati = (await _ctx.TitoliPerCliente.AsNoTracking().Where(t => t.Attivo && t.Confermato).Select(t => t.IdControlloArcLab).ToListAsync(ct)).ToHashSet();
        var richieste = new List<RichiestaLotto>();
        var soloRegole = new List<(ControlloArcLabTitolo C, PreparazioneTitolo P)>();
        int manca = 0, gia = 0;
        foreach (var ctrl in controlli)
        {
            if (confermati.Contains(ctrl.IdControllo)) { gia++; continue; }
            var p = c.Prepara(ctrl);
            if (!p.Pronta) { manca++; continue; }
            if (p.Parametri.Count == 1) { soloRegole.Add((ctrl, p)); continue; }
            richieste.Add(new RichiestaLotto($"tit-{ctrl.IdControllo}", IstruzioniAiTitoli.SistemaTitoli, IstruzioniAiTitoli.MessaggioTitolo(p), 300));
        }
        var note = new List<string>();
        if (manca > 0) note.Add($"{manca} controlli non si generano perché manca il glossario confermato (elenco «Manca glossario»).");
        if (gia > 0) note.Add($"{gia} controlli hanno già un titolo confermato e non si toccano.");
        if (soloRegole.Count > 0) note.Add($"{soloRegole.Count} controlli con un solo parametro: titolo «Matrice – Parametro» composto dal programma, senza AI.");
        var stima = Stima(TipoGenerazioneTitoli.Titoli, controlli.Count, richieste, richieste.Count + soloRegole.Count,
            $"{richieste.Count} titoli da proporre con l'AI, dai {(piuUsati <= 0 ? "controlli attivi" : $"{controlli.Count} controlli più usati")}.", note);
        return new Pacchetto(stima, richieste, async () =>
        {
            foreach (var (ctrl, p) in soloRegole)
            {
                var t = RegoleTitoliCliente.Componi(p);
                await SalvaPropostaAsync(c, ctrl, p, t, OriginiTitolo.Regole, null, null, ct);
            }
            await _ctx.SaveChangesAsync(ct);
        });
    }

    private StimaInvio Stima(TipoGenerazioneTitoli tipo, int controlli, IReadOnlyList<RichiestaLotto> richieste, int voci, string descrizione, List<string> note)
    {
        long ingresso = richieste.Sum(r => (long)IstruzioniAiTitoli.StimaToken(r.Sistema + r.Messaggio));
        long uscita = richieste.Sum(r => (long)Math.Max(60, r.TokenMassimi - (tipo == TipoGenerazioneTitoli.Titoli ? 220 : 250)));
        var costo = IstruzioniAiTitoli.Costo(ingresso, uscita, _ai.CostoInputTitoliPerMilione, _ai.CostoOutputTitoliPerMilione, _ai.FattoreLotti);
        note.Add($"Stima prudente: istruzioni contate per intero a ogni richiesta (con la cache costano meno), {_ai.ModelloTitoli} a lotti " +
                 $"({IstruzioniAiTitoli.Dollari(_ai.CostoInputTitoliPerMilione * _ai.FattoreLotti)} / {IstruzioniAiTitoli.Dollari(_ai.CostoOutputTitoliPerMilione * _ai.FattoreLotti)} per milione di token).");
        if (!_lotti.Configurato) note.Add("Attenzione: la chiave Anthropic non è configurata su questo sito, l'invio non partirebbe.");
        return new StimaInvio(tipo, controlli, richieste.Count, voci, ingresso, uscita, costo, _ai.ModelloTitoli, descrizione, note);
    }

    /// <summary>Invia all'AI (a lotti). Prima di farlo ricalcola la stima: il costo indicato è quello visto in conferma.</summary>
    public async Task<GenerazioneTitoli> AvviaAsync(TipoGenerazioneTitoli tipo, int piuUsati, CancellationToken ct)
    {
        if (await _ctx.GenerazioniTitoli.AnyAsync(g => g.Stato == StatoGenerazioneTitoli.InCorso, ct))
            throw new InvalidOperationException("C'è già un invio all'AI in corso: aspetta che finisca.");
        var pacchetto = tipo == TipoGenerazioneTitoli.Glossario ? await PreparaGlossarioAsync(piuUsati, ct) : await PreparaTitoliAsync(piuUsati, ct);
        await pacchetto.PrimaDiInviare();
        var g = new GenerazioneTitoli
        {
            Tipo = tipo, Modello = _ai.ModelloTitoli, NumeroControlli = pacchetto.Stima.Controlli, NumeroRichieste = pacchetto.Richieste.Count,
            CostoStimatoUsd = Math.Round(pacchetto.Stima.CostoUsd, 2), IdUtente = _utente.IdUtente, NomeUtente = Taglia(_utente.NomeCompleto ?? _utente.Email, 100),
            Esito = pacchetto.Stima.Descrizione
        };
        if (pacchetto.Richieste.Count == 0)
        {
            g.Stato = StatoGenerazioneTitoli.Completata;
            g.DataFine = DateTime.UtcNow;
            g.Esito = "Niente da inviare all'AI. " + string.Join(" ", pacchetto.Stima.Note.Take(pacchetto.Stima.Note.Count - 1));
        }
        else
        {
            g.IdLottoAnthropic = await _lotti.CreaAsync(_ai.ModelloTitoli, pacchetto.Richieste, ct);
        }
        _ctx.GenerazioniTitoli.Add(g);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Controlli, "controlli.titoli.generazione", EsitoOperazione.Successo, "GenerazioneTitoli",
            g.IdGenerazione.ToString(), new { Tipo = tipo.ToString(), PiuUsati = piuUsati, g.NumeroRichieste, g.CostoStimatoUsd, g.IdLottoAnthropic }, ct);
        return g;
    }

    /// <summary>
    /// Controlla un invio in corso e, se Anthropic ha finito, salva le proposte (mai confermate). Chiamato dal servizio in
    /// background ogni minuto e dal pulsante «Controlla ora».
    /// </summary>
    public async Task ControllaAsync(GenerazioneTitoli g, CancellationToken ct)
    {
        if (g.Stato != StatoGenerazioneTitoli.InCorso || g.IdLottoAnthropic is null) return;
        g.DataUltimoControllo = DateTime.UtcNow;
        var stato = await _lotti.StatoAsync(g.IdLottoAnthropic, ct);
        if (!stato.Terminato)
        {
            // 15/12/2026: «abbandonato» solo se Anthropic non ha davvero finito (prima bastava la data, anche con risposte pronte)
            if (DateTime.UtcNow - g.DataInvio > InvioAbbandonato)
            {
                g.Stato = StatoGenerazioneTitoli.Errore;
                g.Esito = $"Anthropic non ha finito entro {InvioAbbandonato.TotalDays:0} giorni: rilanciare l'invio.";
            }
            else g.Esito = $"In lavorazione da Anthropic: {stato.Riusciti + stato.Errori} di {g.NumeroRichieste} richieste pronte.";
            await _ctx.SaveChangesAsync(ct);
            return;
        }
        var risultati = await _lotti.RisultatiAsync(g.IdLottoAnthropic, ct);
        int riusciti, scartati;
        string dettaglio;
        try
        {
            (riusciti, scartati, dettaglio) = g.Tipo == TipoGenerazioneTitoli.Glossario
                ? await SalvaGlossarioAsync(g, risultati, ct)
                : await SalvaTitoliAsync(g, risultati, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // 15/12/2026: le risposte sono arrivate ma il programma non riesce a salvarle: lo si scrive nell'esito
            // (prima restava «0 di N pronte») e si riprova al giro successivo.
            _ctx.ChangeTracker.Clear();
            _ctx.GenerazioniTitoli.Attach(g);
            g.DataUltimoControllo = DateTime.UtcNow;
            g.Esito = Taglia($"Anthropic ha finito ({stato.Riusciti} di {g.NumeroRichieste} riuscite) ma il programma non è riuscito a salvare le " +
                             $"proposte: {ex.Message} Riprovo ogni minuto.", 2000);
            await _ctx.SaveChangesAsync(ct);
            throw;
        }
        g.TokenIngresso = risultati.Sum(r => r.TokenIngresso);
        g.TokenUscita = risultati.Sum(r => r.TokenUscita);
        g.CostoUsd = Math.Round(IstruzioniAiTitoli.Costo(g.TokenIngresso.Value, g.TokenUscita.Value, _ai.CostoInputTitoliPerMilione, _ai.CostoOutputTitoliPerMilione, _ai.FattoreLotti), 2);
        g.NumeroRiusciti = riusciti;
        g.NumeroScartati = scartati;
        g.Stato = StatoGenerazioneTitoli.Completata;
        g.DataFine = DateTime.UtcNow;
        var errori = risultati.Count(r => !r.Riuscito);
        g.Esito = Taglia($"{dettaglio}{(errori > 0 ? $" {errori} richieste non riuscite da Anthropic." : "")}{Troncate(risultati)} Token {g.TokenIngresso:N0} + {g.TokenUscita:N0}, " +
                         $"costo circa {IstruzioniAiTitoli.Dollari(g.CostoUsd.Value)} (stimato {IstruzioniAiTitoli.Dollari(g.CostoStimatoUsd ?? 0)}).", 2000);
        await _ctx.SaveChangesAsync(ct);
    }

    private static string Troncate(IReadOnlyList<RisultatoLotto> risultati) => risultati.Count(r => r.Troncato) is var n and > 0
        ? $" {n} risposte tagliate dal limite di lunghezza: salvate solo le voci complete, le altre restano da proporre." : "";

    /// <summary>
    /// «Rileggi risposte» (14/12/2026): rilegge da Anthropic le risposte di un invio già completato (restano disponibili 29
    /// giorni) e salva le proposte che mancano, senza un nuovo invio e senza costi. Non tocca voci e titoli già confermati.
    /// </summary>
    public async Task<string> RileggiAsync(GenerazioneTitoli g, CancellationToken ct)
    {
        if (g.Stato is not (StatoGenerazioneTitoli.Completata or StatoGenerazioneTitoli.Errore) || g.IdLottoAnthropic is null)
            throw new InvalidOperationException("Si possono rileggere solo gli invii completati o finiti in errore.");
        if (g.DataInvio < DateTime.UtcNow.AddDays(-GiorniRisposteRileggibili))
            throw new InvalidOperationException($"Le risposte di Anthropic restano disponibili solo {GiorniRisposteRileggibili} giorni.");
        var risultati = await _lotti.RisultatiAsync(g.IdLottoAnthropic, ct);
        var (riusciti, _, dettaglio) = g.Tipo == TipoGenerazioneTitoli.Glossario
            ? await SalvaGlossarioAsync(g, risultati, ct)
            : await SalvaTitoliAsync(g, risultati, ct);
        g.NumeroRiusciti += (g.Tipo == TipoGenerazioneTitoli.Glossario ? riusciti : 0);
        var esito = $"Rilette il {DateTime.Now:dd/MM HH:mm}: {dettaglio}{Troncate(risultati)}";
        g.Esito = Taglia($"{g.Esito} {esito}", 2000);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Controlli, "controlli.titoli.rilette", EsitoOperazione.Successo, "GenerazioneTitoli",
            g.IdGenerazione.ToString(), new { g.IdLottoAnthropic, Riusciti = riusciti }, ct);
        return esito;
    }

    public const int GiorniRisposteRileggibili = 29;
    public static readonly TimeSpan InvioAbbandonato = TimeSpan.FromDays(3);

    private async Task<(int, int, string)> SalvaGlossarioAsync(GenerazioneTitoli g, IReadOnlyList<RisultatoLotto> risultati, CancellationToken ct)
    {
        var q = await QuadroAsync(false, ct);
        var gia = (await _ctx.GlossarioParametri.Select(x => x.IdParametroArcLab).ToListAsync(ct)).ToHashSet();
        var giaM = (await _ctx.GlossarioMatrici.Where(x => x.IdMatriceArcLab != null).Select(x => x.IdMatriceArcLab!.Value).ToListAsync(ct)).ToHashSet();
        var nomiMatrici = q.Matrici.Values.GroupBy(m => m.IdMatrice).ToDictionary(x => x.Key, x => x.First().Matrice);
        int par = 0, mat = 0, scartati = 0;
        foreach (var r in risultati.Where(r => r.Riuscito))
        {
            if (r.Id.StartsWith("par-"))
                foreach (var p in IstruzioniAiTitoli.LeggiElenco<PropostaParametroAi>(r.Testo))
                {
                    var nome = IstruzioniAiTitoli.NomePulito(p.Nome, IstruzioniAiTitoli.LunghezzaNomeParametro);
                    if (nome is null || !CategorieParametro.Valida(p.Categoria) || !q.Parametri.ContainsKey(p.Id) || !gia.Add(p.Id)) { scartati++; continue; }
                    _ctx.GlossarioParametri.Add(new GlossarioParametro
                    {
                        IdParametroArcLab = p.Id, NomeArcLab = Taglia(q.Parametri[p.Id].Nome, 300), NomeCliente = nome, Categoria = (byte)p.Categoria,
                        Priorita = (short)Math.Clamp(p.Priorita, 0, 999), Origine = OriginiTitolo.Ai, IdGenerazione = g.IdGenerazione
                    });
                    par++;
                }
            else
                foreach (var m in IstruzioniAiTitoli.LeggiElenco<PropostaMatriceAi>(r.Testo))
                {
                    var nome = IstruzioniAiTitoli.NomePulito(m.Nome, IstruzioniAiTitoli.LunghezzaNomeMatrice);
                    if (nome is null || !nomiMatrici.ContainsKey(m.Id) || !giaM.Add(m.Id)) { scartati++; continue; }
                    _ctx.GlossarioMatrici.Add(new GlossarioMatrice
                    {
                        IdMatriceArcLab = m.Id, NomeArcLab = Taglia(nomiMatrici[m.Id], 300), NomeCliente = nome, Origine = OriginiTitolo.Ai, IdGenerazione = g.IdGenerazione
                    });
                    mat++;
                }
        }
        await _ctx.SaveChangesAsync(ct);
        return (par + mat, scartati, $"Glossario: {par} parametri e {mat} matrici proposti, da confermare.{(scartati > 0 ? $" {scartati} proposte scartate (nome vuoto o troppo lungo, categoria non valida, doppione)." : "")}");
    }

    private async Task<(int, int, string)> SalvaTitoliAsync(GenerazioneTitoli g, IReadOnlyList<RisultatoLotto> risultati, CancellationToken ct)
    {
        var c = await ContestoAsync(false, ct);
        var perId = c.Quadro.Controlli.ToDictionary(x => x.IdControllo);
        int ai = 0, regole = 0, conErrori = 0, nonSalvati = 0;
        string? primoErrore = null;
        foreach (var r in risultati)
        {
            if (!r.Id.StartsWith("tit-") || !int.TryParse(r.Id[4..], out var id) || !perId.TryGetValue(id, out var ctrl)) continue;
            // 15/12/2026: un controllo che non si riesce a salvare non blocca gli altri (invio n. 6: 1320 risposte ferme per un errore)
            try
            {
                var p = c.Prepara(ctrl);
                if (!p.Pronta) continue;   // il glossario è cambiato nel frattempo
                string? scartata = null;
                if (r.Riuscito && IstruzioniAiTitoli.LeggiScelta(r.Testo) is { } scelta)
                {
                    var t = RegoleTitoliCliente.Componi(p, scelta.Tipo, scelta.Parametri);
                    var esiti = c.Verifica(t.Titolo, p, false);
                    if (esiti.All(e => e.Gravita != GravitaVerifica.Errore))
                    {
                        if (await SalvaPropostaAsync(c, ctrl, p, t, OriginiTitolo.Ai, g.IdGenerazione, null, ct)) ai++;
                        continue;
                    }
                    scartata = $"proposta dell'AI scartata ({esiti.First(e => e.Gravita == GravitaVerifica.Errore).Messaggio})";
                }
                else scartata = r.Riuscito ? "risposta dell'AI non leggibile" : $"richiesta non riuscita ({r.Errore})";
                // ripiego sulle regole: stesso titolo che darebbe il programma da solo
                var tr = RegoleTitoliCliente.Componi(p);
                if (await SalvaPropostaAsync(c, ctrl, p, tr, OriginiTitolo.Regole, g.IdGenerazione, "Avviso: " + scartata, ct)) regole++;
                if (c.Verifica(tr.Titolo, p, false).Any(e => e.Gravita == GravitaVerifica.Errore)) conErrori++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                nonSalvati++;
                primoErrore ??= $"controllo {id}: {ex.Message}";
            }
        }
        await _ctx.SaveChangesAsync(ct);
        return (ai, regole, $"Titoli: {ai} proposti dall'AI, {regole} dal programma perché la proposta dell'AI non passava i controlli" +
                            $"{(conErrori > 0 ? $" ({conErrori} con errori, da correggere a mano)" : "")}. Nessuno è confermato." +
                            (nonSalvati > 0 ? $" {nonSalvati} controlli non salvati per un errore del programma (il primo: {primoErrore})." : ""));
    }

    /// <summary>Salva una proposta (mai confermata); non tocca i titoli già confermati. Restituisce false se non salvata.</summary>
    private async Task<bool> SalvaPropostaAsync(Contesto c, ControlloArcLabTitolo ctrl, PreparazioneTitolo p, TitoloComposto t, string origine,
        int? idGenerazione, string? avvisoInPiu, CancellationToken ct)
    {
        var riga = _ctx.TitoliPerCliente.Local.FirstOrDefault(x => x.IdControlloArcLab == ctrl.IdControllo)
                   ?? await _ctx.TitoliPerCliente.FirstOrDefaultAsync(x => x.IdControlloArcLab == ctrl.IdControllo, ct);
        if (riga is { Attivo: true, Confermato: true }) return false;
        var esiti = c.Verifica(t.Titolo, p, false);   // 15/12/2026: prima di aggiungere la riga, così un errore non lascia righe a metà
        if (riga is null) { riga = new TitoloPerCliente { IdControlloArcLab = ctrl.IdControllo }; _ctx.TitoliPerCliente.Add(riga); }
        riga.Attivo = true;
        riga.Confermato = false;
        riga.TitoloCliente = Taglia(t.Titolo, 100)!;
        riga.Stile = t.Stile;
        riga.Origine = origine;
        riga.IdGenerazione = idGenerazione;
        riga.DataProposta = DateTime.UtcNow;
        if (riga.TitoloConfermatoPrecedente is null) riga.TitoloArcLabAllaConferma = null;   // riproposto: serve ai documenti
        riga.AvvisiControlli = Taglia(string.Join("; ", new[] { avvisoInPiu, RegoleTitoliCliente.Testo(esiti) }.Where(s => !string.IsNullOrEmpty(s))), 500) is { Length: > 0 } a ? a : null;
        riga.DataUltimaModifica = DateTime.UtcNow;
        return true;
    }

    public Task<List<GenerazioneTitoli>> InviiAsync(CancellationToken ct) =>
        _ctx.GenerazioniTitoli.AsNoTracking().OrderByDescending(g => g.IdGenerazione).Take(20).ToListAsync(ct);

    private static string? Taglia(string? s, int n) => s is null ? null : s.Length > n ? s[..n] : s;
}
