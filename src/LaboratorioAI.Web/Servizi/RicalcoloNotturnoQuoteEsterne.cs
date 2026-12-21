using LaboratorioAI.Core.Provvigioni;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 21/12/2026 (Mirko, «Analisi interne ed esterne»): ricalcola ogni notte le quote esterne dei controlli ArcLab (alle 03:15, quando
/// l'app è sveglia per l'agente ACCREDIA). All'avvio: abbinamenti iniziali laboratori ↔ fornitori (una sola volta, se la tabella è
/// vuota) e recupero del ricalcolo se quello di oggi manca. ArcLab in sola lettura.
/// Definizione: docs/definizioni/definizione-analisi-interne-esterne.md
/// </summary>
public sealed class RicalcoloNotturnoQuoteEsterne : BackgroundService
{
    public const string Utente = "Ricalcolo notturno quote esterne";
    private static readonly TimeSpan Ora = new(3, 15, 0);
    private static readonly TimeSpan AttesaDopoAvvio = TimeSpan.FromSeconds(100);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RicalcoloNotturnoQuoteEsterne> _log;

    public RicalcoloNotturnoQuoteEsterne(IServiceScopeFactory scopeFactory, ILogger<RicalcoloNotturnoQuoteEsterne> log)
    {
        _scopeFactory = scopeFactory; _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        try
        {
            await Task.Delay(AttesaDopoAvvio, stop);
            await AllAvvioAsync(stop);
            while (!stop.IsCancellationRequested)
            {
                var prossima = RegoleImportazioneNotturna.ProssimaEsecuzione(DateTime.Now, Ora);
                await Task.Delay(prossima - DateTime.Now, stop);
                await RicalcolaAsync("notte", stop);
            }
        }
        catch (OperationCanceledException) { /* l'applicazione si ferma */ }
        catch (Exception ex) { _log.LogError(ex, "Quote esterne: errore nel pianificatore."); }
    }

    private async Task AllAvvioAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var servizio = scope.ServiceProvider.GetRequiredService<ServizioAnalisiInterneEsterne>();
            var iniziali = await servizio.AbbinamentiInizialiAsync("Abbinamenti iniziali per nome (21/12/2026)", ct);
            if (iniziali is not null) _log.LogWarning("Abbinamenti laboratori esterni ↔ fornitori AZW (una sola volta): {Riepilogo}", iniziali);

            var ultimo = await servizio.UltimoRicalcoloAsync(ct);
            var ultimoLocale = ultimo is DateTime u ? DateTime.SpecifyKind(u, DateTimeKind.Utc).ToLocalTime() : (DateTime?)null;
            // Il primo ricalcolo (tabella vuota) si fa subito; poi solo se quello di oggi manca.
            if (ultimoLocale is null || RegoleImportazioneNotturna.ServeRecupero(DateTime.Now, Ora, ultimoLocale))
                await RicalcolaAsync("recupero all'avvio", ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "Quote esterne: operazioni all'avvio non riuscite.");
        }
    }

    private async Task RicalcolaAsync(string chi, CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var servizio = scope.ServiceProvider.GetRequiredService<ServizioAnalisiInterneEsterne>();
            var esito = await servizio.RicalcolaQuoteAsync(Utente, null, ct);
            _log.LogInformation("Quote esterne ({Chi}): {Esito}", chi, esito.ToString());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "Quote esterne ({Chi}): ricalcolo non riuscito, riprovo la prossima notte.", chi);
        }
    }
}
