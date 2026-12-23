using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.ClientiPortale;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Clienti per servizio (16/12/2026, docs/definizioni/definizione-clienti-per-servizio.md). Legge solo dal database di LabAI
/// (copie notturne di ArcLab e AZW), applica <see cref="MotoreClientiPerServizio"/>, filtra l'elenco e gestisce le tabelle
/// modificabili dalla pagina (abbinamenti, macrosettori e settori). Nessuna scrittura su ArcLab o AZW, nessuna email.
/// </summary>
public sealed class ServizioClientiPerServizio
{
    private static readonly TimeSpan Durata = TimeSpan.FromMinutes(10);
    private const string ChiaveFonte = "clienti-servizio|fonte";
    private const string ChiaveCicli = "clienti-servizio|cicli";   // 22/12/2026
    private static string ChiaveEsito(int mesi) => $"clienti-servizio|esito|{mesi}";

    private readonly ContestoLaboratorioAI _ctx;
    private readonly IMemoryCache _cache;
    private readonly IServizioAudit _audit;
    private readonly IContestoUtente _utente;

    public ServizioClientiPerServizio(ContestoLaboratorioAI ctx, IMemoryCache cache, IServizioAudit audit, IContestoUtente utente)
    {
        _ctx = ctx; _cache = cache; _audit = audit; _utente = utente;
    }

    private string? NomeUtente => Taglia(_utente.NomeCompleto ?? _utente.Email, 100);
    private static string? Taglia(string? s, int n) => s is null ? null : s.Length > n ? s[..n] : s;

    /// <summary>Dopo una modifica degli abbinamenti i calcoli si rifanno.</summary>
    public void Svuota()
    {
        foreach (var m in MotoreClientiPerServizio.Periodi) _cache.Remove(ChiaveEsito(m));
        _cache.Remove(ChiaveCicli);
    }

    // ── Valori iniziali (solo se le tabelle sono vuote) ──
    public async Task AssicuraValoriInizialiAsync(CancellationToken ct)
    {
        if (!await _ctx.AbbinamentiMacrocategoria.AnyAsync(ct))
        {
            foreach (var a in ValoriInizialiClientiPerServizio.Abbinamenti())
                _ctx.AbbinamentiMacrocategoria.Add(new AbbinamentoMacrocategoria
                {
                    Tipo = a.Tipo, Valore = a.Valore, Macrocategoria = a.Macrocategoria, ParoleDescrizione = a.ParoleDescrizione,
                    NomeUtenteModifica = "Valori iniziali"
                });
            await _ctx.SaveChangesAsync(ct);
        }
        if (!await _ctx.Macrosettori.AnyAsync(ct))
        {
            var pacchetti = await _ctx.PacchettiConsulenza.AsNoTracking().Select(p => new { p.IdPacchettoConsulenza, p.Nome }).ToListAsync(ct);
            var ordine = 0;
            foreach (var m in ValoriInizialiClientiPerServizio.Macrosettori())
            {
                var ms = new Macrosettore { Nome = m.Nome, Parole = m.Parole, Ordine = ordine += 10, NomeUtenteModifica = "Valori iniziali" };
                _ctx.Macrosettori.Add(ms);
                await _ctx.SaveChangesAsync(ct);
                var os = 0;
                foreach (var s in m.Settori)
                    _ctx.Settori.Add(new Settore
                    {
                        IdMacrosettore = ms.IdMacrosettore, Nome = s.Nome, Parole = s.Parole, Ordine = os += 10, NomeUtenteModifica = "Valori iniziali",
                        IdPacchettoConsulenza = pacchetti.FirstOrDefault(p => string.Equals(p.Nome.Trim(), s.Pacchetto, StringComparison.OrdinalIgnoreCase))?.IdPacchettoConsulenza
                    });
                await _ctx.SaveChangesAsync(ct);
            }
        }
    }

    // ── Dati di partenza (copie notturne), tenuti in memoria 10 minuti ──
    private sealed record Fonte(
        IReadOnlyList<ClienteServizi> Clienti,
        IReadOnlyList<CommessaServizio> Commesse,
        IReadOnlyList<RigaFatturaServizio> Righe48Mesi,
        IReadOnlyDictionary<string, List<(string Centro, string Commessa)>> Analitica,
        IReadOnlyDictionary<string, string> NomiCommesseAzw,
        IReadOnlyDictionary<string, (string? Zona, string? Email)> Azw,
        IReadOnlyDictionary<string, string> Responsabili,
        IReadOnlySet<string> NonConsulenti,
        InfoDati Info,
        IReadOnlyDictionary<string, string> CodiciVenditore);   // 21/12/2026: codice cliente AZW → ANACF.CODVET

    /// <summary>Da quando ci sono i dati e quando sono stati aggiornati (mostrato nella pagina).</summary>
    public sealed record InfoDati(DateTime? ArcLabAggiornatoUtc, DateTime? AzwAggiornatoUtc, DateTime? PrimaFatturaAzw,
        DateTime? PrestazioniRegolariDal, string? AvvisoImport);

    private async Task<Fonte> FonteAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(ChiaveFonte, out Fonte? f) && f is not null) return f;
        var oggi = DateTime.Today;
        var dal48 = oggi.AddMonths(-MotoreClientiPerServizio.Periodi.Max());

        var sedi = await _ctx.InsediamentiArcLab.AsNoTracking().Where(i => i.ClienteAttivo).ToListAsync(ct);
        // 17/12/2026: codice fiscale dall'anagrafica AZW (in ArcLab è quasi sempre vuoto), per associazioni e A.S.D. senza P.IVA.
        var cfAzw = (await _ctx.AzwClienti.AsNoTracking().Where(c => c.CodiceFiscale != null && c.CodiceFiscale != "")
                .Select(c => new { c.CodiceCliente, c.CodiceFiscale }).ToListAsync(ct))
            .GroupBy(c => c.CodiceCliente.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().CodiceFiscale, StringComparer.OrdinalIgnoreCase);
        var clienti = sedi.GroupBy(i => i.IdClienteArcLab)
            .Select(g =>
            {
                var attive = g.Where(i => !i.NonInUso).OrderBy(i => i.IdInsediamento)
                    .Select(i => new SedeCliente(i.IdInsediamento, i.NomeInsediamento, i.Indirizzo, i.Cap, i.Citta, i.Provincia, i.EmailSede)).ToList();
                var p = g.First();
                var cf = p.CodiceCliente is { } cod && cfAzw.TryGetValue(cod.Trim(), out var x) ? x : null;
                return new ClienteServizi(g.Key, p.CodiceCliente, p.RagioneSociale, p.PartitaIva, p.EmailCliente, attive,
                    PartitaIvaSegnaposto.CodiceFiscale(null, cf));
            })
            .Where(c => c.Sedi.Count > 0).ToList();

        var commesse = (await _ctx.CommesseServizioArcLab.AsNoTracking().ToListAsync(ct))
            .Select(c => new CommessaServizio(c.IdCommessa, c.IdInsediamento, c.IdTipoCommessa, c.IdTipoIncarico, c.DescrizioneIncarico,
                c.DataCommessa, c.DataScadenza, c.Chiusa, c.UltimaPrestazione)).ToList();

        var righe = (await _ctx.VociDocumentiVenditaAzw.AsNoTracking()
                .Where(v => v.TipoDocumento == "FE" && v.DataDocumento >= dal48 && v.Importo != 0)
                .Select(v => new { v.CodiceCliente, v.AnnoDocumento, v.NumeroDocumento, v.DataDocumento, v.Centro, v.Voce, v.Commessa, v.Descrizione })
                .ToListAsync(ct))
            .Select(v => new RigaFatturaServizio(v.CodiceCliente.Trim(), v.AnnoDocumento, v.NumeroDocumento.Trim(), v.DataDocumento, v.Centro, v.Voce, v.Commessa, v.Descrizione))
            .ToList();

        var analitica = new Dictionary<string, List<(string Centro, string Commessa)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in await _ctx.AzwRigheFattura.AsNoTracking().Where(r => r.Commessa != null && r.Commessa != "")
                     .Select(r => new { r.ChiaveFattura, r.Centro, r.Commessa }).ToListAsync(ct))
        {
            if (!analitica.TryGetValue(r.ChiaveFattura, out var l)) analitica[r.ChiaveFattura] = l = new();
            l.Add((r.Centro, r.Commessa!.Trim()));
        }

        // 19/12/2026: nomi da mostrare dei consulenti (clienti.NomiConsulenti) al posto dei nomi AZW, dove compilati.
        var tabellaNomi = await _ctx.NomiConsulenti.AsNoTracking().ToListAsync(ct);
        var nomiCommesse = NomiConsulenti.Applica((await _ctx.CommesseAzw.AsNoTracking().Select(c => new { c.Codice, c.Descrizione }).ToListAsync(ct))
                .GroupBy(c => c.Codice.Trim().ToUpperInvariant()).ToDictionary(g => g.Key, g => (string?)(g.First().Descrizione ?? g.Key)), tabellaNomi)
            .ToDictionary(x => x.Key, x => x.Value ?? x.Key, StringComparer.OrdinalIgnoreCase);
        var anagrafica = (await _ctx.AzwClienti.AsNoTracking().Select(c => new { c.CodiceCliente, c.Zona, c.Email, c.CodiceVenditore }).ToListAsync(ct))
            .GroupBy(c => c.CodiceCliente.Trim(), StringComparer.OrdinalIgnoreCase).ToList();
        var azw = anagrafica.ToDictionary(g => g.Key, g => (g.First().Zona, g.First().Email), StringComparer.OrdinalIgnoreCase);
        var codvet = anagrafica.Where(g => Commerciali.Pulito(g.First().CodiceVenditore) is not null)
            .ToDictionary(g => g.Key, g => Commerciali.Pulito(g.First().CodiceVenditore)!, StringComparer.OrdinalIgnoreCase);
        var resp = (await _ctx.ResponsabiliCliente.AsNoTracking().Where(r => r.Attivo).Select(r => new { r.Sigla, r.Nome }).ToListAsync(ct))
            .GroupBy(r => r.Sigla.Trim().ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First().Nome ?? g.Key);

        f = new Fonte(clienti, commesse, righe, analitica, nomiCommesse, azw, resp, NomiConsulenti.NonConsulenti(tabellaNomi), await InfoAsync(ct), codvet);
        _cache.Set(ChiaveFonte, f, Durata);
        return f;
    }

    private async Task<InfoDati> InfoAsync(CancellationToken ct)
    {
        var arclab = await _ctx.CommesseServizioArcLab.MaxAsync(c => (DateTime?)c.DataLettura, ct);
        var ultima = await _ctx.ImportazioniAzw.AsNoTracking().Where(i => i.Riuscita).OrderByDescending(i => i.DataOra).FirstOrDefaultAsync(ct);
        var primaFattura = await _ctx.VociDocumentiVenditaAzw.Where(v => v.TipoDocumento == "FE").MinAsync(v => (DateTime?)v.DataDocumento, ct);
        var mesi = await _ctx.PrestazioniInsediamentiArcLab.Where(p => p.IdTipoCommessa == 4 || p.IdTipoCommessa == 5)
            .GroupBy(p => new { p.Anno, p.Mese }).Select(g => new { g.Key.Anno, g.Key.Mese, N = g.Sum(x => x.Prestazioni) }).ToListAsync(ct);
        var regolari = MotoreClientiPerServizio.PrimoMeseRegolare(mesi.Select(m => (m.Anno, m.Mese, m.N)));
        // Se il primo mese «regolare» è il primo della tabella, non si sa da quando: si considera coperto.
        if (regolari is DateTime r && mesi.Count > 0 && mesi.Min(m => new DateTime(m.Anno, m.Mese, 1)) >= r) regolari = null;
        string? avviso = null;
        if (ultima?.Messaggio is { } msg && msg.Contains("copie ArcLab NON aggiornate", StringComparison.Ordinal))
            avviso = msg[msg.IndexOf("copie ArcLab NON aggiornate", StringComparison.Ordinal)..];
        var ultimoTentativo = await _ctx.ImportazioniAzw.AsNoTracking().OrderByDescending(i => i.DataOra).FirstOrDefaultAsync(ct);
        if (ultimoTentativo is { Riuscita: false })
            avviso = $"L'ultimo aggiornamento notturno ({ultimoTentativo.DataOra.ToLocalTime():dd/MM/yyyy HH:mm}) non è riuscito: si vedono i dati precedenti. {ultimoTentativo.Messaggio}";
        return new InfoDati(arclab, ultima?.DataOra, primaFattura, regolari, Taglia(avviso, 600));
    }

    public async Task<(EsitoClientiPerServizio Esito, InfoDati Info, DateTime Dal)> EsitoAsync(int mesi, CancellationToken ct)
    {
        mesi = MotoreClientiPerServizio.PeriodoValido(mesi);
        var fonte = await FonteAsync(ct);
        var dal = DateTime.Today.AddMonths(-mesi);
        if (_cache.TryGetValue(ChiaveEsito(mesi), out EsitoClientiPerServizio? e) && e is not null) return (e, fonte.Info, dal);
        var regole = new RegoleMacrocategoria(await _ctx.AbbinamentiMacrocategoria.AsNoTracking().Where(a => a.Attivo).ToListAsync(ct));
        e = MotoreClientiPerServizio.Calcola(new DatiClientiPerServizio
        {
            Clienti = fonte.Clienti, Commesse = fonte.Commesse,
            Righe = fonte.Righe48Mesi.Where(r => r.Data >= dal).ToList(),
            Analitica = fonte.Analitica, NomiCommesseAzw = fonte.NomiCommesseAzw, AnagraficaAzw = fonte.Azw, NomiResponsabili = fonte.Responsabili,
            CommesseNonConsulenti = fonte.NonConsulenti,
            Oggi = DateTime.Today, Dal = dal
        }, regole);
        _cache.Set(ChiaveEsito(mesi), e, Durata);
        return (e, fonte.Info, dal);
    }

    // ── Cicli annuali ArcLab (22/12/2026, programma attività, definizione-clienti-per-servizio.md §11) ──

    /// <summary>Ciclo ArcLab (Prestazioni) con il suo cliente e servizio. <c>DaIgnorare</c> = aperto su una commessa chiusa o
    /// scaduta, o su una sede «non in uso»: non va fatto, non si mostra.</summary>
    public sealed record CicloServizio(int IdPrestazione, int IdCommessa, int IdInsediamento, int IdCliente, string? CodiceCliente,
        string RagioneSociale, string Macrocategoria, string? Descrizione, DateTime DataInizio, DateTime? DataFine, DateTime? DataFattura,
        DateTime DataPrevista, string? Responsabile, string? CommessaResponsabile, string? Sede, StatoCiclo Stato, bool DaIgnorare,
        int? TamponiCompresi = null);   // 23/12/2026: DurataPres = tamponi compresi

    /// <summary>Cicli della copia notturna, di clienti attivi e con un servizio riconosciuto (tenuti in memoria 10 minuti).</summary>
    public async Task<IReadOnlyList<CicloServizio>> CicliAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(ChiaveCicli, out IReadOnlyList<CicloServizio>? c) && c is not null) return c;
        var oggi = DateTime.Today;
        var regole = new RegoleMacrocategoria(await _ctx.AbbinamentiMacrocategoria.AsNoTracking().Where(a => a.Attivo).ToListAsync(ct));
        var sedi = (await _ctx.InsediamentiArcLab.AsNoTracking().Where(i => i.ClienteAttivo).ToListAsync(ct))
            .GroupBy(i => i.IdInsediamento).ToDictionary(g => g.Key, g => g.First());
        var lista = new List<CicloServizio>();
        foreach (var p in await _ctx.PrestazioniServizioArcLab.AsNoTracking().ToListAsync(ct))
        {
            if (!sedi.TryGetValue(p.IdInsediamento, out var sede)) continue;
            var macro = regole.DaCommessa(p.IdTipoCommessa, p.IdTipoIncarico, p.DescrizioneIncarico);
            if (macro is null || macro == Macrocategorie.Esclusa) continue;
            var stato = ProgrammaAttivita.Stato(p.DataFine, p.DataFattura, p.DataPrevista, oggi);
            // Aperti su commesse chiuse o scadute, o su sedi non in uso: non si fanno più. Le commesse con scadenza futura restano.
            var ignora = p.DataFine is null && (p.CommessaChiusa || sede.NonInUso || p.ScadenzaCommessa is DateTime sc && sc.Date < oggi);
            lista.Add(new CicloServizio(p.IdPrestazione, p.IdCommessa, p.IdInsediamento, sede.IdClienteArcLab, sede.CodiceCliente, sede.RagioneSociale,
                macro, p.DescrizioneIncarico, p.DataInizio, p.DataFine, p.DataFattura, p.DataPrevista, p.Responsabile, p.CommessaResponsabile,
                sede.NomeInsediamento ?? sede.Citta, stato, ignora, p.TamponiCompresi));
        }
        c = lista;
        _cache.Set(ChiaveCicli, c, Durata);
        return c;
    }

    // ── Lavoro per sede (23/12/2026, definizione-clienti-per-servizio.md §12) ──

    /// <summary>Nome da mostrare di una commessa AZW (consulente), e se è segnata «non è un consulente».</summary>
    private static EsecutoreServizio Esecutore(Fonte fonte, string codice, string? nomeArcLab) =>
        new(codice, fonte.NomiCommesseAzw.TryGetValue(codice, out var n) && !string.IsNullOrWhiteSpace(n) ? n.Trim() : nomeArcLab?.Trim() ?? codice, 0,
            fonte.NonConsulenti.Contains(codice));

    /// <summary>
    /// Consulente di riferimento di cliente + sede + servizio: quello scelto a mano (ImpostazioniServizioSede), altrimenti il
    /// responsabile ArcLab dell'ultimo ciclo della sede (codice della commessa AZW dell'Organico). Null = restano le commesse AZW.
    /// Si legge a ogni richiesta, così una scelta a mano si vede subito.
    /// </summary>
    public async Task<Func<int, int, string, EsecutoreServizio?>> RiferimentiAsync(CancellationToken ct)
    {
        var fonte = await FonteAsync(ct);
        var manuali = (await _ctx.ImpostazioniServizioSede.AsNoTracking().Where(i => i.CodiceConsulenteRiferimento != null)
                .Select(i => new { i.IdClienteArcLab, i.IdInsediamento, i.Macrocategoria, i.CodiceConsulenteRiferimento }).ToListAsync(ct))
            .GroupBy(i => (i.IdClienteArcLab, i.IdInsediamento, i.Macrocategoria))
            .ToDictionary(g => g.Key, g => g.First().CodiceConsulenteRiferimento!.Trim().ToUpperInvariant());
        var arclab = (await CicliAsync(ct)).Where(c => !c.DaIgnorare && !string.IsNullOrWhiteSpace(c.CommessaResponsabile))
            .GroupBy(c => (c.IdInsediamento, c.Macrocategoria))
            .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.DataInizio).ThenByDescending(c => c.IdPrestazione).First());
        return (cliente, sede, macro) =>
            manuali.TryGetValue((cliente, sede, macro), out var cod) ? Esecutore(fonte, cod, null)
            : arclab.TryGetValue((sede, macro), out var c) ? Esecutore(fonte, c.CommessaResponsabile!.Trim().ToUpperInvariant(), c.Responsabile)
            : null;
    }

    /// <summary>Clienti del periodo divisi per sede (una voce per cliente + sede, con i servizi di quella sede).</summary>
    public async Task<(EsitoClientiPerServizio Esito, IReadOnlyList<ClienteSede> Sedi, InfoDati Info, DateTime Dal)> PerSedeAsync(int mesi, CancellationToken ct)
    {
        var (esito, info, dal) = await EsitoAsync(mesi, ct);
        var rif = await RiferimentiAsync(ct);
        var sedi = esito.Clienti.SelectMany(c => LavoroPerSede.Dividi(c, (sede, macro) => rif(c.Cliente.IdClienteArcLab, sede, macro))).ToList();
        return (esito, sedi, info, dal);
    }

    /// <summary>Consulenti che si possono scegliere come riferimento (commesse AZW, senza i «non consulenti»), per la scheda.</summary>
    public async Task<IReadOnlyList<(string Codice, string Nome)>> ConsulentiRiferimentoAsync(CancellationToken ct)
    {
        var fonte = await FonteAsync(ct);
        return fonte.NomiCommesseAzw.Where(x => !fonte.NonConsulenti.Contains(x.Key))
            .Select(x => (x.Key, string.IsNullOrWhiteSpace(x.Value) ? x.Key : x.Value.Trim()))
            .OrderBy(x => x.Item2, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Il testo cercato è nella sede (nome, indirizzo, comune); la «sede non indicata» non passa.</summary>
    private static bool PassaSede(SedeCliente? s, string? testo) =>
        string.IsNullOrWhiteSpace(testo) || s is not null && new[] { s.Nome, s.Indirizzo, s.Citta }
            .Any(x => (x ?? "").Contains(testo.Trim(), StringComparison.CurrentCultureIgnoreCase));

    // ── Suggerimenti per il filtro «Cliente» (16/12/2026) ──
    public sealed record SuggerimentoCliente(int IdCliente, string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? Comuni,
        string? CodiceFiscale = null);

    /// <summary>Clienti dell'elenco del periodo che corrispondono al testo (dopo 3 caratteri, massimo 20).</summary>
    /// <param name="servizi">21/12/2026: se indicati, solo i clienti con almeno uno di questi servizi.</param>
    public async Task<IReadOnlyList<SuggerimentoCliente>> SuggerimentiAsync(int mesi, string? testo, CancellationToken ct,
        IReadOnlyCollection<string>? servizi = null)
    {
        var (esito, _, _) = await EsitoAsync(mesi, ct);
        var clienti = esito.Clienti.Where(c => servizi is not { Count: > 0 } || c.Servizi.Any(s => servizi.Contains(s.Macrocategoria)));
        return RicercaClientiServizio.Suggerimenti(clienti.Select(c => c.Cliente), testo)
            .Select(c => new SuggerimentoCliente(c.IdClienteArcLab, c.CodiceCliente, c.RagioneSociale, c.PartitaIva,
                string.Join(", ", c.Sedi.Select(s => s.Citta?.Trim()).Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase).Take(3)),
                c.CodiceFiscale))
            .ToList();
    }

    // ── Elenco filtrato ──
    public sealed record Filtri(int Mesi = MotoreClientiPerServizio.PeriodoPredefinito, string? Testo = null, List<string>? Macro = null,
        string? Esecutore = null, string? Responsabile = null, int? IdMacrosettore = null, int? IdSettore = null, bool AncheAggiuntivi = false,
        string? Provincia = null, string? Comune = null, bool SoloConEmail = false, int? IdCliente = null,
        string? Manca = null, bool PiuRecenti = false, bool SoloDelConsulente = false,
        string? Commerciale = null, int? Anno = null, int? Mese = null, bool PerMese = false, string? Sede = null);
    // 23/12/2026: Sede = testo cercato nella sede (nome, indirizzo, comune). Consulente, provincia e comune ora valgono per sede.
    // 21/12/2026: Commerciale = codice venditore («-» = nessun commerciale); Anno = anno del programma dei mesi di lavorazione
    // (vuoto = anno in corso); Mese = filtro sul mese (0 = nessun mese); PerMese = ordine per mese di lavorazione.
    // 19/12/2026: Manca = «servizio mancante» (il cliente non ha quel servizio); PiuRecenti = vista per cliente ordinata per
    // attività più recente. «Esecutore» ora è il Consulente.

    public sealed record SedeRiga(string? Nome, string? Indirizzo, string? Cap, string? Citta, string? Provincia, string? Email);
    public sealed record ContattoRiga(string Nome, string? Mansione, string? Telefono, string? Cellulare, string? Email);

    // 23/12/2026: una riga per cliente + sede + servizio. Mese = scelto a mano (cliente e servizio, per la tendina);
    // MeseEffettivo/FonteMese = quello che vale per la sede (attività, scelto a mano, ciclo ArcLab).
    public sealed record RigaElenco(int IdCliente, string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? CodiceFiscale, string Macrocategoria,
        string Esecutori, string? Zona, string? Responsabile, DateTime? UltimaFattura, DateTime? UltimaAttivitaArcLab, string? Incongruenza,
        string? Macrosettore, string? Settore, string? AltriMacrosettori, string? MacrosettoreProposto, string Email,
        IReadOnlyList<SedeRiga> Sedi, IReadOnlyList<ContattoRiga> Contatti, bool DelConsulente = true,
        CommercialeCliente? Commerciale = null, int? Mese = null, int IdInsediamento = 0, string? Sede = null,
        int? MeseEffettivo = null, string? FonteMese = null);

    /// <summary>19/12/2026: cella della vista per sede (consulente e data dell'ultima fattura o attività).</summary>
    /// <param name="DiAltri">19/12/2026: con «solo i servizi del consulente», servizio seguito da altri (si mostra «·»).</param>
    public sealed record CellaServizio(string Consulenti, DateTime? Ultima, string? Incongruenza, bool DelConsulente, bool DiAltri = false, int? Mese = null,
        int? MeseEffettivo = null, string? FonteMese = null);

    /// <summary>19/12/2026: una riga per cliente (23/12/2026: per cliente + sede), una cella per servizio (manca la chiave = servizio assente).</summary>
    public sealed record RigaCliente(int IdCliente, string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? CodiceFiscale,
        string? Responsabile, string? Macrosettore, string? Settore, string Email, string Comuni, DateTime? UltimaAttivita,
        IReadOnlyDictionary<string, CellaServizio> Servizi, CommercialeCliente? Commerciale = null, int IdInsediamento = 0, string? Sede = null);

    public sealed record OpzioniFiltri(IReadOnlyList<(string Codice, string Nome)> Esecutori, IReadOnlyList<(string Sigla, string Nome)> Responsabili,
        IReadOnlyList<string> Province, IReadOnlyList<OpzioneCommerciale>? Commerciali = null);

    /// <summary>21/12/2026: commerciale per il filtro e per «lo seguo io» (Clienti = clienti dell'elenco del periodo).</summary>
    public sealed record OpzioneCommerciale(string Codice, string Nome, int Clienti);

    public sealed record ElencoClienti(IReadOnlyList<RigaElenco> Righe, IReadOnlyList<RigaCliente> PerCliente, int Clienti, IReadOnlyDictionary<string, int> PerMacro,
        IReadOnlyDictionary<string, int> Contatori, IReadOnlyList<DaAbbinare> DaAbbinare, InfoDati Info, DateTime Dal, OpzioniFiltri Opzioni,
        int Anno = 0, int Sedi = 0);

    private sealed record MacroCliente(int IdMacrosettore, int? IdSettore, bool Principale, bool Confermato);

    /// <summary>
    /// 23/12/2026: mese che vale per cliente + sede + servizio nell'anno: la prossima attività da fare del programma, poi il mese
    /// scelto a mano (cliente e servizio), poi il ciclo ArcLab da fare (se nessuno, l'ultimo chiuso con «(fatturato)»).
    /// </summary>
    public async Task<Func<int, int, string, MeseSede>> MesiAsync(int anno, CancellationToken ct)
    {
        var manuali = (await _ctx.MesiLavorazione.AsNoTracking().Where(m => m.Anno == anno && m.Mese != null)
                .Select(m => new { m.IdClienteArcLab, m.Macrocategoria, m.Mese }).ToListAsync(ct))
            .GroupBy(m => (m.IdClienteArcLab, m.Macrocategoria)).ToDictionary(g => g.Key, g => (int?)g.First().Mese);
        var attivita = (await _ctx.AttivitaProgramma.AsNoTracking().Where(a => a.Anno == anno && a.Stato == (byte)StatoAttivita.DaFare && a.MesePrevisto != null)
                .Select(a => new { a.IdClienteArcLab, a.IdInsediamento, a.Macrocategoria, a.MesePrevisto }).ToListAsync(ct))
            .ToLookup(a => (a.IdClienteArcLab, a.IdInsediamento, a.Macrocategoria), a => (int?)a.MesePrevisto);
        var cicli = (await CicliAsync(ct)).Where(c => !c.DaIgnorare && c.DataPrevista.Year == anno)
            .ToLookup(c => (c.IdInsediamento, c.Macrocategoria), c => (c.DataPrevista, c.Stato));
        return (cliente, sede, macro) => LavoroPerSede.Mese(attivita[(cliente, sede, macro)], manuali.GetValueOrDefault((cliente, macro)),
            sede == LavoroPerSede.SedeNonIndicata ? Enumerable.Empty<(DateTime, StatoCiclo)>() : cicli[(sede, macro)]);
    }

    public async Task<ElencoClienti> ElencoAsync(Filtri f, CancellationToken ct)
    {
        var (esito, perSede, info, dal) = await PerSedeAsync(f.Mesi, ct);
        var nomiMacro = await _ctx.Macrosettori.AsNoTracking().ToDictionaryAsync(m => m.IdMacrosettore, m => m.Nome, ct);
        var nomiSett = await _ctx.Settori.AsNoTracking().ToDictionaryAsync(s => s.IdSettore, s => s.Nome, ct);
        var macroClienti = (await _ctx.MacrosettoriClienti.AsNoTracking().Where(m => m.Attivo)
                .Select(m => new { m.IdClienteArcLab, m.IdMacrosettore, m.IdSettore, m.Principale, m.Confermato }).ToListAsync(ct))
            .ToLookup(m => m.IdClienteArcLab, m => new MacroCliente(m.IdMacrosettore, m.IdSettore, m.Principale, m.Confermato));

        // 21/12/2026: commerciale (AZW, altrimenti «lo seguo io») e mesi di lavorazione dell'anno scelto.
        var fonte = await FonteAsync(ct);
        var nomiComm = await NomiCommercialiAsync(ct);
        var assegnati = (await _ctx.AssegnazioniCommerciale.AsNoTracking().Where(a => a.Attiva).Select(a => new { a.IdClienteArcLab, a.CodiceVenditore }).ToListAsync(ct))
            .GroupBy(a => a.IdClienteArcLab).ToDictionary(g => g.Key, g => g.First().CodiceVenditore);
        CommercialeCliente Comm(ClienteServizi c) => Commerciali.Risolvi(
            c.CodiceCliente is { } cc && fonte.CodiciVenditore.TryGetValue(cc.Trim(), out var cv) ? cv : null,
            assegnati.GetValueOrDefault(c.IdClienteArcLab), nomiComm);
        var anno = f.Anno is int an && MesiLavorazione.AnnoValido(an, DateTime.Today) ? an : DateTime.Today.Year;
        var manuali = (await _ctx.MesiLavorazione.AsNoTracking().Where(m => m.Anno == anno).Select(m => new { m.IdClienteArcLab, m.Macrocategoria, m.Mese }).ToListAsync(ct))
            .GroupBy(m => (m.IdClienteArcLab, m.Macrocategoria)).ToDictionary(g => g.Key, g => (int?)g.First().Mese);
        var mesi = await MesiAsync(anno, ct);
        MeseSede Mese(ClienteSede cs, ServizioCliente s) => mesi(cs.Cliente.Cliente.IdClienteArcLab, cs.IdInsediamento, s.Macrocategoria);

        // 16/12/2026: filtro «Cliente» con il motore di «Codice cliente portale»: un cliente scelto dai suggerimenti, oppure il testo.
        var filtroTesto = f.IdCliente is null ? RicercaClientiServizio.Filtro(f.Testo) : null;
        var macroScelte = (f.Macro ?? new()).Where(m => Macrocategorie.Tutte.Contains(m)).ToHashSet();
        var manca = f.Manca is { } mm && Macrocategorie.Tutte.Contains(mm) ? mm : null;
        bool Luogo(ClienteSede cs, Func<SedeCliente, bool> passa) => cs.Sede is { } s ? passa(s) : cs.Cliente.Cliente.Sedi.Any(passa);
        var righe = new List<(ClienteSede CS, ServizioCliente S)>();
        foreach (var cs in perSede)
        {
            var c = cs.Cliente;
            if (f.IdCliente is int idc && c.Cliente.IdClienteArcLab != idc) continue;
            if (filtroTesto is not null && !filtroTesto(c.Cliente)) continue;
            if (!string.IsNullOrEmpty(f.Responsabile) && !string.Equals(c.Zona, f.Responsabile, StringComparison.OrdinalIgnoreCase)) continue;
            if (f.SoloConEmail && c.Email.Count == 0) continue;
            if (!string.IsNullOrWhiteSpace(f.Provincia) && !Luogo(cs, s => string.Equals(s.Provincia?.Trim(), f.Provincia.Trim(), StringComparison.OrdinalIgnoreCase))) continue;
            if (!string.IsNullOrWhiteSpace(f.Comune) && !Luogo(cs, s => (s.Citta ?? "").Contains(f.Comune.Trim(), StringComparison.OrdinalIgnoreCase))) continue;
            if (!PassaSede(cs.Sede, f.Sede)) continue;
            if (f.IdMacrosettore is not null || f.IdSettore is not null)
            {
                var conf = macroClienti[c.Cliente.IdClienteArcLab].Where(m => m.Confermato && (f.AncheAggiuntivi || m.Principale));
                if (f.IdMacrosettore is int idm && !conf.Any(m => m.IdMacrosettore == idm)) continue;
                if (f.IdSettore is int ids && !conf.Any(m => m.IdSettore == ids)) continue;
            }
            // «Servizio mancante» sul cliente intero; consulente sulla sede (23/12/2026: passa la sede se il consulente ne segue un servizio).
            if (manca is not null && c.Servizi.Any(s => s.Macrocategoria == manca)) continue;
            var servizi = VistaPerCliente.Servizi(cs.PerSede, macroScelte, f.Esecutore, null);
            if (servizi is null) continue;
            if (!Commerciali.Passa(Comm(c.Cliente), f.Commerciale)) continue;
            // 21/12/2026: filtro sul mese di lavorazione (23/12/2026: quello che vale per la sede).
            if (f.Mese is not null)
            {
                servizi = servizi.Where(s => MesiLavorazione.Passa(Mese(cs, s).Mese, f.Mese)).ToList();
                if (servizi.Count == 0) continue;
            }
            foreach (var s in servizi) righe.Add((cs, s));
        }

        var idSedi = righe.SelectMany(r => r.CS.Sede is { } s ? new[] { s.IdInsediamento } : r.CS.Cliente.Cliente.Sedi.Select(x => x.IdInsediamento)).Distinct().ToList();
        var contatti = (idSedi.Count == 0 ? new List<ContattoSedeArcLab>()
                : await _ctx.ContattiArcLab.AsNoTracking().Where(x => idSedi.Contains(x.IdInsediamento)).ToListAsync(ct))
            .ToLookup(x => x.IdInsediamento);
        IReadOnlyList<SedeCliente> SediRiga(ClienteSede cs) => cs.Sede is { } s ? new[] { s } : cs.Cliente.Cliente.Sedi;

        string? Nome(int? id, Dictionary<int, string> d) => id is int i && d.TryGetValue(i, out var n) ? n : null;
        var elenco = righe.Where(r => VistaPerCliente.InElenco(r.S, f.Esecutore, f.SoloDelConsulente)).Select(r =>
        {
            var c = r.CS.Cliente;
            var mc = macroClienti[c.Cliente.IdClienteArcLab].ToList();
            var principale = mc.FirstOrDefault(m => m.Principale && m.Confermato);
            var proposto = mc.FirstOrDefault(m => m.Principale && !m.Confermato);
            var altri = string.Join("; ", mc.Where(m => !m.Principale && m.Confermato).Select(m => Nome(m.IdMacrosettore, nomiMacro)).Where(n => n is not null));
            // 23/12/2026: contatti ArcLab solo con un telefono, un cellulare o un'email; nome finto → «(senza nome)».
            var cont = SediRiga(r.CS).SelectMany(s => contatti[s.IdInsediamento])
                .Where(x => LavoroPerSede.ContattoUtile(x.Telefono, x.Cellulare, x.Email))
                .Select(x => new ContattoRiga(LavoroPerSede.NomeContatto(x.Nome, x.Cognome), x.Mansione, x.Telefono, x.Cellulare, x.Email)).ToList();
            var me = Mese(r.CS, r.S);
            return new RigaElenco(c.Cliente.IdClienteArcLab, c.Cliente.CodiceCliente, c.Cliente.RagioneSociale, c.Cliente.PartitaIva,
                c.Cliente.CodiceFiscale, r.S.Macrocategoria,
                VistaPerCliente.Consulenti(r.S),
                c.Zona, c.Responsabile ?? c.Zona, r.S.UltimaFattura, r.S.UltimaAttivitaArcLab, r.S.Incongruenza,
                Nome(principale?.IdMacrosettore, nomiMacro), Nome(principale?.IdSettore, nomiSett), altri.Length > 0 ? altri : null,
                proposto is null ? null : Nome(proposto.IdMacrosettore, nomiMacro),
                string.Join("; ", c.Email),
                SediRiga(r.CS).Select(s => new SedeRiga(s.Nome, s.Indirizzo, s.Cap, s.Citta, s.Provincia, s.Email)).ToList(), cont,
                string.IsNullOrEmpty(f.Esecutore) || VistaPerCliente.SegueServizio(r.S, f.Esecutore),
                Comm(c.Cliente), manuali.GetValueOrDefault((c.Cliente.IdClienteArcLab, r.S.Macrocategoria)),
                r.CS.IdInsediamento, LavoroPerSede.NomeSede(r.CS.Sede), me.Mese, me.Fonte);
        }).ToList();
        // 21/12/2026: ordine per mese di lavorazione (prima gennaio, in fondo chi non ha il mese), poi come prima.
        if (f.PerMese) elenco = elenco.OrderBy(r => MesiLavorazione.Ordine(r.MeseEffettivo)).ToList();

        // 19/12/2026: vista per cliente (23/12/2026: per cliente + sede), dalle stesse righe filtrate.
        var perCliente = righe.GroupBy(r => (r.CS.Cliente.Cliente.IdClienteArcLab, r.CS.IdInsediamento)).Select(g =>
        {
            var cs = g.First().CS;
            var c = cs.Cliente;
            var riga = elenco.FirstOrDefault(e => e.IdCliente == g.Key.IdClienteArcLab && e.IdInsediamento == g.Key.IdInsediamento)
                       ?? elenco.First(e => e.IdCliente == g.Key.IdClienteArcLab);
            var celle = g.ToDictionary(x => x.S.Macrocategoria, x =>
            {
                if (!VistaPerCliente.InElenco(x.S, f.Esecutore, f.SoloDelConsulente)) return new CellaServizio("", null, null, false, DiAltri: true);
                var me = Mese(x.CS, x.S);
                return new CellaServizio(VistaPerCliente.Consulenti(x.S), VistaPerCliente.UltimaData(x.S),
                    x.S.Incongruenza, string.IsNullOrEmpty(f.Esecutore) || VistaPerCliente.SegueServizio(x.S, f.Esecutore),
                    Mese: manuali.GetValueOrDefault((c.Cliente.IdClienteArcLab, x.S.Macrocategoria)), MeseEffettivo: me.Mese, FonteMese: me.Fonte);
            });
            var comuni = string.Join(", ", SediRiga(cs).Select(s => s.Citta?.Trim()).Where(x => !string.IsNullOrEmpty(x)).Distinct(StringComparer.OrdinalIgnoreCase));
            return new RigaCliente(g.Key.IdClienteArcLab, c.Cliente.CodiceCliente, c.Cliente.RagioneSociale, c.Cliente.PartitaIva, c.Cliente.CodiceFiscale,
                riga.Responsabile, riga.Macrosettore, riga.Settore, riga.Email, comuni, celle.Values.Where(x => !x.DiAltri).Max(x => x.Ultima), celle,
                riga.Commerciale, cs.IdInsediamento, LavoroPerSede.NomeSede(cs.Sede));
        }).Where(r => r.Servizi.Values.Any(x => !x.DiAltri));
        var perClienteOrdinati = (f.PerMese
            ? perCliente.OrderBy(x => x.Servizi.Values.Where(c => !c.DiAltri).Select(c => MesiLavorazione.Ordine(c.MeseEffettivo)).DefaultIfEmpty(13).Min())
                .ThenBy(x => x.RagioneSociale, StringComparer.CurrentCultureIgnoreCase)
            : f.PiuRecenti
            ? perCliente.OrderByDescending(x => VistaPerCliente.DataPerOrdine(x.UltimaAttivita, DateTime.Today) ?? DateTime.MinValue)   // date future = oggi
                .ThenBy(x => x.RagioneSociale, StringComparer.CurrentCultureIgnoreCase)
            : perCliente.OrderBy(x => x.RagioneSociale, StringComparer.CurrentCultureIgnoreCase)).ToList();

        var perMacro = Macrocategorie.Tutte.ToDictionary(m => m, m => elenco.Where(r => r.Macrocategoria == m).Select(r => r.IdCliente).Distinct().Count());
        var tutti = esito.Clienti;
        var opzioni = new OpzioniFiltri(
            // 19/12/2026: un consulente per nome da mostrare (es. GIANLU e REMEDI = «Remedia Gianluca»), senza i «non consulenti».
            // 23/12/2026: anche i responsabili ArcLab diventati consulenti di una sede.
            perSede.SelectMany(c => c.PerSede.Servizi).SelectMany(s => s.Esecutori).Where(e => e.Codice.Length > 0 && !e.NonConsulente)
                .GroupBy(e => e.Nome, StringComparer.OrdinalIgnoreCase)
                .Select(g => (string.Join(", ", g.Select(e => e.Codice.ToUpperInvariant()).Distinct().Order()), g.Key))
                .OrderBy(x => x.Item2, StringComparer.CurrentCultureIgnoreCase)
                .Prepend(("", MotoreClientiPerServizio.UfficioFormazione)).ToList(),
            tutti.Where(c => c.Zona is not null).GroupBy(c => c.Zona!).Select(g => (g.Key, g.First().Responsabile ?? g.Key)).OrderBy(x => x.Item2).ToList(),
            tutti.SelectMany(c => c.Cliente.Sedi).Select(s => s.Provincia?.Trim().ToUpperInvariant()).Where(p => !string.IsNullOrEmpty(p))
                .Distinct().OrderBy(p => p).ToList()!,
            // 21/12/2026: commerciali dei clienti del periodo, più quelli della scheda «Commerciali» (per «lo seguo io»).
            tutti.Select(c => Comm(c.Cliente).Codice).Where(x => x is not null).Concat(nomiComm.Keys)
                .GroupBy(x => x!).Select(g => new OpzioneCommerciale(g.Key, Commerciali.Nome(g.Key, nomiComm), g.Count() - (nomiComm.ContainsKey(g.Key) ? 1 : 0)))
                .OrderBy(x => x.Nome, StringComparer.CurrentCultureIgnoreCase).ToList());
        return new ElencoClienti(elenco, perClienteOrdinati, elenco.Select(r => r.IdCliente).Distinct().Count(), perMacro, esito.Contatori, esito.DaAbbinare, info, dal, opzioni, anno,
            elenco.Select(r => (r.IdCliente, r.IdInsediamento)).Distinct().Count());
    }


    // ── Abbinamenti ──
    public Task<List<AbbinamentoMacrocategoria>> AbbinamentiAsync(CancellationToken ct) =>
        _ctx.AbbinamentiMacrocategoria.AsNoTracking().OrderBy(a => a.Tipo).ThenBy(a => a.Valore).ThenBy(a => a.ParoleDescrizione == null).ToListAsync(ct);

    public sealed record DatiAbbinamento(string? Tipo, string? Valore, string? ParoleDescrizione, string? Macrocategoria);

    /// <summary>Crea (id null) o modifica un abbinamento. Restituisce il messaggio di errore, o null se è andato bene.</summary>
    public async Task<string?> SalvaAbbinamentoAsync(int? id, DatiAbbinamento d, CancellationToken ct)
    {
        var tipo = d.Tipo?.Trim() ?? "";
        var valore = (d.Valore ?? "").Trim();
        var macro = d.Macrocategoria?.Trim() ?? "";
        if (!TipiAbbinamento.Tutti.Contains(tipo)) return "Tipo non valido.";
        if (!Macrocategorie.Scelte.Contains(macro)) return "Macrocategoria non valida.";
        if (valore.Length == 0 || valore.Length > 100) return "Scrivi il valore (al massimo 100 caratteri).";
        if (tipo == TipiAbbinamento.TipoIncarico && RegoleMacrocategoria.Intervallo(valore) is null) return "Tipo incarico: un numero (es. 117) o un intervallo (es. 93-111).";
        if (tipo is TipiAbbinamento.VoceAzw or TipiAbbinamento.CentroAzw) valore = valore.ToUpperInvariant();
        var parole = string.IsNullOrWhiteSpace(d.ParoleDescrizione) || tipo != TipiAbbinamento.VoceAzw ? null : Taglia(d.ParoleDescrizione.Trim(), 200);
        AbbinamentoMacrocategoria a;
        if (id is int i)
        {
            a = await _ctx.AbbinamentiMacrocategoria.FirstOrDefaultAsync(x => x.IdAbbinamentoMacrocategoria == i, ct) ?? throw new KeyNotFoundException();
        }
        else _ctx.AbbinamentiMacrocategoria.Add(a = new AbbinamentoMacrocategoria());
        var prima = id is null ? null : new { a.Tipo, a.Valore, a.ParoleDescrizione, a.Macrocategoria };
        a.Tipo = tipo; a.Valore = valore; a.ParoleDescrizione = parole; a.Macrocategoria = macro;
        a.IdUtenteModifica = _utente.IdUtente; a.NomeUtenteModifica = NomeUtente; a.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, id is null ? "clienti.perservizio.abbinamento.nuovo" : "clienti.perservizio.abbinamento.modifica",
            EsitoOperazione.Successo, "AbbinamentoMacrocategoria", a.IdAbbinamentoMacrocategoria.ToString(),
            new { Prima = prima, Dopo = new { a.Tipo, a.Valore, a.ParoleDescrizione, a.Macrocategoria } }, ct);
        Svuota();
        return null;
    }

    public async Task<bool> AttivaAbbinamentoAsync(int id, bool attivo, CancellationToken ct)
    {
        var a = await _ctx.AbbinamentiMacrocategoria.FirstOrDefaultAsync(x => x.IdAbbinamentoMacrocategoria == id, ct);
        if (a is null) return false;
        a.Attivo = attivo; a.IdUtenteModifica = _utente.IdUtente; a.NomeUtenteModifica = NomeUtente; a.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, attivo ? "clienti.perservizio.abbinamento.riattivato" : "clienti.perservizio.abbinamento.disattivato",
            EsitoOperazione.Successo, "AbbinamentoMacrocategoria", id.ToString(), new { a.Tipo, a.Valore, a.Macrocategoria }, ct);
        Svuota();
        return true;
    }

    // ── Consulenti: nome da mostrare per commessa AZW (19/12/2026) ──
    public sealed record RigaConsulente(string Codice, string? NomeAzw, string? NomeDaMostrare, bool NonConsulente, bool Attivo,
        int Righe, int Clienti, DateTime? UltimaFattura, string? ModificatoDa, DateTime? Modificato);
    public sealed record DatiConsulente(string? NomeDaMostrare, bool NonConsulente, bool Attivo = true);

    /// <summary>Commesse AZW usate nelle fatture degli ultimi 48 mesi (e quelle già nella tabella), con il nome da mostrare.</summary>
    public async Task<List<RigaConsulente>> ConsulentiAsync(CancellationToken ct)
    {
        var dal48 = DateTime.Today.AddMonths(-MotoreClientiPerServizio.Periodi.Max());
        var uso = (await _ctx.VociDocumentiVenditaAzw.AsNoTracking()
                .Where(v => v.TipoDocumento == "FE" && v.DataDocumento >= dal48 && v.Importo != 0 && v.Commessa != null && v.Commessa != "")
                .GroupBy(v => v.Commessa!).Select(g => new { Codice = g.Key, Righe = g.Count(), Ultima = g.Max(x => x.DataDocumento),
                    Clienti = g.Select(x => x.CodiceCliente).Distinct().Count() }).ToListAsync(ct))
            .GroupBy(x => x.Codice.Trim().ToUpperInvariant())
            .ToDictionary(g => g.Key, g => (Righe: g.Sum(x => x.Righe), Clienti: g.Sum(x => x.Clienti), Ultima: g.Max(x => x.Ultima)));
        var azw = (await _ctx.CommesseAzw.AsNoTracking().ToListAsync(ct))
            .GroupBy(c => c.Codice.Trim().ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First().Descrizione);
        var tabella = (await _ctx.NomiConsulenti.AsNoTracking().ToListAsync(ct))
            .ToDictionary(n => n.CodiceCommessaAzw.Trim().ToUpperInvariant());
        return uso.Keys.Concat(tabella.Keys).Distinct().Select(k =>
        {
            var n = tabella.GetValueOrDefault(k);
            var u = uso.TryGetValue(k, out var x) ? x : (Righe: 0, Clienti: 0, Ultima: (DateTime?)null);
            return new RigaConsulente(k, azw.GetValueOrDefault(k), n?.NomeDaMostrare, n?.NonConsulente ?? false, n?.Attivo ?? true,
                u.Righe, u.Clienti, u.Ultima, n?.NomeUtenteModifica, n?.DataUltimaModifica);
        }).OrderBy(r => r.NomeDaMostrare ?? r.NomeAzw ?? r.Codice, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Salva il nome da mostrare di una commessa AZW (crea la riga se manca). Errore o null.</summary>
    public async Task<string?> SalvaConsulenteAsync(string codice, DatiConsulente d, CancellationToken ct)
    {
        codice = (codice ?? "").Trim().ToUpperInvariant();
        if (codice.Length == 0 || codice.Length > 20) return "Codice commessa non valido.";
        var esiste = await _ctx.CommesseAzw.AnyAsync(c => c.Codice.Trim().ToUpper() == codice, ct)
            || await _ctx.NomiConsulenti.AnyAsync(n => n.CodiceCommessaAzw == codice, ct);
        if (!esiste) return "Commessa AZW non trovata.";
        var n = await _ctx.NomiConsulenti.FirstOrDefaultAsync(x => x.CodiceCommessaAzw == codice, ct);
        var prima = n is null ? null : new { n.NomeDaMostrare, n.NonConsulente, n.Attivo };
        if (n is null) _ctx.NomiConsulenti.Add(n = new NomeConsulente { CodiceCommessaAzw = codice });
        n.NomeDaMostrare = NomiConsulenti.NomePulito(d.NomeDaMostrare);
        n.NonConsulente = d.NonConsulente; n.Attivo = d.Attivo;
        n.NomeUtenteModifica = NomeUtente; n.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, prima is null ? "clienti.perservizio.consulente.nuovo" : "clienti.perservizio.consulente.modifica",
            EsitoOperazione.Successo, "NomeConsulente", n.IdNomeConsulente.ToString(),
            new { Codice = codice, Prima = prima, Dopo = new { n.NomeDaMostrare, n.NonConsulente, n.Attivo } }, ct);
        Svuota();
        return null;
    }

    // ── Commerciali (21/12/2026): nome da mostrare per codice venditore AZW e «lo seguo io» ──
    /// <summary>Codice venditore → nome da mostrare (solo righe attive; nome vuoto = si mostra il codice).</summary>
    private async Task<Dictionary<string, string?>> NomiCommercialiAsync(CancellationToken ct) =>
        (await _ctx.NomiCommerciali.AsNoTracking().Where(n => n.Attivo).Select(n => new { n.CodiceVenditore, n.NomeDaMostrare }).ToListAsync(ct))
        .GroupBy(n => n.CodiceVenditore.Trim().ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First().NomeDaMostrare, StringComparer.OrdinalIgnoreCase);

    public sealed record RigaCommerciale(string Codice, string? NomeDaMostrare, bool Attivo, int ClientiAzw, int Assegnati, string? ModificatoDa, DateTime? Modificato);
    public sealed record DatiCommerciale(string? NomeDaMostrare, bool Attivo = true);

    /// <summary>Codici venditore usati in AZW, assegnati con «lo seguo io» o già nella tabella.</summary>
    public async Task<List<RigaCommerciale>> CommercialiAsync(CancellationToken ct)
    {
        var fonte = await FonteAsync(ct);
        var azw = fonte.CodiciVenditore.Values.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        var ass = (await _ctx.AssegnazioniCommerciale.AsNoTracking().Where(a => a.Attiva).Select(a => a.CodiceVenditore).ToListAsync(ct))
            .GroupBy(x => x.Trim().ToUpperInvariant()).ToDictionary(g => g.Key, g => g.Count());
        var tabella = (await _ctx.NomiCommerciali.AsNoTracking().ToListAsync(ct)).ToDictionary(n => n.CodiceVenditore.Trim().ToUpperInvariant());
        return azw.Keys.Concat(ass.Keys).Concat(tabella.Keys).Distinct().Select(k =>
        {
            var n = tabella.GetValueOrDefault(k);
            return new RigaCommerciale(k, n?.NomeDaMostrare, n?.Attivo ?? true, azw.GetValueOrDefault(k), ass.GetValueOrDefault(k), n?.NomeUtenteModifica, n?.DataUltimaModifica);
        }).OrderBy(r => r.NomeDaMostrare ?? r.Codice, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Salva il nome da mostrare di un codice venditore (crea la riga se manca; anche un codice nuovo, non ancora
    /// in AZW, per «lo seguo io»). Errore o null.</summary>
    public async Task<string?> SalvaCommercialeAsync(string codice, DatiCommerciale d, CancellationToken ct)
    {
        codice = Commerciali.Pulito(codice) ?? "";
        if (codice.Length == 0 || codice.Length > 20 || !codice.All(char.IsLetterOrDigit)) return "Codice non valido: lettere e numeri, al massimo 20.";
        var nome = string.IsNullOrWhiteSpace(d.NomeDaMostrare) ? null : Taglia(d.NomeDaMostrare.Trim(), 150);
        var n = await _ctx.NomiCommerciali.FirstOrDefaultAsync(x => x.CodiceVenditore == codice, ct);
        var prima = n is null ? null : new { n.NomeDaMostrare, n.Attivo };
        if (n is null) _ctx.NomiCommerciali.Add(n = new NomeCommerciale { CodiceVenditore = codice });
        n.NomeDaMostrare = nome; n.Attivo = d.Attivo;
        n.NomeUtenteModifica = NomeUtente; n.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, prima is null ? "clienti.perservizio.commerciale.nuovo" : "clienti.perservizio.commerciale.modifica",
            EsitoOperazione.Successo, "NomeCommerciale", n.IdNomeCommerciale.ToString(),
            new { Codice = codice, Prima = prima, Dopo = new { n.NomeDaMostrare, n.Attivo } }, ct);
        return null;
    }

    /// <summary>
    /// «Lo seguo io»: assegna il commerciale a un cliente che in AZW non ce l'ha (codice null = toglie l'assegnazione).
    /// La vecchia assegnazione si disattiva, non si cancella. Errore o null.
    /// </summary>
    public async Task<string?> AssegnaCommercialeAsync(int idCliente, string? codice, CancellationToken ct)
    {
        var sede = await _ctx.InsediamentiArcLab.AsNoTracking().Where(i => i.IdClienteArcLab == idCliente)
            .Select(i => new { i.CodiceCliente, i.RagioneSociale }).FirstOrDefaultAsync(ct);
        if (sede is null) return "Cliente non trovato.";
        codice = Commerciali.Pulito(codice);
        var fonte = await FonteAsync(ct);
        var nomi = await NomiCommercialiAsync(ct);
        if (codice is not null)
        {
            if (sede.CodiceCliente is { } cc && fonte.CodiciVenditore.TryGetValue(cc.Trim(), out var cv))
                return $"In AZW questo cliente ha già il commerciale {Commerciali.Nome(cv, nomi)}: vale AZW.";
            if (!nomi.ContainsKey(codice) && !fonte.CodiciVenditore.Values.Contains(codice))
                return "Commerciale non trovato: aggiungilo prima nella scheda «Commerciali».";
        }
        var attuale = await _ctx.AssegnazioniCommerciale.FirstOrDefaultAsync(a => a.IdClienteArcLab == idCliente && a.Attiva, ct);
        if (attuale?.CodiceVenditore == codice) return null;
        var ora = DateTime.UtcNow;
        if (attuale is not null)
        {
            attuale.Attiva = false; attuale.IdUtenteModifica = _utente.IdUtente; attuale.NomeUtenteModifica = NomeUtente; attuale.DataUltimaModifica = ora;
            await _ctx.SaveChangesAsync(ct);   // prima si disattiva (indice univoco sulle righe attive)
        }
        AssegnazioneCommerciale? nuova = null;
        if (codice is not null)
        {
            _ctx.AssegnazioniCommerciale.Add(nuova = new AssegnazioneCommerciale
            {
                IdClienteArcLab = idCliente, CodiceVenditore = codice, IdUtenteModifica = _utente.IdUtente, NomeUtenteModifica = NomeUtente, DataUltimaModifica = ora
            });
            await _ctx.SaveChangesAsync(ct);
        }
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.perservizio.commerciale.assegnazione", EsitoOperazione.Successo,
            "AssegnazioneCommerciale", (nuova?.IdAssegnazioneCommerciale ?? attuale?.IdAssegnazioneCommerciale)?.ToString(),
            new { IdCliente = idCliente, Cliente = sede.RagioneSociale, Prima = attuale?.CodiceVenditore, Dopo = codice }, ct);
        return null;
    }

    // ── Mesi di lavorazione (21/12/2026): per cliente × servizio, legati all'anno ──
    /// <summary>Salva (o svuota, con mese null) il mese di lavorazione. Errore o null.</summary>
    public async Task<string?> SalvaMeseAsync(int idCliente, string? macrocategoria, int anno, int? mese, CancellationToken ct)
    {
        var macro = Macrocategorie.Tutte.FirstOrDefault(m => string.Equals(m, macrocategoria?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (macro is null) return "Servizio non valido.";
        if (!MesiLavorazione.AnnoValido(anno, DateTime.Today)) return "Anno non valido.";
        if (!MesiLavorazione.Valido(mese)) return "Mese non valido (1–12, oppure vuoto).";
        if (!await _ctx.InsediamentiArcLab.AnyAsync(i => i.IdClienteArcLab == idCliente, ct)) return "Cliente non trovato.";
        var r = await _ctx.MesiLavorazione.FirstOrDefaultAsync(x => x.IdClienteArcLab == idCliente && x.Macrocategoria == macro && x.Anno == anno, ct);
        if (r is not null && r.Mese == mese) return null;
        var prima = r?.Mese;
        if (r is null) _ctx.MesiLavorazione.Add(r = new MeseLavorazione { IdClienteArcLab = idCliente, Macrocategoria = macro, Anno = anno });
        r.Mese = (byte?)mese; r.IdUtenteModifica = _utente.IdUtente; r.NomeUtenteModifica = NomeUtente; r.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.perservizio.mese.modifica", EsitoOperazione.Successo, "MeseLavorazione",
            r.IdMeseLavorazione.ToString(), new { IdCliente = idCliente, Servizio = macro, Anno = anno, Prima = prima, Dopo = mese }, ct);
        return null;
    }

    /// <summary>«Copia il programma dell'anno precedente»: copia i mesi dell'anno prima dove nell'anno scelto non c'è ancora
    /// niente. Quello che c'è già non si tocca. Restituisce quante righe copiate e quante lasciate stare.</summary>
    public async Task<(int Copiate, int GiaPresenti, string? Errore)> CopiaMesiAsync(int anno, CancellationToken ct)
    {
        if (!MesiLavorazione.AnnoValido(anno, DateTime.Today)) return (0, 0, "Anno non valido.");
        var prima = (await _ctx.MesiLavorazione.AsNoTracking().Where(m => m.Anno == anno - 1).ToListAsync(ct))
            .Select(m => new MesiLavorazione.Riga(m.IdClienteArcLab, m.Macrocategoria, m.Mese)).ToList();
        var ora = (await _ctx.MesiLavorazione.AsNoTracking().Where(m => m.Anno == anno).ToListAsync(ct))
            .Select(m => new MesiLavorazione.Riga(m.IdClienteArcLab, m.Macrocategoria, m.Mese)).ToList();
        var copia = MesiLavorazione.DaCopiare(prima, ora);
        var conMese = prima.Count(p => p.Mese is not null);
        if (copia.Count == 0) return (0, conMese, conMese == 0 ? $"Nel {anno - 1} non ci sono mesi di lavorazione da copiare." : null);
        var adesso = DateTime.UtcNow;
        _ctx.MesiLavorazione.AddRange(copia.Select(c => new MeseLavorazione
        {
            IdClienteArcLab = c.IdClienteArcLab, Macrocategoria = c.Macrocategoria, Anno = anno, Mese = (byte?)c.Mese,
            IdUtenteModifica = _utente.IdUtente, NomeUtenteModifica = NomeUtente, DataUltimaModifica = adesso
        }));
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.perservizio.mesi.copia", EsitoOperazione.Successo, "MeseLavorazione", null,
            new { Da = anno - 1, A = anno, Copiate = copia.Count, GiaPresenti = conMese - copia.Count,
                  Righe = copia.Select(c => new { c.IdClienteArcLab, c.Macrocategoria, c.Mese }) }, ct);
        return (copia.Count, conMese - copia.Count, null);
    }

    // ── Macrosettori e settori ──
    public sealed record SettoreVista(int IdSettore, int IdMacrosettore, string Nome, string? Parole, int Ordine, bool Attivo, int? IdPacchetto, string? Pacchetto);
    public sealed record MacrosettoreVista(int IdMacrosettore, string Nome, string? Parole, int Ordine, bool Attivo, IReadOnlyList<SettoreVista> Settori);

    public async Task<List<MacrosettoreVista>> MacrosettoriAsync(CancellationToken ct)
    {
        var pacchetti = await _ctx.PacchettiConsulenza.AsNoTracking().ToDictionaryAsync(p => p.IdPacchettoConsulenza, p => p.Nome, ct);
        var settori = await _ctx.Settori.AsNoTracking().OrderBy(s => s.Ordine).ThenBy(s => s.Nome).ToListAsync(ct);
        return (await _ctx.Macrosettori.AsNoTracking().OrderBy(m => m.Ordine).ThenBy(m => m.Nome).ToListAsync(ct))
            .Select(m => new MacrosettoreVista(m.IdMacrosettore, m.Nome, m.Parole, m.Ordine, m.Attivo,
                settori.Where(s => s.IdMacrosettore == m.IdMacrosettore)
                    .Select(s => new SettoreVista(s.IdSettore, s.IdMacrosettore, s.Nome, s.Parole, s.Ordine, s.Attivo, s.IdPacchettoConsulenza,
                        s.IdPacchettoConsulenza is int ip && pacchetti.TryGetValue(ip, out var n) ? n : null)).ToList()))
            .ToList();
    }

    public async Task<List<(int Id, string Nome)>> PacchettiAsync(CancellationToken ct) =>
        (await _ctx.PacchettiConsulenza.AsNoTracking().Where(p => p.Attivo).OrderBy(p => p.Nome).Select(p => new { p.IdPacchettoConsulenza, p.Nome }).ToListAsync(ct))
        .Select(p => (p.IdPacchettoConsulenza, p.Nome)).ToList();

    public sealed record DatiMacrosettore(string? Nome, string? Parole, int? Ordine);
    public sealed record DatiSettore(int IdMacrosettore, string? Nome, string? Parole, int? Ordine, int? IdPacchetto);

    public async Task<string?> SalvaMacrosettoreAsync(int? id, DatiMacrosettore d, CancellationToken ct)
    {
        var nome = (d.Nome ?? "").Trim();
        if (nome.Length == 0 || nome.Length > 100) return "Scrivi il nome (al massimo 100 caratteri).";
        if (await _ctx.Macrosettori.AnyAsync(m => m.Nome == nome && m.IdMacrosettore != (id ?? 0), ct)) return "Esiste già un macrosettore con questo nome.";
        Macrosettore m;
        if (id is int i) m = await _ctx.Macrosettori.FirstOrDefaultAsync(x => x.IdMacrosettore == i, ct) ?? throw new KeyNotFoundException();
        else _ctx.Macrosettori.Add(m = new Macrosettore { Ordine = (await _ctx.Macrosettori.MaxAsync(x => (int?)x.Ordine, ct) ?? 0) + 10 });
        var prima = id is null ? null : new { m.Nome, m.Parole, m.Ordine };
        m.Nome = nome; m.Parole = Taglia(d.Parole?.Trim(), 500); if (d.Ordine is int o) m.Ordine = o;
        m.IdUtenteModifica = _utente.IdUtente; m.NomeUtenteModifica = NomeUtente; m.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, id is null ? "clienti.perservizio.macrosettore.nuovo" : "clienti.perservizio.macrosettore.modifica",
            EsitoOperazione.Successo, "Macrosettore", m.IdMacrosettore.ToString(), new { Prima = prima, Dopo = new { m.Nome, m.Parole, m.Ordine } }, ct);
        return null;
    }

    public async Task<string?> SalvaSettoreAsync(int? id, DatiSettore d, CancellationToken ct)
    {
        var nome = (d.Nome ?? "").Trim();
        if (nome.Length == 0 || nome.Length > 100) return "Scrivi il nome (al massimo 100 caratteri).";
        if (!await _ctx.Macrosettori.AnyAsync(m => m.IdMacrosettore == d.IdMacrosettore, ct)) return "Macrosettore non trovato.";
        if (await _ctx.Settori.AnyAsync(s => s.IdMacrosettore == d.IdMacrosettore && s.Nome == nome && s.IdSettore != (id ?? 0), ct))
            return "In questo macrosettore esiste già un settore con questo nome.";
        Settore s;
        if (id is int i) s = await _ctx.Settori.FirstOrDefaultAsync(x => x.IdSettore == i, ct) ?? throw new KeyNotFoundException();
        else _ctx.Settori.Add(s = new Settore { Ordine = (await _ctx.Settori.Where(x => x.IdMacrosettore == d.IdMacrosettore).MaxAsync(x => (int?)x.Ordine, ct) ?? 0) + 10 });
        if (id is not null && s.IdMacrosettore != d.IdMacrosettore
            && await _ctx.MacrosettoriClienti.AnyAsync(m => m.Attivo && m.IdSettore == s.IdSettore, ct))
            return "Il settore è già usato per dei clienti: non si può spostare in un altro macrosettore.";
        var prima = id is null ? null : new { s.IdMacrosettore, s.Nome, s.Parole, s.Ordine, s.IdPacchettoConsulenza };
        s.IdMacrosettore = d.IdMacrosettore; s.Nome = nome; s.Parole = Taglia(d.Parole?.Trim(), 500); if (d.Ordine is int o) s.Ordine = o;
        s.IdPacchettoConsulenza = d.IdPacchetto;
        s.IdUtenteModifica = _utente.IdUtente; s.NomeUtenteModifica = NomeUtente; s.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, id is null ? "clienti.perservizio.settore.nuovo" : "clienti.perservizio.settore.modifica",
            EsitoOperazione.Successo, "Settore", s.IdSettore.ToString(),
            new { Prima = prima, Dopo = new { s.IdMacrosettore, s.Nome, s.Parole, s.Ordine, s.IdPacchettoConsulenza } }, ct);
        return null;
    }

    public async Task<bool> AttivaMacrosettoreAsync(int id, bool attivo, CancellationToken ct)
    {
        var m = await _ctx.Macrosettori.FirstOrDefaultAsync(x => x.IdMacrosettore == id, ct);
        if (m is null) return false;
        m.Attivo = attivo; m.IdUtenteModifica = _utente.IdUtente; m.NomeUtenteModifica = NomeUtente; m.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, attivo ? "clienti.perservizio.macrosettore.riattivato" : "clienti.perservizio.macrosettore.disattivato",
            EsitoOperazione.Successo, "Macrosettore", id.ToString(), new { m.Nome }, ct);
        return true;
    }

    public async Task<bool> AttivaSettoreAsync(int id, bool attivo, CancellationToken ct)
    {
        var s = await _ctx.Settori.FirstOrDefaultAsync(x => x.IdSettore == id, ct);
        if (s is null) return false;
        s.Attivo = attivo; s.IdUtenteModifica = _utente.IdUtente; s.NomeUtenteModifica = NomeUtente; s.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, attivo ? "clienti.perservizio.settore.riattivato" : "clienti.perservizio.settore.disattivato",
            EsitoOperazione.Successo, "Settore", id.ToString(), new { s.Nome }, ct);
        return true;
    }
}
