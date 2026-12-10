using LaboratorioAI.Core.Offerte;

namespace LaboratorioAI.Core.Servizi;

/// <summary>
/// Carica i laboratori esterni di ArcLab (nome, Frase, Attivo) e le parole chiave delle «Sigle laboratori esterni»,
/// per la regola Attivo + Frase e per i testi dei documenti del cliente (10/12/2026). Sola lettura su ArcLab.
/// </summary>
public interface IFonteLaboratoriPerCliente
{
    Task<LaboratoriEsterniPerCliente> CaricaAsync(CancellationToken ct = default);
}
