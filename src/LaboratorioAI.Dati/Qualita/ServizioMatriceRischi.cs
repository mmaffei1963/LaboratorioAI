using System.Text.Json;
using Dapper;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Dati.ArcLab;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Dati.Qualita;

// Dati dal form della scheda (model binding: classi con proprietà impostabili).
public sealed class SalvataggioVoceRischio
{
    public int Id { get; set; }
    public bool Opportunita { get; set; }
    public string? Contesto { get; set; }
    public string? DescrizioneRischio { get; set; }
    public string? Dettaglio { get; set; }
    public int Probabilita { get; set; }
    public int Gravita { get; set; }
    public string? Azioni { get; set; }
}

public sealed class SalvataggioDicituraRdp
{
    public int Id { get; set; }
    public string? Testo { get; set; }
    public bool Verificata { get; set; }
}

public sealed class SalvataggioSchedaRischio
{
    public List<SalvataggioVoceRischio> Voci { get; set; } = new();
    public string? Riferibilita { get; set; }
    public string? Stabilita { get; set; }
    public string? RichiesteClienti { get; set; }
    public string? DisponibilitaPt { get; set; }
    public string? IdoneitaPt { get; set; }
    public string? Documentazione { get; set; }
    public string? Decisione { get; set; }
    public int? NumeroAreaCompetenza { get; set; }
    public int NcClienti { get; set; }
    public string? ValutazioneComplessiva { get; set; }
    public List<SalvataggioDicituraRdp> Diciture { get; set; } = new();
}

/// <summary>
/// Matrice dei rischi per metodo (05/12/2026, claude/definizione-qualita-matrice-rischi.md): revisioni (riesami), schede,
/// righe di rischio, valutazioni, diciture RdP e aree di competenza PT. Solo il db LaboratorioAI; nessuna cancellazione fisica.
/// </summary>
/// <summary>Esito del ricalcolo: schede calcolate e schede senza metodi ArcLab collegati.</summary>
public sealed record EsitoRicalcoloMatrice(int Schede, int Righe, IReadOnlyList<string> SenzaCollegamento, IReadOnlyList<string> Automatici);

public class ServizioMatriceRischi
{
    private readonly ContestoLaboratorioAI _db;
    private readonly IRepositoryPt _pt;
    private readonly IRepositoryDoppi _doppi;
    private readonly IFabbricaConnessioniArcLab _arcLab;

    public ServizioMatriceRischi(ContestoLaboratorioAI db, IRepositoryPt pt, IRepositoryDoppi doppi, IFabbricaConnessioniArcLab arcLab)
    {
        _db = db; _pt = pt; _doppi = doppi; _arcLab = arcLab;
    }

    public Task<List<RevisioneMatriceRischi>> RevisioniAsync(CancellationToken ct = default) =>
        _db.RevisioniMatriceRischi.AsNoTracking().Where(r => r.Stato != StatoRevisioneMatrice.Annullata)
            .OrderByDescending(r => r.DataRiesame).ThenByDescending(r => r.IdRevisioneMatriceRischi).ToListAsync(ct);

    /// <summary>La revisione chiesta, oppure la più recente non annullata (la bozza, se c'è).</summary>
    public async Task<RevisioneMatriceRischi?> RevisioneAsync(int? id, CancellationToken ct = default)
    {
        if (id is int i)
        {
            var r = await _db.RevisioniMatriceRischi.AsNoTracking().FirstOrDefaultAsync(x => x.IdRevisioneMatriceRischi == i, ct);
            if (r is not null) return r;
        }
        return (await RevisioniAsync(ct)).OrderByDescending(x => x.Stato == StatoRevisioneMatrice.Bozza).FirstOrDefault();
    }

    /// <summary>Schede attive; con <paramref name="tutte"/> anche quelle disattivate (per le revisioni approvate).</summary>
    public Task<List<SchedaRischioMetodo>> SchedeAsync(CancellationToken ct = default, bool tutte = false) =>
        _db.SchedeRischioMetodo.AsNoTracking().Where(s => tutte || s.Attiva).OrderBy(s => s.Ordine).ThenBy(s => s.Nome).ToListAsync(ct);

    public Task<List<VoceMatriceRischi>> VociAsync(int idRevisione, int? idScheda = null, CancellationToken ct = default) =>
        _db.VociMatriceRischi.AsNoTracking()
            .Where(v => v.IdRevisioneMatriceRischi == idRevisione && (idScheda == null || v.IdSchedaRischioMetodo == idScheda))
            .OrderBy(v => v.IdSchedaRischioMetodo).ThenBy(v => v.Ordine).ToListAsync(ct);

    public Task<List<ValutazioneSchedaRischio>> ValutazioniAsync(int idRevisione, int? idScheda = null, CancellationToken ct = default) =>
        _db.ValutazioniSchedeRischio.AsNoTracking()
            .Where(v => v.IdRevisioneMatriceRischi == idRevisione && (idScheda == null || v.IdSchedaRischioMetodo == idScheda)).ToListAsync(ct);

    public Task<List<DicituraRdpScheda>> DicitureAsync(int idRevisione, int? idScheda = null, CancellationToken ct = default) =>
        _db.DicitureRdpSchede.AsNoTracking()
            .Where(d => d.Attiva && d.IdRevisioneMatriceRischi == idRevisione && (idScheda == null || d.IdSchedaRischioMetodo == idScheda))
            .OrderBy(d => d.IdSchedaRischioMetodo).ThenBy(d => d.Ordine).ToListAsync(ct);

    public Task<List<AreaCompetenzaPt>> AreeAsync(CancellationToken ct = default) =>
        _db.AreeCompetenzaPt.AsNoTracking().Where(a => a.Attiva).OrderBy(a => a.Numero).ToListAsync(ct);

    /// <summary>Si può (re)importare dal file Excel finché non esiste una revisione fatta in LabAI.</summary>
    public async Task<bool> PuoImportareAsync(CancellationToken ct = default) =>
        !await _db.RevisioniMatriceRischi.AnyAsync(r => r.Stato != StatoRevisioneMatrice.Annullata && !r.Importata, ct);

    private static string? T(string? s, int max = 0)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var t = s.Trim();
        return max > 0 && t.Length > max ? t[..max] : t;
    }

    /// <summary>
    /// Carica la matrice dal vecchio file Excel come revisione «Approvata» (importata). Le importazioni precedenti vengono
    /// annullate; le schede si abbinano per nome del foglio; le aree di competenza PT vengono sostituite (le vecchie disattivate).
    /// </summary>
    public async Task<int> ImportaAsync(MatriceImportata m, string? chi, CancellationToken ct = default)
    {
        if (!await PuoImportareAsync(ct))
            throw new InvalidOperationException("Esiste già una revisione fatta in LaboratorioAI: l'importazione dal file Excel non è più possibile.");
        if (m.Schede.Count == 0) throw new InvalidOperationException("Nel file non ho trovato schede della matrice dei rischi.");
        var adesso = DateTime.UtcNow;
        var idRev = 0;
        var strategia = _db.Database.CreateExecutionStrategy();
        await strategia.ExecuteAsync(async () =>
        {
            _db.ChangeTracker.Clear();
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            foreach (var vecchia in await _db.RevisioniMatriceRischi.Where(r => r.Importata && r.Stato != StatoRevisioneMatrice.Annullata).ToListAsync(ct))
            {
                vecchia.Stato = StatoRevisioneMatrice.Annullata;
                vecchia.Note = T($"{vecchia.Note} Annullata da una nuova importazione del {DateTime.Now:dd/MM/yyyy HH:mm}.", 1000);
                vecchia.DataUltimaModifica = adesso;
            }
            var data = (m.DataAggiornamento ?? DateTime.Today).Date;
            var rev = new RevisioneMatriceRischi
            {
                Titolo = $"Riesame {data.Year} (dal file Excel)", DataRiesame = data, Stato = StatoRevisioneMatrice.Approvata, Importata = true,
                DataApprovazione = adesso, ApprovataDa = T($"importazione file Excel ({chi})", 255), CreataDa = T(chi, 255),
                Note = $"Caricata dal file Mod. Q03_A; aggiornamento del file: {data:dd/MM/yyyy}.", DataCreazione = adesso, DataUltimaModifica = adesso
            };
            _db.RevisioniMatriceRischi.Add(rev);

            var esistenti = await _db.SchedeRischioMetodo.ToDictionaryAsync(s => s.Codice, StringComparer.OrdinalIgnoreCase, ct);
            var schede = new List<(SchedaRischioMetodo Scheda, SchedaImportata Dati)>();
            var ordine = 0;
            foreach (var si in m.Schede)
            {
                ordine += 10;
                if (!esistenti.TryGetValue(si.Codice, out var s))
                {
                    s = new SchedaRischioMetodo { Codice = T(si.Codice, 100)!, DataCreazione = adesso };
                    _db.SchedeRischioMetodo.Add(s);
                }
                s.Nome = T(si.Codice, 200)!;
                s.Metodo = T(si.Metodo, 500) ?? si.Codice;
                s.Matrice = T(si.Matrice, 150);
                s.Reparto = T(si.Reparto, 100);
                s.Settore = T(si.Settore, 200);
                s.Qualitativo = si.Voci.Any(v => v.Aspetto == AspettoRischio.CampioniContaminati);
                s.Ordine = ordine;
                s.Attiva = true;
                s.DataUltimaModifica = adesso;
                schede.Add((s, si));
            }
            await _db.SaveChangesAsync(ct);

            foreach (var (s, si) in schede)
            {
                foreach (var v in si.Voci)
                    _db.VociMatriceRischi.Add(new VoceMatriceRischi
                    {
                        IdRevisioneMatriceRischi = rev.IdRevisioneMatriceRischi, IdSchedaRischioMetodo = s.IdSchedaRischioMetodo,
                        Aspetto = v.Aspetto, Ordine = v.Ordine, Opportunita = v.Opportunita, Contesto = T(v.Contesto, 1000),
                        DescrizioneRischio = T(v.Descrizione), Dettaglio = T(v.Dettaglio), Probabilita = Math.Clamp(v.Probabilita, 0, 3),
                        Gravita = Math.Clamp(v.Gravita, 1, 3), Azioni = T(v.Azioni, 2000), ModificataDa = T(chi, 255), DataUltimaModifica = adesso
                    });
                _db.ValutazioniSchedeRischio.Add(new ValutazioneSchedaRischio
                {
                    IdRevisioneMatriceRischi = rev.IdRevisioneMatriceRischi, IdSchedaRischioMetodo = s.IdSchedaRischioMetodo,
                    Riferibilita = T(si.Riferibilita, 500), Stabilita = T(si.Stabilita, 500), RichiesteClienti = T(si.RichiesteClienti, 500),
                    DisponibilitaPt = T(si.DisponibilitaPt, 500), IdoneitaPt = T(si.IdoneitaPt, 500), Documentazione = T(si.Documentazione, 500),
                    Decisione = T(si.Decisione, 1000), NumeroAreaCompetenza = si.NumeroAreaCompetenza, NcClienti = 0,
                    ValutazioneComplessiva = T(si.ValutazioneComplessiva), ModificataDa = T(chi, 255), DataUltimaModifica = adesso
                });
                var k = 0;
                foreach (var d in si.Diciture.Where(d => !string.IsNullOrWhiteSpace(d.Testo)))
                    _db.DicitureRdpSchede.Add(new DicituraRdpScheda
                    {
                        IdRevisioneMatriceRischi = rev.IdRevisioneMatriceRischi, IdSchedaRischioMetodo = s.IdSchedaRischioMetodo,
                        Ordine = ++k, Testo = d.Testo.Trim(), Verificata = d.Verificata
                    });
            }

            if (m.Aree.Count > 0)
            {
                foreach (var a in await _db.AreeCompetenzaPt.Where(a => a.Attiva).ToListAsync(ct)) { a.Attiva = false; a.DataUltimaModifica = adesso; }
                foreach (var a in m.Aree)
                    _db.AreeCompetenzaPt.Add(new AreaCompetenzaPt
                    {
                        Numero = a.Numero, Procedimento = T(a.Procedimento, 300) ?? "", Metodi = T(a.Metodi, 2000), Frequenza = T(a.Frequenza, 200),
                        Note = T(a.Note, 1000), DataCreazione = adesso, DataUltimaModifica = adesso
                    });
            }
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            idRev = rev.IdRevisioneMatriceRischi;
        });
        return idRev;
    }

    /// <summary>Ultima revisione approvata precedente a quella indicata (per confronti e modello di stile).</summary>
    public Task<RevisioneMatriceRischi?> RevisionePrecedenteAsync(RevisioneMatriceRischi rev, CancellationToken ct = default) =>
        _db.RevisioniMatriceRischi.AsNoTracking()
            .Where(r => r.Stato == StatoRevisioneMatrice.Approvata && r.IdRevisioneMatriceRischi != rev.IdRevisioneMatriceRischi
                        && (r.DataRiesame < rev.DataRiesame || (r.DataRiesame == rev.DataRiesame && r.IdRevisioneMatriceRischi < rev.IdRevisioneMatriceRischi)))
            .OrderByDescending(r => r.DataRiesame).ThenByDescending(r => r.IdRevisioneMatriceRischi).FirstOrDefaultAsync(ct);

    /// <summary>Scrive la valutazione complessiva di una scheda in una bozza (proposte AI in serie).</summary>
    public async Task SalvaValutazioneAsync(int idRevisione, int idScheda, string testo, string? chi, CancellationToken ct = default)
    {
        await BozzaAsync(idRevisione, ct);
        var val = await _db.ValutazioniSchedeRischio.FirstOrDefaultAsync(v => v.IdRevisioneMatriceRischi == idRevisione && v.IdSchedaRischioMetodo == idScheda, ct);
        if (val is null)
        {
            val = new ValutazioneSchedaRischio { IdRevisioneMatriceRischi = idRevisione, IdSchedaRischioMetodo = idScheda };
            _db.ValutazioniSchedeRischio.Add(val);
        }
        val.ValutazioneComplessiva = T(testo);
        val.ModificataDa = T(chi, 255);
        val.DataUltimaModifica = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Toglie o rimette una scheda nella matrice (metodo non più accreditato). Nessuna cancellazione: si disattiva.</summary>
    public async Task<string> ImpostaAttivaSchedaAsync(int idScheda, bool attiva, CancellationToken ct = default)
    {
        var s = await _db.SchedeRischioMetodo.FirstOrDefaultAsync(x => x.IdSchedaRischioMetodo == idScheda, ct)
            ?? throw new InvalidOperationException("Scheda non trovata.");
        s.Attiva = attiva;
        s.DataUltimaModifica = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return s.Nome;
    }

    /// <summary>Nuovo riesame: copia in bozza l'ultima revisione approvata (testi, punteggi, valutazioni, diciture).</summary>
    public async Task<int> NuovaRevisioneAsync(string? chi, CancellationToken ct = default)
    {
        if (await _db.RevisioniMatriceRischi.AnyAsync(r => r.Stato == StatoRevisioneMatrice.Bozza, ct))
            throw new InvalidOperationException("C'è già una revisione in bozza: approvala o annullala prima di aprirne un'altra.");
        var base_ = await _db.RevisioniMatriceRischi.AsNoTracking().Where(r => r.Stato == StatoRevisioneMatrice.Approvata)
            .OrderByDescending(r => r.DataRiesame).ThenByDescending(r => r.IdRevisioneMatriceRischi).FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Non c'è ancora una revisione approvata da copiare: importa prima il file Excel.");
        var adesso = DateTime.UtcNow;
        var oggi = DateTime.Today;
        var idRev = 0;
        var strategia = _db.Database.CreateExecutionStrategy();
        await strategia.ExecuteAsync(async () =>
        {
            _db.ChangeTracker.Clear();
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var rev = new RevisioneMatriceRischi
            {
                Titolo = $"Riesame {oggi.Year}", DataRiesame = oggi, Stato = StatoRevisioneMatrice.Bozza, CreataDa = T(chi, 255),
                Note = T($"Copiata da «{base_.Titolo}».", 1000), DataCreazione = adesso, DataUltimaModifica = adesso
            };
            _db.RevisioniMatriceRischi.Add(rev);
            await _db.SaveChangesAsync(ct);
            var id = rev.IdRevisioneMatriceRischi;
            var b = base_.IdRevisioneMatriceRischi;
            var attive = await _db.SchedeRischioMetodo.Where(x => x.Attiva).Select(x => x.IdSchedaRischioMetodo).ToListAsync(ct);
            foreach (var v in await _db.VociMatriceRischi.AsNoTracking().Where(x => x.IdRevisioneMatriceRischi == b && attive.Contains(x.IdSchedaRischioMetodo)).ToListAsync(ct))
            {
                v.IdVoceMatriceRischi = 0; v.IdRevisioneMatriceRischi = id; v.DettaglioProposto = null; v.ProbabilitaProposta = null;
                v.DatiCalcolatiJson = null; v.ModificataDa = T(chi, 255); v.DataUltimaModifica = adesso;
                _db.VociMatriceRischi.Add(v);
            }
            foreach (var v in await _db.ValutazioniSchedeRischio.AsNoTracking().Where(x => x.IdRevisioneMatriceRischi == b && attive.Contains(x.IdSchedaRischioMetodo)).ToListAsync(ct))
            {
                v.IdValutazioneSchedaRischio = 0; v.IdRevisioneMatriceRischi = id; v.NcClienti = 0; v.ModificataDa = T(chi, 255); v.DataUltimaModifica = adesso;
                _db.ValutazioniSchedeRischio.Add(v);
            }
            foreach (var d in await _db.DicitureRdpSchede.AsNoTracking().Where(x => x.IdRevisioneMatriceRischi == b && x.Attiva && attive.Contains(x.IdSchedaRischioMetodo)).ToListAsync(ct))
            {
                d.IdDicituraRdpScheda = 0; d.IdRevisioneMatriceRischi = id;
                _db.DicitureRdpSchede.Add(d);
            }
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            idRev = id;
        });
        return idRev;
    }

    private async Task<RevisioneMatriceRischi> BozzaAsync(int idRevisione, CancellationToken ct)
    {
        var rev = await _db.RevisioniMatriceRischi.FirstOrDefaultAsync(r => r.IdRevisioneMatriceRischi == idRevisione, ct)
            ?? throw new InvalidOperationException("Revisione non trovata.");
        if (rev.Stato != StatoRevisioneMatrice.Bozza)
            throw new InvalidOperationException($"La revisione «{rev.Titolo}» è {MotoreMatriceRischi.NomeStato(rev.Stato).ToLowerInvariant()}: non si modifica più.");
        return rev;
    }

    /// <summary>Salva righe, valutazione e diciture di una scheda in una revisione in bozza.</summary>
    public async Task SalvaSchedaAsync(int idRevisione, int idScheda, SalvataggioSchedaRischio d, string? chi, CancellationToken ct = default)
    {
        var rev = await BozzaAsync(idRevisione, ct);
        var adesso = DateTime.UtcNow;
        var voci = await _db.VociMatriceRischi.Where(v => v.IdRevisioneMatriceRischi == idRevisione && v.IdSchedaRischioMetodo == idScheda)
            .ToDictionaryAsync(v => v.IdVoceMatriceRischi, ct);
        foreach (var x in d.Voci)
        {
            if (!voci.TryGetValue(x.Id, out var v)) continue;
            v.Opportunita = x.Opportunita;
            v.Contesto = T(x.Contesto, 1000);
            v.DescrizioneRischio = T(x.DescrizioneRischio);
            v.Dettaglio = T(x.Dettaglio);
            v.Probabilita = Math.Clamp(x.Probabilita, 0, 3);
            v.Gravita = Math.Clamp(x.Gravita, 1, 3);
            v.Azioni = T(x.Azioni, 2000);
            v.ModificataDa = T(chi, 255);
            v.DataUltimaModifica = adesso;
        }
        var val = await _db.ValutazioniSchedeRischio.FirstOrDefaultAsync(v => v.IdRevisioneMatriceRischi == idRevisione && v.IdSchedaRischioMetodo == idScheda, ct);
        if (val is null)
        {
            val = new ValutazioneSchedaRischio { IdRevisioneMatriceRischi = idRevisione, IdSchedaRischioMetodo = idScheda };
            _db.ValutazioniSchedeRischio.Add(val);
        }
        val.Riferibilita = T(d.Riferibilita, 500);
        val.Stabilita = T(d.Stabilita, 500);
        val.RichiesteClienti = T(d.RichiesteClienti, 500);
        val.DisponibilitaPt = T(d.DisponibilitaPt, 500);
        val.IdoneitaPt = T(d.IdoneitaPt, 500);
        val.Documentazione = T(d.Documentazione, 500);
        val.Decisione = T(d.Decisione, 1000);
        val.NumeroAreaCompetenza = d.NumeroAreaCompetenza;
        val.NcClienti = Math.Max(0, d.NcClienti);
        val.ValutazioneComplessiva = T(d.ValutazioneComplessiva);
        val.ModificataDa = T(chi, 255);
        val.DataUltimaModifica = adesso;

        var dic = await _db.DicitureRdpSchede.Where(x => x.IdRevisioneMatriceRischi == idRevisione && x.IdSchedaRischioMetodo == idScheda && x.Attiva)
            .ToDictionaryAsync(x => x.IdDicituraRdpScheda, ct);
        var ordine = 0;
        foreach (var x in d.Diciture)
        {
            var testo = T(x.Testo);
            if (x.Id > 0 && dic.TryGetValue(x.Id, out var esistente))
            {
                if (testo is null) { esistente.Attiva = false; continue; }   // testo svuotato = dicitura tolta
                esistente.Testo = testo; esistente.Verificata = x.Verificata; esistente.Ordine = ++ordine;
            }
            else if (testo is not null)
                _db.DicitureRdpSchede.Add(new DicituraRdpScheda
                {
                    IdRevisioneMatriceRischi = idRevisione, IdSchedaRischioMetodo = idScheda, Testo = testo, Verificata = x.Verificata, Ordine = ++ordine
                });
        }
        rev.DataUltimaModifica = adesso;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ApprovaAsync(int idRevisione, string? chi, CancellationToken ct = default)
    {
        var rev = await BozzaAsync(idRevisione, ct);
        rev.Stato = StatoRevisioneMatrice.Approvata;
        rev.DataApprovazione = DateTime.UtcNow;
        rev.ApprovataDa = T(chi, 255);
        rev.DataUltimaModifica = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task AnnullaBozzaAsync(int idRevisione, string? chi, CancellationToken ct = default)
    {
        var rev = await BozzaAsync(idRevisione, ct);
        rev.Stato = StatoRevisioneMatrice.Annullata;
        rev.Note = T($"{rev.Note} Annullata da {chi} il {DateTime.Now:dd/MM/yyyy HH:mm}.", 1000);
        rev.DataUltimaModifica = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    // ── Fase 2 (06/12/2026): collegamento ai metodi ArcLab e ricalcolo delle proposte ─────────────────────────────────

    /// <summary>Metodi accreditati con procedura attiva di ArcLab (sola lettura), per il collegamento alle schede.</summary>
    public Task<IReadOnlyList<ProvaPt>> MetodiArcLabAsync(CancellationToken ct = default) => _pt.MetodiAccreditatiAsync(ct);

    public async Task<Dictionary<int, List<int>>> CollegamentiAsync(CancellationToken ct = default) =>
        (await _db.SchedeRischioMetodiArcLab.AsNoTracking().Where(x => x.Attivo).ToListAsync(ct))
            .GroupBy(x => x.IdSchedaRischioMetodo).ToDictionary(g => g.Key, g => g.Select(x => x.IdMetodoArcLab).Distinct().ToList());

    /// <summary>Salva i metodi ArcLab collegati a ogni scheda (quelli tolti vengono disattivati).</summary>
    public async Task SalvaCollegamentiAsync(IReadOnlyDictionary<int, List<int>> perScheda, CancellationToken ct = default)
    {
        var adesso = DateTime.UtcNow;
        var esistenti = await _db.SchedeRischioMetodiArcLab.Where(x => x.Attivo).ToListAsync(ct);
        foreach (var (idScheda, metodi) in perScheda)
        {
            var voluti = metodi.Distinct().ToHashSet();
            foreach (var e in esistenti.Where(x => x.IdSchedaRischioMetodo == idScheda && !voluti.Contains(x.IdMetodoArcLab))) e.Attivo = false;
            foreach (var m in voluti.Where(m => !esistenti.Any(x => x.IdSchedaRischioMetodo == idScheda && x.IdMetodoArcLab == m)))
                _db.SchedeRischioMetodiArcLab.Add(new SchedaRischioMetodoArcLab { IdSchedaRischioMetodo = idScheda, IdMetodoArcLab = m, DataCreazione = adesso });
        }
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Prove eseguite per metodo e trimestre (ArcLab, sola lettura), data di fine prova o, se manca, di inizio.</summary>
    private async Task<List<ConteggioProveTrimestre>> ConteggiAsync(DateTime dal, DateTime al, CancellationToken ct)
    {
        const string sql = """
            SELECT x.IdMetodo, CONVERT(nvarchar(300), par.NomeParametro) AS NomeParametro, CONVERT(nvarchar(500), m.RifBiblio) AS RifBiblio,
                   x.Anno, x.Trimestre, x.N
            FROM (
                SELECT rm.IdMetodo, YEAR(d.D) AS Anno, DATEPART(quarter, d.D) AS Trimestre, COUNT(*) AS N
                FROM prove pr
                    JOIN rigametodo rm ON rm.IdRigametodo = pr.IdRigaMetodo
                    CROSS APPLY (SELECT ISNULL(pr.DataFineProva, pr.DataInizioProva) AS D) d
                WHERE d.D >= @Dal AND d.D < @AlFine
                GROUP BY rm.IdMetodo, YEAR(d.D), DATEPART(quarter, d.D)
            ) x
                JOIN metodo m ON m.IdMetodo = x.IdMetodo
                LEFT JOIN Parametro par ON par.IdParametro = m.IdParametro
            """;
        using var cn = await _arcLab.ApriAsync(ct);
        return (await cn.QueryAsync<ConteggioProveTrimestre>(new CommandDefinition(sql,
            new { Dal = dal.Date, AlFine = al.Date.AddDays(1) }, cancellationToken: ct, commandTimeout: 180))).ToList();
    }

    /// <summary>
    /// Ricalcola dettaglio e probabilità proposti per tutte le schede della bozza, con i dati di ArcLab, PT e prove in doppio
    /// (claude/definizione-qualita-matrice-rischi.md §3–4). Con <paramref name="applica"/> copia le proposte anche nel dettaglio
    /// e nella probabilità definitivi; la gravità non si tocca mai.
    /// </summary>
    public async Task<EsitoRicalcoloMatrice> RicalcolaAsync(int idRevisione, bool applica, string? chi, CancellationToken ct = default)
    {
        var rev = await BozzaAsync(idRevisione, ct);
        var s = SoglieMatriceRischi.Predefinite;
        var data = rev.DataRiesame.Date;
        var schede = await SchedeAsync(ct);
        var link = await CollegamentiAsync(ct);
        var metodi = await _pt.MetodiAccreditatiAsync(ct);
        var chiaviMetodo = metodi.GroupBy(m => m.IdMetodo).ToDictionary(g => g.Key, g => MotorePt.ChiaveMetodo(g.First().NomeParametro, g.First().RifBiblio));

        var anno = CalcoliMatriceRischi.AnnoRiferimento(data);
        var conteggi = await ConteggiAsync(new DateTime(anno, 1, 1), CalcoliMatriceRischi.FinePeriodo(data), ct);
        var esterne = await _pt.ProveAsync(new DateTime(1990, 1, 1), true, false, ct);
        var dal3 = data.AddYears(-Math.Max(s.AnniDoppi, s.AnniContaminati));
        var interne = await _pt.ProveAsync(dal3, false, false, ct);
        var doppi = new List<ProvaDoppio>();
        foreach (var t in new[] { TipoDoppio.Micro, TipoDoppio.Chimici, TipoDoppio.Mpn, TipoDoppio.Diluizioni })
            doppi.AddRange(await _doppi.ProveAsync(t, data.AddYears(-s.AnniDoppi), data, ct));

        var voci = await _db.VociMatriceRischi.Where(v => v.IdRevisioneMatriceRischi == idRevisione).ToListAsync(ct);
        var valutazioni = await _db.ValutazioniSchedeRischio.AsNoTracking().Where(v => v.IdRevisioneMatriceRischi == idRevisione)
            .ToDictionaryAsync(v => v.IdSchedaRischioMetodo, ct);
        var senza = new List<string>();
        var automatici = new List<string>();
        var nSchede = 0; var nRighe = 0;
        var adesso = DateTime.UtcNow;
        foreach (var sc in schede)
        {
            var vociScheda = voci.Where(v => v.IdSchedaRischioMetodo == sc.IdSchedaRischioMetodo).ToList();
            if (vociScheda.Count == 0) continue;
            var proposte = new List<PropostaVoceRischio>
            {
                CalcoliMatriceRischi.NcClienti(valutazioni.GetValueOrDefault(sc.IdSchedaRischioMetodo)?.NcClienti ?? 0, data)
            };
            // 06/12/2026: senza collegamenti salvati si usa l'abbinamento automatico (parametro e norma), segnalato nel messaggio.
            var ids = link.GetValueOrDefault(sc.IdSchedaRischioMetodo) ?? new List<int>();
            if (ids.Count == 0)
            {
                ids = CalcoliMatriceRischi.MetodiProposti(sc.Nome, sc.Metodo, metodi.Select(m => (m.IdMetodo, m.NomeParametro, m.RifBiblio))).ToList();
                if (ids.Count > 0) automatici.Add(sc.Nome);
            }
            var chiavi = ids.Select(id => chiaviMetodo.GetValueOrDefault(id)).OfType<string>().ToHashSet();
            if (chiavi.Count == 0) senza.Add(sc.Nome);
            else
            {
                var cont = conteggi.Where(c => chiavi.Contains(MotorePt.ChiaveMetodo(c.NomeParametro, c.RifBiblio))).ToList();
                proposte.Add(CalcoliMatriceRischi.Frequenza(cont, data, s));
                proposte.Add(CalcoliMatriceRischi.AnalisiAnno(cont, data, s));
                proposte.Add(CalcoliMatriceRischi.Circuiti(esterne.Where(p => chiavi.Contains(MotorePt.ChiaveMetodoCopertura(p))).ToList(), data, s));
                proposte.Add(CalcoliMatriceRischi.Doppi(doppi.Where(p => chiavi.Contains(MotorePt.ChiaveMetodo(p.NomeParametro, p.RifBiblio))).ToList(), data, s));
                var c = CalcoliMatriceRischi.Contaminati(interne.Where(p => chiavi.Contains(MotorePt.ChiaveMetodoCopertura(p))).ToList(), data, s);
                proposte.Add(c);
            }
            nSchede++;
            foreach (var v in vociScheda)
            {
                var p = proposte.FirstOrDefault(x => x.Aspetto == v.Aspetto);
                if (p is null) continue;
                v.DettaglioProposto = p.Dettaglio;
                v.ProbabilitaProposta = p.Probabilita;
                v.DatiCalcolatiJson = JsonSerializer.Serialize(p.Dati);
                if (applica) { v.Dettaglio = p.Dettaglio; v.Probabilita = p.Probabilita; }
                v.ModificataDa = T(chi, 255);
                v.DataUltimaModifica = adesso;
                nRighe++;
            }
        }
        rev.DataUltimaModifica = adesso;
        await _db.SaveChangesAsync(ct);
        return new EsitoRicalcoloMatrice(nSchede, nRighe, senza, automatici);
    }
}
