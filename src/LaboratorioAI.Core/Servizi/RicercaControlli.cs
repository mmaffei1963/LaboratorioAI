using System.Globalization;
using System.Text;

namespace LaboratorioAI.Core.Servizi;

/// <summary>
/// 21/12/2026 (definizione-ricerca-controlli-parametri.md): dati di un controllo ArcLab attivo per la ricerca.
/// </summary>
/// <param name="Parametri">Nomi dei parametri: ArcLab, denominazione della riga e nome per il cliente (glossario).</param>
/// <param name="Metodi">Metodo e norma: RifMetodo, RifBiblio, sigla.</param>
/// <param name="UsoDueAnni">Campioni distinti con questo controllo negli ultimi 2 anni.</param>
public sealed record ControlloDaCercare(
    int IdControllo, string Titolo, string? TitoloCliente, IReadOnlyList<string> Matrici,
    IReadOnlyList<string> Parametri, IReadOnlyList<string> Metodi, int UsoDueAnni);

/// <summary>Tratto evidenziato di un testo: posizione e lunghezza nel testo originale.</summary>
public sealed record TrattoEvidenziato(int Inizio, int Lunghezza);

/// <summary>Testo con i tratti che corrispondono alle parole cercate.</summary>
public sealed record TestoEvidenziato(string Testo, IReadOnlyList<TrattoEvidenziato> Tratti);

public sealed record ControlloTrovato(ControlloDaCercare Controllo, IReadOnlyList<TestoEvidenziato> ParametriTrovati, bool IdEsatto);

/// <summary>
/// 21/12/2026 (definizione-ricerca-controlli-parametri.md): ricerca dei controlli ArcLab anche dai parametri che contengono.
/// Funzione pura.
/// - Cerca in: ID, titolo ArcLab, titolo per il cliente, parametri (ArcLab, riga, glossario), metodo/norma, matrici.
/// - Senza maiuscole, accenti e punteggiatura (come <see cref="RicercaNomi"/>); tutte le parole devono esserci, in
///   qualunque ordine e anche in campi diversi.
/// - Le parole di 1–2 caratteri valgono solo come INIZIO di parola («e. coli» → «Escherichia coli», «ph cloro»);
///   le più lunghe anche dentro la parola («coli» trova «coliformi»).
/// - Ordine: prima l'ID scritto per intero, poi i più usati negli ultimi 2 anni, poi il titolo.
/// </summary>
public sealed class RicercaControlli
{
    public const int LunghezzaSoloInizio = 2;
    public const int MassimoParametriMostrati = 3;

    private sealed record Voce(ControlloDaCercare C, string[] Campi, string[] ParametriPiegati);
    private readonly List<Voce> _voci;

    public RicercaControlli(IEnumerable<ControlloDaCercare> controlli)
    {
        _voci = controlli.Select(c =>
        {
            var campi = new List<string> { c.IdControllo.ToString(CultureInfo.InvariantCulture), Piega(c.Titolo) };
            if (!string.IsNullOrWhiteSpace(c.TitoloCliente)) campi.Add(Piega(c.TitoloCliente));
            campi.AddRange(c.Matrici.Select(Piega));
            campi.AddRange(c.Metodi.Select(Piega));
            var par = c.Parametri.Select(Piega).ToArray();
            campi.AddRange(par);
            return new Voce(c, campi.ToArray(), par);
        }).ToList();
    }

    public int Numero => _voci.Count;

    /// <summary>
    /// Testo «piegato» della stessa lunghezza dell'originale: lettere e cifre in maiuscolo senza accenti, ogni altro
    /// carattere è uno spazio. Così le posizioni trovate valgono anche nel testo originale (per evidenziarle).
    /// </summary>
    public static string Piega(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            var b = ch;
            var d = ch.ToString().Normalize(NormalizationForm.FormD);
            foreach (var x in d)
                if (CharUnicodeInfo.GetUnicodeCategory(x) != UnicodeCategory.NonSpacingMark) { b = x; break; }
            sb.Append(char.IsLetterOrDigit(b) ? char.ToUpperInvariant(b) : ' ');
        }
        return sb.ToString();
    }

    /// <summary>Parole cercate, normalizzate (maiuscolo, senza accenti e punteggiatura).</summary>
    public static string[] Parole(string? testo) =>
        RicercaNomi.Normalizza(testo).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Posizioni in cui la parola compare nel testo piegato, secondo la regola (inizio di parola o ovunque).</summary>
    public static IEnumerable<int> Posizioni(string piegato, string parola)
    {
        var soloInizio = parola.Length <= LunghezzaSoloInizio;
        for (var i = piegato.IndexOf(parola, StringComparison.Ordinal); i >= 0;
             i = i + 1 < piegato.Length ? piegato.IndexOf(parola, i + 1, StringComparison.Ordinal) : -1)
            if (!soloInizio || i == 0 || piegato[i - 1] == ' ')
                yield return i;
    }

    public static bool Contiene(string piegato, string parola) => Posizioni(piegato, parola).Any();

    public IReadOnlyList<ControlloTrovato> Cerca(string? testo, int massimo = 30)
    {
        var parole = Parole(testo);
        if (parole.Length == 0) return [];
        var cercatoId = parole.Length == 1 && parole[0].All(char.IsDigit) ? parole[0] : null;

        var trovati = new List<ControlloTrovato>();
        foreach (var v in _voci)
        {
            if (!parole.All(p => v.Campi.Any(c => Contiene(c, p)))) continue;
            // Parametri da mostrare: prima quelli con più parole cercate (e più lettere trovate), al massimo 3 diversi.
            var candidati = new List<(TestoEvidenziato T, int Parole, int Lettere, int Ordine)>();
            var visti = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < v.ParametriPiegati.Length; i++)
            {
                var perParola = parole.Select(p => Posizioni(v.ParametriPiegati[i], p).Select(x => new TrattoEvidenziato(x, p.Length)).ToList()).ToList();
                var tratti = perParola.SelectMany(t => t).OrderBy(t => t.Inizio).ToList();
                if (tratti.Count == 0 || !visti.Add(v.ParametriPiegati[i].Trim())) continue;
                candidati.Add((new TestoEvidenziato(v.C.Parametri[i], tratti), perParola.Count(t => t.Count > 0),
                    perParola.Where(t => t.Count > 0).Sum(t => t[0].Lunghezza), i));
            }
            // Prima un parametro per ogni parola cercata non ancora mostrata («ph cloro» → uno col pH e uno col cloro), poi gli altri.
            var ordinati = candidati.OrderByDescending(c => c.Parole).ThenByDescending(c => c.Lettere).ThenBy(c => c.Ordine).ToList();
            var scelti = new List<int>();
            var coperte = new HashSet<string>(StringComparer.Ordinal);
            for (var k = 0; k < ordinati.Count && scelti.Count < MassimoParametriMostrati; k++)
            {
                var nuove = parole.Where(p => !coperte.Contains(p) && Contiene(v.ParametriPiegati[ordinati[k].Ordine], p)).ToList();
                if (nuove.Count == 0) continue;
                scelti.Add(k); nuove.ForEach(p => coperte.Add(p));
            }
            for (var k = 0; k < ordinati.Count && scelti.Count < MassimoParametriMostrati; k++)
                if (!scelti.Contains(k)) scelti.Add(k);
            var parametri = scelti.OrderBy(k => k).Select(k => ordinati[k].T).ToList();
            trovati.Add(new ControlloTrovato(v.C, parametri,
                cercatoId is not null && v.C.IdControllo.ToString(CultureInfo.InvariantCulture) == cercatoId));
        }
        return trovati
            .OrderByDescending(t => t.IdEsatto)
            .ThenByDescending(t => t.Controllo.UsoDueAnni)
            .ThenBy(t => t.Controllo.Titolo, StringComparer.OrdinalIgnoreCase)
            .Take(massimo).ToList();
    }
}
