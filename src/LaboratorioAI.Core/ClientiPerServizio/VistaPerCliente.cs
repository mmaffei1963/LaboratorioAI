using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>
/// Regole della pagina «Clienti per servizio» aggiunte il 19/12/2026 (richieste di Selene, approvate da Mirko):
/// filtro «Consulente» a livello di cliente, filtro «Servizio mancante» e celle della «Vista per cliente». Motore puro.
/// </summary>
public static class VistaPerCliente
{
    /// <summary>Il consulente segue il servizio (codice commessa AZW; «Ufficio formazione» = la Formazione).</summary>
    public static bool SegueServizio(ServizioCliente s, string consulente) =>
        consulente == MotoreClientiPerServizio.UfficioFormazione
            ? s.Macrocategoria == Macrocategorie.Formazione
            : s.Esecutori.Any(e => string.Equals(e.Codice, consulente, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Servizi del cliente da mostrare, oppure null se il cliente non passa i filtri.
    /// <list type="bullet">
    /// <item><paramref name="servizi"/>: se scelti, il cliente deve averne almeno uno e si mostrano solo quelli.</item>
    /// <item><paramref name="consulente"/>: il cliente passa se il consulente segue almeno uno dei servizi mostrati; si
    /// mostrano TUTTI quei servizi, anche quelli seguiti da altri consulenti.</item>
    /// <item><paramref name="manca"/>: il cliente passa solo se NON ha quel servizio.</item>
    /// </list>
    /// </summary>
    public static IReadOnlyList<ServizioCliente>? Servizi(ClienteConServizi c, IReadOnlySet<string> servizi, string? consulente, string? manca)
    {
        if (!string.IsNullOrEmpty(manca) && c.Servizi.Any(s => s.Macrocategoria == manca)) return null;
        var mostrati = c.Servizi.Where(s => servizi.Count == 0 || servizi.Contains(s.Macrocategoria)).ToList();
        if (mostrati.Count == 0) return null;
        if (!string.IsNullOrEmpty(consulente) && !mostrati.Any(s => SegueServizio(s, consulente))) return null;
        return mostrati;
    }

    /// <summary>Data dell'ultima attività del servizio: la più recente tra ultima fattura e ultima attività ArcLab.</summary>
    public static DateTime? UltimaData(ServizioCliente s) =>
        s.UltimaFattura is DateTime f && s.UltimaAttivitaArcLab is DateTime a ? (f > a ? f : a) : s.UltimaFattura ?? s.UltimaAttivitaArcLab;

    // 19/12/2026 (Mirko): alcune commesse ArcLab hanno la data nel futuro. La data si mostra con il segno «data futura»,
    // ma nell'ordine «attività più recente prima» conta come oggi.
    public const string SegnoFutura = "data futura";

    /// <summary>La data è dopo oggi.</summary>
    public static bool EFutura(DateTime? d, DateTime oggi) => d is DateTime x && x.Date > oggi.Date;

    /// <summary>Data da usare per ordinare: le date future valgono come oggi.</summary>
    public static DateTime? DataPerOrdine(DateTime? d, DateTime oggi) => EFutura(d, oggi) ? oggi.Date : d;

    /// <summary>Consulenti del servizio, separati da «; » (vuoto se non trovati).</summary>
    public static string Consulenti(ServizioCliente s) => string.Join("; ", s.Esecutori.Select(e => e.Nome));

    /// <summary>Testo della cella per l'Excel: «consulente – gg/mm/aaaa», oppure «—» se il servizio manca.
    /// Con <paramref name="oggi"/>, una data futura ha il segno «(data futura)».</summary>
    public static string TestoCella(ServizioCliente? s, DateTime? oggi = null)
    {
        if (s is null) return "—";
        var nomi = Consulenti(s);
        var data = UltimaData(s) is DateTime d ? TestoData(d, oggi) : "";
        return string.Join(" – ", new[] { nomi.Length > 0 ? nomi : "consulente non trovato", data }.Where(x => x.Length > 0));
    }

    /// <summary>«gg/mm/aaaa», con « (data futura)» se dopo oggi.</summary>
    public static string TestoData(DateTime d, DateTime? oggi) =>
        d.ToString("dd/MM/yyyy") + (oggi is DateTime o && EFutura(d, o) ? $" ({SegnoFutura})" : "");
}
