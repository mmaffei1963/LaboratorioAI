using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace LaboratorioAI.IA;

/// <summary>Una richiesta di un invio a lotti: identificativo (lettere, numeri, «-», «_»), istruzioni di sistema e messaggio.</summary>
public sealed record RichiestaLotto(string Id, string Sistema, string Messaggio, int TokenMassimi);

/// <summary>Stato di un invio a lotti.</summary>
public sealed record StatoLotto(string Id, bool Terminato, int InCorso, int Riusciti, int Errori, int Annullati, int Scaduti);

/// <summary>
/// Risultato di una richiesta: testo (se riuscita) o motivo dell'errore, e token usati. Troncato = la risposta si è fermata
/// al limite di token (stop_reason «max_tokens», 14/12/2026): il testo è incompleto.
/// </summary>
public sealed record RisultatoLotto(string Id, bool Riuscito, string Testo, string? Errore, int TokenIngresso, int TokenUscita, bool Troncato = false);

/// <summary>
/// Invio «a lotti» (Message Batches API) di Anthropic, 10/12/2026: costa la metà e risponde entro 24 ore. Usato per i titoli
/// dei controlli per il cliente e il loro glossario (docs/definizioni/analisi-titoli-cliente-controlli.md §4.5).
/// Le istruzioni di sistema sono marcate per la cache: tra richieste uguali la parte ripetuta costa meno.
/// </summary>
public interface IClientLottiAnthropic
{
    bool Configurato { get; }
    Task<string> CreaAsync(string modello, IReadOnlyList<RichiestaLotto> richieste, CancellationToken ct = default);
    Task<StatoLotto> StatoAsync(string idLotto, CancellationToken ct = default);
    Task<IReadOnlyList<RisultatoLotto>> RisultatiAsync(string idLotto, CancellationToken ct = default);
}

public class ClientLottiAnthropic : IClientLottiAnthropic
{
    private readonly HttpClient _http;
    private readonly OpzioniAnthropic _opzioni;

    public ClientLottiAnthropic(HttpClient http, IOptions<OpzioniAnthropic> opzioni)
    {
        _http = http;
        _opzioni = opzioni.Value;
    }

    public bool Configurato => _opzioni.Configurato;

    // https://api.anthropic.com/v1/messages → https://api.anthropic.com/v1/messages/batches
    private string Base => _opzioni.Endpoint.TrimEnd('/') + "/batches";

    public async Task<string> CreaAsync(string modello, IReadOnlyList<RichiestaLotto> richieste, CancellationToken ct = default)
    {
        var corpo = new
        {
            requests = richieste.Select(r => new
            {
                custom_id = r.Id,
                @params = new
                {
                    model = modello,
                    max_tokens = r.TokenMassimi,
                    system = new object[] { new { type = "text", text = r.Sistema, cache_control = new { type = "ephemeral" } } },
                    messages = new object[] { new { role = "user", content = r.Messaggio } }
                }
            }).ToList()
        };
        using var msg = Richiesta(HttpMethod.Post, Base);
        msg.Content = JsonContent.Create(corpo);
        using var risposta = await _http.SendAsync(msg, ct);
        var testo = await Leggi(risposta, ct);
        using var doc = JsonDocument.Parse(testo);
        return doc.RootElement.GetProperty("id").GetString() ?? throw new InvalidOperationException("Anthropic non ha restituito l'identificativo del lotto.");
    }

    public async Task<StatoLotto> StatoAsync(string idLotto, CancellationToken ct = default)
    {
        using var msg = Richiesta(HttpMethod.Get, $"{Base}/{Uri.EscapeDataString(idLotto)}");
        using var risposta = await _http.SendAsync(msg, ct);
        var s = JsonSerializer.Deserialize<LottoApi>(await Leggi(risposta, ct)) ?? throw new InvalidOperationException("Stato del lotto non leggibile.");
        var c = s.Conteggi ?? new ConteggiApi();
        return new StatoLotto(idLotto, s.Stato == "ended", c.InCorso, c.Riusciti, c.Errori, c.Annullati, c.Scaduti);
    }

    public async Task<IReadOnlyList<RisultatoLotto>> RisultatiAsync(string idLotto, CancellationToken ct = default)
    {
        using var msg = Richiesta(HttpMethod.Get, $"{Base}/{Uri.EscapeDataString(idLotto)}/results");
        using var risposta = await _http.SendAsync(msg, ct);
        var testo = await Leggi(risposta, ct);
        var esiti = new List<RisultatoLotto>();
        foreach (var riga in testo.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var r = JsonSerializer.Deserialize<RigaRisultatoApi>(riga);
            if (r?.Id is null) continue;
            if (r.Risultato?.Tipo == "succeeded" && r.Risultato.Messaggio is { } m)
            {
                var u = m.Usage;
                var ingresso = (u?.InputTokens ?? 0) + (u?.CacheCreationInputTokens ?? 0) + (u?.CacheReadInputTokens ?? 0);
                esiti.Add(new RisultatoLotto(r.Id, true, string.Concat(m.Content.Where(b => b.Type == "text").Select(b => b.Text)), null,
                    ingresso, u?.OutputTokens ?? 0, m.StopReason == "max_tokens"));
            }
            else
            {
                var errore = r.Risultato?.Tipo ?? "sconosciuto";
                if (r.Risultato?.Errore.ValueKind == JsonValueKind.Object) errore += ": " + r.Risultato.Errore.GetRawText();
                esiti.Add(new RisultatoLotto(r.Id, false, "", errore.Length > 500 ? errore[..500] : errore, 0, 0));
            }
        }
        return esiti;
    }

    private HttpRequestMessage Richiesta(HttpMethod metodo, string url)
    {
        if (!_opzioni.Configurato)
            throw new InvalidOperationException("Chiave API Anthropic non configurata. Impostare Anthropic:ChiaveApi.");
        var m = new HttpRequestMessage(metodo, url);
        m.Headers.Add("x-api-key", _opzioni.ChiaveApi);
        m.Headers.Add("anthropic-version", _opzioni.VersioneApi);
        return m;
    }

    private static async Task<string> Leggi(HttpResponseMessage r, CancellationToken ct)
    {
        var testo = await r.Content.ReadAsStringAsync(ct);
        if (!r.IsSuccessStatusCode)
            throw new HttpRequestException($"Invio a lotti non riuscito ({(int)r.StatusCode}): {(testo.Length > 1000 ? testo[..1000] : testo)}");
        return testo;
    }

    // ── Contratti dell'API ─────────────────────────────────────────
    private sealed class LottoApi
    {
        [JsonPropertyName("processing_status")] public string? Stato { get; set; }
        [JsonPropertyName("request_counts")] public ConteggiApi? Conteggi { get; set; }
    }

    private sealed class ConteggiApi
    {
        [JsonPropertyName("processing")] public int InCorso { get; set; }
        [JsonPropertyName("succeeded")] public int Riusciti { get; set; }
        [JsonPropertyName("errored")] public int Errori { get; set; }
        [JsonPropertyName("canceled")] public int Annullati { get; set; }
        [JsonPropertyName("expired")] public int Scaduti { get; set; }
    }

    private sealed class RigaRisultatoApi
    {
        [JsonPropertyName("custom_id")] public string? Id { get; set; }
        [JsonPropertyName("result")] public RisultatoApi? Risultato { get; set; }
    }

    private sealed class RisultatoApi
    {
        [JsonPropertyName("type")] public string? Tipo { get; set; }
        [JsonPropertyName("message")] public MessaggioApi? Messaggio { get; set; }
        [JsonPropertyName("error")] public JsonElement Errore { get; set; }
    }

    private sealed class MessaggioApi
    {
        [JsonPropertyName("content")] public List<BloccoApi> Content { get; set; } = [];
        [JsonPropertyName("stop_reason")] public string? StopReason { get; set; }
        [JsonPropertyName("usage")] public ConsumoApi? Usage { get; set; }
    }

    private sealed class BloccoApi
    {
        [JsonPropertyName("type")] public string Type { get; set; } = "";
        [JsonPropertyName("text")] public string Text { get; set; } = "";
    }

    private sealed class ConsumoApi
    {
        [JsonPropertyName("input_tokens")] public int InputTokens { get; set; }
        [JsonPropertyName("output_tokens")] public int OutputTokens { get; set; }
        [JsonPropertyName("cache_creation_input_tokens")] public int? CacheCreationInputTokens { get; set; }
        [JsonPropertyName("cache_read_input_tokens")] public int? CacheReadInputTokens { get; set; }
    }
}
