using LaboratorioAI.Core.Offerte;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Core.TitoliCliente;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Dati.LaboratorioAI;

/// <inheritdoc cref="IFonteLaboratoriPerCliente" />
/// <remarks>10/12/2026. Una lettura per richiesta (servizio scoped): i dati di ArcLab sono sempre quelli attuali.</remarks>
public class FonteLaboratoriPerCliente : IFonteLaboratoriPerCliente
{
    private readonly IRepositoryLaboratoriEsterni _arcLab;
    private readonly IRepositorySigleLaboratori _sigle;
    private readonly ContestoLaboratorioAI _db;
    private LaboratoriEsterniPerCliente? _caricati;

    public FonteLaboratoriPerCliente(IRepositoryLaboratoriEsterni arcLab, IRepositorySigleLaboratori sigle, ContestoLaboratorioAI db)
    {
        _arcLab = arcLab;
        _sigle = sigle;
        _db = db;
    }

    public async Task<LaboratoriEsterniPerCliente> CaricaAsync(CancellationToken ct = default)
    {
        if (_caricati is not null) return _caricati;
        var labs = await _arcLab.LaboratoriConFraseAsync(ct);
        var parole = (await _sigle.ElencoAttiveAsync(ct)).SelectMany(s => s.ElencoParole());
        // 11/12/2026: titoli dei controlli confermati (Commerciale › Titoli per il cliente), per i documenti del cliente.
        // 15/12/2026: un titolo riproposto non ancora riconfermato manda al cliente il titolo confermato di prima.
        var titoli = await _db.TitoliPerCliente.AsNoTracking().Where(t => t.Attivo && (t.Confermato || t.TitoloConfermatoPrecedente != null))
            .Select(t => new TitoloConfermatoCliente(t.IdControlloArcLab, t.Confermato ? t.TitoloCliente : t.TitoloConfermatoPrecedente!, t.TitoloArcLabAllaConferma)).ToListAsync(ct);
        return _caricati = new LaboratoriEsterniPerCliente(labs, parole, titoli);
    }
}
