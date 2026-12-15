using System.Globalization;
using System.Text.RegularExpressions;
using LaboratorioAI.Core.Offerte;

namespace LaboratorioAI.Core.TitoliCliente;

// Regole dei titoli dei controlli per il cliente (10/12/2026, docs/definizioni/analisi-titoli-cliente-controlli.md §4).
// Motore puro: nessun accesso ai dati. Le regole decidono matrice, ordine dei parametri, tipo predefinito e compongono
// il titolo; l'AI sceglie solo il tipo di analisi e quali parametri citare, poi il titolo lo compone sempre questo codice
// e lo verificano i controlli automatici (§4.3).

/// <summary>Categorie del glossario dei parametri (§4.1 punto 3, approvato da Mirko il 10/12/2026).</summary>
public static class CategorieParametro
{
    public const byte Escluso = 0, Patogeni = 1, IndicatoriFecali = 2, AltriMicrobiologici = 3,
        ChimiciSicurezza = 4, ChimicoFisici = 5, Organolettici = 6;

    public static bool Microbiologico(byte c) => c is >= 1 and <= 3;
    public static bool Chimico(byte c) => c is >= 4 and <= 6;
    public static bool Valida(int c) => c is >= 0 and <= 6;

    public static string Nome(byte c) => c switch
    {
        Escluso => "non va nel titolo",
        Patogeni => "1 · patogeni e ricerche",
        IndicatoriFecali => "2 · indicatori fecali",
        AltriMicrobiologici => "3 · altri microbiologici",
        ChimiciSicurezza => "4 · chimici di sicurezza",
        ChimicoFisici => "5 · chimico-fisici",
        Organolettici => "6 · organolettici e aspetto",
        _ => c.ToString(CultureInfo.InvariantCulture)
    };
}

/// <summary>Un parametro del controllo letto da ArcLab (righe dello stesso parametro raggruppate).</summary>
/// <param name="Righe">Righe del controllo con questo parametro.</param>
/// <param name="UnitaCampionarie">Le righe sono unità campionarie («U.C.», «unità campionaria» nel nome).</param>
/// <param name="OrdineArcLab">Posizione della prima riga nel controllo.</param>
public sealed record ParametroControllo(int IdParametro, string NomeArcLab, string? TipoArcLab, int Righe, bool UnitaCampionarie, int OrdineArcLab);

/// <summary>Dati di un controllo ArcLab per comporre il titolo.</summary>
/// <param name="QuotaPrevalente">Quota dei campioni (tutti gli anni) con la matrice prevalente, 0–1.</param>
public sealed record DatiControlloTitolo(int IdControllo, string TitoloArcLab, IReadOnlyList<ParametroControllo> Parametri,
    int? IdMatricePrevalente = null, string? NomeMatricePrevalente = null, double QuotaPrevalente = 0, int CampioniMatrice = 0);

public sealed record VoceGlossarioParametro(int IdParametro, string NomeCliente, byte Categoria, short Priorita);

/// <summary>Voce confermata del glossario matrici: matrice ArcLab (IdMatrice) o famiglia (IdMatrice vuoto, con parole).</summary>
public sealed record VoceGlossarioMatrice(int? IdMatrice, string NomeCliente, IReadOnlyList<string> Parole);

public sealed record ParametroOrdinato(int IdParametro, string Nome, byte Categoria, bool LimiteDiLegge);

/// <summary>Parametro mostrato accanto al titolo: nome del glossario e se il titolo lo cita (14/12/2026).</summary>
public sealed record ParametroDaRivedere(string Nome, bool Citato);

/// <summary>Parametri del controllo per la revisione del titolo (14/12/2026).</summary>
public sealed record ParametriDaRivedere(IReadOnlyList<ParametroDaRivedere> Citabili, IReadOnlyList<string> SenzaGlossario, int NonNelTitolo);

/// <summary>Quello che le regole ricavano da un controllo, prima di comporre il titolo.</summary>
public sealed record PreparazioneTitolo(
    int IdControllo,
    string? Matrice,
    IReadOnlyList<ParametroOrdinato> Parametri,
    bool Misto,
    string TipoPredefinito,
    int? UnitaCampionarie,
    IReadOnlyList<ParametroControllo> ParametriSenzaGlossario,
    /// <summary>Matrice prevalente netta senza nome confermato nel glossario (Id, nome ArcLab).</summary>
    (int Id, string Nome)? MatriceSenzaGlossario,
    bool MatriceNonTrovata)
{
    /// <summary>Si può generare: glossario completo, matrice trovata e almeno un parametro da citare.</summary>
    public bool Pronta => ParametriSenzaGlossario.Count == 0 && MatriceSenzaGlossario is null && !MatriceNonTrovata && Parametri.Count > 0;

    public bool Microbiologica => Parametri.Any(p => CategorieParametro.Microbiologico(p.Categoria));
    public bool Chimica => Parametri.Any(p => CategorieParametro.Chimico(p.Categoria));
}

public sealed record TitoloComposto(string Titolo, string Stile, IReadOnlyList<int> ParametriCitati);

public enum GravitaVerifica { Avviso = 1, Errore = 2 }

public sealed record EsitoVerifica(GravitaVerifica Gravita, string Messaggio)
{
    public override string ToString() => Messaggio;
}

/// <summary>Elenchi usati dai controlli automatici; i valori predefiniti sono quelli approvati il 10/12/2026.</summary>
public sealed class OpzioniVerificaTitoli
{
    public IReadOnlyList<string> ParoleVaghe { get; init; } = ["completo", "completa", "completi", "complete", "routine", "di legge", "conforme", "conformi", "a norma", "standard"];
    public IReadOnlyList<string> ParoleEnti { get; init; } = ["profilo", "ULSS", "ASL", "AUSL", "Comune di", "Regione"];
}

public static class RegoleTitoliCliente
{
    public const int LunghezzaMassima = 80;
    public const int LunghezzaObiettivo = 60;
    public const int ParametriMassimi = 4;
    public const string Trattino = " – ";

    // Matrice prevalente «netta» (§4.1 punto 1): almeno l'80% dei campioni, su almeno 10 campioni.
    public const double QuotaMatriceNetta = 0.8;
    public const int CampioniMatriceNetta = 10;

    // ── Preparazione (regole) ─────────────────────────────────────────

    /// <summary>
    /// Ricava matrice, parametri ordinati, tipo predefinito e unità campionarie. Usa solo voci di glossario confermate:
    /// i parametri senza voce finiscono in <see cref="PreparazioneTitolo.ParametriSenzaGlossario"/> (elenco «manca glossario»).
    /// </summary>
    /// <param name="haLimite">(IdParametro, IdMatrice prevalente) → c'è un limite di legge abbinato.</param>
    public static PreparazioneTitolo Prepara(DatiControlloTitolo d, IReadOnlyDictionary<int, VoceGlossarioParametro> glossario,
        IReadOnlyList<VoceGlossarioMatrice> matrici, Func<int, int?, bool>? haLimite = null)
    {
        var senza = d.Parametri.Where(p => !glossario.ContainsKey(p.IdParametro)).ToList();
        var netta = d.IdMatricePrevalente is int idm && d.QuotaPrevalente >= QuotaMatriceNetta && d.CampioniMatrice >= CampioniMatriceNetta ? idm : (int?)null;

        var ordinati = d.Parametri
            .Where(p => glossario.TryGetValue(p.IdParametro, out var g) && g.Categoria != CategorieParametro.Escluso)
            .Select(p => (p, g: glossario[p.IdParametro], limite: haLimite?.Invoke(p.IdParametro, netta) ?? false))
            .OrderBy(x => x.g.Categoria).ThenByDescending(x => x.limite).ThenBy(x => x.g.Priorita).ThenBy(x => x.p.OrdineArcLab)
            .Select(x => new ParametroOrdinato(x.p.IdParametro, x.g.NomeCliente.Trim(), x.g.Categoria, x.limite))
            // 15/12/2026: due parametri ArcLab con lo stesso nome per il cliente (es. ricerca e conta di Listeria
            // monocytogenes) si citano una volta sola; prima mandava in errore il salvataggio dell'invio n. 6.
            .DistinctBy(x => x.Nome, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var micro = ordinati.Any(p => CategorieParametro.Microbiologico(p.Categoria));
        var chim = ordinati.Any(p => CategorieParametro.Chimico(p.Categoria));
        var tipo = micro && chim ? "Microbiologica e chimica" : micro ? "Microbiologica" : "Chimica";

        var uc = d.Parametri.Where(p => p.UnitaCampionarie && p.Righe > 1).Select(p => p.Righe).DefaultIfEmpty(0).Max();

        string? matrice = null;
        (int, string)? matriceSenza = null;
        var nonTrovata = false;
        if (netta is int idNetta)
        {
            var v = matrici.FirstOrDefault(m => m.IdMatrice == idNetta);
            if (v is null) matriceSenza = (idNetta, d.NomeMatricePrevalente ?? $"matrice {idNetta}");
            else matrice = v.NomeCliente.Trim();
        }
        else
        {
            // 15/12/2026: ultimo ripiego, le stesse parole cercate nel nome della matrice ArcLab più frequente del controllo,
            // anche sotto la soglia della matrice netta (80% / 10 campioni).
            matrice = Famiglia(d.TitoloArcLab, matrici) ?? Famiglia(string.Join(" ", d.Parametri.Select(p => Prefisso(p.NomeArcLab))), matrici)
                ?? Famiglia(d.NomeMatricePrevalente, matrici);
            nonTrovata = matrice is null;
        }

        return new PreparazioneTitolo(d.IdControllo, matrice, ordinati, micro && chim, tipo, uc > 1 ? uc : null, senza, matriceSenza, nonTrovata);
    }

    /// <summary>
    /// Parametri del controllo da mostrare accanto al titolo per rivederlo (14/12/2026): nomi del glossario in ordine di
    /// importanza (Citato = il titolo li nomina), parametri senza voce nel glossario, quanti «non vanno nel titolo».
    /// </summary>
    public static ParametriDaRivedere PerRevisione(PreparazioneTitolo p, int parametriTotali, string? titolo)
    {
        var t = titolo ?? "";
        var citabili = p.Parametri.Select(x => new ParametroDaRivedere(x.Nome, t.Contains(x.Nome, StringComparison.OrdinalIgnoreCase))).ToList();
        var senza = p.ParametriSenzaGlossario.Select(x => x.NomeArcLab.Trim()).ToList();
        return new ParametriDaRivedere(citabili, senza, Math.Max(0, parametriTotali - citabili.Count - senza.Count));
    }

    /// <summary>Famiglia del glossario (senza IdMatrice) con la parola più lunga trovata nel testo.</summary>
    public static string? Famiglia(string? testo, IReadOnlyList<VoceGlossarioMatrice> matrici)
    {
        if (string.IsNullOrWhiteSpace(testo)) return null;
        string? scelta = null;
        var lunghezza = 0;
        foreach (var m in matrici.Where(m => m.IdMatrice is null))
            foreach (var p in m.Parole.Where(p => !string.IsNullOrWhiteSpace(p)))
            {
                var parola = p.Trim();
                if (parola.Length > lunghezza && testo.Contains(parola, StringComparison.OrdinalIgnoreCase))
                {
                    scelta = m.NomeCliente.Trim();
                    lunghezza = parola.Length;
                }
            }
        return scelta;
    }

    /// <summary>Prefisso tra parentesi del nome del parametro ArcLab, es. «(Acqua) pH» → «Acqua».</summary>
    public static string Prefisso(string? nomeParametro)
    {
        var m = Regex.Match(nomeParametro ?? "", @"^\s*\(([^)]{2,30})\)");
        return m.Success ? m.Groups[1].Value : "";
    }

    /// <summary>«U.C.», «unità campionaria/e» nel nome: le righe ripetute sono unità campionarie.</summary>
    public static bool SembraUnitaCampionaria(string? testo) =>
        testo is not null && Regex.IsMatch(testo, @"U\.\s?C\.|unit[àa']\s+campionari", RegexOptions.IgnoreCase);

    /// <summary>
    /// Famiglie proposte dal programma quando il glossario non ne ha (vanno confermate come le altre voci): nome breve e
    /// parole che la fanno riconoscere nel titolo ArcLab o nel prefisso dei parametri. Vince la parola più lunga trovata.
    /// </summary>
    public static readonly IReadOnlyList<(string Nome, string Parole)> FamiglieSuggerite =
    [
        ("Acqua potabile", "consumo umano;potabil"),
        ("Acqua di piscina", "piscina"),
        ("Acque reflue", "reflu;scarico;scarichi"),
        ("Acqua di pozzo", "pozzo"),
        ("Acqua", "acqua;acque"),
        ("Superfici", "superfic;swab;tampon;slide"),
        ("Aria ambiente", "aria ambiente;su aria;in aria;aerodispers"),
        ("Alimenti", "aliment"),
        ("Imballaggi", "imballagg;cessione"),
    ];

    /// <summary>Parole della voce di glossario matrici («;» come separatore).</summary>
    public static IReadOnlyList<string> ParoleDa(string? testo) =>
        (testo ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // ── Composizione ──────────────────────────────────────────────────

    /// <summary>
    /// Compone il titolo (stile A, se serve B). <paramref name="preferiti"/> = parametri da citare per primi, nell'ordine
    /// voluto (es. scelti dall'AI); gli altri seguono nell'ordine delle regole. Si parte da 4 citati e si toglie dal fondo
    /// finché il titolo sta in 80 caratteri; nei controlli misti resta sempre almeno un parametro per tipo; sotto i 2
    /// citati si passa allo stile B. Con un solo parametro: «Matrice – Parametro».
    /// </summary>
    public static TitoloComposto Componi(PreparazioneTitolo p, string? tipo = null, IReadOnlyList<int>? preferiti = null)
    {
        var matrice = p.Matrice ?? "";
        var suffisso = p.UnitaCampionarie is int n ? $" su {n} unità" : "";
        var t = string.IsNullOrWhiteSpace(tipo) ? p.TipoPredefinito : tipo.Trim();
        if (p.Parametri.Count == 1)
            return new TitoloComposto(matrice + Trattino + p.Parametri[0].Nome + suffisso, "A", [p.Parametri[0].IdParametro]);

        var perId = p.Parametri.GroupBy(x => x.IdParametro).ToDictionary(g => g.Key, g => g.First());
        var ordine = (preferiti ?? []).Where(perId.ContainsKey).Distinct()
            .Concat(p.Parametri.Select(x => x.IdParametro)).Distinct().Select(id => perId[id]).ToList();

        for (var k = Math.Min(ParametriMassimi, ordine.Count); k >= 2; k--)
        {
            var citati = Scegli(ordine, k, p.Misto);
            var titolo = matrice + Trattino + t + " (" + Elenco(citati.Select(c => c.Nome).ToList(), p.Parametri.Count - citati.Count) + ")" + suffisso;
            if (titolo.Length <= LunghezzaMassima)
                return new TitoloComposto(titolo, "A", citati.Select(c => c.IdParametro).ToList());
        }
        return new TitoloComposto(matrice + Trattino + t + suffisso, "B", []);
    }

    /// <summary>I primi k nell'ordine; nei misti, se manca un tipo, l'ultimo citato lascia il posto al primo di quel tipo.</summary>
    private static List<ParametroOrdinato> Scegli(List<ParametroOrdinato> ordine, int k, bool misto)
    {
        var citati = ordine.Take(k).ToList();
        if (!misto) return citati;
        foreach (var serve in new Func<byte, bool>[] { CategorieParametro.Microbiologico, CategorieParametro.Chimico })
        {
            if (citati.Any(c => serve(c.Categoria))) continue;
            var primo = ordine.First(c => serve(c.Categoria));
            // si sostituisce l'ultimo che non è l'unico del suo tipo
            for (var i = citati.Count - 1; i >= 0; i--)
            {
                var altroTipo = citati.Count(c => serve(c.Categoria) == serve(citati[i].Categoria)) > 1;
                if (!altroTipo) continue;
                citati[i] = primo;
                break;
            }
        }
        // ordine originale tra i citati
        return citati.OrderBy(ordine.IndexOf).ToList();
    }

    /// <summary>«a, b, c» più «e 1 altro» / «e altri N».</summary>
    public static string Elenco(IReadOnlyList<string> nomi, int altri) =>
        string.Join(", ", nomi) + (altri <= 0 ? "" : altri == 1 ? " e 1 altro" : $" e altri {altri}");

    // ── Controlli automatici (§4.3) ───────────────────────────────────

    private static readonly Regex Norme = new(
        @"(?<![\p{L}])(?:conform[ei]|a\s+norma|secondo\s+(?:il|la|i|le|lo)?|D\.?\s?Lgs|D\.?\s?M\.|DPR|Reg(?:\.|olamento)\s*\(?(?:CE|UE)|\bISO\s?\d|\bUNI\s|\bEN\s?\d|Direttiva)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // codici con trattini e numeri (CBT30-1, S-1-25, Lric-1) e codici di offerta (0436/2025, «off.», «offerta ___»)
    private static readonly Regex CodiciInterni = new(@"\b[A-Za-z]{1,6}\d*-\d+(?:-\d+)?\b|\b\d{2,5}/\d{2,4}\b|\boff\.|\bofferta\b|_{2,}", RegexOptions.CultureInvariant);

    private static readonly Regex AltriN = new(@"\s+e\s+(?:altri\s+(\d+)|(1)\s+altro)\s*$", RegexOptions.CultureInvariant);
    private static readonly Regex Unita = new(@"\s+su\s+(\d+)\s+unità\s*$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Controlli automatici su un titolo (proposto o scritto a mano). Gli errori impediscono la conferma; i nomi di profili
    /// ed enti sono un errore nella proposta e solo un avviso se il titolo è scritto a mano (decisione di Mirko del 10/12/2026).
    /// </summary>
    /// <param name="acronimiArcLab">Acronimi dei metodi ArcLab (codici interni) da non trovare nel titolo.</param>
    public static IReadOnlyList<EsitoVerifica> Verifica(string? titolo, PreparazioneTitolo p, LaboratoriEsterniPerCliente? laboratori,
        IReadOnlySet<string>? acronimiArcLab = null, bool manuale = false, OpzioniVerificaTitoli? opzioni = null)
    {
        opzioni ??= new OpzioniVerificaTitoli();
        var esiti = new List<EsitoVerifica>();
        void Errore(string m) => esiti.Add(new EsitoVerifica(GravitaVerifica.Errore, m));
        void Avviso(string m) => esiti.Add(new EsitoVerifica(GravitaVerifica.Avviso, m));

        var t = (titolo ?? "").Trim();
        if (t.Length == 0) { Errore("Titolo vuoto."); return esiti; }
        if (t.Length > LunghezzaMassima) Errore($"Troppo lungo: {t.Length} caratteri (massimo {LunghezzaMassima}).");

        if (laboratori is not null)
        {
            foreach (var nome in laboratori.Trovati(t)) Errore($"Contiene il nome di un laboratorio: «{nome}».");
            if (laboratori.ContieneNumeroAccreditamento(t)) Errore("Contiene il numero di accreditamento di un laboratorio o «numero accreditamento».");
        }
        if (LaboratoriEsterniPerCliente.ContieneAccreditamento(t) || t.Contains("accredit", StringComparison.OrdinalIgnoreCase))
            Errore("Contiene «accredit…»: l'accreditamento si indica solo con la nota.");
        var norma = Norme.Match(t);
        if (norma.Success) Errore($"Cita una norma o una conformità: «{norma.Value.Trim()}».");
        foreach (var parola in opzioni.ParoleVaghe.Where(w => ContieneParola(t, w)))
            Errore($"Parola vaga o che sembra una promessa: «{parola}». Descrivi cosa contiene.");
        foreach (var parola in opzioni.ParoleEnti.Where(w => ContieneParola(t, w)))
            (manuale ? (Action<string>)Avviso : Errore)($"Nome di un profilo, ente o cliente: «{parola}».");
        var codice = CodiciInterni.Match(t);
        if (codice.Success) Errore($"Contiene un codice interno o di offerta: «{codice.Value}».");

        // Parole «ammesse» (nomi del glossario e matrice): una sigla che è anche il nome comune del parametro (COD, pH) va bene.
        var ammesse = p.Parametri.SelectMany(x => Parole(x.Nome)).Concat(Parole(p.Matrice)).ToHashSet(StringComparer.Ordinal);
        if (acronimiArcLab is not null)
            foreach (var parola in Parole(t).Where(w => w.Length >= 2 && acronimiArcLab.Contains(w) && !ammesse.Contains(w)).Distinct())
                Errore($"Contiene una sigla interna di ArcLab: «{parola}».");

        // Struttura: «Matrice – resto», resto = «Tipo (elenco)», «Tipo» oppure, con un solo parametro, «Parametro».
        var i = t.IndexOf(Trattino, StringComparison.Ordinal);
        if (i <= 0) { Errore("Manca la forma «Matrice – …»."); return esiti; }
        var resto = t[(i + Trattino.Length)..].Trim();

        var u = Unita.Match(resto);
        if (u.Success) resto = resto[..u.Index].TrimEnd();
        if (p.UnitaCampionarie is int n)
        {
            if (!u.Success) Errore($"Il controllo è su {n} unità campionarie: il titolo deve dire «su {n} unità».");
            else if (u.Groups[1].Value != n.ToString(CultureInfo.InvariantCulture)) Errore($"Le unità campionarie sono {n}, non {u.Groups[1].Value}.");
        }
        else if (u.Success) Errore("Il controllo non ha unità campionarie: togli «su … unità».");

        var nomi = p.Parametri.GroupBy(x => x.Nome, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var nomiSenzaMaiuscole = p.Parametri.GroupBy(x => x.Nome, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var aperta = resto.IndexOf('(');
        string tipo;
        var citati = new List<ParametroOrdinato>();
        if (aperta >= 0)
        {
            if (!resto.EndsWith(')')) { Errore("Parentesi dei parametri non chiusa alla fine."); return esiti; }
            tipo = resto[..aperta].Trim();
            var elenco = resto[(aperta + 1)..^1].Trim();
            var altri = 0;
            var a = AltriN.Match(elenco);
            if (a.Success)
            {
                altri = int.Parse(a.Groups[1].Success ? a.Groups[1].Value : a.Groups[2].Value, CultureInfo.InvariantCulture);
                elenco = elenco[..a.Index];
            }
            var sconosciuti = 0;
            foreach (var voce in elenco.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                if (nomi.TryGetValue(voce, out var par)) { citati.Add(par); continue; }
                sconosciuti++;
                if (nomiSenzaMaiuscole.TryGetValue(voce, out var simile))
                    Errore($"«{voce}»: scrivilo come nel glossario, «{simile.Nome}» (minuscole per i nomi comuni, maiuscola per i nomi scientifici).");
                else
                    Errore($"«{voce}» non è un parametro del controllo (o non è scritto come nel glossario).");
            }
            var attesi = p.Parametri.Count - citati.Count;
            if (citati.Count + sconosciuti > ParametriMassimi) Errore($"Cita {citati.Count + sconosciuti} parametri: al massimo {ParametriMassimi}, poi «e altri N».");
            if (sconosciuti == 0 && altri != attesi)
                Errore(attesi <= 0 ? "Tutti i parametri sono citati: togli «e altri…»." : attesi == 1 ? "Deve finire con «e 1 altro»." : $"Deve finire con «e altri {attesi}».");
            if (p.Misto && citati.Count > 0 && (!citati.Any(c => CategorieParametro.Microbiologico(c.Categoria)) || !citati.Any(c => CategorieParametro.Chimico(c.Categoria))))
                Errore("Controllo microbiologico e chimico: cita almeno un parametro per tipo.");
        }
        else if (p.Parametri.Count == 1)
        {
            var unico = p.Parametri[0];
            if (resto == unico.Nome) return esiti;
            if (string.Equals(resto, unico.Nome, StringComparison.OrdinalIgnoreCase))
                Errore($"Scrivi il parametro come nel glossario: «{unico.Nome}».");
            else if (!manuale)
                Errore($"Un solo parametro: la forma è «Matrice – {unico.Nome}».");
            return esiti;
        }
        else tipo = resto;

        if (tipo.Length == 0) Errore("Manca il tipo di analisi dopo il trattino.");
        if (p.Misto && !string.Equals(tipo, "Microbiologica e chimica", StringComparison.Ordinal) && !manuale)
            Errore("Controllo microbiologico e chimico: il tipo deve essere «Microbiologica e chimica».");
        if (tipo.Length > 0 && char.IsLower(tipo[0])) Errore("Il tipo di analisi inizia con la maiuscola.");
        if (MatriceCambiata(t, p, manuale))
            Errore($"La matrice deve essere «{p.Matrice}», come nel glossario.");
        return esiti;
    }

    /// <summary>
    /// 15/12/2026: il titolo non inizia con la matrice del glossario («Matrice – …»), es. dopo un cambio di famiglia
    /// (filtro «Matrice cambiata»). I titoli scritti a mano non si segnalano, come nei controlli automatici.
    /// </summary>
    public static bool MatriceCambiata(string? titolo, PreparazioneTitolo p, bool manuale) =>
        !manuale && p.Matrice is not null && !(titolo ?? "").Trim().StartsWith(p.Matrice + Trattino, StringComparison.Ordinal);

    /// <summary>Parola o espressione intera, maiuscole ignorate (es. «standard» ma non «standardizzato»).</summary>
    public static bool ContieneParola(string testo, string parola) =>
        Regex.IsMatch(testo, @"(?<![\p{L}\p{N}])" + Regex.Escape(parola.Trim()) + @"(?![\p{L}\p{N}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static IEnumerable<string> Parole(string? testo) =>
        Regex.Matches(testo ?? "", @"[\p{L}\p{N}]+").Select(m => m.Value);

    /// <summary>Testo degli esiti da salvare (righe separate da «; »), null se nessuno.</summary>
    public static string? Testo(IEnumerable<EsitoVerifica> esiti)
    {
        var s = string.Join("; ", esiti.Select(e => (e.Gravita == GravitaVerifica.Errore ? "Errore: " : "Avviso: ") + e.Messaggio));
        return s.Length == 0 ? null : s.Length > 500 ? s[..497] + "…" : s;
    }
}
