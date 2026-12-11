using System.Text.RegularExpressions;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.TitoliCliente;

namespace LaboratorioAI.Core.Offerte;

/// <summary>
/// Regole del 10/12/2026 sui laboratori esterni (subappalto), decise da Mirko dopo la segnalazione di Zatterin.
/// <list type="bullet">
/// <item>Un laboratorio esterno è usabile in subappalto solo se in ArcLab è <b>Attivo</b> e ha la <b>Frase</b>.</item>
/// <item>Dove il cliente vede un metodo in subappalto: mai il nome del laboratorio; solo il simbolo § e la nota
/// «Frase di ArcLab, esattamente com'è + testo fisso». Mai «accreditato MARE.A».</item>
/// </list>
/// </summary>
public static class RegolaLaboratorioSubappalto
{
    public const string MessaggioNonAttivo = "Laboratorio esterno non attivo in ArcLab";
    public const string MessaggioSenzaFrase = "Laboratorio non qualificato: manca la Frase in ArcLab";

    /// <summary>Testo fisso dopo la Frase di ArcLab nella nota § per il cliente.</summary>
    public const string SuffissoNota = " – prova non accreditata dal nostro Laboratorio";

    /// <summary>Perché il laboratorio non si può usare in subappalto; <c>null</c> se si può.</summary>
    public static string? MotivoNonUsabile(bool attivo, string? frase) =>
        !attivo ? MessaggioNonAttivo
        : string.IsNullOrWhiteSpace(frase) ? MessaggioSenzaFrase
        : null;

    /// <summary>Simbolo del laboratorio nella colonna «Accr.»: «§» se nel documento ce n'è uno solo, «§N» se sono più d'uno.</summary>
    public static string Simbolo(int totaleLaboratori, int numero) => totaleLaboratori > 1 ? "§" + numero : "§";

    /// <summary>
    /// Nota § per il cliente: la Frase di ArcLab esattamente com'è (solo gli spazi in testa e in coda tolti) + testo fisso.
    /// Non riceve il nome del laboratorio, quindi non lo può scrivere. Senza Frase il laboratorio non è usabile e il
    /// documento non si può inviare (il caso resta solo in una bozza o in un Ordine letto da ArcLab): la nota dice solo
    /// «prova in subappalto», senza alcun dato del laboratorio.
    /// </summary>
    public static string Nota(string? fraseArcLab) =>
        (string.IsNullOrWhiteSpace(fraseArcLab) ? "prova in subappalto" : fraseArcLab.Trim()) + SuffissoNota;
}

/// <summary>
/// Unico punto che compone i testi dei laboratori esterni per i documenti del cliente (10/12/2026): offerta PDF e Word,
/// offerte sul portale, Ordine di accettazione, ordine dei privati, contratto di consulenza. I generatori lo ricevono
/// come parametro obbligatorio, quindi un documento nuovo non può dimenticarlo.
/// <list type="bullet">
/// <item><see cref="Nota"/>: la nota § con la Frase attuale di ArcLab.</item>
/// <item><see cref="Pulisci"/>: toglie i nomi dei laboratori da titoli e metodi (es. «Alimenti (VP,VC) EPTA»), che
/// in ArcLab spesso li contengono, e ripulisce «( + )», «+ )», parentesi vuote e doppi spazi.</item>
/// <item><see cref="MotivoNonUsabile"/>: regola Attivo + Frase.</item>
/// </list>
/// Le parole da togliere vengono dai nomi di tutti i laboratori ArcLab (attivi e no) e dalle parole chiave della
/// pagina «Sigle laboratori esterni».
/// 11/12/2026: porta anche i titoli confermati dei controlli (<see cref="TitoloControllo"/>), così ogni documento per
/// il cliente li riceve dallo stesso oggetto che già usa per la pulizia.
/// </summary>
public sealed class LaboratoriEsterniPerCliente
{
    private readonly Dictionary<int, VoceLaboratorioEsterno> _perId;
    private readonly Regex? _nomi;
    private readonly Regex? _numeri;

    private readonly Dictionary<int, TitoloConfermatoCliente> _titoli;

    public LaboratoriEsterniPerCliente(IEnumerable<VoceLaboratorioEsterno> laboratori, IEnumerable<string>? paroleAggiuntive = null,
        IEnumerable<TitoloConfermatoCliente>? titoliConfermati = null)
    {
        _titoli = (titoliConfermati ?? []).Where(t => !string.IsNullOrWhiteSpace(t.Titolo))
            .GroupBy(t => t.IdControllo).ToDictionary(g => g.Key, g => g.First());
        var elenco = laboratori.ToList();
        _perId = elenco.GroupBy(l => l.Id).ToDictionary(g => g.Key, g => g.First());

        Parole = elenco.SelectMany(l => ParoleDaNome(l.Nome))
            .Concat((paroleAggiuntive ?? Array.Empty<string>()).Select(p => p.Trim()).Where(p => p.Length >= 3))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(p => p.Length)   // prima le più lunghe: «EPTA NORD» prima di «EPTA»
            .ToList();

        if (Parole.Count > 0)
        {
            var alternative = string.Join("|", Parole.Select(p => Regex.Replace(Regex.Escape(p), @"(\\ )+", @"\s+")));
            _nomi = new Regex(@"(?<![\p{L}\p{N}])(?:" + alternative + @")(?![\p{L}\p{N}])",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        }

        // 10/12/2026 (Mirko): numeri di accreditamento dei laboratori. 11/12/2026: dalla colonna NumeroAccredia e dalla
        // lista fissa dei numeri vecchi (NumeriAccreditamentoStorici), non più dal nome ArcLab, da cui Mirko li ha tolti.
        // Si tolgono con o senza zeri iniziali, ma solo se preceduti da «n», «n°», «n.», «nr», «numero» o scritti con gli
        // zeri (es. «0282»): «282» da solo resta.
        Numeri = elenco.SelectMany(l => NumeriDa(l.NumeroAccredia).Concat(NumeriAccreditamentoStorici.Di(l.Id).SelectMany(NumeriDa)))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(n => n.Length).ToList();
        if (Numeri.Count > 0)
        {
            var alt = string.Join("|", Numeri.Select(Regex.Escape));
            _numeri = new Regex(@"(?<![\p{L}\p{N}])(?:(?:n|nr|num|numero)\s*[.°º]?\s*0*(?:" + alt + @")|0+(?:" + alt + @"))(?![\p{L}\p{N}])",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        }
    }

    /// <summary>Numeri di accreditamento dei laboratori, senza zeri iniziali (es. «282», «183L»).</summary>
    public IReadOnlyList<string> Numeri { get; }

    private static readonly Regex CifreNumero = new(@"(?<![\p{L}\p{N}])0*(\d{2,5}[A-Za-z]?)(?![\p{L}\p{N}])", RegexOptions.CultureInvariant);

    private static IEnumerable<string> NumeriDa(string? numero) =>
        string.IsNullOrWhiteSpace(numero) ? [] : CifreNumero.Matches(numero.Trim()).Select(m => m.Groups[1].Value).Where(n => n.TrimStart('0').Length >= 2);

    /// <summary>Vero se il testo contiene il numero di accreditamento di un laboratorio o «numero accreditamento».</summary>
    public bool ContieneNumeroAccreditamento(string? testo) =>
        !string.IsNullOrWhiteSpace(testo) && (FrasiAccreditamento.IsMatch(testo) || (_numeri?.IsMatch(testo) ?? false));

    /// <summary>Le parole (nomi e parti di nome) che non devono comparire nei documenti per il cliente.</summary>
    public IReadOnlyList<string> Parole { get; }

    /// <summary>Laboratorio ArcLab per id, se conosciuto.</summary>
    public VoceLaboratorioEsterno? Laboratorio(int? id) => id is int i && _perId.TryGetValue(i, out var l) ? l : null;

    /// <summary>Regola Attivo + Frase per un laboratorio ArcLab; un id sconosciuto non è usabile.</summary>
    public string? MotivoNonUsabile(int id) =>
        _perId.TryGetValue(id, out var l) ? RegolaLaboratorioSubappalto.MotivoNonUsabile(l.Attivo, l.Frase) : "Laboratorio esterno non trovato in ArcLab";

    /// <summary>
    /// Nota § per il cliente. Usa la Frase attuale di ArcLab del laboratorio; se il laboratorio non è noto (Ordine
    /// letto da ArcLab senza id) usa la Frase già presente nel documento.
    /// </summary>
    public string Nota(int? idLaboratorio, string? fraseNelDocumento)
    {
        var attuale = Laboratorio(idLaboratorio)?.Frase;
        return RegolaLaboratorioSubappalto.Nota(string.IsNullOrWhiteSpace(attuale) ? fraseNelDocumento : attuale);
    }

    /// <summary>Nomi di laboratorio trovati nel testo (per l'avviso agli operatori).</summary>
    public IReadOnlyList<string> Trovati(string? testo) =>
        _nomi is null || string.IsNullOrWhiteSpace(testo) ? Array.Empty<string>()
        : _nomi.Matches(testo).Select(m => m.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>True se il testo contiene il nome di un laboratorio esterno.</summary>
    public bool Contiene(string? testo) => Trovati(testo).Count > 0;

    /// <summary>
    /// Testo per il cliente senza nomi di laboratori esterni. <c>null</c> resta <c>null</c>; se dopo la pulizia non resta
    /// niente torna <c>null</c>, così il generatore usa il testo successivo (es. Denominazione → Descrizione → «—»).
    /// </summary>
    /// <summary>
    /// 10/12/2026 (Mirko, prima della pubblicazione): sulle righe in subappalto, oltre al nome del laboratorio, si tolgono
    /// dal titolo e dal metodo le parole di accreditamento («accreditata/o/e/i», «accr.», «accred.», anche precedute da
    /// «non»): per il subappalto l'unica indicazione è la nota § con la Frase. Con <paramref name="subappalto"/> falso è
    /// uguale a <see cref="Pulisci(string?)"/>.
    /// </summary>
    public string? Pulisci(string? testo, bool subappalto)
    {
        var t = Pulisci(testo);
        if (!subappalto || t is null || (!ParoleAccreditamento.IsMatch(t) && !ContieneNumeroAccreditamento(t))) return t;
        // 10/12/2026: prima le frasi («presso laboratorio n°0282», «(numero accreditamento)»), poi i numeri, poi le parole.
        var righe = t.Split('\n').Select(r =>
        {
            var x = FrasiAccreditamento.Replace(r, " ");
            if (_numeri is not null) x = _numeri.Replace(x, " ");
            x = ParoleAccreditamento.Replace(x, " ");
            return x == r ? r : Ripulisci(x);
        });
        var pulito = string.Join("\n", righe).Trim();
        return pulito.Length == 0 ? null : pulito;
    }

    /// <summary>
    /// 10/12/2026 (Mirko): frasi che indicano il laboratorio o il suo accreditamento: «presso (il) laboratorio (esterno)
    /// n°…», «(numero accreditamento)», «numero/n./n°/nr. (di) accreditamento». «Accreditamento ACCREDIA» da solo resta.
    /// </summary>
    private static readonly Regex FrasiAccreditamento = new(
        @"presso\s+(?:il\s+)?laboratorio(?:\s+esterno)?\s+(?:n|nr|num|numero)\s*[.°º]?\s*[\w/]+"
        + @"|\(\s*(?:numero|num\.?|nr\.?|n\s*[.°º]?)\s*(?:di\s+)?accreditamento\s*\)"
        + @"|(?<![\p{L}\p{N}])(?:numero|num\.?|nr\.?|n\s*[.°º]?)\s*(?:di\s+)?accreditamento(?![\p{L}\p{N}])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// 11/12/2026 (Mirko, decisione 2): titolo del controllo per il cliente. Se il controllo ha un titolo confermato e il
    /// testo nel documento è ancora quello di ArcLab (o è vuoto), va il titolo confermato; se l'operatore ha scritto una
    /// descrizione sua, resta la sua, ripulita come sempre. Senza titolo confermato: il testo ripulito, come prima.
    /// </summary>
    public string? TitoloControllo(int? idControllo, string? testoNelDocumento, bool subappalto)
    {
        if (idControllo is int id && _titoli.TryGetValue(id, out var t)
            && (string.IsNullOrWhiteSpace(testoNelDocumento)
                || TitoliNeiDocumenti.StessoTesto(testoNelDocumento, t.TitoloArcLabAllaConferma)
                || TitoliNeiDocumenti.StessoTesto(testoNelDocumento, t.Titolo)))
            return Pulisci(t.Titolo.Trim(), subappalto);
        return Pulisci(testoNelDocumento, subappalto);
    }

    /// <summary>Vero se il controllo ha un titolo confermato (per i test e per gli avvisi).</summary>
    public bool HaTitoloConfermato(int? idControllo) => idControllo is int id && _titoli.ContainsKey(id);

    /// <summary>Vero se il testo contiene una parola di accreditamento (per l'elenco dei controlli da rinominare).</summary>
    public static bool ContieneAccreditamento(string? testo) => testo is not null && ParoleAccreditamento.IsMatch(testo);

    private static readonly Regex ParoleAccreditamento = new(
        @"(?<![\p{L}\p{N}])(?:non\s+)?(?:accreditat[aeio](?![\p{L}\p{N}])|accred\.|accr\.)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public string? Pulisci(string? testo)
    {
        if (testo is null) return null;
        if (_nomi is null || !_nomi.IsMatch(testo)) return testo;
        // Riga per riga, così le note su più righe restano su più righe.
        var righe = testo.Split('\n').Select(r => _nomi.IsMatch(r) ? Ripulisci(_nomi.Replace(r.TrimEnd('\r'), " ")) : r.TrimEnd('\r'));
        var t = string.Join("\n", righe).Trim();
        return t.Length == 0 ? null : t;
    }

    // ── pulizia dei segni rimasti dopo aver tolto il nome ────────────────────────────────────────────────
    private static readonly (Regex Da, string A)[] Sistemazioni =
    {
        (new Regex(@"\(\s*[+&,;/\-–]*\s*\)"), " "),                                // ( + )  ( )  ()
        (new Regex(@"\[\s*[+&,;/\-–]*\s*\]"), " "),                                // [ + ]  []
        (new Regex(@"\(\s*[+&,;/\-–]+\s*"), "("),                                  // ( + nostro  →  (nostro
        (new Regex(@"\s*[+&,;/\-–]+\s*\)"), ")"),                                  // nostro + )  →  nostro)
        (new Regex(@"\s+(?:e|ed|con|da|presso|c/o)\s*\)", RegexOptions.IgnoreCase), ")"),   // (nostro e )  →  (nostro)
        (new Regex(@"\(\s*(?:e|ed|con|da|presso|c/o)\s+", RegexOptions.IgnoreCase), "("),
        (new Regex(@"([+&/])\s*(?:[+&/]\s*)+"), "$1 "),                            // + +  →  +
        (new Regex(@"\s+(?:e|ed|con|da|presso|c/o)\s*$", RegexOptions.IgnoreCase), ""),     // … presso   (in fondo)
        (new Regex(@"^\s*[+&,;/\-–]+\s*"), ""),                                    // segno in testa
        (new Regex(@"\s*[+&,;/\-–]+\s*$"), ""),                                    // segno in coda
        (new Regex(@"\s+([,;.)\]])"), "$1"),                                       // spazio prima di , ; . ) ]
        (new Regex(@"([(\[])\s+"), "$1"),                                          // spazio dopo ( [
        (new Regex(@"\s{2,}"), " "),
    };

    private static string Ripulisci(string t)
    {
        string prima;
        var giri = 0;
        do
        {
            prima = t;
            foreach (var (da, a) in Sistemazioni) t = da.Replace(t, a);
            t = t.Trim();
        } while (t != prima && ++giri < 10);
        return t;
    }

    // ── parole da togliere, ricavate dal nome ArcLab del laboratorio ────────────────────────────────────
    private static readonly HashSet<string> FormeSocietarie = new(StringComparer.OrdinalIgnoreCase)
    { "srl", "s.r.l.", "s.r.l", "srls", "spa", "s.p.a.", "s.p.a", "snc", "s.n.c.", "s.n.c", "sas", "s.a.s.", "consortile", "a" };

    /// <summary>Parole iniziali generiche, saltate per trovare la parola che identifica il laboratorio.</summary>
    private static readonly HashSet<string> Iniziali = new(StringComparer.OrdinalIgnoreCase)
    { "laboratorio", "laboratori", "lab", "gruppo", "istituto", "consorzio", "centro" };

    /// <summary>Parole troppo comuni per essere tolte da sole (restano tolte solo dentro il nome completo).</summary>
    private static readonly HashSet<string> Comuni = new(StringComparer.OrdinalIgnoreCase)
    { "ricerche", "ricerca", "green", "white", "italia", "nazionale", "analisi", "marine", "delle", "della", "di", "del" };

    private static readonly Regex Numero = new(@"^(n\.?|n°|nr\.?|\d[\d/.\-]*[a-z]?|n\.?\d+[a-z]?)$", RegexOptions.IgnoreCase);

    /// <summary>
    /// Parole da togliere per un nome ArcLab, es. «EPTA NORD Srl n 0282» → «EPTA NORD», «EPTANORD», «EPTA»;
    /// «WHITE LAB - L.A.V. srl n. 0447» → «WHITE LAB», «WHITELAB», «L.A.V.».
    /// </summary>
    public static IReadOnlyList<string> ParoleDaNome(string? nome)
    {
        var risultato = new List<string>();
        if (string.IsNullOrWhiteSpace(nome)) return risultato;

        foreach (var parte in Regex.Split(nome, @"\s+[-–]\s+"))
        {
            var parole = new List<string>();
            foreach (var p in parte.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (FormeSocietarie.Contains(p) || Numero.IsMatch(p)) break;   // da qui in poi: forma societaria e numero
                parole.Add(p);
            }
            if (parole.Count == 0) continue;

            var completo = string.Join(" ", parole);
            if (completo.Length >= 3) risultato.Add(completo);
            if (parole.Count >= 2) risultato.Add(string.Concat(parole.Take(2)));   // EPTA NORD → EPTANORD

            var significative = parole.SkipWhile(p => Iniziali.Contains(p)).ToList();
            if (significative.Count > 0 && significative[0].Length >= 3 && !Comuni.Contains(significative[0]))
                risultato.Add(significative[0]);
        }
        // 10/12/2026: le sigle con i punti si trovano anche senza (C.S.A. → CSA, L.A.V. → LAV), come nei titoli di ArcLab.
        foreach (var sigla in risultato.Where(p => p.Contains('.') && !p.Contains(' ')).ToList())
        {
            var senzaPunti = sigla.Replace(".", "");
            if (senzaPunti.Length >= 3 && senzaPunti.All(char.IsLetter)) risultato.Add(senzaPunti);
        }
        return risultato.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}

/// <summary>
/// Controllo all'invio (10/12/2026): un documento (preventivo, proposta, contratto, richiesta, invio) con un laboratorio
/// esterno che oggi non rispetta la regola Attivo + Frase si vede e si modifica, ma non si invia.
/// </summary>
public static class LaboratoriNeiDocumenti
{
    /// <summary>Laboratorio non usabile trovato in un documento (il nome serve all'operatore, non va al cliente).</summary>
    public sealed record NonUsabile(int Id, string Nome, string Motivo);

    /// <summary>Laboratori del documento che oggi non si possono usare, uno per laboratorio.</summary>
    public static IReadOnlyList<NonUsabile> NonUsabili(LaboratoriEsterniPerCliente lab, IEnumerable<(int? Id, string? Nome)> laboratori) =>
        laboratori.Where(x => x.Id is int).GroupBy(x => x.Id!.Value)
            .Select(g => (Id: g.Key, Nome: lab.Laboratorio(g.Key)?.Nome ?? g.Select(x => x.Nome).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? $"laboratorio {g.Key}",
                Motivo: lab.MotivoNonUsabile(g.Key)))
            .Where(x => x.Motivo is not null)
            .Select(x => new NonUsabile(x.Id, x.Nome.Trim(), x.Motivo!))
            .ToList();

    /// <summary>Laboratori scelti adesso (non già presenti nel documento salvato) che non si possono usare.</summary>
    public static IReadOnlyList<NonUsabile> NuoviNonUsabili(LaboratoriEsterniPerCliente lab, IEnumerable<int?> scelti, IEnumerable<int?> giaPresenti)
    {
        var prima = giaPresenti.Where(x => x is int).Select(x => x!.Value).ToHashSet();
        return NonUsabili(lab, scelti.Where(x => x is int i && !prima.Contains(i)).Select(x => (x, (string?)null)));
    }

    /// <summary>Messaggio per l'operatore, es. «L'Offerta non si può inviare: EPTA NORD – Laboratorio esterno non attivo in ArcLab. …».</summary>
    public static string Messaggio(string documento, IReadOnlyList<NonUsabile> nonUsabili) =>
        $"{documento} non si può inviare: " + string.Join("; ", nonUsabili.Select(n => $"{n.Nome} – {n.Motivo}")) +
        ". Cambia laboratorio o sistemalo in ArcLab.";

    /// <summary>Messaggio quando si sceglie un laboratorio non usabile.</summary>
    public static string MessaggioScelta(IReadOnlyList<NonUsabile> nonUsabili) =>
        string.Join("; ", nonUsabili.Select(n => $"{n.Nome}: {n.Motivo}")) + ".";
}
