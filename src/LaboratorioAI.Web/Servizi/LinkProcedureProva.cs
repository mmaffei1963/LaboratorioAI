using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Dati.Qualita;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Link dalle pagine Qualità alla PP del metodo (07/12/2026, definizione-qualita-procedure-prova.md, «Collegamenti»).
/// Parte dai collegamenti confermati metodo ArcLab → PP e li estende alle altre revisioni dello stesso metodo
/// (stesso parametro e riferimento normativo, <see cref="MotorePt.ChiaveMetodo"/>), come nelle altre pagine Qualità.
/// </summary>
public sealed class LinkProcedureProva
{
    private readonly ServizioProcedureProva _servizio;
    private (IReadOnlyDictionary<int, string> PerMetodo, IReadOnlyDictionary<string, string> PerChiave)? _cache;

    public LinkProcedureProva(ServizioProcedureProva servizio) => _servizio = servizio;

    /// <summary>Codice PP per IdMetodo e per chiave «parametro|riferimento».</summary>
    public async Task<(IReadOnlyDictionary<int, string> PerMetodo, IReadOnlyDictionary<string, string> PerChiave)> MappeAsync(CancellationToken ct)
    {
        if (_cache is not null) return _cache.Value;
        var collegati = await _servizio.PpPerMetodiAsync(ct);
        var perMetodo = new Dictionary<int, string>(collegati);
        var perChiave = new Dictionary<string, string>();
        if (collegati.Count > 0)
        {
            var metodi = await _servizio.MetodiArcLabAsync(ct);
            foreach (var m in metodi.Where(m => collegati.ContainsKey(m.IdMetodo)))
                perChiave.TryAdd(MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio), collegati[m.IdMetodo]);
            foreach (var m in metodi)
                if (!perMetodo.ContainsKey(m.IdMetodo) && perChiave.TryGetValue(MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio), out var c))
                    perMetodo[m.IdMetodo] = c;
        }
        _cache = (perMetodo, perChiave);
        return _cache.Value;
    }

    /// <summary>
    /// (08/12/2026, fascicoli metodo in serie) PP per chiave del metodo, con parametro, reparto e revisione vigente, lette una
    /// volta sola per tutti i metodi.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, InfoPpMetodo>> PpPerChiaveAsync(CancellationToken ct)
    {
        var mappe = await MappeAsync(ct);
        if (mappe.PerChiave.Count == 0) return new Dictionary<string, InfoPpMetodo>();
        var elenco = (await _servizio.ElencoAsync(true, ct)).ToDictionary(r => r.Procedura.Codice);
        return mappe.PerChiave.ToDictionary(kv => kv.Key, kv => elenco.TryGetValue(kv.Value, out var r)
            ? new InfoPpMetodo(kv.Value, r.Procedura.Parametro, r.Procedura.Reparto, r.Vigente?.NumeroRevisione, r.Vigente?.DataRevisione)
            : new InfoPpMetodo(kv.Value, null, null, null, null));
    }

    /// <summary>Solo link http/https (il link SharePoint è scritto a mano: niente «javascript:»).</summary>
    public static bool LinkSicuro(string? link) =>
        Uri.TryCreate(link, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);

    /// <summary>Percorso della scheda di una PP (da passare a Url.Content con «~» davanti).</summary>
    public static string Percorso(string codice) => "/Qualita/ProcedureProva/Scheda/" + Uri.EscapeDataString(codice);
}

/// <summary>PP collegata a un metodo: codice, parametro, reparto e revisione vigente (08/12/2026).</summary>
public sealed record InfoPpMetodo(string Codice, string? Parametro, string? Reparto, int? Revisione, DateTime? DataRevisione);
