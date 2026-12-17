using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Provvigioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.Provvigioni;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 17/12/2026: l'importazione AZW lanciata col pulsante «⟳ AZW» (e dal 17/12 sera anche quella notturna e il recupero all'avvio) gira in background, staccata dalla richiesta del browser: continua
/// anche se si cambia pagina o si chiude il browser (prima si annullava, 16/12/2026). Una sola alla volta (StatoImportazioneAzw e,
/// in più, il blocco di ImportatoreAzw condiviso con l'import notturno e le pagine personali). Si ferma solo se si ferma l'applicazione.
/// Esito nel log, in provv.ImportazioniAzw e nell'audit («azw.aggiorna.esito»).
/// </summary>
public sealed class ImportazioneAzwInBackground
{
    private readonly IServiceScopeFactory _scope;
    private readonly IHostApplicationLifetime _vita;
    private readonly ILogger<ImportazioneAzwInBackground> _log;

    public StatoImportazioneAzw Stato { get; } = new();

    public ImportazioneAzwInBackground(IServiceScopeFactory scope, IHostApplicationLifetime vita, ILogger<ImportazioneAzwInBackground> log)
    {
        _scope = scope; _vita = vita; _log = log;
    }

    /// <summary>In corso qui o in un'altra parte dell'applicazione (import notturno, pagine personali).</summary>
    public bool InCorso => Stato.InCorso || ImportatoreAzw.InCorso;

    /// <summary>Avvia l'importazione in background. False se ce n'è già una in corso.</summary>
    public bool Avvia(string? chi)
    {
        if (ImportatoreAzw.InCorso || !Stato.ProvaAInIniziare(DateTime.UtcNow, chi)) return false;
        _log.LogInformation("Importazione AZW avviata in background ({Chi}).", chi ?? "?");
        // Senza il contesto della richiesta (HttpContext): la richiesta finisce subito, l'importazione no.
        using (ExecutionContext.SuppressFlow()) _ = Task.Run(() => EseguiAsync(chi));
        return true;
    }

    private async Task EseguiAsync(string? chi)
    {
        var ct = _vita.ApplicationStopping;
        var inizio = DateTime.UtcNow;
        bool riuscita; string messaggio;
        try
        {
            using var scope = _scope.CreateScope();
            var importatore = scope.ServiceProvider.GetRequiredService<ImportatoreAzw>();
            var esito = await importatore.ImportaAsync(ct);
            riuscita = esito.Riuscita;
            messaggio = esito.Riuscita
                ? $"Dati aggiornati da AZW: {esito.Fatture} fatture, {esito.Incassi} incassi." + (esito.Messaggio is { Length: > 0 } m ? " Attenzione: " + m : "")
                : "Aggiornamento non riuscito: " + esito.Messaggio;
            if (riuscita)
            {
                var nuove = await scope.ServiceProvider.GetRequiredService<ServizioProvvigioniLab>().SincronizzaConvenzioniAsync(ct);
                if (nuove > 0) _log.LogInformation("Convenzioni create dalle commesse continuative di ArcLab: {Nuove}.", nuove);
            }
            await scope.ServiceProvider.GetRequiredService<IServizioAudit>().RegistraAsync(AreaFunzionale.Amministrazione, "azw.aggiorna.esito",
                riuscita ? EsitoOperazione.Successo : EsitoOperazione.Errore, dettaglio: new { messaggio, avviataDa = chi }, ct: CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            riuscita = false; messaggio = "Aggiornamento interrotto: l'applicazione si è fermata durante l'importazione.";
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Importazione AZW in background non riuscita ({Chi}).", chi ?? "?");
            riuscita = false; messaggio = "Aggiornamento non riuscito: " + ex.Message;
        }
        Stato.Termina(DateTime.UtcNow, riuscita, messaggio);
        var durata = DateTime.UtcNow - inizio;
        if (riuscita) _log.LogInformation("Importazione AZW finita in {Secondi:0} s ({Chi}): {Messaggio}", durata.TotalSeconds, chi ?? "?", messaggio);
        else _log.LogWarning("Importazione AZW NON riuscita dopo {Secondi:0} s ({Chi}): {Messaggio}", durata.TotalSeconds, chi ?? "?", messaggio);
    }
}
