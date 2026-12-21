using System.Text;
using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 19/12/2026, autorizzato da Mirko: aggiorna UNA SOLA VOLTA, alla pubblicazione, gli abbinamenti di «Clienti per servizio»
/// per la nuova macrocategoria «Piscine» (separata da Legionella). Le regole sono in <see cref="AggiornamentoPiscine"/>:
/// - si cambiano solo le righe ancora com'erano nei valori iniziali, si aggiungono solo le righe che mancano;
/// - nessuna cancellazione; ogni riga cambiata o aggiunta va nell'audit (prima/dopo);
/// - riepilogo nel log e nell'audit; la voce d'audit del riepilogo fa da segno «già fatto».
/// Se la tabella è vuota (database nuovo) non fa nulla: i valori iniziali hanno già Piscine.
/// Gira in background 60 secondi dopo l'avvio.
/// </summary>
public sealed class AggiornamentoAbbinamentiPiscine : BackgroundService
{
    public const string AzioneRiepilogo = "clienti.perservizio.abbinamenti.piscine.riepilogo";
    public const string AzioneModifica = "clienti.perservizio.abbinamento.modifica";
    public const string AzioneNuovo = "clienti.perservizio.abbinamento.nuovo";
    private const string Utente = "Aggiornamento Piscine (19/12/2026)";
    private static readonly TimeSpan AttesaDopoAvvio = TimeSpan.FromSeconds(60);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AggiornamentoAbbinamentiPiscine> _log;

    public AggiornamentoAbbinamentiPiscine(IServiceScopeFactory scopeFactory, ILogger<AggiornamentoAbbinamentiPiscine> log)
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
            await EseguiAsync(ctx, audit, stop);
            scope.ServiceProvider.GetRequiredService<ServizioClientiPerServizio>().Svuota();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _log.LogError(ex, "Aggiornamento degli abbinamenti per «Piscine» non riuscito: riprovo al prossimo avvio.");
        }
    }

    private async Task EseguiAsync(ContestoLaboratorioAI ctx, IServizioAudit audit, CancellationToken ct)
    {
        var testo = await ApplicaPianoAsync(ctx, audit, AggiornamentoPiscine.Calcola, "Nuova macrocategoria Piscine", Utente,
            "tabella vuota: nessuna modifica (i valori iniziali hanno già Piscine).", ct);
        await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneRiepilogo, EsitoOperazione.Successo, "AbbinamentoMacrocategoria", null,
            new { Riepilogo = testo }, ct);
        _log.LogWarning("Abbinamenti «Clienti per servizio» per la macrocategoria Piscine (una sola volta): {Riepilogo}", testo);
    }

    /// <summary>
    /// Applica un piano di aggiornamento degli abbinamenti (cambia le righe ancora com'erano, aggiunge quelle che mancano),
    /// con una voce d'audit per riga. Restituisce il riepilogo. 21/12/2026: usato anche per «RSPP esterno».
    /// </summary>
    internal static async Task<string> ApplicaPianoAsync(ContestoLaboratorioAI ctx, IServizioAudit audit,
        Func<IReadOnlyList<AbbinamentoMacrocategoria>, AggiornamentoPiscine.Piano> calcola, string motivo, string utente, string seVuota, CancellationToken ct)
    {
        var attuali = await ctx.AbbinamentiMacrocategoria.ToListAsync(ct);
        if (attuali.Count == 0) return seVuota;
        var testo = new StringBuilder();
        var piano = calcola(attuali);
        var ora = DateTime.UtcNow;
        var prima = piano.DaCambiare.Select(x => new { x.Riga.Tipo, x.Riga.Valore, x.Riga.ParoleDescrizione, x.Riga.Macrocategoria }).ToList();
        foreach (var (riga, m) in piano.DaCambiare)
        {
            riga.Valore = m.NuovoValore; riga.ParoleDescrizione = m.NuoveParole; riga.Macrocategoria = m.NuovaMacro;
            riga.IdUtenteModifica = null; riga.NomeUtenteModifica = utente; riga.DataUltimaModifica = ora;
        }
        var nuove = piano.DaAggiungere.Select(n => new AbbinamentoMacrocategoria
        {
            Tipo = n.Tipo, Valore = n.Valore, ParoleDescrizione = n.Parole, Macrocategoria = n.Macro,
            NomeUtenteModifica = utente, DataUltimaModifica = ora
        }).ToList();
        ctx.AbbinamentiMacrocategoria.AddRange(nuove);
        await ctx.SaveChangesAsync(ct);

        for (var i = 0; i < piano.DaCambiare.Count; i++)
        {
            var r = piano.DaCambiare[i].Riga;
            await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneModifica, EsitoOperazione.Successo, "AbbinamentoMacrocategoria",
                r.IdAbbinamentoMacrocategoria.ToString(),
                new { Motivo = motivo, Prima = prima[i], Dopo = new { r.Tipo, r.Valore, r.ParoleDescrizione, r.Macrocategoria } }, ct);
            testo.Append($"\n  cambiata: {r.Tipo} «{prima[i].Valore}»{Parole(prima[i].ParoleDescrizione)} {prima[i].Macrocategoria} → «{r.Valore}»{Parole(r.ParoleDescrizione)} {r.Macrocategoria}");
        }
        foreach (var n in nuove)
        {
            await audit.RegistraAsync(AreaFunzionale.Clienti, AzioneNuovo, EsitoOperazione.Successo, "AbbinamentoMacrocategoria",
                n.IdAbbinamentoMacrocategoria.ToString(),
                new { Motivo = motivo, Prima = (object?)null, Dopo = new { n.Tipo, n.Valore, n.ParoleDescrizione, n.Macrocategoria } }, ct);
            testo.Append($"\n  aggiunta: {n.Tipo} «{n.Valore}»{Parole(n.ParoleDescrizione)} → {n.Macrocategoria}");
        }
        foreach (var x in piano.NonFatte) testo.Append($"\n  NON fatta: {x}");
        testo.Insert(0, $"{piano.DaCambiare.Count} righe cambiate, {nuove.Count} aggiunte, {piano.NonFatte.Count} da controllare a mano.");
        return testo.ToString();
    }

    private static string Parole(string? p) => string.IsNullOrWhiteSpace(p) ? "" : $" con «{p}»";
}
