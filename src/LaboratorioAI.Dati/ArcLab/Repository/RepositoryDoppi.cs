using Dapper;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Core.Repository;

namespace LaboratorioAI.Dati.ArcLab.Repository;

/// <inheritdoc cref="IRepositoryDoppi" />
/// <remarks>
/// SOLA LETTURA su ArcLab (05/12/2026, claude/definizione-qualita-doppi.md). Stessi filtri delle query Access che
/// riempivano DatiAnalisiXCQ (micro), DatiAnalisiXCQChimicaMPN (chimici) e DatiAnalisiXCQMPN (MPN) e dei report:
/// metodo.IdTipoMetodo = 1; operatore = prove.OperatoreFine → mansione → Organico. I calcoli (Kp, log, G, χ², limiti)
/// sono in Core (<see cref="ProvaDoppio"/>).
/// </remarks>
public class RepositoryDoppi : IRepositoryDoppi
{
    private readonly IFabbricaConnessioniArcLab _fabbrica;

    public RepositoryDoppi(IFabbricaConnessioniArcLab fabbrica) => _fabbrica = fabbrica;

    public async Task<IReadOnlyList<ProvaDoppio>> ProveAsync(TipoDoppio tipo, DateTime dal, DateTime al, CancellationToken ct = default)
    {
        var (valori, filtro) = tipo switch
        {
            TipoDoppio.Micro => (
                "CAST(pr.Valore1 AS float) AS V1, CAST(pr.Valore2 AS float) AS V2",
                """
                pr.DataFineProva >= @Dal AND pr.DataFineProva < @AlFine
                AND pr.Valore1 > 14 AND pr.Valore2 > 14 AND pr.Valore1 < TRY_CONVERT(float, REPLACE(CONVERT(nvarchar(50), m.MaxColonie), ',', '.'))
                AND pr.Valore2 < TRY_CONVERT(float, REPLACE(CONVERT(nvarchar(50), m.MaxColonie), ',', '.'))
                """),
            TipoDoppio.Chimici => (
                "CAST(pr.ValoreMisurato AS float) AS V1, CAST(pr.ValoreMisurato2 AS float) AS V2",
                """
                pr.DataInizioProva >= @Dal AND pr.DataInizioProva < @AlFine
                AND par.IdTipoParametro = 1
                AND pr.ValoreMisurato2 IS NOT NULL AND pr.ValoreCalcolato2 IS NOT NULL
                AND ISNULL(pr.MinoreDi, 0) = 0
                AND (NOT EXISTS (SELECT 1 FROM DatiIncertezza di WHERE di.IdMetodo = m.IdMetodo)
                     OR EXISTS (SELECT 1 FROM DatiIncertezza di WHERE di.IdMetodo = m.IdMetodo AND ISNULL(di.Scaduto, 0) = 0))
                """),
            _ => (
                "CAST(pr.ValoreCalcolato AS float) AS V1, CAST(pr.ValoreCalcolato2 AS float) AS V2",
                """
                pr.DataInizioProva >= @Dal AND pr.DataInizioProva < @AlFine
                AND par.IdTipoParametro = 2
                AND pr.LimFidInf IS NOT NULL AND u.UnitaMisura = 'MPN/100g' AND pr.ValoreCalcolato2 IS NOT NULL
                """)
        };
        var sql = $"""
            SELECT {(int)tipo} AS Tipo, pr.IdProva, m.IdMetodo, m.IdParametro, CONVERT(nvarchar(300), par.NomeParametro) AS NomeParametro,
                   CONVERT(nvarchar(300), m.DescrMetodo) AS DescrMetodo, CONVERT(nvarchar(500), m.RifBiblio) AS RifBiblio,
                   TRY_CONVERT(float, REPLACE(LTRIM(RTRIM(CONVERT(nvarchar(50), m.Precisione))), ',', '.')) AS Precisione,
                   TRY_CONVERT(int, TRY_CONVERT(float, REPLACE(LTRIM(RTRIM(CONVERT(nvarchar(50), m.MaxColonie))), ',', '.'))) AS MaxColonie,
                   CONVERT(nvarchar(50), lo.CodLotto) AS CodLotto, CONVERT(nvarchar(50), ca.CodCampione) AS CodCampione,
                   lo.DataRic AS DataRicevimento, pr.DataInizioProva, pr.DataFineProva,
                   t9.TipoMatrice19036, mx.Matrice, u.UnitaMisura,
                   o.IdOrganico AS IdOperatore, LTRIM(RTRIM(ISNULL(o.CognomeOrg, '') + ' ' + ISNULL(o.NomeOrg, ''))) AS Operatore,
                   o.FineProf AS FineServizioOperatore,
                   {valori}, pr.TubiPositivi AS Tubi1, pr.TubiPositivi2 AS Tubi2
            FROM prove pr
                JOIN rigametodo rm ON rm.IdRigametodo = pr.IdRigaMetodo
                JOIN metodo m ON m.IdMetodo = rm.IdMetodo
                JOIN Parametro par ON par.IdParametro = m.IdParametro
                JOIN Campione ca ON ca.IdCampione = pr.IdCampione
                JOIN Lotto lo ON lo.IdLotto = ca.IdLotto
                LEFT JOIN matrice mx ON mx.IdMatrice = ca.IdMatrice
                LEFT JOIN TipoMatrice19036 t9 ON t9.IdTipoMatrice19036 = mx.IdTipoMatrice19036
                LEFT JOIN Unitadimisura u ON u.IdUnita = rm.IdUnita
                LEFT JOIN mansione ms ON ms.IdMansione = pr.OperatoreFine
                LEFT JOIN Organico o ON o.IdOrganico = ms.IdOrganico
            WHERE m.IdTipoMetodo = 1 AND {filtro}
            ORDER BY par.NomeParametro, m.IdMetodo, pr.{(tipo == TipoDoppio.Micro ? "DataFineProva" : "DataInizioProva")} DESC, pr.IdProva DESC
            """;
        using var cn = await _fabbrica.ApriAsync(ct);
        return (await cn.QueryAsync<ProvaDoppio>(new CommandDefinition(sql,
            new { Dal = dal.Date, AlFine = al.Date.AddDays(1) }, cancellationToken: ct, commandTimeout: 120))).ToList();
    }
}
