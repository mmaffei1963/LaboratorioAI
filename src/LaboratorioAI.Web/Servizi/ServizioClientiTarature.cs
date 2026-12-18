using LaboratorioAI.Core.ClientiPortale;
using LaboratorioAI.Core.Tarature;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 18/12/2026: casella «Cliente» dei moduli di taratura (termometri, incubatori, mappatura, bilance) con il motore di
/// «Codice cliente portale»: parole parziali in qualunque ordine su ragione sociale, sedi, comune, P.IVA, C.F., codice cliente.
/// Il cliente si riconosce dall'id scelto, non più dal testo (le ragioni sociali ArcLab con spazi in coda lo perdevano).
/// </summary>
public sealed class ServizioClientiTarature
{
    private readonly IndiceClientiArcLab _indice;

    public ServizioClientiTarature(IndiceClientiArcLab indice) => _indice = indice;

    public sealed record SedeSuggerita(int Id, string Nome, bool InUso);
    public sealed record ClienteSuggerito(int Id, string Nome, string? Codice, bool Attivo, string? Comuni, IReadOnlyList<SedeSuggerita> Sedi);

    /// <summary>Dopo 3 caratteri, massimo 20, prima gli attivi; con le sedi trovate dalla ricerca.</summary>
    public async Task<IReadOnlyList<ClienteSuggerito>> CercaAsync(string? testo, CancellationToken ct) =>
        RicercaClientiPortale.Cerca(await _indice.VociAsync(ct), testo)
            .Select(c => new ClienteSuggerito(c.IdCliente, c.RagioneSociale.Trim(), c.CodiceCliente, c.Attivo,
                string.Join(", ", c.Sedi.Where(s => s.Attiva && s.Comune is not null).Select(s => s.Comune!.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase).Take(3)),
                ClientiTarature.SediTrovate(c, testo).Select(s => new SedeSuggerita(s.IdInsediamento, ClientiTarature.NomeSede(s), s.Attiva)).ToList()))
            .ToList();
}
