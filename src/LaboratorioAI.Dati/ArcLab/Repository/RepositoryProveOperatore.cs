using Dapper;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Core.Repository;

namespace LaboratorioAI.Dati.ArcLab.Repository;

/// <inheritdoc cref="IRepositoryProveOperatore" />
/// <remarks>SOLA LETTURA su ArcLab (07/12/2026, docs/definizioni/definizione-qualita-fascicolo-operatore.md).</remarks>
public class RepositoryProveOperatore : IRepositoryProveOperatore
{
    private readonly IFabbricaConnessioniArcLab _fabbrica;

    public RepositoryProveOperatore(IFabbricaConnessioniArcLab fabbrica) => _fabbrica = fabbrica;

    public async Task<IReadOnlyList<ProveEseguiteMetodo>> ProveEseguiteAsync(int idOperatore, DateTime dal, DateTime al, CancellationToken ct = default)
    {
        const string sql = """
            SELECT x.IdMetodo, CONVERT(nvarchar(300), par.NomeParametro) AS NomeParametro, CONVERT(nvarchar(500), m.RifBiblio) AS RifBiblio, x.N
            FROM (
                SELECT rm.IdMetodo, COUNT(*) AS N
                FROM prove pr
                    JOIN rigametodo rm ON rm.IdRigametodo = pr.IdRigaMetodo
                    JOIN mansione ms ON ms.IdMansione = pr.OperatoreFine
                    CROSS APPLY (SELECT ISNULL(pr.DataFineProva, pr.DataInizioProva) AS D) d
                WHERE ms.IdOrganico = @Op AND d.D >= @Dal AND d.D < @AlFine
                GROUP BY rm.IdMetodo
            ) x
                JOIN metodo m ON m.IdMetodo = x.IdMetodo
                LEFT JOIN Parametro par ON par.IdParametro = m.IdParametro
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        return (await cn.QueryAsync<ProveEseguiteMetodo>(new CommandDefinition(sql,
            new { Op = idOperatore, Dal = dal.Date, AlFine = al.Date.AddDays(1) }, cancellationToken: ct, commandTimeout: 120))).ToList();
    }

    public async Task<IReadOnlyList<OperatoreArcLab>> OperatoriAsync(DateTime dal, DateTime al, CancellationToken ct = default)
    {
        const string sql = """
            SELECT o.IdOrganico AS IdOperatore, LTRIM(RTRIM(ISNULL(o.CognomeOrg, '') + ' ' + ISNULL(o.NomeOrg, ''))) AS Operatore,
                   o.FineProf AS FineServizioOperatore
            FROM Organico o
            WHERE EXISTS (
                SELECT 1 FROM prove pr JOIN mansione ms ON ms.IdMansione = pr.OperatoreFine
                WHERE ms.IdOrganico = o.IdOrganico
                  AND ISNULL(pr.DataFineProva, pr.DataInizioProva) >= @Dal AND ISNULL(pr.DataFineProva, pr.DataInizioProva) < @AlFine)
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        return (await cn.QueryAsync<OperatoreArcLab>(new CommandDefinition(sql,
            new { Dal = dal.Date, AlFine = al.Date.AddDays(1) }, cancellationToken: ct, commandTimeout: 120))).ToList();
    }
}
