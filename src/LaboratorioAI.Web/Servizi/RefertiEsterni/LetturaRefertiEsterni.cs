using Microsoft.Extensions.Options;

namespace LaboratorioAI.Web.Servizi.RefertiEsterni;

/// <summary>
/// 29/12/2026 (referti esterni): legge le email dei laboratori esterni a intervalli.
/// Ogni <see cref="OpzioniRefertiEsterni.IntervalloMinuti"/> minuti dalle 7 alle 20, dal lunedì al sabato; una volta l'ora negli
/// altri momenti. Tappa 1: solo la cartella di prova in sviluppo (Origine = «Cartella»). La casella condivisa con
/// Microsoft Graph arriva con la tappa 4; con Origine = «Spento» (predefinito) non fa niente.
/// </summary>
public sealed class LetturaRefertiEsterni : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly OpzioniRefertiEsterni _opzioni;
    private readonly IWebHostEnvironment _ambiente;
    private readonly ILogger<LetturaRefertiEsterni> _log;

    public LetturaRefertiEsterni(IServiceScopeFactory scopeFactory, IOptions<OpzioniRefertiEsterni> opzioni,
        IWebHostEnvironment ambiente, ILogger<LetturaRefertiEsterni> log)
    {
        _scopeFactory = scopeFactory; _opzioni = opzioni.Value; _ambiente = ambiente; _log = log;
    }

    /// <summary>Attesa fino al prossimo giro: intervallo nelle ore di lavoro, un'ora fuori.</summary>
    public static TimeSpan Attesa(DateTime oraLocale, int intervalloMinuti)
    {
        var lavoro = oraLocale.DayOfWeek != DayOfWeek.Sunday && oraLocale.Hour >= 7 && oraLocale.Hour < 20;
        return lavoro ? TimeSpan.FromMinutes(Math.Clamp(intervalloMinuti, 5, 120)) : TimeSpan.FromHours(1);
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (_opzioni.DaCartella && _ambiente.IsProduction())
        {
            _log.LogWarning("Referti esterni: la lettura da cartella non si usa in produzione; lettura spenta.");
            return;
        }
        if (!_opzioni.DaCartella)
        {
            if (_opzioni.DaCasella)
                _log.LogWarning("Referti esterni: la lettura dalla casella (Microsoft Graph) non è ancora disponibile (tappa 4).");
            return;
        }
        _log.LogInformation("Referti esterni: lettura dalla cartella di prova ogni {Minuti} minuti.", _opzioni.IntervalloMinuti);
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(45), ct);   // lascia finire l'avvio (migrazioni)
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var servizio = scope.ServiceProvider.GetRequiredService<ServizioRefertiEsterni>();
                    var esito = await servizio.LeggiCartellaAsync(ct);
                    if (esito.Nuove > 0 || esito.Errori > 0)
                        _log.LogInformation("Referti esterni: {Nuove} email nuove, {Referti} referti, {Errori} errori.",
                            esito.Nuove, esito.Referti, esito.Errori);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _log.LogError(ex, "Referti esterni: giro di lettura non riuscito.");
                }
                await Task.Delay(Attesa(DateTime.Now, _opzioni.IntervalloMinuti), ct);
            }
        }
        catch (OperationCanceledException) { /* l'applicazione si ferma */ }
    }
}
