using System.Text.Json;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Dati.Qualita;

// Fascicoli metodo in serie (08/12/2026, docs/definizioni/definizione-qualita-fascicoli-in-serie.md): impostazioni ricordate.
// Per metodo nella tabella qualita.ImpostazioniFascicoloMetodo; i predefiniti generali (anni per sezione e tipo di PT) nella
// tabella Configurazioni, chiave «Qualita.FascicoliSerie.Predefiniti» (JSON). Nessuna cancellazione: le righe si aggiornano.

/// <summary>Predefiniti generali: anni fino a oggi per PT, prove in doppio e χ², tipo di PT (tutti / esterni / interni).</summary>
public sealed record PredefinitiFascicoliSerie(int PtAnni = 4, int DoppiAnni = 4, int DiluizioniAnni = 4, string Tipo = "tutti");

/// <summary>Impostazioni di un metodo da salvare.</summary>
public sealed record ImpostazioneMetodoSerie(string Chiave, bool Scelto, SceltaPeriodo Pt, SceltaPeriodo Doppi, SceltaPeriodo Diluizioni);

public sealed class ServizioFascicoliSerie
{
    /// <summary>Chiave della tabella Configurazioni con i predefiniti generali.</summary>
    public const string ChiavePredefiniti = "Qualita.FascicoliSerie.Predefiniti";

    private readonly ContestoLaboratorioAI _db;

    public ServizioFascicoliSerie(ContestoLaboratorioAI db) => _db = db;

    /// <summary>Predefiniti generali salvati (o quelli di base: 4 anni, PT tutti).</summary>
    public async Task<PredefinitiFascicoliSerie> PredefinitiAsync(CancellationToken ct = default)
    {
        var c = await _db.Configurazioni.AsNoTracking().FirstOrDefaultAsync(x => x.Chiave == ChiavePredefiniti, ct);
        if (string.IsNullOrWhiteSpace(c?.Valore)) return new PredefinitiFascicoliSerie();
        try { return JsonSerializer.Deserialize<PredefinitiFascicoliSerie>(c.Valore!) ?? new PredefinitiFascicoliSerie(); }
        catch (JsonException) { return new PredefinitiFascicoliSerie(); }
    }

    /// <summary>Impostazioni ricordate per chiave del metodo.</summary>
    public async Task<IReadOnlyDictionary<string, ImpostazioneFascicoloMetodo>> ImpostazioniAsync(CancellationToken ct = default) =>
        (await _db.ImpostazioniFascicoloMetodo.AsNoTracking().ToListAsync(ct)).ToDictionary(x => x.ChiaveMetodo);

    /// <summary>Scelte di periodo di una riga salvata.</summary>
    public static (SceltaPeriodo Pt, SceltaPeriodo Doppi, SceltaPeriodo Diluizioni) Scelte(ImpostazioneFascicoloMetodo? i) => i is null
        ? (new SceltaPeriodo(), new SceltaPeriodo(), new SceltaPeriodo())
        : (new SceltaPeriodo(i.PtAnni, i.PtDal, i.PtAl), new SceltaPeriodo(i.DoppiAnni, i.DoppiDal, i.DoppiAl),
           new SceltaPeriodo(i.DiluizioniAnni, i.DiluizioniDal, i.DiluizioniAl));

    /// <summary>Salva i predefiniti generali e le impostazioni dei metodi (aggiorna le righe che ci sono, aggiunge le nuove).</summary>
    public async Task<int> SalvaAsync(PredefinitiFascicoliSerie predefiniti, IReadOnlyList<ImpostazioneMetodoSerie> metodi, int? idUtente, string? chi,
        CancellationToken ct = default)
    {
        var ora = DateTime.UtcNow;
        var conf = await _db.Configurazioni.FirstOrDefaultAsync(x => x.Chiave == ChiavePredefiniti, ct);
        if (conf is null)
        {
            conf = new Configurazione
            {
                Chiave = ChiavePredefiniti, Categoria = "Qualità",
                Descrizione = "Fascicoli metodo in serie: periodi predefiniti (anni) e tipo di PT, salvati con «Ricorda queste impostazioni»."
            };
            _db.Configurazioni.Add(conf);
        }
        conf.Valore = JsonSerializer.Serialize(predefiniti);
        conf.DataModifica = ora;
        conf.IdUtenteModifica = idUtente;

        var chiavi = metodi.Select(m => m.Chiave).Distinct().ToList();
        var esistenti = (await _db.ImpostazioniFascicoloMetodo.Where(x => chiavi.Contains(x.ChiaveMetodo)).ToListAsync(ct))
            .ToDictionary(x => x.ChiaveMetodo);
        var cambiate = 0;
        foreach (var m in metodi.GroupBy(x => x.Chiave).Select(g => g.Last()))
        {
            if (!esistenti.TryGetValue(m.Chiave, out var r))
            {
                // Una riga nuova solo se c'è qualcosa da ricordare.
                if (!m.Scelto && m.Pt.Predefinito && m.Doppi.Predefinito && m.Diluizioni.Predefinito) continue;
                r = new ImpostazioneFascicoloMetodo { ChiaveMetodo = m.Chiave };
                _db.ImpostazioniFascicoloMetodo.Add(r);
            }
            var prima = (r.Scelto, r.PtAnni, r.PtDal, r.PtAl, r.DoppiAnni, r.DoppiDal, r.DoppiAl, r.DiluizioniAnni, r.DiluizioniDal, r.DiluizioniAl);
            r.Scelto = m.Scelto;
            (r.PtAnni, r.PtDal, r.PtAl) = (m.Pt.Anni, m.Pt.Dal, m.Pt.Al);
            (r.DoppiAnni, r.DoppiDal, r.DoppiAl) = (m.Doppi.Anni, m.Doppi.Dal, m.Doppi.Al);
            (r.DiluizioniAnni, r.DiluizioniDal, r.DiluizioniAl) = (m.Diluizioni.Anni, m.Diluizioni.Dal, m.Diluizioni.Al);
            var dopo = (r.Scelto, r.PtAnni, r.PtDal, r.PtAl, r.DoppiAnni, r.DoppiDal, r.DoppiAl, r.DiluizioniAnni, r.DiluizioniDal, r.DiluizioniAl);
            if (r.IdImpostazioneFascicoloMetodo == 0 || prima != dopo)
            {
                r.DataModificaUtc = ora;
                r.ModificatoDa = chi;
                cambiate++;
            }
        }
        await _db.SaveChangesAsync(ct);
        return cambiate;
    }
}
