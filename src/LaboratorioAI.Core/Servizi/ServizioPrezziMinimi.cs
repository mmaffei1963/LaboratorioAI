using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using LaboratorioAI.Core.Repository;

namespace LaboratorioAI.Core.Servizi;

/// <summary>Esito del controllo del prezzo di una riga (02/12/2026).</summary>
public record VerificaPrezzoMinimo(decimal? Minimo, bool SottoMinimo, string? Riferimento);

/// <summary>
/// Prezzi minimi dei preventivi (decisione di Mirko del 02/12/2026). Per un controllo ArcLab il minimo è il prezzo più
/// basso nelle commesse di laboratorio attive di tutti i clienti; se il controllo non è in nessuna commessa attiva, il
/// prezzo di listino del controllo (somma dei costi dei metodi). Per una riga che raggruppa più controlli, la somma dei
/// minimi; per un controllo libero composto con i metodi del catalogo, la somma dei costi dei metodi. Se il prezzo
/// unitario finale è sotto il minimo serve l'approvazione (Mirko o Bertozzi). Le voci accessorie sono libere.
/// </summary>
public class ServizioPrezziMinimi
{
    /// <summary>Scarto sotto cui la differenza non conta (arrotondamenti al centesimo).</summary>
    public const decimal Tolleranza = 0.005m;

    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");
    private readonly IRepositoryCommesse _commesse;
    private readonly IRepositoryControlli _controlli;

    public ServizioPrezziMinimi(IRepositoryCommesse commesse, IRepositoryControlli controlli)
    {
        _commesse = commesse;
        _controlli = controlli;
    }

    /// <summary>Minimo per controllo: (prezzo, riferimento leggibile).</summary>
    public async Task<IReadOnlyDictionary<int, (decimal Prezzo, string Riferimento)>> MinimiAsync(IEnumerable<int> idControlli, CancellationToken ct)
    {
        var ids = idControlli.Where(i => i > 0).Distinct().ToList();
        var esito = new Dictionary<int, (decimal, string)>();
        if (ids.Count == 0) return esito;
        foreach (var m in await _commesse.MinimiControlliCommesseAttiveAsync(ids, ct))
            esito[m.IdControllo] = (m.Prezzo, $"commessa {m.CodCommessa ?? m.IdCommessa.ToString(It)} – {m.RagioneSociale?.Trim()}");
        foreach (var id in ids.Where(i => !esito.ContainsKey(i)))
        {
            var listino = (await _controlli.RigheDiControlloAsync(id, ct)).Sum(r => r.Costo ?? 0m);
            if (listino > 0) esito[id] = (listino, "listino del controllo (nessuna commessa attiva)");
        }
        return esito;
    }

    /// <summary>
    /// Verifica una riga. <paramref name="idControlli"/>: il controllo o i controlli d'origine del gruppo; se vuoto si usa
    /// la somma di <paramref name="costiMetodi"/> (controllo libero dal catalogo). Nessun minimo = nessun controllo.
    /// </summary>
    public static VerificaPrezzoMinimo Verifica(IReadOnlyList<int> idControlli, IEnumerable<decimal?> costiMetodi, decimal prezzoUnitario,
        IReadOnlyDictionary<int, (decimal Prezzo, string Riferimento)> minimi)
    {
        decimal? minimo;
        string? riferimento;
        if (idControlli.Count > 0)
        {
            if (!idControlli.All(minimi.ContainsKey)) return new VerificaPrezzoMinimo(null, false, null);
            minimo = idControlli.Sum(i => minimi[i].Prezzo);
            riferimento = idControlli.Count == 1
                ? minimi[idControlli[0]].Riferimento
                : string.Join("; ", idControlli.Select(i => $"ID {i}: {minimi[i].Prezzo.ToString("N2", It)} € ({minimi[i].Riferimento})"));
        }
        else
        {
            var somma = costiMetodi.Sum(c => c ?? 0m);
            if (somma <= 0) return new VerificaPrezzoMinimo(null, false, null);
            minimo = somma;
            riferimento = "somma dei costi dei metodi";
        }
        minimo = Math.Round(minimo.Value, 2, MidpointRounding.AwayFromZero);
        return new VerificaPrezzoMinimo(minimo, prezzoUnitario < minimo.Value - Tolleranza, riferimento);
    }

    /// <summary>Impronta delle righe sotto il minimo (chiave e prezzo): cambia se cambia qualcosa che va approvato.</summary>
    public static string Impronta(IEnumerable<(string Chiave, decimal Prezzo)> righeSottoMinimo)
    {
        var testo = string.Join("|", righeSottoMinimo.OrderBy(r => r.Chiave, StringComparer.Ordinal)
            .Select(r => r.Chiave + "=" + r.Prezzo.ToString("0.00", CultureInfo.InvariantCulture)));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(testo)));
    }
}
