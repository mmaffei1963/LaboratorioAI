namespace LaboratorioAI.Core.Provvigioni;

/// <summary>
/// 17/12/2026: regole (pure, con test) dell'import notturno AZW/ArcLab, reso affidabile senza toccare IIS:
/// ora predefinita 03:05 (l'app è sveglia per l'agente ACCREDIA delle 03:00), recupero all'avvio se l'import di oggi manca,
/// attesa che il file AZW sia fermo (Copia.bat sul PC di Mirko parte alle 03:00 e finisce tra le 03:02 e le 03:05 circa).
/// Gli orari sono quelli locali del server.
/// </summary>
public static class RegoleImportazioneNotturna
{
    public static readonly TimeSpan OraPredefinita = new(3, 5, 0);

    /// <summary>Quanto deve essere fermo il file AZW prima di leggerlo, e quanto aspettare al massimo.</summary>
    public static readonly TimeSpan QuieteFile = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan AttesaMassimaFile = TimeSpan.FromMinutes(8);

    /// <summary>Ora dell'impostazione Provvigioni:OraImportazione («HH:mm»); se manca o non è valida, 03:05.</summary>
    public static TimeSpan Ora(string? impostazione) =>
        TimeSpan.TryParse(impostazione, out var o) && o >= TimeSpan.Zero && o < TimeSpan.FromDays(1) ? o : OraPredefinita;

    /// <summary>Prossima esecuzione: oggi all'ora indicata se non è ancora passata, altrimenti domani.</summary>
    public static DateTime ProssimaEsecuzione(DateTime adesso, TimeSpan ora)
    {
        var oggi = adesso.Date + ora;
        return oggi > adesso ? oggi : oggi.AddDays(1);
    }

    /// <summary>
    /// Recupero all'avvio: serve se l'ora dell'import di oggi è già passata e dopo quell'ora non c'è nessuna importazione
    /// riuscita (notturna, pulsante o recupero: i dati sono comunque aggiornati).
    /// </summary>
    public static bool ServeRecupero(DateTime adesso, TimeSpan ora, DateTime? ultimaRiuscita)
    {
        var oggi = adesso.Date + ora;
        if (adesso < oggi) return false;
        return ultimaRiuscita is not DateTime u || u < oggi;
    }

    /// <summary>Il file è fermo se non è cambiato da almeno <paramref name="quiete"/> (o se non si sa quando è cambiato).</summary>
    public static bool FileFermo(DateTime adessoUtc, DateTime? modificaUtc, TimeSpan quiete) =>
        modificaUtc is not DateTime m || adessoUtc - m >= quiete;
}
