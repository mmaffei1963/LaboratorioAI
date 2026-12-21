using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.Direzione;

// 21/12/2026 (Mirko): quota esterna dei controlli ArcLab. Definizione: docs/definizioni/definizione-analisi-interne-esterne.md
//  - quota esterna = prezzo di listino (metodo.CostoMetodoEuro) dei metodi con un laboratorio esterno ÷ prezzo di tutti i metodi;
//  - divisa per laboratorio (rigametodo.IdLabEsterno);
//  - metodi senza prezzo: la quota si calcola sugli altri; se nessun metodo ha il prezzo, si contano i metodi;
//  - ricalcolata ogni notte: riga nuova solo se cambia qualcosa; la correzione manuale decade se cambiano i metodi.

/// <summary>Un metodo di un controllo (riga di rigametodo con il prezzo di listino del metodo).</summary>
public sealed record MetodoControllo(int IdControllo, string NomeControllo, int IdMetodo, int? IdLabEsterno, string? NomeLaboratorio, decimal? Prezzo);

/// <summary>Quota esterna calcolata per un controllo. <see cref="Laboratori"/>: quota di ogni laboratorio sul totale (la somma è <see cref="Quota"/>).</summary>
public sealed record QuotaCalcolataControllo(
    int IdControllo, string NomeControllo, decimal Quota, IReadOnlyDictionary<int, decimal> Laboratori,
    IReadOnlyDictionary<int, string> NomiLaboratori, decimal PrezzoListino, int NumeroMetodi, int MetodiSenzaPrezzo, string Impronta)
{
    /// <summary>Nessun metodo ha il prezzo: quota sul numero dei metodi.</summary>
    public bool SenzaPrezzi => NumeroMetodi > 0 && MetodiSenzaPrezzo == NumeroMetodi;
}

/// <summary>La riga in vigore di un controllo, per decidere cosa fare dopo il calcolo.</summary>
public sealed record QuotaInVigore(OrigineQuotaEsterna Origine, DateTime ValidaDal, decimal Quota, IReadOnlyDictionary<int, decimal> Laboratori,
    decimal PrezzoListino, string Impronta);

public enum AzioneQuota
{
    /// <summary>Niente da fare.</summary>
    Nessuna,
    /// <summary>Prima riga del controllo: valida da <see cref="MotoreQuoteEsterne.InizioStorico"/>.</summary>
    Prima,
    /// <summary>La riga di oggi (calcolata) si aggiorna sul posto.</summary>
    AggiornaRigaDiOggi,
    /// <summary>Si chiude la riga in vigore a ieri e se ne apre una nuova da oggi.</summary>
    NuovaRiga,
    /// <summary>La correzione manuale decade (sono cambiati i metodi): si chiude a ieri e si apre una riga calcolata da oggi.</summary>
    DecadeCorrezione
}

public static class MotoreQuoteEsterne
{
    /// <summary>Validità della prima quota di ogni controllo: vale anche per i periodi passati, quando lo storico non c'era.</summary>
    public static readonly DateTime InizioStorico = new(2000, 1, 1);

    /// <summary>Differenza sotto la quale due quote sono uguali.</summary>
    public const decimal Tolleranza = 0.00005m;

    /// <summary>True se il metodo è affidato a un laboratorio esterno (in ArcLab gli Id possono essere negativi: conta solo ≠ 0).</summary>
    public static bool Esterno(int? idLab) => idLab is int i && i != 0;

    public static List<QuotaCalcolataControllo> Calcola(IEnumerable<MetodoControllo> metodi) =>
        metodi.GroupBy(m => m.IdControllo).Select(g => CalcolaControllo(g.ToList())).OrderBy(q => q.IdControllo).ToList();

    public static QuotaCalcolataControllo CalcolaControllo(IReadOnlyList<MetodoControllo> metodi)
    {
        var id = metodi[0].IdControllo;
        var nome = (metodi.Select(m => m.NomeControllo).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? "").Trim();
        var conPrezzo = metodi.Where(m => (m.Prezzo ?? 0m) > 0m).ToList();
        var senzaPrezzo = metodi.Count - conPrezzo.Count;
        var nomi = new Dictionary<int, string>();
        foreach (var m in metodi.Where(m => Esterno(m.IdLabEsterno)))
            if (!nomi.ContainsKey(m.IdLabEsterno!.Value)) nomi[m.IdLabEsterno.Value] = (m.NomeLaboratorio ?? "").Trim();

        // Peso di ogni metodo: il prezzo; se nessun metodo ha il prezzo, 1 per metodo.
        var base_ = conPrezzo.Count > 0 ? conPrezzo : metodi.ToList();
        decimal Peso(MetodoControllo m) => conPrezzo.Count > 0 ? m.Prezzo!.Value : 1m;
        var totale = base_.Sum(Peso);
        var labs = new Dictionary<int, decimal>();
        if (totale > 0m)
            foreach (var g in base_.Where(m => Esterno(m.IdLabEsterno)).GroupBy(m => m.IdLabEsterno!.Value))
                labs[g.Key] = Math.Round(g.Sum(Peso) / totale, 6);
        var quota = Math.Min(1m, labs.Values.Sum());
        return new QuotaCalcolataControllo(id, nome, quota, labs, nomi, conPrezzo.Sum(m => m.Prezzo!.Value), metodi.Count, senzaPrezzo,
            Impronta(metodi));
    }

    /// <summary>Impronta dei metodi e dei loro laboratori (non dei prezzi): se cambia, la correzione manuale decade.</summary>
    public static string Impronta(IEnumerable<MetodoControllo> metodi)
    {
        var testo = string.Join(";", metodi
            .Select(m => $"{m.IdMetodo.ToString(CultureInfo.InvariantCulture)}|{(Esterno(m.IdLabEsterno) ? m.IdLabEsterno!.Value.ToString(CultureInfo.InvariantCulture) : "0")}")
            .OrderBy(x => x, StringComparer.Ordinal));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(testo)));
    }

    /// <summary>Cosa fare con il controllo dopo il calcolo di stanotte.</summary>
    /// <param name="inVigore">Riga in vigore (vuota se il controllo non ne ha).</param>
    /// <param name="haStorico">Il controllo ha già delle righe (anche chiuse).</param>
    public static AzioneQuota Decidi(QuotaInVigore? inVigore, bool haStorico, QuotaCalcolataControllo calcolata, DateTime oggi)
    {
        if (inVigore is null) return haStorico ? AzioneQuota.NuovaRiga : AzioneQuota.Prima;
        if (inVigore.Origine == OrigineQuotaEsterna.Manuale)
            return string.Equals(inVigore.Impronta, calcolata.Impronta, StringComparison.OrdinalIgnoreCase) ? AzioneQuota.Nessuna : AzioneQuota.DecadeCorrezione;
        var uguale = string.Equals(inVigore.Impronta, calcolata.Impronta, StringComparison.OrdinalIgnoreCase)
                     && Math.Abs(inVigore.Quota - calcolata.Quota) < Tolleranza
                     && LaboratoriUguali(inVigore.Laboratori, calcolata.Laboratori)
                     && PrezzoUguale(inVigore.PrezzoListino, calcolata.PrezzoListino);
        if (uguale) return AzioneQuota.Nessuna;
        return inVigore.ValidaDal.Date >= oggi.Date ? AzioneQuota.AggiornaRigaDiOggi : AzioneQuota.NuovaRiga;
    }

    public static bool LaboratoriUguali(IReadOnlyDictionary<int, decimal> a, IReadOnlyDictionary<int, decimal> b) =>
        a.Count(x => x.Value != 0m) == b.Count(x => x.Value != 0m)
        && a.Where(x => x.Value != 0m).All(x => b.TryGetValue(x.Key, out var v) && Math.Abs(v - x.Value) < Tolleranza);

    /// <summary>Il peso cambia solo se il listino del controllo varia di almeno l'1 per mille.</summary>
    private static bool PrezzoUguale(decimal a, decimal b) => a == b || (a != 0m && Math.Abs(a - b) / Math.Abs(a) < 0.001m);

    /// <summary>Riga valida in una data: ValidaDal ≤ data ≤ ValidaAl (o aperta); a parità la più recente.</summary>
    public static T? ValidaIl<T>(IEnumerable<T> righe, DateTime data, Func<T, DateTime> dal, Func<T, DateTime?> al, Func<T, int> id) where T : class =>
        righe.Where(r => dal(r).Date <= data.Date && (al(r) is not DateTime a || a.Date >= data.Date))
            .OrderByDescending(r => dal(r)).ThenByDescending(id).FirstOrDefault();

    // ── Abbinamento laboratori ArcLab ↔ fornitori AZW per nome ──

    /// <summary>Parole che non distinguono un'azienda (forme societarie, parole generiche).</summary>
    private static readonly HashSet<string> ParoleVuote = new(StringComparer.Ordinal)
    {
        "SRL", "SPA", "SNC", "SAS", "SCARL", "SOCIETA", "SOCIO", "UNICO", "A", "DI", "DEI", "DEL", "DELLA", "DELLE", "DELL", "DELLO", "E", "IL", "LA",
        "LO", "GLI", "LE", "GRUPPO", "CENTRO", "ISTITUTO", "LABORATORIO", "LABORATORI", "FONDAZIONE", "CONSORTILE", "INC", "LTD", "DIREZIONE", "GENERALE"
    };

    /// <summary>Sigle usate in ArcLab al posto del nome intero.</summary>
    private static readonly Dictionary<string, string> Sigle = new(StringComparer.Ordinal)
    {
        ["IZS"] = "ZOOPROFILATTICO SPERIMENTALE",
        ["ARPAM"] = "ARPA MARCHE",
    };

    /// <summary>Parole significative di un nome: maiuscole, senza accenti e punteggiatura, sigle puntate unite (L.A.V. → LAV).</summary>
    public static HashSet<string> Parole(string? nome) => new(ParoleInOrdine(nome), StringComparer.Ordinal);

    /// <summary>Come <see cref="Parole"/>, nell'ordine del nome (la prima è la più distintiva: «EPTA» di «EPTA NORD»).</summary>
    public static List<string> ParoleInOrdine(string? nome)
    {
        var s = (nome ?? "").ToUpperInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in s)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || c == '.') continue;
            sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        var parole = new List<string>();
        foreach (var p in sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Sigle.TryGetValue(p, out var esteso))
            {
                foreach (var e in esteso.Split(' ')) if (!parole.Contains(e)) parole.Add(e);
                continue;
            }
            if (!ParoleVuote.Contains(p) && p.Length >= 2 && !parole.Contains(p)) parole.Add(p);
        }
        return parole;
    }

    /// <summary>Due nomi indicano la stessa azienda se le parole significative dell'uno sono tutte nell'altro.</summary>
    public static bool StessoNome(string? a, string? b)
    {
        var pa = Parole(a); var pb = Parole(b);
        if (pa.Count == 0 || pb.Count == 0) return false;
        return pa.IsSubsetOf(pb) || pb.IsSubsetOf(pa);
    }

    public sealed record LaboratorioArcLab(int IdLab, string Nome, bool Attivo);
    public sealed record FornitoreEst(string Codice, string Nome, int UltimoAnno);
    public sealed record AbbinamentoProposto(int? IdLab, string? NomeLaboratorio, string Codice, string NomeFornitore, bool DaVerificare, string? Note);

    /// <summary>
    /// Abbinamenti iniziali per nome. Da verificare quando un fornitore va a più laboratori o un laboratorio a più fornitori.
    /// I fornitori EST recenti (dall'anno <paramref name="annoMinimoSenzaLab"/>) che non sono in ArcLab entrano senza laboratorio.
    /// </summary>
    public static List<AbbinamentoProposto> ProponiAbbinamenti(IEnumerable<LaboratorioArcLab> laboratori, IEnumerable<FornitoreEst> fornitori, int annoMinimoSenzaLab)
    {
        var labs = laboratori.ToList();
        var forn = fornitori.Where(f => !string.IsNullOrWhiteSpace(f.Codice)).GroupBy(f => f.Codice.Trim())
            .Select(g => g.OrderByDescending(f => f.UltimoAnno).First() with { Codice = g.Key }).ToList();
        var coppie = (from f in forn from l in labs where StessoNome(l.Nome, f.Nome) select (l, f)).ToList();
        var risultato = new List<AbbinamentoProposto>();
        foreach (var (l, f) in coppie)
        {
            var labsDelFornitore = coppie.Where(c => c.f.Codice == f.Codice).Select(c => c.l).ToList();
            var fornDelLab = coppie.Where(c => c.l.IdLab == l.IdLab).Select(c => c.f).ToList();
            var note = new List<string>();
            if (labsDelFornitore.Count > 1)
                note.Add("Il fornitore corrisponde a più laboratori ArcLab: " + string.Join(", ", labsDelFornitore.Select(x => x.Nome.Trim().TrimEnd('.'))) + ".");
            if (fornDelLab.Count > 1)
                note.Add("Il laboratorio corrisponde a più fornitori AZW: " + string.Join(", ", fornDelLab.Select(x => $"{x.Codice} {x.Nome.Trim().TrimEnd('.')}")) + ".");
            risultato.Add(new AbbinamentoProposto(l.IdLab, l.Nome.Trim(), f.Codice, f.Nome.Trim(), note.Count > 0,
                note.Count > 0 ? string.Join(" ", note) : null));
        }
        foreach (var f in forn.Where(f => f.UltimoAnno >= annoMinimoSenzaLab && coppie.All(c => c.f.Codice != f.Codice)))
            risultato.Add(new AbbinamentoProposto(null, null, f.Codice, f.Nome.Trim(), true,
                "Nessun laboratorio ArcLab con questo nome: i suoi costi restano senza ricavi attribuiti."));
        return risultato.OrderBy(r => r.NomeLaboratorio ?? "~", StringComparer.CurrentCultureIgnoreCase).ThenBy(r => r.Codice, StringComparer.Ordinal).ToList();
    }
}
