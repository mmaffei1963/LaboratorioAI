using System.Globalization;
using System.Net;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Approvazione dei prezzi sotto il minimo (02/12/2026, decisione di Mirko). Vale per i preventivi analisi e per le
/// analisi a pagamento dei preventivi di consulenza: se il prezzo unitario finale di una riga è sotto il prezzo minimo
/// (commesse attive, altrimenti listino) serve l'approvazione di chi ha il permesso preventivi.approva; a chi approva
/// arriva un'e-mail (indirizzi in Impostazioni documenti, «Preventivi.EmailApprovatori»).
/// Non registrato nel contenitore: i controller lo creano con ActivatorUtilities.
/// </summary>
public class ApprovazionePrezziMinimi
{
    public const string ChiaveEmailApprovatori = "Preventivi.EmailApprovatori";
    public const string EmailApprovatoriPredefinite = "mmaffei@mare-a.com; dbertozzi@mare-a.com";

    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private readonly ServizioPrezziMinimi _minimi;
    private readonly IRepositoryControlli _controlli;
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IServizioEmail _email;
    private readonly ILogger<ApprovazionePrezziMinimi> _log;

    public ApprovazionePrezziMinimi(IRepositoryCommesse commesse, IRepositoryControlli controlli, ContestoLaboratorioAI ctx,
        IServizioEmail email, ILogger<ApprovazionePrezziMinimi> log)
    {
        _minimi = new ServizioPrezziMinimi(commesse, controlli);
        _controlli = controlli;
        _ctx = ctx;
        _email = email;
        _log = log;
    }

    // ── Preventivi analisi ───────────────────────────────────────────

    /// <summary>Prezzo unitario finale della riga (sconto compreso).</summary>
    public static decimal PrezzoUnitario(RigaPreventivo r) =>
        Math.Round(r.PrezzoFinale / (r.Quantita < 1 ? 1 : r.Quantita), 2, MidpointRounding.AwayFromZero);

    /// <summary>Calcola minimo e «sotto il minimo» di ogni riga e il flag RichiedeApprovazione. Le voci accessorie sono libere.</summary>
    public async Task AggiornaAsync(Preventivo p, CancellationToken ct)
    {
        var daVerificare = p.Righe.Where(r => r.Tipo != TipoRigaPreventivo.Accessorio).ToList();
        var minimi = await _minimi.MinimiAsync(daVerificare.SelectMany(r => AnalisiConsulenza.IdControlli(r.IdControlloArcLab, r.IdControlliOrigine)), ct);
        var costiProposte = await CostiProposteAsync(daVerificare, ct);
        foreach (var r in p.Righe)
        {
            if (r.Tipo == TipoRigaPreventivo.Accessorio) { r.PrezzoMinimo = null; r.SottoMinimo = false; r.RiferimentoMinimo = null; continue; }
            // 09/12/2026: per la proposta di controllo i costi dei metodi si rileggono dalla proposta salvata (listino ArcLab
            // di oggi per i metodi esistenti), non dalla copia arrivata dal browser.
            var costi = r.Tipo == TipoRigaPreventivo.PropostaControllo && r.IdPropostaControllo is int idp && costiProposte.TryGetValue(idp, out var cp)
                ? cp : r.Metodi.Select(m => m.CostoMetodoEuro).ToList();
            var v = ServizioPrezziMinimi.Verifica(AnalisiConsulenza.IdControlli(r.IdControlloArcLab, r.IdControlliOrigine),
                costi, PrezzoUnitario(r), minimi);
            if (r.Tipo == TipoRigaPreventivo.PropostaControllo && r.IdPropostaControllo is int idp2 && v.Minimo is not null)
                v = v with { Riferimento = $"listino della proposta {ProposteNeiPreventivi.Codice(idp2)} (somma dei costi dei metodi)" };
            r.PrezzoMinimo = v.Minimo;
            r.SottoMinimo = v.SottoMinimo;
            r.RiferimentoMinimo = Tronca(v.Riferimento, 300);
        }
        p.RichiedeApprovazione = p.Righe.Any(r => r.SottoMinimo);
    }

    /// <summary>
    /// 09/12/2026: costi dei metodi delle proposte di controllo usate nelle righe: per i metodi ArcLab il costo di oggi
    /// (metodo.CostoMetodoEuro), altrimenti quello scritto nella proposta (definizione-proposta-controlli-preventivi.md §3).
    /// </summary>
    private async Task<Dictionary<int, List<decimal?>>> CostiProposteAsync(IEnumerable<RigaPreventivo> righe, CancellationToken ct)
    {
        var ids = righe.Where(r => r.Tipo == TipoRigaPreventivo.PropostaControllo && r.IdPropostaControllo is > 0)
            .Select(r => r.IdPropostaControllo!.Value).Distinct().ToList();
        if (ids.Count == 0) return new();
        var righeProposte = await _ctx.ProposteRigheMetodo.AsNoTracking()
            .Where(x => ids.Contains(x.IdPropostaControllo))
            .Select(x => new { x.IdPropostaControllo, x.IdMetodoArcLab, x.CostoMetodoEuro })
            .ToListAsync(ct);
        var costiOggi = (await _controlli.MetodiCatalogoAsync(null, ct)).GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.First().Costo);
        return righeProposte.GroupBy(x => x.IdPropostaControllo).ToDictionary(g => g.Key,
            // 09/12/2026: i metodi nuovi (senza ID ArcLab) valgono il costo proposto; solo le righe attive (filtro del contesto)
            g => g.Select(x => x.IdMetodoArcLab is int idm && costiOggi.TryGetValue(idm, out var c) && c is not null ? c : x.CostoMetodoEuro).ToList());
    }

    public static string Impronta(Preventivo p) => ServizioPrezziMinimi.Impronta(p.Righe.Where(r => r.SottoMinimo)
        .Select(r => ($"{(int)r.Tipo}:{r.IdControlloArcLab}:{r.IdControlliOrigine}:{r.IdInsediamentoArcLab}:{r.Descrizione}", PrezzoUnitario(r))));

    /// <summary>Vero se non serve approvazione, oppure se è stata data per queste stesse righe e questi prezzi.</summary>
    public static bool Approvato(Preventivo p) =>
        !p.RichiedeApprovazione || (p.IdUtenteApprovatore is not null && p.ImprontaApprovazione == Impronta(p));

    public Task AvvisaApprovatoriAsync(Preventivo p, string richiedente, CancellationToken ct)
    {
        var numero = p.Numero is int n ? $"{p.Anno}/{n:000}" : $"bozza {p.IdPreventivo}";
        var righe = p.Righe.Where(r => r.SottoMinimo).Select(r =>
            (r.Descrizione ?? "", PrezzoUnitario(r), r.PrezzoMinimo ?? 0m, r.RiferimentoMinimo));
        return InviaAsync($"Preventivo analisi {numero} – {p.ClienteRagioneSociale}", "Preventivi", richiedente, righe, ct);
    }

    // ── Preventivi di consulenza ─────────────────────────────────────

    /// <summary>Come <see cref="AggiornaAsync(Preventivo, CancellationToken)"/> per le analisi a pagamento di un contratto di consulenza.</summary>
    public async Task AggiornaAsync(PreventivoConsulenza p, CancellationToken ct)
    {
        var aPagamento = p.Analisi.Where(a => a.Modalita == ModalitaAnalisiConsulenza.APagamento).ToList();
        var minimi = await _minimi.MinimiAsync(aPagamento.SelectMany(a => a.IdControlli()), ct);
        foreach (var a in p.Analisi)
        {
            if (a.Modalita != ModalitaAnalisiConsulenza.APagamento) { a.PrezzoMinimo = null; a.SottoMinimo = false; a.RiferimentoMinimo = null; continue; }
            // Le analisi di consulenza non copiano il costo dei metodi: senza controllo ArcLab non c'è un minimo.
            var v = ServizioPrezziMinimi.Verifica(a.IdControlli(), Array.Empty<decimal?>(), a.Prezzo, minimi);
            a.PrezzoMinimo = v.Minimo;
            a.SottoMinimo = v.SottoMinimo;
            a.RiferimentoMinimo = Tronca(v.Riferimento, 300);
        }
        p.RichiedeApprovazione = p.Analisi.Any(a => a.SottoMinimo);
    }

    public static string Impronta(PreventivoConsulenza p) => ServizioPrezziMinimi.Impronta(p.Analisi.Where(a => a.SottoMinimo)
        .Select(a => ($"{a.IdControlloArcLab}:{a.IdControlliOrigine}:{a.Descrizione}", a.Prezzo)));

    public static bool Approvato(PreventivoConsulenza p) =>
        !p.RichiedeApprovazione || (p.IdUtenteApprovatore is not null && p.ImprontaApprovazione == Impronta(p));

    /// <summary>Richiesta già fatta per queste stesse analisi e prezzi (in attesa).</summary>
    public static bool InAttesa(PreventivoConsulenza p) =>
        p.RichiedeApprovazione && !Approvato(p) && p.ImprontaRichiestaApprovazione == Impronta(p);

    public Task AvvisaApprovatoriAsync(PreventivoConsulenza p, string richiedente, CancellationToken ct)
    {
        var righe = p.Analisi.Where(a => a.SottoMinimo).Select(a => (a.Descrizione, a.Prezzo, a.PrezzoMinimo ?? 0m, a.RiferimentoMinimo));
        return InviaAsync($"Contratto di consulenza {p.NumeroCompleto} – {p.RagioneSociale}",
            "Preventivi consulenza", richiedente, righe, ct);
    }

    // ── E-mail ───────────────────────────────────────────────────────

    private async Task InviaAsync(string titolo, string sezione, string richiedente,
        IEnumerable<(string Descrizione, decimal Prezzo, decimal Minimo, string? Riferimento)> righe, CancellationToken ct)
    {
        try
        {
            var conf = await _ctx.Configurazioni.AsNoTracking().FirstOrDefaultAsync(x => x.Chiave == ChiaveEmailApprovatori, ct);
            var indirizzi = (string.IsNullOrWhiteSpace(conf?.Valore) ? EmailApprovatoriPredefinite : conf!.Valore!)
                .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (indirizzi.Count == 0) return;
            var e = (string s) => WebUtility.HtmlEncode(s);
            var tabella = string.Join("", righe.Select(r =>
                $"<tr><td style=\"padding:4px 8px;border-bottom:1px solid #ddd\">{e(r.Descrizione)}</td>" +
                $"<td style=\"padding:4px 8px;border-bottom:1px solid #ddd;text-align:right\">{r.Prezzo.ToString("N2", It)} €</td>" +
                $"<td style=\"padding:4px 8px;border-bottom:1px solid #ddd;text-align:right\">{r.Minimo.ToString("N2", It)} €</td>" +
                $"<td style=\"padding:4px 8px;border-bottom:1px solid #ddd;color:#666\">{e(r.Riferimento ?? "")}</td></tr>"));
            var corpo = $"""
                <p>{e(richiedente)} chiede l'approvazione di <b>{e(titolo)}</b>: alcune righe hanno un prezzo sotto il minimo praticato.</p>
                <table style="border-collapse:collapse;font-size:13px">
                <tr><th style="text-align:left;padding:4px 8px">Riga</th><th style="text-align:right;padding:4px 8px">Prezzo</th>
                <th style="text-align:right;padding:4px 8px">Minimo</th><th style="text-align:left;padding:4px 8px">Riferimento del minimo</th></tr>
                {tabella}
                </table>
                <p>Per approvare: LaboratorioAI → {e(sezione)}, filtro «da approvare» (o il numero sulla home), apri il preventivo e premi «Approva».</p>
                """;
            await _email.InviaAsync(indirizzi, "Approvazione prezzi – " + titolo, corpo, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // L'e-mail è un avviso: se non parte, la richiesta resta comunque registrata e visibile.
            _log.LogWarning(ex, "E-mail di richiesta approvazione prezzi non inviata ({Titolo})", titolo);
        }
    }

    private static string? Tronca(string? s, int max) => s is null || s.Length <= max ? s : s[..max];
}
