using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Qualita;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;

namespace LaboratorioAI.Dati.Qualita;

// Procedure di prova consultabili, fase 1 (07/12/2026). Definizione: docs\definizioni\definizione-qualita-procedure-prova.md.
// Solo il db LaboratorioAI (ArcLab in sola lettura, per l'elenco dei metodi accreditati). Nessuna cancellazione fisica:
// le PP si disattivano, le revisioni vecchie restano in archivio, i collegamenti ai metodi si disattivano.

/// <summary>Una revisione senza il file (per elenchi e selettori).</summary>
public sealed record InfoRevisionePp(
    int IdRevisioneProceduraProva, int IdProceduraProva, int NumeroRevisione, DateTime? DataRevisione, bool Vigente,
    string NomeFile, string? LinkSharePoint, string ImprontaFile, DateTime DataCaricamentoUtc, string? CaricataDa, string? Note);

/// <summary>Riga dell'elenco: la PP, la revisione vigente e i metodi ArcLab collegati.</summary>
public sealed record RigaElencoPp(ProceduraProva Procedura, InfoRevisionePp? Vigente, IReadOnlyList<int> IdMetodi);

/// <summary>Una sezione trovata dalla ricerca.</summary>
public sealed record RisultatoRicercaPp(string Codice, string Parametro, string? Matrice, int NumeroRevisione, int Ordine, string Titolo, string Testo);

/// <summary>Collegamento attivo metodo ArcLab → PP.</summary>
public sealed record CollegamentoPp(int IdMetodo, int IdProceduraProva, string Codice, bool Confermato);

/// <summary>Come si presenta un file caricato rispetto a quello che c'è già.</summary>
public enum SituazioneCaricamentoPp
{
    /// <summary>Codice mai caricato: nasce la PP.</summary>
    NuovaProcedura,
    /// <summary>Revisione più recente della vigente: diventa vigente.</summary>
    NuovaRevisione,
    /// <summary>Stessa revisione, stesso file: si salta.</summary>
    GiaCaricata,
    /// <summary>Stessa revisione, file diverso: si sostituisce solo se richiesto.</summary>
    StessaRevisioneFileDiverso,
    /// <summary>Revisione più vecchia della vigente: va in archivio solo se richiesto.</summary>
    RevisionePiuVecchia,
    /// <summary>Mancano codice o numero di revisione: non si può salvare.</summary>
    NonSalvabile,
}

/// <summary>Le scelte fatte nell'anteprima per un file.</summary>
public sealed record ScelteCaricamentoPp(string? Matrice, string? Reparto, string? LinkSharePoint, bool Sostituisci, bool Archivia);

/// <summary>Esito del salvataggio di un file.</summary>
public sealed record EsitoCaricamentoPp(string? Codice, int? Revisione, SituazioneCaricamentoPp Situazione, bool Salvato, string Messaggio);

public class ServizioProcedureProva
{
    private readonly ContestoLaboratorioAI _db;
    private readonly IRepositoryPt _pt;

    public ServizioProcedureProva(ContestoLaboratorioAI db, IRepositoryPt pt)
    {
        _db = db; _pt = pt;
    }

    private static string? T(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : (s.Trim().Length <= max ? s.Trim() : s.Trim()[..max]);

    private IQueryable<InfoRevisionePp> Info(IQueryable<RevisioneProceduraProva> q) =>
        q.Select(r => new InfoRevisionePp(r.IdRevisioneProceduraProva, r.IdProceduraProva, r.NumeroRevisione, r.DataRevisione, r.Vigente,
            r.NomeFile, r.LinkSharePoint, r.ImprontaFile, r.DataCaricamentoUtc, r.CaricataDa, r.Note));

    /// <summary>Metodi accreditati di ArcLab (una riga per metodo).</summary>
    public async Task<IReadOnlyList<ProvaPt>> MetodiArcLabAsync(CancellationToken ct = default) =>
        (await _pt.MetodiAccreditatiAsync(ct)).GroupBy(m => m.IdMetodo).Select(g => g.First())
            .OrderBy(m => m.NomeParametro).ThenBy(m => m.RifBiblio).ToList();

    // ── Consultazione ────────────────────────────────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<RigaElencoPp>> ElencoAsync(bool ancheDisattivate, CancellationToken ct = default)
    {
        var pp = await _db.ProcedureProva.AsNoTracking().Where(p => ancheDisattivate || p.Attiva).OrderBy(p => p.Codice).ToListAsync(ct);
        var vigenti = (await Info(_db.RevisioniProcedureProva.AsNoTracking().Where(r => r.Vigente)).ToListAsync(ct))
            .ToDictionary(r => r.IdProceduraProva);
        var metodi = (await _db.ProcedureProvaMetodiArcLab.AsNoTracking().Where(m => m.Attivo).ToListAsync(ct))
            .ToLookup(m => m.IdProceduraProva, m => m.IdMetodoArcLab);
        return pp.Select(p => new RigaElencoPp(p, vigenti.GetValueOrDefault(p.IdProceduraProva), metodi[p.IdProceduraProva].ToList())).ToList();
    }

    public Task<ProceduraProva?> ProceduraAsync(string codice, CancellationToken ct = default) =>
        _db.ProcedureProva.AsNoTracking().FirstOrDefaultAsync(p => p.Codice == codice, ct);

    public async Task<IReadOnlyList<InfoRevisionePp>> RevisioniAsync(int idProcedura, CancellationToken ct = default) =>
        await Info(_db.RevisioniProcedureProva.AsNoTracking().Where(r => r.IdProceduraProva == idProcedura)
            .OrderByDescending(r => r.NumeroRevisione)).ToListAsync(ct); // ordinare prima della proiezione (EF)

    /// <summary>Sezioni di una revisione (senza quelle archiviate da una sostituzione, che hanno l'ordine negativo).</summary>
    public async Task<IReadOnlyList<SezionePp>> SezioniAsync(int idRevisione, CancellationToken ct = default) =>
        (await _db.SezioniProcedureProva.AsNoTracking()
            .Where(s => s.IdRevisioneProceduraProva == idRevisione && s.Ordine > 0).OrderBy(s => s.Ordine).ToListAsync(ct))
        .Select(s => new SezionePp(s.Ordine, s.Tipo, s.Titolo, s.Punto, s.Pagina, s.Applicato, s.Testo, s.Html,
            (s.Rimandi ?? "").Split("; ", StringSplitOptions.RemoveEmptyEntries)))
        .ToList();

    public Task<ImmagineProceduraProva?> ImmagineAsync(int idRevisione, int numero, CancellationToken ct = default) =>
        _db.ImmaginiProcedureProva.AsNoTracking().FirstOrDefaultAsync(i => i.IdRevisioneProceduraProva == idRevisione && i.Numero == numero, ct);

    public async Task<(string NomeFile, byte[] Dati)?> FileAsync(int idRevisione, CancellationToken ct = default)
    {
        var r = await _db.RevisioniProcedureProva.AsNoTracking().Where(x => x.IdRevisioneProceduraProva == idRevisione)
            .Select(x => new { x.NomeFile, x.FileDocx }).FirstOrDefaultAsync(ct);
        return r is null ? null : (r.NomeFile, r.FileDocx);
    }

    /// <summary>Cerca una parola nel testo e nei titoli delle sezioni delle revisioni vigenti delle PP attive.</summary>
    public async Task<IReadOnlyList<RisultatoRicercaPp>> CercaAsync(string parola, CancellationToken ct = default)
    {
        var q = parola.Trim();
        if (q.Length < 2) return [];
        return await (from s in _db.SezioniProcedureProva.AsNoTracking()
                      join r in _db.RevisioniProcedureProva on s.IdRevisioneProceduraProva equals r.IdRevisioneProceduraProva
                      join p in _db.ProcedureProva on r.IdProceduraProva equals p.IdProceduraProva
                      where r.Vigente && p.Attiva && s.Ordine > 0 && (s.Testo.Contains(q) || s.Titolo.Contains(q))
                      orderby p.Codice, s.Ordine
                      select new RisultatoRicercaPp(p.Codice, p.Parametro, p.Matrice, r.NumeroRevisione, s.Ordine, s.Titolo, s.Testo))
            .Take(500).ToListAsync(ct);
    }

    // ── Caricamento ──────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Situazione di un file letto rispetto a quello che è già caricato, con la revisione vigente se c'è.</summary>
    public async Task<(SituazioneCaricamentoPp Situazione, InfoRevisionePp? Vigente, ProceduraProva? Procedura)> SituazioneAsync(
        DocumentoPpLetto doc, CancellationToken ct = default)
    {
        var i = doc.Procedura.Intestazione;
        if (i.Codice is null || i.NumeroRevisione is null || i.Parametro is null) return (SituazioneCaricamentoPp.NonSalvabile, null, null);
        var pp = await ProceduraAsync(i.Codice, ct);
        if (pp is null) return (SituazioneCaricamentoPp.NuovaProcedura, null, null);
        var revisioni = await RevisioniAsync(pp.IdProceduraProva, ct);
        var vigente = revisioni.FirstOrDefault(r => r.Vigente);
        var stessa = revisioni.FirstOrDefault(r => r.NumeroRevisione == i.NumeroRevisione);
        if (stessa is not null)
            return (stessa.ImprontaFile == doc.Impronta ? SituazioneCaricamentoPp.GiaCaricata : SituazioneCaricamentoPp.StessaRevisioneFileDiverso, vigente, pp);
        if (vigente is not null && i.NumeroRevisione < vigente.NumeroRevisione) return (SituazioneCaricamentoPp.RevisionePiuVecchia, vigente, pp);
        return (SituazioneCaricamentoPp.NuovaRevisione, vigente, pp);
    }

    /// <summary>
    /// Salva un file letto secondo la sua situazione e le scelte dell'anteprima. Nuova PP o revisione più recente → vigente
    /// (la precedente resta in archivio); stessa revisione e stesso file → saltato; stessa revisione con file diverso → si
    /// sostituisce solo con <see cref="ScelteCaricamentoPp.Sostituisci"/>; revisione più vecchia → in archivio solo con
    /// <see cref="ScelteCaricamentoPp.Archivia"/>.
    /// </summary>
    public async Task<EsitoCaricamentoPp> SalvaAsync(DocumentoPpLetto doc, string nomeFile, byte[] file, ScelteCaricamentoPp scelte,
        string? chi, CancellationToken ct = default)
    {
        var i = doc.Procedura.Intestazione;
        var (situazione, _, _) = await SituazioneAsync(doc, ct);
        EsitoCaricamentoPp Esito(bool salvato, string msg) => new(i.Codice, i.NumeroRevisione, situazione, salvato, msg);

        switch (situazione)
        {
            case SituazioneCaricamentoPp.NonSalvabile:
                return Esito(false, "Non salvato: codice, revisione o parametro non letti nell'intestazione.");
            case SituazioneCaricamentoPp.GiaCaricata:
                return Esito(false, "Saltato: questa revisione è già caricata con lo stesso file.");
            case SituazioneCaricamentoPp.StessaRevisioneFileDiverso when !scelte.Sostituisci:
                return Esito(false, "Non salvato: la revisione c'è già con un file diverso (non hai scelto di sostituirla).");
            case SituazioneCaricamentoPp.RevisionePiuVecchia when !scelte.Archivia:
                return Esito(false, "Non salvato: è più vecchia della revisione vigente (non hai scelto di archiviarla).");
        }

        var adesso = DateTime.UtcNow;
        var messaggio = "";
        var strategia = _db.Database.CreateExecutionStrategy();
        await strategia.ExecuteAsync(async () =>
        {
            _db.ChangeTracker.Clear();
            await using var tx = await _db.Database.BeginTransactionAsync(ct);

            var pp = await _db.ProcedureProva.FirstOrDefaultAsync(p => p.Codice == i.Codice, ct);
            if (pp is null)
            {
                pp = new ProceduraProva { Codice = i.Codice!, DataCreazioneUtc = adesso };
                _db.ProcedureProva.Add(pp);
            }
            var diventaVigente = situazione is SituazioneCaricamentoPp.NuovaProcedura or SituazioneCaricamentoPp.NuovaRevisione;
            if (diventaVigente || situazione == SituazioneCaricamentoPp.StessaRevisioneFileDiverso && await _db.RevisioniProcedureProva
                    .AnyAsync(r => r.IdProceduraProva == pp.IdProceduraProva && r.NumeroRevisione == i.NumeroRevisione && r.Vigente, ct))
            {
                // Dati della PP dall'ultima revisione: parametro e norma dall'intestazione, matrice e reparto dall'anteprima.
                pp.Parametro = T(i.Parametro, 300)!;
                pp.Norma = T(i.Norma, 300);
                pp.Matrice = T(scelte.Matrice, 150);
                pp.Reparto = T(scelte.Reparto, 50);
            }
            pp.DataUltimaModificaUtc = adesso;
            await _db.SaveChangesAsync(ct);

            if (situazione == SituazioneCaricamentoPp.StessaRevisioneFileDiverso)
            {
                var rev = await _db.RevisioniProcedureProva.FirstAsync(r => r.IdProceduraProva == pp.IdProceduraProva && r.NumeroRevisione == i.NumeroRevisione, ct);
                var vecchioFile = rev.NomeFile;
                rev.NomeFile = T(nomeFile, 260)!;
                rev.FileDocx = file;
                rev.ImprontaFile = doc.Impronta;
                rev.DataRevisione = i.DataRevisione?.ToDateTime(TimeOnly.MinValue);
                if (scelte.LinkSharePoint is not null) rev.LinkSharePoint = T(scelte.LinkSharePoint, 1000);
                rev.Note = T($"{rev.Note} File sostituito il {DateTime.Now:dd/MM/yyyy HH:mm} da {chi} (prima: {vecchioFile}).", 1000);
                await SostituisciContenutoAsync(rev.IdRevisioneProceduraProva, doc, ct);
                messaggio = $"Sostituito il file della revisione {i.NumeroRevisione}.";
            }
            else
            {
                if (diventaVigente)
                {
                    // Prima si toglie la vigente (indice univoco filtrato «una sola vigente per PP»), poi si aggiunge la nuova.
                    foreach (var v in await _db.RevisioniProcedureProva.Where(r => r.IdProceduraProva == pp.IdProceduraProva && r.Vigente).ToListAsync(ct))
                        v.Vigente = false;
                    await _db.SaveChangesAsync(ct);
                }
                var rev = new RevisioneProceduraProva
                {
                    IdProceduraProva = pp.IdProceduraProva, NumeroRevisione = i.NumeroRevisione!.Value,
                    DataRevisione = i.DataRevisione?.ToDateTime(TimeOnly.MinValue), Vigente = diventaVigente,
                    NomeFile = T(nomeFile, 260)!, LinkSharePoint = T(scelte.LinkSharePoint, 1000), ImprontaFile = doc.Impronta,
                    FileDocx = file, DataCaricamentoUtc = adesso, CaricataDa = T(chi, 255),
                    Note = diventaVigente ? null : "Caricata in archivio (più vecchia della revisione vigente).",
                };
                _db.RevisioniProcedureProva.Add(rev);
                await _db.SaveChangesAsync(ct);
                await SostituisciContenutoAsync(rev.IdRevisioneProceduraProva, doc, ct);
                messaggio = situazione switch
                {
                    SituazioneCaricamentoPp.NuovaProcedura => $"Nuova PP, revisione {i.NumeroRevisione} vigente.",
                    SituazioneCaricamentoPp.NuovaRevisione => $"Revisione {i.NumeroRevisione} vigente; la precedente resta in archivio.",
                    _ => $"Revisione {i.NumeroRevisione} salvata in archivio.",
                };
            }
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });
        return Esito(true, messaggio);
    }

    // Scrive sezioni e immagini della revisione. Se ce n'erano già (file sostituito), le righe esistenti si riscrivono
    // per ordine/numero e quelle in più si archiviano con l'ordine negativo: nessuna cancellazione fisica.
    private async Task SostituisciContenutoAsync(int idRevisione, DocumentoPpLetto doc, CancellationToken ct)
    {
        var sezioni = await _db.SezioniProcedureProva.Where(s => s.IdRevisioneProceduraProva == idRevisione && s.Ordine > 0).ToDictionaryAsync(s => s.Ordine, ct);
        var nuove = doc.Procedura.Sezioni;
        foreach (var vecchia in sezioni.Values.Where(s => s.Ordine > nuove.Count))
            vecchia.Ordine = -vecchia.IdSezioneProceduraProva;
        foreach (var s in nuove)
        {
            if (!sezioni.TryGetValue(s.Ordine, out var riga))
            {
                riga = new SezioneProceduraProva { IdRevisioneProceduraProva = idRevisione, Ordine = s.Ordine };
                _db.SezioniProcedureProva.Add(riga);
            }
            riga.Tipo = s.Tipo;
            riga.Titolo = T(s.Titolo, 500) ?? "(senza titolo)";
            riga.Punto = T(s.Punto, 30);
            riga.Pagina = s.Pagina;
            riga.Applicato = s.Applicato;
            riga.Testo = s.Testo;
            riga.Html = s.Html;
            riga.Rimandi = T(string.Join("; ", s.Rimandi), 500);
        }

        var immagini = await _db.ImmaginiProcedureProva.Where(x => x.IdRevisioneProceduraProva == idRevisione && x.Numero > 0).ToDictionaryAsync(x => x.Numero, ct);
        foreach (var vecchia in immagini.Values.Where(x => x.Numero > doc.Immagini.Count))
            vecchia.Numero = -vecchia.IdImmagineProceduraProva;
        foreach (var im in doc.Immagini)
        {
            if (!immagini.TryGetValue(im.Numero, out var riga))
            {
                riga = new ImmagineProceduraProva { IdRevisioneProceduraProva = idRevisione, Numero = im.Numero };
                _db.ImmaginiProcedureProva.Add(riga);
            }
            riga.TipoContenuto = T(im.TipoContenuto, 100) ?? "application/octet-stream";
            riga.Dati = im.Dati;
        }
    }

    // ── Dati modificabili della PP ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Matrice, reparto, attiva e link SharePoint della revisione vigente.</summary>
    public async Task AggiornaAsync(int idProcedura, string? matrice, string? reparto, string? linkSharePoint, bool attiva, CancellationToken ct = default)
    {
        var pp = await _db.ProcedureProva.FirstOrDefaultAsync(p => p.IdProceduraProva == idProcedura, ct)
                 ?? throw new InvalidOperationException("Procedura non trovata.");
        pp.Matrice = T(matrice, 150);
        pp.Reparto = T(reparto, 50);
        pp.Attiva = attiva;
        pp.DataUltimaModificaUtc = DateTime.UtcNow;
        var vigente = await _db.RevisioniProcedureProva.FirstOrDefaultAsync(r => r.IdProceduraProva == idProcedura && r.Vigente, ct);
        if (vigente is not null) vigente.LinkSharePoint = T(linkSharePoint, 1000);
        await _db.SaveChangesAsync(ct);
    }

    // ── Collegamento ai metodi ArcLab ────────────────────────────────────────────────────────────────────────────

    /// <summary>Collegamenti attivi, uno per metodo (se per errore ce n'è più d'uno vale il più recente).</summary>
    public async Task<IReadOnlyDictionary<int, CollegamentoPp>> CollegamentiAsync(CancellationToken ct = default)
    {
        var righe = await (from c in _db.ProcedureProvaMetodiArcLab.AsNoTracking()
                           join p in _db.ProcedureProva on c.IdProceduraProva equals p.IdProceduraProva
                           where c.Attivo
                           orderby c.IdProceduraProvaMetodoArcLab descending
                           select new CollegamentoPp(c.IdMetodoArcLab, p.IdProceduraProva, p.Codice, c.Confermato)).ToListAsync(ct);
        return righe.GroupBy(r => r.IdMetodo).ToDictionary(g => g.Key, g => g.First());
    }

    /// <summary>PP attive collegate ai metodi (per i link dalle altre pagine Qualità): IdMetodo → codice PP.</summary>
    public async Task<IReadOnlyDictionary<int, string>> PpPerMetodiAsync(CancellationToken ct = default)
    {
        var attive = (await _db.ProcedureProva.AsNoTracking().Where(p => p.Attiva).Select(p => p.IdProceduraProva).ToListAsync(ct)).ToHashSet();
        return (await CollegamentiAsync(ct)).Values.Where(c => attive.Contains(c.IdProceduraProva)).ToDictionary(c => c.IdMetodo, c => c.Codice);
    }

    /// <summary>
    /// Salva le scelte della pagina dei collegamenti: per ogni metodo la PP scelta (o nessuna). Il collegamento scelto
    /// diventa confermato; gli altri collegamenti attivi dello stesso metodo si disattivano.
    /// </summary>
    public async Task<int> SalvaCollegamentiAsync(IReadOnlyDictionary<int, int?> sceltePerMetodo, string? chi, CancellationToken ct = default)
    {
        var adesso = DateTime.UtcNow;
        var metodi = sceltePerMetodo.Keys.ToList();
        var esistenti = await _db.ProcedureProvaMetodiArcLab.Where(c => metodi.Contains(c.IdMetodoArcLab)).ToListAsync(ct);
        var cambiati = 0;
        foreach (var (idMetodo, idPp) in sceltePerMetodo)
        {
            foreach (var c in esistenti.Where(c => c.IdMetodoArcLab == idMetodo && c.Attivo && c.IdProceduraProva != idPp))
            {
                c.Attivo = false;
                cambiati++;
            }
            if (idPp is not int id) continue;
            var riga = esistenti.FirstOrDefault(c => c.IdMetodoArcLab == idMetodo && c.IdProceduraProva == id);
            if (riga is null)
            {
                riga = new ProceduraProvaMetodoArcLab { IdProceduraProva = id, IdMetodoArcLab = idMetodo, DataCreazioneUtc = adesso };
                _db.ProcedureProvaMetodiArcLab.Add(riga);
            }
            if (!riga.Attivo || !riga.Confermato || riga.IdProceduraProvaMetodoArcLab == 0)
            {
                riga.Attivo = true;
                riga.Confermato = true;
                riga.ConfermatoDa = T(chi, 255);
                riga.DataConfermaUtc = adesso;
                cambiati++;
            }
        }
        await _db.SaveChangesAsync(ct);
        return cambiati;
    }
}
