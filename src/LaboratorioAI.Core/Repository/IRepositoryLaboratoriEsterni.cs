using LaboratorioAI.Core.Modelli;

namespace LaboratorioAI.Core.Repository;

/// <summary>Interrogazione delle prove affidate a laboratori esterni.</summary>
public interface IRepositoryLaboratoriEsterni
{
    /// <summary>Laboratori esterni a cui risulta assegnato almeno un metodo.</summary>
    Task<IReadOnlyList<VoceAnagrafica>> LaboratoriAsync(CancellationToken ct = default);

    /// <summary>
    /// 11/12/2026 (Mirko): tutti i laboratori di LabEsterno, attivi e no, anche senza prove, con il numero di righe di
    /// prova in ArcLab: per il menu «Aggiungi laboratorio» dei monitorati ACCREDIA.
    /// </summary>
    Task<IReadOnlyList<LaboratorioPerMonitoraggio>> LaboratoriPerMonitoraggioAsync(CancellationToken ct = default);

    /// <summary>
    /// Tutti i laboratori esterni con la relativa frase (LabEsterno.Frase), da usare
    /// nei preventivi per comporre i metodi in subappalto a campo libero.
    /// </summary>
    Task<IReadOnlyList<VoceLaboratorioEsterno>> LaboratoriConFraseAsync(CancellationToken ct = default);

    /// <summary>
    /// 06/11/2026: prove da inviare al laboratorio esterno: campioni non certificati, data analisi (ricevimento +
    /// ritardo analisi) nel periodo, prove del laboratorio non ancora esitate e non escluse/annullate.
    /// </summary>
    /// <summary>
    /// 02/12/2026: i campioni di un lotto (per le richieste di analisi ai laboratori esterni), con cliente e insediamento.
    /// </summary>
    Task<IReadOnlyList<CampioneDelLotto>> CampioniDelLottoAsync(string codLotto, CancellationToken ct = default);

    Task<IReadOnlyList<ProvaDaInviare>> ProveDaInviareAsync(int idLabEsterno, DateTime dal, DateTime al, CancellationToken ct = default);

    /// <summary>
    /// 30/12/2026: prove affidate a un laboratorio (o a tutti, <paramref name="idLabEsterno"/> null) con data di analisi nel
    /// periodo, con cliente e sede separati. 31/12/2026: anche quelle già esitate o con il campione certificato
    /// (<see cref="ProvaCampioneEsterno.InAttesa"/> falso), così si vedono i campioni andati al laboratorio senza un invio
    /// registrato. Escluse solo le prove «escluse dal rapporto».
    /// </summary>
    Task<IReadOnlyList<ProvaCampioneEsterno>> ProveEsterneNelPeriodoAsync(int? idLabEsterno, DateTime dal, DateTime al, CancellationToken ct = default);

    /// <summary>30/12/2026: le prove (affidate a laboratori esterni) dei campioni indicati, con cliente e sede.</summary>
    Task<IReadOnlyList<ProvaCampioneEsterno>> ProveDeiCampioniAsync(IReadOnlyCollection<int> idCampioni, CancellationToken ct = default);

    /// <summary>Prove e riepilogo per metodo nel periodo indicato.</summary>
    Task<EsitoLaboratoriEsterni> InterrogaAsync(
        CriteriLaboratoriEsterni criteri, CancellationToken ct = default);
}

/// <summary>Campione di un lotto ArcLab con i dati per la richiesta a un laboratorio esterno (02/12/2026).</summary>
public sealed class CampioneDelLotto
{
    public int IdCampione { get; set; }
    public string NumeroCampione { get; set; } = "";
    public string? DenominazioneCampione { get; set; }
    public string? Matrice { get; set; }
    public DateTime? DataRicezione { get; set; }
    public int? IdCliente { get; set; }
    public string? RagioneSociale { get; set; }
    public string? NomeInsediamento { get; set; }
    public string? IndirizzoInsediamento { get; set; }
}
