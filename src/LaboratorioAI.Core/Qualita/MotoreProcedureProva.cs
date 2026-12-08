using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.Qualita;

// 07/12/2026 Procedure di prova (PP) consultabili in LaboratorioAI, fase 1.
// Definizione: docs\definizioni\definizione-qualita-procedure-prova.md.
// Qui solo funzioni pure: riconoscono intestazione e sezioni a partire dai paragrafi
// già estratti dal Word (la lettura del .docx con OpenXml sta in LaboratorioAI.Documenti).

/// <summary>Tipo di una sezione della PP (salvato come numero nel database: non cambiare i valori).</summary>
public enum TipoSezionePp
{
    /// <summary>Rimandi fissi a IO/PRO (condizioni ambientali, sicurezza…).</summary>
    Rimando = 1,
    /// <summary>Materiale di riferimento (ceppi, MR).</summary>
    Riferimento = 2,
    /// <summary>Punto della norma o della procedura («Pagina 4, punto 8.1 …», «8.1 …»).</summary>
    PuntoNorma = 3,
    /// <summary>Riferimenti bibliografici.</summary>
    Bibliografia = 4,
    /// <summary>VERIFICA PRESTAZIONALE.</summary>
    VerificaPrestazionale = 5,
    /// <summary>STIMA DELL'INCERTEZZA.</summary>
    Incertezza = 6,
    /// <summary>Campionamento delle superfici (ISO 18593), nelle PP «superfici».</summary>
    Campionamento = 7,
    /// <summary>Tutto il resto (es. testo prima della prima sezione).</summary>
    Altro = 99,
}

/// <summary>Se il punto della norma è applicato, come scritto nella PP.</summary>
public enum ApplicatoPp
{
    /// <summary>La PP non dice niente.</summary>
    NonIndicato = 0,
    /// <summary>«Applicato, come …».</summary>
    Si = 1,
    /// <summary>«Non applicato».</summary>
    No = 2,
}

/// <summary>Come si presenta un blocco del corpo del Word.</summary>
public enum FormaBloccoPp
{
    /// <summary>Paragrafo normale.</summary>
    Paragrafo,
    /// <summary>Paragrafo puntato o numerato.</summary>
    Elenco,
    /// <summary>Tabella Word.</summary>
    Tabella,
    /// <summary>Testo di una casella di testo (di solito la didascalia di una figura).</summary>
    Didascalia,
}

/// <summary>
/// Un blocco del corpo del Word, già estratto: <paramref name="Html"/> è il contenuto del paragrafo
/// (senza &lt;p&gt;) oppure la tabella intera; le immagini sono segnaposto <c>&lt;img src="pp-img:N"&gt;</c>.
/// </summary>
public sealed record BloccoPp(FormaBloccoPp Forma, string Testo, string Html, bool Numerato, bool Grassetto);

/// <summary>Quello che si legge nell'intestazione del Word.</summary>
public sealed record IntestazionePp(
    string? Codice, string? Parametro, string? Matrice, string? Norma,
    int? NumeroRevisione, DateOnly? DataRevisione);

/// <summary>Una sezione riconosciuta.</summary>
public sealed record SezionePp(
    int Ordine, TipoSezionePp Tipo, string Titolo, string? Punto, int? Pagina,
    ApplicatoPp Applicato, string Testo, string Html, IReadOnlyList<string> Rimandi);

/// <summary>
/// Esito della lettura di una PP: intestazione, sezioni, avvisi per chi carica, e le proposte di matrice
/// e reparto da confermare nell'anteprima.
/// </summary>
public sealed record ProceduraLetta(
    IntestazionePp Intestazione, IReadOnlyList<SezionePp> Sezioni, IReadOnlyList<string> Avvisi,
    string? MatriceProposta, string RepartoProposto);

/// <summary>Un'immagine estratta dalla PP; nell'HTML è il segnaposto <c>pp-img:Numero</c>.</summary>
public sealed record ImmaginePp(int Numero, string TipoContenuto, byte[] Dati);

/// <summary>La PP letta dal Word: struttura, immagini e impronta SHA-256 del file.</summary>
public sealed record DocumentoPpLetto(ProceduraLetta Procedura, IReadOnlyList<ImmaginePp> Immagini, string Impronta);

/// <summary>Una PP vista dall'abbinamento ai metodi ArcLab.</summary>
public sealed record PpPerAbbinamento(int IdProceduraProva, string Codice, string Parametro, string? Norma, string? Matrice);

/// <summary>Un metodo accreditato di ArcLab visto dall'abbinamento alle PP.</summary>
public sealed record MetodoPerAbbinamento(int IdMetodo, string? NomeParametro, string? DettagliMetodo, string? RifBiblio);

/// <summary>
/// PP proposte per un metodo: una sola, più di una (da scegliere a mano) o nessuna. <paramref name="MatriceDiversa"/>:
/// le PP trovate hanno una matrice diversa da quella del metodo (es. metodo alimenti, unica PP «Superfici").
/// </summary>
public sealed record PropostaPp(IReadOnlyList<int> IdProcedure, bool MatriceDiversa = false)
{
    /// <summary>Da scegliere a mano: più PP che la matrice non separa, o matrice che non torna.</summary>
    public bool DaScegliere => IdProcedure.Count > 1 || (IdProcedure.Count == 1 && MatriceDiversa);
}

/// <summary>Esito del confronto di una sezione tra due revisioni.</summary>
public enum StatoConfrontoPp { Uguale, Cambiata, Aggiunta, Tolta }

/// <summary>Una riga del confronto tra la revisione scelta e la precedente.</summary>
public sealed record ConfrontoSezionePp(string Titolo, StatoConfrontoPp Stato, int? OrdineNuova);

/// <summary>Riconoscimento della struttura delle procedure di prova.</summary>
public static class MotoreProcedureProva
{
    private static readonly Regex ReCodice = new(@"P\s*P\s*(\d)\s*(\d)\s*-\s*(\d)\s*(\d)", RegexOptions.IgnoreCase);
    private static readonly Regex ReRevisione = new(@"N\D{0,2}?(\d{1,3})del(\d{1,2})/+(\d{1,2})/+(\d{2,4})", RegexOptions.IgnoreCase);
    private static readonly Regex ReSoloNumeroRevisione = new(@"REVISIONE:?N\D{0,2}?(\d{1,3})", RegexOptions.IgnoreCase);
    private static readonly Regex RePunto = new(@"^(?:pagina\s*(\d+)\s*,?)?.*?\b(?:punto\s*([a-z]?\d+(?:\.\d+)*|[a-z](?:\.\d+)+)|(allegato\s+[a-z]))\b", RegexOptions.IgnoreCase);
    private static readonly Regex ReNumerato = new(@"^(\d+(?:\.\d+)*)\.?\s+\S", RegexOptions.IgnoreCase);
    private static readonly Regex ReRimando = new(@"\b(IO|PRO|MOD)\b\.?\s*(?:N\s*[°º.]?\s*)?(\d{1,2}(?:\s*[-/]\s*\d{1,2})?)");
    private static readonly Regex ReMatrice = new(@"^(.*?)\s*\(([^()]*)\)\s*$");
    private static readonly Regex ReSpazi = new(@"\s+");

    private static readonly string[] TitoliRimando =
    [
        "condizioni ambientali", "manipolazione", "gestione apparecchiature",
        "metodi di registrazione", "misure di sicurezza", "procedura stima incertezza",
    ];

    // Parole che, tra parentesi dopo il parametro, indicano la matrice.
    private static readonly string[] ParoleMatrice = ["acqu", "superfic", "aliment", "swab", "tampon", "dipslide"];

    /// <summary>Testo con spazi uniformi, minuscolo, apostrofi normalizzati: per i confronti.</summary>
    public static string Normalizza(string? testo) =>
        ReSpazi.Replace((testo ?? "").Replace('’', '\'').Replace(' ', ' '), " ").Trim().ToLowerInvariant();

    private static string Pulisci(string? testo) => ReSpazi.Replace((testo ?? "").Replace(' ', ' '), " ").Trim();

    /// <summary>
    /// Legge l'intestazione dalle righe (paragrafi) dell'header del Word. Ricompone i numeri spezzati
    /// («N° 0 9 del 24 /0 3 /2 5») e ignora il vecchio percorso di rete del file.
    /// </summary>
    public static IntestazionePp LeggiIntestazione(IReadOnlyList<string> righe)
    {
        var r = righe.Select(Pulisci)
            .Where(x => x.Length > 0 && !x.Contains(":\\") && !x.StartsWith("\\\\")
                        && !x.EndsWith(".doc", StringComparison.OrdinalIgnoreCase)
                        && !x.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            .ToList();

        string? codice = null, parametro = null, matrice = null, norma = null;
        int? numero = null;
        DateOnly? data = null;

        var iCodice = r.FindIndex(x => ReCodice.IsMatch(x));
        if (iCodice >= 0)
        {
            var m = ReCodice.Match(r[iCodice]);
            codice = $"PP{m.Groups[1].Value}{m.Groups[2].Value}-{m.Groups[3].Value}{m.Groups[4].Value}";
            var resto = Pulisci(r[iCodice][(m.Index + m.Length)..]).Trim('|', '-', ' ');
            var iSeguente = iCodice + 1;
            if (resto.Length == 0 && iSeguente < r.Count && !EUnaRigaDiServizio(r[iSeguente]))
                resto = r[iSeguente++];
            // Parentesi aperta e chiusa nella riga dopo («… (Staphylococcus aureus e altre» + «specie)»).
            if (resto.Count(c => c == '(') > resto.Count(c => c == ')') && iSeguente < r.Count && !EUnaRigaDiServizio(r[iSeguente]))
                resto = resto + " " + r[iSeguente];
            if (resto.Length > 0) (parametro, matrice) = DividiMatrice(resto);

            // La norma sta tra «MARE.A srl» (o «PROCEDURA DI PROVA») e la riga del codice.
            var iInizio = r.FindLastIndex(iCodice, x => Normalizza(x).Contains("mare") || Normalizza(x).Contains("procedura di prova"));
            var righeNorma = r.Skip(iInizio + 1).Take(iCodice - iInizio - 1).Where(x => !EUnaRigaDiServizio(x)).ToList();
            if (righeNorma.Count > 0) norma = Pulisci(string.Join(" ", righeNorma).Replace("|", " "));
        }

        var rigaRev = r.FirstOrDefault(x => Normalizza(x).Contains("revisione"));
        if (rigaRev is not null)
        {
            var compatta = ReSpazi.Replace(rigaRev, "");
            var m = ReRevisione.Match(compatta);
            if (m.Success)
            {
                numero = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                var anno = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
                if (anno < 100) anno += 2000;
                var mese = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                var giorno = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                if (mese is >= 1 and <= 12 && giorno >= 1 && giorno <= DateTime.DaysInMonth(anno, mese))
                    data = new DateOnly(anno, mese, giorno);
            }
            else
            {
                var n = ReSoloNumeroRevisione.Match(compatta);
                if (n.Success) numero = int.Parse(n.Groups[1].Value, CultureInfo.InvariantCulture);
            }
        }

        return new IntestazionePp(codice, parametro, matrice, norma, numero, data);
    }

    private static bool EUnaRigaDiServizio(string riga)
    {
        var n = Normalizza(riga);
        return n.StartsWith("revisione") || n.StartsWith("pagina") || n.StartsWith("procedura di prova") || n.StartsWith("mare");
    }

    /// <summary>«Legionella spp (acque)» → («Legionella spp», «acque»); la parentesi è matrice solo se ne ha l'aria.</summary>
    public static (string Parametro, string? Matrice) DividiMatrice(string testo)
    {
        var t = Pulisci(testo);
        var m = ReMatrice.Match(t);
        if (m.Success && ParoleMatrice.Any(p => m.Groups[2].Value.Contains(p, StringComparison.OrdinalIgnoreCase)))
            return (m.Groups[1].Value.Trim(), m.Groups[2].Value.Trim());
        return (t, null);
    }

    /// <summary>Tipo, punto e pagina di una sezione dal suo titolo.</summary>
    public static (TipoSezionePp Tipo, string? Punto, int? Pagina) Classifica(string titolo)
    {
        var n = Normalizza(titolo);
        if (TitoliRimando.Any(n.StartsWith)) return (TipoSezionePp.Rimando, null, null);
        if (n.StartsWith("materiale di riferimento")) return (TipoSezionePp.Riferimento, null, null);
        if (n.StartsWith("verifica prestazionale")) return (TipoSezionePp.VerificaPrestazionale, null, null);
        if (EIncertezza(n)) return (TipoSezionePp.Incertezza, null, null);
        if (n.StartsWith("riferimenti bibliografici") || n.StartsWith("bibliografia")) return (TipoSezionePp.Bibliografia, null, null);

        var p = RePunto.Match(n);
        if (p.Success)
        {
            int? pagina = p.Groups[1].Success ? int.Parse(p.Groups[1].Value, CultureInfo.InvariantCulture) : null;
            var punto = p.Groups[2].Success ? p.Groups[2].Value.ToUpperInvariant() : "Allegato " + p.Groups[3].Value[^1..].ToUpperInvariant();
            return (TipoSezionePp.PuntoNorma, punto, pagina);
        }
        var num = ReNumerato.Match(n);
        if (num.Success) return (TipoSezionePp.PuntoNorma, num.Groups[1].Value, null);
        // Dopo i punti: «Pagina 4, punto 8 Campionamento» resta un punto della norma.
        if (n.StartsWith("campionamento")) return (TipoSezionePp.Campionamento, null, null);
        return (TipoSezionePp.Altro, null, null);
    }

    private static bool EIncertezza(string normalizzato) =>
        normalizzato.StartsWith("stima dell") && normalizzato.Contains("incertezza");

    /// <summary>«Non applicato» / «Applicato, come …» all'inizio del testo della sezione.</summary>
    public static ApplicatoPp Applicato(string testo)
    {
        var n = Normalizza(testo);
        if (n.StartsWith("non applicat")) return ApplicatoPp.No;
        if (n.StartsWith("applicat")) return ApplicatoPp.Si;
        return ApplicatoPp.NonIndicato;
    }

    /// <summary>Codici IO/PRO/MOD citati nel testo, normalizzati («IO 07-08», «PRO 04»), senza ripetizioni.</summary>
    public static IReadOnlyList<string> Rimandi(string testo) =>
        ReRimando.Matches(testo)
            .Select(m => $"{m.Groups[1].Value} {ReSpazi.Replace(m.Groups[2].Value, "").Replace('/', '-')}")
            .Distinct()
            .ToList();

    private static bool ETitoloForte(BloccoPp b, string n) =>
        b.Forma != FormaBloccoPp.Tabella && b.Grassetto && (n == "verifica prestazionale" || EIncertezza(n));

    /// <summary>
    /// Divide il corpo in sezioni. Apre una sezione un paragrafo puntato in grassetto, oppure
    /// «VERIFICA PRESTAZIONALE» / «STIMA DELL'INCERTEZZA» in grassetto. Dopo la verifica prestazionale
    /// i puntati in grassetto (elenchi nelle formule) non aprono più sezioni.
    /// </summary>
    public static IReadOnlyList<SezionePp> Sezioni(IReadOnlyList<BloccoPp> blocchi)
    {
        var sezioni = new List<(string Titolo, List<BloccoPp> Blocchi)>();
        var dopoVerifica = false;

        foreach (var b in blocchi)
        {
            var n = Normalizza(b.Testo);
            if (n.Length == 0 && !b.Html.Contains("<img") && b.Forma != FormaBloccoPp.Tabella) continue;
            if (sezioni.Count == 0 && b.Grassetto && n.StartsWith("integrazioni e specifiche")) continue;

            var forte = ETitoloForte(b, n);
            var apre = forte
                       || (!dopoVerifica && b.Numerato && b.Grassetto && b.Forma != FormaBloccoPp.Tabella)
                       || (b.Grassetto && b.Forma == FormaBloccoPp.Paragrafo && (n == "riferimenti bibliografici" || n == "bibliografia"));
            if (apre)
            {
                sezioni.Add((Pulisci(b.Testo), []));
                if (forte) dopoVerifica = true;
                continue;
            }
            if (sezioni.Count == 0) sezioni.Add(("Premessa", []));
            sezioni[^1].Blocchi.Add(b);
        }

        var esito = new List<SezionePp>();
        foreach (var (titolo, contenuto) in sezioni)
        {
            var (tipo, punto, pagina) = titolo == "Premessa" ? (TipoSezionePp.Altro, null, null) : Classifica(titolo);
            var testo = string.Join("\n", contenuto.Select(c => c.Testo).Where(t => t.Trim().Length > 0));
            esito.Add(new SezionePp(esito.Count + 1, tipo, titolo, punto, pagina,
                tipo == TipoSezionePp.PuntoNorma ? Applicato(testo) : ApplicatoPp.NonIndicato,
                testo, ComponiHtml(contenuto), Rimandi(testo)));
        }
        return esito;
    }

    /// <summary>HTML della sezione: paragrafi, elenchi raggruppati in &lt;ul&gt;, tabelle, didascalie.</summary>
    public static string ComponiHtml(IEnumerable<BloccoPp> blocchi)
    {
        var sb = new StringBuilder();
        var inElenco = false;
        foreach (var b in blocchi)
        {
            if (b.Forma == FormaBloccoPp.Elenco && !inElenco) { sb.Append("<ul>"); inElenco = true; }
            if (b.Forma != FormaBloccoPp.Elenco && inElenco) { sb.Append("</ul>"); inElenco = false; }
            switch (b.Forma)
            {
                case FormaBloccoPp.Elenco: sb.Append("<li>").Append(b.Html).Append("</li>"); break;
                case FormaBloccoPp.Tabella: sb.Append(b.Html); break;
                case FormaBloccoPp.Didascalia: sb.Append("<p class=\"pp-didascalia\">").Append(b.Html).Append("</p>"); break;
                default: sb.Append("<p>").Append(b.Html).Append("</p>"); break;
            }
        }
        if (inElenco) sb.Append("</ul>");
        return sb.ToString();
    }

    /// <summary>Codifica HTML di un pezzo di testo.</summary>
    /// <remarks>Solo &amp; &lt; &gt; &quot;: le lettere accentate e i simboli (°, µ) restano leggibili, per la ricerca e i rimandi.</remarks>
    public static string Html(string testo) =>
        testo.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>
    /// Lettura completa: intestazione, sezioni e avvisi per l'anteprima del caricamento.
    /// <paramref name="nomeFile"/> serve a confrontare codice e revisione del nome con quelli dell'intestazione.
    /// </summary>
    public static ProceduraLetta Analizza(IReadOnlyList<string> righeIntestazione, IReadOnlyList<BloccoPp> blocchi, string? nomeFile)
    {
        var intestazione = LeggiIntestazione(righeIntestazione);
        var sezioni = Sezioni(blocchi);
        var avvisi = new List<string>();

        if (intestazione.Codice is null) avvisi.Add("Codice della PP non trovato nell'intestazione.");
        if (intestazione.NumeroRevisione is null) avvisi.Add("Numero di revisione non trovato nell'intestazione.");
        else if (intestazione.DataRevisione is null) avvisi.Add("Data della revisione non letta nell'intestazione.");
        var rigaRevisione = righeIntestazione.FirstOrDefault(x => Normalizza(x).Contains("revisione"));
        if (rigaRevisione is not null && ReSpazi.Replace(rigaRevisione, "").Contains("//"))
            avvisi.Add($"Data della revisione scritta male nell'intestazione: «{Pulisci(rigaRevisione)}».");
        if (intestazione.Norma is null) avvisi.Add("Norma non trovata nell'intestazione.");
        if (intestazione.Parametro is null) avvisi.Add("Parametro non trovato nell'intestazione.");

        if (!string.IsNullOrWhiteSpace(nomeFile))
        {
            var mc = ReCodice.Match(nomeFile);
            var codiceFile = mc.Success ? $"PP{mc.Groups[1].Value}{mc.Groups[2].Value}-{mc.Groups[3].Value}{mc.Groups[4].Value}" : null;
            if (codiceFile is not null && intestazione.Codice is not null && codiceFile != intestazione.Codice)
                avvisi.Add($"Il nome del file dice {codiceFile}, l'intestazione {intestazione.Codice}.");
            var mr = Regex.Match(nomeFile, @"rev\.?\s*(\d{1,3})", RegexOptions.IgnoreCase);
            if (mr.Success && intestazione.NumeroRevisione is int rev && int.Parse(mr.Groups[1].Value, CultureInfo.InvariantCulture) != rev)
                avvisi.Add($"Il nome del file dice revisione {int.Parse(mr.Groups[1].Value, CultureInfo.InvariantCulture)}, l'intestazione {rev}.");
        }

        if (sezioni.Count == 0) avvisi.Add("Nessuna sezione riconosciuta.");
        if (!sezioni.Any(s => s.Tipo == TipoSezionePp.VerificaPrestazionale)) avvisi.Add("Manca la sezione VERIFICA PRESTAZIONALE.");
        if (!sezioni.Any(s => s.Tipo == TipoSezionePp.Incertezza)) avvisi.Add("Manca la sezione STIMA DELL'INCERTEZZA.");
        var rimandi = sezioni.Count(s => s.Tipo == TipoSezionePp.Rimando);
        if (sezioni.Count > 0 && rimandi < TitoliRimando.Length) avvisi.Add($"Rimandi fissi trovati: {rimandi} su {TitoliRimando.Length}.");
        foreach (var s in sezioni.Where(s => s.Tipo == TipoSezionePp.Altro))
            avvisi.Add($"Sezione non riconosciuta: «{Accorcia(s.Titolo)}».");
        // Vuota va bene se è il titolo di un capitolo seguito dai suoi sottopunti («8 Procedura» → «8.1 …»).
        for (var i = 0; i < sezioni.Count; i++)
        {
            var s = sezioni[i];
            if (s.Tipo == TipoSezionePp.Altro || s.Testo.Trim().Length > 0 || s.Html.Contains("<img") || s.Html.Contains("<table")) continue;
            var seguente = i + 1 < sezioni.Count ? sezioni[i + 1].Punto : null;
            if (s.Punto is not null && seguente is not null && seguente.StartsWith(s.Punto + ".")) continue;
            avvisi.Add($"Sezione vuota: «{Accorcia(s.Titolo)}».");
        }
        // Stesso punto due volte. Si separano i punti con la pagina (della norma) da quelli senza (della procedura):
        // nelle PP delle superfici convivono i punti della ISO 18593 e quelli della procedura AFNOR.
        foreach (var g in sezioni.Where(s => s.Punto is not null).GroupBy(s => (s.Punto, s.Pagina is null)).Where(g => g.Count() > 1))
            avvisi.Add($"Punto {g.Key.Punto} usato {g.Count()} volte: " + string.Join(" / ", g.Select(s => $"«{Accorcia(s.Titolo)}»")) + ".");

        var matrice = MatriceProposta(intestazione, sezioni);
        if (matrice is null) avvisi.Add("Matrice non indicata nell'intestazione: va scelta a mano.");
        return new ProceduraLetta(intestazione, sezioni, avvisi, matrice, RepartoProposto(intestazione.Parametro));
    }

    /// <summary>
    /// Matrice proposta. Le PP con la sezione di campionamento delle superfici (ISO 18593) sono le versioni
    /// «superfici» (coppie con la stessa norma: 46/50, 55/60, 56/59, 68/69): si propone «Superfici».
    /// Altrimenti quella dell'intestazione, con l'iniziale maiuscola. Decisione di Mirko del 07/12/2026.
    /// </summary>
    public static string? MatriceProposta(IntestazionePp intestazione, IReadOnlyList<SezionePp> sezioni)
    {
        if (sezioni.Any(s => s.Tipo == TipoSezionePp.Campionamento)) return "Superfici";
        var m = intestazione.Matrice?.Trim();
        if (string.IsNullOrEmpty(m)) return null;
        if (m.StartsWith("superfic", StringComparison.OrdinalIgnoreCase)) return "Superfici";
        if (m.StartsWith("acqu", StringComparison.OrdinalIgnoreCase)) return "Acque"; // «acqua» e «acque»: un solo nome
        return char.ToUpperInvariant(m[0]) + m[1..];
    }

    private static readonly string[] ParoleChimica =
        ["ph", "conducibilit", "ammonio", "nitrat", "nitrit", "clor", "durezza", "torbidit", "ossidabilit", "fosfat", "solfat", "ferro", "mangan"];

    /// <summary>Reparto proposto dal parametro: «Chimica» per i parametri chimici noti, altrimenti «Microbiologia».</summary>
    public static string RepartoProposto(string? parametro)
    {
        var parole = Normalizza(parametro).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parole.Any(p => ParoleChimica.Any(c => p == c || (c.Length > 2 && p.StartsWith(c)))) ? "Chimica" : "Microbiologia";
    }

    private static string Accorcia(string s) => s.Length <= 60 ? s : s[..57] + "…";

    // ── Abbinamento ai metodi ArcLab ─────────────────────────────────────────────────────────────────────────────

    private static readonly Regex ReCodiceNorma = new(@"\d[\d/.\-]*\d");
    private static readonly Regex RePrefissoMatrice = new(@"^\s*\(([^()]*)\)\s*");
    private static readonly HashSet<string> ParoleVuote =
        ["conta", "batteri", "ricerca", "spp", "acqua", "acque", "superfici", "positiva", "positivi", "positivo", "della", "delle"];

    /// <summary>
    /// Il «numero» della norma, senza l'anno: «UNI EN ISO 4833-2:2013» → «4833-2», «AFNOR 3M 01/06-09/97» → «01/06-09/97»,
    /// «NordVal Compact dry EC n.36 2008» → «36». Così PP e ArcLab si riconoscono anche con l'anno o il prefisso diverso.
    /// </summary>
    public static string? CodiceNorma(string? norma)
    {
        if (string.IsNullOrWhiteSpace(norma)) return null;
        var t = Regex.Replace(norma, "#.*?#", "");
        var m = ReCodiceNorma.Match(t);
        return m.Success ? m.Value : null;
    }

    /// <summary>Matrice del metodo ArcLab dal prefisso del parametro: «(Acqua) …» → «Acque», «(Superfici) …» → «Superfici», nessuno → null (alimenti).</summary>
    public static string? MatriceMetodo(string? nomeParametro)
    {
        var m = RePrefissoMatrice.Match(nomeParametro ?? "");
        if (!m.Success) return null;
        var v = m.Groups[1].Value.Trim();
        if (v.StartsWith("acqu", StringComparison.OrdinalIgnoreCase)) return "Acque";
        if (v.StartsWith("superfic", StringComparison.OrdinalIgnoreCase)) return "Superfici";
        return v.Length == 0 ? null : char.ToUpperInvariant(v[0]) + v[1..];
    }

    // Parole significative del parametro; se non ce n'è nessuna di 4 lettere (es. «pH») valgono anche quelle corte.
    private static HashSet<string> Parole(string? testo)
    {
        var tutte = Regex.Split(Normalizza(RePrefissoMatrice.Replace(testo ?? "", "")).Replace("glucoronidasi", "glucuronidasi"), @"[^\p{L}\p{N}]+")
            .Where(p => p.Length >= 2 && !ParoleVuote.Contains(p)).ToList();
        var lunghe = tutte.Where(p => p.Length >= 4).ToHashSet();
        return lunghe.Count > 0 ? lunghe : tutte.ToHashSet();
    }

    /// <summary>
    /// PP proposte per un metodo ArcLab: stessa norma (senza l'anno) e almeno una parola del parametro in comune.
    /// Poi decide la matrice (metodo «(Superfici)» → «Superfici», «(Acqua)» → «Acque», senza prefisso → «Alimenti»):
    /// prima le PP con la stessa matrice, poi quelle senza matrice indicata; se restano solo PP con un'altra matrice
    /// si propongono ma da scegliere a mano. Se restano più PP, si propongono tutte e si sceglie a mano
    /// (decisione di Mirko del 07/12/2026).
    /// </summary>
    public static PropostaPp ProponiPp(MetodoPerAbbinamento metodo, IEnumerable<PpPerAbbinamento> procedure)
    {
        var norma = CodiceNorma(metodo.RifBiblio);
        if (norma is null) return new PropostaPp([]);
        var paroleMetodo = Parole(metodo.NomeParametro);
        paroleMetodo.UnionWith(Parole(metodo.DettagliMetodo));
        var candidate = procedure
            .Where(p => CodiceNorma(p.Norma) == norma && Parole(p.Parametro).Overlaps(paroleMetodo))
            .ToList();
        if (candidate.Count == 0) return new PropostaPp([]);
        var matrice = MatriceMetodo(metodo.NomeParametro) ?? "Alimenti";
        var uguali = candidate.Where(p => string.Equals(p.Matrice, matrice, StringComparison.OrdinalIgnoreCase)).ToList();
        if (uguali.Count > 0) return new PropostaPp(uguali.Select(p => p.IdProceduraProva).ToList());
        var senza = candidate.Where(p => string.IsNullOrWhiteSpace(p.Matrice)).ToList();
        if (senza.Count > 0) return new PropostaPp(senza.Select(p => p.IdProceduraProva).ToList());
        return new PropostaPp(candidate.Select(p => p.IdProceduraProva).ToList(), MatriceDiversa: true);
    }

    // ── Confronto tra revisioni ─────────────────────────────────────────────────────────────────────────────────

    private static string ChiaveSezione(SezionePp s) =>
        $"{(int)s.Tipo}|{(s.Punto is not null && s.Tipo == TipoSezionePp.PuntoNorma ? s.Punto : Normalizza(s.Titolo))}";

    /// <summary>
    /// Sezioni cambiate, aggiunte e tolte tra la revisione precedente e quella scelta. Si abbinano per tipo e punto
    /// (o titolo); il testo si confronta senza badare a spazi e maiuscole.
    /// </summary>
    public static IReadOnlyList<ConfrontoSezionePp> Confronta(IReadOnlyList<SezionePp> precedente, IReadOnlyList<SezionePp> nuova)
    {
        static List<(string Chiave, SezionePp S)> ConChiave(IReadOnlyList<SezionePp> l)
        {
            var conteggi = new Dictionary<string, int>();
            return l.Select(s =>
            {
                var k = ChiaveSezione(s);
                conteggi[k] = conteggi.GetValueOrDefault(k) + 1;
                return (conteggi[k] == 1 ? k : $"{k}#{conteggi[k]}", s);
            }).ToList();
        }
        var vecchie = ConChiave(precedente).ToDictionary(x => x.Chiave, x => x.S);
        var esito = new List<ConfrontoSezionePp>();
        var viste = new HashSet<string>();
        foreach (var (k, s) in ConChiave(nuova))
        {
            viste.Add(k);
            if (!vecchie.TryGetValue(k, out var v)) esito.Add(new(s.Titolo, StatoConfrontoPp.Aggiunta, s.Ordine));
            else esito.Add(new(s.Titolo, Normalizza(v.Testo) == Normalizza(s.Testo) ? StatoConfrontoPp.Uguale : StatoConfrontoPp.Cambiata, s.Ordine));
        }
        foreach (var (k, v) in ConChiave(precedente).Where(x => !viste.Contains(x.Chiave)))
            esito.Add(new(v.Titolo, StatoConfrontoPp.Tolta, null));
        return esito;
    }

    // ── Evidenziazioni nell'HTML delle sezioni ───────────────────────────────────────────────────────────────────

    private static readonly Regex ReTag = new("(<[^>]*>)");

    // Applica una sostituzione solo al testo, mai dentro i tag (es. src="pp-img:3").
    private static string SoloTesto(string html, Func<string, string> sostituisci) =>
        string.Concat(ReTag.Split(html).Select(pezzo => pezzo.StartsWith('<') ? pezzo : sostituisci(pezzo)));

    /// <summary>Mette in evidenza i rimandi IO/PRO/MOD nel testo della sezione.</summary>
    public static string EvidenziaRimandi(string html) =>
        SoloTesto(html, t => ReRimando.Replace(t, m => $"<mark class=\"pp-rimando\">{m.Value}</mark>"));

    /// <summary>Mette in evidenza una parola cercata (maiuscole indifferenti) nel testo della sezione.</summary>
    public static string Evidenzia(string html, string? parola)
    {
        if (string.IsNullOrWhiteSpace(parola)) return html;
        var re = new Regex(Regex.Escape(Html(parola.Trim())), RegexOptions.IgnoreCase);
        return SoloTesto(html, t => re.Replace(t, m => $"<mark class=\"pp-trovato\">{m.Value}</mark>"));
    }

    /// <summary>Pezzo di testo intorno alla parola cercata, già codificato HTML e con la parola evidenziata.</summary>
    public static string Estratto(string testo, string parola, int intorno = 90)
    {
        var t = Pulisci(testo);
        var i = t.IndexOf(parola.Trim(), StringComparison.OrdinalIgnoreCase);
        if (i < 0) return Html(t.Length <= intorno * 2 ? t : t[..(intorno * 2)] + "…");
        var da = Math.Max(0, i - intorno);
        var a = Math.Min(t.Length, i + parola.Trim().Length + intorno);
        var pezzo = (da > 0 ? "…" : "") + t[da..a] + (a < t.Length ? "…" : "");
        return Evidenzia(Html(pezzo), parola);
    }
}
