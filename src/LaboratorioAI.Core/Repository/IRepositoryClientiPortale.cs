using LaboratorioAI.Core.ClientiPortale;

namespace LaboratorioAI.Core.Repository;

/// <summary>16/12/2026: clienti ArcLab con le sedi per la pagina «Codice cliente portale». SOLA LETTURA.</summary>
public interface IRepositoryClientiPortale
{
    Task<IReadOnlyList<ClientePortaleArcLab>> TuttiAsync(CancellationToken ct = default);
}
