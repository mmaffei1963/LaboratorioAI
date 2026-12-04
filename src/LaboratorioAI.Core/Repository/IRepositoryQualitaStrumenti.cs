using LaboratorioAI.Core.Modelli;

namespace LaboratorioAI.Core.Repository;

/// <summary>
/// Sezione «Qualità» – strumenti (04/12/2026): lettura in SOLA LETTURA da ArcLab di apparecchiature, piani di
/// intervento, schede di intervento, metodi collegati e decodifiche.
/// </summary>
public interface IRepositoryQualitaStrumenti
{
    /// <summary>
    /// Elenco delle apparecchiature (con <paramref name="ancheNonInUso"/> anche quelle non in uso), con lo stato delle
    /// scadenze e i piani attivi; con <paramref name="pianiCompleti"/> i piani hanno anche unità, procedura e operatori.
    /// </summary>
    Task<IReadOnlyList<StrumentoElenco>> ElencoAsync(bool ancheNonInUso, DateTime oggi, CancellationToken ct = default, bool pianiCompleti = false);

    /// <summary>Scheda completa di un'apparecchiatura; null se non esiste.</summary>
    Task<SchedaStrumento?> SchedaAsync(int idApparecchio, CancellationToken ct = default);
}
