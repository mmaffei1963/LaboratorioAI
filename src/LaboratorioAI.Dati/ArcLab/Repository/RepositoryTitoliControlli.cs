using Dapper;
using LaboratorioAI.Core.Repository;

namespace LaboratorioAI.Dati.ArcLab.Repository;

/// <inheritdoc cref="IRepositoryTitoliControlli" />
/// <remarks>10/12/2026. SOLA LETTURA su ArcLab: solo SELECT.</remarks>
public class RepositoryTitoliControlli : IRepositoryTitoliControlli
{
    private readonly IFabbricaConnessioniArcLab _fabbrica;

    public RepositoryTitoliControlli(IFabbricaConnessioniArcLab fabbrica) => _fabbrica = fabbrica;

    public async Task<IReadOnlyList<ControlloArcLabTitolo>> ControlliAttiviAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT c.IdControllo, LTRIM(RTRIM(CONVERT(nvarchar(1000), c.Controllo))) AS Titolo
            FROM Controllo c
            WHERE c.Attivo = 1
            ORDER BY c.IdControllo
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        return (await cn.QueryAsync<ControlloArcLabTitolo>(new CommandDefinition(sql, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<RigaParametroControllo>> RigheAsync(IReadOnlyCollection<int>? idControlli, CancellationToken ct = default)
    {
        var filtro = idControlli is null ? "" : "AND rm.IdControllo IN (SELECT CAST(value AS int) FROM STRING_SPLIT(@Ids, ','))";
        var sql = $"""
            SELECT rm.IdControllo, rm.IdRigametodo, m.IdParametro,
                   LTRIM(RTRIM(ISNULL(p.NomeParametro, ''))) AS NomeParametro,
                   tp.TipoParametro,
                   LTRIM(RTRIM(CONVERT(nvarchar(400), rm.DenominazioneRiga))) AS DenominazioneRiga,
                   LTRIM(RTRIM(m.Acronimo)) AS Acronimo
            FROM rigametodo rm
                INNER JOIN Controllo c ON c.IdControllo = rm.IdControllo AND c.Attivo = 1
                INNER JOIN metodo m ON m.IdMetodo = rm.IdMetodo
                INNER JOIN Parametro p ON p.IdParametro = m.IdParametro
                LEFT JOIN TipoParametro tp ON tp.IdTipoParametro = p.IdTipoParametro
            WHERE m.IdParametro IS NOT NULL {filtro}
            ORDER BY rm.IdControllo, rm.IdRigametodo
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        var ids = idControlli is null ? null : string.Join(",", idControlli);
        return (await cn.QueryAsync<RigaParametroControllo>(new CommandDefinition(sql, new { Ids = ids }, commandTimeout: 120, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MatricePrevalenteControllo>> MatriciPrevalentiAsync(CancellationToken ct = default)
    {
        // Campione → Lotto → commessa (IDControllo): la matrice più frequente di ogni controllo attivo, su tutti gli anni.
        const string sql = """
            WITH x AS (
                SELECT cm.IDControllo AS IdControllo, ca.IdMatrice, COUNT(*) AS n,
                       ROW_NUMBER() OVER (PARTITION BY cm.IDControllo ORDER BY COUNT(*) DESC, ca.IdMatrice) AS rn,
                       SUM(COUNT(*)) OVER (PARTITION BY cm.IDControllo) AS tot
                FROM Campione ca
                    INNER JOIN Lotto lo ON lo.IdLotto = ca.IdLotto
                    INNER JOIN commessa cm ON cm.IdCommessa = lo.IdCommessa
                    INNER JOIN Controllo c ON c.IdControllo = cm.IDControllo AND c.Attivo = 1
                WHERE ca.IdMatrice IS NOT NULL
                GROUP BY cm.IDControllo, ca.IdMatrice)
            SELECT x.IdControllo, x.IdMatrice, LTRIM(RTRIM(CONVERT(nvarchar(300), mt.Matrice))) AS Matrice, x.n AS Campioni, x.tot AS Totale
            FROM x INNER JOIN matrice mt ON mt.IdMatrice = x.IdMatrice
            WHERE x.rn = 1
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        return (await cn.QueryAsync<MatricePrevalenteControllo>(new CommandDefinition(sql, commandTimeout: 180, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyDictionary<int, int>> CampioniDalAsync(DateTime dal, CancellationToken ct = default)
    {
        const string sql = """
            SELECT cm.IDControllo AS IdControllo, COUNT(*) AS Campioni
            FROM Campione ca
                INNER JOIN Lotto lo ON lo.IdLotto = ca.IdLotto
                INNER JOIN commessa cm ON cm.IdCommessa = lo.IdCommessa
            WHERE lo.DataRic >= @Dal AND cm.IDControllo IS NOT NULL
            GROUP BY cm.IDControllo
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        var righe = await cn.QueryAsync<(int IdControllo, int Campioni)>(new CommandDefinition(sql, new { Dal = dal }, commandTimeout: 120, cancellationToken: ct));
        return righe.ToDictionary(r => r.IdControllo, r => r.Campioni);
    }

    public async Task<IReadOnlyList<string>> AcronimiAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT DISTINCT LTRIM(RTRIM(m.Acronimo))
            FROM metodo m
            WHERE m.Acronimo IS NOT NULL AND LTRIM(RTRIM(m.Acronimo)) <> ''
              AND EXISTS (SELECT 1 FROM rigametodo rm INNER JOIN Controllo c ON c.IdControllo = rm.IdControllo AND c.Attivo = 1
                          WHERE rm.IdMetodo = m.IdMetodo)
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        return (await cn.QueryAsync<string>(new CommandDefinition(sql, cancellationToken: ct))).ToList();
    }
}
