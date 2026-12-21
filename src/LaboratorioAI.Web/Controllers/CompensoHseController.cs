using System.Text.Json;
using ClosedXML.Excel;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Provvigioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// 21/12/2026 (definizione-compenso-hse.md): compenso al partner HSE sui clienti con codice venditore «HSE» in AZW.
/// Periodo, percentuale (15% predefinito) e base (riscosso predefinito, oppure fatturato); eccezioni per cliente; registro dei
/// pagamenti (un periodo pagato non si ricalcola). Permessi: direzione.consulta o provvigioni.gestisci (decisione del 21/12/2026).
/// </summary>
[RichiedeUnoDeiPermessi(Permessi.DirezioneConsulta, Permessi.ProvvigioniGestisci)]
public class CompensoHseController : Controller
{
    private const string Codice = ServizioCompensoPartner.CodiceHse;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ServizioCompensoPartner _servizio;
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IContestoUtente _utente;
    private readonly IServizioAudit _audit;

    public CompensoHseController(ServizioCompensoPartner servizio, ContestoLaboratorioAI ctx, IContestoUtente utente, IServizioAudit audit)
    {
        _servizio = servizio; _ctx = ctx; _utente = utente; _audit = audit;
    }

    private string Operatore => string.IsNullOrWhiteSpace(_utente.NomeCompleto) ? "(sconosciuto)" : _utente.NomeCompleto!;

    /// <summary>Parametri dalla pagina, con i valori predefiniti: dal giorno dopo l'ultimo pagamento (o dall'inizio della collaborazione) a oggi.</summary>
    private async Task<(ParametriCompensoPartner P, List<PagamentoCompensoPartner> Pagamenti)> ParametriAsync(
        DateOnly? dal, DateOnly? al, BaseCompensoPartner? baseScelta, decimal? perc, CancellationToken ct)
    {
        var (inizio, percPredefinita) = await _servizio.ImpostazioniAsync(ct);
        var pagamenti = await _servizio.PagamentiAsync(Codice, ct);
        var prossimo = MotoreCompensoPartner.VerificaPeriodo(pagamenti, inizio, inizio).ProssimoInizio;
        var oggi = DateOnly.FromDateTime(DateTime.Today);
        var d = dal ?? prossimo ?? inizio;
        return (new ParametriCompensoPartner(d, al ?? (oggi < d ? d : oggi), baseScelta ?? BaseCompensoPartner.Riscosso, perc ?? percPredefinita, inizio), pagamenti);
    }

    [HttpGet("/CompensoHse")]
    public async Task<IActionResult> Index(DateOnly? dal, DateOnly? al, BaseCompensoPartner? @base, decimal? perc, CancellationToken ct)
    {
        ViewData["Titolo"] = "Compenso HSE";
        var (p, pagamenti) = await ParametriAsync(dal, al, @base, perc, ct);
        var errore = MotoreCompensoPartner.ParametriNonValidi(p);
        var verifica = MotoreCompensoPartner.VerificaPeriodo(pagamenti, p.Dal, p.Al);
        RisultatoCompensoPartner? r = null;
        ILookup<string, RigaPrestazionePartner>? righe = null;
        List<RigaPagamentoRegistrata>? registrato = null;
        if (errore is null && verifica.Stato == StatoPeriodoCompenso.GiaPagato)
            registrato = JsonSerializer.Deserialize<List<RigaPagamentoRegistrata>>(verifica.Pagamento!.Dettaglio, Json) ?? [];
        else if (errore is null)
        {
            r = await _servizio.CalcolaAsync(Codice, p, ct);
            righe = await _servizio.RighePrestazioniAsync(r.Clienti.SelectMany(c => c.Fatture).Select(f => f.Chiave), ct);
        }
        var eccezioni = await _servizio.EccezioniAsync(Codice, ct);
        return View(new ModelloCompensoHse(p, errore, verifica, r, righe, registrato, pagamenti, eccezioni,
            await _servizio.UltimaImportazioneAzwAsync(ct)));
    }

    // ── Eccezioni per cliente ────────────────────────────────────────

    [HttpPost("/CompensoHse/Eccezione")]
    public async Task<IActionResult> SalvaEccezione(string codiceCliente, TipoEccezioneCompenso tipo, DateOnly? dataDal, string? motivo,
        string? ritorno, CancellationToken ct)
    {
        codiceCliente = (codiceCliente ?? "").Trim();
        var errore = MotoreCompensoPartner.EccezioneNonValida(tipo, dataDal, motivo)
            ?? (await _ctx.AzwClienti.AnyAsync(c => c.CodiceCliente == codiceCliente && c.CodiceVenditore == Codice, ct) ? null : "Il cliente non ha il codice venditore HSE.");
        if (errore is not null) { TempData["Errore"] = errore; return Ritorno(ritorno); }

        var e = await _ctx.EccezioniCompensoPartner.FirstOrDefaultAsync(x => x.CodiceVenditore == Codice && x.CodiceCliente == codiceCliente && x.Attiva, ct);
        var prima = e is null ? null : new { e.Tipo, e.DataDal, e.Motivo };
        if (e is null)
        {
            e = new EccezioneCompensoPartner { CodiceVenditore = Codice, CodiceCliente = codiceCliente, CreataDa = Operatore, IdUtente = _utente.IdUtente, DataCreazione = DateTime.UtcNow };
            _ctx.EccezioniCompensoPartner.Add(e);
        }
        else { e.ModificataDa = Operatore; e.DataModifica = DateTime.UtcNow; }
        e.Tipo = tipo;
        e.DataDal = tipo == TipoEccezioneCompenso.InclusoDal ? dataDal : null;
        e.Motivo = motivo!.Trim();
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Provvigioni, prima is null ? "compensohse.eccezione.creata" : "compensohse.eccezione.modificata",
            EsitoOperazione.Successo, tipoEntita: "EccezioneCompensoPartner", idEntita: e.IdEccezioneCompensoPartner.ToString(),
            dettaglio: new { codiceCliente, Prima = prima, Dopo = new { e.Tipo, e.DataDal, e.Motivo } }, ct: ct);
        TempData["Messaggio"] = $"Eccezione salvata per il cliente {codiceCliente}.";
        return Ritorno(ritorno);
    }

    [HttpPost("/CompensoHse/Eccezione/Disattiva")]
    public async Task<IActionResult> DisattivaEccezione(int id, string? ritorno, CancellationToken ct)
    {
        var e = await _ctx.EccezioniCompensoPartner.FirstOrDefaultAsync(x => x.IdEccezioneCompensoPartner == id && x.Attiva, ct);
        if (e is null) { TempData["Errore"] = "Eccezione non trovata."; return Ritorno(ritorno); }
        e.Attiva = false; e.ModificataDa = Operatore; e.DataModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Provvigioni, "compensohse.eccezione.disattivata", EsitoOperazione.Successo,
            tipoEntita: "EccezioneCompensoPartner", idEntita: id.ToString(), dettaglio: new { e.CodiceCliente, e.Tipo, e.DataDal, e.Motivo }, ct: ct);
        TempData["Messaggio"] = $"Eccezione del cliente {e.CodiceCliente} tolta: il cliente torna incluso.";
        return Ritorno(ritorno);
    }

    // ── Registro dei pagamenti ───────────────────────────────────────

    [HttpPost("/CompensoHse/RegistraPagamento")]
    public async Task<IActionResult> RegistraPagamento(DateOnly dal, DateOnly al, BaseCompensoPartner @base, decimal perc,
        string? riferimento, string? note, string? ritorno, CancellationToken ct)
    {
        var (p, pagamenti) = await ParametriAsync(dal, al, @base, perc, ct);
        var errore = MotoreCompensoPartner.ParametriNonValidi(p);
        var verifica = MotoreCompensoPartner.VerificaPeriodo(pagamenti, p.Dal, p.Al);
        if (errore is null && verifica.Stato != StatoPeriodoCompenso.Libero)
            errore = $"Il periodo si sovrappone al pagamento già registrato dal {verifica.Pagamento!.DataDal:dd/MM/yyyy} al {verifica.Pagamento.DataAl:dd/MM/yyyy}.";
        if (errore is null && p.Al >= DateOnly.FromDateTime(DateTime.Today))
            errore = "Il periodo da pagare deve essere già concluso (data finale prima di oggi).";
        if (errore is not null) { TempData["Errore"] = errore; return Ritorno(ritorno); }

        var r = await _servizio.CalcolaAsync(Codice, p, ct);
        var dettaglio = r.Clienti.Select(c => new RigaPagamentoRegistrata(c.Codice, c.RagioneSociale, c.Eccezione?.ToString(), c.DataDal,
            c.Fatturato, c.NoteCredito, c.Riscosso, c.DaIncassare, c.Base, c.Compenso)).ToList();
        var pag = new PagamentoCompensoPartner
        {
            CodiceVenditore = Codice, DataDal = p.Dal, DataAl = p.Al, Base = p.Base, Percentuale = p.Percentuale,
            ImportoBase = r.Base, ImportoCompenso = r.Compenso, NumeroClienti = r.Clienti.Count(c => c.Base != 0),
            Dettaglio = JsonSerializer.Serialize(dettaglio, Json),
            Riferimento = string.IsNullOrWhiteSpace(riferimento) ? null : riferimento.Trim(),
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            RegistratoDa = Operatore, IdUtente = _utente.IdUtente, DataRegistrazione = DateTime.UtcNow
        };
        _ctx.PagamentiCompensoPartner.Add(pag);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Provvigioni, "compensohse.pagamento.registrato", EsitoOperazione.Successo,
            tipoEntita: "PagamentoCompensoPartner", idEntita: pag.IdPagamentoCompensoPartner.ToString(),
            dettaglio: new { pag.DataDal, pag.DataAl, Base = pag.Base.ToString(), pag.Percentuale, pag.ImportoBase, pag.ImportoCompenso, pag.Riferimento }, ct: ct);
        TempData["Messaggio"] = $"Pagamento registrato: {pag.ImportoCompenso:N2} € per il periodo {pag.DataDal:dd/MM/yyyy}–{pag.DataAl:dd/MM/yyyy}.";
        return Ritorno(ritorno);
    }

    [HttpPost("/CompensoHse/AnnullaPagamento")]
    public async Task<IActionResult> AnnullaPagamento(int id, string? motivo, string? ritorno, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length < 5) { TempData["Errore"] = "Scrivi il motivo dell'annullamento (almeno 5 caratteri)."; return Ritorno(ritorno); }
        var pag = await _ctx.PagamentiCompensoPartner.FirstOrDefaultAsync(x => x.IdPagamentoCompensoPartner == id && !x.Annullato, ct);
        if (pag is null) { TempData["Errore"] = "Pagamento non trovato."; return Ritorno(ritorno); }
        pag.Annullato = true; pag.MotivoAnnullamento = motivo.Trim(); pag.AnnullatoDa = Operatore; pag.DataAnnullamento = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Provvigioni, "compensohse.pagamento.annullato", EsitoOperazione.Successo,
            tipoEntita: "PagamentoCompensoPartner", idEntita: id.ToString(), dettaglio: new { pag.DataDal, pag.DataAl, pag.ImportoCompenso, Motivo = pag.MotivoAnnullamento }, ct: ct);
        TempData["Messaggio"] = "Pagamento annullato: il periodo si può ricalcolare e registrare di nuovo.";
        return Ritorno(ritorno);
    }

    // ── Excel ────────────────────────────────────────────────────────

    [HttpGet("/CompensoHse/Excel")]
    public async Task<IActionResult> Excel(DateOnly? dal, DateOnly? al, BaseCompensoPartner? @base, decimal? perc, CancellationToken ct)
    {
        var (p, pagamenti) = await ParametriAsync(dal, al, @base, perc, ct);
        if (MotoreCompensoPartner.ParametriNonValidi(p) is string errore) return BadRequest(errore);
        var verifica = MotoreCompensoPartner.VerificaPeriodo(pagamenti, p.Dal, p.Al);
        using var libro = new XLWorkbook();
        if (verifica.Stato == StatoPeriodoCompenso.GiaPagato)
        {
            var pag = verifica.Pagamento!;
            var reg = JsonSerializer.Deserialize<List<RigaPagamentoRegistrata>>(pag.Dettaglio, Json) ?? [];
            var wp = libro.Worksheets.Add("Pagamento registrato");
            wp.Cell(1, 1).InsertTable(new[] { new { Dal = pag.DataDal.ToDateTime(TimeOnly.MinValue), Al = pag.DataAl.ToDateTime(TimeOnly.MinValue),
                Base = pag.Base.ToString(), Percentuale = pag.Percentuale, ImportoBase = pag.ImportoBase, Compenso = pag.ImportoCompenso,
                Riferimento = pag.Riferimento ?? "", RegistratoDa = pag.RegistratoDa ?? "", Il = pag.DataRegistrazione.ToLocalTime() } });
            var wc = libro.Worksheets.Add("Clienti (registrati)");
            wc.Cell(1, 1).InsertTable(reg.Select(c => new { Cliente = c.Codice, RagioneSociale = c.RagioneSociale ?? "", Eccezione = c.Eccezione ?? "",
                c.Fatturato, NoteCredito = c.NoteCredito, c.Riscosso, DaIncassare = c.DaIncassare, c.Base, c.Compenso }));
        }
        else
        {
            var r = await _servizio.CalcolaAsync(Codice, p, ct);
            var righe = await _servizio.RighePrestazioniAsync(r.Clienti.SelectMany(c => c.Fatture).Select(f => f.Chiave), ct);
            var wc = libro.Worksheets.Add("Clienti");
            wc.Cell(1, 1).InsertTable(r.Clienti.Select(c => new
            {
                Cliente = c.Codice, RagioneSociale = c.RagioneSociale ?? "", Eccezione = DescriviEccezione(c),
                PresentePrimaDiHse = c.PresentePrima ? "sì" : "", c.Fatturato, NoteCredito = c.NoteCredito, c.Riscosso, DaIncassare = c.DaIncassare, c.Base, c.Compenso
            }));
            var wf = libro.Worksheets.Add("Fatture");
            Tabella(wf, r.Clienti.SelectMany(c => c.Fatture.Select(f => new
            {
                Cliente = c.Codice, RagioneSociale = c.RagioneSociale ?? "", Fattura = f.Numero, Data = f.Data.ToDateTime(TimeOnly.MinValue),
                Imponibile = f.Netto, TotaleIvaCompresa = f.Lordo, Stimato = f.LordoStimato ? "sì" : "",
                IncassiNelPeriodo = string.Join("; ", f.Incassi.Select(i => $"{i.Data:dd/MM/yyyy} {i.ImportoLordo:N2}")),
                IncassatoNelPeriodo = f.Incassi.Sum(i => i.ImportoLordo), RiscossoImponibile = f.RiscossoImponibile,
                DaIncassareImponibile = f.DaIncassareImponibile, Conta = f.Conta ? "sì" : "no"
            })));
            var wr = libro.Worksheets.Add("Righe fattura");
            Tabella(wr, r.Clienti.SelectMany(c => c.Fatture.SelectMany(f => righe[f.Chiave].Select(x => new
            {
                Cliente = c.Codice, Fattura = f.Numero, Data = f.Data.ToDateTime(TimeOnly.MinValue), Voce = x.Voce ?? "", Descrizione = x.Descrizione, Importo = x.Importo
            }))));
            var wt = libro.Worksheets.Add("Totali");
            wt.Cell(1, 1).InsertTable(new[] { new { Dal = p.Dal.ToDateTime(TimeOnly.MinValue), Al = p.Al.ToDateTime(TimeOnly.MinValue),
                Base = p.Base == BaseCompensoPartner.Riscosso ? "Riscosso" : "Fatturato", Percentuale = p.Percentuale,
                r.Fatturato, NoteCredito = r.NoteCredito, r.Riscosso, DaIncassare = r.DaIncassare, ImportoBase = r.Base, Compenso = r.Compenso,
                Stato = verifica.Stato == StatoPeriodoCompenso.Sovrapposto ? "si sovrappone a un pagamento registrato" : "da pagare" } });
        }
        foreach (var w in libro.Worksheets) w.Columns().AdjustToContents(1, 200);
        using var ms = new MemoryStream();
        libro.SaveAs(ms);
        await _audit.RegistraAsync(AreaFunzionale.Provvigioni, "compensohse.esportazione", EsitoOperazione.Successo,
            dettaglio: new { p.Dal, p.Al, Base = p.Base.ToString(), p.Percentuale }, ct: ct);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"compenso_HSE_{p.Dal:yyyyMMdd}_{p.Al:yyyyMMdd}.xlsx");
    }

    /// <summary>Tabella Excel; se non ci sono righe scrive solo un avviso (ClosedXML non accetta tabelle vuote).</summary>
    private static void Tabella<T>(IXLWorksheet ws, IEnumerable<T> righe)
    {
        var l = righe.ToList();
        if (l.Count == 0) ws.Cell(1, 1).Value = "Nessuna riga nel periodo.";
        else ws.Cell(1, 1).InsertTable(l);
    }

    public static string DescriviEccezione(RigaClienteCompenso c) => c.Eccezione switch
    {
        TipoEccezioneCompenso.Escluso => "escluso",
        TipoEccezioneCompenso.InclusoDal => $"incluso dal {c.DataDal:dd/MM/yyyy}",
        TipoEccezioneCompenso.InclusoConfermato => "incluso (confermato)",
        _ => ""
    };

    private IActionResult Ritorno(string? ritorno) =>
        !string.IsNullOrEmpty(ritorno) && Url.IsLocalUrl(ritorno) ? LocalRedirect(ritorno) : Redirect("/CompensoHse");
}

/// <summary>Riga per cliente salvata nel registro dei pagamenti (JSON).</summary>
public sealed record RigaPagamentoRegistrata(string Codice, string? RagioneSociale, string? Eccezione, DateOnly? DataDal,
    decimal Fatturato, decimal NoteCredito, decimal Riscosso, decimal DaIncassare, decimal Base, decimal Compenso);

public sealed record ModelloCompensoHse(
    ParametriCompensoPartner Parametri, string? Errore, VerificaPeriodoCompenso Verifica, RisultatoCompensoPartner? Risultato,
    ILookup<string, RigaPrestazionePartner>? Righe, List<RigaPagamentoRegistrata>? Registrato,
    List<PagamentoCompensoPartner> Pagamenti, List<EccezioneCompensoPartner> Eccezioni, DateTime? UltimaImportazioneAzw);
