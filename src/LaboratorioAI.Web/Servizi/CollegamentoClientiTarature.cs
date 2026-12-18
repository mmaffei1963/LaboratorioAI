using System.Text;
using LaboratorioAI.Core.ClientiPortale;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Core.Tarature;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 18/12/2026, autorizzato da Mirko: collega UNA SOLA VOLTA al cliente ArcLab le tarature salvate solo col nome del cliente
/// (la vecchia casella perdeva il cliente quando la ragione sociale ArcLab finiva con spazi: 38 tarature in produzione).
/// - Solo tarature attive con Committente e senza IdClienteArcLab (escluso il generico «Cliente» dei rapporti vecchi).
/// - Solo se il nome senza spazi corrisponde a UN solo cliente ArcLab (ClientiTarature.Collega).
/// - Si scrivono solo IdClienteArcLab e, se univoca e non già indicata, IdInsediamentoArcLab: risultati, date, firme, nomi
///   stampati nei rapporti (Committente, Insediamento) restano come sono.
/// - Ogni collegamento va nell'audit (prima/dopo); il riepilogo (collegate e non collegate) nel log e nell'audit.
/// - «Una sola volta»: la voce d'audit del riepilogo fa da segno; se ArcLab non risponde non la scrive e riprova al prossimo avvio.
/// Gira in background 60 secondi dopo l'avvio, per non rallentare la partenza.
/// 18/12/2026 (poi), autorizzato da Mirko: stesse regole per le Ricette (Nutrizionale) salvate solo col nome del committente
/// (7 collegabili in produzione); le ricette non hanno la sede. Segno «già fatto» separato («ricette.collega-clienti.riepilogo»).
/// </summary>
public sealed class CollegamentoClientiTarature : BackgroundService
{
    public const string AzioneRiepilogo = "tarature.collega-clienti.riepilogo";
    public const string AzioneCollegamento = "tarature.collega-cliente";
    public const string AzioneRiepilogoRicette = "ricette.collega-clienti.riepilogo";
    public const string AzioneCollegamentoRicetta = "ricette.collega-cliente";
    private static readonly TimeSpan AttesaDopoAvvio = TimeSpan.FromSeconds(60);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CollegamentoClientiTarature> _log;

    public CollegamentoClientiTarature(IServiceScopeFactory scopeFactory, ILogger<CollegamentoClientiTarature> log)
    {
        _scopeFactory = scopeFactory; _log = log;
    }

    /// <summary>Una taratura da collegare, uguale per i quattro moduli.</summary>
    private sealed record Riga(string Modulo, string TipoEntita, int Id, string Committente, int? IdInsediamento, Action<int, int?> Imposta);

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        try
        {
            await Task.Delay(AttesaDopoAvvio, stop);
            using var scope = _scopeFactory.CreateScope();
            var ctx = scope.ServiceProvider.GetRequiredService<ContestoLaboratorioAI>();
            var arclab = scope.ServiceProvider.GetRequiredService<IRepositoryClientiPortale>();
            var audit = scope.ServiceProvider.GetRequiredService<IServizioAudit>();
            if (!await ctx.Audit.AsNoTracking().AnyAsync(a => a.Azione == AzioneRiepilogo, stop))           // tarature: non ancora fatto
                await EseguiAsync(ctx, arclab, audit, stop);
            if (!await ctx.Audit.AsNoTracking().AnyAsync(a => a.Azione == AzioneRiepilogoRicette, stop))    // ricette: non ancora fatto
                await RicetteAsync(ctx, arclab, audit, stop);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _log.LogError(ex, "Collegamento delle tarature al cliente ArcLab non riuscito: riprovo al prossimo avvio.");
        }
    }

    private async Task EseguiAsync(ContestoLaboratorioAI ctx, IRepositoryClientiPortale arclab, IServizioAudit audit, CancellationToken ct)
    {
        var righe = new List<Riga>();
        static bool DaCollegare(int? id, string? c) => id == null && c != null && c.Trim() != "" && c.Trim() != "Cliente";
        foreach (var t in await ctx.Tarature.Where(t => t.Attivo && t.IdClienteArcLab == null && t.Committente != null).ToListAsync(ct))
            if (DaCollegare(t.IdClienteArcLab, t.Committente))
                righe.Add(new("termometri", "Taratura", t.IdTaratura, t.Committente!, t.IdInsediamentoArcLab,
                    (c, s) => { t.IdClienteArcLab = c; t.IdInsediamentoArcLab ??= s; }));
        foreach (var t in await ctx.TaratureIncubatori.Where(t => t.Attivo && t.IdClienteArcLab == null && t.Committente != null).ToListAsync(ct))
            if (DaCollegare(t.IdClienteArcLab, t.Committente))
                righe.Add(new("incubatori", "TaraturaIncubatore", t.IdTaratura, t.Committente!, t.IdInsediamentoArcLab,
                    (c, s) => { t.IdClienteArcLab = c; t.IdInsediamentoArcLab ??= s; }));
        foreach (var t in await ctx.Mappature.Where(t => t.Attivo && t.IdClienteArcLab == null && t.Committente != null).ToListAsync(ct))
            if (DaCollegare(t.IdClienteArcLab, t.Committente))
                righe.Add(new("mappatura", "TaraturaMappatura", t.IdMappatura, t.Committente!, t.IdInsediamentoArcLab,
                    (c, s) => { t.IdClienteArcLab = c; t.IdInsediamentoArcLab ??= s; }));
        foreach (var t in await ctx.TaratureBilance.Where(t => t.Attivo && t.IdClienteArcLab == null && t.Committente != null).ToListAsync(ct))
            if (DaCollegare(t.IdClienteArcLab, t.Committente))
                righe.Add(new("bilance", "TaraturaBilancia", t.IdTaratura, t.Committente!, t.IdInsediamentoArcLab,
                    (c, s) => { t.IdClienteArcLab = c; t.IdInsediamentoArcLab ??= s; }));

        var clienti = righe.Count == 0 ? Array.Empty<ClientePortaleArcLab>() : await arclab.TuttiAsync(ct);   // ArcLab: solo lettura
        var collegate = new List<object>();
        var nonCollegate = new List<object>();
        var testo = new StringBuilder();
        foreach (var r in righe)
        {
            var esito = ClientiTarature.Collega(r.Committente, clienti);
            if (esito.Esito != ClientiTarature.EsitoCollegamento.Collegato)
            {
                nonCollegate.Add(new { r.Modulo, r.Id, r.Committente, Motivo = esito.Motivo });
                testo.AppendLine($"  NON collegata: {r.Modulo} n. {r.Id} «{r.Committente}» — {esito.Motivo}: da sistemare a mano.");
                continue;
            }
            var sedeNuova = r.IdInsediamento is null ? esito.IdInsediamento : null;
            r.Imposta(esito.IdCliente!.Value, sedeNuova);
            await ctx.SaveChangesAsync(ct);
            await audit.RegistraAsync(AreaFunzionale.Taratura, AzioneCollegamento, EsitoOperazione.Successo, r.TipoEntita, r.Id.ToString(), new
            {
                r.Committente,
                Prima = new { IdClienteArcLab = (int?)null, IdInsediamentoArcLab = r.IdInsediamento },
                Dopo = new { IdClienteArcLab = esito.IdCliente, IdInsediamentoArcLab = r.IdInsediamento ?? sedeNuova },
                Motivo = "nome uguale a un solo cliente ArcLab, togliendo gli spazi in coda"
            }, ct);
            collegate.Add(new { r.Modulo, r.Id, r.Committente, esito.IdCliente, SedeAggiunta = sedeNuova });
            testo.AppendLine($"  collegata: {r.Modulo} n. {r.Id} «{r.Committente}» → cliente ArcLab {esito.IdCliente}"
                             + (sedeNuova is null ? " (sede non aggiunta)" : $", sede {sedeNuova}"));
        }

        await audit.RegistraAsync(AreaFunzionale.Taratura, AzioneRiepilogo, EsitoOperazione.Successo, null, null,
            new { DaCollegare = righe.Count, Collegate = collegate.Count, NonCollegate = nonCollegate, Dettaglio = collegate }, ct);
        _log.LogWarning("Collegamento tarature al cliente ArcLab (una sola volta): {Collegate} collegate su {Totale}, {Non} da sistemare a mano.\n{Dettaglio}",
            collegate.Count, righe.Count, nonCollegate.Count, testo.ToString());
    }

    /// <summary>Ricette: solo IdClienteArcLab (nessuna sede); nome, risultati e rapporti restano come sono.</summary>
    private async Task RicetteAsync(ContestoLaboratorioAI ctx, IRepositoryClientiPortale arclab, IServizioAudit audit, CancellationToken ct)
    {
        var ricette = (await ctx.Ricette.Where(r => r.Attivo && r.IdClienteArcLab == null && r.Committente != null).ToListAsync(ct))
            .Where(r => r.Committente!.Trim() != "").ToList();
        var clienti = ricette.Count == 0 ? Array.Empty<ClientePortaleArcLab>() : await arclab.TuttiAsync(ct);   // ArcLab: solo lettura
        var collegate = new List<object>();
        var nonCollegate = new List<object>();
        var testo = new StringBuilder();
        foreach (var r in ricette)
        {
            var esito = ClientiTarature.Collega(r.Committente, clienti);
            if (esito.Esito != ClientiTarature.EsitoCollegamento.Collegato)
            {
                nonCollegate.Add(new { r.IdRicetta, r.Committente, Motivo = esito.Motivo });
                testo.AppendLine($"  NON collegata: ricetta n. {r.IdRicetta} «{r.Committente}» — {esito.Motivo}: da sistemare a mano.");
                continue;
            }
            r.IdClienteArcLab = esito.IdCliente;
            await ctx.SaveChangesAsync(ct);
            await audit.RegistraAsync(AreaFunzionale.Nutrizionale, AzioneCollegamentoRicetta, EsitoOperazione.Successo, "Ricetta", r.IdRicetta.ToString(), new
            {
                r.Committente,
                Prima = new { IdClienteArcLab = (int?)null },
                Dopo = new { IdClienteArcLab = esito.IdCliente },
                Motivo = "nome uguale a un solo cliente ArcLab, togliendo gli spazi in coda"
            }, ct);
            collegate.Add(new { r.IdRicetta, r.Committente, esito.IdCliente });
            testo.AppendLine($"  collegata: ricetta n. {r.IdRicetta} «{r.Committente}» → cliente ArcLab {esito.IdCliente}");
        }

        await audit.RegistraAsync(AreaFunzionale.Nutrizionale, AzioneRiepilogoRicette, EsitoOperazione.Successo, null, null,
            new { DaCollegare = ricette.Count, Collegate = collegate.Count, NonCollegate = nonCollegate, Dettaglio = collegate }, ct);
        _log.LogWarning("Collegamento ricette al cliente ArcLab (una sola volta): {Collegate} collegate su {Totale}, {Non} da sistemare a mano.\n{Dettaglio}",
            collegate.Count, ricette.Count, nonCollegate.Count, testo.ToString());
    }
}
