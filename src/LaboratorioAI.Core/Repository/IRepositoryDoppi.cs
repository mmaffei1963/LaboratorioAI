using LaboratorioAI.Core.Qualita;

namespace LaboratorioAI.Core.Repository;

/// <summary>Prove in doppio (05/12/2026): lettura in SOLA LETTURA delle prove di ArcLab con i filtri dei report Access.</summary>
public interface IRepositoryDoppi
{
    /// <summary>
    /// Prove in doppio del tipo indicato con data nel periodo (micro: fine prova; chimici e MPN: inizio prova).
    /// Micro: come Access, Valore1 e Valore2 &gt; 14 e &lt; metodo.MaxColonie.
    /// </summary>
    Task<IReadOnlyList<ProvaDoppio>> ProveAsync(TipoDoppio tipo, DateTime dal, DateTime al, CancellationToken ct = default);
}
