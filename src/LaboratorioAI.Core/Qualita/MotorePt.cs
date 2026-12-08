namespace LaboratorioAI.Core.Qualita;

// Proficiency test (PT) – sezione Qualità (04/12/2026). Definizione: claude/definizione-qualita-pt.md.
// Regole pure, senza accesso ai dati: riproducono il report Access «Riepilogo proficiency test per operatore».

/// <summary>Una prova (riga della tabella CQ di ArcLab) con metodo e operatore già decodificati.</summary>
public record ProvaPt
{
    public int IdQm { get; init; }
    public DateTime? Data { get; init; }
    public string? NumeroCampione { get; init; }
    public bool Esterno { get; init; }
    public int IdMetodo { get; init; }
    public string? NomeParametro { get; init; }
    public string? CodMetodo { get; init; }
    public string? DettagliMetodo { get; init; }
    public string? RifBiblio { get; init; }
    public string? SiglaProcedura { get; init; }
    public string? CodiceRevisione { get; init; }
    public DateTime? DataRevisione { get; init; }
    public bool Accreditato { get; init; }
    public bool ProceduraAttiva { get; init; }
    /// <summary>Metodo qualitativo (presenza/assenza): in ArcLab «Tipo metodo» = qualitativo (08/12/2026).</summary>
    public bool Qualitativo { get; init; }
    public int? IdOperatore { get; init; }
    public string? Operatore { get; init; }
    public DateTime? FineServizioOperatore { get; init; }
    public double? Trovato { get; init; }
    public double? Atteso { get; init; }
    public double? Z { get; init; }
    public string? Circuito { get; init; }
    public string? Matrice { get; init; }
    public string? Commenti { get; init; }
    public string? AzioniIntraprese { get; init; }
    public string? EsitoAzioni { get; init; }

    /// <summary>Come nel report 1: «CodMetodo - DettagliMetodo - rev. n. X del gg/mm/aa RifBiblio».</summary>
    public string Metodica => MotorePt.Metodica(CodMetodo, DettagliMetodo, CodiceRevisione, DataRevisione, RifBiblio);

    /// <summary>Come nell'EL.16: «NomeParametro - RifBiblio - CodMetodo - Sigla - rev. n. X del gg/mm/aa».</summary>
    public string IntestazioneMetodo => string.Join(" - ", new[] { NomeParametro, RifBiblio, CodMetodo, SiglaProcedura }
            .Select(x => x?.Trim()).Where(x => !string.IsNullOrEmpty(x)))
        + (CodiceRevisione is null ? "" : $" - rev. n. {CodiceRevisione.Trim()}") + (DataRevisione is DateTime d ? $" del {d:dd/MM/yy}" : "");
}

public enum EsitoPt { Ok, Warn, Fail }

/// <summary>Riepilogo di un operatore su un metodo (una riga del report 1).</summary>
public record RiepilogoPt
{
    public int? IdOperatore { get; init; }
    public string Operatore { get; init; } = "";
    public int IdMetodo { get; init; }
    public string Metodica { get; init; } = "";
    public int NCircuiti { get; init; }
    /// <summary>Arco di anni dalla prima all'ultima prova valida (come nel report Access).</summary>
    public int Anni { get; init; }
    public ContiPt Tutto { get; init; } = new(0, 0, 0, 0);
    public ContiPt Recente { get; init; } = new(0, 0, 0, 0);
    /// <summary>True se la classe è calcolata sul periodo recente (almeno <see cref="MotorePt.MinimoRecente"/> prove valide).</summary>
    public bool UsaRecente { get; init; }
    public ContiPt Usati => UsaRecente ? Recente : Tutto;
    /// <summary>Prove OK dopo l'ultimo FAIL (recupero).</summary>
    public int Recuperi { get; init; }
    public DateTime? UltimaProva { get; init; }
    public string ClassePrestazione { get; init; } = "n.d.";
    public string ClasseFinale { get; init; } = "n.d.";
}

/// <summary>Conteggi di prove valide e esiti.</summary>
public record ContiPt(int Valide, int Ok, int Warn, int Fail)
{
    public double? PctOk => Valide == 0 ? null : Math.Round((double)Ok / Valide, 3);
    public double? PctWarn => Valide == 0 ? null : Math.Round((double)Warn / Valide, 3);
    public double? PctFail => Valide == 0 ? null : Math.Round((double)Fail / Valide, 3);
}

public static class MotorePt
{
    /// <summary>Mesi del periodo recente, contati dalla prova più recente del metodo.</summary>
    public const int MesiRecenti = 36;
    /// <summary>Prove valide minime nel periodo recente per usarlo al posto dello storico.</summary>
    public const int MinimoRecente = 5;

    /// <summary>
    /// Chiave del «metodo» per la copertura PT: parametro + riferimento normativo, senza codice e revisione
    /// (decisione di Mirko 04/12/2026: quando cambia la revisione a volte cambia anche il codice, es. pH C664 e C671,
    /// ma è lo stesso metodo; un PT fatto con un codice copre anche l'altro).
    /// </summary>
    public static string ChiaveMetodoCopertura(ProvaPt m) => ChiaveMetodo(m.NomeParametro, m.RifBiblio);

    /// <summary>Chiave «parametro|riferimento normativo» (minuscole, spazi compattati): stesso metodo anche se cambiano codice e revisione.
    /// Usata anche dalla matrice dei rischi per unire le prove delle revisioni dello stesso metodo (06/12/2026).</summary>
    public static string ChiaveMetodo(string? parametro, string? rifBiblio)
    {
        static string N(string? s) => string.Join(' ', (s ?? "").ToLowerInvariant().Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        return N(parametro) + "|" + N(rifBiblio);
    }

    /// <summary>
    /// Metodi accreditati che NON contano nella copertura PT (decisione di Mirko, 04/12/2026), con il motivo; null se il
    /// metodo conta. Le superfici non sono accreditate come matrice (si prova il metodo); le acque in 250 ml e i metodi
    /// con «UC &gt; 1» sono gli stessi metodi già coperti; della Salmonella conta solo il metodo «250».
    /// Il testo controllato è parametro + metodo + dettagli + riferimento bibliografico.
    /// </summary>
    public static string? MotivoEsclusioneCopertura(ProvaPt m)
    {
        var t = string.Join(" ", new[] { m.NomeParametro, m.CodMetodo, m.DettagliMetodo, m.RifBiblio }.Where(x => x is not null)).ToLowerInvariant();
        bool Ha(string re) => System.Text.RegularExpressions.Regex.IsMatch(t, re);
        if (t.Contains("superfic")) return "superfici (si prova il metodo)";
        if (Ha(@"\buc\s*>\s*1")) return "UC > 1 (stesso metodo)";
        // 04/12/2026: nei nomi di ArcLab le unità campionarie sono scritte «5 U.C.», «2 U.C.»: conta solo «1 U.C.».
        foreach (System.Text.RegularExpressions.Match mu in System.Text.RegularExpressions.Regex.Matches(t, @"(\d+)\s*u\.?\s*c\b"))
            if (int.TryParse(mu.Groups[1].Value, out var nUc) && nUc > 1) return $"{nUc} U.C. (stesso metodo con più unità campionarie)";
        var salmonella = t.Contains("salmonell");
        if (salmonella) return t.Contains("250") ? null : "Salmonella diversa da 250";
        if (Ha(@"250\s*ml")) return "acque in 250 ml (stesso metodo)";
        return null;
    }

    /// <summary>OK se |z| ≤ 2; WARN se 2 &lt; |z| &lt; 3; FAIL se |z| ≥ 3.</summary>
    public static EsitoPt Esito(double z)
    {
        var a = Math.Abs(z);
        if (a <= 2) return EsitoPt.Ok;
        if (a < 3) return EsitoPt.Warn;
        return EsitoPt.Fail;
    }

    public static string Metodica(string? cod, string? dettagli, string? rev, DateTime? dataRev, string? rif)
    {
        var s = string.Join(" - ", new[] { cod?.Trim(), dettagli?.Trim() }.Where(x => !string.IsNullOrEmpty(x)));
        if (!string.IsNullOrWhiteSpace(rev)) s += $" - rev. n. {rev.Trim()}";
        if (dataRev is DateTime d) s += $" del {d:dd/MM/yy}";
        if (!string.IsNullOrWhiteSpace(rif)) s += " " + rif.Trim();
        return s;
    }

    /// <summary>
    /// Classe sulle percentuali usate: C se %FAIL ≥ 5% oppure %OK &lt; 85%; B se %OK &lt; 95%; altrimenti A.
    /// «n.d.» senza prove valide.
    /// </summary>
    public static string Classe(ContiPt c)
    {
        if (c.Valide == 0) return "n.d.";
        var ok = (double)c.Ok / c.Valide;
        var fail = (double)c.Fail / c.Valide;
        if (fail >= 0.05 || ok < 0.85) return "C";
        return ok < 0.95 ? "B" : "A";
    }

    /// <summary>Recupero: una C diventa A con almeno 3 prove OK dopo l'ultimo FAIL, B con almeno 1.</summary>
    public static string ClasseFinale(string classe, int recuperi) =>
        classe != "C" ? classe : recuperi >= 3 ? "A" : recuperi >= 1 ? "B" : "C";

    private static ContiPt Conta(IEnumerable<ProvaPt> prove)
    {
        var esiti = prove.Where(p => p.Z is not null).Select(p => Esito(p.Z!.Value)).ToList();
        return new ContiPt(esiti.Count, esiti.Count(e => e == EsitoPt.Ok), esiti.Count(e => e == EsitoPt.Warn), esiti.Count(e => e == EsitoPt.Fail));
    }

    /// <summary>
    /// Riepilogo per operatore e metodo delle prove indicate (già filtrate per periodo, esterni/interni, metodi).
    /// Periodo recente: <see cref="MesiRecenti"/> mesi prima della prova più recente di quel metodo (tutti gli operatori).
    /// Recuperi: prove OK con data successiva all'ultimo FAIL dell'operatore sul metodo.
    /// </summary>
    public static IReadOnlyList<RiepilogoPt> Riepilogo(IEnumerable<ProvaPt> prove)
    {
        var lista = prove.ToList();
        var ultimaPerMetodo = lista.Where(p => p.Data is not null).GroupBy(p => p.IdMetodo)
            .ToDictionary(g => g.Key, g => g.Max(p => p.Data!.Value));

        return lista.GroupBy(p => (p.IdOperatore, p.IdMetodo)).Select(g =>
        {
            var primo = g.First();
            var inizioRecente = ultimaPerMetodo.TryGetValue(g.Key.IdMetodo, out var u) ? u.AddMonths(-MesiRecenti) : DateTime.MinValue;
            var tutto = Conta(g);
            var recente = Conta(g.Where(p => p.Data is DateTime d && d >= inizioRecente));
            var usaRecente = recente.Valide >= MinimoRecente;
            var ultimoFail = g.Where(p => p.Z is double z && Esito(z) == EsitoPt.Fail && p.Data is not null).Max(p => p.Data);
            var recuperi = ultimoFail is DateTime f
                ? g.Count(p => p.Z is double z && Esito(z) == EsitoPt.Ok && p.Data is DateTime d && d > f)
                : 0;
            var classe = Classe(usaRecente ? recente : tutto);
            return new RiepilogoPt
            {
                IdOperatore = g.Key.IdOperatore,
                Operatore = primo.Operatore ?? "(senza operatore)",
                IdMetodo = g.Key.IdMetodo,
                Metodica = primo.Metodica,
                // Come nel report Access (verificato sul PDF del 04/12/2026): un circuito = una partecipazione (data + circuito),
                // per cui due prove dello stesso round contano un circuito; «Anni» = arco di anni dalla prima all'ultima prova.
                NCircuiti = g.Where(p => p.Z is not null)
                    .Select(p => $"{p.Data:yyyyMMdd}|{(p.Circuito ?? "").Trim().ToUpperInvariant()}")
                    .Distinct().Count(),
                Anni = g.Where(p => p.Z is not null && p.Data is not null).Select(p => p.Data!.Value.Year).DefaultIfEmpty().Max() is int amax && amax > 0
                    ? amax - g.Where(p => p.Z is not null && p.Data is not null).Min(p => p.Data!.Value.Year) + 1 : 0,
                Tutto = tutto,
                Recente = recente,
                UsaRecente = usaRecente,
                Recuperi = recuperi,
                UltimaProva = g.Max(p => p.Data),
                ClassePrestazione = classe,
                ClasseFinale = ClasseFinale(classe, recuperi)
            };
        })
        .OrderBy(r => r.Operatore, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(r => r.Metodica, StringComparer.CurrentCultureIgnoreCase)
        .ToList();
    }
}
