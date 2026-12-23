using ClosedXML.Excel;
using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;
using P = LaboratorioAI.Core.ClientiPerServizio.ProgrammaAttivita;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 22/12/2026 — Clienti per servizio → scheda «Programma attività» (richiesta di Lara Ergascov con Laura Bonci, approvata da
/// Mirko; docs/definizioni/definizione-clienti-per-servizio.md §11). Cicli annuali da ArcLab (copia notturna, sola lettura):
/// data prevista = inizio + durata della commessa, stato da ArcLab. Attività (sopralluoghi, riunione periodica, prova di
/// evacuazione…), impostazioni del contratto, numero lavoratori e contatti in LaboratorioAI. Nessuna cancellazione (si annulla
/// o si disattiva), audit su ogni modifica, contatti mai all'AI.
/// 23/12/2026 (lavoro per sede, definizione §12): righe, contratto, consulente di riferimento, attività e lavoratori per sede.
/// </summary>
public sealed class ServizioProgrammaAttivita
{
    private readonly ContestoLaboratorioAI _ctx;
    private readonly ServizioClientiPerServizio _clienti;
    private readonly IServizioAudit _audit;
    private readonly IContestoUtente _utente;

    public ServizioProgrammaAttivita(ContestoLaboratorioAI ctx, ServizioClientiPerServizio clienti, IServizioAudit audit, IContestoUtente utente)
    {
        _ctx = ctx; _clienti = clienti; _audit = audit; _utente = utente;
    }

    private string? NomeUtente => Taglia(_utente.NomeCompleto ?? _utente.Email, 100);
    private static string? Taglia(string? s, int n) => s is null ? null : s.Length > n ? s[..n] : s;
    private static string? Pulito(string? s, int n) => string.IsNullOrWhiteSpace(s) ? null : Taglia(s.Trim(), n);

    // ── Elenco ──
    // 23/12/2026 (lavoro per sede, definizione §12): Sede = testo cercato nella sede (nome, indirizzo, comune).
    public sealed record Filtri(int Anno, int Mesi, List<string> Servizi, string? Consulente, string? Responsabile, string? Testo, int? IdCliente,
        string? Stato, int? Mese, string? Sede = null);

    /// <param name="Incarico">23/12/2026: incarico abbreviato («Gestione sicurezza», «DVR», «Planimetrie»…).</param>
    /// <param name="TamponiCompresi">23/12/2026: Prestazioni.DurataPres = tamponi compresi nel ciclo (si mostra se maggiore di zero).</param>
    public sealed record CicloRiga(int IdPrestazione, int IdCommessa, string? Sede, string? Descrizione, DateTime DataInizio, DateTime DataPrevista,
        DateTime? DataFine, DateTime? DataFattura, string Stato, string? Responsabile, bool InRitardo, string Incarico, bool Fatturato,
        int? TamponiCompresi);

    public sealed record AttivitaRiga(int Id, int Tipo, string NomeTipo, string? Descrizione, int? Mese, int Stato, DateTime? DataSvolta,
        string? Consulente, string? Note, int IdInsediamento, string? Sede, string Origine, bool InRitardo, string? ModificatoDa, DateTime Modificato);

    // 23/12/2026: una riga per cliente + sede + servizio (IdInsediamento 0 = «sede non indicata»); MeseBase = mese che vale per la
    // sede (FonteMese: attività, scelto a mano, ArcLab, fatturato); ConsulenteRiferimento = codice scelto a mano (vuoto = automatico).
    public sealed record RigaProgramma(int IdCliente, string? CodiceCliente, string RagioneSociale, string Servizio, string Consulenti,
        int? MeseBase, IReadOnlyList<CicloRiga> Cicli, IReadOnlyList<AttivitaRiga> Attivita, int? Sopralluoghi, bool Riunione, bool Prova,
        int? NumeroLavoratori, int IdInsediamento, string Sede, string? FonteMese, string? ConsulenteRiferimento);

    public sealed record CicloDaVerificare(int IdCliente, string? CodiceCliente, string RagioneSociale, string? Sede, string Servizio, int IdCommessa,
        string? Incarico, string? Responsabile, DateTime DataInizio, DateTime DataPrevista);

    public sealed record ElencoProgramma(int Anno, IReadOnlyList<RigaProgramma> Righe, IReadOnlyList<CicloDaVerificare> DaVerificare,
        IReadOnlyList<string> Responsabili, IReadOnlyList<string> Consulenti, IReadOnlyDictionary<string, int> Contatori, DateTime Dal,
        DateTime? CicliLetti, IReadOnlyList<(string Codice, string Nome)> ConsulentiRiferimento);

    public async Task<ElencoProgramma> ElencoAsync(Filtri f, CancellationToken ct)
    {
        var oggi = DateTime.Today;
        var anno = MesiLavorazione.AnnoValido(f.Anno, oggi) ? f.Anno : oggi.Year;
        var (esito, perSede, _, dal) = await _clienti.PerSedeAsync(f.Mesi, ct);
        var cicli = await _clienti.CicliAsync(ct);
        var cicliAnno = cicli.Where(c => !c.DaIgnorare && c.DataPrevista.Year == anno).ToLookup(c => (c.IdInsediamento, c.Macrocategoria));
        var mesi = await _clienti.MesiAsync(anno, ct);
        var attivita = (await _ctx.AttivitaProgramma.AsNoTracking().Where(a => a.Anno == anno).ToListAsync(ct))
            .ToLookup(a => (a.IdClienteArcLab, a.IdInsediamento, a.Macrocategoria));
        var impostazioni = (await _ctx.ImpostazioniServizioSede.AsNoTracking().ToListAsync(ct))
            .GroupBy(i => (i.IdClienteArcLab, i.IdInsediamento, i.Macrocategoria)).ToDictionary(g => g.Key, g => g.First());
        var lavoratori = (await _ctx.DatiSedi.AsNoTracking().ToListAsync(ct)).GroupBy(d => (d.IdClienteArcLab, d.IdInsediamento))
            .ToDictionary(g => g.Key, g => g.First().NumeroLavoratori);

        var macroScelte = f.Servizi.Where(m => Macrocategorie.Tutte.Contains(m)).ToHashSet();
        var filtroTesto = f.IdCliente is null ? RicercaClientiServizio.Filtro(f.Testo) : null;
        var resp = string.IsNullOrWhiteSpace(f.Responsabile) ? null : f.Responsabile.Trim();
        // Responsabile della prestazione: vale sui cicli dell'anno e su quelli aperti (anche di altri anni) della sede × servizio.
        var cicliResp = resp is null ? null
            : cicli.Where(c => !c.DaIgnorare && string.Equals(c.Responsabile, resp, StringComparison.OrdinalIgnoreCase)
                    && (c.DataPrevista.Year == anno || c.DataFine is null))
                .Select(c => (c.IdInsediamento, c.Macrocategoria)).ToHashSet();

        var righe = new List<RigaProgramma>();
        var sediFiltrate = new HashSet<int>();
        foreach (var cs in perSede)
        {
            var c = cs.Cliente;
            if (f.IdCliente is int idc && c.Cliente.IdClienteArcLab != idc) continue;
            if (filtroTesto is not null && !filtroTesto(c.Cliente)) continue;
            if (!string.IsNullOrWhiteSpace(f.Sede) && !(cs.Sede is { } sd && new[] { sd.Nome, sd.Indirizzo, sd.Citta }
                    .Any(x => (x ?? "").Contains(f.Sede.Trim(), StringComparison.CurrentCultureIgnoreCase)))) continue;
            // 23/12/2026: il consulente vale sulla sede (passa se segue un servizio di questa sede).
            var servizi = VistaPerCliente.Servizi(cs.PerSede, macroScelte, f.Consulente, null);
            if (servizi is null) continue;
            var idCli = c.Cliente.IdClienteArcLab;
            var sede = cs.IdInsediamento;
            var nomeSede = LavoroPerSede.NomeSede(cs.Sede);
            sediFiltrate.Add(sede);
            foreach (var s in servizi)
            {
                if (cicliResp is not null && !cicliResp.Contains((sede, s.Macrocategoria))) continue;
                // 23/12/2026: niente doppioni (stesso incarico, stessa data e stesso stato); incarico abbreviato.
                var cic = (sede == LavoroPerSede.SedeNonIndicata ? Enumerable.Empty<ServizioClientiPerServizio.CicloServizio>() : cicliAnno[(sede, s.Macrocategoria)])
                    .GroupBy(x => (x.Descrizione?.Trim(), x.DataPrevista.Date, x.Stato)).Select(g => g.OrderBy(x => x.IdPrestazione).First())
                    .OrderBy(x => x.DataPrevista).ThenBy(x => x.Descrizione)
                    .Select(x => new CicloRiga(x.IdPrestazione, x.IdCommessa, x.Sede, x.Descrizione, x.DataInizio, x.DataPrevista, x.DataFine, x.DataFattura,
                        P.Nome(x.Stato), x.Responsabile, P.CicloInRitardo(x.Stato, x.DataPrevista, oggi), LavoroPerSede.IncaricoBreve(x.Descrizione),
                        x.Stato == StatoCiclo.Fatturato, x.TamponiCompresi > 0 ? x.TamponiCompresi : null)).ToList();
                var mese = mesi(idCli, sede, s.Macrocategoria);
                var att = attivita[(idCli, sede, s.Macrocategoria)].OrderBy(a => a.MesePrevisto ?? 13).ThenBy(a => a.Tipo).Select(a => new AttivitaRiga(a.IdAttivitaProgramma,
                    a.Tipo, P.Nome((TipoAttivita)a.Tipo), a.Descrizione, a.MesePrevisto, a.Stato, a.DataSvolta, a.ConsulenteSvolta, a.Note,
                    a.IdInsediamento, nomeSede, a.Origine, P.InRitardo(anno, a.MesePrevisto, (StatoAttivita)a.Stato, oggi), a.NomeUtenteModifica,
                    DateTime.SpecifyKind(a.DataUltimaModifica, DateTimeKind.Utc))).ToList();
                if (!PassaStato(f.Stato, cic, att)) continue;
                if (f.Mese is int me && !(me == 0
                        ? mese.Mese is null && att.All(a => a.Mese is null)
                        : mese.Mese == me || att.Any(a => a.Mese == me) || cic.Any(x => x.DataPrevista.Month == me))) continue;
                var imp = impostazioni.GetValueOrDefault((idCli, sede, s.Macrocategoria));
                righe.Add(new RigaProgramma(idCli, c.Cliente.CodiceCliente, c.Cliente.RagioneSociale, s.Macrocategoria,
                    VistaPerCliente.Consulenti(s), mese.Mese, cic, att, imp?.SopralluoghiAnno, imp?.RiunioneInContratto ?? false,
                    imp?.ProvaEvacuazioneInContratto ?? false, lavoratori.GetValueOrDefault((idCli, sede)), sede, nomeSede, mese.Fonte,
                    imp?.CodiceConsulenteRiferimento));
            }
        }
        righe = righe.OrderBy(r => r.MeseBase ?? 13).ThenBy(r => r.RagioneSociale, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(r => r.IdInsediamento == LavoroPerSede.SedeNonIndicata).ThenBy(r => r.Sede, StringComparer.CurrentCultureIgnoreCase).ThenBy(r => r.Servizio).ToList();

        // Cicli vecchi (aperti, data prevista di più di 12 mesi fa): a parte, «da verificare in ArcLab», non in rosso.
        var daVerificare = cicli.Where(c => !c.DaIgnorare && c.Stato == StatoCiclo.DaVerificare && sediFiltrate.Contains(c.IdInsediamento)
                && (macroScelte.Count == 0 || macroScelte.Contains(c.Macrocategoria))
                && (resp is null || string.Equals(c.Responsabile, resp, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(c => c.DataPrevista).Select(c => new CicloDaVerificare(c.IdCliente, c.CodiceCliente, c.RagioneSociale, c.Sede, c.Macrocategoria,
                c.IdCommessa, c.Descrizione, c.Responsabile, c.DataInizio, c.DataPrevista)).ToList();

        var tutte = righe.SelectMany(r => r.Attivita).ToList();
        var contatori = new Dictionary<string, int>
        {
            ["righe"] = righe.Count,
            ["clienti"] = righe.Select(r => r.IdCliente).Distinct().Count(),
            ["sedi"] = righe.Select(r => (r.IdCliente, r.IdInsediamento)).Distinct().Count(),
            ["attivitaDaFare"] = tutte.Count(a => a.Stato == (int)StatoAttivita.DaFare),
            ["attivitaInRitardo"] = tutte.Count(a => a.InRitardo),
            ["attivitaSvolte"] = tutte.Count(a => a.Stato == (int)StatoAttivita.Svolta),
            ["cicliDaFare"] = righe.SelectMany(r => r.Cicli).Count(x => x.Stato == P.Nome(StatoCiclo.DaFare)),
            ["cicliInRitardo"] = righe.SelectMany(r => r.Cicli).Count(x => x.InRitardo),
            ["cicliDaFatturare"] = righe.SelectMany(r => r.Cicli).Count(x => x.Stato == P.Nome(StatoCiclo.ChiusoDaFatturare)),
            ["senzaImpostazioni"] = righe.Count(r => r.Sopralluoghi is null && !r.Riunione && !r.Prova),
            ["daVerificare"] = daVerificare.Count
        };
        var responsabili = cicli.Where(c => !c.DaIgnorare && c.Responsabile is not null && (c.DataPrevista.Year >= anno - 1 || c.DataFine is null))
            .Select(c => c.Responsabile!).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        var consulenti = perSede.SelectMany(c => c.PerSede.Servizi).SelectMany(s => s.Esecutori).Where(e => e.Codice.Length > 0 && !e.NonConsulente)
            .Select(e => e.Nome).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)
            .Prepend(MotoreClientiPerServizio.UfficioFormazione).ToList();
        var letti = await _ctx.PrestazioniServizioArcLab.MaxAsync(p => (DateTime?)p.DataLettura, ct);
        return new ElencoProgramma(anno, righe, daVerificare, responsabili, consulenti, contatori, dal,
            letti is DateTime l ? DateTime.SpecifyKind(l, DateTimeKind.Utc) : null, await _clienti.ConsulentiRiferimentoAsync(ct));
    }

    /// <summary>Filtro «Stato»: ritardo (attività o ciclo in rosso), dafare, svolte, senzaattivita.</summary>
    private static bool PassaStato(string? stato, List<CicloRiga> cicli, List<AttivitaRiga> att) => stato switch
    {
        "ritardo" => att.Any(a => a.InRitardo) || cicli.Any(c => c.InRitardo),
        "dafare" => att.Any(a => a.Stato == (int)StatoAttivita.DaFare) || cicli.Any(c => c.Stato == P.Nome(StatoCiclo.DaFare)),
        "svolte" => att.Any(a => a.Stato == (int)StatoAttivita.Svolta),
        "senzaattivita" => att.Count(a => a.Stato != (int)StatoAttivita.Annullata) == 0,
        _ => true
    };

    /// <summary>23/12/2026: la sede è 0 («sede non indicata») oppure una sede di questo cliente.</summary>
    private async Task<bool> SedeValidaAsync(int idCliente, int sede, CancellationToken ct) =>
        sede == LavoroPerSede.SedeNonIndicata || await _ctx.InsediamentiArcLab.AnyAsync(s => s.IdInsediamento == sede && s.IdClienteArcLab == idCliente, ct);

    // ── Attività ──
    public sealed record DatiAttivita(int? IdCliente, string? Servizio, int? Anno, int? Tipo, string? Descrizione, int? Mese, int? Stato,
        DateTime? DataSvolta, string? Consulente, string? Note, int? IdInsediamento);

    public async Task<string?> SalvaAttivitaAsync(int? id, DatiAttivita d, CancellationToken ct)
    {
        if (d.Tipo is not int tipo || !Enum.IsDefined(typeof(TipoAttivita), (byte)tipo)) return "Scegli il tipo di attività.";
        if (!MesiLavorazione.Valido(d.Mese)) return "Mese non valido.";
        if (d.Stato is not int stato || !Enum.IsDefined(typeof(StatoAttivita), (byte)stato)) return "Stato non valido.";
        if ((TipoAttivita)tipo == TipoAttivita.Altro && string.IsNullOrWhiteSpace(d.Descrizione)) return "Per «Altro» scrivi una descrizione.";
        if ((StatoAttivita)stato == StatoAttivita.Svolta && d.DataSvolta is null) return "Per un'attività svolta scrivi la data.";
        if (d.DataSvolta is DateTime ds && ds.Date > DateTime.Today) return "La data di svolgimento non può essere nel futuro.";
        AttivitaProgramma a;
        object? prima = null;
        if (id is int i)
        {
            a = await _ctx.AttivitaProgramma.FirstOrDefaultAsync(x => x.IdAttivitaProgramma == i, ct) ?? throw new KeyNotFoundException();
            prima = Foto(a);
        }
        else
        {
            if (d.IdCliente is not int idc || idc <= 0) return "Cliente mancante.";
            if (d.Servizio is not { } sv || !Macrocategorie.Tutte.Contains(sv)) return "Servizio non valido.";
            if (d.Anno is not int an || !MesiLavorazione.AnnoValido(an, DateTime.Today)) return "Anno non valido.";
            a = new AttivitaProgramma { IdClienteArcLab = idc, Macrocategoria = sv, Anno = an, Origine = "Manuale", NomeUtenteCreazione = NomeUtente };
            _ctx.AttivitaProgramma.Add(a);
        }
        // 23/12/2026: l'attività è della sede della riga (0 = «sede non indicata»).
        var sede = d.IdInsediamento ?? a.IdInsediamento;
        if (!await SedeValidaAsync(a.IdClienteArcLab, sede, ct)) return "La sede non è di questo cliente.";
        a.Tipo = (byte)tipo; a.Descrizione = Pulito(d.Descrizione, 300); a.MesePrevisto = (byte?)d.Mese; a.Stato = (byte)stato;
        a.DataSvolta = (StatoAttivita)stato == StatoAttivita.Svolta ? d.DataSvolta?.Date : null;
        a.ConsulenteSvolta = (StatoAttivita)stato == StatoAttivita.Svolta ? Pulito(d.Consulente, 100) ?? NomeUtente : null;
        a.Note = Pulito(d.Note, 500); a.IdInsediamento = sede;
        a.DataUltimaModifica = DateTime.UtcNow; a.NomeUtenteModifica = NomeUtente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, id is null ? "clienti.programma.attivita.nuova" : "clienti.programma.attivita.modifica",
            EsitoOperazione.Successo, "AttivitaProgramma", a.IdAttivitaProgramma.ToString(), new { Prima = prima, Dopo = Foto(a) }, ct);
        return null;
    }

    private static object Foto(AttivitaProgramma a) => new
    {
        a.IdClienteArcLab, a.IdInsediamento, a.Macrocategoria, a.Anno, Tipo = P.Nome((TipoAttivita)a.Tipo), a.Descrizione, a.MesePrevisto,
        Stato = P.Nome((StatoAttivita)a.Stato), a.DataSvolta, a.ConsulenteSvolta, a.Note
    };

    // ── Impostazioni del contratto (23/12/2026: per sede, con il consulente di riferimento) ──
    public sealed record DatiImpostazioni(int IdCliente, string? Servizio, int? Sopralluoghi, bool Riunione, bool Prova, int? IdInsediamento = null,
        string? ConsulenteRiferimento = null);

    public async Task<string?> SalvaImpostazioniAsync(DatiImpostazioni d, CancellationToken ct)
    {
        if (d.Servizio is not { } sv || !Macrocategorie.Tutte.Contains(sv)) return "Servizio non valido.";
        if (d.Sopralluoghi is < 0 or > P.MassimoSopralluoghi) return $"Sopralluoghi all'anno: da 0 a {P.MassimoSopralluoghi} (vuoto = non deciso).";
        var sede = d.IdInsediamento ?? LavoroPerSede.SedeNonIndicata;
        if (!await SedeValidaAsync(d.IdCliente, sede, ct)) return "La sede non è di questo cliente.";
        var cons = string.IsNullOrWhiteSpace(d.ConsulenteRiferimento) ? null : d.ConsulenteRiferimento.Trim().ToUpperInvariant();
        if (cons is not null && !(await _clienti.ConsulentiRiferimentoAsync(ct)).Any(x => string.Equals(x.Codice, cons, StringComparison.OrdinalIgnoreCase)))
            return "Consulente di riferimento non trovato.";
        var r = await _ctx.ImpostazioniServizioSede.FirstOrDefaultAsync(x => x.IdClienteArcLab == d.IdCliente && x.IdInsediamento == sede && x.Macrocategoria == sv, ct);
        var prima = r is null ? null : new { r.SopralluoghiAnno, r.RiunioneInContratto, r.ProvaEvacuazioneInContratto, r.CodiceConsulenteRiferimento };
        if (r is null) _ctx.ImpostazioniServizioSede.Add(r = new ImpostazioniServizioSede { IdClienteArcLab = d.IdCliente, IdInsediamento = sede, Macrocategoria = sv });
        r.SopralluoghiAnno = (byte?)d.Sopralluoghi; r.RiunioneInContratto = d.Riunione; r.ProvaEvacuazioneInContratto = d.Prova;
        r.CodiceConsulenteRiferimento = cons;
        r.DataUltimaModifica = DateTime.UtcNow; r.NomeUtenteModifica = NomeUtente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.programma.impostazioni", EsitoOperazione.Successo, "ImpostazioniServizioSede",
            r.IdImpostazioniServizioSede.ToString(),
            new { d.IdCliente, IdInsediamento = sede, Servizio = sv, Prima = prima,
                Dopo = new { r.SopralluoghiAnno, r.RiunioneInContratto, r.ProvaEvacuazioneInContratto, r.CodiceConsulenteRiferimento } }, ct);
        return null;
    }

    // ── «Crea il programma dell'anno» e «Copia anno precedente» ──

    /// <summary>Crea le attività che mancano per le righe dell'elenco filtrato che hanno le impostazioni del contratto.</summary>
    public async Task<(int Create, int Righe)> CreaProgrammaAsync(Filtri f, CancellationToken ct, int? soloSede = null)
    {
        var e = await ElencoAsync(f, ct);
        var nuove = new List<AttivitaProgramma>();
        var righe = 0;
        foreach (var r in e.Righe.Where(r => (r.Sopralluoghi is not null || r.Riunione || r.Prova) && (soloSede is null || r.IdInsediamento == soloSede)))
        {
            var esistenti = r.Attivita.Select(a => new AttivitaEsistente((TipoAttivita)a.Tipo, (StatoAttivita)a.Stato, a.Mese));
            var da = P.DaCreare(new ImpostazioniServizio(r.Sopralluoghi ?? 0, r.Riunione, r.Prova), esistenti, r.MeseBase);
            if (da.Count > 0) righe++;
            nuove.AddRange(da.Select(n => Nuova(r.IdCliente, r.IdInsediamento, r.Servizio, e.Anno, n, "Automatica")));
        }
        if (nuove.Count == 0) return (0, 0);
        _ctx.AttivitaProgramma.AddRange(nuove);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.programma.crea", EsitoOperazione.Successo, "AttivitaProgramma", null,
            new { e.Anno, Create = nuove.Count, Righe = righe, Filtri = f, Sede = soloSede }, ct);
        return (nuove.Count, righe);
    }

    private AttivitaProgramma Nuova(int idCliente, int sede, string servizio, int anno, AttivitaNuova n, string origine) => new()
    {
        IdClienteArcLab = idCliente, IdInsediamento = sede, Macrocategoria = servizio, Anno = anno, Tipo = (byte)n.Tipo, MesePrevisto = (byte?)n.Mese,
        Descrizione = n.Descrizione, Stato = (byte)StatoAttivita.DaFare, Origine = origine,
        NomeUtenteCreazione = NomeUtente, NomeUtenteModifica = NomeUtente
    };

    /// <summary>Copia nell'anno scelto le attività (non annullate) dell'anno prima, come «da fare»; quelle che ci sono già restano.
    /// 23/12/2026: per cliente + sede + servizio.</summary>
    public async Task<int> CopiaAnnoPrecedenteAsync(int anno, CancellationToken ct)
    {
        var tutte = await _ctx.AttivitaProgramma.AsNoTracking().Where(a => a.Anno == anno || a.Anno == anno - 1).ToListAsync(ct);
        var nuove = new List<AttivitaProgramma>();
        foreach (var g in tutte.GroupBy(a => (a.IdClienteArcLab, a.IdInsediamento, a.Macrocategoria)))
        {
            AttivitaEsistente E(AttivitaProgramma a) => new((TipoAttivita)a.Tipo, (StatoAttivita)a.Stato, a.MesePrevisto, a.Descrizione, a.IdInsediamento);
            var da = P.DaCopiare(g.Where(a => a.Anno == anno - 1).Select(E), g.Where(a => a.Anno == anno).Select(E));
            nuove.AddRange(da.Select(n => Nuova(g.Key.IdClienteArcLab, g.Key.IdInsediamento, g.Key.Macrocategoria, anno, n, "Copia")));
        }
        if (nuove.Count == 0) return 0;
        _ctx.AttivitaProgramma.AddRange(nuove);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.programma.copia", EsitoOperazione.Successo, "AttivitaProgramma", null,
            new { Da = anno - 1, A = anno, Copiate = nuove.Count }, ct);
        return nuove.Count;
    }

    // ── Scheda del cliente: sedi (con i lavoratori), contatti ──
    public sealed record ContattoRiga(int? Id, string Nome, string? Ruolo, int? IdInsediamento, string? Sede, string? Telefono, string? Email,
        string? Note, bool Attivo, bool DaArcLab, string? ModificatoDa);
    // 23/12/2026: numero dei lavoratori per sede.
    public sealed record SedeScheda(int IdInsediamento, string? Nome, string? Indirizzo, string? Citta, bool NonInUso, bool ConCommessa, int? NumeroLavoratori);
    public sealed record SchedaCliente(int IdCliente, string RagioneSociale, IReadOnlyList<SedeScheda> Sedi,
        IReadOnlyList<ContattoRiga> Contatti, IReadOnlyList<string> Ruoli);

    public async Task<SchedaCliente?> SchedaAsync(int idCliente, CancellationToken ct)
    {
        var sedi = await _ctx.InsediamentiArcLab.AsNoTracking().Where(s => s.IdClienteArcLab == idCliente).OrderBy(s => s.IdInsediamento).ToListAsync(ct);
        if (sedi.Count == 0) return null;
        var idSedi = sedi.Select(s => s.IdInsediamento).ToList();
        var conCommessa = (await _ctx.CommesseServizioArcLab.AsNoTracking().Where(c => idSedi.Contains(c.IdInsediamento) && !c.Chiusa)
            .Select(c => c.IdInsediamento).Distinct().ToListAsync(ct)).ToHashSet();
        var nomeSede = sedi.ToDictionary(s => s.IdInsediamento, s => s.NomeInsediamento ?? s.Citta);
        var lab = (await _ctx.ContattiClienti.AsNoTracking().Where(c => c.IdClienteArcLab == idCliente).ToListAsync(ct))
            .OrderByDescending(c => c.Attivo).ThenBy(c => c.Ruolo).ThenBy(c => c.Nome)
            .Select(c => new ContattoRiga(c.IdContattoCliente, c.Nome, c.Ruolo, c.IdInsediamento,
                c.IdInsediamento is int i && nomeSede.TryGetValue(i, out var n) ? n : null, c.Telefono, c.Email, c.Note, c.Attivo, false, c.NomeUtenteModifica));
        // 23/12/2026: contatti ArcLab solo con un telefono, un cellulare o un'email; nome finto («X X») → «(senza nome)».
        var arc = (await _ctx.ContattiArcLab.AsNoTracking().Where(c => idSedi.Contains(c.IdInsediamento)).ToListAsync(ct))
            .Where(c => LavoroPerSede.ContattoUtile(c.Telefono, c.Cellulare, c.Email))
            .Select(c => new ContattoRiga(null, LavoroPerSede.NomeContatto(c.Nome, c.Cognome), c.Mansione,
                c.IdInsediamento, nomeSede.GetValueOrDefault(c.IdInsediamento),
                string.Join(" · ", new[] { c.Telefono, c.Cellulare }.Where(x => !string.IsNullOrWhiteSpace(x))), c.Email, null, true, true, null));
        var lavoratori = (await _ctx.DatiSedi.AsNoTracking().Where(d => d.IdClienteArcLab == idCliente).ToListAsync(ct))
            .GroupBy(d => d.IdInsediamento).ToDictionary(g => g.Key, g => g.First().NumeroLavoratori);
        return new SchedaCliente(idCliente, sedi[0].RagioneSociale,
            sedi.Select(s => new SedeScheda(s.IdInsediamento, s.NomeInsediamento, s.Indirizzo, s.Citta, s.NonInUso, conCommessa.Contains(s.IdInsediamento),
                lavoratori.GetValueOrDefault(s.IdInsediamento))).ToList(),
            lab.Concat(arc).ToList(), P.Ruoli);
    }

    public async Task<string?> SalvaLavoratoriAsync(int idCliente, int idInsediamento, int? numero, CancellationToken ct)
    {
        if (numero is < 0 or > 100000) return "Numero di lavoratori non valido.";
        if (idInsediamento == LavoroPerSede.SedeNonIndicata || !await SedeValidaAsync(idCliente, idInsediamento, ct)) return "Scegli una sede di questo cliente.";
        var d = await _ctx.DatiSedi.FirstOrDefaultAsync(x => x.IdClienteArcLab == idCliente && x.IdInsediamento == idInsediamento, ct);
        var prima = d?.NumeroLavoratori;
        if (d is null) _ctx.DatiSedi.Add(d = new DatiSede { IdClienteArcLab = idCliente, IdInsediamento = idInsediamento });
        d.NumeroLavoratori = numero; d.DataUltimaModifica = DateTime.UtcNow; d.NomeUtenteModifica = NomeUtente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.programma.lavoratori", EsitoOperazione.Successo, "DatiSede",
            d.IdDatiSede.ToString(), new { IdCliente = idCliente, IdInsediamento = idInsediamento, Prima = prima, Dopo = numero }, ct);
        return null;
    }

    public sealed record DatiContatto(int IdCliente, string? Nome, string? Ruolo, int? IdInsediamento, string? Telefono, string? Email, string? Note);

    public async Task<string?> SalvaContattoAsync(int? id, DatiContatto d, CancellationToken ct)
    {
        var nome = Pulito(d.Nome, 150);
        if (nome is null) return "Scrivi il nome del contatto.";
        if (d.Ruolo is not { } ruolo || !P.Ruoli.Contains(ruolo)) return "Scegli il ruolo.";
        var email = Pulito(d.Email, 150);
        if (email is not null && !email.Contains('@')) return "Email non valida.";
        if (d.IdInsediamento is int sede && !await _ctx.InsediamentiArcLab.AnyAsync(s => s.IdInsediamento == sede && s.IdClienteArcLab == d.IdCliente, ct))
            return "La sede non è di questo cliente.";
        ContattoCliente c;
        object? prima = null;
        if (id is int i)
        {
            c = await _ctx.ContattiClienti.FirstOrDefaultAsync(x => x.IdContattoCliente == i && x.IdClienteArcLab == d.IdCliente, ct) ?? throw new KeyNotFoundException();
            prima = new { c.Nome, c.Ruolo, c.IdInsediamento, c.Telefono, c.Email, c.Note };
        }
        else _ctx.ContattiClienti.Add(c = new ContattoCliente { IdClienteArcLab = d.IdCliente });
        c.Nome = nome; c.Ruolo = ruolo; c.IdInsediamento = d.IdInsediamento; c.Telefono = Pulito(d.Telefono, 50); c.Email = email;
        c.Note = Pulito(d.Note, 300); c.DataUltimaModifica = DateTime.UtcNow; c.NomeUtenteModifica = NomeUtente;
        await _ctx.SaveChangesAsync(ct);
        // Nell'audit solo nome e ruolo: telefono ed email restano nella tabella.
        await _audit.RegistraAsync(AreaFunzionale.Clienti, id is null ? "clienti.programma.contatto.nuovo" : "clienti.programma.contatto.modifica",
            EsitoOperazione.Successo, "ContattoCliente", c.IdContattoCliente.ToString(), new { d.IdCliente, c.Nome, c.Ruolo, Modificato = prima is not null }, ct);
        return null;
    }

    public async Task<bool> AttivaContattoAsync(int id, bool attivo, CancellationToken ct)
    {
        var c = await _ctx.ContattiClienti.FirstOrDefaultAsync(x => x.IdContattoCliente == id, ct);
        if (c is null) return false;
        c.Attivo = attivo; c.DataUltimaModifica = DateTime.UtcNow; c.NomeUtenteModifica = NomeUtente;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, attivo ? "clienti.programma.contatto.riattivato" : "clienti.programma.contatto.disattivato",
            EsitoOperazione.Successo, "ContattoCliente", id.ToString(), new { c.IdClienteArcLab, c.Nome }, ct);
        return true;
    }

    // ── Excel dei cicli da verificare in ArcLab ──

    /// <summary>
    /// Cicli aperti con la data prevista di più di 12 mesi fa (clienti attivi, commesse non chiuse né scadute), con «Fattura AZW
    /// dopo l'inizio del ciclo»: sì se in AZW c'è una fattura a quel cliente per quel servizio dopo l'inizio (senza importi).
    /// </summary>
    public async Task<(byte[] File, int Righe)> CicliDaVerificareExcelAsync(CancellationToken ct)
    {
        var cicli = (await _clienti.CicliAsync(ct)).Where(c => !c.DaIgnorare && c.Stato == StatoCiclo.DaVerificare).OrderBy(c => c.RagioneSociale).ThenBy(c => c.DataPrevista).ToList();
        var regole = new RegoleMacrocategoria(await _ctx.AbbinamentiMacrocategoria.AsNoTracking().Where(a => a.Attivo).ToListAsync(ct));
        var dal = cicli.Count == 0 ? DateTime.Today : cicli.Min(c => c.DataInizio);
        var codici = cicli.Where(c => c.CodiceCliente is not null).Select(c => c.CodiceCliente!.Trim()).Distinct().ToList();
        var fatture = (await _ctx.VociDocumentiVenditaAzw.AsNoTracking()
                .Where(v => v.TipoDocumento == "FE" && v.DataDocumento >= dal && v.Importo != 0 && codici.Contains(v.CodiceCliente))
                .Select(v => new { v.CodiceCliente, v.DataDocumento, v.Centro, v.Voce, v.Descrizione }).ToListAsync(ct))
            .Select(v => (Codice: v.CodiceCliente.Trim(), v.DataDocumento, Macro: regole.DaRigaFattura(v.Centro, v.Voce, v.Descrizione)))
            .Where(v => v.Macro is not null).ToLookup(v => (v.Codice.ToUpperInvariant(), v.Macro!));
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Cicli da verificare");
        var testa = new[] { "Cliente", "Codice AZW", "Sede", "Servizio", "Commessa ArcLab", "Incarico", "Responsabile", "Inizio ciclo", "Data prevista",
            "Fattura AZW dopo l'inizio del ciclo", "Tamponi compresi" };   // 23/12/2026: Tamponi compresi = DurataPres
        for (var i = 0; i < testa.Length; i++) ws.Cell(1, i + 1).Value = testa[i];
        ws.Row(1).Style.Font.Bold = true;
        var riga = 2;
        foreach (var c in cicli)
        {
            var fatt = c.CodiceCliente is { } cod && fatture[(cod.Trim().ToUpperInvariant(), c.Macrocategoria)].Any(v => v.DataDocumento.Date >= c.DataInizio.Date);
            ws.Cell(riga, 1).Value = c.RagioneSociale;
            ws.Cell(riga, 2).Value = c.CodiceCliente ?? "";
            ws.Cell(riga, 3).Value = c.Sede ?? "";
            ws.Cell(riga, 4).Value = c.Macrocategoria;
            ws.Cell(riga, 5).Value = c.IdCommessa;
            ws.Cell(riga, 6).Value = c.Descrizione ?? "";
            ws.Cell(riga, 7).Value = c.Responsabile ?? "";
            ws.Cell(riga, 8).Value = c.DataInizio;
            ws.Cell(riga, 9).Value = c.DataPrevista;
            ws.Cell(riga, 10).Value = c.CodiceCliente is null ? "codice AZW mancante" : fatt ? "sì" : "no";
            if (c.TamponiCompresi > 0) ws.Cell(riga, 11).Value = c.TamponiCompresi.Value;
            riga++;
        }
        ws.Range(2, 8, Math.Max(2, riga - 1), 9).Style.DateFormat.Format = "dd/MM/yyyy";
        ws.Range(1, 1, Math.Max(1, riga - 1), testa.Length).SetAutoFilter();
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents(1, Math.Min(riga, 300));
        foreach (var col in new[] { 1, 6 }) if (ws.Column(col).Width > 60) ws.Column(col).Width = 60;
        var nota = wb.AddWorksheet("Note");
        nota.Cell(1, 1).Value = $"Cicli ArcLab (tabella Prestazioni) ancora aperti con la data prevista di più di {P.MesiDaVerificare} mesi fa. Data: {DateTime.Today:dd/MM/yyyy}.";
        nota.Cell(2, 1).Value = "Data prevista = inizio del ciclo + durata della commessa (365 giorni se manca). Esclusi: clienti non attivi, sedi non in uso, commesse chiuse o scadute.";
        nota.Cell(3, 1).Value = "Fattura AZW: «sì» se dopo l'inizio del ciclo c'è una fattura a quel cliente con una riga dello stesso servizio (regole della scheda «Abbinamenti ai servizi»). Nessun importo.";
        nota.Cell(4, 1).Value = "Fonte: copie notturne di ArcLab e AZW in LaboratorioAI (sola lettura). In ArcLab si chiude o si sistema il ciclo a mano.";
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return (ms.ToArray(), cicli.Count);
    }
}
