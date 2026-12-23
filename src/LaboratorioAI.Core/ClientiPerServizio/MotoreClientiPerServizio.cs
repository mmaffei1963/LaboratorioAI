using System.Text.RegularExpressions;
using LaboratorioAI.Core.Direzione;
using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.ClientiPerServizio;

// 16/12/2026: Clienti per servizio (docs/definizioni/definizione-clienti-per-servizio.md §2–3). Motore puro, senza accesso ai dati.

public sealed record SedeCliente(int IdInsediamento, string? Nome, string? Indirizzo, string? Cap, string? Citta, string? Provincia, string? Email);

/// <summary>Cliente ArcLab attivo con le sue sedi attive.
/// 17/12/2026: CodiceFiscale (dall'anagrafica AZW: in ArcLab è quasi sempre vuoto), per associazioni e A.S.D. senza P.IVA.</summary>
public sealed record ClienteServizi(int IdClienteArcLab, string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? EmailCliente,
    IReadOnlyList<SedeCliente> Sedi, string? CodiceFiscale = null);

public sealed record CommessaServizio(int IdCommessa, int IdInsediamento, int IdTipoCommessa, int? IdTipoIncarico, string? Descrizione,
    DateTime DataCommessa, DateTime? DataScadenza, bool Chiusa, DateTime? UltimaPrestazione);

/// <summary>Riga di fattura AZW (FE, importo diverso da zero) del periodo.</summary>
public sealed record RigaFatturaServizio(string CodiceCliente, int Anno, string Numero, DateTime Data, string? Centro, string? Voce,
    string? Commessa, string? Descrizione);

public sealed class DatiClientiPerServizio
{
    public required IReadOnlyList<ClienteServizi> Clienti { get; init; }
    public required IReadOnlyList<CommessaServizio> Commesse { get; init; }
    /// <summary>Righe di fattura già limitate al periodo.</summary>
    public required IReadOnlyList<RigaFatturaServizio> Righe { get; init; }
    /// <summary>Contabilità analitica per documento («cliente|anno|numero») → (centro, commessa), per le righe senza commessa.</summary>
    public required IReadOnlyDictionary<string, List<(string Centro, string Commessa)>> Analitica { get; init; }
    public required IReadOnlyDictionary<string, string> NomiCommesseAzw { get; init; }
    /// <summary>Codice cliente AZW → zona e email dell'anagrafica AZW.</summary>
    public required IReadOnlyDictionary<string, (string? Zona, string? Email)> AnagraficaAzw { get; init; }
    public required IReadOnlyDictionary<string, string> NomiResponsabili { get; init; }
    /// <summary>19/12/2026: commesse AZW che non sono consulenti (commerciali, campionatori, laboratorio).</summary>
    public IReadOnlySet<string> CommesseNonConsulenti { get; init; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public required DateTime Oggi { get; init; }
    public required DateTime Dal { get; init; }
}

/// <param name="NonConsulente">19/12/2026: commessa segnata «non è un consulente» (non va nel filtro Consulente).</param>
public sealed record EsecutoreServizio(string Codice, string Nome, int Righe, bool NonConsulente = false);

/// <param name="SediArcLab">23/12/2026 (lavoro per sede): sedi con una commessa ArcLab attiva del servizio → ultima attività
/// su quella sede. Vuoto = servizio che risulta solo da AZW.</param>
public sealed record ServizioCliente(string Macrocategoria, bool CommessaAttiva, bool FattureNelPeriodo, IReadOnlyList<EsecutoreServizio> Esecutori,
    DateTime? UltimaFattura, DateTime? UltimaAttivitaArcLab, string? Incongruenza, IReadOnlyDictionary<int, DateTime>? SediArcLab = null);

public sealed record ClienteConServizi(ClienteServizi Cliente, string? Zona, string? Responsabile, IReadOnlyList<string> Email,
    IReadOnlyList<ServizioCliente> Servizi);

/// <summary>Riga o commessa senza macrocategoria: da abbinare dalla pagina.</summary>
public sealed record DaAbbinare(string Fonte, string Valore, string Esempio, int Quante);

public sealed record EsitoClientiPerServizio(IReadOnlyList<ClienteConServizi> Clienti, IReadOnlyList<DaAbbinare> DaAbbinare,
    IReadOnlyDictionary<string, int> Contatori);

public static class MotoreClientiPerServizio
{
    public const string UfficioFormazione = "Ufficio formazione";
    public static readonly int[] Periodi = { 12, 24, 36, 48 };
    public const int PeriodoPredefinito = 24;

    public static int PeriodoValido(int? mesi) => mesi is int m && Periodi.Contains(m) ? m : PeriodoPredefinito;

    public static string ChiaveDocumento(string codiceCliente, int anno, string numero) => $"{codiceCliente}|{anno}|{numero}";

    public static EsitoClientiPerServizio Calcola(DatiClientiPerServizio d, RegoleMacrocategoria regole)
    {
        var contatori = new Dictionary<string, int>();
        void Conta(string k) => contatori[k] = contatori.TryGetValue(k, out var n) ? n + 1 : 1;
        var daAbbinare = new Dictionary<(string, string), (string Esempio, int Quante)>();
        void DaAbbinareAdd(string fonte, string valore, string esempio) =>
            daAbbinare[(fonte, valore)] = daAbbinare.TryGetValue((fonte, valore), out var x) ? (x.Esempio, x.Quante + 1) : (esempio, 1);

        // ── Fatture AZW del periodo: codice cliente → macrocategoria → commesse (righe) e ultima data ──
        var fatture = new Dictionary<string, Dictionary<string, (Dictionary<string, int> Commesse, DateTime Ultima)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in d.Righe)
        {
            var macro = regole.DaRigaFattura(r.Centro, r.Voce, r.Descrizione);
            if (macro == Macrocategorie.Esclusa) { Conta("righe di laboratorio escluse"); continue; }
            if (macro is null)
            {
                Conta("righe senza macrocategoria");
                DaAbbinareAdd("Riga di fattura AZW", $"voce {(string.IsNullOrWhiteSpace(r.Voce) ? "(vuota)" : r.Voce!.Trim())}, centro {r.Centro?.Trim()}", r.Descrizione ?? "");
                continue;
            }
            var cod = r.CodiceCliente.Trim();
            string? commessa = string.IsNullOrWhiteSpace(r.Commessa) ? null : r.Commessa.Trim().ToUpperInvariant();
            if (commessa is null && d.Analitica.TryGetValue(ChiaveDocumento(cod, r.Anno, r.Numero.Trim()), out var an))
            {
                commessa = RicercaDocumentiAzw.CommessaDiRiserva(an, r.Centro)?.Trim().ToUpperInvariant();
                if (commessa is not null) Conta("commessa dalla contabilità analitica");
            }
            else if (commessa is not null) Conta("commessa sulla riga");
            if (commessa is null) Conta("commessa non trovata");
            if (!fatture.TryGetValue(cod, out var perMacro)) fatture[cod] = perMacro = new();
            if (!perMacro.TryGetValue(macro, out var x)) x = (new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase), DateTime.MinValue);
            if (commessa is not null) x.Commesse[commessa] = x.Commesse.TryGetValue(commessa, out var n) ? n + 1 : 1;
            perMacro[macro] = (x.Commesse, r.Data > x.Ultima ? r.Data : x.Ultima);
        }

        // ── Commesse ArcLab attive ──
        var clientePerSede = d.Clienti.SelectMany(c => c.Sedi.Select(s => (s.IdInsediamento, c))).ToDictionary(x => x.IdInsediamento, x => x.c);
        var arclab = new Dictionary<int, Dictionary<string, DateTime>>();   // cliente → macro → ultima attività
        var perSede = new Dictionary<(int Cliente, string Macro), Dictionary<int, DateTime>>();   // 23/12/2026: sede → ultima attività
        foreach (var c in d.Commesse)
        {
            if (c.IdTipoCommessa == 3) continue;
            if (c.Chiusa) { Conta("commesse chiuse"); continue; }
            if (c.DataScadenza is DateTime sc && sc.Date < d.Oggi.Date) { Conta("commesse scadute"); continue; }
            if (!clientePerSede.TryGetValue(c.IdInsediamento, out var cli)) { Conta("commesse di sedi o clienti non attivi"); continue; }
            var macro = regole.DaCommessa(c.IdTipoCommessa, c.IdTipoIncarico, c.Descrizione);
            if (macro == Macrocategorie.Esclusa) { Conta("commesse di laboratorio escluse"); continue; }
            if (macro is null)
            {
                Conta("commesse senza macrocategoria");
                DaAbbinareAdd("Commessa ArcLab", c.Descrizione?.Trim() ?? "(senza descrizione)", $"commessa {c.IdCommessa}");
                continue;
            }
            var attivita = c.UltimaPrestazione is DateTime up && up > c.DataCommessa ? up : c.DataCommessa;
            var fatturata = cli.CodiceCliente is { } cod && fatture.TryGetValue(cod.Trim(), out var pm) && pm.ContainsKey(macro);
            if (attivita.Date >= d.Dal.Date) Conta("commesse attive per prestazioni o data");
            else if (fatturata) Conta("commesse attive solo per fattura");
            else { Conta("commesse senza attività nel periodo"); continue; }
            if (!arclab.TryGetValue(cli.IdClienteArcLab, out var m)) arclab[cli.IdClienteArcLab] = m = new();
            m[macro] = m.TryGetValue(macro, out var prec) && prec > attivita ? prec : attivita;
            if (!perSede.TryGetValue((cli.IdClienteArcLab, macro), out var ps)) perSede[(cli.IdClienteArcLab, macro)] = ps = new();
            ps[c.IdInsediamento] = ps.TryGetValue(c.IdInsediamento, out var precS) && precS > attivita ? precS : attivita;
        }

        // ── Incrocio per cliente ArcLab attivo ──
        var risultato = new List<ClienteConServizi>();
        var codiciTrovati = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var cli in d.Clienti)
        {
            var cod = cli.CodiceCliente?.Trim();
            var fatt = cod is not null && fatture.TryGetValue(cod, out var f) ? f : null;
            if (fatt is not null) codiciTrovati.Add(cod!);
            var arc = arclab.TryGetValue(cli.IdClienteArcLab, out var a) ? a : null;
            var macro = Macrocategorie.Tutte.Where(m => (fatt?.ContainsKey(m) ?? false) || (arc?.ContainsKey(m) ?? false)).ToList();
            if (macro.Count == 0) continue;
            var servizi = macro.Select(m =>
            {
                var haF = fatt is not null && fatt.TryGetValue(m, out var fm);
                var haA = arc is not null && arc.ContainsKey(m);
                IReadOnlyList<EsecutoreServizio> esecutori = m == Macrocategorie.Formazione
                    ? new[] { new EsecutoreServizio("", UfficioFormazione, 0) }
                    : haF ? fatt![m].Commesse.OrderBy(x => d.CommesseNonConsulenti.Contains(x.Key)).ThenByDescending(x => x.Value).ThenBy(x => x.Key)
                        .Select(x => new EsecutoreServizio(x.Key, d.NomiCommesseAzw.TryGetValue(x.Key, out var n) && !string.IsNullOrWhiteSpace(n) ? n.Trim() : x.Key, x.Value,
                            d.CommesseNonConsulenti.Contains(x.Key))).ToList()
                    : Array.Empty<EsecutoreServizio>();
                string? incongruenza = haA && !haF ? "Commessa attiva ma nessuna fattura nel periodo"
                    : haF && !haA ? "Fatture senza commessa ArcLab attiva" : null;
                if (m == Macrocategorie.Formazione) incongruenza = null;   // la formazione non si registra più in ArcLab
                return new ServizioCliente(m, haA, haF, esecutori, haF ? fatt![m].Ultima : null, haA ? arc![m] : null, incongruenza,
                    perSede.TryGetValue((cli.IdClienteArcLab, m), out var sedi) ? sedi : null);
            }).ToList();
            (string? Zona, string? Email) azw = cod is not null && d.AnagraficaAzw.TryGetValue(cod, out var z) ? z : (null, null);
            var zona = string.IsNullOrWhiteSpace(azw.Zona) ? null : azw.Zona.Trim().ToUpperInvariant();
            var resp = zona is not null && d.NomiResponsabili.TryGetValue(zona, out var nr) ? nr : null;
            var email = EmailUtilizzabili(new[] { cli.EmailCliente }.Concat(cli.Sedi.Select(s => s.Email)).Append(azw.Email));
            risultato.Add(new ClienteConServizi(cli, zona, resp, email, servizi));
        }
        contatori["codici AZW fatturati senza cliente attivo in ArcLab"] = fatture.Keys.Count(k => !codiciTrovati.Contains(k));

        var abbinare = daAbbinare.Select(x => new DaAbbinare(x.Key.Item1, x.Key.Item2, x.Value.Esempio, x.Value.Quante))
            .OrderByDescending(x => x.Quante).ToList();
        return new EsitoClientiPerServizio(risultato.OrderBy(r => r.Cliente.RagioneSociale, StringComparer.CurrentCultureIgnoreCase).ToList(), abbinare, contatori);
    }

    // ── Email per le circolari ──
    private static readonly Regex FormaEmail = new(@"^[^@\s]+@[^@\s]+\.[a-z]{2,}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly string[] DominiPec = { "legalmail", "postacert", "arubapec", "sicurezzapostale", "cert", "pec" };

    /// <summary>
    /// Email utilizzabili: indirizzi ben formati, non PEC, senza doppioni (minuscolo). Un campo può contenere più indirizzi
    /// separati da «;», «,» o spazi.
    /// </summary>
    public static IReadOnlyList<string> EmailUtilizzabili(IEnumerable<string?> campi)
    {
        var l = new List<string>();
        foreach (var campo in campi)
            foreach (var e in (campo ?? "").Split(new[] { ';', ',', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var x = e.Trim().Trim('<', '>', '.').ToLowerInvariant();
                if (!FormaEmail.IsMatch(x) || EPec(x) || l.Contains(x)) continue;
                l.Add(x);
            }
        return l;
    }

    /// <summary>PEC: un pezzo del dominio è «pec», «cert», legalmail… oppure inizia o finisce con «pec» (es. arubapec, pecimprese).</summary>
    public static bool EPec(string email)
    {
        var at = email.LastIndexOf('@');
        if (at < 0) return false;
        var pezzi = email[(at + 1)..].ToLowerInvariant().Split('.');
        return pezzi.Any(p => DominiPec.Contains(p) || p.StartsWith("pec") || p.EndsWith("pec") || p.StartsWith("legalmail") || p.StartsWith("postacert"));
    }

    // ── Copertura dei dati ──
    /// <summary>
    /// Primo mese con almeno <paramref name="soglia"/> prestazioni: da lì in poi ArcLab registra le prestazioni con regolarità
    /// (al 16/12/2026: marzo 2023). Null se nessun mese arriva alla soglia.
    /// </summary>
    public static DateTime? PrimoMeseRegolare(IEnumerable<(int Anno, int Mese, int Quante)> mesi, int soglia = 200) =>
        mesi.GroupBy(m => (m.Anno, m.Mese)).Where(g => g.Sum(x => x.Quante) >= soglia)
            .Select(g => new DateTime(g.Key.Anno, g.Key.Mese, 1)).OrderBy(x => x).Cast<DateTime?>().FirstOrDefault();
}

/// <summary>
/// Controllo delle copie di ArcLab nell'import notturno (16/12/2026, richiesta di Mirko): se la lettura non dà righe o ne dà
/// molte meno della notte prima, le tabelle non si svuotano e restano i dati precedenti.
/// </summary>
public static class ControlloCopieArcLab
{
    public const double QuotaMinima = 0.8;

    /// <summary>Null se la copia nuova si può usare; altrimenti il motivo da scrivere nel log.</summary>
    public static string? Motivo(string tabella, int righeAttuali, int righeNuove)
    {
        if (righeNuove == 0 && righeAttuali > 0) return $"{tabella}: nessuna riga letta da ArcLab (la notte prima {righeAttuali:N0})";
        if (righeAttuali >= 100 && righeNuove < righeAttuali * QuotaMinima)
            return $"{tabella}: lette {righeNuove:N0} righe contro {righeAttuali:N0} della notte prima (meno dell'{QuotaMinima:P0})";
        return null;
    }
}
