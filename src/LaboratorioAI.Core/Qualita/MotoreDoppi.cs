namespace LaboratorioAI.Core.Qualita;

// Prove in doppio (carte di controllo) – sezione Qualità (05/12/2026). Definizione: claude/definizione-qualita-doppi.md.
// Calcoli delle query Access DatiAnalisiXCQ (micro), DatiAnalisiXCQChimicaMPN (chimici) e DatiAnalisiXCQMPN (MPN),
// verificati sulle righe dei report PDF. Regole pure, senza accesso ai dati.

/// <summary>Diluizioni (05/12/2026): congruità della diluizione seriale (query Access CalcoloKiQuadroDiluizioni).</summary>
public enum TipoDoppio { Micro, Chimici, Mpn, Diluizioni }

public enum EsitoDoppio { Entro, Attenzione, Fuori, NonCalcolabile }

/// <summary>Una prova in doppio letta da ArcLab (tabella prove con campione, metodo e operatore finale).</summary>
public record ProvaDoppio
{
    public TipoDoppio Tipo { get; init; }
    public int IdProva { get; init; }
    public int IdMetodo { get; init; }
    public int? IdParametro { get; init; }
    public string? NomeParametro { get; init; }
    public string? DescrMetodo { get; init; }
    public string? RifBiblio { get; init; }
    /// <summary>metodo.Precisione: limite di ripetibilità (micro, sui log) o limite di accettabilità r (chimici).</summary>
    public double? Precisione { get; init; }
    /// <summary>metodo.MaxColonie: i micro contano solo con colonie &lt; MaxColonie (come Access).</summary>
    public int? MaxColonie { get; init; }
    public string? CodLotto { get; init; }
    public string? CodCampione { get; init; }
    public DateTime? DataRicevimento { get; init; }
    public DateTime? DataInizioProva { get; init; }
    public DateTime? DataFineProva { get; init; }
    public string? TipoMatrice19036 { get; init; }
    public string? Matrice { get; init; }
    public string? UnitaMisura { get; init; }
    public int? IdOperatore { get; init; }
    public string? Operatore { get; init; }
    public DateTime? FineServizioOperatore { get; init; }
    /// <summary>Micro: colonie (prove.Valore1/2). Chimici: valori misurati (ValoreMisurato/2). MPN: valori calcolati (ValoreCalcolato/2).</summary>
    public double? V1 { get; init; }
    public double? V2 { get; init; }
    /// <summary>Diluizioni: colonie delle due piastre della diluizione successiva (prove.Valore3/4).</summary>
    public double? V3 { get; init; }
    public double? V4 { get; init; }
    /// <summary>Risultato della prova (prove.ValoreCalcolato), mostrato nel report delle diluizioni.</summary>
    public double? ValoreCalcolato { get; init; }
    public int? Tubi1 { get; init; }
    public int? Tubi2 { get; init; }

    public string Campione => $"{CodLotto?.Trim()}\\ {CodCampione?.Trim()}";
    /// <summary>Data del report Access: fine prova per i micro, inizio prova per chimici e MPN.</summary>
    public DateTime? Data => Tipo is TipoDoppio.Micro or TipoDoppio.Diluizioni ? DataFineProva : DataInizioProva;
    /// <summary>Descrizione + riferimento, senza i collegamenti ipertestuali di Access («#percorso del file#»).</summary>
    public string Metodo
    {
        get
        {
            var d = SenzaLink(DescrMetodo); var r = SenzaLink(RifBiblio);
            if (d is not null && r is not null && d.Contains(r, StringComparison.OrdinalIgnoreCase)) return d;
            return string.Join(" ", new[] { d, r }.Where(x => !string.IsNullOrEmpty(x)));
        }
    }

    private static string? SenzaLink(string? s) =>
        s is null ? null : System.Text.RegularExpressions.Regex.Replace(s, "#[^#]*#", " ").Trim() is { Length: > 0 } r
            ? System.Text.RegularExpressions.Regex.Replace(r, @"\s+", " ") : null;

    /// <summary>Valore della carta di controllo: Kp (micro), |X1−X2| (chimici), G (MPN).</summary>
    public double? ValoreCarta => Tipo switch { TipoDoppio.Micro => Kp, TipoDoppio.Chimici => Differenza, TipoDoppio.Diluizioni => Chi2DiluizioniUsato, _ => G };

    /// <summary>Linee della carta di controllo come nei report Access: micro Kp 2 e 2,6; chimici r e attenzione; MPN 2,772 e 0,954.</summary>
    public IReadOnlyList<(double Valore, string Nome, bool Tratteggio)> LineeCarta => Tipo switch
    {
        TipoDoppio.Micro => new[] { (2.0, "Kp 2", true), (2.6, "Kp 2,6", false) },
        TipoDoppio.Chimici => Precisione is double p && p > 0
            ? new[] { (p, "r (accettabilità)", false), (p * 0.3084, "attenzione", true) }
            : Array.Empty<(double, string, bool)>(),
        TipoDoppio.Diluizioni => new[] { (Chi2DiluizioniTeorico, "χ² teorico 3,842", false) },
        _ => new[] { (2.772, "P95 2,772", false), (0.954, "P50 0,954", true) }
    };

    // ── Micro (DatiAnalisiXCQ) ──
    public double? Log1 => V1 is double a && a > 0 ? Math.Log10(a) : null;
    public double? Log2 => V2 is double b && b > 0 ? Math.Log10(b) : null;
    /// <summary>Kp = |C1 − C2| / √(C1 + C2).</summary>
    public double? Kp => V1 is double a && V2 is double b && a + b > 0 ? Math.Abs(a - b) / Math.Sqrt(a + b) : null;
    /// <summary>r = |logC1 − logC2|, da confrontare con il limite di ripetibilità (Precisione).</summary>
    public double? DifferenzaLog => Log1 is double l1 && Log2 is double l2 ? Math.Abs(l1 - l2) : null;

    // ── Chimici (DatiAnalisiXCQChimicaMPN) ──
    /// <summary>|X1 − X2|.</summary>
    public double? Differenza => V1 is double a && V2 is double b ? Math.Abs(a - b) : null;
    /// <summary>Limite di accettabilità r = Precisione del metodo.</summary>
    public double? LimiteAccettabilita => Precisione;
    /// <summary>Limite di attenzione = r × 0,3084 (come la query Access).</summary>
    public double? LimiteAttenzione => Precisione * 0.3084;

    // ── MPN (DatiAnalisiXCQMPN) ──
    /// <summary>G = |T1 − T2| / √(Ci·(1 − Ci/15)), Ci = (T1 + T2)/2. Null se non calcolabile (Ci = 0 o 15).</summary>
    public double? G
    {
        get
        {
            if (Tubi1 is not int t1 || Tubi2 is not int t2) return null;
            var ci = (t1 + t2) / 2.0;
            var d = ci * (1 - ci / 15.0);
            return d > 0 ? Math.Abs(t1 - t2) / Math.Sqrt(d) : null;
        }
    }

    /// <summary>
    /// χ² come la query Access: 2·Σ(lnV − media)² / Σ varianze, con lnV = ln(V/100) e
    /// varianza = ((100/V)·√(T / (15·(15 − T))))². Null se non calcolabile.
    /// </summary>
    public double? Chi2
    {
        get
        {
            if (V1 is not double a || V2 is not double b || Tubi1 is not int t1 || Tubi2 is not int t2) return null;
            if (a <= 0 || b <= 0 || t1 >= 15 || t2 >= 15) return null;
            var ln1 = Math.Log(a / 100); var ln2 = Math.Log(b / 100);
            var media = (ln1 + ln2) / 2;
            double Var(double v, int t) => Math.Pow(100 / v * Math.Sqrt(t / (15.0 * (15 - t))), 2);
            var somVar = Var(a, t1) + Var(b, t2);
            if (somVar <= 0) return ln1 == ln2 ? 0 : null;
            return 2 * (Math.Pow(ln1 - media, 2) + Math.Pow(ln2 - media, 2)) / somVar;
        }
    }

    public const double Chi2Limite95 = 3.841;

    // ── Diluizioni (CalcoloKiQuadroDiluizioni) ──
    public const double Chi2DiluizioniTeorico = 3.842;

    /// <summary>
    /// χ² di congruità della diluizione seriale, come la query Access (con i logaritmi in base 10):
    /// 2·(S·log(S/10) + S34·log(S34) − T·log(T/11)), S = V1+V2, S34 = V3+V4, T = S+S34. Null se manca una piastra.
    /// </summary>
    public double? Chi2Diluizioni
    {
        get
        {
            if (V1 is not double a || V2 is not double b || V3 is not double c || V4 is not double d) return null;
            var s = a + b; var s34 = c + d; var tot = s + s34;
            if (s <= 0 || s34 <= 0) return null;
            return 2 * (s * Math.Log10(s / 10) + s34 * Math.Log10(s34) - tot * Math.Log10(tot / 11));
        }
    }

    /// <summary>Stesso χ² con le sole piastre 1 e 3 (Kp1_3 della query Access), usato se mancano le piastre 2 o 4.</summary>
    public double? Chi2Diluizioni13
    {
        get
        {
            if (V1 is not double a || V3 is not double c || a <= 0 || c <= 0) return null;
            var tot = a + c;
            return 2 * (a * Math.Log10(a / 10) + c * Math.Log10(c) - tot * Math.Log10(tot / 11));
        }
    }

    /// <summary>χ² usato per il controllo: 4 piastre, oppure 1 e 3 se le altre mancano.</summary>
    public double? Chi2DiluizioniUsato => Chi2Diluizioni ?? Chi2Diluizioni13;
    public bool Chi2DaPiastre13 => Chi2Diluizioni is null && Chi2Diluizioni13 is not null;

    /// <summary>Esito come i riquadri rossi dei report Access (e l'attenzione per i chimici).</summary>
    public EsitoDoppio Esito => Tipo switch
    {
        TipoDoppio.Micro => DifferenzaLog is double r && Precisione is double p && p > 0
            ? (r > p ? EsitoDoppio.Fuori : EsitoDoppio.Entro) : EsitoDoppio.NonCalcolabile,
        TipoDoppio.Chimici => Differenza is double d && Precisione is double p2 && p2 > 0
            ? (d > p2 ? EsitoDoppio.Fuori : d > p2 * 0.3084 ? EsitoDoppio.Attenzione : EsitoDoppio.Entro) : EsitoDoppio.NonCalcolabile,
        TipoDoppio.Diluizioni => Chi2DiluizioniUsato is double k
            ? (k > Chi2DiluizioniTeorico ? EsitoDoppio.Fuori : EsitoDoppio.Entro) : EsitoDoppio.NonCalcolabile,
        _ => Chi2 is double c ? (c > Chi2Limite95 ? EsitoDoppio.Fuori : EsitoDoppio.Entro) : EsitoDoppio.NonCalcolabile
    };
}

/// <summary>Sintesi delle prove in doppio di un operatore su un metodo.</summary>
public record SintesiDoppi(TipoDoppio Tipo, int? IdOperatore, string Operatore, int IdMetodo, string Parametro, string Metodo,
    ContiPt Conti, DateTime? UltimaProva)
{
    /// <summary>Prove in doppio senza esito (manca il limite del metodo o i valori non permettono il calcolo).</summary>
    public int NonValutabili { get; init; }
    public int Totale => Conti.Valide + NonValutabili;
    /// <summary>Stesse regole dei PT (decisione di Mirko, 05/12/2026): entro limite = OK, attenzione = WARN, fuori = FAIL.</summary>
    public string Classe => MotorePt.Classe(Conti);
}

public static class MotoreDoppi
{
    public static IReadOnlyList<SintesiDoppi> Sintesi(IEnumerable<ProvaDoppio> prove) =>
        prove.GroupBy(p => (p.Tipo, p.IdOperatore, p.IdMetodo)).Select(g =>
        {
            var esiti = g.Select(p => p.Esito).Where(e => e != EsitoDoppio.NonCalcolabile).ToList();
            var primo = g.First();
            return new SintesiDoppi(g.Key.Tipo, g.Key.IdOperatore, primo.Operatore ?? "(senza operatore)", g.Key.IdMetodo,
                primo.NomeParametro ?? "", primo.Metodo,
                new ContiPt(esiti.Count, esiti.Count(e => e == EsitoDoppio.Entro), esiti.Count(e => e == EsitoDoppio.Attenzione),
                    esiti.Count(e => e == EsitoDoppio.Fuori)),
                g.Max(p => p.Data)) { NonValutabili = g.Count(p => p.Esito == EsitoDoppio.NonCalcolabile) };
        })
        .OrderBy(s => s.Operatore, StringComparer.CurrentCultureIgnoreCase).ThenBy(s => s.Tipo)
        .ThenBy(s => s.Parametro, StringComparer.CurrentCultureIgnoreCase).ToList();
}
