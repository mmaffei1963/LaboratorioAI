namespace LaboratorioAI.IA;

/// <summary>Parametri di collegamento all'API Anthropic.</summary>
public class OpzioniAnthropic
{
    public const string Sezione = "Anthropic";

    /// <summary>
    /// Chiave API. Non deve essere scritta in appsettings versionato:
    /// va impostata in configurazione protetta o variabile d'ambiente.
    /// </summary>
    public string ChiaveApi { get; set; } = "";

    public string Modello { get; set; } = "claude-sonnet-4-6";
    public string Endpoint { get; set; } = "https://api.anthropic.com/v1/messages";
    public string VersioneApi { get; set; } = "2023-06-01";

    public int TokenMassimi { get; set; } = 2000;
    /// <summary>
    /// Modello per la revisione delle schede limite (18/10/2026): un parere più indipendente da chi ha estratto.
    /// Vuoto = lo stesso «Modello». Si imposta in appsettings, sezione Anthropic, chiave ModelloRevisione.
    /// </summary>
    public string? ModelloRevisione { get; set; }
    public int TimeoutSecondi { get; set; } = 120;

    /// <summary>Costo per milione di token, per la stima riportata sulle analisi.</summary>
    public decimal CostoInputPerMilione { get; set; } = 3.00m;
    public decimal CostoOutputPerMilione { get; set; } = 15.00m;

    /// <summary>
    /// 10/12/2026: modello e prezzi per i titoli dei controlli per il cliente e il loro glossario, inviati «a lotti»
    /// (decisione di Mirko: Claude Opus 5.5). Prezzi in dollari per milione di token, prima dello sconto dei lotti.
    /// </summary>
    public string ModelloTitoli { get; set; } = "claude-opus-5-5";
    public decimal CostoInputTitoliPerMilione { get; set; } = 4.00m;
    public decimal CostoOutputTitoliPerMilione { get; set; } = 20.00m;
    /// <summary>Fattore di prezzo dell'invio a lotti (0,5 = metà prezzo).</summary>
    public decimal FattoreLotti { get; set; } = 0.5m;

    public bool Configurato => !string.IsNullOrWhiteSpace(ChiaveApi);
}
