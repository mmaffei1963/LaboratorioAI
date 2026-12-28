namespace LaboratorioAI.Portale.Servizi;

/// <summary>Parametri di funzionamento del portale.</summary>
public class OpzioniPortale
{
    public const string Sezione = "Portale";

    /// <summary>
    /// Codice delle sessioni operatore (accesso con Microsoft 365). 27/12/2026: il vecchio accesso con questo codice e una
    /// password è spento; la credenziale <c>Portale:CredenzialeOperatore</c> non si legge più (se c'è, all'avvio compare un avviso).
    /// </summary>
    public string CodiceOperatore { get; set; } = "MAREA";

    public int DurataSessioneOre { get; set; } = 8;

    // ── Protezione da tentativi ripetuti ──────────────────────────
    public int FinestraTentativiMinuti { get; set; } = 15;
    public int TentativiMassimiPerCodice { get; set; } = 8;
    public int TentativiMassimiPerIndirizzo { get; set; } = 25;

    /// <summary>
    /// 27/12/2026: cosa succede, con la verifica dei browser nuovi accesa, se il cliente non ha email in ArcLab o se l'invio
    /// del codice non riesce. «blocca» (valore di base): non entra e vede chi contattare. «entra»: entra senza verifica (come prima).
    /// </summary>
    public string ClientiSenzaEmail { get; set; } = "blocca";
    public bool BloccaSenzaEmail => !string.Equals(ClientiSenzaEmail?.Trim(), "entra", StringComparison.OrdinalIgnoreCase);

    /// <summary>27/12/2026: indirizzo delle risposte (Reply-To) alle email del portale, che partono da una casella no-reply.</summary>
    public string? RispondiA { get; set; } = "refertazione@mare-a.com";

    // ── Limite di velocità generale (27/12/2026, tappa 1 della sicurezza del portale) ──
    // Richieste al minuto per indirizzo IP (quello reale, inoltrato da Cloudflare). Oltre: risposta 429.
    /// <summary>Tutte le richieste alle pagine e alle API (i file statici non contano).</summary>
    public int RichiesteAlMinutoPerIp { get; set; } = 300;
    /// <summary>Accesso, codici, password, /Firma e /Indica: si aggiunge alla protezione da tentativi ripetuti.</summary>
    public int AccessiAlMinutoPerIp { get; set; } = 20;
    /// <summary>Scarichi di PDF ed Excel (documenti, offerte, ordini, campioni).</summary>
    public int ScarichiAlMinutoPerIp { get; set; } = 60;

    /// <summary>Giorni di conservazione delle sessioni scadute prima della rimozione.</summary>
    public int GiorniConservazioneSessioni { get; set; } = 30;

    // ── Funzioni attivabili (09/12/2026, definizione-password-portale.md §6) ──
    /// <summary>
    /// Verifica dei browser nuovi: con la partita IVA da un browser non riconosciuto serve un codice inviato per email.
    /// Spenta di base (decisione di Mirko del 09/12/2026): si riaccende con <c>Portale:VerificaBrowserNuovi = true</c>.
    /// </summary>
    public bool VerificaBrowserNuovi { get; set; }

    /// <summary>
    /// «Password dimenticata?» con codice via email nella pagina di accesso. Spento di base (09/12/2026): al suo posto
    /// la pagina invita a contattare il laboratorio. Si riaccende con <c>Portale:RecuperoPasswordEmail = true</c>.
    /// </summary>
    public bool RecuperoPasswordEmail { get; set; }
}
