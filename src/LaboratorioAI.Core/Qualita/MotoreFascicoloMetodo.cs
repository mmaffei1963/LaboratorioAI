namespace LaboratorioAI.Core.Qualita;

// Fascicolo metodo (08/12/2026, docs/definizioni/definizione-qualita-fascicolo-metodo.md): gemello del fascicolo operatore.
// Scelto un metodo accreditato (revisioni unite con MotorePt.ChiaveMetodo), tutta la sua storia di controllo qualità:
// PT esterni e interni, prove in doppio, χ² delle diluizioni, con un periodo per sezione. Regole pure, senza accesso ai dati;
// esiti, conti e classe sono quelli del fascicolo operatore (MotoreFascicoloOperatore, MotorePt.Classe senza recupero).

/// <summary>Periodo di una sezione del fascicolo (estremi compresi, per giorno).</summary>
public record PeriodoFascicolo(DateTime Dal, DateTime Al)
{
    /// <summary>Vero se la data cade nel periodo (dal 00:00 a fine giornata di «al»).</summary>
    public bool Contiene(DateTime? d) => d is DateTime x && x >= Dal.Date && x < Al.Date.AddDays(1);

    /// <summary>«dal gg/mm/aaaa al gg/mm/aaaa».</summary>
    public string Descrizione => $"dal {Dal:dd/MM/yyyy} al {Al:dd/MM/yyyy}";
}

/// <summary>Prove eseguite in ArcLab da un operatore sulle revisioni di un metodo (operatore di fine prova).</summary>
public record ProveEseguiteOperatore
{
    /// <summary>Organico.IdOrganico.</summary>
    public int IdOperatore { get; init; }
    /// <summary>Cognome e nome.</summary>
    public string? Operatore { get; init; }
    /// <summary>Organico.FineProf.</summary>
    public DateTime? FineServizioOperatore { get; init; }
    /// <summary>Numero di prove eseguite.</summary>
    public int N { get; init; }
}

/// <summary>Una riga della ripartizione per operatore.</summary>
public record OperatoreFascicoloMetodo
{
    /// <summary>Organico.IdOrganico.</summary>
    public int IdOperatore { get; init; }
    /// <summary>Cognome e nome.</summary>
    public string Nome { get; init; } = "";
    /// <summary>Senza fine servizio (o con fine futura).</summary>
    public bool InServizio { get; init; }
    /// <summary>Prove eseguite sul metodo nel periodo unico.</summary>
    public int ProveEseguite { get; init; }
    /// <summary>PT esterni dell'operatore.</summary>
    public ContiFascicolo PtEsterni { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>PT interni dell'operatore.</summary>
    public ContiFascicolo PtInterni { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>PT (esterni + interni secondo il filtro).</summary>
    public ContiFascicolo Pt { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>Prove in doppio (micro, chimici, MPN).</summary>
    public ContiFascicolo Doppi { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>χ² delle diluizioni.</summary>
    public ContiFascicolo Diluizioni { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>Almeno un esito fuori / insoddisfacente.</summary>
    public bool HaNc => Pt.Fuori + Doppi.Fuori + Diluizioni.Fuori > 0;
    /// <summary>Prove eseguite sul metodo ma nessun controllo.</summary>
    public bool SenzaControlli => Pt.Totale + Doppi.Totale + Diluizioni.Totale == 0;
}

/// <summary>Carta di controllo di una revisione (i limiti stanno sulla revisione ArcLab).</summary>
public record CartaFascicoloMetodo(TipoDoppio Tipo, int IdMetodo, string Revisione, IReadOnlyList<ProvaDoppio> Punti);

/// <summary>Il fascicolo di un metodo.</summary>
public record FascicoloMetodo
{
    /// <summary>Chiave parametro|riferimento (MotorePt.ChiaveMetodo).</summary>
    public string Chiave { get; init; } = "";
    /// <summary>Parametro della revisione più recente.</summary>
    public string Parametro { get; init; } = "";
    /// <summary>Riferimento normativo senza i collegamenti di Access.</summary>
    public string Riferimento { get; init; } = "";
    /// <summary>Revisioni ArcLab del metodo (dalla più vecchia), con descrizione.</summary>
    public IReadOnlyList<(int IdMetodo, string Descrizione)> Revisioni { get; init; } = Array.Empty<(int, string)>();
    /// <summary>Tutti gli IdMetodo delle revisioni (per i link a Prove in doppio).</summary>
    public IReadOnlyList<int> IdMetodi { get; init; } = Array.Empty<int>();

    /// <summary>PT esterni nel periodo PT.</summary>
    public ContiFascicolo PtEsterni { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>PT interni nel periodo PT.</summary>
    public ContiFascicolo PtInterni { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>PT secondo il filtro.</summary>
    public ContiFascicolo Pt { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>PT OK dopo l'ultimo insoddisfacente (informazione: la classe non si recupera).</summary>
    public int OkDopoUltimoFail { get; init; }
    /// <summary>Metodo qualitativo (Tipo metodo di ArcLab), 08/12/2026.</summary>
    public bool Qualitativo { get; init; }
    /// <summary>Solo nei qualitativi: VP, FN, VN, FP, sensibilità e specificità sui PT del fascicolo (periodo, tipo, operatore).</summary>
    public ContiQualitativo? Qualitativi { get; init; }
    /// <summary>Prove in doppio (micro, chimici, MPN) nel periodo delle prove in doppio.</summary>
    public ContiFascicolo Doppi { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>Prove in doppio per tipo, con gli IdMetodo coinvolti.</summary>
    public IReadOnlyList<DoppiPerTipo> DoppiPerTipo { get; init; } = Array.Empty<DoppiPerTipo>();
    /// <summary>χ² delle diluizioni nel loro periodo.</summary>
    public ContiFascicolo Diluizioni { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>IdMetodo delle prove di diluizione.</summary>
    public IReadOnlyList<int> IdMetodiDiluizioni { get; init; } = Array.Empty<int>();

    /// <summary>PT del periodo (per data).</summary>
    public IReadOnlyList<ProvaPt> ProvePt { get; init; } = Array.Empty<ProvaPt>();
    /// <summary>Prove in doppio del periodo (per tipo e data).</summary>
    public IReadOnlyList<ProvaDoppio> ProveDoppi { get; init; } = Array.Empty<ProvaDoppio>();
    /// <summary>Prove di diluizione del periodo (per data).</summary>
    public IReadOnlyList<ProvaDoppio> ProveDiluizioni { get; init; } = Array.Empty<ProvaDoppio>();
    /// <summary>Carte di controllo: una per tipo e revisione con punti.</summary>
    public IReadOnlyList<CartaFascicoloMetodo> Carte { get; init; } = Array.Empty<CartaFascicoloMetodo>();

    /// <summary>Ripartizione per operatore (solo quello scelto, se c'è).</summary>
    public IReadOnlyList<OperatoreFascicoloMetodo> Operatori { get; init; } = Array.Empty<OperatoreFascicoloMetodo>();
    /// <summary>Tutti gli operatori con dati sul metodo, per il filtro.</summary>
    public IReadOnlyList<OperatoreFascicoloMetodo> OperatoriDisponibili { get; init; } = Array.Empty<OperatoreFascicoloMetodo>();
}

/// <summary>Calcoli del fascicolo metodo.</summary>
public static class MotoreFascicoloMetodo
{
    /// <summary>Chiave del metodo accreditato a cui appartiene l'IdMetodo (link dalle altre pagine); null se non è tra gli accreditati.</summary>
    public static string? ChiaveDaIdMetodo(int idMetodo, IEnumerable<ProvaPt> metodiAccreditati) =>
        metodiAccreditati.Where(m => m.IdMetodo == idMetodo).Select(m => MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio)).FirstOrDefault();

    /// <summary>«M 703 rev. 4 del 12/03/2023».</summary>
    public static string DescrizioneRevisione(ProvaPt m) =>
        string.Join(" ", new[]
        {
            m.CodMetodo?.Trim(),
            string.IsNullOrWhiteSpace(m.CodiceRevisione) ? null : "rev. " + m.CodiceRevisione!.Trim(),
            m.DataRevisione is DateTime d ? $"del {d:dd/MM/yyyy}" : null
        }.Where(x => !string.IsNullOrEmpty(x))) is { Length: > 0 } s ? s : $"metodo {m.IdMetodo}";

    /// <summary>
    /// Calcola il fascicolo del metodo <paramref name="chiave"/>; null se la chiave non è tra i metodi accreditati.
    /// PT, prove in doppio e diluizioni possono essere di tutti i metodi e periodi: qui si filtrano per chiave, per il
    /// periodo della sezione, per tipo di PT (<paramref name="esterni"/>: true/false/null = tutti) e per l'operatore scelto.
    /// La ripartizione per operatore non comprende gli operatori in <paramref name="esclusiNormalizzati"/>
    /// (impostazione Qualita.PT.OperatoriEsclusi); i totali del metodo invece contano tutte le prove.
    /// </summary>
    public static FascicoloMetodo? Calcola(string chiave, PeriodoFascicolo periodoPt, PeriodoFascicolo periodoDoppi, PeriodoFascicolo periodoDiluizioni,
        bool? esterni, int? idOperatore, IEnumerable<ProvaPt> metodiAccreditati, IEnumerable<ProvaPt> pt, IEnumerable<ProvaDoppio> doppi,
        IEnumerable<ProveEseguiteOperatore> eseguite, DateTime oggi, ISet<string> esclusiNormalizzati)
    {
        var revisioni = metodiAccreditati.Where(m => MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio) == chiave)
            .GroupBy(m => m.IdMetodo).Select(g => g.First())
            .OrderBy(m => m.DataRevisione ?? DateTime.MinValue).ThenBy(m => m.IdMetodo).ToList();
        if (revisioni.Count == 0) return null;
        var recente = revisioni[^1];
        bool DelMetodo(string? parametro, string? rif) => MotorePt.ChiaveMetodo(parametro, rif) == chiave;

        // Tutte le prove del metodo nei periodi (anche di altri operatori: servono per la ripartizione e per il filtro).
        var ptMetodo = pt.Where(p => DelMetodo(p.NomeParametro, p.RifBiblio) && periodoPt.Contiene(p.Data) && (esterni is null || p.Esterno == esterni))
            .OrderBy(p => p.Data).ThenBy(p => p.IdQm).ToList();
        var ripMetodo = doppi.Where(p => p.Tipo != TipoDoppio.Diluizioni && DelMetodo(p.NomeParametro, p.RifBiblio) && periodoDoppi.Contiene(p.Data))
            .OrderBy(p => p.Tipo).ThenBy(p => p.Data).ThenBy(p => p.IdProva).ToList();
        var dilMetodo = doppi.Where(p => p.Tipo == TipoDoppio.Diluizioni && DelMetodo(p.NomeParametro, p.RifBiblio) && periodoDiluizioni.Contiene(p.Data))
            .OrderBy(p => p.Data).ThenBy(p => p.IdProva).ToList();
        var esecuzioni = eseguite.Where(e => e.N > 0).ToList();

        // Ripartizione per operatore su tutti gli operatori con dati.
        var nomi = new Dictionary<int, (string Nome, DateTime? Fine)>();
        void Aggiungi(int? id, string? nome, DateTime? fine)
        {
            if (id is int i && !nomi.ContainsKey(i)) nomi[i] = (nome?.Trim() ?? "", fine);
        }
        foreach (var e in esecuzioni) Aggiungi(e.IdOperatore, e.Operatore, e.FineServizioOperatore);
        foreach (var p in ptMetodo) Aggiungi(p.IdOperatore, p.Operatore, p.FineServizioOperatore);
        foreach (var p in ripMetodo.Concat(dilMetodo)) Aggiungi(p.IdOperatore, p.Operatore, p.FineServizioOperatore);

        var disponibili = nomi.Where(n => !esclusiNormalizzati.Contains(MotoreFascicoloOperatore.NormalizzaNome(n.Value.Nome)))
            .Select(n =>
            {
                var ptOp = ptMetodo.Where(p => p.IdOperatore == n.Key).ToList();
                return new OperatoreFascicoloMetodo
                {
                    IdOperatore = n.Key,
                    Nome = n.Value.Nome,
                    InServizio = n.Value.Fine is null || n.Value.Fine > oggi,
                    ProveEseguite = esecuzioni.Where(e => e.IdOperatore == n.Key).Sum(e => e.N),
                    PtEsterni = ContiFascicolo.Da(ptOp.Where(p => p.Esterno).Select(MotoreFascicoloOperatore.EsitoDiPt)),
                    PtInterni = ContiFascicolo.Da(ptOp.Where(p => !p.Esterno).Select(MotoreFascicoloOperatore.EsitoDiPt)),
                    Pt = ContiFascicolo.Da(ptOp.Select(MotoreFascicoloOperatore.EsitoDiPt)),
                    Doppi = ContiFascicolo.Da(ripMetodo.Where(p => p.IdOperatore == n.Key).Select(MotoreFascicoloOperatore.EsitoDiDoppio)),
                    Diluizioni = ContiFascicolo.Da(dilMetodo.Where(p => p.IdOperatore == n.Key).Select(MotoreFascicoloOperatore.EsitoDiDoppio))
                };
            })
            .OrderByDescending(o => o.HaNc).ThenBy(o => o.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();

        // Con un operatore scelto tutte le sezioni sono sue.
        bool DellOperatore(int? id) => idOperatore is null || id == idOperatore;
        var provePt = ptMetodo.Where(p => DellOperatore(p.IdOperatore)).ToList();
        var rip = ripMetodo.Where(p => DellOperatore(p.IdOperatore)).ToList();
        var dil = dilMetodo.Where(p => DellOperatore(p.IdOperatore)).ToList();

        var descrizioni = revisioni.ToDictionary(m => m.IdMetodo, DescrizioneRevisione);
        var carte = rip.Concat(dil).Where(p => p.ValoreCarta is not null)
            .GroupBy(p => (p.Tipo, p.IdMetodo))
            .OrderBy(g => g.Key.Tipo).ThenBy(g => revisioni.FindIndex(m => m.IdMetodo == g.Key.IdMetodo))
            .Select(g => new CartaFascicoloMetodo(g.Key.Tipo, g.Key.IdMetodo, descrizioni.GetValueOrDefault(g.Key.IdMetodo) ?? $"metodo {g.Key.IdMetodo}",
                g.OrderBy(p => p.Data).ThenBy(p => p.IdProva).ToList()))
            .ToList();

        var codici = string.Join(" / ", revisioni.Select(m => m.CodMetodo?.Trim()).Where(c => !string.IsNullOrEmpty(c)).Distinct());
        return new FascicoloMetodo
        {
            Chiave = chiave,
            Parametro = recente.NomeParametro?.Trim() ?? "",
            Riferimento = string.Join(" · ", new[] { codici, MotoreFascicoloOperatore.SenzaLink(recente.RifBiblio) }.Where(x => !string.IsNullOrEmpty(x))),
            Revisioni = revisioni.Select(m => (m.IdMetodo, descrizioni[m.IdMetodo])).ToList(),
            IdMetodi = revisioni.Select(m => m.IdMetodo).ToList(),
            PtEsterni = ContiFascicolo.Da(provePt.Where(p => p.Esterno).Select(MotoreFascicoloOperatore.EsitoDiPt)),
            PtInterni = ContiFascicolo.Da(provePt.Where(p => !p.Esterno).Select(MotoreFascicoloOperatore.EsitoDiPt)),
            Pt = ContiFascicolo.Da(provePt.Select(MotoreFascicoloOperatore.EsitoDiPt)),
            OkDopoUltimoFail = MotoreFascicoloOperatore.OkDopoUltimoFail(provePt),
            Qualitativo = revisioni.Any(m => m.Qualitativo),
            Qualitativi = revisioni.Any(m => m.Qualitativo) ? MotoreQualitativi.Calcola(provePt) : null,
            Doppi = ContiFascicolo.Da(rip.Select(MotoreFascicoloOperatore.EsitoDiDoppio)),
            DoppiPerTipo = rip.GroupBy(p => p.Tipo).OrderBy(g => g.Key)
                .Select(g => new DoppiPerTipo(g.Key, ContiFascicolo.Da(g.Select(MotoreFascicoloOperatore.EsitoDiDoppio)),
                    g.Select(p => p.IdMetodo).Distinct().OrderBy(x => x).ToList()))
                .ToList(),
            Diluizioni = ContiFascicolo.Da(dil.Select(MotoreFascicoloOperatore.EsitoDiDoppio)),
            IdMetodiDiluizioni = dil.Select(p => p.IdMetodo).Distinct().OrderBy(x => x).ToList(),
            ProvePt = provePt,
            ProveDoppi = rip,
            ProveDiluizioni = dil,
            Carte = carte,
            Operatori = disponibili.Where(o => DellOperatore(o.IdOperatore)).ToList(),
            OperatoriDisponibili = disponibili.OrderBy(o => o.Nome, StringComparer.CurrentCultureIgnoreCase).ToList()
        };
    }
}
