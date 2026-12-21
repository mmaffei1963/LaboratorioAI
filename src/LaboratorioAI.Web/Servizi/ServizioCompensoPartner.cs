using Dapper;
using LaboratorioAI.Core.Direzione;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Provvigioni;
using LaboratorioAI.Dati.ArcLab;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>Riga di fattura AZW da mostrare nel dettaglio (voce, descrizione, importo).</summary>
public sealed record RigaPrestazionePartner(string ChiaveFattura, int NumeroRiga, string? Voce, string Descrizione, decimal Importo);

/// <summary>
/// 21/12/2026 (definizione-compenso-hse.md): dati per il compenso al partner (HSE). Fatture, incassi, note di credito e righe
/// vengono dall'importazione notturna di AZW già presente in LaboratorioAI; la prima commessa del cliente da ArcLab (SOLA LETTURA).
/// Il calcolo è in <see cref="MotoreCompensoPartner"/>.
/// </summary>
public class ServizioCompensoPartner
{
    public const string CodiceHse = "HSE";
    public const string ChiaveInizioCollaborazione = "CompensoHse.InizioCollaborazione";
    public const string ChiavePercentuale = "CompensoHse.PercentualePredefinita";
    public static readonly DateOnly InizioPredefinito = new(2026, 1, 1);

    private readonly ContestoLaboratorioAI _ctx;
    private readonly IFabbricaConnessioniArcLab _arclab;
    private readonly ILogger<ServizioCompensoPartner> _log;

    public ServizioCompensoPartner(ContestoLaboratorioAI ctx, IFabbricaConnessioniArcLab arclab, ILogger<ServizioCompensoPartner> log)
    {
        _ctx = ctx; _arclab = arclab; _log = log;
    }

    public async Task<(DateOnly Inizio, decimal Percentuale)> ImpostazioniAsync(CancellationToken ct)
    {
        var cfg = await _ctx.Configurazioni.AsNoTracking()
            .Where(c => c.Chiave == ChiaveInizioCollaborazione || c.Chiave == ChiavePercentuale)
            .ToDictionaryAsync(c => c.Chiave, c => c.Valore, ct);
        var inizio = cfg.TryGetValue(ChiaveInizioCollaborazione, out var s)
                     && DateOnly.TryParseExact(s?.Trim(), ["dd/MM/yyyy", "yyyy-MM-dd"], out var d) ? d : InizioPredefinito;
        var perc = cfg.TryGetValue(ChiavePercentuale, out var p)
                   && decimal.TryParse(p?.Replace(',', '.'), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var v)
                   && v >= 0 && v <= 100 ? v : 15m;
        return (inizio, perc);
    }

    public async Task<List<EccezioneCompensoPartner>> EccezioniAsync(string codice, CancellationToken ct) =>
        await _ctx.EccezioniCompensoPartner.AsNoTracking().Where(e => e.CodiceVenditore == codice && e.Attiva).ToListAsync(ct);

    public async Task<List<PagamentoCompensoPartner>> PagamentiAsync(string codice, CancellationToken ct) =>
        await _ctx.PagamentiCompensoPartner.AsNoTracking().Where(p => p.CodiceVenditore == codice)
            .OrderByDescending(p => p.DataDal).ThenByDescending(p => p.IdPagamentoCompensoPartner).ToListAsync(ct);

    public async Task<DateTime?> UltimaImportazioneAzwAsync(CancellationToken ct) =>
        await _ctx.ImportazioniAzw.AsNoTracking().Where(i => i.Riuscita).OrderByDescending(i => i.DataOra)
            .Select(i => (DateTime?)i.DataOra).FirstOrDefaultAsync(ct);

    public async Task<RisultatoCompensoPartner> CalcolaAsync(string codice, ParametriCompensoPartner p, CancellationToken ct)
    {
        var clienti = await _ctx.AzwClienti.AsNoTracking().Where(c => c.CodiceVenditore == codice)
            .Select(c => new { c.CodiceCliente, c.RagioneSociale }).ToListAsync(ct);
        var codici = clienti.Select(c => c.CodiceCliente).ToList();

        var fatture = await _ctx.AzwFatture.AsNoTracking().Where(f => codici.Contains(f.CodiceCliente))
            .Select(f => new { f.Chiave, f.CodiceCliente, f.DataFattura, f.NettoTotale, f.Lordo, f.LordoStimato }).ToListAsync(ct);
        var chiavi = fatture.Select(f => f.Chiave).ToList();
        var incassi = await _ctx.AzwIncassi.AsNoTracking().Where(i => chiavi.Contains(i.ChiaveFattura))
            .Select(i => new { i.ChiaveFattura, i.DataIncasso, i.ImportoLordo }).ToListAsync(ct);
        var note = await _ctx.AzwNoteCredito.AsNoTracking().Where(n => codici.Contains(n.CodiceCliente))
            .Select(n => new { n.CodiceCliente, n.Riferimento, n.Data, n.NettoTotale }).ToListAsync(ct);
        var eccezioni = await EccezioniAsync(codice, ct);

        // Prima attività: prima fattura AZW (dal 2017) o prima commessa ArcLab, la più vecchia.
        var primaFattura = fatture.GroupBy(f => f.CodiceCliente).ToDictionary(g => g.Key, g => DateOnly.FromDateTime(g.Min(f => f.DataFattura)));
        var primaCommessa = await PrimeCommesseArcLabAsync(codici, ct);
        DateOnly? Prima(string cod)
        {
            DateOnly? a = primaFattura.TryGetValue(cod, out var x) ? x : null;
            DateOnly? b = primaCommessa.TryGetValue(cod, out var y) ? y : null;
            return a is null ? b : b is null ? a : (a < b ? a : b);
        }

        return MotoreCompensoPartner.Calcola(p,
            clienti.Select(c => new ClientePartner(c.CodiceCliente, c.RagioneSociale, Prima(c.CodiceCliente))),
            fatture.Select(f => new FatturaPartner(f.Chiave, f.CodiceCliente, NumeroFattura(f.Chiave), DateOnly.FromDateTime(f.DataFattura), f.NettoTotale, f.Lordo, f.LordoStimato)),
            incassi.Select(i => new IncassoPartner(i.ChiaveFattura, DateOnly.FromDateTime(i.DataIncasso), i.ImportoLordo)),
            note.Select(n => new NotaPartner(n.CodiceCliente, n.Riferimento, DateOnly.FromDateTime(n.Data), n.NettoTotale)),
            eccezioni.Select(e => new EccezionePartner(e.CodiceCliente, e.Tipo, e.DataDal, e.Motivo)));
    }

    /// <summary>«CODCF|anno|numero» → «numero/anno».</summary>
    public static string NumeroFattura(string chiave)
    {
        var parti = chiave.Split('|');
        return parti.Length == 3 ? $"{parti[2]}/{parti[1]}" : chiave;
    }

    /// <summary>Righe delle fatture (voce, descrizione, importo), solo quelle con importo.</summary>
    public async Task<ILookup<string, RigaPrestazionePartner>> RighePrestazioniAsync(IEnumerable<string> chiaviFatture, CancellationToken ct)
    {
        var chiavi = chiaviFatture.Distinct().ToList();
        if (chiavi.Count == 0) return Array.Empty<RigaPrestazionePartner>().ToLookup(r => r.ChiaveFattura);
        var codici = chiavi.Select(k => k.Split('|')[0]).Distinct().ToList();
        var anni = chiavi.Select(k => int.TryParse(k.Split('|').ElementAtOrDefault(1), out var a) ? a : 0).Distinct().ToList();
        var righe = await _ctx.VociDocumentiVenditaAzw.AsNoTracking()
            .Where(v => v.TipoDocumento == VociDocumentiVendita.Fattura && codici.Contains(v.CodiceCliente) && anni.Contains(v.AnnoDocumento) && v.Importo != 0)
            .Select(v => new { v.CodiceCliente, v.AnnoDocumento, v.NumeroDocumento, v.NumeroRiga, v.Voce, v.Descrizione, v.Importo })
            .ToListAsync(ct);
        var insieme = chiavi.ToHashSet(StringComparer.Ordinal);
        return righe.Select(v => new RigaPrestazionePartner($"{v.CodiceCliente}|{v.AnnoDocumento}|{v.NumeroDocumento}", v.NumeroRiga, v.Voce, v.Descrizione, v.Importo))
            .Where(r => insieme.Contains(r.ChiaveFattura)).OrderBy(r => r.NumeroRiga).ToLookup(r => r.ChiaveFattura, StringComparer.Ordinal);
    }

    /// <summary>Prima commessa ArcLab per codice contabile del cliente. SOLA LETTURA; se ArcLab non risponde, vuoto.</summary>
    private async Task<Dictionary<string, DateOnly>> PrimeCommesseArcLabAsync(List<string> codici, CancellationToken ct)
    {
        if (codici.Count == 0) return new();
        const string sql = """
            SELECT LEFT(LTRIM(RTRIM(CAST(cl.CODContabilita AS varchar(50)))), 20) AS Codice, MIN(cm.DataCommessa) AS Prima
            FROM dbo.Clienti cl
                JOIN dbo.Insediamento i     ON i.IDCliente = cl.IDCliente
                JOIN dbo.ContattoCliente cc ON cc.IDInsediamento = i.IDInsediamento
                JOIN dbo.commessa cm        ON cm.IDContatto = cc.IDContatto
            WHERE LTRIM(RTRIM(CAST(cl.CODContabilita AS varchar(50)))) IN (SELECT value FROM STRING_SPLIT(@Codici, ','))
              AND cm.DataCommessa IS NOT NULL
            GROUP BY LEFT(LTRIM(RTRIM(CAST(cl.CODContabilita AS varchar(50)))), 20)
            """;
        try
        {
            using var cn = await _arclab.ApriAsync(ct);
            var righe = await cn.QueryAsync<(string Codice, DateTime Prima)>(new CommandDefinition(sql, new { Codici = string.Join(',', codici) }, cancellationToken: ct, commandTimeout: 120));
            return righe.GroupBy(r => r.Codice).ToDictionary(g => g.Key, g => DateOnly.FromDateTime(g.Min(r => r.Prima)));
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Compenso HSE: ArcLab non raggiungibile, prima attività solo dalle fatture AZW.");
            return new();
        }
    }
}
