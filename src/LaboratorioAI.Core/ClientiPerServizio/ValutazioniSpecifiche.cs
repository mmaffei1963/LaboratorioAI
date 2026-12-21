using System.Globalization;

namespace LaboratorioAI.Core.ClientiPerServizio;

// 21/12/2026 — Valutazioni specifiche dei clienti di Sicurezza e RSPP esterno, con le scadenze (richiesta di Selene,
// approvata da Mirko). Definizione: docs/definizioni/definizione-valutazioni-specifiche.md. Motore puro: niente accesso ai dati.

/// <summary>Tipo di valutazione (dalla tabella clienti.TipiValutazione).</summary>
public sealed record TipoValutazioneDati(int Id, string Nome, int? PeriodicitaAnni, string? Parole, int? IdTipoIncarico, bool Dvr, int Ordine = 0);

/// <summary>Quello che il consulente ha scritto per un cliente e un tipo (clienti.ValutazioniCliente).</summary>
public sealed record ValutazioneManuale(int IdTipo, DateTime? DataManuale, bool CompresaNelDvr, bool NonDovuta, string? Nota,
    string? ModificatoDa = null, DateTime? Modificato = null);

/// <summary>Commessa ArcLab del cliente (tipo di incarico e data della valutazione).</summary>
public sealed record CommessaValutazione(int? IdTipoIncarico, DateTime Data, string Riferimento);

/// <summary>Riga di fattura AZW del cliente (si guardano solo quelle della voce 626).</summary>
public sealed record FatturaValutazione(DateTime Data, string? Voce, string? Descrizione, string Riferimento);

/// <summary>Data più recente trovata nei dati per un tipo, con la fonte.</summary>
public sealed record DataTrovata(DateTime Data, string Fonte);

/// <summary>Una riga dell'elenco: cliente × tipo.</summary>
public sealed record RigaValutazione(int IdTipo, string Tipo, bool Dvr, DateTime? DataTrovata, string? FonteTrovata,
    DateTime? DataManuale, bool CompresaNelDvr, bool NonDovuta, string? Nota,
    DateTime? Data, string? Fonte, int? PeriodicitaAnni, DateTime? Scadenza, string Stato,
    string? ModificatoDa = null, DateTime? Modificato = null);

/// <summary>Riepilogo: quante scadenze per anno e tipo. Anno 0 = già scadute; null = da completare.</summary>
public sealed record RiepilogoValutazioni(IReadOnlyList<int?> Anni, IReadOnlyList<string> Tipi, IReadOnlyDictionary<string, int> Conteggi);

public static class ValutazioniSpecifiche
{
    /// <summary>Voce AZW delle fatture di sicurezza: le parole si cercano solo qui («chimico» e «biologico» altrove sono analisi).</summary>
    public const string VoceSicurezza = "626";

    public const string FonteManuale = "inserita a mano";
    public const string FonteDvr = "compresa nel DVR";

    public const string StatoNonDovuta = "Non dovuta";
    public const string StatoSenzaData = "Senza data";
    public const string StatoSenzaPeriodicita = "Senza periodicità";
    public const string StatoScaduta = "Scaduta";
    public const string StatoQuestAnno = "Scade quest'anno";
    public const string StatoInRegola = "In regola";

    /// <summary>Date più vecchie di questa nelle commesse ArcLab sono valori di comodo (es. 1942, 2001): non contano.</summary>
    public static readonly DateTime DataMinima = new(2005, 1, 1);

    /// <summary>Parole di un tipo, separate da «;».</summary>
    public static IReadOnlyList<string> Parole(string? parole) =>
        (parole ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.ToLowerInvariant()).Where(p => p.Length > 0).Distinct().ToList();

    /// <summary>
    /// La parola è nel testo. Le parole fino a 4 lettere (DVR, MMC, ROA, CEM, ATEX) valgono solo come parola intera
    /// («cem» non trova «cemento»); le altre all'inizio di una parola («rumor» trova «rumore»). Maiuscole indifferenti.
    /// </summary>
    public static bool Contiene(string? testo, string parola)
    {
        if (string.IsNullOrEmpty(testo) || string.IsNullOrEmpty(parola)) return false;
        var t = testo.ToLowerInvariant();
        var p = parola.ToLowerInvariant();
        var intera = p.Length <= 4;
        for (var i = t.IndexOf(p, StringComparison.Ordinal); i >= 0; i = t.IndexOf(p, i + 1, StringComparison.Ordinal))
        {
            var primaOk = i == 0 || !char.IsLetterOrDigit(t[i - 1]);
            var fine = i + p.Length;
            var dopoOk = !intera || fine >= t.Length || !char.IsLetterOrDigit(t[fine]);
            if (primaOk && dopoOk) return true;
        }
        return false;
    }

    /// <summary>
    /// Data più recente trovata nei dati per ogni tipo: commesse ArcLab con il tipo di incarico del tipo, righe di fattura
    /// AZW della voce 626 che contengono una delle parole del tipo. Le date future (prestazioni programmate) non contano.
    /// </summary>
    public static Dictionary<int, DataTrovata> Trovate(IEnumerable<TipoValutazioneDati> tipi, IEnumerable<CommessaValutazione> commesse,
        IEnumerable<FatturaValutazione> fatture, DateTime oggi)
    {
        var esito = new Dictionary<int, DataTrovata>();
        void Proponi(int id, DateTime d, string fonte)
        {
            if (d.Date > oggi.Date || d < DataMinima) return;
            if (!esito.TryGetValue(id, out var x) || d.Date > x.Data) esito[id] = new DataTrovata(d.Date, fonte);
        }
        var listaCommesse = commesse.ToList();
        var listaFatture = fatture.Where(f => string.Equals(f.Voce?.Trim(), VoceSicurezza, StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var t in tipi)
        {
            if (t.IdTipoIncarico is int inc)
                foreach (var c in listaCommesse.Where(c => c.IdTipoIncarico == inc))
                    Proponi(t.Id, c.Data, c.Riferimento);
            var parole = Parole(t.Parole);
            if (parole.Count == 0) continue;
            foreach (var f in listaFatture.Where(f => parole.Any(p => Contiene(f.Descrizione, p))))
                Proponi(t.Id, f.Data, f.Riferimento);
        }
        return esito;
    }

    /// <summary>
    /// Righe del cliente, una per tipo. Regole (definizione §3):
    /// <list type="number">
    /// <item>«Non dovuta» = nessuna scadenza.</item>
    /// <item>La data a mano vale più di quella trovata nei dati.</item>
    /// <item>«Compresa nel DVR»: se il DVR (con la sua data, a mano o dai dati) è più recente, vale la data del DVR,
    /// anche per i DVR futuri.</item>
    /// <item>Scadenza = data + periodicità; senza l'una o l'altra la riga è «da completare».</item>
    /// </list>
    /// </summary>
    public static List<RigaValutazione> Calcola(IEnumerable<TipoValutazioneDati> tipi, IReadOnlyDictionary<int, DataTrovata> trovate,
        IReadOnlyDictionary<int, ValutazioneManuale> manuali, DateTime oggi)
    {
        var elenco = tipi.OrderBy(t => t.Ordine).ThenBy(t => t.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
        (DateTime? Data, string? Fonte) Base(TipoValutazioneDati t, ValutazioneManuale? m)
        {
            if (m?.DataManuale is DateTime dm) return (dm.Date, FonteManuale);
            return trovate.TryGetValue(t.Id, out var x) ? (x.Data, x.Fonte) : (null, null);
        }
        // Data del DVR: la più recente fra i tipi segnati «DVR» (di solito uno).
        DateTime? dataDvr = null;
        foreach (var t in elenco.Where(t => t.Dvr))
        {
            var m = manuali.GetValueOrDefault(t.Id);
            if (m?.NonDovuta == true) continue;
            if (Base(t, m).Data is DateTime d && (dataDvr is null || d > dataDvr)) dataDvr = d;
        }

        var righe = new List<RigaValutazione>();
        foreach (var t in elenco)
        {
            var m = manuali.GetValueOrDefault(t.Id);
            var trovata = trovate.GetValueOrDefault(t.Id);
            var (data, fonte) = Base(t, m);
            var compresa = m?.CompresaNelDvr == true && !t.Dvr;
            if (compresa && dataDvr is DateTime dd && (data is null || dd > data)) (data, fonte) = (dd, FonteDvr);
            var nonDovuta = m?.NonDovuta == true;
            DateTime? scadenza = !nonDovuta && data is DateTime x && t.PeriodicitaAnni is int p and > 0 ? x.AddYears(p) : null;
            righe.Add(new RigaValutazione(t.Id, t.Nome, t.Dvr, trovata?.Data, trovata?.Fonte, m?.DataManuale?.Date, compresa, nonDovuta, m?.Nota,
                nonDovuta ? null : data, nonDovuta ? null : fonte, t.PeriodicitaAnni, scadenza,
                Stato(nonDovuta, data, t.PeriodicitaAnni, scadenza, oggi), m?.ModificatoDa, m?.Modificato));
        }
        return righe;
    }

    public static string Stato(bool nonDovuta, DateTime? data, int? periodicita, DateTime? scadenza, DateTime oggi) =>
        nonDovuta ? StatoNonDovuta
        : data is null ? StatoSenzaData
        : periodicita is not > 0 || scadenza is null ? StatoSenzaPeriodicita
        : scadenza.Value.Date < oggi.Date ? StatoScaduta
        : scadenza.Value.Year == oggi.Year ? StatoQuestAnno
        : StatoInRegola;

    /// <summary>Riga da contare nel riepilogo «da completare» (manca la data o la periodicità).</summary>
    public static bool DaCompletare(RigaValutazione r) => r.Stato is StatoSenzaData or StatoSenzaPeriodicita;

    /// <summary>
    /// Anno del riepilogo di una riga: 0 = già scaduta, null = da completare, altrimenti l'anno della scadenza.
    /// Le «non dovute» non contano (-1).
    /// </summary>
    public static int? AnnoRiepilogo(RigaValutazione r, DateTime oggi) =>
        r.NonDovuta ? -1
        : DaCompletare(r) ? null
        : r.Scadenza!.Value.Date < oggi.Date ? 0
        : r.Scadenza.Value.Year;

    public static string ChiaveRiepilogo(int? anno, string tipo) => $"{(anno?.ToString(CultureInfo.InvariantCulture) ?? "")}|{tipo}";

    /// <summary>Quante scadenze per anno e tipo (anni: scadute, poi dal più vicino, in fondo «da completare»).</summary>
    public static RiepilogoValutazioni Riepilogo(IEnumerable<RigaValutazione> righe, IEnumerable<string> tipiInOrdine, DateTime oggi)
    {
        var conteggi = new Dictionary<string, int>();
        var anni = new HashSet<int?>();
        foreach (var r in righe)
        {
            var a = AnnoRiepilogo(r, oggi);
            if (a == -1) continue;
            anni.Add(a);
            var k = ChiaveRiepilogo(a, r.Tipo);
            conteggi[k] = conteggi.GetValueOrDefault(k) + 1;
        }
        var ordinati = anni.Where(a => a is not null).OrderBy(a => a).ToList();
        if (anni.Contains(null)) ordinati.Add(null);
        return new RiepilogoValutazioni(ordinati, tipiInOrdine.ToList(), conteggi);
    }

    /// <summary>Tipi iniziali (definizione §2): periodicità vuote, le compilano i consulenti.</summary>
    public static IReadOnlyList<TipoValutazioneDati> Iniziali() => new TipoValutazioneDati[]
    {
        new(0, "DVR (documento di valutazione dei rischi)", null, "dvr;valutazione dei rischi", 93, true, 10),
        new(0, "Piano di emergenza", null, "piano di emergenza;piano emergenza", 109, false, 20),
        new(0, "Lavoratrici gestanti e madri", null, "gestant;lavoratrici madri", 96, false, 30),
        new(0, "Lavoratori minori", null, "minori", 97, false, 40),
        new(0, "Rischio chimico", null, "chimic", 98, false, 50),
        new(0, "Agenti cancerogeni", null, "cancerog", 99, false, 60),
        new(0, "Rumore", null, "rumor", 100, false, 70),
        new(0, "Vibrazioni", null, "vibraz", 101, false, 80),
        new(0, "Rischio biologico", null, "biologic", 102, false, 90),
        new(0, "Movimentazione manuale dei carichi (MMC)", null, "movimentazione manual;mmc;niosh", 103, false, 100),
        new(0, "Movimenti ripetuti degli arti superiori", null, "ripetitiv;arti superiori;ocra", 104, false, 110),
        new(0, "Stress lavoro correlato", null, "stress", 105, false, 120),
        new(0, "Videoterminali", null, "videotermin", 106, false, 130),
        new(0, "Microclima", null, "microclim", 107, false, 140),
        new(0, "Atmosfere esplosive (ATEX)", null, "atex;esplosiv", 108, false, 150),
        new(0, "Radiazioni ottiche artificiali (ROA)", null, "radiazioni ottiche;roa", null, false, 160),
        new(0, "Campi elettromagnetici (CEM)", null, "elettromagnetic;cem", null, false, 170),
    };

    // ── Excel da compilare / importato ──

    /// <summary>Riga letta dall'Excel compilato (colonne modificabili).</summary>
    public sealed record RigaImport(int Riga, int IdCliente, string Tipo, string? Data, string? Compresa, string? NonDovuta, string? Nota);

    /// <summary>Modifica proposta dall'import (anteprima, poi salvataggio).</summary>
    public sealed record ModificaImport(int Riga, int IdCliente, string? Cliente, int IdTipo, string Tipo,
        DateTime? DataPrima, bool CompresaPrima, bool NonDovutaPrima, string? NotaPrima,
        DateTime? Data, bool Compresa, bool NonDovuta, string? Nota);

    /// <summary>«sì/si/x/1/vero» = vero; vuoto o «no» = falso.</summary>
    public static bool Si(string? s)
    {
        var t = (s ?? "").Trim().ToLowerInvariant();
        return t is "sì" or "si" or "s" or "x" or "1" or "vero" or "true" or "yes";
    }

    /// <summary>Data della cella: vuota = nessuna; gg/mm/aaaa o data Excel. Errore se non si legge.</summary>
    public static bool LeggiData(string? s, out DateTime? data)
    {
        data = null;
        var t = (s ?? "").Trim();
        if (t.Length == 0) return true;
        string[] formati = { "d/M/yyyy", "dd/MM/yyyy", "d/M/yy", "yyyy-MM-dd", "d.M.yyyy", "d-M-yyyy", "dd/MM/yyyy HH:mm:ss", "yyyy-MM-dd HH:mm:ss" };
        if (DateTime.TryParseExact(t, formati, CultureInfo.GetCultureInfo("it-IT"), DateTimeStyles.None, out var d)
            || DateTime.TryParse(t, CultureInfo.GetCultureInfo("it-IT"), DateTimeStyles.None, out d))
        {
            data = d.Date;
            return true;
        }
        if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && n > 20000 && n < 80000)
        {
            data = DateTime.FromOADate(n).Date;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Confronta l'Excel con lo stato attuale: restano le righe che cambiano qualcosa. Gli errori (cliente o tipo
    /// sconosciuto, data non valida, data futura) si elencano e la riga non si importa.
    /// </summary>
    public static (List<ModificaImport> Modifiche, List<string> Errori) Confronta(IEnumerable<RigaImport> righe,
        IReadOnlyDictionary<string, int> idTipoPerNome, IReadOnlyDictionary<int, string> clienti,
        IReadOnlyDictionary<(int IdCliente, int IdTipo), ValutazioneManuale> attuali, DateTime oggi)
    {
        var modifiche = new List<ModificaImport>();
        var errori = new List<string>();
        var viste = new HashSet<(int, int)>();
        foreach (var r in righe)
        {
            if (!clienti.TryGetValue(r.IdCliente, out var nome)) { errori.Add($"Riga {r.Riga}: cliente {r.IdCliente} non trovato fra i clienti di Sicurezza/RSPP."); continue; }
            if (!idTipoPerNome.TryGetValue((r.Tipo ?? "").Trim(), out var idTipo)) { errori.Add($"Riga {r.Riga}: tipo «{r.Tipo}» non trovato."); continue; }
            if (!LeggiData(r.Data, out var data)) { errori.Add($"Riga {r.Riga} ({nome}, {r.Tipo}): data «{r.Data}» non valida (scrivi gg/mm/aaaa)."); continue; }
            if (data is DateTime d && d > oggi.Date) { errori.Add($"Riga {r.Riga} ({nome}, {r.Tipo}): la data {d:dd/MM/yyyy} è nel futuro."); continue; }
            if (data is DateTime d2 && d2 < DataMinima) { errori.Add($"Riga {r.Riga} ({nome}, {r.Tipo}): la data {d2:dd/MM/yyyy} è troppo vecchia."); continue; }
            if (!viste.Add((r.IdCliente, idTipo))) { errori.Add($"Riga {r.Riga} ({nome}, {r.Tipo}): cliente e tipo ripetuti, vale la prima riga."); continue; }
            var nota = string.IsNullOrWhiteSpace(r.Nota) ? null : r.Nota.Trim();
            if (nota is { Length: > 300 }) nota = nota[..300];
            var compresa = Si(r.Compresa);
            var nonDovuta = Si(r.NonDovuta);
            var a = attuali.GetValueOrDefault((r.IdCliente, idTipo));
            if (a?.DataManuale?.Date == data && (a?.CompresaNelDvr ?? false) == compresa && (a?.NonDovuta ?? false) == nonDovuta
                && (a?.Nota ?? null) == nota) continue;
            modifiche.Add(new ModificaImport(r.Riga, r.IdCliente, nome, idTipo, r.Tipo!.Trim(), a?.DataManuale?.Date, a?.CompresaNelDvr ?? false,
                a?.NonDovuta ?? false, a?.Nota, data, compresa, nonDovuta, nota));
        }
        return (modifiche, errori);
    }
}
