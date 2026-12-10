using LaboratorioAI.Core.Offerte;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;

namespace LaboratorioAI.Dati.LaboratorioAI;

/// <inheritdoc cref="IFonteLaboratoriPerCliente" />
/// <remarks>10/12/2026. Una lettura per richiesta (servizio scoped): i dati di ArcLab sono sempre quelli attuali.</remarks>
public class FonteLaboratoriPerCliente : IFonteLaboratoriPerCliente
{
    private readonly IRepositoryLaboratoriEsterni _arcLab;
    private readonly IRepositorySigleLaboratori _sigle;
    private LaboratoriEsterniPerCliente? _caricati;

    public FonteLaboratoriPerCliente(IRepositoryLaboratoriEsterni arcLab, IRepositorySigleLaboratori sigle)
    {
        _arcLab = arcLab;
        _sigle = sigle;
    }

    public async Task<LaboratoriEsterniPerCliente> CaricaAsync(CancellationToken ct = default)
    {
        if (_caricati is not null) return _caricati;
        var labs = await _arcLab.LaboratoriConFraseAsync(ct);
        var parole = (await _sigle.ElencoAttiveAsync(ct)).SelectMany(s => s.ElencoParole());
        return _caricati = new LaboratoriEsterniPerCliente(labs, parole);
    }
}
