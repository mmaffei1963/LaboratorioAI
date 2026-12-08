using LaboratorioAI.Core.Qualita;

namespace LaboratorioAI.Web.Servizi;

// 08/12/2026 (fascicolo metodo): grafico degli z-score dei PT e carta di controllo delle prove in doppio spostati in due
// viste condivise (Views/Shared/_GraficoZPt.cshtml e _CartaControlloDoppi.cshtml), usate da PT › Grafico, Prove in doppio
// e Fascicolo metodo. Il disegno è quello del 04-05/12/2026.

/// <summary>Grafico degli z-score nel tempo: <paramref name="Prove"/> con z e data, colori per operatore da <paramref name="Operatori"/>.</summary>
public sealed record GraficoZPt(string Titolo, IReadOnlyList<ProvaPt> Prove, IReadOnlyList<string> Operatori);

/// <summary>Carta di controllo: punti già in ordine di tempo, linee dei limiti della revisione.</summary>
public sealed record CartaControlloDoppi(TipoDoppio Tipo, IReadOnlyList<ProvaDoppio> Punti, IReadOnlyList<(double Valore, string Nome, bool Tratteggio)> Linee,
    string? Sottotitolo = null);

/// <summary>Colori e testi comuni dei grafici della Qualità.</summary>
public static class GraficiQualita
{
    private static readonly string[] Palette = { "#1F4E78", "#C2410C", "#15803D", "#7C3AED", "#B45309", "#0E7490", "#BE185D", "#4D7C0F", "#9333EA", "#334155" };

    /// <summary>Nome dell'operatore come compare nella legenda.</summary>
    public static string NomeOperatore(string? op) => op ?? "(senza operatore)";

    /// <summary>Operatori della legenda, in ordine alfabetico (colori stabili nella pagina).</summary>
    public static List<string> Operatori(IEnumerable<ProvaPt> prove) =>
        prove.Select(p => NomeOperatore(p.Operatore)).Distinct().OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Colore dell'operatore nella legenda.</summary>
    public static string ColoreOperatore(IReadOnlyList<string> operatori, string? op)
    {
        var i = operatori is List<string> l ? l.IndexOf(NomeOperatore(op)) : operatori.ToList().IndexOf(NomeOperatore(op));
        return Palette[Math.Max(0, i) % Palette.Length];
    }

    /// <summary>Titolo della carta di controllo come nei report Access.</summary>
    public static string TitoloCarta(TipoDoppio tipo) => tipo switch
    {
        TipoDoppio.Micro => "Carta di controllo di Shewhart, sequenza temporale rispetto a Kp",
        TipoDoppio.Chimici => "Carta di controllo di Shewhart, sequenza temporale prove in doppio |X1−X2|",
        TipoDoppio.Diluizioni => "Carta di controllo, sequenza temporale χ² congruità della diluizione seriale",
        _ => "Carta di controllo di Shewhart, sequenza temporale prove in doppio MPN G = |D|/√(c(1−c/n))"
    };

    /// <summary>Grandezza sull'asse Y della carta.</summary>
    public static string AsseY(TipoDoppio tipo) => tipo switch { TipoDoppio.Micro => "Kp", TipoDoppio.Chimici => "|X1−X2|", TipoDoppio.Diluizioni => "χ²", _ => "G" };
}

/// <summary>
/// (08/12/2026) Riquadro «Metodo qualitativo» (Views/Shared/_RiquadroQualitativo.cshtml): VP, FN, VN, FP, sensibilità e
/// specificità come la tabella del report Access CQest (EL 18), con la nota delle righe non contate.
/// </summary>
public sealed record RiquadroQualitativo(LaboratorioAI.Core.Qualita.ContiQualitativo Conti, string Titolo = "Metodo qualitativo");
