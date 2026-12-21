using LaboratorioAI.Core.Servizi;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 21/12/2026: salvataggio di una taratura con il numero del rapporto assegnato in modo sicuro (regola in
/// <see cref="NumerazioneRapporti"/>). Se due persone salvano insieme e prendono lo stesso numero, l'indice univoco del
/// database ferma la seconda: qui si ricalcola il numero e si riprova (fino a 5 volte). Un numero già assegnato non cambia.
/// </summary>
public static class NumeratoreRapporti
{
    private const int Tentativi = 5;

    /// <param name="attuale">Numero che la taratura ha già (null se nuova o mai numerata).</param>
    /// <param name="numeriUsati">Numeri già usati che iniziano con la radice indicata (es. «B26-»).</param>
    /// <param name="imposta">Scrive il numero sull'entità.</param>
    public static async Task<string> SalvaAsync(DbContext ctx, string? attuale, string prefisso, DateOnly data,
        Func<string, CancellationToken, Task<List<string?>>> numeriUsati, Action<string> imposta, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(attuale))
        {
            var invariato = NumerazioneRapporti.Numero(attuale, prefisso, data, []);   // non cambia, nemmeno se cambia l'anno
            imposta(invariato);
            await ctx.SaveChangesAsync(ct);
            return invariato;
        }
        for (var tentativo = 1; ; tentativo++)
        {
            var numero = NumerazioneRapporti.Prossimo(prefisso, data, await numeriUsati(NumerazioneRapporti.Radice(prefisso, data), ct));
            imposta(numero);
            try
            {
                await ctx.SaveChangesAsync(ct);
                return numero;
            }
            catch (DbUpdateException ex) when (tentativo < Tentativi && ChiaveDuplicata(ex))
            {
                // un altro salvataggio ha preso lo stesso numero: si ricalcola
            }
        }
    }

    /// <summary>Violazione di un indice univoco (SQL Server 2601/2627).</summary>
    public static bool ChiaveDuplicata(DbUpdateException ex) =>
        ex.InnerException is SqlException s && (s.Number == 2601 || s.Number == 2627);
}
