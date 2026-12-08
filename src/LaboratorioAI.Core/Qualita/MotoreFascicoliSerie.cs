namespace LaboratorioAI.Core.Qualita;

// Fascicoli metodo in serie (08/12/2026, docs/definizioni/definizione-qualita-fascicoli-in-serie.md): periodi per metodo
// (predefinito, 4/6/8/10 anni fino a oggi, date a mano), elenco dei metodi accreditati con PP, ultimo PT e conteggi,
// prove eseguite per operatore nel periodo di ogni metodo. Regole pure, senza accesso ai dati; il fascicolo di ogni metodo
// si calcola con MotoreFascicoloMetodo.

/// <summary>Scelta del periodo di una sezione: anni fino a oggi, oppure date a mano; tutto vuoto = periodo predefinito.</summary>
public record SceltaPeriodo(int? Anni = null, DateTime? Dal = null, DateTime? Al = null)
{
    /// <summary>Nessuna scelta: vale il periodo predefinito.</summary>
    public bool Predefinito => Anni is null && Dal is null && Al is null;

    /// <summary>Valore della tendina: "" (predefinito), "4", "6", "8", "10" o "date".</summary>
    public string Codice => Anni is int a ? a.ToString() : Dal is not null || Al is not null ? "date" : "";
}

/// <summary>Prove eseguite in un giorno da un operatore su una revisione (per sommarle sul periodo di ogni metodo).</summary>
public record ProveEseguiteGiorno
{
    /// <summary>metodo.IdMetodo (revisione).</summary>
    public int IdMetodo { get; init; }
    /// <summary>Organico.IdOrganico.</summary>
    public int IdOperatore { get; init; }
    /// <summary>Cognome e nome.</summary>
    public string? Operatore { get; init; }
    /// <summary>Organico.FineProf.</summary>
    public DateTime? FineServizioOperatore { get; init; }
    /// <summary>Giorno (fine prova o, se manca, inizio).</summary>
    public DateTime Giorno { get; init; }
    /// <summary>Numero di prove.</summary>
    public int N { get; init; }
}

/// <summary>Una riga dell'elenco dei metodi da cui scegliere.</summary>
public record MetodoSerie
{
    /// <summary>Chiave parametro|riferimento.</summary>
    public string Chiave { get; init; } = "";
    /// <summary>Parametro della revisione più recente.</summary>
    public string Parametro { get; init; } = "";
    /// <summary>Codici e riferimento normativo.</summary>
    public string Riferimento { get; init; } = "";
    /// <summary>Tutti gli IdMetodo delle revisioni.</summary>
    public IReadOnlyList<int> IdMetodi { get; init; } = Array.Empty<int>();
    /// <summary>Reparto: quello della PP collegata, altrimenti proposto dal parametro.</summary>
    public string Reparto { get; init; } = "";
    /// <summary>Matrice dal prefisso del parametro («(Acqua)» → Acque); senza prefisso Alimenti.</summary>
    public string Matrice { get; init; } = "";
    /// <summary>Codice della PP collegata.</summary>
    public string? Pp { get; init; }
    /// <summary>Data dell'ultimo PT (di sempre, secondo il tipo scelto).</summary>
    public DateTime? UltimoPt { get; init; }
    /// <summary>L'ultimo PT è esterno (E) o interno (I).</summary>
    public bool? UltimoPtEsterno { get; init; }
    /// <summary>PT nel periodo predefinito.</summary>
    public int Pt { get; init; }
    /// <summary>Prove in doppio (micro, chimici, MPN) nel periodo predefinito.</summary>
    public int Doppi { get; init; }
    /// <summary>Prove di diluizione (χ²) nel periodo predefinito.</summary>
    public int Diluizioni { get; init; }
}

/// <summary>Calcoli dei fascicoli in serie.</summary>
public static class MotoreFascicoliSerie
{
    /// <summary>Anni proposti nelle tendine.</summary>
    public static readonly int[] AnniPossibili = { 4, 6, 8, 10 };

    /// <summary>Periodo degli ultimi <paramref name="anni"/> anni fino a oggi (dal = oggi − anni + 1 giorno), come il Fascicolo metodo.</summary>
    public static PeriodoFascicolo UltimiAnni(int anni, DateTime oggi) => new(oggi.Date.AddYears(-anni).AddDays(1), oggi.Date);

    /// <summary>
    /// Periodo effettivo di una sezione: predefinito se non c'è scelta; anni fino a oggi; date a mano (una data mancante si
    /// prende dal predefinito, date invertite si scambiano).
    /// </summary>
    public static PeriodoFascicolo Periodo(SceltaPeriodo? scelta, PeriodoFascicolo predefinito, DateTime oggi)
    {
        if (scelta is null || scelta.Predefinito) return predefinito;
        if (scelta.Anni is int a && a > 0) return UltimiAnni(a, oggi);
        var d = scelta.Dal?.Date ?? predefinito.Dal;
        var al = scelta.Al?.Date ?? predefinito.Al;
        return d <= al ? new PeriodoFascicolo(d, al) : new PeriodoFascicolo(al, d);
    }

    /// <summary>Scelta dalla tendina («", "4".."10", "date"») e dalle date; valori non validi = predefinito.</summary>
    public static SceltaPeriodo Scelta(string? codice, DateTime? dal, DateTime? al) => codice switch
    {
        "date" when dal is not null || al is not null => new SceltaPeriodo(null, dal?.Date, al?.Date),
        _ when int.TryParse(codice, out var a) && AnniPossibili.Contains(a) => new SceltaPeriodo(a),
        _ => new SceltaPeriodo()
    };

    /// <summary>Periodo che contiene tutti quelli dati (per leggere i dati da ArcLab una volta sola).</summary>
    public static PeriodoFascicolo Unione(IEnumerable<PeriodoFascicolo> periodi)
    {
        var l = periodi.ToList();
        return l.Count == 0 ? new PeriodoFascicolo(DateTime.Today, DateTime.Today) : new PeriodoFascicolo(l.Min(p => p.Dal), l.Max(p => p.Al));
    }

    /// <summary>
    /// Elenco dei metodi accreditati (revisioni unite) con reparto, matrice, PP, ultimo PT di sempre (secondo
    /// <paramref name="esterni"/>) e conteggi nei periodi predefiniti. <paramref name="ppPerChiave"/>: codice e reparto della PP.
    /// </summary>
    public static List<MetodoSerie> Elenco(IEnumerable<ProvaPt> metodiAccreditati, IEnumerable<ProvaPt> pt, IEnumerable<ProvaDoppio> doppi,
        bool? esterni, PeriodoFascicolo periodoPt, PeriodoFascicolo periodoDoppi, PeriodoFascicolo periodoDiluizioni,
        IReadOnlyDictionary<string, (string Codice, string? Reparto)> ppPerChiave)
    {
        var ptPerChiave = pt.Where(p => esterni is null || p.Esterno == esterni)
            .ToLookup(p => MotorePt.ChiaveMetodo(p.NomeParametro, p.RifBiblio));
        var doppiPerChiave = doppi.ToLookup(p => MotorePt.ChiaveMetodo(p.NomeParametro, p.RifBiblio));
        return metodiAccreditati.GroupBy(m => MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio))
            .Select(g =>
            {
                var revisioni = g.GroupBy(m => m.IdMetodo).Select(x => x.First()).ToList();
                var recente = revisioni.OrderByDescending(m => m.DataRevisione ?? DateTime.MinValue).ThenByDescending(m => m.IdMetodo).First();
                var codici = string.Join(" / ", revisioni.OrderBy(m => m.DataRevisione ?? DateTime.MinValue).Select(m => m.CodMetodo?.Trim())
                    .Where(c => !string.IsNullOrEmpty(c)).Distinct());
                var ptK = ptPerChiave[g.Key].Where(p => p.Data is not null).ToList();
                var ultimo = ptK.OrderByDescending(p => p.Data).ThenByDescending(p => p.IdQm).FirstOrDefault();
                var dK = doppiPerChiave[g.Key].ToList();
                ppPerChiave.TryGetValue(g.Key, out var pp);
                var parametro = recente.NomeParametro?.Trim() ?? "";
                return new MetodoSerie
                {
                    Chiave = g.Key,
                    Parametro = parametro,
                    Riferimento = string.Join(" · ", new[] { codici, MotoreFascicoloOperatore.SenzaLink(recente.RifBiblio) }.Where(x => !string.IsNullOrEmpty(x))),
                    IdMetodi = revisioni.Select(m => m.IdMetodo).OrderBy(x => x).ToList(),
                    Reparto = string.IsNullOrWhiteSpace(pp.Reparto) ? MotoreProcedureProva.RepartoProposto(parametro) : pp.Reparto!,
                    Matrice = MotoreProcedureProva.MatriceMetodo(parametro) ?? "Alimenti",
                    Pp = pp.Codice,
                    UltimoPt = ultimo?.Data,
                    UltimoPtEsterno = ultimo?.Esterno,
                    Pt = ptK.Count(p => periodoPt.Contiene(p.Data)),
                    Doppi = dK.Count(p => p.Tipo != TipoDoppio.Diluizioni && periodoDoppi.Contiene(p.Data)),
                    Diluizioni = dK.Count(p => p.Tipo == TipoDoppio.Diluizioni && periodoDiluizioni.Contiene(p.Data))
                };
            })
            .OrderBy(m => m.Parametro, StringComparer.CurrentCultureIgnoreCase).ThenBy(m => m.Riferimento, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>Prove eseguite per operatore sulle revisioni <paramref name="idMetodi"/> nel periodo (somma dei giorni).</summary>
    public static List<ProveEseguiteOperatore> ProveEseguite(IEnumerable<ProveEseguiteGiorno> giorni, IReadOnlyCollection<int> idMetodi, PeriodoFascicolo periodo) =>
        giorni.Where(g => idMetodi.Contains(g.IdMetodo) && periodo.Contiene(g.Giorno))
            .GroupBy(g => g.IdOperatore)
            .Select(g => new ProveEseguiteOperatore
            {
                IdOperatore = g.Key, Operatore = g.First().Operatore, FineServizioOperatore = g.First().FineServizioOperatore, N = g.Sum(x => x.N)
            })
            .ToList();
}
