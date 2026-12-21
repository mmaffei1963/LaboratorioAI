using LaboratorioAI.Core.Repository;
using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Dati.LaboratorioAI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LaboratorioAI.Web.Servizi;

/// <summary>
/// 21/12/2026 (definizione-ricerca-controlli-parametri.md): indice di ricerca dei controlli ArcLab attivi, con parametri,
/// metodi, matrici, uso degli ultimi 2 anni (ArcLab, sola lettura) più titolo per il cliente e glossario dei parametri
/// (LaboratorioAI). Tenuto in memoria 10 minuti. Usato da Preventivi, Preventivi consulenza e Proposta controlli.
/// </summary>
public class ServizioRicercaControlli
{
    private const string ChiaveCache = "ricerca-controlli:indice";
    private static readonly TimeSpan Durata = TimeSpan.FromMinutes(10);
    private static readonly SemaphoreSlim Blocco = new(1, 1);

    private readonly IRepositoryControlli _arclab;
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IMemoryCache _cache;

    public ServizioRicercaControlli(IRepositoryControlli arclab, ContestoLaboratorioAI ctx, IMemoryCache cache)
    {
        _arclab = arclab; _ctx = ctx; _cache = cache;
    }

    public async Task<RicercaControlli> IndiceAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(ChiaveCache, out RicercaControlli? indice) && indice is not null) return indice;
        await Blocco.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(ChiaveCache, out indice) && indice is not null) return indice;
            indice = await CostruisciAsync(ct);
            _cache.Set(ChiaveCache, indice, Durata);
            return indice;
        }
        finally { Blocco.Release(); }
    }

    private async Task<RicercaControlli> CostruisciAsync(CancellationToken ct)
    {
        var d = await _arclab.DatiIndiceRicercaAsync(ct);

        var titoli = (await _ctx.TitoliPerCliente.AsNoTracking().Where(t => t.Attivo).ToListAsync(ct))
            .Select(t => (t.IdControlloArcLab, Titolo: t.TitoloCheVaAlCliente()))
            .Where(t => !string.IsNullOrWhiteSpace(t.Titolo))
            .GroupBy(t => t.IdControlloArcLab).ToDictionary(g => g.Key, g => g.First().Titolo);
        var glossario = (await _ctx.GlossarioParametri.AsNoTracking().Where(g => g.Attivo)
                .Select(g => new { g.IdParametroArcLab, g.NomeCliente }).ToListAsync(ct))
            .Where(g => !string.IsNullOrWhiteSpace(g.NomeCliente))
            .GroupBy(g => g.IdParametroArcLab).ToDictionary(g => g.Key, g => g.Select(x => x.NomeCliente.Trim()).Distinct().ToList());

        var righe = d.Righe.ToLookup(r => r.IdControllo);
        var matrici = d.Matrici.ToLookup(m => m.IdControllo, m => m.Matrice);

        var controlli = d.Controlli.Select(c =>
        {
            var parametri = new List<string>();
            var metodi = new List<string>();
            foreach (var r in righe[c.IdControllo])
            {
                Aggiungi(parametri, r.NomeParametro);
                Aggiungi(parametri, r.DenominazioneRiga);
                if (r.IdParametro is int ip && glossario.TryGetValue(ip, out var nomi)) nomi.ForEach(n => Aggiungi(parametri, n));
                Aggiungi(metodi, r.RifMetodo); Aggiungi(metodi, r.RifBiblio); Aggiungi(metodi, r.Acronimo);
            }
            return new ControlloDaCercare(c.IdControllo, (c.Controllo ?? "").Trim(), titoli.GetValueOrDefault(c.IdControllo),
                matrici[c.IdControllo].Distinct(StringComparer.OrdinalIgnoreCase).ToList(), parametri, metodi,
                d.UsoDueAnni.GetValueOrDefault(c.IdControllo));
        });
        return new RicercaControlli(controlli);
    }

    private static void Aggiungi(List<string> lista, string? testo)
    {
        if (string.IsNullOrWhiteSpace(testo)) return;
        var t = System.Text.RegularExpressions.Regex.Replace(testo, @"\s+", " ").Trim();   // niente a capo nei nomi
        if (!lista.Contains(t, StringComparer.OrdinalIgnoreCase)) lista.Add(t);
    }

    /// <summary>Risultati pronti per la pagina (JSON).</summary>
    public async Task<object> CercaAsync(string? q, int massimo, CancellationToken ct)
    {
        var indice = await IndiceAsync(ct);
        return indice.Cerca(q, massimo).Select(t => new
        {
            id = t.Controllo.IdControllo,
            controllo = t.Controllo.Titolo,
            titoloCliente = t.Controllo.TitoloCliente,
            matrici = t.Controllo.Matrici.Take(2).ToList(),
            altreMatrici = Math.Max(0, t.Controllo.Matrici.Count - 2),
            parametri = t.ParametriTrovati.Select(p => new { testo = p.Testo, tratti = p.Tratti.Select(x => new[] { x.Inizio, x.Lunghezza }) }),
            uso = t.Controllo.UsoDueAnni
        }).ToList();
    }
}
