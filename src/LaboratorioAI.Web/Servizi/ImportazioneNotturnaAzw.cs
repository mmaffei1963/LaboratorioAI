using LaboratorioAI.Core.Provvigioni;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Importa ogni notte i dati di AZW (e le copie ArcLab) nelle tabelle di lavoro. Attiva solo se
/// <c>Provvigioni:ImportazioneNotturna</c> è true; l'ora (locale del server) è <c>Provvigioni:OraImportazione</c> («HH:mm»).
/// 17/12/2026 (senza modifiche a IIS, che spegne l'app quando nessuno la usa):
/// - ora predefinita 03:05, quando l'app è sveglia per l'agente ACCREDIA delle 03:00;
/// - prima di leggere AZW aspetta che il file sia fermo da 1 minuto (al massimo 8 minuti): Copia.bat lo sta aggiornando;
/// - recupero all'avvio: quando l'app parte (con IIS, alla prima richiesta) e l'import di oggi manca, lo lancia una volta;
/// - l'importazione gira con ImportazioneAzwInBackground, come il pulsante «⟳ AZW»: una sola alla volta, esito nel log e nell'audit.
/// </summary>
public sealed class ImportazioneNotturnaAzw : BackgroundService
{
    private static readonly TimeSpan AttesaDopoAvvio = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ImportazioneAzwInBackground _fondo;
    private readonly ILogger<ImportazioneNotturnaAzw> _log;

    public ImportazioneNotturnaAzw(IServiceScopeFactory scopeFactory, IConfiguration config, ImportazioneAzwInBackground fondo,
        ILogger<ImportazioneNotturnaAzw> log)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _fondo = fondo;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_config.GetValue<bool>("Provvigioni:ImportazioneNotturna"))
        {
            _log.LogInformation("Importazione notturna AZW non attiva (Provvigioni:ImportazioneNotturna).");
            return;
        }

        var ora = RegoleImportazioneNotturna.Ora(_config["Provvigioni:OraImportazione"]);
        _log.LogInformation("Importazione notturna AZW attiva alle {Ora:hh\\:mm}; prossima: {Prossima:dd/MM HH:mm}.",
            ora, RegoleImportazioneNotturna.ProssimaEsecuzione(DateTime.Now, ora));

        try
        {
            // Recupero all'avvio (una volta per avvio): non rallenta la prima pagina.
            await Task.Delay(AttesaDopoAvvio, stoppingToken);
            await RecuperoAllAvvioAsync(ora, stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                var prossima = RegoleImportazioneNotturna.ProssimaEsecuzione(DateTime.Now, ora);
                await Task.Delay(prossima - DateTime.Now, stoppingToken);
                await AvviaQuandoIlFileEFermoAsync("import notturno", stoppingToken);
            }
        }
        catch (OperationCanceledException) { /* l'applicazione si ferma */ }
        catch (Exception ex) { _log.LogError(ex, "Importazione notturna AZW: errore nel pianificatore."); }
    }

    private async Task RecuperoAllAvvioAsync(TimeSpan ora, CancellationToken ct)
    {
        DateTime? ultima;
        using (var scope = _scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ContestoLaboratorioAI>();
            ultima = await db.ImportazioniAzw.AsNoTracking().Where(i => i.Riuscita).OrderByDescending(i => i.DataOra)
                .Select(i => (DateTime?)i.DataOra).FirstOrDefaultAsync(ct);
        }
        var ultimaLocale = ultima is DateTime u ? DateTime.SpecifyKind(u, DateTimeKind.Utc).ToLocalTime() : (DateTime?)null;
        if (!RegoleImportazioneNotturna.ServeRecupero(DateTime.Now, ora, ultimaLocale))
        {
            _log.LogInformation("Recupero all'avvio non necessario: ultimo import AZW riuscito {Ultima}.",
                ultimaLocale?.ToString("dd/MM HH:mm") ?? "mai");
            return;
        }
        _log.LogWarning("Recupero all'avvio: l'import notturno di oggi (ore {Ora:hh\\:mm}) non risulta fatto (ultimo riuscito: {Ultima}). Lo lancio in background.",
            ora, ultimaLocale?.ToString("dd/MM HH:mm") ?? "mai");
        await AvviaQuandoIlFileEFermoAsync("recupero all'avvio", ct);
    }

    /// <summary>Aspetta che il file AZW sia fermo (Copia.bat potrebbe scriverlo), poi avvia l'importazione in background.</summary>
    private async Task AvviaQuandoIlFileEFermoAsync(string chi, CancellationToken ct)
    {
        var percorso = _config["Provvigioni:PercorsoAzw"];
        var limite = DateTime.UtcNow + RegoleImportazioneNotturna.AttesaMassimaFile;
        while (true)
        {
            DateTime? modifica = null;
            try { if (!string.IsNullOrWhiteSpace(percorso) && File.Exists(percorso)) modifica = File.GetLastWriteTimeUtc(percorso); }
            catch (Exception ex) { _log.LogWarning("File AZW non leggibile per il controllo dell'ora: {Errore}", ex.Message); }

            if (RegoleImportazioneNotturna.FileFermo(DateTime.UtcNow, modifica, RegoleImportazioneNotturna.QuieteFile)) break;
            if (DateTime.UtcNow >= limite)
            {
                _log.LogWarning("Il file AZW cambia ancora dopo {Minuti} minuti di attesa: importo lo stesso.", RegoleImportazioneNotturna.AttesaMassimaFile.TotalMinutes);
                break;
            }
            _log.LogInformation("Il file AZW è stato modificato alle {Modifica:HH:mm:ss}: aspetto che sia fermo (Copia.bat).", modifica!.Value.ToLocalTime());
            await Task.Delay(TimeSpan.FromSeconds(20), ct);
        }

        if (!_fondo.Avvia(chi))
            _log.LogInformation("Importazione AZW ({Chi}) non avviata: ce n'è già una in corso.", chi);
    }
}
