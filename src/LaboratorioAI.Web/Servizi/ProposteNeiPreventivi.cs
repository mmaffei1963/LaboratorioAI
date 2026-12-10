using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Offerte;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Proposte di controllo usate nei preventivi (09/12/2026, docs/definizioni/definizione-proposta-controlli-preventivi.md §3).
/// Una proposta si può mettere nel preventivo anche in bozza, ma il preventivo non si invia (stato «inviato»/«accettato»,
/// link di firma al cliente) né si stampa in definitivo finché la proposta non è approvata.
/// </summary>
public static class ProposteNeiPreventivi
{
    /// <summary>Codice leggibile della proposta (es. «P0012»), come nel titolo della riga in offerta.</summary>
    public static string Codice(int idProposta) => $"P{idProposta:0000}";

    /// <summary>Proposte delle righe «proposta controllo» del preventivo, con la versione presa dalla riga.</summary>
    public static IEnumerable<(int? Id, DateTime? Versione)> Di(Preventivo p) =>
        p.Righe.Where(r => r.Tipo == TipoRigaPreventivo.PropostaControllo).Select(r => (r.IdPropostaControllo, r.DataVersioneProposta));

    /// <summary>
    /// Righe proposta che non sono sulla versione approvata della proposta, come testo leggibile: «P0012 «Nome»» (mai
    /// approvata) o «P0012 «Nome» (riga su una versione non approvata: aggiorna la riga)». Vuoto se sono tutte a posto.
    /// 09/12/2026: un preventivo fatto sulla versione approvata resta inviabile anche se intanto la proposta è stata
    /// modificata ed è da riapprovare (decisione di Mirko del 09/12/2026; RegoleProposteControllo.RigaApprovata).
    /// </summary>
    public static async Task<List<string>> NonApprovateAsync(ContestoLaboratorioAI ctx, IEnumerable<(int? Id, DateTime? Versione)> righe, CancellationToken ct)
    {
        var elenco = righe.Where(r => r.Id is > 0).Select(r => (Id: r.Id!.Value, r.Versione)).Distinct().ToList();
        if (elenco.Count == 0) return new();
        var ids = elenco.Select(r => r.Id).Distinct().ToList();
        var proposte = await ctx.ProposteControllo.AsNoTracking()
            .Where(p => ids.Contains(p.IdPropostaControllo)).ToDictionaryAsync(p => p.IdPropostaControllo, ct);
        var esito = new List<string>();
        foreach (var (id, versione) in elenco)
        {
            var p = proposte.GetValueOrDefault(id);
            string? testo = null;
            if (p is null || !p.Attivo) testo = $"{Codice(id)} (proposta non più disponibile)";
            else if (!RegoleProposteControllo.RigaApprovata(p, versione))
                testo = p.VersioneApprovata is null ? $"{Codice(id)} «{p.Controllo}»"
                    : $"{Codice(id)} «{p.Controllo}» (riga su una versione non approvata: aggiorna la riga)";
            if (testo is not null && !esito.Contains(testo)) esito.Add(testo);
        }
        return esito;
    }

    /// <summary>Avviso stampato in cima all'offerta quando ci sono proposte non approvate.</summary>
    public static string AvvisoBozza(IEnumerable<string> nonApprovate) =>
        "BOZZA – NON VALIDA COME OFFERTA: contiene controlli proposti non ancora approvati (" + string.Join(", ", nonApprovate) + ").";
}
