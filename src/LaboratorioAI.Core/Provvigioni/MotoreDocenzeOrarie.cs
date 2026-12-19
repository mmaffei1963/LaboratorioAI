using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.Provvigioni;

/// <summary>Riga di fattura di formazione con la commessa del consulente (voce f), per l'avviso «rischio doppio conteggio».</summary>
public sealed record RigaDocenzaFatturata(DateTime DataFattura, string Documento, string Cliente, string Voce);

/// <summary>Possibile doppio conteggio di una docenza a ore.</summary>
public sealed record AvvisoDocenza(int IdDocenzaOraria, string Testo);

/// <summary>
/// 19/12/2026 (Mirko): docenze a ore dei corsi pubblici, registrate a mano nella pagina «Docenze a ore».
/// - Le ore si registrano solo per i corsi senza commessa (corsi pubblici): i corsi aziendali con la commessa del
///   consulente restano nella voce f) al 50% del fatturato.
/// - Tariffa dal contratto valido alla data (sicurezza / altro); diversa solo con nota obbligatoria.
/// - Dovuto = ore × tariffa delle docenze non annullate dell'anno; già fatturato = sue fatture sui centri «docenze a ore»
///   (es. FOR); da fatturare = dovuto − già fatturato.
/// Motore puro.
/// </summary>
public static class MotoreDocenzeOrarie
{
    public const string Sicurezza = "Sicurezza";
    public const string Altro = "Altro";
    public static readonly IReadOnlyList<string> Tipi = [Sicurezza, Altro];

    /// <summary>Giorni attorno alla data della docenza in cui una fattura aziendale con la sua commessa fa scattare l'avviso.</summary>
    public const int GiorniPrima = 7, GiorniDopo = 60;   // il corso aziendale si fattura di solito dopo la docenza

    public const decimal OreMassime = 24m, TariffaMassima = 1000m;

    /// <summary>Tariffa del contratto valido alla data per il tipo di docenza (null se il contratto non c'è o non la indica).</summary>
    public static decimal? TariffaContratto(IEnumerable<ContrattoConsulente> contratti, DateTime data, string tipo)
    {
        var k = MotoreSpettanzeConsulenti.ContrattoAlla(contratti, data);
        return k is null ? null : tipo == Sicurezza ? k.TariffaDocenzaSicurezza : tipo == Altro ? k.TariffaDocenzaAltro : null;
    }

    public static decimal Importo(decimal ore, decimal tariffa) => Math.Round(ore * tariffa, 2, MidpointRounding.ToEven);

    /// <summary>Controlli prima di salvare. Restituisce l'errore, o null se va bene.</summary>
    public static string? Valida(DateTime data, string? corso, string? tipo, decimal ore, decimal tariffa, decimal? tariffaContratto,
        string? note, bool annoChiuso, DateTime oggi)
    {
        if (annoChiuso) return $"L'anno {data.Year} è chiuso: le docenze non si cambiano più.";
        if (data.Year < 2000 || data.Date > oggi.Date.AddDays(366)) return "Data non valida.";
        if (string.IsNullOrWhiteSpace(corso)) return "Scrivi il corso.";
        if (corso.Trim().Length > 200) return "Corso: al massimo 200 caratteri.";
        if (tipo is not (Sicurezza or Altro)) return "Scegli il tipo: Sicurezza o Altro.";
        if (ore <= 0m || ore > OreMassime) return $"Ore: più di 0 e al massimo {OreMassime:0} per riga (una riga per giorno di docenza).";
        if (tariffa <= 0m || tariffa > TariffaMassima) return "Tariffa oraria non valida.";
        if (TariffaDiversa(tariffa, tariffaContratto) && string.IsNullOrWhiteSpace(note))
            return tariffaContratto is null
                ? "Il contratto valido a quella data non indica la tariffa: scrivi nelle note perché usi questa tariffa (o inseriscila nel contratto)."
                : $"La tariffa è diversa da quella del contratto ({tariffaContratto:0.00} €/h): scrivi il motivo nelle note.";
        if ((note ?? "").Trim().Length > 500) return "Note: al massimo 500 caratteri.";
        return null;
    }

    public static bool TariffaDiversa(decimal tariffa, decimal? tariffaContratto) => tariffaContratto is not decimal t || t != tariffa;

    public static string? MotivoAnnullamentoNonValido(string? motivo) =>
        string.IsNullOrWhiteSpace(motivo) ? "Scrivi il motivo dell'annullamento."
        : motivo.Trim().Length > 500 ? "Motivo: al massimo 500 caratteri." : null;

    /// <summary>Dovuto delle docenze non annullate dell'anno.</summary>
    public static decimal Dovuto(IEnumerable<DocenzaOrariaConsulente> docenze, int anno) =>
        docenze.Where(d => !d.Annullata && d.Data.Year == anno).Sum(d => Importo(d.Ore, d.Tariffa));

    /// <summary>
    /// Avvisi di possibile doppio conteggio (Mirko: «avvisa se una stessa docenza rischia di contare due volte»):
    /// <list type="bullet">
    /// <item>la stessa docenza inserita due volte (stessa data e stesso corso);</item>
    /// <item>una fattura di formazione con la sua commessa (voce f, corso aziendale) vicina alla data della docenza:
    /// se è lo stesso corso, le ore vanno annullate perché il corso conta già nella f).</item>
    /// </list>
    /// </summary>
    public static List<AvvisoDocenza> PossibiliDoppi(IEnumerable<DocenzaOrariaConsulente> docenze, IEnumerable<RigaDocenzaFatturata> fattureConCommessa)
    {
        var attive = docenze.Where(d => !d.Annullata).OrderBy(d => d.Data).ThenBy(d => d.IdDocenzaOraria).ToList();
        var fatt = fattureConCommessa.ToList();
        var r = new List<AvvisoDocenza>();
        foreach (var g in attive.GroupBy(d => (d.Data.Date, Corso: Normalizza(d.Corso))).Where(g => g.Count() > 1))
            foreach (var d in g.Skip(1))
                r.Add(new AvvisoDocenza(d.IdDocenzaOraria, $"«{d.Corso}» del {d.Data:dd/MM/yyyy} è inserita più di una volta."));
        foreach (var d in attive)
        {
            var vicine = fatt.Where(f => f.DataFattura.Date >= d.Data.Date.AddDays(-GiorniPrima) && f.DataFattura.Date <= d.Data.Date.AddDays(GiorniDopo))
                .OrderBy(f => f.DataFattura).ToList();
            if (vicine.Count == 0) continue;
            var elenco = string.Join(", ", vicine.Take(3).Select(f => $"{f.Documento} del {f.DataFattura:dd/MM/yyyy} ({f.Voce})"));
            r.Add(new AvvisoDocenza(d.IdDocenzaOraria,
                $"«{d.Corso}» del {d.Data:dd/MM/yyyy}: ci sono fatture di formazione con la sua commessa (voce f) vicine a questa data: {elenco}"
                + (vicine.Count > 3 ? $" e altre {vicine.Count - 3}" : "") + ". Se è lo stesso corso conta già nella f): annulla le ore."));
        }
        return r;
    }

    private static string Normalizza(string s) => string.Join(' ', (s ?? "").Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
