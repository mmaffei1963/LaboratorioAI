using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.ClientiPerServizio;

// 16/12/2026: proposta del macrosettore dei clienti (docs/definizioni/definizione-clienti-per-servizio.md §4).
// Prima le regole (gratis), poi l'AI a lotti per i clienti rimasti; sempre con la conferma di una persona.
// All'AI vanno solo dati aziendali: MAI contatti (nomi, telefoni, email) né importi.

public sealed record VoceMacrosettore(int IdMacrosettore, string Nome, string? Parole);
public sealed record VoceSettore(int IdSettore, int IdMacrosettore, string Nome, string? Parole, int? IdPacchetto);
public sealed record PropostaMacrosettore(int IdMacrosettore, int? IdSettore, string Motivazione);

/// <summary>Dati di un cliente da mandare all'AI: niente contatti, email o importi.</summary>
public sealed record ClientePerAi(int IdCliente, string RagioneSociale, IReadOnlyList<string> Sedi, IReadOnlyList<string> Servizi,
    IReadOnlyList<string> Incarichi, string? Pacchetto);

public sealed class RispostaMacrosettoreAi
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("macrosettore")] public string? Macrosettore { get; set; }
    [JsonPropertyName("settore")] public string? Settore { get; set; }
    [JsonPropertyName("sicurezza")] public string? Sicurezza { get; set; }
    [JsonPropertyName("motivazione")] public string? Motivazione { get; set; }
}

public static class ProposteMacrosettore
{
    public const int ClientiPerRichiesta = 20;
    public const int TokenMassimiRichiesta = 3000;

    /// <summary>
    /// Proposta con le regole: parole dei settori e dei macrosettori nella ragione sociale o nei nomi delle sedi (vince la
    /// parola più lunga; a parità il settore); se nessuna parola, il pacchetto dell'ultimo preventivo di consulenza.
    /// </summary>
    public static PropostaMacrosettore? DaRegole(string ragioneSociale, IEnumerable<string?> nomiSedi, int? idPacchettoUltimoPreventivo,
        IReadOnlyList<VoceMacrosettore> macrosettori, IReadOnlyList<VoceSettore> settori)
    {
        var testo = string.Join(" · ", new[] { ragioneSociale }.Concat(nomiSedi.Where(s => !string.IsNullOrWhiteSpace(s)))!);
        (int Lunghezza, bool Settore, PropostaMacrosettore P)? migliore = null;
        void Prova(string? parole, bool settore, Func<string, PropostaMacrosettore> crea)
        {
            foreach (var p in RegoleMacrocategoria.Parole(parole))
            {
                if (!Contiene(testo, p)) continue;
                var c = (p.Length, settore, crea(p));
                if (migliore is null || c.Length > migliore.Value.Lunghezza || (c.Length == migliore.Value.Lunghezza && settore && !migliore.Value.Settore))
                    migliore = c;
            }
        }
        foreach (var s in settori) Prova(s.Parole, true, p => new PropostaMacrosettore(s.IdMacrosettore, s.IdSettore, $"Parola «{p}» nel nome: settore {s.Nome}."));
        foreach (var m in macrosettori) Prova(m.Parole, false, p => new PropostaMacrosettore(m.IdMacrosettore, null, $"Parola «{p}» nel nome."));
        if (migliore is not null) return migliore.Value.P;
        if (idPacchettoUltimoPreventivo is int ip && settori.FirstOrDefault(s => s.IdPacchetto == ip) is { } sp)
            return new PropostaMacrosettore(sp.IdMacrosettore, sp.IdSettore, $"Pacchetto dell'ultimo preventivo di consulenza: {sp.Nome}.");
        return null;
    }

    /// <summary>La parola inizia una parola del testo; se è corta (fino a 3 caratteri, es. «bar», «asd») deve anche finirla.</summary>
    public static bool Contiene(string testo, string parola)
    {
        var p = parola.Trim();
        if (p.Length == 0) return false;
        var fine = p.Length <= 3 ? @"(?![\p{L}\p{N}])" : "";
        return Regex.IsMatch(testo, @"(?<![\p{L}\p{N}])" + Regex.Escape(p) + fine, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    // ── AI ──
    public static string Sistema(IReadOnlyList<VoceMacrosettore> macrosettori, IReadOnlyList<VoceSettore> settori)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""
            Lavori per MARE.A, laboratorio di analisi e società di consulenza (sicurezza sul lavoro, HACCP, Legionella, privacy,
            ambiente, formazione) in Emilia-Romagna e Marche. Per ogni CLIENTE scegli il macrosettore di attività, e se puoi il
            settore, SOLO dall'elenco qui sotto, usando ragione sociale, nomi e città delle sedi, servizi acquistati, incarichi e
            pacchetto del preventivo.

            Regole:
            - copia i nomi esattamente come nell'elenco; se nessun macrosettore va bene usa "Altro";
            - il settore è facoltativo: indicalo solo se è chiaro, e solo tra quelli del macrosettore scelto;
            - "sicurezza": "alta" se il nome dice chiaramente l'attività (es. "Hotel Mare", "Ristorante da Mario"), "media" se la
              deduci dai servizi o dagli incarichi, "bassa" se tiri a indovinare (es. solo un nome di persona o una sigla);
            - "motivazione": una riga, al massimo 120 caratteri, in italiano;
            - rispondi SOLO con un array JSON, un oggetto per cliente:
              [{"id": 123, "macrosettore": "…", "settore": "…" o null, "sicurezza": "alta|media|bassa", "motivazione": "…"}]

            Elenco (macrosettore: settori):
            """);
        foreach (var m in macrosettori)
        {
            var s = settori.Where(x => x.IdMacrosettore == m.IdMacrosettore).Select(x => x.Nome).ToList();
            sb.AppendLine($"- {m.Nome}{(s.Count > 0 ? ": " + string.Join("; ", s) : "")}");
        }
        return sb.ToString();
    }

    public static string Messaggio(IEnumerable<ClientePerAi> clienti) => JsonSerializer.Serialize(clienti.Select(c => new
    {
        id = c.IdCliente,
        ragioneSociale = c.RagioneSociale,
        sedi = c.Sedi,
        servizi = c.Servizi,
        incarichi = c.Incarichi.Count > 0 ? c.Incarichi : null,
        pacchetto = c.Pacchetto
    }), new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    public sealed record PropostaAiLetta(int IdCliente, int IdMacrosettore, int? IdSettore, string Sicurezza, string Motivazione);

    /// <summary>
    /// Controlla una risposta dell'AI contro l'elenco chiuso: macrosettore esistente (per nome, senza badare a maiuscole),
    /// settore solo se appartiene al macrosettore; sicurezza alta/media/bassa. Null se la risposta non è valida.
    /// </summary>
    public static PropostaAiLetta? Valida(RispostaMacrosettoreAi r, IReadOnlyList<VoceMacrosettore> macrosettori, IReadOnlyList<VoceSettore> settori,
        IReadOnlySet<int> clientiInviati)
    {
        if (!clientiInviati.Contains(r.Id)) return null;
        var m = macrosettori.FirstOrDefault(x => string.Equals(x.Nome.Trim(), r.Macrosettore?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (m is null) return null;
        var s = string.IsNullOrWhiteSpace(r.Settore) ? null
            : settori.FirstOrDefault(x => x.IdMacrosettore == m.IdMacrosettore && string.Equals(x.Nome.Trim(), r.Settore.Trim(), StringComparison.OrdinalIgnoreCase));
        var sic = (r.Sicurezza ?? "").Trim().ToLowerInvariant();
        if (sic is not ("alta" or "media" or "bassa")) sic = "bassa";
        var mot = string.Join(' ', (r.Motivazione ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return new PropostaAiLetta(r.Id, m.IdMacrosettore, s?.IdSettore, sic, mot.Length > 500 ? mot[..500] : mot);
    }
}
