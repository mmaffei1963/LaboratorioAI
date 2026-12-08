using LaboratorioAI.Core.Qualita;

namespace LaboratorioAI.Core.Repository;

/// <summary>
/// Fascicolo operatore (07/12/2026): prove eseguite dagli operatori in ArcLab, SOLA LETTURA.
/// Operatore di una prova = prove.OperatoreFine → mansione → Organico; data = fine prova o, se manca, inizio.
/// </summary>
public interface IRepositoryProveOperatore
{
    /// <summary>Prove eseguite dall'operatore per metodo nel periodo (estremi compresi).</summary>
    Task<IReadOnlyList<ProveEseguiteMetodo>> ProveEseguiteAsync(int idOperatore, DateTime dal, DateTime al, CancellationToken ct = default);

    /// <summary>(08/12/2026, fascicolo metodo) Prove eseguite per operatore sulle revisioni del metodo nel periodo (estremi compresi).</summary>
    Task<IReadOnlyList<ProveEseguiteOperatore>> ProveEseguitePerMetodoAsync(IReadOnlyList<int> idMetodi, DateTime dal, DateTime al, CancellationToken ct = default);

    /// <summary>(08/12/2026, fascicoli in serie) Prove eseguite per revisione, operatore e giorno nel periodo: una sola lettura
    /// per tutti i metodi, poi si sommano sul periodo di ciascuno.</summary>
    Task<IReadOnlyList<ProveEseguiteGiorno>> ProveEseguitePerGiornoAsync(IReadOnlyList<int> idMetodi, DateTime dal, DateTime al, CancellationToken ct = default);

    /// <summary>Operatori che hanno eseguito prove nel periodo, con la fine servizio.</summary>
    Task<IReadOnlyList<OperatoreArcLab>> OperatoriAsync(DateTime dal, DateTime al, CancellationToken ct = default);
}

/// <summary>Operatore (Organico di ArcLab).</summary>
public record OperatoreArcLab
{
    public int IdOperatore { get; init; }
    public string? Operatore { get; init; }
    public DateTime? FineServizioOperatore { get; init; }
}
