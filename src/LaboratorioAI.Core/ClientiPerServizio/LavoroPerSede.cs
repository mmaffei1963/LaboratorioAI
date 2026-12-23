using LaboratorioAI.Core.Entita;
using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>Un cliente visto da una sua sede: <paramref name="PerSede"/> ha solo i servizi di quella sede, con il consulente della sede.
/// <paramref name="IdInsediamento"/> = 0 e <paramref name="Sede"/> null = «sede non indicata».</summary>
public sealed record ClienteSede(ClienteConServizi Cliente, ClienteConServizi PerSede, int IdInsediamento, SedeCliente? Sede);

/// <summary>Mese di lavorazione di una riga e da dove viene (attività, scelto a mano, ciclo ArcLab).</summary>
public sealed record MeseSede(int? Mese, string? Fonte);

/// <summary>
/// 23/12/2026 — Lavoro per sede (richiesta di Lara Ergascov con Laura Bonci, approvata da Mirko; definizione-clienti-per-servizio.md §12).
/// I consulenti lavorano per insediamento (sede), non per cliente. Motore puro.
/// <list type="bullet">
/// <item>Una riga per cliente + sede + servizio quando la sede è nota da ArcLab (commessa attiva del servizio). I servizi che risultano
/// solo da AZW vanno sull'unica sede del cliente; con più sedi diventano «sede non indicata» (0).</item>
/// <item>Consulente della riga: quello scelto a mano per la sede, poi il responsabile ArcLab dell'ultimo ciclo della sede, poi le
/// commesse AZW del servizio. La Formazione resta all'«Ufficio formazione».</item>
/// <item>Mese: prima la prossima attività da fare, poi il mese scelto a mano (cliente e servizio), poi il ciclo ArcLab da fare;
/// se nessun ciclo è da fare, il mese dell'ultimo ciclo con «(fatturato)».</item>
/// <item>Cicli con l'incarico abbreviato; contatti ArcLab solo se hanno un telefono o un'email.</item>
/// </list>
/// </summary>
public static class LavoroPerSede
{
    public const int SedeNonIndicata = 0;
    public const string TestoSedeNonIndicata = "sede non indicata";

    public const string FonteAttivita = "attività";
    public const string FonteManuale = "scelto a mano";
    public const string FonteArcLab = "ArcLab";
    public const string FonteFatturato = "fatturato";
    public const string FonteDaFatturare = "da fatturare";

    /// <summary>Sedi delle righe di un servizio: quelle con commessa ArcLab attiva; altrimenti l'unica sede, oppure 0.</summary>
    public static IReadOnlyList<int> Sedi(ClienteServizi c, ServizioCliente s)
    {
        var attive = c.Sedi.Select(x => x.IdInsediamento).ToHashSet();
        var arc = (s.SediArcLab?.Keys ?? Enumerable.Empty<int>()).Where(attive.Contains).ToList();
        if (arc.Count > 0) return arc;
        return c.Sedi.Count == 1 ? new[] { c.Sedi[0].IdInsediamento } : new[] { SedeNonIndicata };
    }

    /// <summary>Nome della sede da mostrare (nome, altrimenti comune); 0 = «sede non indicata».</summary>
    public static string NomeSede(SedeCliente? s) =>
        s is null ? TestoSedeNonIndicata : (string.IsNullOrWhiteSpace(s.Nome) ? s.Citta : s.Nome)?.Trim() ?? $"sede {s.IdInsediamento}";

    /// <summary>
    /// Divide il cliente per sede. <paramref name="riferimento"/>(sede, servizio) = consulente di riferimento della sede (scelto a mano
    /// o responsabile ArcLab), null = restano le commesse AZW del servizio. Ordine: sedi per nome, «sede non indicata» in fondo.
    /// </summary>
    public static IReadOnlyList<ClienteSede> Dividi(ClienteConServizi c, Func<int, string, EsecutoreServizio?> riferimento)
    {
        var perSede = new Dictionary<int, List<ServizioCliente>>();
        foreach (var s in c.Servizi)
            foreach (var sede in Sedi(c.Cliente, s))
            {
                var rif = s.Macrocategoria == Macrocategorie.Formazione ? null : riferimento(sede, s.Macrocategoria);
                var ss = s with
                {
                    Esecutori = rif is null ? s.Esecutori : new[] { rif },
                    UltimaAttivitaArcLab = s.SediArcLab is { } d && d.TryGetValue(sede, out var u) ? u : null
                };
                if (!perSede.TryGetValue(sede, out var l)) perSede[sede] = l = new();
                l.Add(ss);
            }
        var sedi = c.Cliente.Sedi.ToDictionary(x => x.IdInsediamento);
        return perSede.Select(x => new ClienteSede(c, c with { Servizi = x.Value }, x.Key, sedi.GetValueOrDefault(x.Key)))
            .OrderBy(x => x.IdInsediamento == SedeNonIndicata)
            .ThenBy(x => NomeSede(x.Sede), StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.IdInsediamento)
            .ToList();
    }

    /// <summary>Mese della riga: attività da fare (la prima), poi scelto a mano, poi ciclo ArcLab da fare, poi ultimo ciclo chiuso.</summary>
    public static MeseSede Mese(IEnumerable<int?> mesiAttivitaDaFare, int? manuale, IEnumerable<(DateTime DataPrevista, StatoCiclo Stato)> cicliAnno)
    {
        var att = mesiAttivitaDaFare.Where(m => m is >= 1 and <= 12).Select(m => m!.Value).ToList();
        if (att.Count > 0) return new MeseSede(att.Min(), FonteAttivita);
        if (manuale is >= 1 and <= 12) return new MeseSede(manuale, FonteManuale);
        var cicli = cicliAnno.ToList();
        var daFare = cicli.Where(x => x.Stato == StatoCiclo.DaFare).OrderBy(x => x.DataPrevista).ToList();
        if (daFare.Count > 0) return new MeseSede(daFare[0].DataPrevista.Month, FonteArcLab);
        var chiusi = cicli.Where(x => x.Stato is StatoCiclo.Fatturato or StatoCiclo.ChiusoDaFatturare).OrderByDescending(x => x.DataPrevista).ToList();
        if (chiusi.Count > 0) return new MeseSede(chiusi[0].DataPrevista.Month, chiusi[0].Stato == StatoCiclo.Fatturato ? FonteFatturato : FonteDaFatturare);
        return new MeseSede(null, null);
    }

    /// <summary>«dicembre (ArcLab)», «settembre (fatturato)»…; vuoto senza mese.</summary>
    public static string Testo(MeseSede m) => m.Mese is int x ? $"{MesiLavorazione.Nome(x)} ({m.Fonte})" : "";

    // ── Incarico abbreviato (cella dei cicli) ──
    private static readonly (Regex Se, Regex? Anche, string Nome)[] Abbreviazioni =
    {
        (R("piano di emergenza"), null, "Piano di emergenza"),
        (R("planimetri"), null, "Planimetrie"),
        (R(@"\bduvri\b"), null, "DUVRI"),
        (R(@"\brspp\b"), null, "RSPP esterno"),
        (R(@"\(dvr\)|valutazione dei rischi"), null, "DVR"),
        (R(@"\bmud\b"), null, "MUD"),
        (R("legionell"), R("gestione"), "Gestione Legionella"),
        (R("legionell"), null, "Documento Legionella"),
        (R("haccp"), R("manuale"), "Manuale HACCP"),
        (R("haccp"), R("gestione"), "Gestione HACCP"),
        (R("privacy"), R("gestione"), "Gestione privacy"),
        (R("privacy"), R("documentazione"), "Documentazione privacy"),
        (R("piscin"), R("manuale"), "Manuale piscine"),
        (R("piscin"), R("gestione"), "Gestione piscine"),
        (R("sicurezza"), R("gestione"), "Gestione sicurezza"),
    };

    private static Regex R(string p) => new(p, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Rischio = R(@"^\s*valutazione\s+(?:del\s+)?rischi?o?\s+(.+)$");
    public const int LunghezzaIncarico = 30;

    /// <summary>Incarico abbreviato: «Gestione sicurezza», «DVR», «Piano di emergenza», «Planimetrie»…; «Rischio rumore» per le
    /// valutazioni; per gli altri i primi 30 caratteri.</summary>
    public static string IncaricoBreve(string? descrizione)
    {
        var d = (descrizione ?? "").Trim();
        if (d.Length == 0) return "incarico senza nome";
        foreach (var (se, anche, nome) in Abbreviazioni)
            if (se.IsMatch(d) && (anche is null || anche.IsMatch(d))) return nome;
        var m = Rischio.Match(d);
        if (m.Success) d = "Rischio " + m.Groups[1].Value.Trim();
        return d.Length <= LunghezzaIncarico ? d : d[..LunghezzaIncarico].TrimEnd() + "…";
    }

    // ── Contatti ArcLab ──
    /// <summary>Il contatto ArcLab si mostra solo se ha un telefono, un cellulare o un'email.</summary>
    public static bool ContattoUtile(string? telefono, string? cellulare, string? email) =>
        !string.IsNullOrWhiteSpace(telefono) || !string.IsNullOrWhiteSpace(cellulare) || !string.IsNullOrWhiteSpace(email);

    public const string SenzaNome = "(senza nome)";

    /// <summary>Nome del contatto; «(senza nome)» se è finto («X X», una lettera, vuoto).</summary>
    public static string NomeContatto(string? nome, string? cognome)
    {
        var tutto = string.Join(' ', new[] { nome, cognome }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()));
        var lettere = tutto.Where(char.IsLetter).Select(char.ToUpperInvariant).ToList();
        return lettere.Count < 2 || lettere.Distinct().Count() == 1 ? SenzaNome : tutto;
    }
}
