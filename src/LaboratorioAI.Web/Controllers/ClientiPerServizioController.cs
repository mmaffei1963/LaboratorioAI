using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Costanti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Documenti;
using LaboratorioAI.Web.Autorizzazione;
using LaboratorioAI.Web.Servizi;
using Microsoft.AspNetCore.Mvc;

namespace LaboratorioAI.Web.Controllers;

/// <summary>
/// Commerciale → Clienti per servizio (16/12/2026, docs/definizioni/definizione-clienti-per-servizio.md): elenco per servizio,
/// chi esegue il lavoro, responsabile del cliente e macrosettore; Excel; abbinamenti, macrosettori e proposte con l'AI.
/// ArcLab e AZW in sola lettura (copie notturne); nessuna email; nessuna cancellazione.
/// </summary>
[RichiedePermesso(Permessi.ClientiPerServizio)]
public class ClientiPerServizioController : Controller
{
    private readonly ServizioClientiPerServizio _servizio;
    private readonly ServizioMacrosettoriClienti _macro;
    private readonly IEsportatoreClientiPerServizio _excel;
    private readonly IWebHostEnvironment _ambiente;
    private readonly ServizioProgrammaAttivita _programma;

    public ClientiPerServizioController(ServizioClientiPerServizio servizio, ServizioMacrosettoriClienti macro, IEsportatoreClientiPerServizio excel,
        IWebHostEnvironment ambiente, ServizioProgrammaAttivita programma)
    {
        _servizio = servizio; _macro = macro; _excel = excel; _ambiente = ambiente; _programma = programma;
    }

    private static DateTime? Utc(DateTime? d) => d is DateTime x ? DateTime.SpecifyKind(x, DateTimeKind.Utc) : null;

    [HttpGet("/ClientiPerServizio")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        await _servizio.AssicuraValoriInizialiAsync(ct);
        ViewData["Prova"] = !_ambiente.IsProduction();
        return View();
    }

    // ── Elenco ──
    private static ServizioClientiPerServizio.Filtri Filtri(int? mesi, string? testo, string? macro, string? esecutore, string? responsabile,
        int? idMacrosettore, int? idSettore, bool aggiuntivi, string? provincia, string? comune, bool soloEmail, int? idCliente,
        string? manca, string? ordine, bool soloConsulente, string? commerciale, int? anno, int? mese, string? sede) =>
        new(MotoreClientiPerServizio.PeriodoValido(mesi), testo,
            (macro ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            esecutore, responsabile, idMacrosettore, idSettore, aggiuntivi, provincia, comune, soloEmail, idCliente,
            manca, ordine == "recenti", soloConsulente,
            // 21/12/2026: commerciale, anno del programma, mese (0 = nessun mese), ordine per mese.
            commerciale, anno, mese is >= 0 and <= 12 ? mese : null, ordine == "mese",
            sede);   // 23/12/2026: filtro «Sede» (lavoro per sede)

    // 19/12/2026: «vista=cliente» = una riga per cliente, una colonna per servizio (richiesta di Selene).
    private static bool PerCliente(string? vista) => vista == "cliente";

    // 16/12/2026: suggerimenti del filtro «Cliente» (stesso motore di «Codice cliente portale»).
    [HttpGet("api/clienti-servizio/clienti")]
    // 21/12/2026: «servizi» (separati da virgola) = solo i clienti con almeno uno di quei servizi (es. Valutazioni specifiche).
    public async Task<IActionResult> Clienti(int? mesi, string? q, string? servizi, CancellationToken ct) =>
        Json(await _servizio.SuggerimentiAsync(MotoreClientiPerServizio.PeriodoValido(mesi), q, ct,
            (servizi ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)));

    [HttpGet("api/clienti-servizio/elenco")]
    public async Task<IActionResult> Elenco(int? mesi, string? testo, string? macro, string? esecutore, string? responsabile, int? idMacrosettore,
        int? idSettore, bool aggiuntivi, string? provincia, string? comune, bool soloEmail, int? idCliente,
        string? manca, string? vista, string? ordine, bool soloConsulente, string? commerciale, int? anno, int? mese, string? sede, CancellationToken ct)
    {
        var f = Filtri(mesi, testo, macro, esecutore, responsabile, idMacrosettore, idSettore, aggiuntivi, provincia, comune, soloEmail, idCliente, manca, ordine, soloConsulente,
            commerciale, anno, mese, sede);
        var e = await _servizio.ElencoAsync(f, ct);
        return Json(new
        {
            righe = PerCliente(vista) ? Array.Empty<ServizioClientiPerServizio.RigaElenco>() : e.Righe,
            perCliente = PerCliente(vista) ? e.PerCliente : Array.Empty<ServizioClientiPerServizio.RigaCliente>(),
            servizi = Macrocategorie.Tutte,
            clienti = e.Clienti,
            sedi = e.Sedi,   // 23/12/2026
            perMacro = e.PerMacro,
            contatori = e.Contatori,
            daAbbinare = e.DaAbbinare,
            info = new
            {
                arcLabAggiornato = Utc(e.Info.ArcLabAggiornatoUtc), azwAggiornato = Utc(e.Info.AzwAggiornatoUtc),
                primaFatturaAzw = e.Info.PrimaFatturaAzw, prestazioniRegolariDal = e.Info.PrestazioniRegolariDal, avvisoImport = e.Info.AvvisoImport
            },
            dal = e.Dal,
            mesi = f.Mesi,
            anno = e.Anno,
            anni = MesiLavorazione.Anni(DateTime.Today),
            opzioni = new
            {
                esecutori = e.Opzioni.Esecutori.Select(x => new { codice = x.Codice, nome = x.Nome }),
                responsabili = e.Opzioni.Responsabili.Select(x => new { sigla = x.Sigla, nome = x.Nome }),
                province = e.Opzioni.Province,
                commerciali = (e.Opzioni.Commerciali ?? []).Select(c => new { codice = c.Codice, nome = c.Nome, clienti = c.Clienti })
            }
        });
    }

    [HttpGet("/ClientiPerServizio/Excel")]
    public async Task<IActionResult> Excel(int? mesi, string? testo, string? macro, string? esecutore, string? responsabile, int? idMacrosettore,
        int? idSettore, bool aggiuntivi, string? provincia, string? comune, bool soloEmail, int? idCliente,
        string? manca, string? vista, string? ordine, bool soloConsulente, string? commerciale, int? anno, int? mese, string? sede, CancellationToken ct)
    {
        var f = Filtri(mesi, testo, macro, esecutore, responsabile, idMacrosettore, idSettore, aggiuntivi, provincia, comune, soloEmail, idCliente, manca, ordine, soloConsulente,
            commerciale, anno, mese, sede);
        var e = await _servizio.ElencoAsync(f, ct);
        if (PerCliente(vista))
        {
            var perCliente = e.PerCliente.Select(r => new RigaExcelClientePerServizi(r.CodiceCliente, r.RagioneSociale, r.PartitaIva, r.CodiceFiscale,
                r.Comuni, r.Responsabile, r.Macrosettore, r.Settore, r.UltimaAttivita,
                Macrocategorie.Tutte.Select(m => r.Servizi.TryGetValue(m, out var c)
                    ? c.DiAltri ? VistaPerCliente.SegnoAltri   // 19/12/2026: seguito da un altro consulente
                    : string.Join(" – ", new[] { c.Consulenti.Length > 0 ? c.Consulenti : "consulente non trovato", c.Ultima is DateTime u ? VistaPerCliente.TestoData(u, DateTime.Today) : "",
                        c.MeseEffettivo is not null ? "lavorazione: " + LavoroPerSede.Testo(new MeseSede(c.MeseEffettivo, c.FonteMese)) : "" }.Where(x => x.Length > 0))   // 23/12/2026: mese della sede
                    : "—").ToList(),
                r.Email, r.Commerciale?.Nome, r.Sede)).ToList();
            var descrC = $"Periodo: ultimi {f.Mesi} mesi (dal {e.Dal:dd/MM/yyyy}). {e.PerCliente.Select(x => x.IdCliente).Distinct().Count()} clienti, {perCliente.Count} righe (cliente × sede). Mesi di lavorazione del {e.Anno}."
                + (VistaPerCliente.SoloDelConsulente(f.Esecutore, f.SoloDelConsulente) ? $" Solo i servizi di {f.Esecutore}: «·» = seguito da un altro consulente, «—» = servizio assente." : "");
            return File(_excel.GeneraPerCliente(perCliente, Macrocategorie.Tutte, descrC), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                _excel.NomeFile().Replace(".xlsx", "_PerCliente.xlsx"));
        }
        var righe = e.Righe.Select(r => new RigaExcelClientiPerServizio(r.CodiceCliente, r.RagioneSociale, r.PartitaIva, r.CodiceFiscale, r.Macrocategoria,
            r.Esecutori, r.Responsabile, r.UltimaFattura, r.UltimaAttivitaArcLab, r.Incongruenza, r.Macrosettore, r.Settore, r.AltriMacrosettori,
            string.Join("\n", r.Sedi.Select(s => string.Join(", ", new[] { s.Nome, s.Indirizzo, string.Join(" ", new[] { s.Cap, s.Citta, s.Provincia is null ? null : $"({s.Provincia})" }.Where(x => !string.IsNullOrWhiteSpace(x))) }.Where(x => !string.IsNullOrWhiteSpace(x))))),
            string.Join("\n", r.Contatti.Select(c => string.Join(" · ", new[] { c.Nome, c.Mansione, c.Telefono, c.Cellulare, c.Email }.Where(x => !string.IsNullOrWhiteSpace(x))))),
            r.Email, r.Commerciale?.Nome,
            // 23/12/2026: mese che vale per la sede (attività, scelto a mano, ciclo ArcLab) e sede della riga.
            LavoroPerSede.Testo(new MeseSede(r.MeseEffettivo, r.FonteMese)), r.Sede)).ToList();
        var descr = $"Periodo: ultimi {f.Mesi} mesi (dal {e.Dal:dd/MM/yyyy}). {e.Clienti} clienti, {e.Sedi} sedi, {righe.Count} righe. Mesi di lavorazione del {e.Anno}."
            + (VistaPerCliente.SoloDelConsulente(f.Esecutore, f.SoloDelConsulente) ? $" Solo i servizi seguiti da {f.Esecutore}." : "");
        return File(_excel.Genera(righe, descr), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", _excel.NomeFile());
    }

    // ── Abbinamenti ──
    [HttpGet("api/clienti-servizio/abbinamenti")]
    public async Task<IActionResult> Abbinamenti(CancellationToken ct) =>
        Json((await _servizio.AbbinamentiAsync(ct)).Select(a => new
        {
            id = a.IdAbbinamentoMacrocategoria, a.Tipo, a.Valore, a.ParoleDescrizione, a.Macrocategoria, a.Attivo,
            modificatoDa = a.NomeUtenteModifica, modificato = Utc(a.DataUltimaModifica)
        }));

    [HttpPost("api/clienti-servizio/abbinamenti")]
    public async Task<IActionResult> SalvaAbbinamento(int? id, [FromBody] ServizioClientiPerServizio.DatiAbbinamento d, CancellationToken ct) =>
        await _servizio.SalvaAbbinamentoAsync(id, d, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    [HttpPost("api/clienti-servizio/abbinamenti/{id:int}/attivo")]
    public async Task<IActionResult> AttivaAbbinamento(int id, bool attivo, CancellationToken ct) =>
        await _servizio.AttivaAbbinamentoAsync(id, attivo, ct) ? Json(new { ok = true }) : NotFound(new { messaggio = "Abbinamento non trovato." });

    // ── Consulenti (19/12/2026): nome da mostrare per commessa AZW ──
    [HttpGet("api/clienti-servizio/consulenti")]
    public async Task<IActionResult> Consulenti(CancellationToken ct) =>
        Json((await _servizio.ConsulentiAsync(ct)).Select(c => new
        {
            c.Codice, c.NomeAzw, c.NomeDaMostrare, c.NonConsulente, c.Attivo, c.Righe, c.Clienti, c.UltimaFattura,
            modificatoDa = c.ModificatoDa, modificato = Utc(c.Modificato)
        }));

    [HttpPost("api/clienti-servizio/consulenti/{codice}")]
    public async Task<IActionResult> SalvaConsulente(string codice, [FromBody] ServizioClientiPerServizio.DatiConsulente d, CancellationToken ct) =>
        await _servizio.SalvaConsulenteAsync(codice, d, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    // ── Commerciali (21/12/2026): nome da mostrare per codice venditore AZW e «lo seguo io» ──
    [HttpGet("api/clienti-servizio/commerciali")]
    public async Task<IActionResult> Commerciali(CancellationToken ct) =>
        Json((await _servizio.CommercialiAsync(ct)).Select(c => new
        {
            c.Codice, c.NomeDaMostrare, c.Attivo, c.ClientiAzw, c.Assegnati, modificatoDa = c.ModificatoDa, modificato = Utc(c.Modificato)
        }));

    [HttpPost("api/clienti-servizio/commerciali/{codice}")]
    public async Task<IActionResult> SalvaCommerciale(string codice, [FromBody] ServizioClientiPerServizio.DatiCommerciale d, CancellationToken ct) =>
        await _servizio.SalvaCommercialeAsync(codice, d, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    public sealed record RichiestaAssegna(int IdCliente, string? Codice);

    [HttpPost("api/clienti-servizio/commerciali/assegna")]
    public async Task<IActionResult> AssegnaCommerciale([FromBody] RichiestaAssegna req, CancellationToken ct) =>
        await _servizio.AssegnaCommercialeAsync(req.IdCliente, req.Codice, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    // ── Mesi di lavorazione (21/12/2026) ──
    public sealed record RichiestaMese(int IdCliente, string? Macrocategoria, int Anno, int? Mese);

    [HttpPost("api/clienti-servizio/mese")]
    public async Task<IActionResult> SalvaMese([FromBody] RichiestaMese req, CancellationToken ct) =>
        await _servizio.SalvaMeseAsync(req.IdCliente, req.Macrocategoria, req.Anno, req.Mese, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    [HttpPost("api/clienti-servizio/mesi/copia")]
    public async Task<IActionResult> CopiaMesi(int anno, CancellationToken ct)
    {
        if (!MesiLavorazione.AnnoValido(anno, DateTime.Today)) return BadRequest(new { messaggio = "Anno non valido." });
        // 22/12/2026: copia anche le attività del programma (non annullate, come «da fare»).
        var attivita = await _programma.CopiaAnnoPrecedenteAsync(anno, ct);
        var (copiate, giaPresenti, errore) = await _servizio.CopiaMesiAsync(anno, ct);
        return errore is not null && attivita == 0 ? BadRequest(new { messaggio = errore + " Nessuna attività del programma da copiare." })
            : Json(new { copiate, giaPresenti, attivita });
    }

    // ── Macrosettori e settori ──
    [HttpGet("api/clienti-servizio/macrosettori")]
    public async Task<IActionResult> Macrosettori(CancellationToken ct) => Json(new
    {
        macrosettori = await _servizio.MacrosettoriAsync(ct),
        pacchetti = (await _servizio.PacchettiAsync(ct)).Select(p => new { id = p.Id, nome = p.Nome })
    });

    [HttpPost("api/clienti-servizio/macrosettori")]
    public async Task<IActionResult> SalvaMacrosettore(int? id, [FromBody] ServizioClientiPerServizio.DatiMacrosettore d, CancellationToken ct) =>
        await _servizio.SalvaMacrosettoreAsync(id, d, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    [HttpPost("api/clienti-servizio/macrosettori/{id:int}/attivo")]
    public async Task<IActionResult> AttivaMacrosettore(int id, bool attivo, CancellationToken ct) =>
        await _servizio.AttivaMacrosettoreAsync(id, attivo, ct) ? Json(new { ok = true }) : NotFound(new { messaggio = "Macrosettore non trovato." });

    [HttpPost("api/clienti-servizio/settori")]
    public async Task<IActionResult> SalvaSettore(int? id, [FromBody] ServizioClientiPerServizio.DatiSettore d, CancellationToken ct) =>
        await _servizio.SalvaSettoreAsync(id, d, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    [HttpPost("api/clienti-servizio/settori/{id:int}/attivo")]
    public async Task<IActionResult> AttivaSettore(int id, bool attivo, CancellationToken ct) =>
        await _servizio.AttivaSettoreAsync(id, attivo, ct) ? Json(new { ok = true }) : NotFound(new { messaggio = "Settore non trovato." });

    // ── Macrosettori dei clienti ──
    [HttpGet("api/clienti-servizio/macrosettori-clienti")]
    public async Task<IActionResult> MacrosettoriClienti(string? stato, string? cerca, int? idCliente, CancellationToken ct) =>
        Json((await _macro.ElencoAsync(stato, cerca, ct, idCliente)).Select(r => new
        {
            r.IdCliente, r.RagioneSociale, r.Sedi, r.Servizi, r.IdRiga, r.IdMacrosettore, r.Macrosettore, r.IdSettore, r.Settore, r.Confermato,
            r.Origine, r.Sicurezza, r.Motivazione, r.ConfermatoDa, DataConferma = Utc(r.DataConferma), r.ConsulenteSicurezza,
            Aggiuntivi = r.Aggiuntivi.Select(a => new { idRiga = a.IdRiga, nome = a.Nome })
        }));

    [HttpPost("api/clienti-servizio/macrosettori-clienti/regole")]
    public async Task<IActionResult> ProponiConRegole(CancellationToken ct)
    {
        var (proposti, rimasti) = await _macro.ProponiConRegoleAsync(ct);
        return Json(new { proposti, rimasti });
    }

    public sealed record RichiestaIds(List<int>? Ids);
    public sealed record RichiestaImposta(int IdCliente, int IdMacrosettore, int? IdSettore);

    [HttpPost("api/clienti-servizio/macrosettori-clienti/conferma")]
    public async Task<IActionResult> Conferma([FromBody] RichiestaIds req, CancellationToken ct)
    {
        var ids = req.Ids ?? [];
        if (ids.Count == 0) return BadRequest(new { messaggio = "Nessuna proposta selezionata." });
        return Json(new { confermati = await _macro.ConfermaAsync(ids, ct) });
    }

    [HttpPost("api/clienti-servizio/macrosettori-clienti/imposta")]
    public async Task<IActionResult> Imposta([FromBody] RichiestaImposta req, CancellationToken ct) =>
        await _macro.ImpostaPrincipaleAsync(req.IdCliente, req.IdMacrosettore, req.IdSettore, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    [HttpPost("api/clienti-servizio/macrosettori-clienti/aggiungi")]
    public async Task<IActionResult> Aggiungi([FromBody] RichiestaImposta req, CancellationToken ct) =>
        await _macro.AggiungiAsync(req.IdCliente, req.IdMacrosettore, ct) is { } err ? BadRequest(new { messaggio = err }) : Json(new { ok = true });

    [HttpPost("api/clienti-servizio/macrosettori-clienti/{idRiga:int}/togli")]
    public async Task<IActionResult> Togli(int idRiga, CancellationToken ct) =>
        await _macro.TogliAsync(idRiga, ct) ? Json(new { ok = true }) : NotFound(new { messaggio = "Riga non trovata." });

    // ── AI a lotti ──
    [HttpGet("api/clienti-servizio/ai/stima")]
    public async Task<IActionResult> Stima(int massimo, CancellationToken ct) => Json(await _macro.StimaAsync(Math.Max(0, massimo), ct));

    [HttpPost("api/clienti-servizio/ai/invia")]
    public async Task<IActionResult> Invia(int massimo, CancellationToken ct)
    {
        try
        {
            var g = await _macro.AvviaAsync(Math.Max(0, massimo), ct);
            return Json(new { g.IdInvio, g.NumeroClienti, g.NumeroRichieste });
        }
        catch (InvalidOperationException ex) { return BadRequest(new { messaggio = ex.Message }); }
    }

    [HttpGet("api/clienti-servizio/ai/invii")]
    public async Task<IActionResult> Invii(CancellationToken ct) =>
        Json((await _macro.InviiAsync(ct)).Select(g => new
        {
            g.IdInvio, Stato = g.Stato.ToString(), g.NumeroClienti, g.NumeroRichieste, g.NumeroRiusciti, g.NumeroScartati,
            g.CostoStimatoUsd, g.CostoUsd, g.Esito, g.NomeUtente, DataInvio = Utc(g.DataInvio), DataFine = Utc(g.DataFine)
        }));
}
