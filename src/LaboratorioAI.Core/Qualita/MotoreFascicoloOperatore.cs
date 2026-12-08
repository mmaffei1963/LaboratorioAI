using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.Qualita;

// Fascicolo operatore – sezione Qualità (07/12/2026). Definizione: docs/definizioni/definizione-qualita-fascicolo-operatore.md.
// Per un operatore e un periodo: PT esterni e interni, prove in doppio (micro, chimici, MPN) e χ² delle diluizioni sui soli
// metodi accreditati con procedura attiva, raggruppati per «parametro|riferimento normativo» (MotorePt.ChiaveMetodo).
// Regole pure, senza accesso ai dati.

/// <summary>Prove eseguite da un operatore su un metodo nel periodo (ArcLab: prove.OperatoreFine → mansione → Organico).</summary>
public record ProveEseguiteMetodo
{
    public int IdMetodo { get; init; }
    public string? NomeParametro { get; init; }
    public string? RifBiblio { get; init; }
    public int N { get; init; }
}

/// <summary>Esito di un controllo nel fascicolo: PT (OK/WARN/FAIL) e prove in doppio (entro/attenzione/fuori) sulla stessa scala.</summary>
public enum EsitoControllo { Ok, Attenzione, Fuori, NonValutabile }

/// <summary>Conteggi di una sezione: prove, esiti e classe A/B/C (regole di <see cref="MotorePt.Classe"/>).</summary>
public record ContiFascicolo(int Totale, int Ok, int Attenzione, int Fuori, int NonValutabili)
{
    public static readonly ContiFascicolo Vuoto = new(0, 0, 0, 0, 0);
    public int Valutabili => Ok + Attenzione + Fuori;
    public ContiPt Conti => new(Valutabili, Ok, Attenzione, Fuori);
    public string Classe => MotorePt.Classe(Conti);

    public static ContiFascicolo Da(IEnumerable<EsitoControllo> esiti)
    {
        var l = esiti.ToList();
        return new(l.Count, l.Count(e => e == EsitoControllo.Ok), l.Count(e => e == EsitoControllo.Attenzione),
            l.Count(e => e == EsitoControllo.Fuori), l.Count(e => e == EsitoControllo.NonValutabile));
    }
}

/// <summary>Prove in doppio di un tipo su un metodo, con gli IdMetodo ArcLab da passare al dettaglio di /Qualita/Doppi.</summary>
public record DoppiPerTipo(TipoDoppio Tipo, ContiFascicolo Conti, IReadOnlyList<int> IdMetodi);

/// <summary>Una riga della tabella per metodo (revisioni dello stesso metodo unite).</summary>
public record RigaFascicolo
{
    public string Chiave { get; init; } = "";
    /// <summary>Solo metodi qualitativi con PT dell'operatore: VP, FN, VN, FP, sensibilità e specificità (08/12/2026).</summary>
    public ContiQualitativo? Qualitativi { get; init; }
    public string Parametro { get; init; } = "";
    public string Metodo { get; init; } = "";
    public int ProveEseguite { get; init; }
    public ContiFascicolo PtEsterni { get; init; } = ContiFascicolo.Vuoto;
    public ContiFascicolo PtInterni { get; init; } = ContiFascicolo.Vuoto;
    public ContiFascicolo Pt { get; init; } = ContiFascicolo.Vuoto;
    /// <summary>PT OK dopo l'ultimo FAIL del periodo (informazione; la classe non si «recupera»).</summary>
    public int OkDopoUltimoFail { get; init; }
    /// <summary>Prove in doppio micro + chimici + MPN.</summary>
    public ContiFascicolo Doppi { get; init; } = ContiFascicolo.Vuoto;
    public IReadOnlyList<DoppiPerTipo> DoppiPerTipo { get; init; } = Array.Empty<DoppiPerTipo>();
    public ContiFascicolo Diluizioni { get; init; } = ContiFascicolo.Vuoto;
    public IReadOnlyList<int> IdMetodiDiluizioni { get; init; } = Array.Empty<int>();

    /// <summary>Ha lavorato sul metodo ma nel periodo non ha nessun controllo (PT, doppi, χ²).</summary>
    public bool SenzaControlli => Pt.Totale + Doppi.Totale + Diluizioni.Totale == 0;
    public bool HaNc => Pt.Fuori + Doppi.Fuori + Diluizioni.Fuori > 0;
}

/// <summary>Fascicolo di un operatore nel periodo.</summary>
public record FascicoloOperatore
{
    public ContiFascicolo PtEsterni { get; init; } = ContiFascicolo.Vuoto;
    public ContiFascicolo PtInterni { get; init; } = ContiFascicolo.Vuoto;
    public ContiFascicolo Pt { get; init; } = ContiFascicolo.Vuoto;
    public ContiFascicolo Doppi { get; init; } = ContiFascicolo.Vuoto;
    public ContiFascicolo Diluizioni { get; init; } = ContiFascicolo.Vuoto;
    public IReadOnlyList<RigaFascicolo> Righe { get; init; } = Array.Empty<RigaFascicolo>();
    /// <summary>PT del periodo (già filtrati), per il dettaglio nella pagina.</summary>
    public IReadOnlyList<ProvaPt> ProvePt { get; init; } = Array.Empty<ProvaPt>();
    /// <summary>Prove in doppio e χ² fuori limite o in attenzione (foglio Excel «Doppi NC»).</summary>
    public IReadOnlyList<ProvaDoppio> DoppiNc { get; init; } = Array.Empty<ProvaDoppio>();
}

public static class MotoreFascicoloOperatore
{
    /// <summary>
    /// Esito di un PT: prima lo z-score (OK |z| ≤ 2, attenzione 2 &lt; |z| &lt; 3, fuori |z| ≥ 3; nei qualitativi z = ±4 è un
    /// falso negativo/positivo). Solo se lo z manca e il metodo è qualitativo (esterno o interno): trovato diverso da atteso =
    /// insoddisfacente, uguale = OK. Un quantitativo senza z non è valutabile (decisione di Mirko, 08/12/2026; prima la regola
    /// trovato ≠ atteso valeva per tutti i PT interni, anche quantitativi).
    /// </summary>
    public static EsitoControllo EsitoDiPt(ProvaPt p)
    {
        if (p.Z is double z) return MotorePt.Esito(z) switch { EsitoPt.Ok => EsitoControllo.Ok, EsitoPt.Warn => EsitoControllo.Attenzione, _ => EsitoControllo.Fuori };
        if (p.Qualitativo && p.Trovato is double t && p.Atteso is double a) return Math.Abs(t - a) > 1e-9 ? EsitoControllo.Fuori : EsitoControllo.Ok;
        return EsitoControllo.NonValutabile;
    }

    public static EsitoControllo EsitoDiDoppio(ProvaDoppio p) => p.Esito switch
    {
        EsitoDoppio.Entro => EsitoControllo.Ok,
        EsitoDoppio.Attenzione => EsitoControllo.Attenzione,
        EsitoDoppio.Fuori => EsitoControllo.Fuori,
        _ => EsitoControllo.NonValutabile
    };

    /// <summary>Riferimento normativo senza i collegamenti di Access («#percorso#») e con gli spazi compattati.</summary>
    public static string SenzaLink(string? s) =>
        Regex.Replace(Regex.Replace(s ?? "", "#[^#]*#", " "), @"\s+", " ").Trim();

    /// <summary>Nome confrontabile (minuscole, spazi singoli), come per l'impostazione Qualita.PT.OperatoriEsclusi.</summary>
    public static string NormalizzaNome(string? s) =>
        string.Join(' ', (s ?? "").ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>In servizio: senza fine servizio (o con fine futura) e non tra gli esclusi.</summary>
    public static bool InServizio(string? nome, DateTime? fineServizio, DateTime oggi, ISet<string> esclusiNormalizzati) =>
        (fineServizio is null || fineServizio > oggi) && !esclusiNormalizzati.Contains(NormalizzaNome(nome));

    /// <summary>
    /// Calcola il fascicolo. Le prove passate possono essere di tutti gli operatori e di periodi più ampi: qui si filtrano per
    /// operatore, periodo (estremi compresi, per giorno), tipo di PT (<paramref name="esterni"/>: true/false/null = tutti),
    /// metodi accreditati (chiave parametro|riferimento) ed eventuale <paramref name="chiaveMetodo"/>.
    /// </summary>
    public static FascicoloOperatore Calcola(int idOperatore, DateTime dal, DateTime al, bool? esterni, string? chiaveMetodo,
        IEnumerable<ProvaPt> metodiAccreditati, IEnumerable<ProvaPt> pt, IEnumerable<ProvaDoppio> doppi, IEnumerable<ProveEseguiteMetodo> eseguite)
    {
        var inizio = dal.Date; var fineEsclusa = al.Date.AddDays(1);
        bool NelPeriodo(DateTime? d) => d is DateTime x && x >= inizio && x < fineEsclusa;

        var gruppi = metodiAccreditati.GroupBy(m => MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio))
            .Where(g => chiaveMetodo is null || g.Key == chiaveMetodo)
            .ToDictionary(g => g.Key, g => g.ToList());
        bool Accreditato(string chiave) => gruppi.ContainsKey(chiave);

        var provePt = pt.Where(p => p.IdOperatore == idOperatore && NelPeriodo(p.Data) && (esterni is null || p.Esterno == esterni)
                && Accreditato(MotorePt.ChiaveMetodo(p.NomeParametro, p.RifBiblio)))
            .OrderBy(p => p.Data).ThenBy(p => p.IdQm).ToList();
        var proveDoppi = doppi.Where(p => p.IdOperatore == idOperatore && NelPeriodo(p.Data)
                && Accreditato(MotorePt.ChiaveMetodo(p.NomeParametro, p.RifBiblio))).ToList();
        var esecuzioni = eseguite.Where(e => Accreditato(MotorePt.ChiaveMetodo(e.NomeParametro, e.RifBiblio))).ToList();

        var chiavi = provePt.Select(p => MotorePt.ChiaveMetodo(p.NomeParametro, p.RifBiblio))
            .Concat(proveDoppi.Select(p => MotorePt.ChiaveMetodo(p.NomeParametro, p.RifBiblio)))
            .Concat(esecuzioni.Where(e => e.N > 0).Select(e => MotorePt.ChiaveMetodo(e.NomeParametro, e.RifBiblio)))
            .Distinct().ToList();

        var righe = chiavi.Select(k =>
        {
            var metodi = gruppi[k];
            var recente = metodi.OrderByDescending(m => m.DataRevisione ?? DateTime.MinValue).ThenByDescending(m => m.IdMetodo).First();
            var codici = string.Join(" / ", metodi.Select(m => m.CodMetodo?.Trim()).Where(c => !string.IsNullOrEmpty(c)).Distinct());
            var ptK = provePt.Where(p => MotorePt.ChiaveMetodo(p.NomeParametro, p.RifBiblio) == k).ToList();
            var dK = proveDoppi.Where(p => MotorePt.ChiaveMetodo(p.NomeParametro, p.RifBiblio) == k).ToList();
            var rip = dK.Where(p => p.Tipo != TipoDoppio.Diluizioni).ToList();
            var dil = dK.Where(p => p.Tipo == TipoDoppio.Diluizioni).ToList();
            return new RigaFascicolo
            {
                Chiave = k,
                Parametro = recente.NomeParametro?.Trim() ?? "",
                Metodo = string.Join(" · ", new[] { codici, SenzaLink(recente.RifBiblio) }.Where(x => !string.IsNullOrEmpty(x))),
                ProveEseguite = esecuzioni.Where(e => MotorePt.ChiaveMetodo(e.NomeParametro, e.RifBiblio) == k).Sum(e => e.N),
                PtEsterni = ContiFascicolo.Da(ptK.Where(p => p.Esterno).Select(EsitoDiPt)),
                PtInterni = ContiFascicolo.Da(ptK.Where(p => !p.Esterno).Select(EsitoDiPt)),
                Pt = ContiFascicolo.Da(ptK.Select(EsitoDiPt)),
                OkDopoUltimoFail = OkDopoUltimoFail(ptK),
                Qualitativi = metodi.Any(m => m.Qualitativo) && ptK.Count > 0 ? MotoreQualitativi.Calcola(ptK) : null,
                Doppi = ContiFascicolo.Da(rip.Select(EsitoDiDoppio)),
                DoppiPerTipo = rip.GroupBy(p => p.Tipo).OrderBy(g => g.Key)
                    .Select(g => new DoppiPerTipo(g.Key, ContiFascicolo.Da(g.Select(EsitoDiDoppio)), g.Select(p => p.IdMetodo).Distinct().OrderBy(x => x).ToList()))
                    .ToList(),
                Diluizioni = ContiFascicolo.Da(dil.Select(EsitoDiDoppio)),
                IdMetodiDiluizioni = dil.Select(p => p.IdMetodo).Distinct().OrderBy(x => x).ToList()
            };
        })
        .OrderByDescending(r => r.HaNc).ThenByDescending(r => r.SenzaControlli)
        .ThenBy(r => r.Parametro, StringComparer.CurrentCultureIgnoreCase).ThenBy(r => r.Metodo, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

        return new FascicoloOperatore
        {
            PtEsterni = ContiFascicolo.Da(provePt.Where(p => p.Esterno).Select(EsitoDiPt)),
            PtInterni = ContiFascicolo.Da(provePt.Where(p => !p.Esterno).Select(EsitoDiPt)),
            Pt = ContiFascicolo.Da(provePt.Select(EsitoDiPt)),
            Doppi = ContiFascicolo.Da(proveDoppi.Where(p => p.Tipo != TipoDoppio.Diluizioni).Select(EsitoDiDoppio)),
            Diluizioni = ContiFascicolo.Da(proveDoppi.Where(p => p.Tipo == TipoDoppio.Diluizioni).Select(EsitoDiDoppio)),
            Righe = righe,
            ProvePt = provePt,
            DoppiNc = proveDoppi.Where(p => EsitoDiDoppio(p) is EsitoControllo.Fuori or EsitoControllo.Attenzione)
                .OrderBy(p => p.NomeParametro, StringComparer.CurrentCultureIgnoreCase).ThenBy(p => p.Tipo).ThenBy(p => p.Data).ToList()
        };
    }

    /// <summary>PT OK con data successiva all'ultimo PT insoddisfacente (0 se non ci sono insoddisfacenti).</summary>
    public static int OkDopoUltimoFail(IEnumerable<ProvaPt> prove)
    {
        var l = prove.Where(p => p.Data is not null).ToList();
        var ultimo = l.Where(p => EsitoDiPt(p) == EsitoControllo.Fuori).Select(p => p.Data).Max();
        return ultimo is DateTime f ? l.Count(p => p.Data > f && EsitoDiPt(p) == EsitoControllo.Ok) : 0;
    }

    /// <summary>Metodi accreditati per il filtro: uno per chiave (revisioni unite), con la descrizione della revisione più recente.</summary>
    public static IReadOnlyList<(string Chiave, string Nome)> MetodiPerFiltro(IEnumerable<ProvaPt> metodiAccreditati) =>
        metodiAccreditati.GroupBy(m => MotorePt.ChiaveMetodo(m.NomeParametro, m.RifBiblio))
            .Select(g =>
            {
                var r = g.OrderByDescending(m => m.DataRevisione ?? DateTime.MinValue).ThenByDescending(m => m.IdMetodo).First();
                return (g.Key, $"{r.NomeParametro?.Trim()} – {SenzaLink(r.RifBiblio)}");
            })
            .OrderBy(x => x.Item2, StringComparer.CurrentCultureIgnoreCase).ToList();
}
