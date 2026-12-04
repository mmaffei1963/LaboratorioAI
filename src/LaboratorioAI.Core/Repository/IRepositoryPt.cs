using LaboratorioAI.Core.Qualita;

namespace LaboratorioAI.Core.Repository;

/// <summary>Proficiency test (04/12/2026): lettura in SOLA LETTURA della tabella CQ di ArcLab.</summary>
public interface IRepositoryPt
{
    /// <summary>
    /// Prove con data dal <paramref name="dal"/> in poi. <paramref name="esterni"/>: true = solo circuiti esterni
    /// (Esterno_Interno = 1), false = solo interni (0), null = tutte. Con <paramref name="soloAccreditatiAttivi"/> solo
    /// i metodi accreditati con procedura attiva (come l'EL.16 di Access).
    /// </summary>
    Task<IReadOnlyList<ProvaPt>> ProveAsync(DateTime dal, bool? esterni, bool soloAccreditatiAttivi, CancellationToken ct = default);

    /// <summary>Metodi accreditati con procedura attiva (per la copertura PT): IdMetodo e metodica.</summary>
    Task<IReadOnlyList<ProvaPt>> MetodiAccreditatiAsync(CancellationToken ct = default);
}
