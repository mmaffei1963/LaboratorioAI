using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Modelli;

namespace LaboratorioAI.Core.PubblicazionePortale;

/// <summary>Codici fissi delle sezioni del portale clienti (20/12/2026).</summary>
public static class SezioniPortale
{
    public const string Campioni = "campioni";
    public const string Offerte = "offerte";
    public const string Ordini = "ordini";
    public const string Documenti = "documenti";
    public const string Condizioni = "condizioni";

    /// <summary>Nell'ordine della pagina e del menu del portale.</summary>
    public static readonly IReadOnlyList<string> Tutte = new[] { Campioni, Offerte, Ordini, Documenti, Condizioni };

    public static string Nome(string codice) => codice switch
    {
        Campioni => "Campioni",
        Offerte => "Offerte",
        Ordini => "Ordini di accettazione",
        Documenti => "Documenti",
        Condizioni => "Condizioni e firme",
        _ => codice
    };

    public static bool Esiste(string? codice) => codice is not null && Tutte.Contains(codice);
}

/// <summary>Stato letto di una sezione, con l'elenco dei clienti di prova attivi.</summary>
public sealed record StatoSezioneLetto(string Codice, StatoSezionePortale Stato, bool OrdiniManuali, IReadOnlySet<int> ClientiProva);

/// <summary>Stato del lotto nel portale (modo manuale), calcolato dalle sue versioni pubblicate.</summary>
public sealed record StatoPubblicazioneLotto(PubblicazioneOrdinePortale? Corrente, int Versioni)
{
    /// <summary>Il cliente vede l'Ordine: c'è una versione e l'ultima non è ritirata.</summary>
    public bool Visibile => Corrente is { Ritirato: false };
}

/// <summary>
/// Regole pure della «Pubblicazione nel portale» (20/12/2026, definizione-pubblicazione-portale.md): chi vede una sezione,
/// versione corrente di un Ordine pubblicato, impronta dei dati del lotto per «modificato dopo la pubblicazione».
/// </summary>
public static class MotorePubblicazionePortale
{
    public const int LunghezzaMinimaMotivo = 5;

    /// <summary>
    /// Il cliente vede la sezione? Gli operatori MARE.A vedono sempre tutto. Sezione non registrata (tabelle non ancora
    /// create) = come prima della pagina: accesa per tutti.
    /// </summary>
    public static bool Visibile(StatoSezioneLetto? stato, int? idCliente, bool operatore)
    {
        if (operatore || stato is null) return true;
        return stato.Stato switch
        {
            StatoSezionePortale.Tutti => true,
            StatoSezionePortale.Prova => idCliente is int id && stato.ClientiProva.Contains(id),
            _ => false
        };
    }

    /// <summary>Etichetta mostrata agli operatori accanto alla scheda («spenta per i clienti», «solo clienti di prova»).</summary>
    public static string? NotaOperatore(StatoSezioneLetto? stato) => stato?.Stato switch
    {
        StatoSezionePortale.Spenta => "spenta per i clienti",
        StatoSezionePortale.Prova => "solo clienti di prova",
        _ => null
    };

    public static string NomeStato(StatoSezionePortale s) => s switch
    {
        StatoSezionePortale.Spenta => "Spenta",
        StatoSezionePortale.Prova => "Solo clienti di prova",
        _ => "Accesa per tutti"
    };

    /// <summary>Versione corrente = quella con il numero più alto (se ritirata, il cliente non vede nulla: niente ritorno alla precedente).</summary>
    public static StatoPubblicazioneLotto Stato(IEnumerable<PubblicazioneOrdinePortale> versioni)
    {
        var elenco = versioni.ToList();
        return new StatoPubblicazioneLotto(elenco.OrderByDescending(v => v.Versione).FirstOrDefault(), elenco.Count);
    }

    public static int ProssimaVersione(IEnumerable<int> versioniEsistenti) =>
        versioniEsistenti.DefaultIfEmpty(0).Max() + 1;

    /// <summary>Motivo del ritiro: obbligatorio, almeno 5 caratteri. Null = valido.</summary>
    public static string? MotivoRitiroNonValido(string? motivo) =>
        string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length < LunghezzaMinimaMotivo
            ? "Scrivi il motivo del ritiro (almeno 5 caratteri)."
            : null;

    /// <summary>Modificato dopo la pubblicazione: l'impronta dei dati di oggi è diversa da quella salvata con la versione visibile.</summary>
    public static bool ModificatoDopo(StatoPubblicazioneLotto stato, string? improntaAttuale) =>
        stato.Visibile && improntaAttuale is not null &&
        !string.Equals(stato.Corrente!.ImprontaDati, improntaAttuale, StringComparison.OrdinalIgnoreCase);

    // Impostazioni che non sono dati del lotto (revisione delle Condizioni, modulo, firma dei privati): fuori dall'impronta.
    private static readonly HashSet<string> FuoriImpronta = new()
    {
        nameof(OrdineAccettazione.RevisioneCondizioni), nameof(OrdineAccettazione.RiferimentoModulo), nameof(OrdineAccettazione.Firma),
        // 29/12/2026: dati aggiunti dopo le prime pubblicazioni, fuori dall'impronta per non segnare «modificati» gli Ordini già pubblicati.
        nameof(OrdineAccettazione.ContieneAcque), nameof(OrdineAccettazione.AvvisoCondizioni)
    };

    private static readonly JsonSerializerOptions OpzioniImpronta = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                ti =>
                {
                    // 29/12/2026: la T° al prelievo, aggiunta all'Ordine dopo le prime pubblicazioni, resta fuori
                    // dall'impronta: altrimenti tutti gli Ordini già pubblicati risulterebbero «modificati».
                    if (ti.Type == typeof(CampioneAccettazione))
                    {
                        foreach (var p in ti.Properties.Where(p => p.Name is nameof(CampioneAccettazione.TemperaturaPrelievo)
                                     or nameof(CampioneAccettazione.TemperaturaPrelievoTesto)
                                     or nameof(CampioneAccettazione.EAcqua) or nameof(CampioneAccettazione.HaSubappalto)).ToList())
                            ti.Properties.Remove(p);
                        return;
                    }
                    if (ti.Type != typeof(OrdineAccettazione)) return;
                    foreach (var p in ti.Properties.Where(p => FuoriImpronta.Contains(p.Name)).ToList()) ti.Properties.Remove(p);
                }
            }
        }
    };

    /// <summary>
    /// Impronta SHA-256 (esadecimale) dei dati del lotto letti da ArcLab: testata, cliente e insediamento, controllo e prezzo,
    /// campioni e analisi. Se cambia uno di questi dati cambia anche l'impronta.
    /// </summary>
    public static string ImprontaDati(OrdineAccettazione ordine)
    {
        // L'ordine delle righe che ArcLab restituisce a pari chiave non è garantito: campioni e analisi si ordinano
        // sul loro contenuto, così due letture degli stessi dati danno la stessa impronta.
        var radice = JsonSerializer.SerializeToNode(ordine, OpzioniImpronta)!.AsObject();
        if (radice["Campioni"] is JsonArray campioni)
        {
            var ordinati = campioni.Select(c =>
            {
                var o = c!.AsObject();
                if (o["Analisi"] is JsonArray analisi)
                    o["Analisi"] = new JsonArray(analisi.Select(a => a!.ToJsonString()).Order(StringComparer.Ordinal)
                        .Select(t => JsonNode.Parse(t)).ToArray());
                return o.ToJsonString();
            }).Order(StringComparer.Ordinal).Select(t => JsonNode.Parse(t)).ToArray();
            radice["Campioni"] = new JsonArray(ordinati);
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(radice.ToJsonString())));
    }
}
