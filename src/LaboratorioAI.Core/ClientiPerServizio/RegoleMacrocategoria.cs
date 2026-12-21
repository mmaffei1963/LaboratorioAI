using System.Text.RegularExpressions;
using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>
/// Abbinamento alla macrocategoria (16/12/2026, docs/definizioni/definizione-clienti-per-servizio.md §1.1). Motore puro:
/// riceve le regole attive della tabella <c>clienti.AbbinamentiMacrocategoria</c>.
/// <list type="bullet">
/// <item>Commessa ArcLab: tipo 4 → Formazione; poi tipo incarico (numero o intervallo); poi le parole nella descrizione.</item>
/// <item>Riga di fattura AZW: centro di costo; poi voce (prima le regole con una parola richiesta nella descrizione);
/// per le righe senza voce, le parole.</item>
/// </list>
/// Restituisce una delle <see cref="Macrocategorie.Scelte"/> oppure null («da abbinare»).
/// </summary>
public sealed class RegoleMacrocategoria
{
    /// <summary>Ordine delle parole: a parità, vince la macrocategoria che viene prima (Legionella prima di HACCP…).
    /// 19/12/2026: Piscine subito dopo Legionella.
    /// 21/12/2026: RSPP esterno dopo Formazione, così «corso RSPP» resta Formazione.</summary>
    private static readonly string[] OrdineParole =
        { Macrocategorie.Legionella, Macrocategorie.Piscine, Macrocategorie.Privacy, Macrocategorie.Ambiente, Macrocategorie.Haccp, Macrocategorie.Sicurezza, Macrocategorie.Formazione, Macrocategorie.RsppEsterno, Macrocategorie.Esclusa };

    private readonly List<(int Da, int A, string Macro)> _tipiIncarico = new();
    private readonly Dictionary<string, string> _centri = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<(string[] Parole, string Macro)>> _voci = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(Regex Parola, string Macro, int Ordine)> _parole = new();

    public RegoleMacrocategoria(IEnumerable<AbbinamentoMacrocategoria> abbinamenti)
    {
        foreach (var a in abbinamenti.Where(a => a.Attivo))
        {
            var macro = a.Macrocategoria.Trim();
            var valore = a.Valore.Trim();
            if (valore.Length == 0) continue;
            switch (a.Tipo)
            {
                case TipiAbbinamento.TipoIncarico:
                    if (Intervallo(valore) is var (da, al)) _tipiIncarico.Add((da, al, macro));
                    break;
                case TipiAbbinamento.CentroAzw:
                    _centri[valore] = macro;
                    break;
                case TipiAbbinamento.VoceAzw:
                    if (!_voci.TryGetValue(valore, out var l)) _voci[valore] = l = new();
                    l.Add((Parole(a.ParoleDescrizione), macro));
                    break;
                case TipiAbbinamento.Parola:
                    var ordine = Array.IndexOf(OrdineParole, macro);
                    _parole.Add((RegexParola(valore), macro, ordine < 0 ? 99 : ordine));
                    break;
            }
        }
        // Prima le regole di voce con una condizione sulla descrizione, poi quelle senza.
        foreach (var l in _voci.Values) l.Sort((x, y) => (x.Parole.Length == 0).CompareTo(y.Parole.Length == 0));
        _parole.Sort((x, y) => x.Ordine.CompareTo(y.Ordine));
    }

    /// <summary>«93-111» → (93, 111); «117» → (117, 117); altro → null.</summary>
    public static (int Da, int A)? Intervallo(string valore)
    {
        var p = valore.Split('-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (p.Length == 1 && int.TryParse(p[0], out var n)) return (n, n);
        if (p.Length == 2 && int.TryParse(p[0], out var da) && int.TryParse(p[1], out var a) && da <= a) return (da, a);
        return null;
    }

    public static string[] Parole(string? testo) =>
        (testo ?? "").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(x => x.ToLowerInvariant()).ToArray();

    /// <summary>La parola deve iniziare una parola del testo; se è corta (fino a 3 lettere, es. «POS», «GPS») deve anche finirla.</summary>
    private static Regex RegexParola(string parola)
    {
        var p = Regex.Escape(parola.Trim());
        var fine = parola.Trim().Length <= 3 ? @"(?![\p{L}\p{N}])" : "";
        return new Regex(@"(?<![\p{L}\p{N}])" + p + fine, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    /// <summary>Macrocategoria di una commessa ArcLab di consulenza (5) o formazione (4). Il laboratorio (3) è sempre escluso.</summary>
    public string? DaCommessa(int idTipoCommessa, int? idTipoIncarico, string? descrizione)
    {
        if (idTipoCommessa == 3) return Macrocategorie.Esclusa;
        if (idTipoCommessa == 4) return Macrocategorie.Formazione;
        if (idTipoIncarico is int ti)
            foreach (var (da, a, macro) in _tipiIncarico)
                if (ti >= da && ti <= a) return macro;
        return DaParole(descrizione);
    }

    /// <summary>Macrocategoria di una riga di fattura AZW.</summary>
    public string? DaRigaFattura(string? centro, string? voce, string? descrizione)
    {
        if (!string.IsNullOrWhiteSpace(centro) && _centri.TryGetValue(centro.Trim(), out var mc)) return mc;
        if (string.IsNullOrWhiteSpace(voce)) return DaParole(descrizione);
        if (!_voci.TryGetValue(voce.Trim(), out var regole)) return null;
        var d = (descrizione ?? "").ToLowerInvariant();
        foreach (var (parole, macro) in regole)
            if (parole.Length == 0 || parole.Any(d.Contains)) return macro;
        return null;
    }

    /// <summary>Parole nella descrizione (commesse scritte a mano, righe senza voce).</summary>
    public string? DaParole(string? descrizione)
    {
        if (string.IsNullOrWhiteSpace(descrizione)) return null;
        foreach (var (re, macro, _) in _parole)
            if (re.IsMatch(descrizione)) return macro;
        return null;
    }
}
