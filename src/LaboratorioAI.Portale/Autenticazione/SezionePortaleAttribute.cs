using LaboratorioAI.Dati.Portale;

namespace LaboratorioAI.Portale.Autenticazione;

/// <summary>
/// 20/12/2026 («Pubblicazione nel portale», definizione-pubblicazione-portale.md): l'azione appartiene a una sezione del
/// portale. Se per il cliente della sessione la sezione è spenta (o è solo per i clienti di prova e lui non c'è) la
/// risposta è «Sezione non disponibile». Gli operatori MARE.A passano sempre. Va dopo [RichiedeSessione].
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class SezionePortaleAttribute : Attribute, Microsoft.AspNetCore.Mvc.Filters.IAsyncActionFilter, Microsoft.AspNetCore.Mvc.Filters.IOrderedFilter
{
    public SezionePortaleAttribute(string codice) => Codice = codice;

    public string Codice { get; }

    // Dopo RichiedeSessione (sessione scaduta = 401 prima di tutto).
    public int Order => 10;

    public async Task OnActionExecutionAsync(
        Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext contesto,
        Microsoft.AspNetCore.Mvc.Filters.ActionExecutionDelegate successivo)
    {
        var servizi = contesto.HttpContext.RequestServices;
        var sessione = servizi.GetRequiredService<IContestoSessione>();
        if (sessione.Autenticato && !sessione.Operatore)
        {
            var sezioni = servizi.GetRequiredService<ServizioSezioniPortale>();
            if (!await sezioni.VisibileAsync(Codice, sessione.IdCliente, false, contesto.HttpContext.RequestAborted))
            {
                contesto.Result = new Microsoft.AspNetCore.Mvc.JsonResult(new { messaggio = "Sezione non disponibile." })
                {
                    StatusCode = StatusCodes.Status404NotFound
                };
                return;
            }
        }
        await successivo();
    }
}
