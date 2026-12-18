using LaboratorioAI.Core.ClientiPortale;

namespace LaboratorioAI.Core.Tarature;

/// <summary>
/// 18/12/2026: cliente (committente) dei moduli di taratura (termometri, incubatori, mappatura, bilance).
/// - Ricerca con lo stesso motore di «Codice cliente portale» (RicercaClientiPortale) e, per ogni cliente trovato, le sedi
///   che la ricerca ha trovato (es. «pioppa» → «HOTEL LA PIOPPA»), da scegliere insieme al cliente.
/// - Collegamento una tantum delle tarature salvate solo col nome: in ArcLab 2.597 ragioni sociali finiscono con spazi e la
///   vecchia casella perdeva il cliente. Si collega solo se il nome senza spazi corrisponde a un solo cliente ArcLab.
/// Motore puro, senza accesso ai dati.
/// </summary>
public static class ClientiTarature
{
    /// <summary>Nome della sede come nell'elenco «Insediamento» dei moduli: «Nome - Città».</summary>
    public static string NomeSede(SedePortale s)
    {
        var nome = (s.Nome ?? "").Trim();
        var citta = (s.Comune ?? "").Trim();
        if (nome.Length == 0) nome = (s.Indirizzo ?? "").Trim();
        return citta.Length > 0 ? $"{nome} - {citta}" : nome;
    }

    /// <summary>
    /// Sedi del cliente trovate dalla ricerca: almeno una parola cercata sta nella sede e non nei dati del cliente, e tutte le
    /// parole stanno nella sede o nel cliente. Prima le sedi in uso. Nessuna sede se la ricerca ha trovato il cliente per nome.
    /// </summary>
    public static IReadOnlyList<SedePortale> SediTrovate(ClientePortaleArcLab c, string? testo, int massimo = 3)
    {
        var parole = RicercaClientiPortale.Parole(testo);
        if (parole.Count == 0) return Array.Empty<SedePortale>();
        var delCliente = RicercaClientiPortale.TestoDa(new[] { c.RagioneSociale, c.CodiceCliente, c.PartitaIva, c.CodiceFiscale });
        return c.Sedi
            .Select(s => (Sede: s, Testo: RicercaClientiPortale.TestoDa(new[] { s.Nome, s.Indirizzo, s.Comune, s.Provincia, s.Cap })))
            .Where(x => parole.Any(p => x.Testo.Contains(p, StringComparison.Ordinal) && !delCliente.Contains(p, StringComparison.Ordinal))
                        && parole.All(p => x.Testo.Contains(p, StringComparison.Ordinal) || delCliente.Contains(p, StringComparison.Ordinal)))
            .OrderByDescending(x => x.Sede.Attiva)
            .Take(massimo)
            .Select(x => x.Sede)
            .ToList();
    }

    public enum EsitoCollegamento { Collegato, NessunCliente, PiuClienti }

    /// <summary>Esito del collegamento di una taratura salvata solo col nome del cliente.</summary>
    public sealed record Collegamento(EsitoCollegamento Esito, int? IdCliente, string? RagioneSociale, int? IdInsediamento, int Candidati)
    {
        public string Motivo => Esito switch
        {
            EsitoCollegamento.Collegato => "collegata",
            EsitoCollegamento.NessunCliente => "nessun cliente ArcLab con questo nome",
            _ => $"{Candidati} clienti ArcLab con questo nome"
        };
    }

    /// <summary>
    /// Cerca il cliente ArcLab con la stessa ragione sociale (spazi ai lati tolti, maiuscole indifferenti). Collega solo se è
    /// uno solo. La sede si aggiunge solo se è univoca: una sola sede in uso o, se nessuna è in uso, una sola sede in tutto.
    /// </summary>
    public static Collegamento Collega(string? committente, IEnumerable<ClientePortaleArcLab> clienti)
    {
        var nome = committente?.Trim();
        if (string.IsNullOrEmpty(nome)) return new(EsitoCollegamento.NessunCliente, null, null, null, 0);
        var trovati = clienti.Where(c => string.Equals(c.RagioneSociale.Trim(), nome, StringComparison.OrdinalIgnoreCase)).ToList();
        if (trovati.Count == 0) return new(EsitoCollegamento.NessunCliente, null, null, null, 0);
        if (trovati.Count > 1) return new(EsitoCollegamento.PiuClienti, null, null, null, trovati.Count);
        var c = trovati[0];
        var inUso = c.Sedi.Where(s => s.Attiva).ToList();
        int? sede = inUso.Count == 1 ? inUso[0].IdInsediamento
            : inUso.Count == 0 && c.Sedi.Count == 1 ? c.Sedi[0].IdInsediamento
            : null;
        return new(EsitoCollegamento.Collegato, c.IdCliente, c.RagioneSociale.Trim(), sede, 1);
    }
}
