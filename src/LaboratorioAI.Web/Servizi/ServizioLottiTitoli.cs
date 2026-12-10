using LaboratorioAI.Core.Entita;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Controlla ogni minuto gli invii «a lotti» all'AI per i titoli dei controlli per il cliente (10/12/2026). Anthropic risponde
/// entro 24 ore: quando un invio è finito, le proposte si salvano (mai confermate). Un invio fermo da oltre 3 giorni passa a «Errore».
/// </summary>
public sealed class ServizioLottiTitoli : BackgroundService
{
    private static readonly TimeSpan Intervallo = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Abbandonato = TimeSpan.FromDays(3);

    private readonly IServiceProvider _servizi;
    private readonly ILogger<ServizioLottiTitoli> _log;

    public ServizioLottiTitoli(IServiceProvider servizi, ILogger<ServizioLottiTitoli> log)
    {
        _servizi = servizi; _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), ct);
        while (!ct.IsCancellationRequested)
        {
            try { await GiroAsync(ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "Titoli per il cliente: controllo degli invii all'AI non riuscito.");
            }
            await Task.Delay(Intervallo, ct);
        }
    }

    private async Task GiroAsync(CancellationToken ct)
    {
        using var ambito = _servizi.CreateScope();
        var ctx = ambito.ServiceProvider.GetRequiredService<ContestoLaboratorioAI>();
        var inCorso = await ctx.GenerazioniTitoli.Where(g => g.Stato == StatoGenerazioneTitoli.InCorso).ToListAsync(ct);
        if (inCorso.Count == 0) return;
        var servizio = ambito.ServiceProvider.GetRequiredService<ServizioTitoliCliente>();
        foreach (var g in inCorso)
        {
            if (DateTime.UtcNow - g.DataInvio > Abbandonato)
            {
                g.Stato = StatoGenerazioneTitoli.Errore;
                g.Esito = "Nessuna risposta da Anthropic entro 3 giorni: rilanciare l'invio.";
                await ctx.SaveChangesAsync(ct);
                continue;
            }
            try { await servizio.ControllaAsync(g, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogWarning(ex, "Invio titoli {Id}: controllo non riuscito, riprovo al prossimo giro.", g.IdGenerazione);
            }
        }
    }
}
