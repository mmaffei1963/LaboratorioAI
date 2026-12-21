using System.Text;
using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Direzione;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.Direzione;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 21/12/2026, approvato da Mirko («Costo e fatturato per operatore»): UNA SOLA VOLTA, alla pubblicazione:
/// 1) corrispondenze iniziali operatore ↔ voce e commesse AZW (<see cref="MotoreCostoFatturatoOperatori.Iniziali"/>), solo se la
///    tabella dir.OperatoriCosti è vuota;
/// 2) scheda «Consulenti» di «Clienti per servizio»: correzione dei nomi sbagliati (ANDREA = Massi Andrea, SIMONC = Simoncelli
///    Giulia (1995)) solo se la riga ha ancora il nome di prima, e inserimento delle commesse nuove (GSIMON, CARAND, GIOELE,
///    SABRIN, SCHERP) che non hanno ancora una riga.
/// Nessuna cancellazione; ogni riga inserita o cambiata va nell'audit con prima/dopo; la voce di riepilogo fa da segno «già fatto».
/// Gira in background 90 secondi dopo l'avvio (dopo i nomi iniziali dei consulenti). AZW non si tocca.
/// </summary>
public sealed class AggiornamentoOperatoriCosti : BackgroundService
{
    public const string AzioneRiepilogoOperatori = "direzione.operatoricosti.iniziali.riepilogo";
    public const string AzioneOperatore = "direzione.operatoricosti.salva";
    public const string AzioneRiepilogoConsulenti = "clienti.perservizio.consulenti.correzioni.riepilogo";
    public const string AzioneConsulenteNuovo = "clienti.perservizio.consulente.nuovo";
    public const string AzioneConsulenteModifica = "clienti.perservizio.consulente.modifica";
    private const string Utente = "Costo e fatturato per operatore (21/12/2026)";
    private static readonly TimeSpan AttesaDopoAvvio = TimeSpan.FromSeconds(90);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AggiornamentoOperatoriCosti> _log;

    public AggiornamentoOperatoriCosti(IServiceScopeFactory scopeFactory, ILogger<AggiornamentoOperatoriCosti> log)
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

            if (!await ctx.Audit.AsNoTracking().AnyAsync(a => a.Azione == AzioneRiepilogoOperatori, stop))
            {
                var testo = new StringBuilder();
                if (await ctx.OperatoriCosti.AnyAsync(stop))
                    testo.Append("La tabella ha già delle righe: nessun inserimento.");
                else
                {
                    var ora = DateTime.UtcNow;
                    var nuove = MotoreCostoFatturatoOperatori.Iniziali.Select(i => new OperatoreCosti
                    {
                        Nome = i.Nome, Tipo = i.Tipo, VoceCostoAzw = i.Voce, CommesseAzw = MotoreCostoFatturatoOperatori.TestoCommesse(i.Commesse),
                        Note = i.Note, NomeUtenteModifica = Utente, DataUltimaModifica = ora
                    }).ToList();
                    ctx.OperatoriCosti.AddRange(nuove);
                    await ctx.SaveChangesAsync(stop);
                    testo.Append($"{nuove.Count} persone inserite.");
                    foreach (var n in nuove)
                    {
                        await audit.RegistraAsync(AreaFunzionale.Direzione, AzioneOperatore, EsitoOperazione.Successo, "OperatoreCosti",
                            n.IdOperatoreCosti.ToString(),
                            new { Motivo = "Corrispondenze iniziali", Prima = (object?)null, Dopo = ServizioCostoFatturatoOperatori.Istantanea(n) }, stop);
                        testo.Append($"\n  {n.Nome} ({n.Tipo}): voce {n.VoceCostoAzw ?? "-"}, commesse {n.CommesseAzw ?? "-"}");
                    }
                }
                await audit.RegistraAsync(AreaFunzionale.Direzione, AzioneRiepilogoOperatori, EsitoOperazione.Successo, "OperatoreCosti", null,
                    new { Riepilogo = testo.ToString() }, stop);
                _log.LogWarning("Corrispondenze «Costo e fatturato per operatore» (una sola volta): {Riepilogo}", testo.ToString());
            }

            if (!await ctx.Audit.AsNoTracking().AnyAsync(a => a.Azione == AzioneRiepilogoConsulenti, stop))
            {
                var ora = DateTime.UtcNow;
                var tabella = await ctx.NomiConsulenti.ToListAsync(stop);
                var testo = new StringBuilder();
                var correzioni = NomiConsulenti.DaCorreggere(tabella);
                foreach (var (riga, c) in correzioni)
                {
                    var prima = new { riga.NomeDaMostrare, riga.NonConsulente, riga.Attivo };
                    riga.NomeDaMostrare = c.NomeDopo; riga.NomeUtenteModifica = Utente; riga.DataUltimaModifica = ora;
                    await ctx.SaveChangesAsync(stop);
                    await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneConsulenteModifica, EsitoOperazione.Successo, "NomeConsulente",
                        riga.IdNomeConsulente.ToString(),
                        new { Motivo = "Correzione dei nomi iniziali", Codice = riga.CodiceCommessaAzw, Prima = prima,
                              Dopo = new { riga.NomeDaMostrare, riga.NonConsulente, riga.Attivo } }, stop);
                    testo.Append($"\n  {riga.CodiceCommessaAzw}: «{c.NomePrima}» → «{c.NomeDopo}»");
                }
                var nuove = NomiConsulenti.DaInserire(tabella.Select(n => n.CodiceCommessaAzw)).Select(i => new NomeConsulente
                {
                    CodiceCommessaAzw = i.Codice, NomeDaMostrare = NomiConsulenti.NomePulito(i.Nome), NonConsulente = i.NonConsulente,
                    NomeUtenteModifica = Utente, DataUltimaModifica = ora
                }).ToList();
                ctx.NomiConsulenti.AddRange(nuove);
                await ctx.SaveChangesAsync(stop);
                foreach (var n in nuove)
                {
                    await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneConsulenteNuovo, EsitoOperazione.Successo, "NomeConsulente",
                        n.IdNomeConsulente.ToString(),
                        new { Motivo = "Commesse nuove dei consulenti", Codice = n.CodiceCommessaAzw, Prima = (object?)null,
                              Dopo = new { n.NomeDaMostrare, n.NonConsulente, n.Attivo } }, stop);
                    testo.Append($"\n  {n.CodiceCommessaAzw} → {n.NomeDaMostrare ?? "(nome AZW)"}{(n.NonConsulente ? " – non è un consulente" : "")}");
                }
                var riepilogo = $"{correzioni.Count} nomi corretti, {nuove.Count} inseriti." + testo;
                await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneRiepilogoConsulenti, EsitoOperazione.Successo, "NomeConsulente", null,
                    new { Riepilogo = riepilogo }, stop);
                _log.LogWarning("Nomi dei consulenti «Clienti per servizio», correzioni (una sola volta): {Riepilogo}", riepilogo);
                scope.ServiceProvider.GetRequiredService<ServizioClientiPerServizio>().Svuota();
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _log.LogError(ex, "Corrispondenze iniziali / correzione dei nomi dei consulenti non riuscite: riprovo al prossimo avvio.");
        }
    }
}
