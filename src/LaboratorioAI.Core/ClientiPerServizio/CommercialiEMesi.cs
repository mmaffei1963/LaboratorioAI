using System.Globalization;
using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>Commerciale del cliente, già risolto per la pagina.</summary>
/// <param name="Codice">Codice venditore che vale (AZW oppure «lo seguo io»); null = nessun commerciale.</param>
/// <param name="Nome">Nome da mostrare (o il codice, se il nome non c'è); «nessun commerciale» se manca.</param>
/// <param name="DaAzw">Il codice viene da AZW (ANACF.CODVET).</param>
/// <param name="Assegnato">Codice scelto in LaboratorioAI con «lo seguo io» (anche se non vale perché AZW ne ha un altro).</param>
/// <param name="Avviso">AZW ha un codice diverso dall'assegnazione: vale AZW, l'assegnazione va tolta.</param>
public sealed record CommercialeCliente(string? Codice, string Nome, bool DaAzw, string? Assegnato, string? Avviso);

/// <summary>
/// Commerciale del cliente in «Clienti per servizio» (21/12/2026, richiesta di Laura e Selene, approvata da Mirko, opzione b).
/// Motore puro.
/// <list type="bullet">
/// <item>Vale il codice venditore di AZW (ANACF.CODVET).</item>
/// <item>Se AZW non ce l'ha, vale l'assegnazione fatta in LaboratorioAI («lo seguo io»).</item>
/// <item>Se AZW ha un codice diverso dall'assegnazione, vale AZW e si segnala.</item>
/// <item>Il nome viene dalla tabella dei nomi (scheda «Commerciali»); se manca, si mostra il codice.</item>
/// </list>
/// </summary>
public static class Commerciali
{
    public const string Nessuno = "nessun commerciale";
    /// <summary>Valore del filtro per «nessun commerciale».</summary>
    public const string FiltroNessuno = "-";

    public static string? Pulito(string? codice) => string.IsNullOrWhiteSpace(codice) ? null : codice.Trim().ToUpperInvariant();

    public static string Nome(string? codice, IReadOnlyDictionary<string, string?> nomi)
    {
        var c = Pulito(codice);
        if (c is null) return Nessuno;
        return nomi.TryGetValue(c, out var n) && !string.IsNullOrWhiteSpace(n) ? n.Trim() : c;
    }

    public static CommercialeCliente Risolvi(string? codiceAzw, string? assegnato, IReadOnlyDictionary<string, string?> nomi)
    {
        var azw = Pulito(codiceAzw);
        var ass = Pulito(assegnato);
        if (azw is not null)
            return new CommercialeCliente(azw, Nome(azw, nomi), true, ass,
                ass is not null && ass != azw
                    ? $"In AZW il commerciale è {Nome(azw, nomi)}: vale AZW. L'assegnazione «lo seguo io» a {Nome(ass, nomi)} non conta, toglila."
                    : null);
        return ass is not null
            ? new CommercialeCliente(ass, Nome(ass, nomi), false, ass, null)
            : new CommercialeCliente(null, Nessuno, false, null, null);
    }

    /// <summary>Il cliente passa il filtro: codice uguale, oppure «-» = nessun commerciale; vuoto = tutti.</summary>
    public static bool Passa(CommercialeCliente c, string? filtro) =>
        string.IsNullOrWhiteSpace(filtro) || (filtro == FiltroNessuno ? c.Codice is null : string.Equals(c.Codice, filtro.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Nomi iniziali (21/12/2026): CAR, ZAT e HSE dati da Mirko, gli altri dalla tabella CODVET di AZW.
    /// TPA, GIU, FAG, MIC, VACSER, MAFSCA, MICSER li scrive Mirko dalla scheda «Commerciali».</summary>
    public static readonly IReadOnlyList<(string Codice, string Nome)> Iniziali = new[]
    {
        ("CAR", "Carloni Andrea"), ("ZAT", "Zatterin Ludovico"), ("HSE", "HSE (partner)"),
        ("GIUSCA", "Giulini-Scaramucci"), ("GIUSER", "Giulini-Sertori"), ("MAF", "Maffei"), ("MAFSER", "Maffei-Sertori"),
        ("MAS", "Massi"), ("MASER", "Massi-Sertori"), ("MICCI", "Micci"), ("PAS", "Pasini"), ("PASSER", "Pasini-Sertori"),
        ("SCA", "Scaramucci"), ("SER", "Sertori"), ("VAC", "Vaccarini"),
    };

    /// <summary>Nomi iniziali che non hanno ancora una riga nella tabella.</summary>
    public static List<(string Codice, string Nome)> DaInserire(IEnumerable<string> presenti)
    {
        var p = presenti.Select(x => x.Trim().ToUpperInvariant()).ToHashSet();
        return Iniziali.Where(i => !p.Contains(i.Codice)).ToList();
    }
}

/// <summary>
/// Mese di lavorazione per cliente × servizio, legato all'anno (21/12/2026, richiesta di Laura e Selene, approvata da Mirko).
/// Motore puro.
/// </summary>
public static class MesiLavorazione
{
    /// <summary>Valore del filtro per «nessun mese».</summary>
    public const int FiltroNessuno = 0;

    public static bool Valido(int? mese) => mese is null || mese is >= 1 and <= 12;

    /// <summary>Anni proposti nella pagina: l'anno prima, quello in corso e il successivo.</summary>
    public static int[] Anni(DateTime oggi) => new[] { oggi.Year - 1, oggi.Year, oggi.Year + 1 };

    public static bool AnnoValido(int anno, DateTime oggi) => anno >= 2020 && anno <= oggi.Year + 2;

    public static string Nome(int? mese) =>
        mese is >= 1 and <= 12 ? CultureInfo.GetCultureInfo("it-IT").DateTimeFormat.GetMonthName(mese.Value) : "";

    /// <summary>Filtro: null = tutti; 0 = nessun mese; 1–12 = quel mese.</summary>
    public static bool Passa(int? mese, int? filtro) =>
        filtro is null || (filtro == FiltroNessuno ? mese is null : mese == filtro);

    /// <summary>Ordine per mese: prima i mesi (gennaio → dicembre), poi chi non ha il mese.</summary>
    public static int Ordine(int? mese) => mese ?? 13;

    public sealed record Riga(int IdClienteArcLab, string Macrocategoria, int? Mese);

    /// <summary>
    /// «Copia il programma dell'anno precedente»: righe dell'anno prima con un mese, che nell'anno scelto non hanno ancora
    /// una riga (né con un mese né svuotata). Quello che c'è già non si tocca.
    /// </summary>
    public static List<Riga> DaCopiare(IEnumerable<Riga> annoPrima, IEnumerable<Riga> annoScelto)
    {
        var presenti = annoScelto.Select(r => (r.IdClienteArcLab, r.Macrocategoria.ToUpperInvariant())).ToHashSet();
        return annoPrima.Where(r => r.Mese is not null && !presenti.Contains((r.IdClienteArcLab, r.Macrocategoria.ToUpperInvariant())))
            .GroupBy(r => (r.IdClienteArcLab, r.Macrocategoria.ToUpperInvariant())).Select(g => g.First()).ToList();
    }
}
