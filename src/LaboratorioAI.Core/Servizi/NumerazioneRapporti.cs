using System.Text.RegularExpressions;

namespace LaboratorioAI.Core.Servizi;

/// <summary>
/// 21/12/2026: numero del rapporto di taratura, assegnato SEMPRE dal programma (decisione di Mirko del 21/12/2026).
/// Formato «{prefisso}{aa}-{nnn}»: termometri «26-001», incubatori «I26-001», mappatura «M26-001», bilance «B26-001».
/// Progressivo per modulo e anno = il più alto già usato + 1 (contano anche le tarature eliminate dal registro, così un
/// numero non si riusa mai). Una taratura che ha già il numero lo tiene, anche se cambia l'anno della data.
/// Il doppio con due salvataggi contemporanei lo blocca l'indice univoco del database: chi salva riprova con il numero dopo.
/// </summary>
public static class NumerazioneRapporti
{
    public const string Termometri = "";
    public const string Incubatori = "I";
    public const string Mappatura = "M";
    public const string Bilance = "B";

    /// <summary>Inizio comune dei numeri del modulo per l'anno della data, es. «B26-».</summary>
    public static string Radice(string prefisso, DateOnly data) => $"{prefisso}{data:yy}-";

    /// <summary>Prossimo numero libero, dati i numeri già usati (quelli di altri anni o formati si ignorano).</summary>
    public static string Prossimo(string prefisso, DateOnly data, IEnumerable<string?> esistenti)
    {
        var radice = Radice(prefisso, data);
        var schema = new Regex("^" + Regex.Escape(radice) + @"(\d+)$");
        var massimo = esistenti.Select(n => n is null ? null : schema.Match(n.Trim()))
            .Where(m => m is { Success: true }).Select(m => int.Parse(m!.Groups[1].Value)).DefaultIfEmpty(0).Max();
        return $"{radice}{massimo + 1:000}";
    }

    /// <summary>Numero da salvare: quello che la taratura ha già (non cambia mai), altrimenti il prossimo libero.</summary>
    public static string Numero(string? attuale, string prefisso, DateOnly data, IEnumerable<string?> esistenti) =>
        string.IsNullOrWhiteSpace(attuale) ? Prossimo(prefisso, data, esistenti) : attuale.Trim();
}
