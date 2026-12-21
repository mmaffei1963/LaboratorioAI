using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Primitives;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 21/12/2026 — «Import map» dei file JavaScript con la versione nell'indirizzo (come asp-append-version).
/// Lo script principale di una pagina ha già la versione (?v=…), ma i moduli che importa («import … from './altro.js'»)
/// no: dopo una pubblicazione il browser poteva tenere quelli vecchi in cache e mescolarli con i nuovi.
/// Con la mappa nel &lt;head&gt; del layout il browser chiede ogni modulo con la sua versione (hash del contenuto).
/// La mappa si rifà da sola quando un file di wwwroot/js cambia.
/// </summary>
public sealed class MappaModuliJs
{
    private readonly IWebHostEnvironment _ambiente;
    private readonly IFileVersionProvider _versioni;
    private readonly object _blocco = new();
    private string? _json;
    private string? _pathBase;
    private IChangeToken? _cambio;

    public MappaModuliJs(IWebHostEnvironment ambiente, IFileVersionProvider versioni)
    {
        _ambiente = ambiente; _versioni = versioni;
    }

    /// <summary>JSON della mappa: { "imports": { "/js/x.js": "/js/x.js?v=…", … } }.</summary>
    public string Json(PathString pathBase)
    {
        lock (_blocco)
        {
            if (_json is not null && _pathBase == pathBase.Value && _cambio is { HasChanged: false }) return _json;
            var fp = _ambiente.WebRootFileProvider;
            _cambio = fp.Watch("js/**/*.js");
            var imports = new SortedDictionary<string, string>(StringComparer.Ordinal);
            void Cartella(string percorso)
            {
                foreach (var f in fp.GetDirectoryContents(percorso))
                {
                    var p = $"{percorso}/{f.Name}";
                    if (f.IsDirectory) Cartella(p);
                    else if (f.Name.EndsWith(".js", StringComparison.OrdinalIgnoreCase))
                        imports[$"{pathBase}/{p}"] = _versioni.AddFileVersionToPath(pathBase, "/" + p);
                }
            }
            Cartella("js");
            _json = JsonSerializer.Serialize(new { imports });
            _pathBase = pathBase.Value;
            return _json;
        }
    }
}
