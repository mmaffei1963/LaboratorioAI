using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>
/// Regole della pagina «Clienti per servizio» aggiunte il 19/12/2026 (richieste di Selene, approvate da Mirko):
/// filtro «Consulente» a livello di cliente, filtro «Servizio mancante» e celle della «Vista per cliente». Motore puro.
/// </summary>
public static class VistaPerCliente
{
    /// <summary>Il consulente segue il servizio. Dal 19/12/2026 il consulente è il nome da mostrare (più commesse con lo
    /// stesso nome = una persona); vale anche il codice commessa. «Ufficio formazione» = la Formazione.
    /// Le commesse «non è un consulente» non contano.</summary>
    public static bool SegueServizio(ServizioCliente s, string consulente) =>
        consulente == MotoreClientiPerServizio.UfficioFormazione
            ? s.Macrocategoria == Macrocategorie.Formazione
            : s.Esecutori.Any(e => !e.NonConsulente && (string.Equals(e.Nome, consulente, StringComparison.OrdinalIgnoreCase)
                || string.Equals(e.Codice, consulente, StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    /// Servizi del cliente da mostrare, oppure null se il cliente non passa i filtri.
    /// <list type="bullet">
    /// <item><paramref name="servizi"/>: se scelti, il cliente deve averne almeno uno e si mostrano solo quelli.</item>
    /// <item><paramref name="consulente"/>: 22/12/2026 (Lara Ergascov con Laura Bonci, approvato da Mirko): il cliente passa se
    /// il consulente segue UNO QUALSIASI dei suoi servizi, anche uno non scelto (es. Lara fa Sicurezza: con «RSPP esterno»
    /// scelto vede i clienti dove l'RSPP lo fattura un collega). Si mostrano solo i servizi scelti, anche se seguiti da altri.</item>
    /// <item><paramref name="manca"/>: il cliente passa solo se NON ha quel servizio.</item>
    /// </list>
    /// </summary>
    public static IReadOnlyList<ServizioCliente>? Servizi(ClienteConServizi c, IReadOnlySet<string> servizi, string? consulente, string? manca)
    {
        if (!string.IsNullOrEmpty(manca) && c.Servizi.Any(s => s.Macrocategoria == manca)) return null;
        var mostrati = c.Servizi.Where(s => servizi.Count == 0 || servizi.Contains(s.Macrocategoria)).ToList();
        if (mostrati.Count == 0) return null;
        if (!string.IsNullOrEmpty(consulente) && !c.Servizi.Any(s => SegueServizio(s, consulente))) return null;
        return mostrati;
    }

    // 19/12/2026 (Mirko): casella «solo i servizi del consulente». Accesa (e con un consulente scelto) restano solo le righe
    // cliente × servizio che segue lui; nella vista per cliente i servizi seguiti da altri mostrano «·» (diverso da «—» = manca).
    public const string SegnoAltri = "·";

    /// <summary>La casella vale solo con un consulente scelto.</summary>
    public static bool SoloDelConsulente(string? consulente, bool casella) => casella && !string.IsNullOrEmpty(consulente);

    /// <summary>Il servizio resta nell'elenco: sempre con la casella spenta, se no solo se lo segue il consulente.</summary>
    public static bool InElenco(ServizioCliente s, string? consulente, bool casella) =>
        !SoloDelConsulente(consulente, casella) || SegueServizio(s, consulente!);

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

    /// <summary>Consulenti del servizio, separati da «; », senza doppioni (vuoto se non trovati).
    /// 19/12/2026: senza i «non consulenti»; se ci sono solo loro, «nessun consulente».</summary>
    public static string Consulenti(ServizioCliente s)
    {
        var nomi = s.Esecutori.Where(e => !e.NonConsulente).Select(e => e.Nome).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return nomi.Count > 0 ? string.Join("; ", nomi) : s.Esecutori.Count > 0 ? NomiConsulenti.NessunConsulente : "";
    }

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
