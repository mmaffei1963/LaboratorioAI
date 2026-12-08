using Dapper;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Core.Repository;

namespace LaboratorioAI.Dati.ArcLab.Repository;

/// <inheritdoc cref="IRepositoryPt" />
/// <remarks>
/// SOLA LETTURA su ArcLab (04/12/2026, claude/definizione-qualita-pt.md). Come le query Access dei report PT:
/// CQ → metodo → Parametro, ProceduraMetodo (IdMetodi) → SigleProcedura, Organico (IdOperatore).
/// Differenza voluta: in Access la join con ProceduraMetodo può duplicare le prove se un metodo ha più procedure;
/// qui si prende UNA procedura per metodo (la attiva più recente), così ogni prova conta una volta sola.
/// 08/12/2026: Qualitativo dal «Tipo metodo» del metodo (TipoMetodo «qualitativo»), per sensibilità e specificità.
/// TipoControllo = 1 («Circuito Valutazione Esterna») è l'unico tipo esistente; Esterno_Interno 1 = esterno, 0 = interno.
/// </remarks>
public class RepositoryPt : IRepositoryPt
{
    private readonly IFabbricaConnessioniArcLab _fabbrica;

    public RepositoryPt(IFabbricaConnessioniArcLab fabbrica) => _fabbrica = fabbrica;

    private const string ApplyProcedura = """
        OUTER APPLY (
            SELECT TOP 1 pm.CodiceRevisione, pm.DataRevisione, CAST(ISNULL(pm.Attivo, 0) AS bit) AS Attivo, sp.SiglaProcedura
            FROM ProceduraMetodo pm LEFT JOIN SigleProcedura sp ON sp.IdSiglaProcedura = pm.IdSiglaProcedura
            WHERE pm.IdMetodi = m.IdMetodo
            ORDER BY ISNULL(pm.Attivo, 0) DESC, pm.DataRevisione DESC, pm.IdMetodoProcedura DESC
        ) pr
        """;

    private const string ColonneMetodo = """
        m.IdMetodo, CONVERT(nvarchar(300), par.NomeParametro) AS NomeParametro, CONVERT(nvarchar(100), m.CodMetodo) AS CodMetodo,
        CONVERT(nvarchar(1000), m.DettagliMetodo) AS DettagliMetodo, CONVERT(nvarchar(500), m.RifBiblio) AS RifBiblio,
        pr.SiglaProcedura, pr.CodiceRevisione, pr.DataRevisione,
        CAST(ISNULL(m.Accreditato, 0) AS bit) AS Accreditato, CAST(ISNULL(pr.Attivo, 0) AS bit) AS ProceduraAttiva,
        CAST(CASE WHEN EXISTS (SELECT 1 FROM TipoMetodo tm WHERE tm.IdTipoMetodo = m.IdTipoMetodo
                                AND CONVERT(nvarchar(100), tm.TipoMetodo) LIKE '%qualitativ%') THEN 1 ELSE 0 END AS bit) AS Qualitativo
        """;

    public async Task<IReadOnlyList<ProvaPt>> ProveAsync(DateTime dal, bool? esterni, bool soloAccreditatiAttivi, CancellationToken ct = default)
    {
        var sql = $"""
            SELECT cq.IDQM AS IdQm, cq.DataArrivo AS Data, cq.NumeroCampione,
                   CAST(CASE WHEN cq.Esterno_Interno = 1 THEN 1 ELSE 0 END AS bit) AS Esterno,
                   {ColonneMetodo},
                   cq.IdOperatore, LTRIM(RTRIM(ISNULL(o.CognomeOrg, '') + ' ' + ISNULL(o.NomeOrg, ''))) AS Operatore,
                   o.FineProf AS FineServizioOperatore,
                   CAST(cq.Risultato_trovato AS float) AS Trovato, CAST(cq.Risultato_atteso AS float) AS Atteso,
                   CAST(cq.Z_Score AS float) AS Z,
                   cq.Circuito, cq.Matrice, cq.Commenti,
                   cq.[Azioni Intraprese] AS AzioniIntraprese, cq.[Esito delle azioni] AS EsitoAzioni
            FROM CQ cq
                JOIN metodo m ON m.IdMetodo = cq.IDmetodo
                LEFT JOIN Parametro par ON par.IdParametro = m.IdParametro
                LEFT JOIN Organico o ON o.IdOrganico = cq.IdOperatore
                {ApplyProcedura}
            WHERE cq.Tipocontrollo = 1
              AND cq.DataArrivo >= @Dal
              {(esterni is null ? "" : "AND cq.Esterno_Interno = @EI")}
              {(soloAccreditatiAttivi ? "AND ISNULL(m.Accreditato, 0) = 1 AND ISNULL(pr.Attivo, 0) = 1" : "")}
            ORDER BY par.NomeParametro, cq.DataArrivo, cq.IDQM
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        return (await cn.QueryAsync<ProvaPt>(new CommandDefinition(sql,
            new { Dal = dal, EI = esterni == true ? 1 : 0 }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<ProvaPt>> MetodiAccreditatiAsync(CancellationToken ct = default)
    {
        var sql = $"""
            SELECT {ColonneMetodo}
            FROM metodo m
                LEFT JOIN Parametro par ON par.IdParametro = m.IdParametro
                {ApplyProcedura}
            WHERE ISNULL(m.Accreditato, 0) = 1 AND ISNULL(pr.Attivo, 0) = 1
            ORDER BY par.NomeParametro, m.CodMetodo
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        return (await cn.QueryAsync<ProvaPt>(new CommandDefinition(sql, cancellationToken: ct))).ToList();
    }
}
