using Dapper;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.Repository;
using Microsoft.Extensions.Logging;

namespace LaboratorioAI.Dati.ArcLab.Repository;

/// <inheritdoc cref="IRepositoryQualitaStrumenti" />
/// <remarks>
/// SOLA LETTURA su ArcLab (04/12/2026, sezione «Qualità», definizione claude/definizione-qualita-strumenti.md).
/// Tabelle: Apparecchiature, Strumenti, PianoInterventi, SchedeIntervento, [Attività], ProcMetodoAppar, ProceduraMetodo;
/// decodifiche Costruttore, Fornitori, CollocazioneReagenti, StatoAcquisto, Unitadimisura, Procedure, SigleProcedura,
/// mansione → Organico. Le decodifiche sono in LEFT JOIN: se una tabella di decodifica non si legge, si riprova senza
/// e la pagina lo segnala, così la scheda resta consultabile. Niente STRING_AGG/CONCAT_WS (versione di SQL Server).
/// I campi binari (firme, timbri, documenti delle procedure) non si leggono mai.
/// </remarks>
public class RepositoryQualitaStrumenti : IRepositoryQualitaStrumenti
{
    private readonly IFabbricaConnessioniArcLab _fabbrica;
    private readonly ILogger<RepositoryQualitaStrumenti> _log;

    public RepositoryQualitaStrumenti(IFabbricaConnessioniArcLab fabbrica, ILogger<RepositoryQualitaStrumenti> log)
    {
        _fabbrica = fabbrica;
        _log = log;
    }

    // ── Anagrafica ──────────────────────────────────────────────────────────────────────

    private const string SelectAnagraficaCompleta = """
        SELECT a.IdApparecchio, a.IdStrumento, LTRIM(RTRIM(ISNULL(s.NomeStrum, ''))) AS Nome, s.CodiceStrum AS CodiceStrumento,
               a.DenApp AS Denominazione, a.ModelloApp AS Modello, a.NSerieApp AS Seriale,
               c.NomeCos AS Costruttore, f.RagSocialeForn AS Fornitore, fa.RagSocialeForn AS Assistenza,
               LTRIM(RTRIM(ISNULL(col.CodColl + ' – ', '') + ISNULL(col.Collocazione, ''))) AS Collocazione,
               sa.StatoAcquisto AS StatoAcquisto,
               a.DataRicApp AS DataRicevimento, a.DataCollApp AS DataCollaudo, a.DataEsercizio,
               CAST(ISNULL(a.NonInUso, 0) AS bit) AS NonInUso,
               s.IstruzioneUso AS IstruzioniUso, s.Utilizzo, s.narchivio AS NumeroArchivio, a.Associato1, a.Associato2
        FROM Apparecchiature a
            LEFT JOIN Strumenti s             ON s.IdStrumento = a.IdStrumento
            LEFT JOIN Costruttore c           ON c.IdCostruttore = a.IdCostruttore
            LEFT JOIN Fornitori f             ON f.IdFornitore = a.IdFornitore
            LEFT JOIN Fornitori fa            ON fa.IdFornitore = a.IdAssistenza
            LEFT JOIN CollocazioneReagenti col ON col.IdCollocazione = s.IdCollocazione
            LEFT JOIN StatoAcquisto sa        ON sa.IdStatoAcquisto = a.IdStatoAcquisto
        """;

    /// <summary>Senza decodifiche: si usa se una tabella di decodifica non si legge.</summary>
    private const string SelectAnagraficaMinima = """
        SELECT a.IdApparecchio, a.IdStrumento, LTRIM(RTRIM(ISNULL(s.NomeStrum, ''))) AS Nome, s.CodiceStrum AS CodiceStrumento,
               a.DenApp AS Denominazione, a.ModelloApp AS Modello, a.NSerieApp AS Seriale,
               a.DataRicApp AS DataRicevimento, a.DataCollApp AS DataCollaudo, a.DataEsercizio,
               CAST(ISNULL(a.NonInUso, 0) AS bit) AS NonInUso,
               s.IstruzioneUso AS IstruzioniUso, s.Utilizzo, s.narchivio AS NumeroArchivio, a.Associato1, a.Associato2
        FROM Apparecchiature a
            LEFT JOIN Strumenti s ON s.IdStrumento = a.IdStrumento
        """;

    // ── Piani ───────────────────────────────────────────────────────────────────────────

    private sealed class RigaPiano
    {
        public int IdPianoInt { get; set; }
        public int IdApparecchio { get; set; }
        public string? CodPiano { get; set; }
        public string? NomePiano { get; set; }
        public int? IdAttivita { get; set; }
        public string? Attivita { get; set; }
        public double? LimiteInferiore { get; set; }
        public double? LimiteSuperiore { get; set; }
        public double? ValoreTeorico { get; set; }
        public double? ValoreImpostato { get; set; }
        public string? Unita { get; set; }
        public double? IncertezzaMaxAmmessa { get; set; }
        public double? Uf { get; set; }
        public int? FreqGiorni { get; set; }
        public int? FreqOre { get; set; }
        public int? FreqCampioni { get; set; }
        public string? FreqVaria { get; set; }
        public string? AzioneCorrettiva { get; set; }
        public string? ParteInteressata { get; set; }
        public string? Procedura { get; set; }
        public string? ProceduraRevisione { get; set; }
        public string? ProceduraLink { get; set; }
        public string? Resp1 { get; set; }
        public string? Resp2 { get; set; }
        public string? Resp3 { get; set; }
        public string? Nome1 { get; set; }
        public string? Nome2 { get; set; }
        public string? Nome3 { get; set; }
        public bool Attivo { get; set; }
        public DateTime? UltimaEsecuzione { get; set; }
        public int NumeroInterventi { get; set; }

        public PianoStrumento ToPiano()
        {
            // Responsabili: dalla mansione (Organico) o, se manca, dal nome scritto nel piano.
            var resp = new[] { Resp1 ?? Nome1, Resp2 ?? Nome2, Resp3 ?? Nome3 }
                .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase);
            return new PianoStrumento
            {
                IdPianoInt = IdPianoInt, IdApparecchio = IdApparecchio, CodPiano = CodPiano, NomePiano = NomePiano,
                IdAttivita = IdAttivita, Attivita = Attivita, LimiteInferiore = LimiteInferiore, LimiteSuperiore = LimiteSuperiore,
                ValoreTeorico = ValoreTeorico, ValoreImpostato = ValoreImpostato, Unita = Unita,
                IncertezzaMaxAmmessa = IncertezzaMaxAmmessa, Uf = Uf, FreqGiorni = FreqGiorni, FreqOre = FreqOre,
                FreqCampioni = FreqCampioni, FreqVaria = FreqVaria, AzioneCorrettiva = AzioneCorrettiva,
                ParteInteressata = ParteInteressata, Procedura = Procedura, ProceduraRevisione = ProceduraRevisione,
                ProceduraLink = ProceduraLink, Responsabili = string.Join(", ", resp) is { Length: > 0 } r ? r : null,
                Attivo = Attivo, UltimaEsecuzione = UltimaEsecuzione, NumeroInterventi = NumeroInterventi
            };
        }
    }

    private static string SqlPiani(bool completo, string filtro) => $"""
        SELECT p.IdPianoInt, p.IdApparecchio, p.CodPiano, p.NomePiano, p.[IdAttività] AS IdAttivita, att.[Attività] AS Attivita,
               CAST(p.LimInfInt AS float) AS LimiteInferiore, CAST(p.LimSupInt AS float) AS LimiteSuperiore,
               CAST(p.ValTeorico AS float) AS ValoreTeorico, CAST(p.ValImpostato AS float) AS ValoreImpostato,
               {(completo ? "u.UnitaMisura" : "CAST(NULL AS nvarchar(50))")} AS Unita,
               CAST(p.IncMaxAmmessa AS float) AS IncertezzaMaxAmmessa, CAST(p.UF AS float) AS Uf,
               p.FreqGiorni, p.FreqOre, p.FreqCampioni, p.FreqVaria,
               p.AzioneCorr AS AzioneCorrettiva, p.ParteInt AS ParteInteressata,
               {(completo ? "LTRIM(RTRIM(ISNULL(sp.SiglaProcedura + ' ', '') + ISNULL(pr.Procedura, '')))" : "CAST(NULL AS nvarchar(300))")} AS Procedura,
               {(completo ? "pr.CodiceRevisione" : "CAST(NULL AS nvarchar(50))")} AS ProceduraRevisione,
               {(completo ? "COALESCE(NULLIF(LTRIM(RTRIM(p.IperlinkProcedura)), ''), pr.Iperlink)" : "p.IperlinkProcedura")} AS ProceduraLink,
               {(completo ? ResponsabileSql("p.IdMansione1") : "CAST(NULL AS nvarchar(120))")} AS Resp1,
               {(completo ? ResponsabileSql("p.IdMansione2") : "CAST(NULL AS nvarchar(120))")} AS Resp2,
               {(completo ? ResponsabileSql("p.IdMansione3") : "CAST(NULL AS nvarchar(120))")} AS Resp3,
               p.Nome1, p.Nome2, p.Nome3,
               CAST(ISNULL(p.Attivo, 0) AS bit) AS Attivo,
               ui.Ultima AS UltimaEsecuzione, ISNULL(ui.N, 0) AS NumeroInterventi
        FROM PianoInterventi p
            LEFT JOIN [Attività] att ON att.[IdAttività] = p.[IdAttività]
            {(completo ? JoinDecodifichePiani : "")}
            LEFT JOIN (SELECT IdPianoInt, MAX(DataInt) AS Ultima, COUNT(*) AS N FROM SchedeIntervento GROUP BY IdPianoInt) ui
                ON ui.IdPianoInt = p.IdPianoInt
        {filtro}
        """;

    private const string JoinDecodifichePiani = """
        LEFT JOIN Unitadimisura u ON u.IdUnita = p.[IdUnità]
            LEFT JOIN Procedure pr ON pr.IdProcedura = p.IdProcedura
            LEFT JOIN SigleProcedura sp ON sp.IdSiglaProcedura = pr.IdSiglaProcedura
        """;

    private static string ResponsabileSql(string colonna) => $"""
        (SELECT TOP 1 LTRIM(RTRIM(ISNULL(o.CognomeOrg, '') + ' ' + ISNULL(o.NomeOrg, '')))
         FROM mansione m JOIN Organico o ON o.IdOrganico = m.IdOrganico WHERE m.IdMansione = {colonna})
        """;

    // ── Elenco ──────────────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<StrumentoElenco>> ElencoAsync(bool ancheNonInUso, DateTime oggi, CancellationToken ct = default, bool pianiCompleti = false)
    {
        using var cn = await _fabbrica.ApriAsync(ct);
        var filtroApp = ancheNonInUso ? "" : " WHERE ISNULL(a.NonInUso, 0) = 0";
        List<AnagraficaStrumento> app;
        try
        {
            app = (await cn.QueryAsync<AnagraficaStrumento>(new CommandDefinition(
                SelectAnagraficaCompleta + filtroApp, cancellationToken: ct))).ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Qualità strumenti: decodifiche non lette, elenco senza costruttore/fornitore/collocazione");
            app = (await cn.QueryAsync<AnagraficaStrumento>(new CommandDefinition(
                SelectAnagraficaMinima + filtroApp, cancellationToken: ct))).ToList();
        }

        // Piani attivi: per la pagina bastano senza decodifiche; per gli elenchi stampabili anche unità e operatori.
        var filtroPiani = $"WHERE ISNULL(p.Attivo, 0) = 1 AND p.[IdAttività] IN ({string.Join(",", AttivitaStrumenti.Tutte)})";
        IEnumerable<RigaPiano> righePiani;
        try
        {
            righePiani = await cn.QueryAsync<RigaPiano>(new CommandDefinition(SqlPiani(pianiCompleti, filtroPiani), cancellationToken: ct));
        }
        catch (Exception ex) when (pianiCompleti && ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Qualità strumenti: decodifiche dei piani non lette, elenco senza unità/operatori");
            righePiani = await cn.QueryAsync<RigaPiano>(new CommandDefinition(SqlPiani(false, filtroPiani), cancellationToken: ct));
        }
        var piani = righePiani.Select(r => r.ToPiano()).ToLookup(p => p.IdApparecchio);

        return app.Select(a =>
        {
            var pa = piani[a.IdApparecchio].ToList();
            var prossimo = pa.Where(p => p.Scadenza is not null).OrderBy(p => p.Scadenza).FirstOrDefault();
            return new StrumentoElenco
            {
                IdApparecchio = a.IdApparecchio, IdStrumento = a.IdStrumento, Nome = a.Nome, CodiceStrumento = a.CodiceStrumento,
                Denominazione = a.Denominazione, Modello = a.Modello, Seriale = a.Seriale, Costruttore = a.Costruttore,
                Fornitore = a.Fornitore, Collocazione = NullSeVuoto(a.Collocazione), DataEsercizio = a.DataEsercizio,
                DataRicevimento = a.DataRicevimento, DataCollaudo = a.DataCollaudo, NumeroIstruzioni = a.NumeroArchivio,
                Piani = pa.OrderBy(p => p.IdAttivita).ThenBy(p => p.NomePiano).ToList(),
                NonInUso = a.NonInUso, Gruppo = ClassificatoreStrumento.Classifica(a.Nome + " " + a.Denominazione),
                PianiAttivi = pa.Count, Stato = MotoreScadenzeStrumenti.StatoStrumento(pa, oggi),
                ProssimaScadenza = prossimo?.Scadenza, PianoProssimaScadenza = prossimo is null ? null : (prossimo.NomePiano ?? prossimo.Attivita),
                UltimaTaratura = pa.Where(p => AttivitaStrumenti.EUnaTaratura(p.IdAttivita)).Max(p => p.UltimaEsecuzione)
            };
        }).OrderBy(x => x.Nome, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.IdApparecchio).ToList();
    }

    // ── Scheda ──────────────────────────────────────────────────────────────────────────

    public async Task<SchedaStrumento?> SchedaAsync(int idApparecchio, CancellationToken ct = default)
    {
        using var cn = await _fabbrica.ApriAsync(ct);
        var avvisi = new List<string>();
        var par = new { Id = idApparecchio };
        const string dove = " WHERE a.IdApparecchio = @Id";

        AnagraficaStrumento? an;
        try
        {
            an = await cn.QueryFirstOrDefaultAsync<AnagraficaStrumento>(new CommandDefinition(SelectAnagraficaCompleta + dove, par, cancellationToken: ct));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Qualità strumenti: decodifiche dell'anagrafica non lette (apparecchio {Id})", idApparecchio);
            avvisi.Add("Costruttore, fornitore, assistenza, collocazione e stato acquisto non letti da ArcLab.");
            an = await cn.QueryFirstOrDefaultAsync<AnagraficaStrumento>(new CommandDefinition(SelectAnagraficaMinima + dove, par, cancellationToken: ct));
        }
        if (an is null) return null;
        an = an with { Collocazione = NullSeVuoto(an.Collocazione) };

        // Piani (tutti, attivi e non): prima con le decodifiche, poi senza.
        IReadOnlyList<PianoStrumento> piani = Array.Empty<PianoStrumento>();
        try
        {
            piani = (await cn.QueryAsync<RigaPiano>(new CommandDefinition(SqlPiani(true, "WHERE p.IdApparecchio = @Id"), par, cancellationToken: ct)))
                .Select(r => r.ToPiano()).ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Qualità strumenti: decodifiche dei piani non lette (apparecchio {Id})", idApparecchio);
            try
            {
                piani = (await cn.QueryAsync<RigaPiano>(new CommandDefinition(SqlPiani(false, "WHERE p.IdApparecchio = @Id"), par, cancellationToken: ct)))
                    .Select(r => r.ToPiano()).ToList();
                avvisi.Add("Unità di misura, procedure e responsabili dei piani non letti da ArcLab.");
            }
            catch (Exception ex2) when (ex2 is not OperationCanceledException)
            {
                _log.LogError(ex2, "Qualità strumenti: piani non letti (apparecchio {Id})", idApparecchio);
                avvisi.Add("Piani di intervento non letti da ArcLab.");
            }
        }

        var interventi = await SezioneAsync(avvisi, "Storico degli interventi", idApparecchio, () =>
            cn.QueryAsync<InterventoStrumento>(new CommandDefinition("""
                SELECT TOP 2000 si.IdSchedaInt, si.IdPianoInt, p.NomePiano, att.[Attività] AS Attivita, si.DataInt AS Data,
                       (SELECT TOP 1 LTRIM(RTRIM(ISNULL(o.CognomeOrg, '') + ' ' + ISNULL(o.NomeOrg, '')))
                        FROM mansione m JOIN Organico o ON o.IdOrganico = m.IdOrganico WHERE m.IdMansione = si.IdMansione) AS Operatore,
                       CAST(si.ValMis AS float) AS ValoreMisurato, si.Conforme, CAST(si.FattorediCorrezione AS float) AS FattoreCorrezione,
                       si.DataRientro, si.NotaScheda AS Note, si.Link
                FROM SchedeIntervento si
                    JOIN PianoInterventi p ON p.IdPianoInt = si.IdPianoInt
                    LEFT JOIN [Attività] att ON att.[IdAttività] = p.[IdAttività]
                WHERE p.IdApparecchio = @Id
                ORDER BY si.DataInt DESC, si.IdSchedaInt DESC
                """, par, cancellationToken: ct)));

        var metodi = await SezioneAsync(avvisi, "Metodi di prova collegati", idApparecchio, () =>
            cn.QueryAsync<MetodoStrumento>(new CommandDefinition("""
                SELECT DISTINCT pm.IdMetodoProcedura, sg.SiglaProcedura AS Sigla,
                       LTRIM(RTRIM(COALESCE(NULLIF(CONVERT(nvarchar(300), mt.DettagliMetodo), ''), CONVERT(nvarchar(300), par.NomeParametro),
                                            CONVERT(nvarchar(300), pm.Scopo), '')
                             + ISNULL(' — ' + NULLIF(CONVERT(nvarchar(300), mt.RifBiblio), ''), ''))) AS Metodo,
                       pm.CodiceRevisione, pm.DataRevisione, pm.Attivo
                FROM ProcMetodoAppar pma
                    JOIN ProceduraMetodo pm ON pm.IdMetodoProcedura = pma.IdProceduraMetodo
                    LEFT JOIN SigleProcedura sg ON sg.IdSiglaProcedura = pm.IdSiglaProcedura
                    LEFT JOIN Metodo mt ON mt.IdMetodo = pm.IdMetodi
                    LEFT JOIN Parametro par ON par.IdParametro = mt.IdParametro
                WHERE pma.IdApparecchiatura = @Id
                ORDER BY Sigla
                """, par, cancellationToken: ct)));

        // Collegamenti: questo apparecchio indica un altro con «Cod: n», o un altro indica questo.
        var uscenti = new[] { an.Associato1, an.Associato2 }.Select(MotoreScadenzeStrumenti.CodiceAssociato)
            .Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
        var candidati = await SezioneAsync(avvisi, "Apparecchiature collegate", idApparecchio, () =>
            cn.QueryAsync<RigaCollegamento>(new CommandDefinition("""
                SELECT a.IdApparecchio, LTRIM(RTRIM(ISNULL(s.NomeStrum, ''))) AS Nome, a.NSerieApp AS Seriale,
                       CAST(ISNULL(a.NonInUso, 0) AS bit) AS NonInUso, a.Associato1, a.Associato2
                FROM Apparecchiature a LEFT JOIN Strumenti s ON s.IdStrumento = a.IdStrumento
                WHERE a.IdApparecchio IN @Uscenti
                   OR a.Associato1 LIKE '%Cod:%' OR a.Associato2 LIKE '%Cod:%'
                """, new { Uscenti = uscenti.Count == 0 ? new List<int> { -1 } : uscenti }, cancellationToken: ct)));
        var collegamenti = new List<CollegamentoStrumento>();
        foreach (var c in candidati)
        {
            if (c.IdApparecchio == idApparecchio) continue;
            if (uscenti.Contains(c.IdApparecchio))
                collegamenti.Add(new CollegamentoStrumento(c.IdApparecchio, c.Nome, c.Seriale, c.NonInUso, "collegato a"));
            if (MotoreScadenzeStrumenti.CodiceAssociato(c.Associato1) == idApparecchio || MotoreScadenzeStrumenti.CodiceAssociato(c.Associato2) == idApparecchio)
                collegamenti.Add(new CollegamentoStrumento(c.IdApparecchio, c.Nome, c.Seriale, c.NonInUso, "collegato a questo"));
        }

        return new SchedaStrumento
        {
            Anagrafica = an,
            Gruppo = ClassificatoreStrumento.Classifica(an.Nome + " " + an.Denominazione),
            Piani = piani.OrderByDescending(p => p.Attivo).ThenBy(p => p.IdAttivita).ThenBy(p => p.NomePiano).ToList(),
            Interventi = interventi,
            Metodi = metodi,
            Collegamenti = collegamenti.OrderBy(c => c.Verso).ThenBy(c => c.Nome).ToList(),
            Avvisi = avvisi
        };
    }

    private sealed class RigaCollegamento
    {
        public int IdApparecchio { get; set; }
        public string Nome { get; set; } = "";
        public string? Seriale { get; set; }
        public bool NonInUso { get; set; }
        public string? Associato1 { get; set; }
        public string? Associato2 { get; set; }
    }

    /// <summary>Legge una sezione della scheda; se non riesce la lascia vuota e lo dice negli avvisi.</summary>
    private async Task<IReadOnlyList<T>> SezioneAsync<T>(List<string> avvisi, string nome, int id, Func<Task<IEnumerable<T>>> leggi)
    {
        try { return (await leggi()).ToList(); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Qualità strumenti: sezione «{Sezione}» non letta (apparecchio {Id})", nome, id);
            avvisi.Add($"{nome}: non letto da ArcLab.");
            return Array.Empty<T>();
        }
    }

    private static string? NullSeVuoto(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
