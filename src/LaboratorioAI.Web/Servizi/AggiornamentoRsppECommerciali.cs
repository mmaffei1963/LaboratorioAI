using System.Text;
using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 21/12/2026, approvato da Mirko (richieste di Laura e Selene): UNA SOLA VOLTA, alla pubblicazione, per «Clienti per servizio»:
/// 1) abbinamenti per la nuova macrocategoria «RSPP esterno» (regole in <see cref="AggiornamentoRspp"/>): si cambiano solo le
///    righe ancora com'erano, si aggiungono quelle che mancano, nessuna cancellazione, audit prima/dopo;
/// 2) nomi iniziali dei commerciali (<see cref="Commerciali.Iniziali"/>): si inseriscono solo i codici che non hanno ancora una riga.
/// Ognuna ha la sua voce d'audit di riepilogo, che fa da segno «già fatto». Gira in background 75 secondi dopo l'avvio
/// (dopo Piscine). AZW e ArcLab non si toccano.
/// </summary>
public sealed class AggiornamentoRsppECommerciali : BackgroundService
{
    public const string AzioneRiepilogoRspp = "clienti.perservizio.abbinamenti.rspp.riepilogo";
    public const string AzioneRiepilogoCommerciali = "clienti.perservizio.commerciali.iniziali.riepilogo";
    public const string AzioneCommercialeNuovo = "clienti.perservizio.commerciale.nuovo";
    private const string Utente = "Aggiornamento RSPP esterno e commerciali (21/12/2026)";
    private static readonly TimeSpan AttesaDopoAvvio = TimeSpan.FromSeconds(75);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AggiornamentoRsppECommerciali> _log;

    public AggiornamentoRsppECommerciali(IServiceScopeFactory scopeFactory, ILogger<AggiornamentoRsppECommerciali> log)
    {
        _scopeFactory = scopeFactory; _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        try
        {
            await Task.Delay(AttesaDopoAvvio, stop);
            using var scope = _scopeFactory.CreateScope();
            var ctx = scope.ServiceProvider.GetRequiredService<ContestoLaboratorioAI>();
            var audit = scope.ServiceProvider.GetRequiredService<IServizioAudit>();

            if (!await ctx.Audit.AsNoTracking().AnyAsync(a => a.Azione == AzioneRiepilogoRspp, stop))
            {
                var testo = await AggiornamentoAbbinamentiPiscine.ApplicaPianoAsync(ctx, audit, AggiornamentoRspp.Calcola,
                    "Nuova macrocategoria RSPP esterno", Utente, "tabella vuota: nessuna modifica (i valori iniziali hanno già RSPP esterno).", stop);
                await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneRiepilogoRspp, EsitoOperazione.Successo, "AbbinamentoMacrocategoria", null,
                    new { Riepilogo = testo }, stop);
                _log.LogWarning("Abbinamenti «Clienti per servizio» per la macrocategoria RSPP esterno (una sola volta): {Riepilogo}", testo);
            }

            if (!await ctx.Audit.AsNoTracking().AnyAsync(a => a.Azione == AzioneRiepilogoCommerciali, stop))
            {
                var presenti = await ctx.NomiCommerciali.AsNoTracking().Select(n => n.CodiceVenditore).ToListAsync(stop);
                var ora = DateTime.UtcNow;
                var nuove = Commerciali.DaInserire(presenti).Select(i => new NomeCommerciale
                {
                    CodiceVenditore = i.Codice, NomeDaMostrare = i.Nome, NomeUtenteModifica = Utente, DataUltimaModifica = ora
                }).ToList();
                ctx.NomiCommerciali.AddRange(nuove);
                await ctx.SaveChangesAsync(stop);
                var testo = new StringBuilder($"{nuove.Count} nomi inseriti, {Commerciali.Iniziali.Count - nuove.Count} già presenti (non toccati).");
                foreach (var n in nuove)
                {
                    await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneCommercialeNuovo, EsitoOperazione.Successo, "NomeCommerciale",
                        n.IdNomeCommerciale.ToString(),
                        new { Motivo = "Nomi iniziali dei commerciali", Codice = n.CodiceVenditore, Prima = (object?)null, Dopo = new { n.NomeDaMostrare, n.Attivo } }, stop);
                    testo.Append($"\n  {n.CodiceVenditore} → {n.NomeDaMostrare}");
                }
                await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneRiepilogoCommerciali, EsitoOperazione.Successo, "NomeCommerciale", null,
                    new { Riepilogo = testo.ToString() }, stop);
                _log.LogWarning("Nomi dei commerciali «Clienti per servizio» (una sola volta): {Riepilogo}", testo.ToString());
            }
            scope.ServiceProvider.GetRequiredService<ServizioClientiPerServizio>().Svuota();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _log.LogError(ex, "Aggiornamento RSPP esterno / nomi dei commerciali non riuscito: riprovo al prossimo avvio.");
        }
    }
}
