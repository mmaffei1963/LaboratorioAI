using System.Security.Cryptography;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Portale.Autenticazione;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Portale.Servizi;

/// <summary>
/// Registro degli scarichi dal portale (27/12/2026, tappa 1 della sicurezza del portale; tabella portale.ScarichiDocumenti,
/// solo aggiunta). Ogni file consegnato (documenti, offerte, ordini, Excel dei campioni) viene prima registrato con chi,
/// cosa, quando, IP e impronta SHA-256: se la registrazione non riesce il file NON si consegna (niente traccia, niente scarico).
/// </summary>
public class ServizioRegistroScarichi
{
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IContestoSessione _sessione;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<ServizioRegistroScarichi> _log;

    public const string MessaggioNonDisponibile = "Lo scarico non è disponibile in questo momento: riprova tra qualche minuto.";

    public ServizioRegistroScarichi(ContestoLaboratorioAI ctx, IContestoSessione sessione, IHttpContextAccessor http,
        ILogger<ServizioRegistroScarichi> log)
    {
        _ctx = ctx; _sessione = sessione; _http = http; _log = log;
    }

    /// <summary>Registra lo scarico e restituisce il file; se la registrazione non riesce, 503 senza il file.</summary>
    public async Task<IActionResult> ConsegnaAsync(string tipo, string? riferimento, int? idCliente, byte[] contenuto,
        string tipoContenuto, string nomeFile, CancellationToken ct)
    {
        try
        {
            await ScriviAsync(tipo, riferimento, idCliente, nomeFile, contenuto, TipiScaricoPortale.Consegnato, null, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "Registro degli scarichi non disponibile: {Tipo} {Riferimento} non consegnato.", tipo, riferimento);
            return new ObjectResult(new { messaggio = MessaggioNonDisponibile }) { StatusCode = StatusCodes.Status503ServiceUnavailable };
        }
        return new FileContentResult(contenuto, tipoContenuto) { FileDownloadName = nomeFile };
    }

    /// <summary>Registra uno scarico rifiutato (file mancante, impronta diversa…). Se non riesce resta solo il log.</summary>
    public async Task RifiutoAsync(string tipo, string? riferimento, int? idCliente, string motivo, CancellationToken ct)
    {
        try { await ScriviAsync(tipo, riferimento, idCliente, null, null, TipiScaricoPortale.Rifiutato, motivo, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "Registro degli scarichi non disponibile per il rifiuto di {Tipo} {Riferimento}.", tipo, riferimento);
        }
    }

    private async Task ScriviAsync(string tipo, string? riferimento, int? idCliente, string? nomeFile, byte[]? contenuto,
        string esito, string? motivo, CancellationToken ct)
    {
        var s = _sessione.Sessione;
        var http = _http.HttpContext;
        var ua = http?.Request.Headers.UserAgent.FirstOrDefault();
        _ctx.ScarichiDocumentiPortale.Add(new ScaricoDocumentoPortale
        {
            DataOraUtc = DateTime.UtcNow,
            Tipo = tipo,
            Riferimento = Taglia(riferimento, 200),
            IdClienteArcLab = idCliente ?? s?.IdCliente,
            CodiceSessione = Taglia(s?.CodiceContabilita, 50) ?? (s?.Operatore == true ? "operatore" : "sconosciuto"),
            Operatore = s?.Operatore ?? false,
            EmailOperatore = Taglia(s?.EmailOperatore, 200),
            IndirizzoIp = Taglia(http?.Connection.RemoteIpAddress?.ToString(), 45),
            UserAgent = Taglia(ua, 300),
            NomeFile = Taglia(nomeFile, 260),
            Dimensione = contenuto?.LongLength,
            ImprontaSha256 = contenuto is null ? null : Convert.ToHexString(SHA256.HashData(contenuto)),
            Esito = esito,
            Motivo = Taglia(motivo, 200)
        });
        await _ctx.SaveChangesAsync(ct);
    }

    private static string? Taglia(string? t, int max) =>
        string.IsNullOrWhiteSpace(t) ? null : (t.Trim().Length > max ? t.Trim()[..max] : t.Trim());
}
