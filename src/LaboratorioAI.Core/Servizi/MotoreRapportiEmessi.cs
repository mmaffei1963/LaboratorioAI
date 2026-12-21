using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.Servizi;

/// <summary>21/12/2026: moduli di taratura con rapporti emessi (valore della colonna Modulo).</summary>
public static class ModuliRapportiTaratura
{
    public const string Termometri = "termometri";
    public const string Incubatori = "incubatori";
    public const string Mappatura = "mappatura";
    public const string Bilance = "bilance";
    public static readonly IReadOnlyList<string> Tutti = [Termometri, Incubatori, Mappatura, Bilance];
    public static bool Esiste(string? modulo) => modulo is not null && Tutti.Contains(modulo);
}

/// <summary>
/// 21/12/2026: come appare l'emissione nel PDF. <see cref="Anteprima"/> = «ANTEPRIMA – non valido come rapporto»
/// (pulsanti Rapporto PDF/Word prima dell'emissione, e il Word sempre).
/// </summary>
public record DatiEmissioneRapporto
{
    public bool Anteprima { get; init; }
    public int Revisione { get; init; }
    public DateTime? DataEmissione { get; init; }
    /// <summary>Es. «Sostituisce il rapporto n. B26-014 rev. 0». Vuoto per la rev. 0.</summary>
    public string? Sostituisce { get; init; }
    public string? Motivo { get; init; }

    public static readonly DatiEmissioneRapporto DiAnteprima = new() { Anteprima = true };
}

/// <summary>Stato dei rapporti emessi di una taratura (dalle sue righe in RapportiEmessi).</summary>
public record StatoRapportiTaratura(RapportoEmesso? UltimoEmesso, RapportoEmesso? CorrezioneAperta, IReadOnlyList<RapportoEmesso> Revisioni)
{
    /// <summary>Taratura bloccata: c'è un rapporto emesso e nessuna correzione aperta.</summary>
    public bool Bloccata => UltimoEmesso is not null && CorrezioneAperta is null;
    public bool MaiEmesso => UltimoEmesso is null;
}

/// <summary>
/// 21/12/2026 (definizione-rapporti-taratura-emessi.md): regole pure delle emissioni e revisioni dei rapporti di taratura.
/// - «Emetti» crea la rev. 0 (prima emissione) oppure completa la correzione aperta (rev. n);
/// - «Correggi» si può solo su un rapporto emesso, con motivo (almeno 5 caratteri), e apre la rev. n+1;
/// - «Già consegnato prima dell'archivio» solo se la taratura non ha ancora nessun rapporto: rev. 0 senza PDF;
/// - le correzioni annullate non contano.
/// </summary>
public static class MotoreRapportiEmessi
{
    public const int LunghezzaMinimaMotivo = 5;
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    public static StatoRapportiTaratura Stato(IEnumerable<RapportoEmesso> righe)
    {
        var valide = righe.Where(r => r.Stato != StatoRapportoEmesso.Annullata).OrderBy(r => r.Revisione).ToList();
        var emesso = valide.LastOrDefault(r => r.Stato == StatoRapportoEmesso.Emesso);
        var aperta = valide.LastOrDefault(r => r.Stato == StatoRapportoEmesso.CorrezioneInCorso);
        if (aperta is not null && emesso is not null && aperta.Revisione < emesso.Revisione) aperta = null;
        return new StatoRapportiTaratura(emesso, aperta, valide);
    }

    public static string? MotivoNonValido(string? motivo) =>
        string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length < LunghezzaMinimaMotivo
            ? $"Scrivi il motivo della correzione (almeno {LunghezzaMinimaMotivo} caratteri)." : null;

    /// <summary>Messaggio se la correzione non si può aprire; null se si può.</summary>
    public static string? NonCorreggibile(StatoRapportiTaratura s) =>
        s.CorrezioneAperta is not null ? "C'è già una correzione aperta: modifica la taratura ed emetti la nuova revisione."
        : s.UltimoEmesso is null ? "Il rapporto non è ancora stato emesso: puoi modificare la taratura ed emetterlo normalmente."
        : null;

    /// <summary>Messaggio se la «rev. 0 emessa prima dell'archivio» non si può registrare; null se si può.</summary>
    public static string? NonRegistrabilePrecedente(StatoRapportiTaratura s) =>
        s.Revisioni.Count > 0 ? "Per questa taratura c'è già un rapporto nell'archivio." : null;

    /// <summary>Dati dell'emissione che sta per avvenire (revisione e testo «sostituisce»).</summary>
    public static DatiEmissioneRapporto ProssimaEmissione(StatoRapportiTaratura s, string numeroRapporto, DateTime adesso)
    {
        if (s.CorrezioneAperta is { } c)
            return new DatiEmissioneRapporto
            {
                Revisione = c.Revisione, DataEmissione = adesso, Motivo = c.Motivo,
                Sostituisce = s.UltimoEmesso is { } u
                    ? $"Sostituisce il rapporto n. {numeroRapporto} rev. {u.Revisione}"
                      + (u.DataEmissione is DateTime d ? $" del {d.ToLocalTime().ToString("dd/MM/yyyy", It)}" : "")
                    : null
            };
        return new DatiEmissioneRapporto { Revisione = 0, DataEmissione = adesso };
    }

    /// <summary>Messaggio se non si può emettere; null se si può (mai emesso, oppure correzione aperta).</summary>
    public static string? NonEmettibile(StatoRapportiTaratura s) =>
        s.Bloccata ? "Il rapporto è già emesso. Per cambiarlo usa «Correggi (nuova revisione)»." : null;

    /// <summary>SHA-256 esadecimale di un contenuto.</summary>
    public static string Sha256(byte[] contenuto) => Convert.ToHexString(SHA256.HashData(contenuto));

    /// <summary>Impronta dei dati stampati nel rapporto (JSON dell'oggetto dati, senza i dati di emissione).</summary>
    public static string ImprontaDati(object datiRapporto) =>
        Sha256(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(datiRapporto, datiRapporto.GetType())));

    /// <summary>Riga di stato per la scheda (es. «Emesso: rev. 1 del 22/12/2026»).</summary>
    public static string Descrizione(StatoRapportiTaratura s)
    {
        if (s.UltimoEmesso is null) return "Rapporto non ancora emesso.";
        var u = s.UltimoEmesso;
        var data = u.DataEmissione is DateTime d ? " del " + d.ToLocalTime().ToString("dd/MM/yyyy", It) : "";
        var testo = $"Emesso: rev. {u.Revisione}{data}" + (u.PrimaDellArchivio ? " (consegnato prima dell'archivio, senza PDF)" : "") + ".";
        if (s.CorrezioneAperta is { } c) testo += $" Correzione aperta: rev. {c.Revisione} da emettere.";
        return testo;
    }
}
