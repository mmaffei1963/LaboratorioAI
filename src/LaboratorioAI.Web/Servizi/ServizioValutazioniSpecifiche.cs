using ClosedXML.Excel;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;
using V = LaboratorioAI.Core.ClientiPerServizio.ValutazioniSpecifiche;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 21/12/2026 — Clienti per servizio → scheda «Valutazioni specifiche» (richiesta di Selene, approvata da Mirko;
/// docs/definizioni/definizione-valutazioni-specifiche.md). Clienti con Sicurezza o RSPP esterno; data dell'ultima
/// valutazione dai dati (commesse ArcLab, fatture AZW voce 626, copie notturne in sola lettura) o scritta dal consulente;
/// scadenza = data + periodicità. Nessuna cancellazione; audit su ogni modifica.
/// </summary>
public sealed class ServizioValutazioniSpecifiche
{
    private readonly ContestoLaboratorioAI _ctx;
    private readonly ServizioClientiPerServizio _clienti;
    private readonly IServizioAudit _audit;
    private readonly IContestoUtente _utente;

    public ServizioValutazioniSpecifiche(ContestoLaboratorioAI ctx, ServizioClientiPerServizio clienti, IServizioAudit audit, IContestoUtente utente)
    {
        _ctx = ctx; _clienti = clienti; _audit = audit; _utente = utente;
    }

    private string? NomeUtente => Taglia(_utente.NomeCompleto ?? _utente.Email, 100);
    private static string? Taglia(string? s, int n) => s is null ? null : s.Length > n ? s[..n] : s;
    private static readonly string[] ServiziSicurezza = { Macrocategorie.Sicurezza, Macrocategorie.RsppEsterno };

    // ── Tipi ──
    public sealed record RigaTipo(int IdTipoValutazione, string Nome, int? PeriodicitaAnni, string? Parole, int? IdTipoIncaricoArcLab, bool Dvr,
        int Ordine, bool Attivo, string? ModificatoDa, DateTime? Modificato);
    public sealed record DatiTipo(string? Nome, int? PeriodicitaAnni, string? Parole, int? IdTipoIncaricoArcLab, bool Dvr, int? Ordine);

    /// <summary>Alla prima apertura inserisce i tipi iniziali (periodicità vuote).</summary>
    public async Task AssicuraTipiAsync(CancellationToken ct)
    {
        if (await _ctx.TipiValutazione.AnyAsync(ct)) return;
        foreach (var t in V.Iniziali())
            _ctx.TipiValutazione.Add(new TipoValutazione
            {
                Nome = t.Nome, PeriodicitaAnni = t.PeriodicitaAnni, Parole = t.Parole, IdTipoIncaricoArcLab = t.IdTipoIncarico, Dvr = t.Dvr,
                Ordine = t.Ordine, NomeUtenteModifica = "Valori iniziali"
            });
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.valutazioni.tipi.iniziali", EsitoOperazione.Successo, "TipoValutazione", null,
            new { Tipi = V.Iniziali().Count }, ct);
    }

    public async Task<List<RigaTipo>> TipiAsync(CancellationToken ct)
    {
        await AssicuraTipiAsync(ct);
        return (await _ctx.TipiValutazione.AsNoTracking().OrderBy(t => t.Ordine).ThenBy(t => t.Nome).ToListAsync(ct))
            .Select(t => new RigaTipo(t.IdTipoValutazione, t.Nome, t.PeriodicitaAnni, t.Parole, t.IdTipoIncaricoArcLab, t.Dvr, t.Ordine, t.Attivo,
                t.NomeUtenteModifica, DateTime.SpecifyKind(t.DataUltimaModifica, DateTimeKind.Utc))).ToList();
    }

    public async Task<string?> SalvaTipoAsync(int? id, DatiTipo d, CancellationToken ct)
    {
        var nome = d.Nome?.Trim();
        if (string.IsNullOrEmpty(nome)) return "Scrivi il nome del tipo.";
        if (nome.Length > 100) return "Il nome è troppo lungo (massimo 100 caratteri).";
        if (d.PeriodicitaAnni is < 1 or > 20) return "La periodicità va da 1 a 20 anni (vuota = non decisa).";
        if (d.IdTipoIncaricoArcLab is < 1) return "Tipo di incarico ArcLab non valido.";
        var parole = string.Join(";", V.Parole(d.Parole));
        if (parole.Length > 300) return "Troppe parole (massimo 300 caratteri).";
        if (await _ctx.TipiValutazione.AnyAsync(t => t.Nome == nome && t.IdTipoValutazione != (id ?? 0), ct)) return "Esiste già un tipo con questo nome.";
        TipoValutazione t;
        object? prima = null;
        if (id is int i)
        {
            t = await _ctx.TipiValutazione.FirstOrDefaultAsync(x => x.IdTipoValutazione == i, ct) ?? throw new KeyNotFoundException();
            prima = new { t.Nome, t.PeriodicitaAnni, t.Parole, t.IdTipoIncaricoArcLab, t.Dvr, t.Ordine };
        }
        else
        {
            t = new TipoValutazione { Ordine = (await _ctx.TipiValutazione.MaxAsync(x => (int?)x.Ordine, ct) ?? 0) + 10 };
            _ctx.TipiValutazione.Add(t);
        }
        t.Nome = nome; t.PeriodicitaAnni = d.PeriodicitaAnni; t.Parole = parole.Length > 0 ? parole : null;
        t.IdTipoIncaricoArcLab = d.IdTipoIncaricoArcLab; t.Dvr = d.Dvr;
        if (d.Ordine is int o) t.Ordine = o;
        t.DataUltimaModifica = DateTime.UtcNow; t.NomeUtenteModifica = NomeUtente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, id is null ? "clienti.valutazioni.tipo.nuovo" : "clienti.valutazioni.tipo.modifica",
            EsitoOperazione.Successo, "TipoValutazione", t.IdTipoValutazione.ToString(),
            new { Prima = prima, Dopo = new { t.Nome, t.PeriodicitaAnni, t.Parole, t.IdTipoIncaricoArcLab, t.Dvr, t.Ordine } }, ct);
        return null;
    }

    public async Task<bool> AttivaTipoAsync(int id, bool attivo, CancellationToken ct)
    {
        var t = await _ctx.TipiValutazione.FirstOrDefaultAsync(x => x.IdTipoValutazione == id, ct);
        if (t is null) return false;
        t.Attivo = attivo; t.DataUltimaModifica = DateTime.UtcNow; t.NomeUtenteModifica = NomeUtente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, attivo ? "clienti.valutazioni.tipo.riattivato" : "clienti.valutazioni.tipo.disattivato",
            EsitoOperazione.Successo, "TipoValutazione", id.ToString(), new { t.Nome }, ct);
        return true;
    }

    // ── Elenco ──
    public sealed record Filtri(int Mesi, string? Consulente, string? Testo, int? IdTipo, int? Anno, string? Stato, int? IdCliente = null);
    // 21/12/2026: Testo = stessa ricerca dell'Elenco (RicercaClientiServizio, con sedi e P.IVA); IdCliente = cliente scelto dai suggerimenti.

    /// <summary>Cliente di Sicurezza/RSPP con le sue valutazioni (tutte, anche quelle che non passano i filtri: le mostra il dettaglio).</summary>
    public sealed record ClienteValutazioni(int IdCliente, string? CodiceCliente, string RagioneSociale, string Servizi, string Consulenti,
        DateTime? DataDvr, IReadOnlyList<RigaValutazione> Valutazioni, IReadOnlyList<int> InElenco);

    public sealed record ElencoValutazioni(IReadOnlyList<ClienteValutazioni> Clienti, RiepilogoValutazioni Riepilogo, IReadOnlyList<RigaTipo> Tipi,
        IReadOnlyList<string> Consulenti, DateTime Dal);

    private sealed record ClienteBase(int IdCliente, string? CodiceCliente, string RagioneSociale, string Servizi, string Consulenti, bool DelConsulente,
        ClienteServizi Cliente);

    /// <summary>Clienti con Sicurezza o RSPP esterno nel periodo (dalla pagina «Clienti per servizio»).</summary>
    private async Task<(List<ClienteBase> Clienti, List<string> Consulenti, DateTime Dal)> ClientiAsync(int mesi, string? consulente, CancellationToken ct)
    {
        var (esito, _, dal) = await _clienti.EsitoAsync(mesi, ct);
        var lista = new List<ClienteBase>();
        var consulenti = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in esito.Clienti)
        {
            var servizi = c.Servizi.Where(s => ServiziSicurezza.Contains(s.Macrocategoria)).ToList();
            if (servizi.Count == 0) continue;
            foreach (var e in servizi.SelectMany(s => s.Esecutori).Where(e => !e.NonConsulente && e.Nome.Length > 0)) consulenti.Add(e.Nome);
            var del = string.IsNullOrEmpty(consulente) || servizi.Any(s => VistaPerCliente.SegueServizio(s, consulente));
            var nomi = string.Join(", ", servizi.Select(VistaPerCliente.Consulenti).Where(x => x.Length > 0).SelectMany(x => x.Split(", ")).Distinct());
            lista.Add(new ClienteBase(c.Cliente.IdClienteArcLab, c.Cliente.CodiceCliente, c.Cliente.RagioneSociale,
                string.Join(", ", servizi.Select(s => s.Macrocategoria)), nomi, del, c.Cliente));
        }
        return (lista, consulenti.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase).ToList(), dal);
    }

    /// <summary>Valutazioni calcolate per i clienti dati.</summary>
    private async Task<Dictionary<int, List<RigaValutazione>>> CalcolaAsync(IReadOnlyCollection<ClienteBase> clienti, List<TipoValutazioneDati> tipi,
        CancellationToken ct)
    {
        var oggi = DateTime.Today;
        var ids = clienti.Select(c => c.IdCliente).ToHashSet();
        var incarichi = tipi.Where(t => t.IdTipoIncarico is not null).Select(t => (int?)t.IdTipoIncarico).Distinct().ToList();

        // Commesse ArcLab (copia notturna) dei tipi di incarico collegati, per cliente (tramite la sede).
        var sediCliente = (await _ctx.InsediamentiArcLab.AsNoTracking().Select(i => new { i.IdInsediamento, i.IdClienteArcLab }).ToListAsync(ct))
            .GroupBy(i => i.IdInsediamento).ToDictionary(g => g.Key, g => g.First().IdClienteArcLab);
        var commesse = (await _ctx.CommesseServizioArcLab.AsNoTracking().Where(c => incarichi.Contains(c.IdTipoIncarico))
                .Select(c => new { c.IdCommessa, c.IdInsediamento, c.IdTipoIncarico, c.DataCommessa, c.UltimaPrestazione }).ToListAsync(ct))
            .Where(c => sediCliente.TryGetValue(c.IdInsediamento, out var idc) && ids.Contains(idc))
            .Select(c =>
            {
                // Data della valutazione: ultima prestazione già fatta; senza prestazioni, la data della commessa.
                var d = c.UltimaPrestazione is DateTime u && u.Date <= oggi ? u : c.DataCommessa;
                return (IdCliente: sediCliente[c.IdInsediamento], C: new CommessaValutazione(c.IdTipoIncarico, d, $"commessa ArcLab {c.IdCommessa}"));
            })
            .ToLookup(x => x.IdCliente, x => x.C);

        // Righe di fattura AZW della voce 626 (copia notturna), per codice cliente.
        var codici = clienti.Where(c => !string.IsNullOrWhiteSpace(c.CodiceCliente))
            .GroupBy(c => c.CodiceCliente!.Trim(), StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Select(x => x.IdCliente).ToList(), StringComparer.OrdinalIgnoreCase);
        var fatture = (await _ctx.VociDocumentiVenditaAzw.AsNoTracking()
                .Where(v => v.TipoDocumento == "FE" && v.Voce == V.VoceSicurezza && v.Importo != 0)
                .Select(v => new { v.CodiceCliente, v.AnnoDocumento, v.NumeroDocumento, v.DataDocumento, v.Voce, v.Descrizione }).ToListAsync(ct))
            .Where(v => codici.ContainsKey(v.CodiceCliente.Trim()))
            .SelectMany(v => codici[v.CodiceCliente.Trim()].Select(id => (IdCliente: id,
                F: new FatturaValutazione(v.DataDocumento, v.Voce, v.Descrizione, $"fattura AZW {v.NumeroDocumento.Trim()}/{v.AnnoDocumento}"))))
            .ToLookup(x => x.IdCliente, x => x.F);

        var manuali = (await _ctx.ValutazioniCliente.AsNoTracking().ToListAsync(ct))
            .Where(m => ids.Contains(m.IdClienteArcLab))
            .ToLookup(m => m.IdClienteArcLab);

        var esito = new Dictionary<int, List<RigaValutazione>>();
        foreach (var c in clienti)
        {
            var trovate = V.Trovate(tipi, commesse[c.IdCliente], fatture[c.IdCliente], oggi);
            var man = manuali[c.IdCliente].GroupBy(m => m.IdTipoValutazione).ToDictionary(g => g.Key, g =>
            {
                var m = g.First();
                return new ValutazioneManuale(m.IdTipoValutazione, m.DataManuale, m.CompresaNelDvr, m.NonDovuta, m.Nota, m.NomeUtenteModifica,
                    DateTime.SpecifyKind(m.DataUltimaModifica, DateTimeKind.Utc));
            });
            esito[c.IdCliente] = V.Calcola(tipi, trovate, man, oggi);
        }
        return esito;
    }

    private static List<TipoValutazioneDati> Dati(IEnumerable<RigaTipo> tipi) => tipi.Where(t => t.Attivo)
        .Select(t => new TipoValutazioneDati(t.IdTipoValutazione, t.Nome, t.PeriodicitaAnni, t.Parole, t.IdTipoIncaricoArcLab, t.Dvr, t.Ordine)).ToList();

    /// <summary>La riga passa i filtri di tipo, anno di scadenza (0 = già scadute, -1 = da completare) e stato.</summary>
    private static bool Passa(RigaValutazione r, Filtri f, DateTime oggi)
    {
        if (f.IdTipo is int t && r.IdTipo != t) return false;
        if (f.Anno is int a)
        {
            var ar = V.AnnoRiepilogo(r, oggi);
            if (a == -1 ? ar is not null : ar != a) return false;
        }
        if (!string.IsNullOrEmpty(f.Stato) && r.Stato != f.Stato) return false;
        return true;
    }

    public async Task<ElencoValutazioni> ElencoAsync(Filtri f, CancellationToken ct)
    {
        var tipi = await TipiAsync(ct);
        var dati = Dati(tipi);
        var (clienti, consulenti, dal) = await ClientiAsync(f.Mesi, f.Consulente, ct);
        var filtroTesto = f.IdCliente is null ? RicercaClientiServizio.Filtro(f.Testo) : null;
        clienti = clienti.Where(c => c.DelConsulente
            && (f.IdCliente is not int idc || c.IdCliente == idc)
            && (filtroTesto is null || filtroTesto(c.Cliente))).ToList();
        var calcolate = await CalcolaAsync(clienti, dati, ct);
        var oggi = DateTime.Today;
        var elenco = new List<ClienteValutazioni>();
        var perRiepilogo = new List<RigaValutazione>();
        foreach (var c in clienti.OrderBy(c => c.RagioneSociale, StringComparer.CurrentCultureIgnoreCase))
        {
            var righe = calcolate[c.IdCliente];
            var passano = righe.Where(r => Passa(r, f, oggi)).ToList();
            if (passano.Count == 0) continue;
            perRiepilogo.AddRange(passano);
            var dvr = righe.Where(r => r.Dvr && !r.NonDovuta).Select(r => r.Data).Max();
            elenco.Add(new ClienteValutazioni(c.IdCliente, c.CodiceCliente, c.RagioneSociale, c.Servizi, c.Consulenti, dvr, righe, passano.Select(r => r.IdTipo).ToList()));
        }
        return new ElencoValutazioni(elenco, V.Riepilogo(perRiepilogo, dati.Select(t => t.Nome), oggi), tipi, consulenti, dal);
    }

    // ── Modifiche di un cliente ──
    public sealed record DatiValutazione(int IdCliente, int IdTipo, DateTime? Data, bool CompresaNelDvr, bool NonDovuta, string? Nota);

    private async Task<(bool Ok, string? Errore)> ControllaClienteTipoAsync(int idCliente, int idTipo, CancellationToken ct)
    {
        if (!await _ctx.InsediamentiArcLab.AnyAsync(i => i.IdClienteArcLab == idCliente, ct)) return (false, "Cliente non trovato.");
        var t = await _ctx.TipiValutazione.AsNoTracking().FirstOrDefaultAsync(x => x.IdTipoValutazione == idTipo, ct);
        if (t is null || !t.Attivo) return (false, "Tipo di valutazione non trovato o disattivato.");
        return (true, null);
    }

    /// <summary>Salva data a mano, «compresa nel DVR», «non dovuta» e nota (vuoti = si torna ai dati). Audit prima/dopo.</summary>
    public async Task<string?> SalvaAsync(DatiValutazione d, string azione, CancellationToken ct)
    {
        var (ok, errore) = await ControllaClienteTipoAsync(d.IdCliente, d.IdTipo, ct);
        if (!ok) return errore;
        if (d.Data is DateTime x && x.Date > DateTime.Today) return "La data non può essere nel futuro.";
        if (d.Data is DateTime y && y < V.DataMinima) return "La data è troppo vecchia.";
        var nota = string.IsNullOrWhiteSpace(d.Nota) ? null : d.Nota.Trim();
        if (nota is { Length: > 300 }) return "La nota è troppo lunga (massimo 300 caratteri).";
        var tipo = await _ctx.TipiValutazione.AsNoTracking().FirstAsync(t => t.IdTipoValutazione == d.IdTipo, ct);
        var compresa = d.CompresaNelDvr && !tipo.Dvr;

        var v = await _ctx.ValutazioniCliente.FirstOrDefaultAsync(m => m.IdClienteArcLab == d.IdCliente && m.IdTipoValutazione == d.IdTipo, ct);
        var prima = v is null ? null : new { v.DataManuale, v.CompresaNelDvr, v.NonDovuta, v.Nota };
        if (v is not null && v.DataManuale?.Date == d.Data?.Date && v.CompresaNelDvr == compresa && v.NonDovuta == d.NonDovuta && v.Nota == nota) return null;
        if (v is null)
        {
            if (d.Data is null && !compresa && !d.NonDovuta && nota is null) return null;
            v = new ValutazioneCliente { IdClienteArcLab = d.IdCliente, IdTipoValutazione = d.IdTipo };
            _ctx.ValutazioniCliente.Add(v);
        }
        v.DataManuale = d.Data?.Date; v.CompresaNelDvr = compresa; v.NonDovuta = d.NonDovuta; v.Nota = nota;
        v.DataUltimaModifica = DateTime.UtcNow; v.NomeUtenteModifica = NomeUtente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, azione, EsitoOperazione.Successo, "ValutazioneCliente", v.IdValutazioneCliente.ToString(),
            new { Cliente = d.IdCliente, Tipo = tipo.Nome, Prima = prima, Dopo = new { v.DataManuale, v.CompresaNelDvr, v.NonDovuta, v.Nota } }, ct);
        return null;
    }

    /// <summary>
    /// Azione rapida del cliente: le valutazioni spuntate sono «comprese nel DVR» (prendono la data del DVR), le altre no.
    /// Un audit per ogni riga che cambia.
    /// </summary>
    public async Task<(int Modificate, string? Errore)> CompreseNelDvrAsync(int idCliente, IReadOnlyCollection<int> idTipi, CancellationToken ct)
    {
        if (!await _ctx.InsediamentiArcLab.AnyAsync(i => i.IdClienteArcLab == idCliente, ct)) return (0, "Cliente non trovato.");
        var tipi = await _ctx.TipiValutazione.AsNoTracking().Where(t => t.Attivo && !t.Dvr).ToListAsync(ct);
        var attuali = await _ctx.ValutazioniCliente.AsNoTracking().Where(v => v.IdClienteArcLab == idCliente).ToListAsync(ct);
        var n = 0;
        foreach (var t in tipi)
        {
            var a = attuali.FirstOrDefault(v => v.IdTipoValutazione == t.IdTipoValutazione);
            var vuole = idTipi.Contains(t.IdTipoValutazione);
            if ((a?.CompresaNelDvr ?? false) == vuole) continue;
            var err = await SalvaAsync(new DatiValutazione(idCliente, t.IdTipoValutazione, a?.DataManuale, vuole, a?.NonDovuta ?? false, a?.Nota),
                "clienti.valutazioni.dvr", ct);
            if (err is not null) return (n, err);
            n++;
        }
        return (n, null);
    }

    // ── Excel da compilare e import ──
    private static readonly string[] Intestazioni =
    {
        "Id cliente", "Codice cliente", "Ragione sociale", "Consulenti", "Tipo di valutazione", "Data trovata nei dati", "Fonte",
        "Data ultima valutazione (a mano)", "Compresa nel DVR (sì/no)", "Non dovuta (sì/no)", "Nota", "Scadenza attuale", "Stato"
    };
    private const int ColData = 8, ColCompresa = 9, ColNonDovuta = 10, ColNota = 11;

    /// <summary>Excel cliente × tipo per il consulente: date trovate e colonne da compilare (in giallo).</summary>
    /// 21/12/2026: vale anche il filtro Cliente (testo o cliente scelto), come per l'elenco e il riepilogo.
    public async Task<byte[]> ExcelDaCompilareAsync(int mesi, string? consulente, CancellationToken ct, string? testo = null, int? idCliente = null)
    {
        var e = await ElencoAsync(new Filtri(mesi, consulente, testo, null, null, null, idCliente), ct);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Valutazioni");
        for (var i = 0; i < Intestazioni.Length; i++) ws.Cell(1, i + 1).Value = Intestazioni[i];
        var r = 2;
        foreach (var c in e.Clienti)
            foreach (var v in c.Valutazioni)
            {
                ws.Cell(r, 1).Value = c.IdCliente;
                ws.Cell(r, 2).Value = c.CodiceCliente ?? "";
                ws.Cell(r, 3).Value = c.RagioneSociale;
                ws.Cell(r, 4).Value = c.Consulenti;
                ws.Cell(r, 5).Value = v.Tipo;
                if (v.DataTrovata is DateTime dt) ws.Cell(r, 6).Value = dt;
                ws.Cell(r, 7).Value = v.FonteTrovata ?? "";
                if (v.DataManuale is DateTime dm) ws.Cell(r, ColData).Value = dm;
                ws.Cell(r, ColCompresa).Value = v.CompresaNelDvr ? "sì" : "";
                ws.Cell(r, ColNonDovuta).Value = v.NonDovuta ? "sì" : "";
                ws.Cell(r, ColNota).Value = v.Nota ?? "";
                if (v.Scadenza is DateTime sc) ws.Cell(r, 12).Value = sc;
                ws.Cell(r, 13).Value = v.Stato;
                r++;
            }
        ws.Row(1).Style.Font.Bold = true;
        ws.Column(6).Style.DateFormat.Format = "dd/MM/yyyy";
        ws.Column(ColData).Style.DateFormat.Format = "dd/MM/yyyy";
        ws.Column(12).Style.DateFormat.Format = "dd/MM/yyyy";
        if (r > 2)
            foreach (var col in new[] { ColData, ColCompresa, ColNonDovuta, ColNota })
                ws.Range(2, col, r - 1, col).Style.Fill.BackgroundColor = XLColor.LightYellow;
        ws.SheetView.FreezeRows(1);
        ws.Range(1, 1, Math.Max(r - 1, 1), Intestazioni.Length).SetAutoFilter();
        ws.Columns().AdjustToContents(1, Math.Min(r, 300));
        ws.Column(3).Width = Math.Min(ws.Column(3).Width, 45);
        ws.Column(7).Width = Math.Min(ws.Column(7).Width, 30);
        ws.Column(ColNota).Width = 40;

        var leggi = wb.Worksheets.Add("Come compilare");
        var istruzioni = new[]
        {
            "Compila solo le colonne gialle, poi in «Clienti per servizio» → «Valutazioni specifiche» usa «Importa Excel».",
            "Data ultima valutazione (a mano): gg/mm/aaaa. Vale più della data trovata nei dati. Vuota = si usa la data trovata.",
            "Compresa nel DVR: «sì» se la valutazione è dentro il DVR: prende la data dell'ultimo DVR del cliente, anche dei DVR futuri.",
            "Non dovuta: «sì» se il rischio non c'è per quel cliente (nessuna scadenza). Nota facoltativa.",
            "Non cambiare le colonne Id cliente e Tipo di valutazione: servono per riconoscere la riga. Le righe senza modifiche non si toccano.",
            "Prima di salvare il programma mostra l'anteprima delle modifiche."
        };
        for (var i = 0; i < istruzioni.Length; i++) leggi.Cell(i + 1, 1).Value = istruzioni[i];
        leggi.Column(1).Width = 120;
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public sealed record EsitoImport(IReadOnlyList<V.ModificaImport> Modifiche, IReadOnlyList<string> Errori);

    private static string Testo(IXLCell c) =>
        c.DataType == XLDataType.DateTime ? c.GetDateTime().ToString("dd/MM/yyyy") : c.GetFormattedString().Trim();

    /// <summary>Legge l'Excel compilato e restituisce le modifiche (anteprima: non salva niente).</summary>
    public async Task<EsitoImport> AnteprimaAsync(Stream file, int mesi, CancellationToken ct)
    {
        var righe = new List<V.RigaImport>();
        var errori = new List<string>();
        try
        {
            using var wb = new XLWorkbook(file);
            var ws = wb.Worksheets.FirstOrDefault(w => w.Name == "Valutazioni") ?? wb.Worksheet(1);
            if (!string.Equals(ws.Cell(1, 1).GetString().Trim(), Intestazioni[0], StringComparison.OrdinalIgnoreCase)
                || !string.Equals(ws.Cell(1, ColData).GetString().Trim(), Intestazioni[ColData - 1], StringComparison.OrdinalIgnoreCase))
                return new EsitoImport(Array.Empty<V.ModificaImport>(), new[] { "Il file non è l'Excel «da compilare» delle valutazioni: scaricalo dalla pagina e compila le colonne gialle." });
            var ultima = ws.LastRowUsed()?.RowNumber() ?? 1;
            for (var r = 2; r <= ultima; r++)
            {
                var id = Testo(ws.Cell(r, 1));
                if (id.Length == 0) continue;
                if (!int.TryParse(id, out var idCliente)) { errori.Add($"Riga {r}: id cliente «{id}» non valido."); continue; }
                righe.Add(new V.RigaImport(r, idCliente, Testo(ws.Cell(r, 5)), Testo(ws.Cell(r, ColData)), Testo(ws.Cell(r, ColCompresa)),
                    Testo(ws.Cell(r, ColNonDovuta)), Testo(ws.Cell(r, ColNota))));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new EsitoImport(Array.Empty<V.ModificaImport>(), new[] { "Il file non si legge: deve essere un Excel (.xlsx)." });
        }
        var (modifiche, err) = await ConfrontaAsync(righe, mesi, ct);
        errori.AddRange(err);
        return new EsitoImport(modifiche, errori);
    }

    private async Task<(List<V.ModificaImport>, List<string>)> ConfrontaAsync(IEnumerable<V.RigaImport> righe, int mesi, CancellationToken ct)
    {
        var tipi = (await TipiAsync(ct)).Where(t => t.Attivo).ToList();
        var perNome = tipi.GroupBy(t => t.Nome.Trim(), StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().IdTipoValutazione, StringComparer.OrdinalIgnoreCase);
        var (clienti, _, _) = await ClientiAsync(mesi, null, ct);
        var nomi = clienti.GroupBy(c => c.IdCliente).ToDictionary(g => g.Key, g => g.First().RagioneSociale);
        var attuali = (await _ctx.ValutazioniCliente.AsNoTracking().ToListAsync(ct))
            .GroupBy(v => (v.IdClienteArcLab, v.IdTipoValutazione))
            .ToDictionary(g => g.Key, g => { var v = g.First(); return new ValutazioneManuale(v.IdTipoValutazione, v.DataManuale, v.CompresaNelDvr, v.NonDovuta, v.Nota); });
        return V.Confronta(righe, perNome, nomi, attuali, DateTime.Today);
    }

    /// <summary>
    /// Salva le modifiche confermate dall'anteprima. Si ricontrolla tutto (stato attuale, clienti, tipi) e si salva riga per
    /// riga con l'audit di ognuna.
    /// </summary>
    public async Task<(int Salvate, IReadOnlyList<string> Errori)> ImportaAsync(IReadOnlyList<V.ModificaImport> conferme, int mesi, CancellationToken ct)
    {
        var righe = conferme.Select(m => new V.RigaImport(m.Riga, m.IdCliente, m.Tipo, m.Data?.ToString("dd/MM/yyyy"),
            m.Compresa ? "sì" : "", m.NonDovuta ? "sì" : "", m.Nota));
        var (modifiche, errori) = await ConfrontaAsync(righe, mesi, ct);
        var n = 0;
        foreach (var m in modifiche)
        {
            var err = await SalvaAsync(new DatiValutazione(m.IdCliente, m.IdTipo, m.Data, m.Compresa, m.NonDovuta, m.Nota), "clienti.valutazioni.import", ct);
            if (err is null) n++; else errori.Add($"Riga {m.Riga} ({m.Cliente}, {m.Tipo}): {err}");
        }
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.valutazioni.import.riepilogo", EsitoOperazione.Successo, "ValutazioneCliente", null,
            new { Confermate = conferme.Count, Salvate = n, Errori = errori.Count }, ct);
        return (n, errori);
    }
}
