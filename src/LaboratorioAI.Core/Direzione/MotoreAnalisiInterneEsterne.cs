using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.Direzione;

// 21/12/2026 (Mirko): «Analisi interne ed esterne: valori reali». Definizione: docs/definizioni/definizione-analisi-interne-esterne.md
//  - ricavi di analisi = voci del gruppo «Analisi» (Spettanze consulenti), gli stessi importi del Consuntivo per area, voce per voce;
//  - ogni riga di fattura AZW cita i certificati ArcLab → controllo → quota esterna valida alla data del certificato;
//  - righe senza certificati riconosciuti: quota media della stessa voce nel periodo («stimato»);
//  - quota della voce = media delle righe pesata sull'importo, applicata al ricavo della voce del Consuntivo;
//  - costi esterni = voce EST per fornitore (gruppi laboratorio ↔ fornitori); costi interni = area Laboratorio (04) senza EST;
//  - confronto con la divisione di oggi (voci del gruppo «Analisi esterne» = esterne, il resto interne).

/// <summary>Riga di fattura di vendita AZW di una voce di analisi (importo con segno: note di credito negative).</summary>
public sealed record RigaVenditaAnalisi(string Voce, DateTime Data, decimal Importo, string? Descrizione);

/// <summary>Certificato ArcLab con la data e il controllo (della commessa) di un suo campione.</summary>
public sealed record CertificatoControllo(string Numero, DateTime Data, int IdControllo);

/// <summary>Quota esterna di un controllo in un periodo (righe di dir.QuoteEsterneControlli con i loro laboratori).</summary>
public sealed record PeriodoQuotaControllo(int Id, int IdControllo, DateTime Dal, DateTime? Al, decimal Quota, decimal Peso,
    IReadOnlyDictionary<int, decimal> Laboratori);

/// <summary>Costo (positivo) delle fatture EST di un fornitore in un mese.</summary>
public sealed record CostoFornitoreMese(string Codice, string Nome, int Anno, int Mese, decimal Importo);

/// <summary>Costo atteso dal listino dei laboratori (LabEstMetodo) per le prove di un laboratorio accettate in un mese.</summary>
public sealed record CostoAttesoMese(int IdLab, int Anno, int Mese, decimal Importo, int Prove, int ProveSenzaCosto);

/// <summary>Abbinamento attivo laboratorio ArcLab ↔ fornitore AZW.</summary>
public sealed record AbbinamentoFornitore(int? IdLab, string? NomeLaboratorio, string Codice, string NomeFornitore, bool DaVerificare);

public sealed class DatiAnalisiInterneEsterne
{
    public DateTime Dal { get; init; }
    public DateTime Al { get; init; }
    /// <summary>Voci del gruppo «Analisi»: codice → (descrizione, ricavo del Consuntivo nel periodo, tutte le aree).</summary>
    public IReadOnlyDictionary<string, (string Descrizione, decimal Ricavo)> RicaviVoci { get; init; } = new Dictionary<string, (string, decimal)>();
    /// <summary>Voci considerate esterne oggi (gruppo «Analisi esterne», es. ANE).</summary>
    public IReadOnlySet<string> VociEsterneOggi { get; init; } = new HashSet<string>();
    public IReadOnlyList<RigaVenditaAnalisi> Vendite { get; init; } = [];
    public IReadOnlyList<CertificatoControllo> Certificati { get; init; } = [];
    public IReadOnlyList<PeriodoQuotaControllo> Quote { get; init; } = [];
    /// <summary>Costi dell'area Laboratorio senza la voce EST (positivi).</summary>
    public decimal CostiInterni { get; init; }
    public IReadOnlyList<CostoFornitoreMese> CostiEsterni { get; init; } = [];
    public IReadOnlyList<CostoAttesoMese> CostiAttesi { get; init; } = [];
    public IReadOnlyList<AbbinamentoFornitore> Abbinamenti { get; init; } = [];
    /// <summary>
    /// 21/12/2026: voci tutte esterne di un fornitore (voce → codice fornitore AZW), es. AND → Omega: quota 100%, senza certificati.
    /// </summary>
    public IReadOnlyDictionary<string, string> VociDedicate { get; init; } = new Dictionary<string, string>();
    /// <summary>Nomi dei laboratori ArcLab (IdLabEsterno → nome).</summary>
    public IReadOnlyDictionary<int, string> NomiLaboratori { get; init; } = new Dictionary<int, string>();
}

public sealed class VoceAnalisiReale
{
    public string Voce { get; init; } = "";
    public string Descrizione { get; init; } = "";
    public bool EsternaOggi { get; init; }
    public decimal Ricavi { get; init; }
    /// <summary>Quota esterna della voce (0..1).</summary>
    public decimal Quota { get; init; }
    public decimal RicaviEsterni => Ricavi * Quota;
    public decimal RicaviInterni => Ricavi - RicaviEsterni;
    /// <summary>Peso (0..1) delle righe di fattura senza certificati riconosciuti: quota stimata con la media della voce.</summary>
    public decimal PesoStimato { get; init; }
    /// <summary>Peso (0..1) delle righe senza certificati ma con il nome di un laboratorio esterno nella descrizione (tutte esterne).</summary>
    public decimal PesoDaNome { get; init; }
    public int RigheFattura { get; init; }
    /// <summary>Voce tutta esterna di un fornitore (regola in «Laboratori e fornitori»): nome del gruppo; vuoto se si usano i certificati.</summary>
    public string? TuttaDi { get; set; }
    /// <summary>Ricavi esterni per gruppo di laboratori.</summary>
    public Dictionary<string, decimal> PerGruppo { get; } = new(StringComparer.Ordinal);
}

public sealed class MeseLaboratorio
{
    public int Anno { get; init; }
    public int Mese { get; init; }
    public decimal Fatture { get; set; }
    public decimal Atteso { get; set; }
    public int Prove { get; set; }
    public int ProveSenzaCosto { get; set; }
}

public sealed class GruppoLaboratori
{
    public string Chiave { get; init; } = "";
    public string Nome { get; set; } = "";
    public List<int> Laboratori { get; } = [];
    public List<string> Fornitori { get; } = [];
    public bool DaVerificare { get; set; }
    public decimal Ricavi { get; set; }
    public decimal Costi { get; set; }
    public decimal Margine => Ricavi - Costi;
    public decimal Atteso => Mesi.Sum(m => m.Atteso);
    public int Prove => Mesi.Sum(m => m.Prove);
    public int ProveSenzaCosto => Mesi.Sum(m => m.ProveSenzaCosto);
    public List<MeseLaboratorio> Mesi { get; } = [];
    public List<string> Avvisi { get; } = [];
}

public sealed class RisultatoAnalisiInterneEsterne
{
    public DateTime Dal { get; init; }
    public DateTime Al { get; init; }
    public List<VoceAnalisiReale> Voci { get; init; } = [];
    public List<GruppoLaboratori> Gruppi { get; init; } = [];
    public decimal Ricavi => Voci.Sum(v => v.Ricavi);
    public decimal RicaviEsterni => Voci.Sum(v => v.RicaviEsterni);
    public decimal RicaviInterni => Ricavi - RicaviEsterni;
    public decimal CostiInterni { get; init; }
    public decimal CostiEsterni => Gruppi.Sum(g => g.Costi);
    public decimal MargineInterne => RicaviInterni - CostiInterni;
    public decimal MargineEsterne => RicaviEsterni - CostiEsterni;
    // Divisione di oggi (voce ANE = esterne).
    public decimal RicaviEsterniOggi => Voci.Where(v => v.EsternaOggi).Sum(v => v.Ricavi);
    public decimal RicaviInterniOggi => Ricavi - RicaviEsterniOggi;
    public decimal MargineInterneOggi => RicaviInterniOggi - CostiInterni;
    public decimal MargineEsterneOggi => RicaviEsterniOggi - CostiEsterni;
    /// <summary>Peso (0..1) delle righe di fattura stimate sul totale fatturato delle voci di analisi.</summary>
    public decimal PesoStimato { get; init; }
    /// <summary>Peso (0..1) delle righe attribuite dal nome del laboratorio nella descrizione.</summary>
    public decimal PesoDaNome { get; init; }
    /// <summary>Peso (0..1) delle prove esterne senza costo nel listino del laboratorio.</summary>
    public decimal QuotaProveSenzaCosto { get; init; }
    public List<string> Avvisi { get; init; } = [];
}

public static class MotoreAnalisiInterneEsterne
{
    /// <summary>Voce AZW dei costi delle analisi esterne.</summary>
    public const string VoceCostiEsterni = "EST";
    public const string ChiaveNonDeterminato = "ND";

    /// <summary>Numero di certificato ArcLab nella descrizione della fattura (es. «1416-01-89A25»; Legionella «12000134-04-54A25»).</summary>
    private static readonly Regex Certificato = new(@"\b(\d{1,9}-\d{2}-\d{1,4}[A-Z]\d{2})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static List<string> Certificati(string? descrizione) =>
        string.IsNullOrEmpty(descrizione) ? [] :
        Certificato.Matches(descrizione).Select(m => m.Groups[1].Value.ToUpperInvariant()).Distinct().ToList();

    /// <summary>Quota (e laboratori) di una riga di fattura dai suoi certificati; null se nessun certificato è riconosciuto.</summary>
    public static (decimal Quota, Dictionary<int, decimal> Labs)? QuotaRiga(
        IReadOnlyList<string> certificati, ILookup<string, CertificatoControllo> perNumero, ILookup<int, PeriodoQuotaControllo> perControllo)
    {
        decimal pesi = 0m, quota = 0m;
        var labs = new Dictionary<int, decimal>();
        var trovate = new List<(PeriodoQuotaControllo Q, decimal Peso)>();
        foreach (var n in certificati)
            foreach (var c in perNumero[n])
            {
                var q = MotoreQuoteEsterne.ValidaIl(perControllo[c.IdControllo], c.Data, x => x.Dal, x => x.Al, x => x.Id);
                if (q is not null) trovate.Add((q, q.Peso));
            }
        if (trovate.Count == 0) return null;
        // Peso: prezzo di listino del controllo; se manca, tutti uguali.
        var usaPeso = trovate.All(t => t.Peso > 0m);
        foreach (var (q, p) in trovate)
        {
            var w = usaPeso ? p : 1m;
            pesi += w; quota += w * q.Quota;
            foreach (var l in q.Laboratori) labs[l.Key] = labs.GetValueOrDefault(l.Key) + w * l.Value;
        }
        foreach (var k in labs.Keys.ToList()) labs[k] /= pesi;
        return (quota / pesi, labs);
    }

    public static RisultatoAnalisiInterneEsterne Calcola(DatiAnalisiInterneEsterne d)
    {
        var avvisi = new List<string>();
        var perNumero = d.Certificati.ToLookup(c => c.Numero.Trim().ToUpperInvariant());
        var perControllo = d.Quote.ToLookup(q => q.IdControllo);

        // Gruppi di laboratori: laboratori e fornitori legati da un abbinamento (anche a catena) formano un gruppo.
        var gruppi = new Gruppi();
        foreach (var a in d.Abbinamenti)
            if (a.IdLab is int l) gruppi.Unisci(Gruppi.Lab(l), Gruppi.Forn(a.Codice));
            else gruppi.Trova(Gruppi.Forn(a.Codice));
        var risultatoGruppi = new Dictionary<string, GruppoLaboratori>(StringComparer.Ordinal);
        GruppoLaboratori Gruppo(string nodo)
        {
            var radice = nodo == ChiaveNonDeterminato ? nodo : gruppi.Trova(nodo);
            if (!risultatoGruppi.TryGetValue(radice, out var g)) risultatoGruppi[radice] = g = new GruppoLaboratori { Chiave = radice };
            return g;
        }

        // Voci: quota dalle righe di fattura.
        var voci = new List<VoceAnalisiReale>();
        decimal totVendite = 0m, totStimato = 0m, totNome = 0m;
        var candidati = Candidati(d);
        var vendite = d.Vendite.Where(v => d.RicaviVoci.ContainsKey(v.Voce.Trim())).GroupBy(v => v.Voce.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);
        foreach (var (codice, (descrizione, ricavo)) in d.RicaviVoci.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var esternaOggi = d.VociEsterneOggi.Contains(codice);
            var righe = vendite.GetValueOrDefault(codice) ?? [];
            // Voce dedicata a un fornitore (es. AND → Omega): tutta esterna e tutta sua, senza guardare i certificati.
            if (d.VociDedicate.TryGetValue(codice, out var fornitoreDedicato))
            {
                var g = Gruppo(Gruppi.Forn(fornitoreDedicato));
                var dedicata = new VoceAnalisiReale
                {
                    Voce = codice, Descrizione = descrizione, EsternaOggi = esternaOggi, Ricavi = ricavo, Quota = 1m, PesoStimato = 0m,
                    RigheFattura = righe.Count, TuttaDi = g.Chiave
                };
                if (ricavo != 0m) dedicata.PerGruppo[g.Chiave] = ricavo;
                totVendite += Math.Abs(righe.Sum(r => r.Importo));
                voci.Add(dedicata);
                continue;
            }
            decimal collegato = 0m, esterno = 0m, nonCollegato = 0m;
            var labs = new Dictionary<int, decimal>();
            decimal daNome = 0m;
            var perNome = new Dictionary<string, decimal>(StringComparer.Ordinal);
            foreach (var r in righe)
            {
                var q = QuotaRiga(Certificati(r.Descrizione), perNumero, perControllo);
                if (q is null)
                {
                    // 21/12/2026 (Mirko): senza certificati ArcLab, il nome del laboratorio nella descrizione
                    // («Rif. rapporto di prova Gruppo CSA n. …») rende la riga tutta esterna e tutta di quel laboratorio.
                    var nodo = LaboratorioNellaDescrizione(r.Descrizione, candidati);
                    if (nodo is not null) { daNome += r.Importo; perNome[nodo] = perNome.GetValueOrDefault(nodo) + r.Importo; }
                    else nonCollegato += r.Importo;
                    continue;
                }
                collegato += r.Importo; esterno += r.Importo * q.Value.Quota;
                foreach (var l in q.Value.Labs) labs[l.Key] = labs.GetValueOrDefault(l.Key) + r.Importo * l.Value;
            }
            var venduto = collegato + daNome + nonCollegato;
            // Quota media della voce (solo righe con certificati); senza: 100% se la voce è esterna oggi, altrimenti 0.
            var media = collegato != 0m ? esterno / collegato : esternaOggi ? 1m : 0m;
            decimal quota, stimato, pesoNome;
            if (venduto != 0m)
            {
                quota = (esterno + daNome + nonCollegato * media) / venduto;
                stimato = nonCollegato / venduto;
                pesoNome = daNome / venduto;
            }
            else { quota = media; stimato = ricavo != 0m ? 1m : 0m; pesoNome = 0m; }
            quota = Math.Clamp(quota, 0m, 1m);
            stimato = Math.Clamp(stimato, 0m, 1m);
            totVendite += Math.Abs(venduto); totStimato += Math.Abs(nonCollegato); totNome += Math.Abs(daNome);

            var voce = new VoceAnalisiReale
            {
                Voce = codice, Descrizione = descrizione, EsternaOggi = esternaOggi, Ricavi = ricavo, Quota = quota, PesoStimato = stimato,
                PesoDaNome = Math.Clamp(pesoNome, 0m, 1m), RigheFattura = righe.Count
            };
            // Ricavi esterni per laboratorio (pesi in importo di fattura): righe con certificati col loro laboratorio, righe col nome
            // al laboratorio nominato, righe stimate in proporzione alle righe con certificati (o «non determinato»).
            var sommaLabs = labs.Values.Sum();
            var pesi = new Dictionary<string, decimal>(StringComparer.Ordinal);
            void Aggiungi(string nodo, decimal w) { var g = Gruppo(nodo); pesi[g.Chiave] = pesi.GetValueOrDefault(g.Chiave) + w; }
            foreach (var l in labs) Aggiungi(Gruppi.Lab(l.Key), l.Value + (sommaLabs != 0m ? nonCollegato * media * l.Value / sommaLabs : 0m));
            foreach (var n in perNome) Aggiungi(n.Key, n.Value);
            if (sommaLabs == 0m && nonCollegato * media != 0m) Aggiungi(ChiaveNonDeterminato, nonCollegato * media);
            var sommaPesi = pesi.Values.Sum();
            var ricEsterni = voce.RicaviEsterni;
            if (ricEsterni != 0m)
            {
                if (sommaPesi != 0m)
                    foreach (var w in pesi) voce.PerGruppo[w.Key] = voce.PerGruppo.GetValueOrDefault(w.Key) + ricEsterni * w.Value / sommaPesi;
                else voce.PerGruppo[Gruppo(ChiaveNonDeterminato).Chiave] = ricEsterni;
            }
            voci.Add(voce);
        }
        foreach (var v in voci)
            foreach (var p in v.PerGruppo) risultatoGruppi[p.Key].Ricavi += p.Value;

        // Costi delle fatture EST per fornitore e mese.
        foreach (var c in d.CostiEsterni)
        {
            var g = Gruppo(Gruppi.Forn(c.Codice));
            if (!string.IsNullOrWhiteSpace(c.Codice)) AggiungiFornitore(g, c.Codice, c.Nome, false);
            g.Costi += c.Importo;
            Mese(g, c.Anno, c.Mese).Fatture += c.Importo;
        }
        // Costo atteso dal listino dei laboratori.
        foreach (var c in d.CostiAttesi)
        {
            var g = Gruppo(Gruppi.Lab(c.IdLab));
            var m = Mese(g, c.Anno, c.Mese);
            m.Atteso += c.Importo; m.Prove += c.Prove; m.ProveSenzaCosto += c.ProveSenzaCosto;
        }

        // Nomi e controlli dei gruppi.
        foreach (var g in risultatoGruppi.Values)
        {
            foreach (var nodo in gruppi.Membri(g.Chiave))
                if (nodo.StartsWith("L:", StringComparison.Ordinal) && int.TryParse(nodo[2..], out var id) && !g.Laboratori.Contains(id)) g.Laboratori.Add(id);
            foreach (var a in d.Abbinamenti.Where(a => gruppi.Trova(Gruppi.Forn(a.Codice)) == g.Chiave))
            {
                AggiungiFornitore(g, a.Codice, a.NomeFornitore, true);
                if (a.DaVerificare) g.DaVerificare = true;
            }
            var nomiLab = g.Laboratori.Select(i => d.NomiLaboratori.TryGetValue(i, out var n) ? n.Trim() : $"Laboratorio {i}")
                .Distinct().OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
            g.Nome = g.Chiave == ChiaveNonDeterminato ? "Laboratorio non determinato"
                : nomiLab.Count > 0 ? string.Join(" + ", nomiLab)
                : g.Fornitori.Count > 0 ? string.Join(" + ", g.Fornitori.Select(f => f[(f.IndexOf(' ') + 1)..]))
                : "Fornitore non indicato";
            g.Mesi.Sort((a, b) => (a.Anno * 100 + a.Mese).CompareTo(b.Anno * 100 + b.Mese));
            if (g.Chiave == ChiaveNonDeterminato)
                g.Avvisi.Add("Ricavi esterni di voci senza righe collegate a un controllo: il laboratorio non si sa.");
            else if (g.Laboratori.Count == 0 && g.Costi != 0m && g.Ricavi == 0m)
                g.Avvisi.Add(g.Fornitori.Count == 0 ? "Fatture EST senza fornitore." : "Fornitore senza laboratorio ArcLab: costi senza ricavi attribuiti.");
            else if (g.Fornitori.Count == 0 && g.Ricavi != 0m)
                g.Avvisi.Add("Laboratorio senza fornitore AZW abbinato: ricavi senza costi.");
            if (g.DaVerificare) g.Avvisi.Add("Abbinamento da verificare.");
        }

        foreach (var v in voci.Where(v => v.TuttaDi is not null)) v.TuttaDi = risultatoGruppi[v.TuttaDi!].Nome;

        var listaGruppi = risultatoGruppi.Values.Where(g => g.Ricavi != 0m || g.Costi != 0m || g.Atteso != 0m || g.Prove > 0)
            .OrderByDescending(g => g.Ricavi + g.Costi).ToList();
        var prove = listaGruppi.Sum(g => g.Prove);
        if (totVendite == 0m && d.RicaviVoci.Values.Any(v => v.Ricavo != 0m))
            avvisi.Add("Nessuna fattura di vendita delle voci di analisi nel periodo: le quote sono stimate.");

        return new RisultatoAnalisiInterneEsterne
        {
            Dal = d.Dal, Al = d.Al, Voci = voci, Gruppi = listaGruppi, CostiInterni = d.CostiInterni,
            PesoStimato = totVendite == 0m ? 0m : totStimato / totVendite,
            PesoDaNome = totVendite == 0m ? 0m : totNome / totVendite,
            QuotaProveSenzaCosto = prove == 0 ? 0m : (decimal)listaGruppi.Sum(g => g.ProveSenzaCosto) / prove,
            Avvisi = avvisi
        };
    }

    /// <summary>Nome di un laboratorio da cercare nelle descrizioni: nodo (laboratorio o fornitore) e parole significative.</summary>
    public sealed record CandidatoNome(string Nodo, List<string> Parole);

    /// <summary>Nomi dei laboratori ArcLab e dei fornitori degli abbinamenti attivi.</summary>
    private static List<CandidatoNome> Candidati(DatiAnalisiInterneEsterne d)
    {
        var l = new List<CandidatoNome>();
        foreach (var n in d.NomiLaboratori) l.Add(new CandidatoNome(Gruppi.Lab(n.Key), MotoreQuoteEsterne.ParoleInOrdine(n.Value)));
        foreach (var a in d.Abbinamenti)
        {
            l.Add(new CandidatoNome(Gruppi.Forn(a.Codice), MotoreQuoteEsterne.ParoleInOrdine(a.NomeFornitore)));
            if (a.IdLab is int id && !string.IsNullOrWhiteSpace(a.NomeLaboratorio))
                l.Add(new CandidatoNome(Gruppi.Lab(id), MotoreQuoteEsterne.ParoleInOrdine(a.NomeLaboratorio)));
        }
        return l.Where(c => c.Parole.Count > 0).ToList();
    }

    /// <summary>
    /// Laboratorio nominato nella descrizione di una riga di fattura: la prima parola significativa del suo nome (la più distintiva,
    /// es. «EPTA», «CSA» da «C.S.A.», «SICURAL») compare come parola intera. Se ne compaiono più, vince quello con più parole trovate.
    /// </summary>
    public static string? LaboratorioNellaDescrizione(string? descrizione, IReadOnlyList<CandidatoNome> candidati)
    {
        if (string.IsNullOrWhiteSpace(descrizione) || candidati.Count == 0) return null;
        var parole = MotoreQuoteEsterne.Parole(descrizione);
        return candidati.Where(c => parole.Contains(c.Parole[0]))
            .OrderByDescending(c => c.Parole.Count(parole.Contains)).ThenBy(c => c.Nodo, StringComparer.Ordinal)
            .Select(c => c.Nodo).FirstOrDefault();
    }

    /// <summary>Un fornitore per codice: «codice nome»; il nome dell'abbinamento prevale su quello delle fatture.</summary>
    private static void AggiungiFornitore(GruppoLaboratori g, string codice, string nome, bool preferito)
    {
        var testo = $"{codice.Trim()} {nome.Trim()}";
        var i = g.Fornitori.FindIndex(f => f.Split(' ')[0] == codice.Trim());
        if (i < 0) g.Fornitori.Add(testo);
        else if (preferito) g.Fornitori[i] = testo;
    }

    private static MeseLaboratorio Mese(GruppoLaboratori g, int anno, int mese)
    {
        var m = g.Mesi.FirstOrDefault(x => x.Anno == anno && x.Mese == mese);
        if (m is null) g.Mesi.Add(m = new MeseLaboratorio { Anno = anno, Mese = mese });
        return m;
    }

    /// <summary>Insiemi disgiunti (laboratori «L:id» e fornitori «F:codice»).</summary>
    private sealed class Gruppi
    {
        private readonly Dictionary<string, string> _padre = new(StringComparer.Ordinal);
        public static string Lab(int id) => "L:" + id;
        public static string Forn(string? codice) => "F:" + (codice ?? "").Trim().ToUpperInvariant();

        public string Trova(string x)
        {
            if (!_padre.TryGetValue(x, out var p)) { _padre[x] = x; return x; }
            if (p == x) return x;
            var r = Trova(p);
            _padre[x] = r;
            return r;
        }

        public void Unisci(string a, string b)
        {
            var ra = Trova(a); var rb = Trova(b);
            if (ra == rb) return;
            // Radice stabile: il nodo minore in ordine alfabetico.
            if (string.CompareOrdinal(ra, rb) < 0) _padre[rb] = ra; else _padre[ra] = rb;
        }

        public IEnumerable<string> Membri(string radice) => _padre.Keys.Where(k => Trova(k) == radice).ToList();
    }
}
