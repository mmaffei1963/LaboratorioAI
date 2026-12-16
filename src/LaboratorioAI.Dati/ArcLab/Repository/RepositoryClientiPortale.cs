using Dapper;
using LaboratorioAI.Core.ClientiPortale;
using LaboratorioAI.Core.Repository;

namespace LaboratorioAI.Dati.ArcLab.Repository;

/// <summary>
/// 16/12/2026: Ricerche → «Codice cliente portale». Legge da ArcLab clienti e sedi (solo SELECT). La partita IVA serve solo
/// a mostrarla e a sapere se il cliente può entrare con le credenziali originali.
/// </summary>
public class RepositoryClientiPortale : IRepositoryClientiPortale
{
    private readonly IFabbricaConnessioniArcLab _fabbrica;

    public RepositoryClientiPortale(IFabbricaConnessioniArcLab fabbrica) => _fabbrica = fabbrica;

    private const string SqlClienti = """
        SELECT CAST(cl.IDCliente AS int)                                                AS IdCliente,
               NULLIF(LTRIM(RTRIM(CAST(cl.CODContabilita AS nvarchar(50)))), '')        AS CodiceCliente,
               LTRIM(RTRIM(CAST(cl.RagioneSociale AS nvarchar(255))))                   AS RagioneSociale,
               NULLIF(LTRIM(RTRIM(CAST(cl.PIVA AS nvarchar(50)))), '')                  AS PartitaIva,
               NULLIF(LTRIM(RTRIM(CAST(cl.CodFisc AS nvarchar(50)))), '')               AS CodiceFiscale,
               CAST(ISNULL(cl.Attivo, 0) AS bit)                                        AS Attivo,
               CAST(cl.email AS nvarchar(400))                                          AS Email
        FROM dbo.Clienti cl
        WHERE cl.RagioneSociale IS NOT NULL
        """;

    private const string SqlSedi = """
        SELECT i.IDInsediamento AS IdInsediamento, i.IDCliente AS IdCliente,
               NULLIF(LTRIM(RTRIM(CAST(i.NomeInsed AS nvarchar(255)))), '')       AS Nome,
               NULLIF(LTRIM(RTRIM(CAST(i.IndirizzoInsed AS nvarchar(255)))), '')  AS Indirizzo,
               NULLIF(LTRIM(RTRIM(CAST(i.CapInsed AS nvarchar(20)))), '')         AS Cap,
               NULLIF(LTRIM(RTRIM(CAST(i.[CittàInsed] AS nvarchar(255)))), '')    AS Comune,
               NULLIF(LTRIM(RTRIM(CAST(i.ProvinciaInsed AS nvarchar(20)))), '')   AS Provincia,
               CAST(CASE WHEN ISNULL(i.NonInUso, 0) = 1 THEN 0 ELSE 1 END AS bit) AS Attiva
        FROM dbo.Insediamento i
        """;

    private sealed class RigaCliente
    {
        public int IdCliente { get; set; }
        public string? CodiceCliente { get; set; }
        public string RagioneSociale { get; set; } = "";
        public string? PartitaIva { get; set; }
        public string? CodiceFiscale { get; set; }
        public bool Attivo { get; set; }
        public string? Email { get; set; }
    }

    private sealed class RigaSede
    {
        public int IdInsediamento { get; set; }
        public int IdCliente { get; set; }
        public string? Nome { get; set; }
        public string? Indirizzo { get; set; }
        public string? Cap { get; set; }
        public string? Comune { get; set; }
        public string? Provincia { get; set; }
        public bool Attiva { get; set; }
    }

    public async Task<IReadOnlyList<ClientePortaleArcLab>> TuttiAsync(CancellationToken ct = default)
    {
        using var cn = await _fabbrica.ApriAsync(ct);
        var clienti = (await cn.QueryAsync<RigaCliente>(new CommandDefinition(SqlClienti, cancellationToken: ct, commandTimeout: 120))).ToList();
        var sedi = (await cn.QueryAsync<RigaSede>(new CommandDefinition(SqlSedi, cancellationToken: ct, commandTimeout: 120))).ToLookup(s => s.IdCliente);
        return clienti.Select(c => new ClientePortaleArcLab(c.IdCliente, c.CodiceCliente, c.RagioneSociale, c.PartitaIva, c.CodiceFiscale, c.Attivo, c.Email,
                sedi[c.IdCliente].OrderBy(s => s.IdInsediamento)
                    .Select(s => new SedePortale(s.IdInsediamento, s.Nome, s.Indirizzo, s.Cap, s.Comune, s.Provincia, s.Attiva)).ToList()))
            .ToList();
    }
}
