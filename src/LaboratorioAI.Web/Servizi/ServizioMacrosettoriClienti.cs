using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Enumerazioni;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Core.TitoliCliente;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.IA;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// Macrosettore dei clienti (16/12/2026, docs/definizioni/definizione-clienti-per-servizio.md §4): proposta con le regole,
/// poi con l'AI a lotti per i clienti rimasti (costo stimato mostrato prima dell'invio), sempre con la conferma di una persona.
/// All'AI vanno solo dati aziendali: ragione sociale, nomi e città delle sedi, servizi, incarichi, pacchetto del preventivo.
/// MAI contatti, email o importi. Nessuna cancellazione: si disattiva.
/// </summary>
public sealed class ServizioMacrosettoriClienti
{
    /// <summary>I clienti da considerare sono quelli con almeno un servizio nel periodo più lungo (48 mesi).</summary>
    private static readonly int MesiClienti = MotoreClientiPerServizio.Periodi.Max();
    public static readonly TimeSpan InvioAbbandonato = TimeSpan.FromDays(3);
    private const int TokenUscitaPerCliente = 90;

    private readonly ContestoLaboratorioAI _ctx;
    private readonly ServizioClientiPerServizio _clienti;
    private readonly IClientLottiAnthropic _lotti;
    private readonly OpzioniAnthropic _ai;
    private readonly IServizioAudit _audit;
    private readonly IContestoUtente _utente;

    public ServizioMacrosettoriClienti(ContestoLaboratorioAI ctx, ServizioClientiPerServizio clienti, IClientLottiAnthropic lotti,
        IOptions<OpzioniAnthropic> ai, IServizioAudit audit, IContestoUtente utente)
    {
        _ctx = ctx; _clienti = clienti; _lotti = lotti; _ai = ai.Value; _audit = audit; _utente = utente;
    }

    private string? NomeUtente => Taglia(_utente.NomeCompleto ?? _utente.Email, 100);
    private static string? Taglia(string? s, int n) => s is null ? null : s.Length > n ? s[..n] : s;

    private async Task<(List<VoceMacrosettore> Macro, List<VoceSettore> Settori)> ElenchiAsync(CancellationToken ct)
    {
        var macro = await _ctx.Macrosettori.AsNoTracking().Where(m => m.Attivo).OrderBy(m => m.Ordine).ThenBy(m => m.Nome)
            .Select(m => new VoceMacrosettore(m.IdMacrosettore, m.Nome, m.Parole)).ToListAsync(ct);
        var ids = macro.Select(m => m.IdMacrosettore).ToList();
        var settori = await _ctx.Settori.AsNoTracking().Where(s => s.Attivo && ids.Contains(s.IdMacrosettore)).OrderBy(s => s.Ordine).ThenBy(s => s.Nome)
            .Select(s => new VoceSettore(s.IdSettore, s.IdMacrosettore, s.Nome, s.Parole, s.IdPacchettoConsulenza)).ToListAsync(ct);
        return (macro, settori);
    }

    /// <summary>Pacchetto dell'ultimo preventivo di consulenza di ogni cliente ArcLab (se c'è).</summary>
    private async Task<Dictionary<int, (int Id, string Nome)>> PacchettiClientiAsync(CancellationToken ct)
    {
        var nomi = await _ctx.PacchettiConsulenza.AsNoTracking().ToDictionaryAsync(p => p.IdPacchettoConsulenza, p => p.Nome, ct);
        return (await _ctx.PreventiviConsulenza.AsNoTracking()
                .Where(p => p.Attivo && p.IdClienteArcLab != null && p.IdPacchettoOrigine != null)
                .Select(p => new { p.IdClienteArcLab, p.IdPacchettoOrigine, p.DataCreazione }).ToListAsync(ct))
            .GroupBy(p => p.IdClienteArcLab!.Value)
            .ToDictionary(g => g.Key, g =>
            {
                var id = g.OrderByDescending(x => x.DataCreazione).First().IdPacchettoOrigine!.Value;
                return (id, nomi.TryGetValue(id, out var n) ? n : "");
            });
    }

    // ── Elenco per la scheda «Macrosettori dei clienti» ──
    public sealed record RigaMacrosettoreCliente(int IdCliente, string RagioneSociale, string Sedi, string Servizi,
        int? IdRiga, int? IdMacrosettore, string? Macrosettore, int? IdSettore, string? Settore, bool Confermato, string? Origine,
        string? Sicurezza, string? Motivazione, string? ConfermatoDa, DateTime? DataConferma, IReadOnlyList<(int IdRiga, string Nome)> Aggiuntivi,
        string? ConsulenteSicurezza = null);
    // 21/12/2026 (Laura e Selene): ConsulenteSicurezza = consulente del servizio Sicurezza (stessa regola della colonna
    // Consulente dell'elenco); null se il cliente non ha Sicurezza. «Sicurezza» qui sopra è invece la sicurezza della proposta.

    public const string StatoDaConfermare = "daconfermare", StatoConfermati = "confermati", StatoSenza = "senza";

    /// <param name="cerca">21/12/2026: stessa ricerca dell'Elenco (parole parziali, sede, comune, P.IVA, C.F., codice).</param>
    /// <param name="idCliente">21/12/2026: cliente scelto dai suggerimenti.</param>
    public async Task<List<RigaMacrosettoreCliente>> ElencoAsync(string? stato, string? cerca, CancellationToken ct, int? idCliente = null)
    {
        var (esito, _, _) = await _clienti.EsitoAsync(MesiClienti, ct);
        var macro = await _ctx.Macrosettori.AsNoTracking().ToDictionaryAsync(m => m.IdMacrosettore, m => m.Nome, ct);
        var settori = await _ctx.Settori.AsNoTracking().ToDictionaryAsync(s => s.IdSettore, s => s.Nome, ct);
        var righe = (await _ctx.MacrosettoriClienti.AsNoTracking().Where(m => m.Attivo).ToListAsync(ct)).ToLookup(m => m.IdClienteArcLab);
        var filtroTesto = idCliente is null ? RicercaClientiServizio.Filtro(cerca) : null;
        var elenco = new List<RigaMacrosettoreCliente>();
        foreach (var c in esito.Clienti)
        {
            if (idCliente is int idc && c.Cliente.IdClienteArcLab != idc) continue;
            if (filtroTesto is not null && !filtroTesto(c.Cliente)) continue;
            var mc = righe[c.Cliente.IdClienteArcLab].ToList();
            var p = mc.FirstOrDefault(m => m.Principale);
            var st = p is null ? StatoSenza : p.Confermato ? StatoConfermati : StatoDaConfermare;
            if (!string.IsNullOrEmpty(stato) && st != stato) continue;
            elenco.Add(new RigaMacrosettoreCliente(c.Cliente.IdClienteArcLab, c.Cliente.RagioneSociale,
                string.Join("; ", c.Cliente.Sedi.Select(s => string.Join(", ", new[] { s.Nome, s.Citta }.Where(x => !string.IsNullOrWhiteSpace(x))))),
                string.Join(", ", c.Servizi.Select(s => s.Macrocategoria)),
                p?.IdMacrosettoreCliente, p?.IdMacrosettore, p is null ? null : macro.GetValueOrDefault(p.IdMacrosettore),
                p?.IdSettore, p?.IdSettore is int ids ? settori.GetValueOrDefault(ids) : null, p?.Confermato ?? false, p?.Origine,
                p?.Sicurezza, p?.Motivazione, p?.NomeUtenteConferma, p?.DataConferma,
                mc.Where(m => !m.Principale && m.Confermato).Select(m => (m.IdMacrosettoreCliente, macro.GetValueOrDefault(m.IdMacrosettore) ?? "")).ToList(),
                c.Servizi.FirstOrDefault(s => s.Macrocategoria == Macrocategorie.Sicurezza) is { } sic ? VistaPerCliente.Consulenti(sic) : null));
        }
        return elenco;
    }

    // ── Proposta con le regole (gratis) ──
    public async Task<(int Proposti, int Rimasti)> ProponiConRegoleAsync(CancellationToken ct)
    {
        var (esito, _, _) = await _clienti.EsitoAsync(MesiClienti, ct);
        var (macro, settori) = await ElenchiAsync(ct);
        var pacchetti = await PacchettiClientiAsync(ct);
        var conPrincipale = (await _ctx.MacrosettoriClienti.Where(m => m.Attivo && m.Principale).Select(m => m.IdClienteArcLab).ToListAsync(ct)).ToHashSet();
        var giaAttivi = (await _ctx.MacrosettoriClienti.Where(m => m.Attivo).Select(m => new { m.IdClienteArcLab, m.IdMacrosettore }).ToListAsync(ct))
            .Select(x => (x.IdClienteArcLab, x.IdMacrosettore)).ToHashSet();
        int proposti = 0, rimasti = 0;
        foreach (var c in esito.Clienti.Where(c => !conPrincipale.Contains(c.Cliente.IdClienteArcLab)))
        {
            var p = ProposteMacrosettore.DaRegole(c.Cliente.RagioneSociale, c.Cliente.Sedi.Select(s => s.Nome),
                pacchetti.TryGetValue(c.Cliente.IdClienteArcLab, out var pk) ? pk.Id : null, macro, settori);
            if (p is null || giaAttivi.Contains((c.Cliente.IdClienteArcLab, p.IdMacrosettore))) { rimasti++; continue; }
            _ctx.MacrosettoriClienti.Add(new MacrosettoreCliente
            {
                IdClienteArcLab = c.Cliente.IdClienteArcLab, IdMacrosettore = p.IdMacrosettore, IdSettore = p.IdSettore, Principale = true,
                Origine = OriginiMacrosettore.Regole, Sicurezza = "media", Motivazione = Taglia(p.Motivazione, 500), DataProposta = DateTime.UtcNow
            });
            proposti++;
        }
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.perservizio.macrosettori.regole", EsitoOperazione.Successo, "MacrosettoreCliente", null,
            new { Proposti = proposti, Rimasti = rimasti }, ct);
        return (proposti, rimasti);
    }

    // ── Conferme e modifiche ──
    public async Task<int> ConfermaAsync(IReadOnlyCollection<int> idRighe, CancellationToken ct)
    {
        var ids = idRighe.ToList();
        var righe = await _ctx.MacrosettoriClienti.Where(m => ids.Contains(m.IdMacrosettoreCliente) && m.Attivo && !m.Confermato).ToListAsync(ct);
        foreach (var r in righe)
        {
            r.Confermato = true; r.IdUtenteConferma = _utente.IdUtente; r.NomeUtenteConferma = NomeUtente;
            r.DataConferma = DateTime.UtcNow; r.DataUltimaModifica = DateTime.UtcNow;
        }
        await _ctx.SaveChangesAsync(ct);
        foreach (var r in righe)
            await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.perservizio.macrosettore.confermato", EsitoOperazione.Successo, "MacrosettoreCliente",
                r.IdMacrosettoreCliente.ToString(), new { r.IdClienteArcLab, r.IdMacrosettore, r.IdSettore, r.Origine }, ct);
        return righe.Count;
    }

    /// <summary>
    /// «Modifica e conferma»: imposta il macrosettore principale (e il settore) del cliente, confermato. La riga principale di prima
    /// (proposta o confermata) si disattiva se il macrosettore cambia; se lo stesso macrosettore era tra gli aggiuntivi, diventa principale.
    /// </summary>
    public async Task<string?> ImpostaPrincipaleAsync(int idCliente, int idMacrosettore, int? idSettore, CancellationToken ct)
    {
        if (!await _ctx.Macrosettori.AnyAsync(m => m.IdMacrosettore == idMacrosettore && m.Attivo, ct)) return "Macrosettore non valido.";
        if (idSettore is int s && !await _ctx.Settori.AnyAsync(x => x.IdSettore == s && x.IdMacrosettore == idMacrosettore && x.Attivo, ct))
            return "Il settore non appartiene a questo macrosettore.";
        var strategia = _ctx.Database.CreateExecutionStrategy();
        await strategia.ExecuteAsync(async () =>
        {
            _ctx.ChangeTracker.Clear();
            await using var tx = await _ctx.Database.BeginTransactionAsync(ct);
            var attive = await _ctx.MacrosettoriClienti.Where(m => m.IdClienteArcLab == idCliente && m.Attivo).ToListAsync(ct);
            var adesso = DateTime.UtcNow;
            var stesso = attive.FirstOrDefault(m => m.IdMacrosettore == idMacrosettore);
            foreach (var vecchia in attive.Where(m => m.Principale && m != stesso))
            {
                vecchia.Attivo = false; vecchia.DataUltimaModifica = adesso;
            }
            await _ctx.SaveChangesAsync(ct);
            if (stesso is null) _ctx.MacrosettoriClienti.Add(stesso = new MacrosettoreCliente { IdClienteArcLab = idCliente, IdMacrosettore = idMacrosettore, Origine = OriginiMacrosettore.Manuale });
            else if (stesso.IdSettore != idSettore || !stesso.Principale) stesso.Origine = OriginiMacrosettore.Manuale;
            stesso.IdSettore = idSettore; stesso.Principale = true; stesso.Confermato = true;
            stesso.IdUtenteConferma = _utente.IdUtente; stesso.NomeUtenteConferma = NomeUtente; stesso.DataConferma = adesso; stesso.DataUltimaModifica = adesso;
            await _ctx.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.perservizio.macrosettore.impostato", EsitoOperazione.Successo, "MacrosettoreCliente",
            idCliente.ToString(), new { IdCliente = idCliente, IdMacrosettore = idMacrosettore, IdSettore = idSettore }, ct);
        return null;
    }

    /// <summary>Aggiunge un macrosettore aggiuntivo (confermato) al cliente.</summary>
    public async Task<string?> AggiungiAsync(int idCliente, int idMacrosettore, CancellationToken ct)
    {
        if (!await _ctx.Macrosettori.AnyAsync(m => m.IdMacrosettore == idMacrosettore && m.Attivo, ct)) return "Macrosettore non valido.";
        if (await _ctx.MacrosettoriClienti.AnyAsync(m => m.IdClienteArcLab == idCliente && m.IdMacrosettore == idMacrosettore && m.Attivo, ct))
            return "Il cliente ha già questo macrosettore.";
        var r = new MacrosettoreCliente
        {
            IdClienteArcLab = idCliente, IdMacrosettore = idMacrosettore, Principale = false, Confermato = true, Origine = OriginiMacrosettore.Manuale,
            IdUtenteConferma = _utente.IdUtente, NomeUtenteConferma = NomeUtente, DataConferma = DateTime.UtcNow
        };
        _ctx.MacrosettoriClienti.Add(r);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.perservizio.macrosettore.aggiunto", EsitoOperazione.Successo, "MacrosettoreCliente",
            r.IdMacrosettoreCliente.ToString(), new { IdCliente = idCliente, IdMacrosettore = idMacrosettore }, ct);
        return null;
    }

    /// <summary>Toglie (disattiva) una riga: un aggiuntivo, o una proposta scartata.</summary>
    public async Task<bool> TogliAsync(int idRiga, CancellationToken ct)
    {
        var r = await _ctx.MacrosettoriClienti.FirstOrDefaultAsync(m => m.IdMacrosettoreCliente == idRiga && m.Attivo, ct);
        if (r is null) return false;
        r.Attivo = false; r.DataUltimaModifica = DateTime.UtcNow;
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.perservizio.macrosettore.tolto", EsitoOperazione.Successo, "MacrosettoreCliente",
            idRiga.ToString(), new { r.IdClienteArcLab, r.IdMacrosettore, r.Principale, r.Confermato, r.Origine }, ct);
        return true;
    }

    // ── AI a lotti ──
    public sealed record StimaInvio(int Clienti, int Richieste, long TokenIngresso, long TokenUscita, decimal CostoUsd, string Modello, IReadOnlyList<string> Note);
    private sealed record Pacchetto(StimaInvio Stima, List<RichiestaLotto> Richieste, int NumeroClienti);

    /// <summary>Clienti con almeno un servizio e senza macrosettore principale (né proposto né confermato).</summary>
    private async Task<Pacchetto> PreparaAsync(int massimo, CancellationToken ct)
    {
        var (esito, _, _) = await _clienti.EsitoAsync(MesiClienti, ct);
        var (macro, settori) = await ElenchiAsync(ct);
        var pacchetti = await PacchettiClientiAsync(ct);
        var conPrincipale = (await _ctx.MacrosettoriClienti.Where(m => m.Attivo && m.Principale).Select(m => m.IdClienteArcLab).ToListAsync(ct)).ToHashSet();
        var daFare = esito.Clienti.Where(c => !conPrincipale.Contains(c.Cliente.IdClienteArcLab)).ToList();
        if (massimo > 0) daFare = daFare.Take(massimo).ToList();

        // Incarichi ArcLab (descrizioni) per sede: dati aziendali, niente nomi di persone.
        var sedi = daFare.SelectMany(c => c.Cliente.Sedi.Select(s => s.IdInsediamento)).ToHashSet();
        var incarichi = (await _ctx.CommesseServizioArcLab.AsNoTracking().Where(c => c.DescrizioneIncarico != null)
                .Select(c => new { c.IdInsediamento, c.DescrizioneIncarico }).ToListAsync(ct))
            .Where(c => sedi.Contains(c.IdInsediamento)).ToLookup(c => c.IdInsediamento, c => c.DescrizioneIncarico!);

        var perAi = daFare.Select(c => new ClientePerAi(c.Cliente.IdClienteArcLab, c.Cliente.RagioneSociale,
                c.Cliente.Sedi.Select(s => string.Join(", ", new[] { s.Nome, s.Citta }.Where(x => !string.IsNullOrWhiteSpace(x)))).Where(x => x.Length > 0).Distinct().Take(5).ToList(),
                c.Servizi.Select(s => s.Macrocategoria).ToList(),
                c.Cliente.Sedi.SelectMany(s => incarichi[s.IdInsediamento]).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToList(),
                pacchetti.TryGetValue(c.Cliente.IdClienteArcLab, out var pk) && pk.Nome.Length > 0 ? pk.Nome : null))
            .ToList();

        var sistema = ProposteMacrosettore.Sistema(macro, settori);
        var richieste = perAi.Chunk(ProposteMacrosettore.ClientiPerRichiesta).Select((blocco, i) =>
            new RichiestaLotto($"mac-{i}", sistema, ProposteMacrosettore.Messaggio(blocco), ProposteMacrosettore.TokenMassimiRichiesta)).ToList();
        long ingresso = richieste.Sum(r => (long)IstruzioniAiTitoli.StimaToken(r.Sistema + r.Messaggio));
        long uscita = (long)perAi.Count * TokenUscitaPerCliente;
        var costo = IstruzioniAiTitoli.Costo(ingresso, uscita, _ai.CostoInputTitoliPerMilione, _ai.CostoOutputTitoliPerMilione, _ai.FattoreLotti);
        var note = new List<string>
        {
            $"Clienti con almeno un servizio negli ultimi {MesiClienti} mesi e senza macrosettore (né proposto né confermato): conviene prima «Proponi con le regole», che è gratis.",
            "All'AI vanno solo ragione sociale, nomi e città delle sedi, servizi, incarichi e pacchetto del preventivo: mai contatti, email o importi.",
            $"Stima prudente: istruzioni contate per intero a ogni richiesta, {_ai.ModelloTitoli} a lotti " +
            $"({IstruzioniAiTitoli.Dollari(_ai.CostoInputTitoliPerMilione * _ai.FattoreLotti)} / {IstruzioniAiTitoli.Dollari(_ai.CostoOutputTitoliPerMilione * _ai.FattoreLotti)} per milione di token)."
        };
        if (!_lotti.Configurato) note.Add("Attenzione: la chiave Anthropic non è configurata su questo sito, l'invio non partirebbe.");
        return new Pacchetto(new StimaInvio(perAi.Count, richieste.Count, ingresso, uscita, costo, _ai.ModelloTitoli, note), richieste, perAi.Count);
    }

    public async Task<StimaInvio> StimaAsync(int massimo, CancellationToken ct) => (await PreparaAsync(massimo, ct)).Stima;

    public async Task<InvioMacrosettoriAi> AvviaAsync(int massimo, CancellationToken ct)
    {
        if (await _ctx.InviiMacrosettoriAi.AnyAsync(g => g.Stato == StatoInvioMacrosettori.InCorso, ct))
            throw new InvalidOperationException("C'è già un invio all'AI in corso: aspetta che finisca.");
        var p = await PreparaAsync(massimo, ct);
        if (p.Richieste.Count == 0) throw new InvalidOperationException("Nessun cliente da mandare all'AI: hanno tutti un macrosettore proposto o confermato.");
        if (!_lotti.Configurato) throw new InvalidOperationException("La chiave Anthropic non è configurata su questo sito.");
        var g = new InvioMacrosettoriAi
        {
            Modello = _ai.ModelloTitoli, NumeroClienti = p.NumeroClienti, NumeroRichieste = p.Richieste.Count,
            CostoStimatoUsd = Math.Round(p.Stima.CostoUsd, 4), IdUtente = _utente.IdUtente, NomeUtente = NomeUtente,
            Esito = $"Inviati {p.NumeroClienti} clienti in {p.Richieste.Count} richieste."
        };
        g.IdLottoAnthropic = await _lotti.CreaAsync(_ai.ModelloTitoli, p.Richieste, ct);
        _ctx.InviiMacrosettoriAi.Add(g);
        await _ctx.SaveChangesAsync(ct);
        await _audit.RegistraAsync(AreaFunzionale.Clienti, "clienti.perservizio.macrosettori.invioai", EsitoOperazione.Successo, "InvioMacrosettoriAi",
            g.IdInvio.ToString(), new { g.NumeroClienti, g.NumeroRichieste, g.CostoStimatoUsd, g.IdLottoAnthropic }, ct);
        return g;
    }

    public Task<List<InvioMacrosettoriAi>> InviiAsync(CancellationToken ct) =>
        _ctx.InviiMacrosettoriAi.AsNoTracking().OrderByDescending(i => i.DataInvio).Take(50).ToListAsync(ct);

    /// <summary>Controlla un invio in corso e, se Anthropic ha finito, salva le proposte (mai confermate).</summary>
    public async Task ControllaAsync(InvioMacrosettoriAi g, CancellationToken ct)
    {
        if (g.Stato != StatoInvioMacrosettori.InCorso || g.IdLottoAnthropic is null) return;
        g.DataUltimoControllo = DateTime.UtcNow;
        var stato = await _lotti.StatoAsync(g.IdLottoAnthropic, ct);
        if (!stato.Terminato)
        {
            if (DateTime.UtcNow - g.DataInvio > InvioAbbandonato)
            {
                g.Stato = StatoInvioMacrosettori.Errore;
                g.Esito = $"Anthropic non ha finito entro {InvioAbbandonato.TotalDays:0} giorni: rilanciare l'invio.";
            }
            else g.Esito = $"In lavorazione da Anthropic: {stato.Riusciti + stato.Errori} di {g.NumeroRichieste} richieste pronte.";
            await _ctx.SaveChangesAsync(ct);
            return;
        }
        var risultati = await _lotti.RisultatiAsync(g.IdLottoAnthropic, ct);
        var (macro, settori) = await ElenchiAsync(ct);
        var (esito, _, _) = await _clienti.EsitoAsync(MesiClienti, ct);
        var clientiValidi = esito.Clienti.Select(c => c.Cliente.IdClienteArcLab).ToHashSet();
        var conPrincipale = (await _ctx.MacrosettoriClienti.Where(m => m.Attivo && m.Principale).Select(m => m.IdClienteArcLab).ToListAsync(ct)).ToHashSet();
        var giaAttivi = (await _ctx.MacrosettoriClienti.Where(m => m.Attivo).Select(m => new { m.IdClienteArcLab, m.IdMacrosettore }).ToListAsync(ct))
            .Select(x => (x.IdClienteArcLab, x.IdMacrosettore)).ToHashSet();
        int riusciti = 0, scartati = 0;
        foreach (var r in risultati.Where(r => r.Riuscito))
        {
            var risposte = IstruzioniAiTitoli.LeggiElenco<RispostaMacrosettoreAi>(r.Testo);
            foreach (var x in risposte)
            {
                var p = ProposteMacrosettore.Valida(x, macro, settori, clientiValidi);
                if (p is null || conPrincipale.Contains(p.IdCliente) || giaAttivi.Contains((p.IdCliente, p.IdMacrosettore))) { scartati++; continue; }
                _ctx.MacrosettoriClienti.Add(new MacrosettoreCliente
                {
                    IdClienteArcLab = p.IdCliente, IdMacrosettore = p.IdMacrosettore, IdSettore = p.IdSettore, Principale = true,
                    Origine = OriginiMacrosettore.Ai, Sicurezza = p.Sicurezza, Motivazione = p.Motivazione, IdInvio = g.IdInvio, DataProposta = DateTime.UtcNow
                });
                conPrincipale.Add(p.IdCliente);
                riusciti++;
            }
        }
        g.TokenIngresso = risultati.Sum(r => r.TokenIngresso);
        g.TokenUscita = risultati.Sum(r => r.TokenUscita);
        g.CostoUsd = IstruzioniAiTitoli.Costo(g.TokenIngresso.Value, g.TokenUscita.Value, _ai.CostoInputTitoliPerMilione, _ai.CostoOutputTitoliPerMilione, _ai.FattoreLotti);
        g.NumeroRiusciti = riusciti;
        g.NumeroScartati = scartati;
        g.Stato = StatoInvioMacrosettori.Completato;
        g.DataFine = DateTime.UtcNow;
        var errori = risultati.Count(r => !r.Riuscito);
        var tagliate = risultati.Count(r => r.Troncato);
        g.Esito = Taglia($"{riusciti} proposte da confermare, {scartati} risposte scartate (fuori elenco o cliente già sistemato)." +
                         (errori > 0 ? $" {errori} richieste non riuscite da Anthropic." : "") +
                         (tagliate > 0 ? $" {tagliate} risposte tagliate: salvate solo le voci complete." : "") +
                         $" Token {g.TokenIngresso:N0} + {g.TokenUscita:N0}, costo circa {IstruzioniAiTitoli.Dollari(g.CostoUsd.Value)} (stimato {IstruzioniAiTitoli.Dollari(g.CostoStimatoUsd ?? 0)}).", 2000);
        await _ctx.SaveChangesAsync(ct);
    }
}

/// <summary>Controlla ogni minuto gli invii all'AI dei macrosettori (16/12/2026), come <see cref="ServizioLottiTitoli"/>.</summary>
public sealed class ServizioLottiMacrosettori : BackgroundService
{
    private static readonly TimeSpan Intervallo = TimeSpan.FromMinutes(1);
    private readonly IServiceProvider _servizi;
    private readonly ILogger<ServizioLottiMacrosettori> _log;

    public ServizioLottiMacrosettori(IServiceProvider servizi, ILogger<ServizioLottiMacrosettori> log)
    {
        _servizi = servizi; _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await Task.Delay(TimeSpan.FromSeconds(40), ct);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var ambito = _servizi.CreateScope();
                var ctx = ambito.ServiceProvider.GetRequiredService<ContestoLaboratorioAI>();
                var inCorso = await ctx.InviiMacrosettoriAi.Where(g => g.Stato == StatoInvioMacrosettori.InCorso).ToListAsync(ct);
                if (inCorso.Count > 0)
                {
                    var servizio = ambito.ServiceProvider.GetRequiredService<ServizioMacrosettoriClienti>();
                    foreach (var g in inCorso)
                        try { await servizio.ControllaAsync(g, ct); }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            _log.LogWarning(ex, "Invio macrosettori {Id}: controllo non riuscito, riprovo al prossimo giro.", g.IdInvio);
                        }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "Clienti per servizio: controllo degli invii all'AI non riuscito.");
            }
            await Task.Delay(Intervallo, ct);
        }
    }
}
