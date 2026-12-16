using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Dati.LaboratorioAI;

/// <summary>
/// Ripristino delle credenziali originali del portale (partita IVA), 17/11/2026. Dal 16/12/2026 è qui per essere usato sia dal
/// portale (operatore) sia da LaboratorioAI (pagina «Codice cliente portale»): stessa logica, stesso registro degli eventi.
/// Le password personali non si cancellano: si annullano.
/// </summary>
public static class RipristinoCredenzialiPortale
{
    /// <summary>Password personale attiva del cliente: data in cui l'ha impostata, o null se entra con la partita IVA.</summary>
    public static async Task<DateTime?> PasswordPersonaleDalAsync(ContestoLaboratorioAI ctx, int idCliente, CancellationToken ct) =>
        await ctx.Set<PasswordCliente>().Where(p => p.IdClienteArcLab == idCliente && !p.Annullata)
            .OrderByDescending(p => p.IdPasswordCliente).Select(p => (DateTime?)p.DataImpostazioneUtc).FirstOrDefaultAsync(ct);

    /// <summary>Annulla le password personali e revoca i browser riconosciuti. False se non c'era niente da ripristinare.</summary>
    public static async Task<bool> EseguiAsync(ContestoLaboratorioAI ctx, int idCliente, string? codiceCliente, string? ip, string? ua,
        string? operatore, CancellationToken ct)
    {
        var attive = await ctx.Set<PasswordCliente>().Where(p => p.IdClienteArcLab == idCliente && !p.Annullata).ToListAsync(ct);
        if (attive.Count == 0) return false;
        var adesso = DateTime.UtcNow;
        foreach (var p in attive) { p.Annullata = true; p.DataAnnullamentoUtc = adesso; p.MotivoAnnullamento = "ripristino operatore"; }
        // 18/11/2026: con la partita IVA tornano a valere le verifiche: i browser riconosciuti si revocano.
        foreach (var d in await ctx.Set<DispositivoFidatoPortale>().Where(d => d.IdClienteArcLab == idCliente && !d.Revocato).ToListAsync(ct))
        { d.Revocato = true; d.DataRevocaUtc = adesso; }
        var dettaglio = operatore is null ? null : "da " + operatore;
        ctx.Set<EventoPasswordCliente>().Add(new EventoPasswordCliente
        {
            IdClienteArcLab = idCliente, CodiceContabilita = codiceCliente?.Length > 50 ? codiceCliente[..50] : codiceCliente,
            Evento = "ripristino-operatore", DataUtc = adesso, IndirizzoIp = ip, UserAgent = ua?.Length > 500 ? ua[..500] : ua,
            Dettaglio = dettaglio?.Length > 500 ? dettaglio[..500] : dettaglio
        });
        await ctx.SaveChangesAsync(ct);
        return true;
    }
}
