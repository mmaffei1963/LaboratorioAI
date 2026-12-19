using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Provvigioni;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Dati.Provvigioni;

/// <summary>Dati per salvare una docenza a ore (19/12/2026).</summary>
public sealed record DatiDocenzaOraria(int IdConsulentePercentuale, DateTime Data, string? Corso, string? Tipo, decimal Ore, decimal? Tariffa, string? Note);

/// <summary>Esito del salvataggio: errore, oppure la riga (prima e dopo) per l'audit.</summary>
public sealed record EsitoDocenzaOraria(string? Errore, DocenzaOrariaConsulente? Riga = null, object? Prima = null, decimal? TariffaContratto = null);

/// <summary>Elenco delle docenze di un consulente in un anno, con le tariffe del contratto e gli avvisi.</summary>
public sealed record ElencoDocenzeOrarie(ConsulentePercentuale Consulente, int Anno, bool AnnoChiuso, IReadOnlyList<DocenzaOrariaConsulente> Docenze,
    decimal? TariffaSicurezzaOggi, decimal? TariffaAltroOggi, IReadOnlyList<AvvisoDocenza> Avvisi)
{
    public decimal Ore => Docenze.Where(d => !d.Annullata).Sum(d => d.Ore);
    public decimal Dovuto => MotoreDocenzeOrarie.Dovuto(Docenze, Anno);
}

/// <summary>
/// 19/12/2026 (Mirko): docenze a ore dei corsi pubblici (pagina «Docenze a ore», permesso spettanze.docenze).
/// Nessuna cancellazione: si annulla con motivo. Anno chiuso nelle spettanze = non si cambia. Le regole sono in
/// <see cref="MotoreDocenzeOrarie"/>; l'audit lo registra il controller.
/// </summary>
public sealed class ServizioDocenzeOrarie
{
    private readonly ContestoLaboratorioAI _db;
    public ServizioDocenzeOrarie(ContestoLaboratorioAI db) => _db = db;

    private Task<bool> AnnoChiusoAsync(int idConsulente, int anno, CancellationToken ct) =>
        _db.AnniSpettanzeChiusi.AnyAsync(a => a.IdConsulentePercentuale == idConsulente && a.Anno == anno, ct);

    private Task<List<ContrattoConsulente>> ContrattiAsync(int idConsulente, CancellationToken ct) =>
        _db.ContrattiConsulenti.AsNoTracking().Where(k => k.IdConsulentePercentuale == idConsulente && !k.Annullato).ToListAsync(ct);

    /// <summary>Righe di formazione fatturate con la commessa del consulente (voce f) tra le due date, per gli avvisi.</summary>
    public static async Task<List<RigaDocenzaFatturata>> FattureConCommessaAsync(ContestoLaboratorioAI db, ConsulentePercentuale c,
        DateTime dal, DateTime al, CancellationToken ct)
    {
        var formazione = GruppiVociConsulenti.Insieme(await db.VociGruppiSpettanze.AsNoTracking()
            .Where(g => g.Gruppo == GruppoVociSpettanze.Formazione).Select(g => g.Voci).FirstOrDefaultAsync(ct)).ToList();
        var commessa = c.CodiceCommessa.Trim();
        var righe = await (from r in db.AzwRigheFattura.AsNoTracking()
                           join f in db.AzwFatture.AsNoTracking() on r.ChiaveFattura equals f.Chiave
                           where r.Commessa == commessa && formazione.Contains(r.Voce) && f.DataFattura >= dal && f.DataFattura <= al && r.Netto > 0
                           select new { r.ChiaveFattura, f.CodiceCliente, f.DataFattura, r.Voce }).ToListAsync(ct);
        return righe.Select(r => new RigaDocenzaFatturata(r.DataFattura, MotoreSpettanzeConsulenti.Documento(r.ChiaveFattura), r.CodiceCliente, r.Voce))
            .DistinctBy(r => (r.Documento, r.Voce)).ToList();
    }

    /// <summary>Docenze e avvisi per un insieme di docenze del consulente.</summary>
    public static async Task<List<AvvisoDocenza>> AvvisiAsync(ContestoLaboratorioAI db, ConsulentePercentuale c, IReadOnlyList<DocenzaOrariaConsulente> docenze, CancellationToken ct)
    {
        var attive = docenze.Where(d => !d.Annullata).ToList();
        if (attive.Count == 0) return [];
        var dal = attive.Min(d => d.Data).AddDays(-MotoreDocenzeOrarie.GiorniPrima);
        var al = attive.Max(d => d.Data).AddDays(MotoreDocenzeOrarie.GiorniDopo);
        return MotoreDocenzeOrarie.PossibiliDoppi(attive, await FattureConCommessaAsync(db, c, dal, al, ct));
    }

    public async Task<ElencoDocenzeOrarie?> ElencoAsync(int idConsulente, int anno, CancellationToken ct)
    {
        var c = await _db.ConsulentiPercentuale.AsNoTracking().FirstOrDefaultAsync(x => x.IdConsulentePercentuale == idConsulente, ct);
        if (c is null) return null;
        var docenze = await _db.DocenzeOrarieConsulenti.AsNoTracking()
            .Where(d => d.IdConsulentePercentuale == idConsulente && d.Data >= new DateTime(anno, 1, 1) && d.Data <= new DateTime(anno, 12, 31))
            .OrderBy(d => d.Data).ThenBy(d => d.IdDocenzaOraria).ToListAsync(ct);
        var contratti = await ContrattiAsync(idConsulente, ct);
        var rif = anno == DateTime.Today.Year ? DateTime.Today : new DateTime(anno, 12, 31);
        return new ElencoDocenzeOrarie(c, anno, await AnnoChiusoAsync(idConsulente, anno, ct), docenze,
            MotoreDocenzeOrarie.TariffaContratto(contratti, rif, MotoreDocenzeOrarie.Sicurezza),
            MotoreDocenzeOrarie.TariffaContratto(contratti, rif, MotoreDocenzeOrarie.Altro),
            await AvvisiAsync(_db, c, docenze, ct));
    }

    /// <summary>Tariffa del contratto per data e tipo (per la pagina, quando si sceglie data e tipo).</summary>
    public async Task<decimal?> TariffaAsync(int idConsulente, DateTime data, string tipo, CancellationToken ct) =>
        MotoreDocenzeOrarie.TariffaContratto(await ContrattiAsync(idConsulente, ct), data, tipo);

    /// <summary>Crea (id null) o modifica una docenza. Tariffa vuota = quella del contratto.</summary>
    public async Task<EsitoDocenzaOraria> SalvaAsync(int? id, DatiDocenzaOraria d, string operatore, CancellationToken ct)
    {
        DocenzaOrariaConsulente? riga = null;
        if (id is int i)
        {
            riga = await _db.DocenzeOrarieConsulenti.FirstOrDefaultAsync(x => x.IdDocenzaOraria == i, ct);
            if (riga is null) return new("Docenza non trovata.");
            if (riga.Annullata) return new("La docenza è annullata: non si modifica.");
            if (riga.IdConsulentePercentuale != d.IdConsulentePercentuale) return new("La docenza è di un altro consulente.");
            if (await AnnoChiusoAsync(riga.IdConsulentePercentuale, riga.Data.Year, ct)) return new($"L'anno {riga.Data.Year} è chiuso: le docenze non si cambiano più.");
        }
        if (!await _db.ConsulentiPercentuale.AnyAsync(c => c.IdConsulentePercentuale == d.IdConsulentePercentuale, ct)) return new("Consulente non trovato.");
        var tipo = (d.Tipo ?? "").Trim();
        var tariffaContratto = MotoreDocenzeOrarie.TariffaContratto(await ContrattiAsync(d.IdConsulentePercentuale, ct), d.Data, tipo);
        var tariffa = d.Tariffa ?? tariffaContratto ?? 0m;
        var errore = MotoreDocenzeOrarie.Valida(d.Data, d.Corso, tipo, d.Ore, tariffa, tariffaContratto, d.Note,
            await AnnoChiusoAsync(d.IdConsulentePercentuale, d.Data.Year, ct), DateTime.Today);
        if (errore is not null) return new(errore, TariffaContratto: tariffaContratto);

        var prima = riga is null ? null : new { riga.Data, riga.Corso, riga.Tipo, riga.Ore, riga.Tariffa, riga.Note };
        if (riga is null) _db.DocenzeOrarieConsulenti.Add(riga = new DocenzaOrariaConsulente { IdConsulentePercentuale = d.IdConsulentePercentuale });
        riga.Data = d.Data.Date; riga.Corso = d.Corso!.Trim(); riga.Tipo = tipo; riga.Ore = d.Ore; riga.Tariffa = tariffa;
        riga.Note = string.IsNullOrWhiteSpace(d.Note) ? null : d.Note.Trim();
        riga.ModificatoDa = Taglia(operatore, 100); riga.DataModifica = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new(null, riga, prima, tariffaContratto);
    }

    /// <summary>Annulla una docenza (motivo obbligatorio). Nessuna cancellazione.</summary>
    public async Task<EsitoDocenzaOraria> AnnullaAsync(int id, string? motivo, string operatore, CancellationToken ct)
    {
        var riga = await _db.DocenzeOrarieConsulenti.FirstOrDefaultAsync(x => x.IdDocenzaOraria == id, ct);
        if (riga is null) return new("Docenza non trovata.");
        if (riga.Annullata) return new("La docenza è già annullata.");
        if (await AnnoChiusoAsync(riga.IdConsulentePercentuale, riga.Data.Year, ct)) return new($"L'anno {riga.Data.Year} è chiuso: le docenze non si cambiano più.");
        if (MotoreDocenzeOrarie.MotivoAnnullamentoNonValido(motivo) is { } err) return new(err);
        riga.Annullata = true; riga.DataAnnullamento = DateTime.UtcNow; riga.AnnullataDa = Taglia(operatore, 100);
        riga.MotivoAnnullamento = motivo!.Trim();
        riga.ModificatoDa = Taglia(operatore, 100); riga.DataModifica = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return new(null, riga);
    }

    private static string Taglia(string s, int max) => s.Length > max ? s[..max] : s;
}
