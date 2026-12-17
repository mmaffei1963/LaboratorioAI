namespace LaboratorioAI.Core.Provvigioni;

/// <summary>
/// 17/12/2026: importazione AZW lanciata col pulsante «⟳ AZW» che continua in background anche se si cambia pagina o si chiude
/// il browser. Qui solo le regole (pure, con test): quando si può partire e una sola importazione alla volta.
/// </summary>
public enum DecisioneAvvioAzw { Avvia, GiaInCorso, Recente }

public static class RegoleAvvioImportazioneAzw
{
    /// <summary>Si parte solo se non c'è già un'importazione in corso e l'ultima riuscita è più vecchia dell'intervallo.</summary>
    public static DecisioneAvvioAzw Decidi(DateTime adessoUtc, DateTime? ultimaRiuscitaUtc, TimeSpan intervallo, bool inCorso) =>
        inCorso ? DecisioneAvvioAzw.GiaInCorso
        : ultimaRiuscitaUtc is DateTime u && adessoUtc - u < intervallo ? DecisioneAvvioAzw.Recente
        : DecisioneAvvioAzw.Avvia;
}

/// <summary>Esito dell'ultima importazione lanciata dal pulsante (in memoria; nel database resta la riga di provv.ImportazioniAzw).</summary>
public sealed record EsitoImportazioneAzw(DateTime AvviataUtc, DateTime FineUtc, bool Riuscita, string Messaggio, string? AvviataDa);

/// <summary>Stato condiviso (un solo oggetto per l'applicazione): una sola importazione alla volta.</summary>
public sealed class StatoImportazioneAzw
{
    private readonly object _blocco = new();

    public bool InCorso { get; private set; }
    public DateTime? AvviataUtc { get; private set; }
    public string? AvviataDa { get; private set; }
    public EsitoImportazioneAzw? UltimoEsito { get; private set; }

    /// <summary>Prende il posto: false se c'è già un'importazione in corso.</summary>
    public bool ProvaAInIniziare(DateTime adessoUtc, string? chi)
    {
        lock (_blocco)
        {
            if (InCorso) return false;
            InCorso = true; AvviataUtc = adessoUtc; AvviataDa = chi;
            return true;
        }
    }

    /// <summary>Libera il posto e conserva l'esito.</summary>
    public void Termina(DateTime fineUtc, bool riuscita, string messaggio)
    {
        lock (_blocco)
        {
            UltimoEsito = new EsitoImportazioneAzw(AvviataUtc ?? fineUtc, fineUtc, riuscita, messaggio, AvviataDa);
            InCorso = false; AvviataUtc = null; AvviataDa = null;
        }
    }
}
