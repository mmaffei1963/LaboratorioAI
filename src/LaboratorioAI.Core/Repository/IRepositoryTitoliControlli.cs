namespace LaboratorioAI.Core.Repository;

// 10/12/2026: dati ArcLab per i titoli dei controlli per il cliente (docs/definizioni/analisi-titoli-cliente-controlli.md §2).
// SOLA LETTURA.

public sealed record ControlloArcLabTitolo(int IdControllo, string Titolo);

/// <summary>Una riga (prova) di un controllo attivo con il suo parametro.</summary>
public sealed record RigaParametroControllo(int IdControllo, int IdRigametodo, int IdParametro, string NomeParametro, string? TipoParametro,
    string? DenominazioneRiga, string? Acronimo);

/// <summary>Matrice più frequente nei campioni del controllo (tutti gli anni) e quanti campioni ha.</summary>
public sealed record MatricePrevalenteControllo(int IdControllo, int IdMatrice, string Matrice, int Campioni, int Totale);

public interface IRepositoryTitoliControlli
{
    Task<IReadOnlyList<ControlloArcLabTitolo>> ControlliAttiviAsync(CancellationToken ct = default);
    /// <summary>Righe dei controlli attivi; null = tutti.</summary>
    Task<IReadOnlyList<RigaParametroControllo>> RigheAsync(IReadOnlyCollection<int>? idControlli, CancellationToken ct = default);
    Task<IReadOnlyList<MatricePrevalenteControllo>> MatriciPrevalentiAsync(CancellationToken ct = default);
    /// <summary>Campioni ricevuti dal giorno indicato, per controllo.</summary>
    Task<IReadOnlyDictionary<int, int>> CampioniDalAsync(DateTime dal, CancellationToken ct = default);
    /// <summary>Acronimi dei metodi ArcLab usati nei controlli attivi (codici interni da non mostrare al cliente).</summary>
    Task<IReadOnlyList<string>> AcronimiAsync(CancellationToken ct = default);
}
