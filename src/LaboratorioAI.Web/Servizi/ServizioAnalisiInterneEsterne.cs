using System.Text;
using Dapper;
using LaboratorioAI.Core.Direzione;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.ArcLab;
using LaboratorioAI.Dati.Direzione;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>Esito di un ricalcolo delle quote esterne.</summary>
public sealed record EsitoRicalcoloQuote(int Controlli, int Nuove, int Aggiornate, int Decadute, int SenzaPrezzi)
{
    public override string ToString() =>
        $"{Controlli} controlli letti da ArcLab: {Nuove} quote nuove, {Aggiornate} aggiornate, {Decadute} correzioni manuali decadute, {SenzaPrezzi} controlli senza prezzi.";
}

/// <summary>Quota in vigore di un controllo, per l'elenco «Quote dei controlli».</summary>
public sealed record RigaQuotaControllo(QuotaEsternaControllo Quota)
{
    public string Laboratori => string.Join(", ", Quota.Laboratori.OrderByDescending(l => l.Quota)
        .Select(l => $"{l.NomeLaboratorio.Trim()} {l.Quota * 100m:0.#}%"));
}

/// <summary>Dati della pagina oltre al calcolo: avvisi su correzioni decadute e abbinamenti, data dell'ultimo ricalcolo.</summary>
public sealed record ModelloAnalisiInterneEsterne(
    RisultatoAnalisiInterneEsterne Risultato, List<QuotaEsternaControllo> CorrezioniDecadute, int AbbinamentiDaVerificare,
    DateTime? UltimoRicalcolo, string? AvvisoImportazione, bool PuoGestire);

/// <summary>
/// 21/12/2026 (Mirko): «Analisi interne ed esterne: valori reali». Definizione: docs/definizioni/definizione-analisi-interne-esterne.md
/// - quote esterne dei controlli (calcolo notturno da ArcLab, storico con validità, correzioni manuali con motivo e audit);
/// - abbinamento laboratori ArcLab ↔ fornitori AZW;
/// - calcolo del periodo con ricavi del Consuntivo, fatture di vendita, certificati ArcLab e fatture EST.
/// ArcLab e AZW in sola lettura.
/// </summary>
public sealed class ServizioAnalisiInterneEsterne
{
    public const string AzioneRicalcolo = "direzione.quoteesterne.ricalcolo";
    public const string AzioneCorrezione = "direzione.quoteesterne.correzione";
    public const string AzioneTogliCorrezione = "direzione.quoteesterne.togli";
    public const string AzioneAbbinamento = "direzione.laboratorifornitori.salva";
    public const string AzioneAbbinamentiIniziali = "direzione.laboratorifornitori.iniziali.riepilogo";
    /// <summary>21/12/2026 (Mirko): AND (analisi droghe) tutta esterna, laboratorio Omega (fornitore AZW 0335, non è in ArcLab). Una sola volta.</summary>
    public const string AzioneOmegaAnd = "direzione.laboratorifornitori.omega.and";
    public const string CodiceOmega = "0335";
    /// <summary>I fornitori EST da quest'anno in poi senza laboratorio ArcLab entrano negli abbinamenti iniziali.</summary>
    public const int AnnoFornitoriRecenti = 2024;

    private readonly ContestoLaboratorioAI _ctx;
    private readonly IFabbricaConnessioniArcLab _arclab;
    private readonly IServizioAudit _audit;
    private readonly ServizioConsuntivi _consuntivi;

    public ServizioAnalisiInterneEsterne(ContestoLaboratorioAI ctx, IFabbricaConnessioniArcLab arclab, IServizioAudit audit, ServizioConsuntivi consuntivi)
    {
        _ctx = ctx; _arclab = arclab; _audit = audit; _consuntivi = consuntivi;
    }

    // ── Lettura ArcLab (solo SELECT) ──

    private sealed class RigaMetodoArcLab
    {
        public int IdControllo { get; set; }
        public string? NomeControllo { get; set; }
        public int IdMetodo { get; set; }
        public int? IdLabEsterno { get; set; }
        public string? NomeLaboratorio { get; set; }
        public decimal? Prezzo { get; set; }
    }

    private async Task<List<MetodoControllo>> MetodiArcLabAsync(int? idControllo, CancellationToken ct)
    {
        const string sql = """
            SELECT CAST(rm.IdControllo AS int) AS IdControllo, CONVERT(nvarchar(300), c.Controllo) AS NomeControllo,
                   CAST(ISNULL(rm.IdMetodo, 0) AS int) AS IdMetodo, CAST(rm.IdLabEsterno AS int) AS IdLabEsterno,
                   CONVERT(nvarchar(200), le.LabEsterno) AS NomeLaboratorio, CAST(m.CostoMetodoEuro AS decimal(12,2)) AS Prezzo
            FROM rigametodo rm
            INNER JOIN Controllo c ON c.IdControllo = rm.IdControllo
            LEFT JOIN metodo m ON m.IdMetodo = rm.IdMetodo
            LEFT JOIN LabEsterno le ON le.IdLabEsterno = rm.IdLabEsterno
            WHERE (@Id IS NULL OR rm.IdControllo = @Id)
            """;
        using var cn = await _arclab.ApriAsync(ct);
        var righe = await cn.QueryAsync<RigaMetodoArcLab>(new CommandDefinition(sql, new { Id = idControllo }, cancellationToken: ct, commandTimeout: 120));
        return righe.Select(r => new MetodoControllo(r.IdControllo, r.NomeControllo ?? "", r.IdMetodo, r.IdLabEsterno, r.NomeLaboratorio, r.Prezzo)).ToList();
    }

    private sealed class LabArcLab { public int IdLab { get; set; } public string? Nome { get; set; } public bool Attivo { get; set; } }

    public async Task<List<MotoreQuoteEsterne.LaboratorioArcLab>> LaboratoriArcLabAsync(CancellationToken ct)
    {
        const string sql = "SELECT CAST(IdLabEsterno AS int) AS IdLab, CONVERT(nvarchar(200), LabEsterno) AS Nome, CAST(ISNULL(Attivo, 0) AS bit) AS Attivo FROM LabEsterno";
        using var cn = await _arclab.ApriAsync(ct);
        return (await cn.QueryAsync<LabArcLab>(new CommandDefinition(sql, cancellationToken: ct)))
            .Select(l => new MotoreQuoteEsterne.LaboratorioArcLab(l.IdLab, (l.Nome ?? "").Trim(), l.Attivo))
            .OrderBy(l => l.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private sealed class CertArcLab { public string? Numero { get; set; } public DateTime Data { get; set; } public int IdControllo { get; set; } }

    private async Task<List<CertificatoControllo>> CertificatiAsync(DateTime da, DateTime a, CancellationToken ct)
    {
        const string sql = """
            SELECT DISTINCT LTRIM(RTRIM(CONVERT(nvarchar(50), ce.NCertificato))) AS Numero, ce.DataCertificato AS Data, CAST(cm.IDControllo AS int) AS IdControllo
            FROM certificato ce
            INNER JOIN Campione ca ON ca.IdCertificato = ce.IdCertificato
            INNER JOIN Lotto lo ON lo.IdLotto = ca.IdLotto
            INNER JOIN commessa cm ON cm.IdCommessa = lo.IdCommessa
            WHERE ce.DataCertificato >= @Da AND ce.DataCertificato < @A AND cm.IDControllo IS NOT NULL AND ce.NCertificato IS NOT NULL
            """;
        using var cn = await _arclab.ApriAsync(ct);
        return (await cn.QueryAsync<CertArcLab>(new CommandDefinition(sql, new { Da = da, A = a }, cancellationToken: ct, commandTimeout: 120)))
            .Where(c => !string.IsNullOrWhiteSpace(c.Numero))
            .Select(c => new CertificatoControllo(c.Numero!.ToUpperInvariant(), c.Data, c.IdControllo)).ToList();
    }

    private sealed class AttesoArcLab
    {
        public int IdLab { get; set; } public int Anno { get; set; } public int Mese { get; set; }
        public decimal Importo { get; set; } public int Prove { get; set; } public int ProveSenzaCosto { get; set; }
    }

    /// <summary>Costo atteso: prove esterne dei campioni accettati nel periodo × costo del metodo nel listino del laboratorio (LabEstMetodo).</summary>
    private async Task<List<CostoAttesoMese>> CostiAttesiAsync(DateTime dal, DateTime al, CancellationToken ct)
    {
        const string sql = """
            SELECT CAST(rm.IdLabEsterno AS int) AS IdLab, YEAR(lo.DataRic) AS Anno, MONTH(lo.DataRic) AS Mese,
                   CAST(SUM(ISNULL(x.CostoLabEsterno, 0)) AS decimal(14,2)) AS Importo, COUNT(*) AS Prove,
                   SUM(CASE WHEN ISNULL(x.CostoLabEsterno, 0) = 0 THEN 1 ELSE 0 END) AS ProveSenzaCosto
            FROM (SELECT DISTINCT p.IdCampione, p.IdRigaMetodo FROM prove p) pr
            INNER JOIN Campione ca ON ca.IdCampione = pr.IdCampione
            INNER JOIN Lotto lo ON lo.IdLotto = ca.IdLotto
            INNER JOIN rigametodo rm ON rm.IdRigametodo = pr.IdRigaMetodo
            OUTER APPLY (SELECT MAX(l.CostoLabEsterno) AS CostoLabEsterno FROM LabEstMetodo l
                         WHERE l.IdLabEsterno = rm.IdLabEsterno AND l.IdMetodo = rm.IdMetodo) x
            WHERE ISNULL(rm.IdLabEsterno, 0) <> 0 AND lo.DataRic >= @Dal AND lo.DataRic < @Al
            GROUP BY rm.IdLabEsterno, YEAR(lo.DataRic), MONTH(lo.DataRic)
            """;
        using var cn = await _arclab.ApriAsync(ct);
        return (await cn.QueryAsync<AttesoArcLab>(new CommandDefinition(sql, new { Dal = dal, Al = al.AddDays(1) }, cancellationToken: ct, commandTimeout: 180)))
            .Select(r => new CostoAttesoMese(r.IdLab, r.Anno, r.Mese, r.Importo, r.Prove, r.ProveSenzaCosto)).ToList();
    }

    // ── Ricalcolo delle quote (notte e pulsante) ──

    /// <summary>Ricalcola le quote di tutti i controlli (o di uno): riga nuova solo se cambia qualcosa.</summary>
    public async Task<EsitoRicalcoloQuote> RicalcolaQuoteAsync(string utente, int? idControllo, CancellationToken ct)
    {
        var calcolate = MotoreQuoteEsterne.Calcola(await MetodiArcLabAsync(idControllo, ct));
        var oggi = DateTime.Today;
        var ieri = oggi.AddDays(-1);
        var ora = DateTime.UtcNow;

        var query = _ctx.QuoteEsterneControlli.Include(q => q.Laboratori).AsQueryable();
        if (idControllo is int idc) query = query.Where(q => q.IdControlloArcLab == idc);
        var esistenti = (await query.ToListAsync(ct)).ToLookup(q => q.IdControlloArcLab);

        int nuove = 0, aggiornate = 0, decadute = 0;
        var elencoDecadute = new List<string>();
        foreach (var c in calcolate)
        {
            var storico = esistenti[c.IdControllo].ToList();
            var aperta = storico.Where(q => q.ValidaAl is null).OrderByDescending(q => q.ValidaDal).ThenByDescending(q => q.IdQuotaEsternaControllo).FirstOrDefault();
            var inVigore = aperta is null ? null : new QuotaInVigore(aperta.Origine, aperta.ValidaDal, aperta.QuotaEsterna,
                aperta.Laboratori.ToDictionary(l => l.IdLabEsternoArcLab, l => l.Quota), aperta.PrezzoListino, aperta.ImprontaMetodi);
            var azione = MotoreQuoteEsterne.Decidi(inVigore, storico.Count > 0, c, oggi);

            // Il nome del controllo si aggiorna sempre sul posto (serve solo da etichetta).
            if (aperta is not null && c.NomeControllo.Length > 0 && aperta.NomeControllo != Tronca(c.NomeControllo, 300))
                aperta.NomeControllo = Tronca(c.NomeControllo, 300);

            switch (azione)
            {
                case AzioneQuota.Nessuna:
                    break;
                case AzioneQuota.Prima:
                    _ctx.QuoteEsterneControlli.Add(NuovaCalcolata(c, MotoreQuoteEsterne.InizioStorico, utente, ora));
                    nuove++;
                    break;
                case AzioneQuota.AggiornaRigaDiOggi:
                    Copia(aperta!, c, utente, ora);
                    aggiornate++;
                    break;
                case AzioneQuota.NuovaRiga:
                    if (aperta is not null) { aperta.ValidaAl = ieri; aperta.DataUltimaModifica = ora; aperta.NomeUtenteModifica = utente; }
                    _ctx.QuoteEsterneControlli.Add(NuovaCalcolata(c, oggi, utente, ora));
                    nuove++;
                    break;
                case AzioneQuota.DecadeCorrezione:
                    aperta!.ValidaAl = ieri; aperta.Decaduta = true; aperta.DataUltimaModifica = ora; aperta.NomeUtenteModifica = utente;
                    _ctx.QuoteEsterneControlli.Add(NuovaCalcolata(c, oggi, utente, ora));
                    decadute++; nuove++;
                    elencoDecadute.Add($"{c.IdControllo} {c.NomeControllo}: correzione {aperta.QuotaEsterna * 100m:0.#}% → calcolata {c.Quota * 100m:0.#}%");
                    break;
            }
        }
        await _ctx.SaveChangesAsync(ct);

        var esito = new EsitoRicalcoloQuote(calcolate.Count, nuove, aggiornate, decadute, calcolate.Count(c => c.SenzaPrezzi));
        await _audit.RegistraAsync(AreaFunzionale.Direzione, AzioneRicalcolo, EsitoOperazione.Successo, "QuotaEsternaControllo",
            idControllo?.ToString(), new { Riepilogo = esito.ToString(), Utente = utente, Decadute = elencoDecadute }, ct);
        return esito;
    }

    private static string Tronca(string s, int max) => s.Length <= max ? s : s[..max];

    private static QuotaEsternaControllo NuovaCalcolata(QuotaCalcolataControllo c, DateTime dal, string utente, DateTime ora)
    {
        var q = new QuotaEsternaControllo { IdControlloArcLab = c.IdControllo, ValidaDal = dal, Origine = OrigineQuotaEsterna.Calcolata };
        Copia(q, c, utente, ora);
        return q;
    }

    private static void Copia(QuotaEsternaControllo q, QuotaCalcolataControllo c, string utente, DateTime ora)
    {
        q.NomeControllo = Tronca(c.NomeControllo.Length > 0 ? c.NomeControllo : $"Controllo {c.IdControllo}", 300);
        q.QuotaEsterna = c.Quota; q.QuotaCalcolata = c.Quota; q.PrezzoListino = c.PrezzoListino;
        q.NumeroMetodi = c.NumeroMetodi; q.MetodiSenzaPrezzo = c.MetodiSenzaPrezzo; q.ImprontaMetodi = c.Impronta;
        q.DataUltimaModifica = ora; q.NomeUtenteModifica = utente;
        q.Laboratori.Clear();
        foreach (var l in c.Laboratori.Where(l => l.Value != 0m))
            q.Laboratori.Add(new QuotaEsternaControlloLab
            {
                IdLabEsternoArcLab = l.Key, Quota = l.Value,
                NomeLaboratorio = Tronca(c.NomiLaboratori.TryGetValue(l.Key, out var n) && n.Length > 0 ? n : $"Laboratorio {l.Key}", 200)
            });
    }

    public async Task<DateTime?> UltimoRicalcoloAsync(CancellationToken ct) =>
        await _ctx.Audit.AsNoTracking().Where(a => a.Azione == AzioneRicalcolo && a.IdEntita == null)
            .OrderByDescending(a => a.DataOra).Select(a => (DateTime?)a.DataOra).FirstOrDefaultAsync(ct);

    // ── Correzioni manuali ──

    public async Task<List<RigaQuotaControllo>> QuoteInVigoreAsync(string? cerca, string? tipo, CancellationToken ct)
    {
        var q = _ctx.QuoteEsterneControlli.AsNoTracking().Include(x => x.Laboratori).Where(x => x.ValidaAl == null);
        if (!string.IsNullOrWhiteSpace(cerca))
        {
            var t = cerca.Trim();
            q = int.TryParse(t, out var id) ? q.Where(x => x.IdControlloArcLab == id) : q.Where(x => x.NomeControllo.Contains(t));
        }
        q = tipo switch
        {
            "interni" => q.Where(x => x.QuotaEsterna == 0m),
            "esterni" => q.Where(x => x.QuotaEsterna >= 0.9999m),
            "misti" => q.Where(x => x.QuotaEsterna > 0m && x.QuotaEsterna < 0.9999m),
            "manuali" => q.Where(x => x.Origine == OrigineQuotaEsterna.Manuale),
            "senzaprezzi" => q.Where(x => x.MetodiSenzaPrezzo > 0),
            "piulab" => q.Where(x => x.Laboratori.Count > 1),
            _ => q
        };
        return (await q.OrderBy(x => x.NomeControllo).Take(500).ToListAsync(ct)).Select(x => new RigaQuotaControllo(x)).ToList();
    }

    public Task<List<QuotaEsternaControllo>> StoricoAsync(int idControllo, CancellationToken ct) =>
        _ctx.QuoteEsterneControlli.AsNoTracking().Include(x => x.Laboratori).Where(x => x.IdControlloArcLab == idControllo)
            .OrderByDescending(x => x.ValidaDal).ThenByDescending(x => x.IdQuotaEsternaControllo).ToListAsync(ct);

    /// <summary>
    /// Correzione manuale: chiude la riga in vigore il giorno prima di <paramref name="validaDal"/> e apre la correzione.
    /// La correzione conserva l'impronta dei metodi dell'ultimo calcolo: se i metodi cambiano, il ricalcolo la fa decadere.
    /// </summary>
    public async Task<string?> CorreggiAsync(int idControllo, IReadOnlyList<(int IdLab, decimal Percentuale)> laboratori, DateTime validaDal,
        string? motivo, string utente, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(motivo)) return "Scrivi il motivo della correzione.";
        var labs = laboratori.Where(l => l.IdLab != 0 && l.Percentuale != 0m).GroupBy(l => l.IdLab)
            .Select(g => (IdLab: g.Key, Percentuale: g.Sum(x => x.Percentuale))).ToList();
        if (labs.Any(l => l.Percentuale < 0m || l.Percentuale > 100m)) return "Le percentuali vanno da 0 a 100.";
        var totale = labs.Sum(l => l.Percentuale);
        if (totale > 100m) return "La somma delle percentuali dei laboratori supera 100.";

        var aperta = await _ctx.QuoteEsterneControlli.Include(x => x.Laboratori)
            .Where(x => x.IdControlloArcLab == idControllo && x.ValidaAl == null)
            .OrderByDescending(x => x.ValidaDal).ThenByDescending(x => x.IdQuotaEsternaControllo).FirstOrDefaultAsync(ct);
        if (aperta is null) return "Il controllo non ha ancora una quota: lancia prima il ricalcolo.";
        validaDal = validaDal.Date;
        if (validaDal < aperta.ValidaDal.Date) return $"La correzione può valere dal {aperta.ValidaDal:dd/MM/yyyy} in poi (inizio della quota in vigore).";

        var nomi = (await LaboratoriArcLabAsync(ct)).ToDictionary(l => l.IdLab, l => l.Nome);
        var ora = DateTime.UtcNow;
        var prima = Istantanea(aperta);
        // La riga in vigore si chiude il giorno prima (se la correzione parte dallo stesso giorno, resta una riga vuota nello storico).
        aperta.ValidaAl = validaDal.AddDays(-1); aperta.DataUltimaModifica = ora; aperta.NomeUtenteModifica = utente;
        var nuova = new QuotaEsternaControllo
        {
            IdControlloArcLab = idControllo, NomeControllo = aperta.NomeControllo, ValidaDal = validaDal, Origine = OrigineQuotaEsterna.Manuale,
            QuotaEsterna = Math.Round(totale / 100m, 6), QuotaCalcolata = aperta.QuotaCalcolata, PrezzoListino = aperta.PrezzoListino,
            NumeroMetodi = aperta.NumeroMetodi, MetodiSenzaPrezzo = aperta.MetodiSenzaPrezzo, ImprontaMetodi = aperta.ImprontaMetodi,
            Motivo = Tronca(motivo.Trim(), 500), DataUltimaModifica = ora, NomeUtenteModifica = utente,
            Laboratori = labs.Select(l => new QuotaEsternaControlloLab
            {
                IdLabEsternoArcLab = l.IdLab, Quota = Math.Round(l.Percentuale / 100m, 6),
                NomeLaboratorio = Tronca(nomi.TryGetValue(l.IdLab, out var n) ? n : $"Laboratorio {l.IdLab}", 200)
            }).ToList()
        };
        _ctx.QuoteEsterneControlli.Add(nuova);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Direzione, AzioneCorrezione, EsitoOperazione.Successo, "QuotaEsternaControllo",
            nuova.IdQuotaEsternaControllo.ToString(), new { IdControllo = idControllo, Motivo = nuova.Motivo, Prima = prima, Dopo = Istantanea(nuova) }, ct);
        return null;
    }

    /// <summary>Toglie la correzione in vigore: la chiude a ieri e rifà il calcolo del controllo da oggi.</summary>
    public async Task<string?> TogliCorrezioneAsync(int idControllo, string? motivo, string utente, CancellationToken ct)
    {
        var aperta = await _ctx.QuoteEsterneControlli.Include(x => x.Laboratori)
            .Where(x => x.IdControlloArcLab == idControllo && x.ValidaAl == null)
            .OrderByDescending(x => x.ValidaDal).ThenByDescending(x => x.IdQuotaEsternaControllo).FirstOrDefaultAsync(ct);
        if (aperta is null || aperta.Origine != OrigineQuotaEsterna.Manuale) return "Il controllo non ha una correzione in vigore.";
        var prima = Istantanea(aperta);
        aperta.ValidaAl = DateTime.Today.AddDays(-1); aperta.DataUltimaModifica = DateTime.UtcNow; aperta.NomeUtenteModifica = utente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Direzione, AzioneTogliCorrezione, EsitoOperazione.Successo, "QuotaEsternaControllo",
            aperta.IdQuotaEsternaControllo.ToString(), new { IdControllo = idControllo, Motivo = motivo, Prima = prima }, ct);
        await RicalcolaQuoteAsync(utente, idControllo, ct);
        return null;
    }

    private static object Istantanea(QuotaEsternaControllo q) => new
    {
        q.IdQuotaEsternaControllo, q.IdControlloArcLab, ValidaDal = q.ValidaDal.ToString("yyyy-MM-dd"), ValidaAl = q.ValidaAl?.ToString("yyyy-MM-dd"),
        Quota = q.QuotaEsterna, q.Origine, q.Motivo, Laboratori = q.Laboratori.Select(l => new { l.IdLabEsternoArcLab, l.NomeLaboratorio, l.Quota }).ToList()
    };

    // ── Abbinamenti laboratori ↔ fornitori ──

    public Task<List<LaboratorioEsternoFornitore>> AbbinamentiAsync(CancellationToken ct) =>
        _ctx.LaboratoriEsterniFornitori.AsNoTracking().OrderByDescending(a => a.Attivo).ThenBy(a => a.NomeLaboratorio ?? "~").ThenBy(a => a.CodiceFornitoreAzw).ToListAsync(ct);

    /// <summary>Fornitori della voce EST (tutti gli anni) con l'ultimo anno di registrazione.</summary>
    public async Task<List<MotoreQuoteEsterne.FornitoreEst>> FornitoriEstAsync(CancellationToken ct) =>
        (await _ctx.RegistrazioniAnalitiche.AsNoTracking().Where(r => r.Voce == MotoreAnalisiInterneEsterne.VoceCostiEsterni && r.CodiceControparte != null && r.CodiceControparte != "")
            .GroupBy(r => new { r.CodiceControparte, r.RagioneSocialeControparte })
            .Select(g => new { g.Key.CodiceControparte, g.Key.RagioneSocialeControparte, Anno = g.Max(x => x.AnnoRegistrazione) }).ToListAsync(ct))
        .Select(f => new MotoreQuoteEsterne.FornitoreEst(f.CodiceControparte!.Trim(), (f.RagioneSocialeControparte ?? "").Trim(), f.Anno))
        .OrderBy(f => f.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Operazioni una tantum sugli abbinamenti: iniziali per nome e voce AND a Omega. Ritorna il riepilogo o null.</summary>
    public async Task<string?> AbbinamentiInizialiAsync(string utente, CancellationToken ct)
    {
        var testi = new List<string>();
        if (await PerNomeAsync(utente, ct) is string a) testi.Add(a);
        if (await OmegaAndAsync(ct) is string b) testi.Add(b);
        return testi.Count == 0 ? null : string.Join("\n", testi);
    }

    /// <summary>
    /// 21/12/2026 (Mirko): la voce AND (analisi droghe) è esterna al 100% con il laboratorio Omega, che non è in ArcLab.
    /// Una sola volta: imposta VociAzw = AND sulla riga del fornitore 0335 (la crea se manca), con audit.
    /// </summary>
    private async Task<string?> OmegaAndAsync(CancellationToken ct)
    {
        if (await _ctx.Audit.AsNoTracking().AnyAsync(a => a.Azione == AzioneOmegaAnd, ct)) return null;
        var utente = "Voce AND a Omega (21/12/2026)";
        var riga = await _ctx.LaboratoriEsterniFornitori.Where(a => a.CodiceFornitoreAzw == CodiceOmega && a.Attivo)
            .OrderBy(a => a.IdLaboratorioEsternoFornitore).FirstOrDefaultAsync(ct);
        object? prima = riga is null ? null : Istantanea(riga);
        if (riga is null)
        {
            var nome = (await FornitoriEstAsync(ct)).FirstOrDefault(f => f.Codice == CodiceOmega)?.Nome ?? "OMEGA LABORATORIES, INC.";
            riga = new LaboratorioEsternoFornitore { CodiceFornitoreAzw = CodiceOmega, NomeFornitore = nome };
            _ctx.LaboratoriEsterniFornitori.Add(riga);
        }
        riga.VociAzw = "AND"; riga.DaVerificare = false;
        riga.Note = "Analisi droghe (voce AND): tutte esterne, fatte da Omega. Omega non è in ArcLab.";
        riga.DataUltimaModifica = DateTime.UtcNow; riga.NomeUtenteModifica = utente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Direzione, AzioneAbbinamento, EsitoOperazione.Successo, "LaboratorioEsternoFornitore",
            riga.IdLaboratorioEsternoFornitore.ToString(), new { Motivo = "Voce AND tutta a Omega (decisione di Mirko)", Prima = prima, Dopo = Istantanea(riga) }, ct);
        await _audit.RegistraAsync(AreaFunzionale.Direzione, AzioneOmegaAnd, EsitoOperazione.Successo, "LaboratorioEsternoFornitore",
            riga.IdLaboratorioEsternoFornitore.ToString(), new { Riepilogo = "Voce AND assegnata a Omega (0335), esterna al 100%." }, ct);
        return "Voce AND assegnata a Omega (0335), esterna al 100%.";
    }

    /// <summary>Abbinamenti iniziali per nome, una sola volta (solo se la tabella è vuota). Ogni riga va nell'audit.</summary>
    private async Task<string?> PerNomeAsync(string utente, CancellationToken ct)
    {
        if (await _ctx.Audit.AsNoTracking().AnyAsync(a => a.Azione == AzioneAbbinamentiIniziali, ct)) return null;
        var testo = new StringBuilder();
        if (await _ctx.LaboratoriEsterniFornitori.AnyAsync(ct))
            testo.Append("La tabella ha già delle righe: nessun inserimento.");
        else
        {
            var proposte = MotoreQuoteEsterne.ProponiAbbinamenti(await LaboratoriArcLabAsync(ct), await FornitoriEstAsync(ct), AnnoFornitoriRecenti);
            var ora = DateTime.UtcNow;
            var nuove = proposte.Select(p => new LaboratorioEsternoFornitore
            {
                IdLabEsternoArcLab = p.IdLab, NomeLaboratorio = p.NomeLaboratorio, CodiceFornitoreAzw = p.Codice, NomeFornitore = Tronca(p.NomeFornitore, 200),
                DaVerificare = p.DaVerificare, Note = p.Note is null ? null : Tronca(p.Note, 500), DataUltimaModifica = ora, NomeUtenteModifica = utente
            }).ToList();
            _ctx.LaboratoriEsterniFornitori.AddRange(nuove);
            await _ctx.SaveChangesAsync(ct);
            testo.Append($"{nuove.Count} abbinamenti inseriti, {nuove.Count(n => n.DaVerificare)} da verificare.");
            foreach (var n in nuove)
            {
                await _audit.RegistraAsync(AreaFunzionale.Direzione, AzioneAbbinamento, EsitoOperazione.Successo, "LaboratorioEsternoFornitore",
                    n.IdLaboratorioEsternoFornitore.ToString(), new { Motivo = "Abbinamenti iniziali per nome", Prima = (object?)null, Dopo = Istantanea(n) }, ct);
                testo.Append($"\n  {n.NomeLaboratorio ?? "(nessun laboratorio ArcLab)"} ↔ {n.CodiceFornitoreAzw} {n.NomeFornitore}{(n.DaVerificare ? " — DA VERIFICARE: " + n.Note : "")}");
            }
        }
        await _audit.RegistraAsync(AreaFunzionale.Direzione, AzioneAbbinamentiIniziali, EsitoOperazione.Successo, "LaboratorioEsternoFornitore", null,
            new { Riepilogo = testo.ToString() }, ct);
        return testo.ToString();
    }

    private static object Istantanea(LaboratorioEsternoFornitore a) => new
    {
        a.IdLaboratorioEsternoFornitore, a.IdLabEsternoArcLab, a.NomeLaboratorio, a.CodiceFornitoreAzw, a.NomeFornitore, a.DaVerificare, a.VociAzw, a.Note, a.Attivo
    };

    /// <summary>Nuovo abbinamento (id 0) o modifica. Ritorna un messaggio d'errore o null.</summary>
    public async Task<string?> SalvaAbbinamentoAsync(int id, int? idLab, string? codiceFornitore, bool daVerificare, string? vociAzw, string? note, bool attivo,
        string utente, CancellationToken ct)
    {
        var voci = string.Join(";", (vociAzw ?? "").Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(v => v.Trim().ToUpperInvariant()).Distinct());
        if (voci.Length > 100) return "Troppe voci.";
        if (voci.Length > 0 && attivo)
        {
            // Una voce può essere dedicata a un solo abbinamento attivo.
            var altre = await _ctx.LaboratoriEsterniFornitori.AsNoTracking()
                .Where(a => a.Attivo && a.IdLaboratorioEsternoFornitore != id && a.VociAzw != null).ToListAsync(ct);
            var doppia = voci.Split(';').FirstOrDefault(v => altre.Any(a => a.VociAzw!.Split(';').Contains(v, StringComparer.OrdinalIgnoreCase)));
            if (doppia is not null) return $"La voce {doppia} è già assegnata a un altro fornitore.";
        }
        var codice = (codiceFornitore ?? "").Trim();
        if (codice.Length == 0) return "Scegli il fornitore AZW.";
        var fornitore = (await FornitoriEstAsync(ct)).FirstOrDefault(f => string.Equals(f.Codice, codice, StringComparison.OrdinalIgnoreCase));
        string? nomeLab = null;
        if (idLab is int il && il != 0)
        {
            nomeLab = (await LaboratoriArcLabAsync(ct)).FirstOrDefault(l => l.IdLab == il)?.Nome;
            if (nomeLab is null) return "Laboratorio ArcLab non trovato.";
        }
        else idLab = null;

        LaboratorioEsternoFornitore riga;
        object? prima = null;
        if (id == 0)
        {
            riga = new LaboratorioEsternoFornitore();
            _ctx.LaboratoriEsterniFornitori.Add(riga);
        }
        else
        {
            riga = await _ctx.LaboratoriEsterniFornitori.FirstOrDefaultAsync(a => a.IdLaboratorioEsternoFornitore == id, ct)
                   ?? throw new InvalidOperationException("Abbinamento non trovato.");
            prima = Istantanea(riga);
        }
        riga.IdLabEsternoArcLab = idLab; riga.NomeLaboratorio = nomeLab;
        riga.CodiceFornitoreAzw = Tronca(codice, 20);
        riga.NomeFornitore = Tronca(fornitore?.Nome ?? (riga.NomeFornitore.Length > 0 ? riga.NomeFornitore : codice), 200);
        riga.DaVerificare = daVerificare; riga.VociAzw = voci.Length == 0 ? null : voci; riga.Note = string.IsNullOrWhiteSpace(note) ? null : Tronca(note.Trim(), 500); riga.Attivo = attivo;
        riga.DataUltimaModifica = DateTime.UtcNow; riga.NomeUtenteModifica = utente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Direzione, AzioneAbbinamento, EsitoOperazione.Successo, "LaboratorioEsternoFornitore",
            riga.IdLaboratorioEsternoFornitore.ToString(), new { Prima = prima, Dopo = Istantanea(riga) }, ct);
        return null;
    }

    // ── Calcolo del periodo ──

    /// <summary>Voci di un gruppo delle Spettanze («Analisi», «Analisi esterne»).</summary>
    private async Task<HashSet<string>> VociGruppoAsync(GruppoVociSpettanze gruppo, CancellationToken ct)
    {
        var testo = await _ctx.VociGruppiSpettanze.AsNoTracking().Where(g => g.Gruppo == gruppo).Select(g => g.Voci).FirstOrDefaultAsync(ct) ?? "";
        return testo.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public async Task<RisultatoAnalisiInterneEsterne> CalcolaAsync(DateTime dal, DateTime al, CancellationToken ct)
    {
        dal = dal.Date; al = al.Date;
        var consuntivo = await _consuntivi.CalcolaAsync(dal, al, ct);
        var vociAnalisi = await VociGruppoAsync(GruppoVociSpettanze.Analisi, ct);
        var vociEsterne = await VociGruppoAsync(GruppoVociSpettanze.AnalisiEsterne, ct);
        if (vociAnalisi.Count == 0) vociAnalisi = ["ANA", "ANE"];
        if (vociEsterne.Count == 0) vociEsterne = ["ANE"];

        var ricavi = consuntivo.Ricavi.Where(v => vociAnalisi.Contains(v.Voce) && v.Totale != 0m)
            .ToDictionary(v => v.Voce.Trim().ToUpperInvariant(), v => (v.Descrizione, v.Totale), StringComparer.OrdinalIgnoreCase);
        // Costi interni: area Laboratorio senza le fatture dei laboratori esterni (positivi).
        var costiInterni = -consuntivo.Costi.Where(v => !string.Equals(v.Voce, MotoreAnalisiInterneEsterne.VoceCostiEsterni, StringComparison.OrdinalIgnoreCase))
            .Sum(v => v.Valori.GetValueOrDefault("04"));

        var codiciVoci = ricavi.Keys.ToList();
        var vendite = (await _ctx.VociDocumentiVenditaAzw.AsNoTracking()
                .Where(v => v.DataDocumento >= dal && v.DataDocumento <= al && v.Voce != null && codiciVoci.Contains(v.Voce))
                .Select(v => new { v.Voce, v.DataDocumento, v.Importo, v.Descrizione }).ToListAsync(ct))
            .Select(v => new RigaVenditaAnalisi(v.Voce!.Trim().ToUpperInvariant(), v.DataDocumento, v.Importo, v.Descrizione)).ToList();

        var alPiuUno = al.AddDays(1);
        var costiEst = (await _ctx.RegistrazioniAnalitiche.AsNoTracking()
                .Where(r => r.Voce == MotoreAnalisiInterneEsterne.VoceCostiEsterni && r.DataRegistrazione >= dal && r.DataRegistrazione < alPiuUno)
                .GroupBy(r => new { r.CodiceControparte, r.RagioneSocialeControparte, r.DataRegistrazione.Year, r.DataRegistrazione.Month })
                .Select(g => new { g.Key.CodiceControparte, g.Key.RagioneSocialeControparte, g.Key.Year, g.Key.Month, Importo = g.Sum(x => x.Importo) })
                .ToListAsync(ct))
            .Select(c => new CostoFornitoreMese((c.CodiceControparte ?? "").Trim(), (c.RagioneSocialeControparte ?? "").Trim(), c.Year, c.Month, -c.Importo)).ToList();

        var quote = (await _ctx.QuoteEsterneControlli.AsNoTracking().Include(q => q.Laboratori).ToListAsync(ct))
            .Select(q => new PeriodoQuotaControllo(q.IdQuotaEsternaControllo, q.IdControlloArcLab, q.ValidaDal, q.ValidaAl, q.QuotaEsterna, q.PrezzoListino,
                q.Laboratori.GroupBy(l => l.IdLabEsternoArcLab).ToDictionary(g => g.Key, g => g.Sum(x => x.Quota)))).ToList();

        var righeAbbinamenti = await _ctx.LaboratoriEsterniFornitori.AsNoTracking().Where(a => a.Attivo).ToListAsync(ct);
        var vociDedicate = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in righeAbbinamenti.Where(a => !string.IsNullOrWhiteSpace(a.VociAzw)))
            foreach (var v in a.VociAzw!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                vociDedicate.TryAdd(v.ToUpperInvariant(), a.CodiceFornitoreAzw);
        var abbinamenti = righeAbbinamenti
            .Select(a => new AbbinamentoFornitore(a.IdLabEsternoArcLab, a.NomeLaboratorio, a.CodiceFornitoreAzw, a.NomeFornitore, a.DaVerificare)).ToList();

        // ArcLab: certificati da 18 mesi prima (le fatture arrivano dopo le analisi) e costo atteso del periodo.
        var certificati = await CertificatiAsync(dal.AddMonths(-18), alPiuUno, ct);
        var attesi = await CostiAttesiAsync(dal, al, ct);
        var nomiLab = (await LaboratoriArcLabAsync(ct)).ToDictionary(l => l.IdLab, l => l.Nome);

        return MotoreAnalisiInterneEsterne.Calcola(new DatiAnalisiInterneEsterne
        {
            Dal = dal, Al = al, RicaviVoci = ricavi, VociEsterneOggi = vociEsterne, Vendite = vendite, Certificati = certificati, Quote = quote,
            CostiInterni = costiInterni, CostiEsterni = costiEst, CostiAttesi = attesi, Abbinamenti = abbinamenti, NomiLaboratori = nomiLab,
            VociDedicate = vociDedicate
        });
    }

    public async Task<ModelloAnalisiInterneEsterne> ModelloAsync(DateTime dal, DateTime al, bool puoGestire, CancellationToken ct)
    {
        var r = await CalcolaAsync(dal, al, ct);
        var limite = DateTime.Today.AddDays(-90);
        var decadute = await _ctx.QuoteEsterneControlli.AsNoTracking().Include(q => q.Laboratori)
            .Where(q => q.Decaduta && q.ValidaAl >= limite).OrderByDescending(q => q.ValidaAl).ToListAsync(ct);
        var daVerificare = await _ctx.LaboratoriEsterniFornitori.CountAsync(a => a.Attivo && a.DaVerificare, ct);
        var (_, _, avviso) = await _consuntivi.StatoDatiAsync(ct);
        return new ModelloAnalisiInterneEsterne(r, decadute, daVerificare, await UltimoRicalcoloAsync(ct), avviso, puoGestire);
    }
}
