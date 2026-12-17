using LaboratorioAI.Core.ClientiPortale;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>
/// 16/12/2026: filtro «Cliente» di Clienti per servizio con lo stesso motore di «Codice cliente portale» (RicercaClientiPortale):
/// ragione sociale, codice cliente, P.IVA, codice fiscale (17/12/2026), nomi e indirizzi delle sedi, comune, provincia, CAP; parole parziali in qualunque ordine.
/// </summary>
public static class RicercaClientiServizio
{
    /// <summary>Testo in cui si cerca per un cliente (sedi attive).</summary>
    public static string Testo(ClienteServizi c) =>
        RicercaClientiPortale.TestoDa(new[] { c.RagioneSociale, c.CodiceCliente, c.PartitaIva, c.CodiceFiscale }
            .Concat(c.Sedi.SelectMany(s => new[] { s.Nome, s.Indirizzo, s.Citta, s.Provincia, s.Cap })));

    /// <summary>Suggerimenti mentre si scrive: dopo 3 caratteri, massimo 20, con lo stesso ordine della pagina del codice.</summary>
    public static IReadOnlyList<ClienteServizi> Suggerimenti(IEnumerable<ClienteServizi> clienti, string? testo, int massimo = RicercaClientiPortale.RisultatiMassimi)
    {
        var lista = clienti.ToList();
        var perId = lista.ToDictionary(c => c.IdClienteArcLab);
        var indice = lista.Select(c => new RicercaClientiPortale.Voce(
                new ClientePortaleArcLab(c.IdClienteArcLab, c.CodiceCliente, c.RagioneSociale, c.PartitaIva, c.CodiceFiscale, true, null, Array.Empty<SedePortale>()),
                Testo(c), RicercaClientiPortale.TestoDa(new[] { c.RagioneSociale })))
            .ToList();
        return RicercaClientiPortale.Cerca(indice, testo, massimo).Select(x => perId[x.IdCliente]).ToList();
    }

    /// <summary>Filtro come testo (premendo «Cerca» senza scegliere un suggerimento): null = nessun filtro.</summary>
    public static Func<ClienteServizi, bool>? Filtro(string? testo)
    {
        var parole = RicercaClientiPortale.Parole(testo);
        if (parole.Count == 0) return null;
        return c => RicercaClientiPortale.Corrisponde(Testo(c), parole);
    }
}
