using LaboratorioAI.Core.Direzione;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Dati.Provvigioni;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Dati.Direzione;

/// <summary>
/// 21/12/2026 (Mirko): «Costo e fatturato per operatore» (menu Direzione). Raccoglie i dati già importati da AZW (contabilità
/// analitica, fatturato per cliente), le corrispondenze dir.OperatoriCosti, le provvigioni maturate (solo confronto) e il costo
/// di competenza (Compensi soci, Spettanze) e li passa a <see cref="MotoreCostoFatturatoOperatori"/>. Solo lettura, tranne le
/// modifiche della tabella delle corrispondenze. AZW non si tocca.
/// Definizione: docs/definizioni/definizione-costo-fatturato-operatori.md.
/// </summary>
public class ServizioCostoFatturatoOperatori
{
    private const int TipoCommessaAnalisi = 3;   // come in ServizioProvvigioniLab
    public const string OrigineCodiceVenditore = "clienti con il suo codice venditore";
    public const string OrigineArcLab = "clienti delle sue commesse ArcLab";

    private readonly ContestoLaboratorioAI _ctx;
    private readonly ServizioProvvigioniLab _provvigioni;
    private readonly ServizioCompensiSoci _soci;
    private readonly ServizioSpettanzeConsulenti _spettanze;

    public ServizioCostoFatturatoOperatori(ContestoLaboratorioAI ctx, ServizioProvvigioniLab provvigioni, ServizioCompensiSoci soci,
        ServizioSpettanzeConsulenti spettanze)
    {
        _ctx = ctx; _provvigioni = provvigioni; _soci = soci; _spettanze = spettanze;
    }

    /// <summary>Anni con dati nella contabilità analitica (dal più recente).</summary>
    public async Task<List<int>> AnniAsync(CancellationToken ct = default) =>
        await _ctx.MovimentiAnalitici.AsNoTracking().Select(m => m.Anno).Distinct().OrderByDescending(a => a).ToListAsync(ct);

    public async Task<List<OperatoreCosti>> OperatoriAsync(bool ancheDisattivati, CancellationToken ct = default) =>
        await _ctx.OperatoriCosti.AsNoTracking().Where(o => ancheDisattivati || o.Attivo).OrderBy(o => o.Nome).ToListAsync(ct);

    public async Task<RisultatoCostoFatturatoOperatori> CalcolaAsync(int anno, int? meseFine, string? centro, bool competenza, CancellationToken ct = default)
    {
        var (dal, al, annoIntero) = MotoreCostoFatturatoOperatori.Periodo(anno, meseFine);
        var mese = al.Month;
        centro = string.IsNullOrWhiteSpace(centro) ? null : centro.Trim();

        var tabella = await OperatoriAsync(false, ct);
        var operatori = tabella.Select(o => new OperatoreConfigurato(o.IdOperatoreCosti, o.Nome, o.Tipo,
            string.IsNullOrWhiteSpace(o.VoceCostoAzw) ? null : o.VoceCostoAzw.Trim().ToUpperInvariant(),
            MotoreCostoFatturatoOperatori.Commesse(o.CommesseAzw), o.Note)).ToList();

        var voci = await _ctx.ClassificazioniVoci.AsNoTracking()
            .Select(v => new VoceAzwOperatore(v.CodiceVoce, v.Descrizione, v.Ricavo, v.Macrocategoria)).ToListAsync(ct);
        var commesseAzw = (await _ctx.CommesseAzw.AsNoTracking().Select(c => c.Codice).ToListAsync(ct))
            .Select(c => c.Trim().ToUpperInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var avvisi = MotoreCostoFatturatoOperatori.Controlla(operatori, voci.Select(v => v.Codice).ToHashSet(StringComparer.OrdinalIgnoreCase), commesseAzw);
        if (operatori.Count == 0) avvisi.Add("La tabella delle corrispondenze è vuota: aggiungi le persone in «Corrispondenze».");

        // Righe della contabilità analitica del periodo (date «giorno»: fino a fine mese compreso).
        var alEscluso = al.AddDays(1);
        var q = _ctx.RegistrazioniAnalitiche.AsNoTracking().Where(r => r.DataRegistrazione >= dal && r.DataRegistrazione < alEscluso);
        if (centro is not null) q = q.Where(r => r.Centro == centro);
        var righe = await q.Select(r => new RigaContabileOperatore(r.DataRegistrazione, r.Centro, r.Voce, r.Commessa, r.Conto, r.Descrizione, r.Importo))
            .ToListAsync(ct);

        // Prima registrazione di ogni voce delle persone (per l'avviso «il costo parte da …»).
        var vociOperatori = operatori.Where(o => o.Voce is not null).Select(o => o.Voce!).Distinct().ToList();
        var prime = await _ctx.MovimentiAnalitici.AsNoTracking().Where(m => vociOperatori.Contains(m.Voce) && m.Importo != 0)
            .GroupBy(m => m.Voce).Select(g => new { Voce = g.Key, Primo = g.Min(m => m.Anno * 100 + m.Mese) }).ToListAsync(ct);
        var primaRegistrazione = prime.ToDictionary(p => p.Voce, p => new DateTime(p.Primo / 100, p.Primo % 100, 1), StringComparer.OrdinalIgnoreCase);

        var ricaviCommerciali = new List<RicavoCommercialeOperatore>();
        var altri = new List<AltriDatiOperatore>();
        var commerciali = await _ctx.Commerciali.AsNoTracking().ToListAsync(ct);
        var vociPerTrova = voci.Select(v => (v.Codice, v.Descrizione, v.Ricavo)).ToList();

        foreach (var o in operatori.Where(o => o.Tipo == TipiOperatoreCosti.Commerciale))
        {
            // Il commerciale del modulo Provvigioni è quello la cui voce personale AZW è la voce dell'operatore (come in Rendimento commerciali).
            var c = commerciali.FirstOrDefault(x => o.Voce is not null && MotoreRendimentoCommerciali.TrovaVoceCosto(x.Nome, vociPerTrova)?.Codice == o.Voce);
            if (c is null)
            {
                altri.Add(new AltriDatiOperatore(o.Id, null, null, "Nessun commerciale del modulo Provvigioni con questa voce di costo: fatturato attribuito zero."));
                continue;
            }
            ricaviCommerciali.AddRange(await RicaviCommercialeAsync(o.Id, c.IdCommerciale, c.IdMansioneArcLab, anno, mese, centro, ct));

            decimal? maturate = null; string? avviso = null;
            try
            {
                var calcolo = await _provvigioni.CalcolaAsync(c.IdCommerciale, ct: ct);
                maturate = calcolo.Movimenti.Where(m => m.Data >= dal && m.Data < alEscluso).Sum(m => m.Importo)
                    + (annoIntero ? calcolo.Premi.Where(p => p.Anno == anno).Sum(p => p.Premio) : 0m);
            }
            catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException) { avviso = "Provvigioni maturate non calcolate: " + ex.Message; }
            altri.Add(new AltriDatiOperatore(o.Id, maturate, null, avviso));
        }

        // Costo di competenza: solo per l'anno intero e solo se richiesto.
        if (competenza && annoIntero)
        {
            var soci = await _ctx.Soci.AsNoTracking().ToListAsync(ct);
            Core.Direzione.RisultatoCompensi? compensi = null;
            try { compensi = await _soci.CalcolaAsync(anno, ct); } catch (InvalidOperationException) { }
            foreach (var o in operatori.Where(o => o.Tipo == TipiOperatoreCosti.Socio && o.Voce is not null))
            {
                var s = soci.FirstOrDefault(x => string.Equals(x.VoceCompensiAzw, o.Voce, StringComparison.OrdinalIgnoreCase));
                var conto = s is null ? null : compensi?.Soci.FirstOrDefault(x => x.IdSocio == s.IdSocio);
                // Competenza dell'anno = totale del conguaglio senza il recupero dall'anno prima.
                altri.Add(new AltriDatiOperatore(o.Id, null, conto is null ? null : conto.Totale - conto.Recupero));
            }
            var percentuale = await _ctx.ConsulentiPercentuale.AsNoTracking().ToListAsync(ct);
            foreach (var o in operatori.Where(o => o.Tipo == TipiOperatoreCosti.Percentuale && o.Voce is not null))
            {
                var p = percentuale.FirstOrDefault(x => string.Equals(x.VoceCosto, o.Voce, StringComparison.OrdinalIgnoreCase));
                decimal? valore = null;
                if (p is not null)
                {
                    try
                    {
                        var r = await _spettanze.CalcolaAsync(p.IdConsulentePercentuale, anno, ct);
                        valore = r.Maturato + r.DocenzeDovute;   // maturato sugli incassi + docenze a ore dovute
                    }
                    catch (InvalidOperationException) { }
                }
                altri.Add(new AltriDatiOperatore(o.Id, null, valore));
            }
        }

        return MotoreCostoFatturatoOperatori.Calcola(dal, al, annoIntero, competenza, operatori, voci, righe, ricaviCommerciali, altri,
            primaRegistrazione, avvisi);
    }

    /// <summary>
    /// Ricavo attribuito a un commerciale (come «Rendimento commerciali», definizione di Mirko del 21/12/2026):
    /// - fatturato dei clienti che oggi in AZW hanno un suo codice venditore (tutte le aree);
    /// - fatturato dei clienti delle commesse ArcLab di consulenza e formazione di cui è riferimento commerciale, se non hanno già
    ///   il suo codice venditore: solo fuori dal laboratorio (centro diverso da 04) e dal mese della prima commessa.
    /// Non si usano le commesse delle righe di fattura.
    /// </summary>
    private async Task<List<RicavoCommercialeOperatore>> RicaviCommercialeAsync(int idOperatore, int idCommerciale, int? idMansione,
        int anno, int mese, string? centro, CancellationToken ct)
    {
        var codici = (await _ctx.CodiciVenditore.AsNoTracking().Where(x => x.IdCommerciale == idCommerciale).Select(x => x.CodiceVenditore).ToListAsync(ct))
            .Select(x => x.Trim().ToUpperInvariant()).ToHashSet();
        var clientiCodvet = (await _ctx.AzwClienti.AsNoTracking().Where(c => c.CodiceVenditore != null).Select(c => new { c.CodiceCliente, c.CodiceVenditore }).ToListAsync(ct))
            .Where(c => codici.Contains(c.CodiceVenditore!.Trim().ToUpperInvariant())).Select(c => c.CodiceCliente.Trim()).ToHashSet();

        var primaCommessa = new Dictionary<string, DateTime>();
        if (idMansione is int idM)
        {
            var commesse = await _ctx.CommesseArcLab.AsNoTracking()
                .Where(c => c.IdMansioneRiferimento == idM && c.IdTipoCommessa != TipoCommessaAnalisi && c.DataCommessa != null)
                .Select(c => new { c.CodiceCliente, c.DataCommessa }).ToListAsync(ct);
            foreach (var g in commesse.GroupBy(c => c.CodiceCliente.Trim()).Where(g => !clientiCodvet.Contains(g.Key)))
                primaCommessa[g.Key] = g.Min(x => x.DataCommessa!.Value);
        }

        var clienti = clientiCodvet.Concat(primaCommessa.Keys).ToList();
        var q = _ctx.FatturatoClienti.AsNoTracking().Where(f => f.Anno == anno && f.Mese <= mese && clienti.Contains(f.CodiceCliente));
        if (centro is not null) q = q.Where(f => f.Centro == centro);
        var righe = await q.Select(f => new { f.CodiceCliente, f.Mese, f.Centro, f.Voce, f.Importo }).ToListAsync(ct);

        var risultato = new List<RicavoCommercialeOperatore>();
        foreach (var r in righe)
        {
            var cliente = r.CodiceCliente.Trim();
            if (clientiCodvet.Contains(cliente))
                risultato.Add(new RicavoCommercialeOperatore(idOperatore, OrigineCodiceVenditore, r.Centro, r.Voce, r.Importo, 1));
            else if (primaCommessa.TryGetValue(cliente, out var prima) && r.Centro != MotoreCostoFatturatoOperatori.CentroLaboratorio
                     && new DateTime(anno, r.Mese, 1) >= new DateTime(prima.Year, prima.Month, 1))
                risultato.Add(new RicavoCommercialeOperatore(idOperatore, OrigineArcLab, r.Centro, r.Voce, r.Importo, 1));
        }
        return risultato;
    }

    // ── Corrispondenze (permesso direzione.gestisci; l'audit lo registra il controller) ──

    public sealed record DatiOperatore(int? Id, string? Nome, string? Tipo, string? VoceCostoAzw, string? CommesseAzw, string? Note, bool Attivo);

    /// <summary>Salva una persona (nuova o esistente). Restituisce l'errore (null se riuscito), la riga prima e dopo.</summary>
    public async Task<(string? Errore, object? Prima, OperatoreCosti? Dopo)> SalvaAsync(DatiOperatore d, string? utente, CancellationToken ct = default)
    {
        var nome = string.Join(' ', (d.Nome ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (nome.Length == 0) return ("Scrivi il nome.", null, null);
        if (nome.Length > 100) return ("Nome troppo lungo (al massimo 100 caratteri).", null, null);
        if (!TipiOperatoreCosti.Valido(d.Tipo)) return ("Scegli il tipo.", null, null);
        var voce = string.IsNullOrWhiteSpace(d.VoceCostoAzw) ? null : d.VoceCostoAzw.Trim().ToUpperInvariant();
        var commesse = MotoreCostoFatturatoOperatori.TestoCommesse(d.CommesseAzw);
        if (voce is null && commesse is null) return ("Indica almeno la voce di costo o una commessa AZW.", null, null);
        if (voce is { Length: > 10 }) return ("Voce di costo troppo lunga.", null, null);
        if (commesse is { Length: > 200 }) return ("Troppe commesse.", null, null);
        var note = string.IsNullOrWhiteSpace(d.Note) ? null : d.Note.Trim();
        if (note is { Length: > 300 }) note = note[..300];

        if (voce is not null && !await _ctx.ClassificazioniVoci.AnyAsync(v => v.CodiceVoce == voce, ct))
            return ($"La voce {voce} non esiste in AZW.", null, null);
        var codiciAzw = (await _ctx.CommesseAzw.AsNoTracking().Select(c => c.Codice).ToListAsync(ct)).Select(c => c.Trim().ToUpperInvariant()).ToHashSet();
        var mancanti = MotoreCostoFatturatoOperatori.Commesse(commesse).Where(c => !codiciAzw.Contains(c)).ToList();
        if (mancanti.Count > 0) return ($"Commesse che non esistono in AZW: {string.Join(", ", mancanti)}.", null, null);

        // Voci e commesse non possono stare su due persone attive.
        if (d.Attivo)
        {
            var altri = await _ctx.OperatoriCosti.AsNoTracking().Where(o => o.Attivo && o.IdOperatoreCosti != (d.Id ?? 0)).ToListAsync(ct);
            if (voce is not null && altri.FirstOrDefault(o => string.Equals(o.VoceCostoAzw, voce, StringComparison.OrdinalIgnoreCase)) is { } ov)
                return ($"La voce {voce} è già di {ov.Nome}.", null, null);
            foreach (var c in MotoreCostoFatturatoOperatori.Commesse(commesse))
                if (altri.FirstOrDefault(o => MotoreCostoFatturatoOperatori.Commesse(o.CommesseAzw).Contains(c)) is { } oc)
                    return ($"La commessa {c} è già di {oc.Nome}.", null, null);
        }

        OperatoreCosti riga;
        object? prima = null;
        if (d.Id is int id)
        {
            riga = await _ctx.OperatoriCosti.FirstOrDefaultAsync(o => o.IdOperatoreCosti == id, ct) ?? throw new KeyNotFoundException();
            prima = Istantanea(riga);
        }
        else
        {
            riga = new OperatoreCosti();
            _ctx.OperatoriCosti.Add(riga);
        }
        riga.Nome = nome; riga.Tipo = d.Tipo!; riga.VoceCostoAzw = voce; riga.CommesseAzw = commesse; riga.Note = note; riga.Attivo = d.Attivo;
        riga.DataUltimaModifica = DateTime.UtcNow; riga.NomeUtenteModifica = utente;
        await _ctx.SaveChangesAsync(ct);
        return (null, prima, riga);
    }

    public static object Istantanea(OperatoreCosti o) => new { o.Nome, o.Tipo, o.VoceCostoAzw, o.CommesseAzw, o.Note, o.Attivo };
}
