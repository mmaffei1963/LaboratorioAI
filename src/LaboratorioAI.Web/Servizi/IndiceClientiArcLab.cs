using LaboratorioAI.Core.ClientiPortale;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 18/12/2026: indice in memoria dei clienti ArcLab (tutti, con le sedi; sola lettura), letto ogni 10 minuti, per le ricerche
/// con il motore di «Codice cliente portale». Prima stava dentro ServizioCodicePortale; ora lo usano anche i moduli di taratura.
/// Il codice fiscale in ArcLab è quasi sempre vuoto: se manca si prende dall'anagrafica AZW (copia notturna, stesso codice cliente).
/// </summary>
public sealed class IndiceClientiArcLab
{
    private static readonly TimeSpan Durata = TimeSpan.FromMinutes(10);
    private const string Chiave = "codice-portale|indice";

    private readonly IRepositoryClientiPortale _arclab;
    private readonly IMemoryCache _cache;
    private readonly ContestoLaboratorioAI _ctx;

    public IndiceClientiArcLab(IRepositoryClientiPortale arclab, IMemoryCache cache, ContestoLaboratorioAI ctx)
    {
        _arclab = arclab; _cache = cache; _ctx = ctx;
    }

    public async Task<IReadOnlyList<RicercaClientiPortale.Voce>> VociAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(Chiave, out IReadOnlyList<RicercaClientiPortale.Voce>? i) && i is not null) return i;
        var cfAzw = (await _ctx.AzwClienti.AsNoTracking().Where(c => c.CodiceFiscale != null && c.CodiceFiscale != "")
                .Select(c => new { c.CodiceCliente, c.CodiceFiscale }).ToListAsync(ct))
            .GroupBy(c => c.CodiceCliente.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().CodiceFiscale, StringComparer.OrdinalIgnoreCase);
        var clienti = (await _arclab.TuttiAsync(ct)).Select(c => c with
        {
            CodiceFiscale = PartitaIvaSegnaposto.CodiceFiscale(c.CodiceFiscale,
                c.CodiceCliente is { } cod && cfAzw.TryGetValue(cod.Trim(), out var x) ? x : null)
        });
        i = RicercaClientiPortale.Indicizza(clienti);
        _cache.Set(Chiave, i, Durata);
        return i;
    }

    public async Task<ClientePortaleArcLab?> ClienteAsync(int id, CancellationToken ct) =>
        (await VociAsync(ct)).FirstOrDefault(v => v.Cliente.IdCliente == id)?.Cliente;
}
