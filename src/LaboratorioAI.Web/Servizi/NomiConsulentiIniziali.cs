using System.Text;
using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 19/12/2026, autorizzato da Mirko: inserisce UNA SOLA VOLTA, dopo la migrazione NomiConsulenti, i nomi da mostrare delle
/// commesse AZW dati da Mirko (<see cref="NomiConsulenti.Iniziali"/>). Poi si cambiano dalla scheda «Consulenti».
/// - si inseriscono solo le commesse che non hanno ancora una riga; nessuna modifica, nessuna cancellazione;
/// - ogni riga inserita va nell'audit; riepilogo nel log e nell'audit (la voce del riepilogo fa da segno «già fatto»).
/// Gira in background 60 secondi dopo l'avvio. AZW non si tocca.
/// </summary>
public sealed class NomiConsulentiIniziali : BackgroundService
{
    public const string AzioneRiepilogo = "clienti.perservizio.consulenti.iniziali.riepilogo";
    public const string AzioneNuovo = "clienti.perservizio.consulente.nuovo";
    private const string Utente = "Nomi consulenti iniziali (19/12/2026)";
    private static readonly TimeSpan AttesaDopoAvvio = TimeSpan.FromSeconds(60);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NomiConsulentiIniziali> _log;

    public NomiConsulentiIniziali(IServiceScopeFactory scopeFactory, ILogger<NomiConsulentiIniziali> log)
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
            if (await ctx.Audit.AsNoTracking().AnyAsync(a => a.Azione == AzioneRiepilogo, stop)) return;   // già fatto
            var audit = scope.ServiceProvider.GetRequiredService<IServizioAudit>();

            var presenti = await ctx.NomiConsulenti.AsNoTracking().Select(n => n.CodiceCommessaAzw).ToListAsync(stop);
            var ora = DateTime.UtcNow;
            var nuove = NomiConsulenti.DaInserire(presenti).Select(i => new NomeConsulente
            {
                CodiceCommessaAzw = i.Codice, NomeDaMostrare = NomiConsulenti.NomePulito(i.Nome), NonConsulente = i.NonConsulente,
                NomeUtenteModifica = Utente, DataUltimaModifica = ora
            }).ToList();
            ctx.NomiConsulenti.AddRange(nuove);
            await ctx.SaveChangesAsync(stop);

            var testo = new StringBuilder($"{nuove.Count} nomi inseriti, {NomiConsulenti.Iniziali.Count - nuove.Count} già presenti (non toccati).");
            foreach (var n in nuove)
            {
                await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneNuovo, EsitoOperazione.Successo, "NomeConsulente",
                    n.IdNomeConsulente.ToString(),
                    new { Motivo = "Nomi iniziali dei consulenti", Codice = n.CodiceCommessaAzw, Prima = (object?)null,
                          Dopo = new { n.NomeDaMostrare, n.NonConsulente, n.Attivo } }, stop);
                testo.Append($"\n  {n.CodiceCommessaAzw} → {n.NomeDaMostrare ?? "(nome AZW)"}{(n.NonConsulente ? " – non è un consulente" : "")}");
            }
            await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneRiepilogo, EsitoOperazione.Successo, "NomeConsulente", null,
                new { Riepilogo = testo.ToString() }, stop);
            _log.LogWarning("Nomi dei consulenti «Clienti per servizio» (una sola volta): {Riepilogo}", testo.ToString());
            scope.ServiceProvider.GetRequiredService<ServizioClientiPerServizio>().Svuota();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _log.LogError(ex, "Inserimento dei nomi iniziali dei consulenti non riuscito: riprovo al prossimo avvio.");
        }
    }
}
