using LaboratorioAI.Core.Costanti;

namespace LaboratorioAI.Dati.LaboratorioAI.DatiIniziali;

/// <summary>
/// Ruoli per mestiere e assegnazioni iniziali (11/10/2026), dalla tabella «Ruoli e permessi di LaboratorioAI» compilata
/// da Mirko Maffei, con le decisioni dello stesso giorno: i consulenti eseguono le tarature dai clienti ma non le
/// validano né le eliminano; i soci consultano le provvigioni in sola lettura; i commerciali vedono il registro DVR;
/// i tecnici validano i file TempLog; l'accettazione non compone preventivi; chi entra per la prima volta ha
/// «Consultazione»; il ruolo Qualità ha anche «Firmatari e richieste» (Excel delle firme).
///
/// Si applica UNA volta, al primo avvio dopo l'aggiornamento (quando il ruolo «tecnico» non esiste ancora). Da quel
/// momento ruoli, permessi e assegnazioni si gestiscono dalla pagina Amministrazione → Utenti e ruoli.
/// L'Amministratore riceve sempre tutti i permessi (vedi <see cref="Popolamento"/>).
/// </summary>
public static class ProfiliRuoli
{
    /// <summary>Ruoli: codice, nome, descrizione, ordine di presentazione.</summary>
    public static readonly (string Codice, string Nome, string Descrizione, int Ordine)[] Ruoli =
    [
        (Core.Costanti.Ruoli.Amministratore,      "Amministratore",       "Responsabile di Laboratorio: tutto, compresi utenti, configurazioni e provvigioni", 10),
        (Core.Costanti.Ruoli.Responsabile,        "Responsabile",         "Chi sostituisce il Responsabile: tutte le funzioni operative e le validazioni, utenti e configurazioni; escluse le provvigioni", 20),
        (Core.Costanti.Ruoli.ResponsabileQualita, "Responsabile Qualità", "Sovrintende la qualità", 30),
        (Core.Costanti.Ruoli.Qualita,             "Qualità",              "Chi segue la qualità del laboratorio", 40),
        (Core.Costanti.Ruoli.Tecnico,             "Tecnico",              "Tecnici di laboratorio: validazione AI, tarature e strumenti, consultazione", 50),
        (Core.Costanti.Ruoli.Campionatore,        "Campionatore",         "Ritiro campioni dai clienti; spesso segue anche il cliente", 60),
        (Core.Costanti.Ruoli.Accettazione,        "Accettazione",         "Segreteria e accettazione: accettazione, Ordini di Accettazione, certificati esterni, prefatturato, firmatari", 70),
        (Core.Costanti.Ruoli.Commerciale,         "Commerciale",          "Commerciali: preventivi, clienti da seguire, firmatari, le proprie provvigioni", 80),
        (Core.Costanti.Ruoli.Consulente,          "Consulente",           "Consulenti esterni alla sede: DVR, piscine, nutrizionale, tarature dai clienti, preventivi di consulenza, i propri rapportini", 90),
        (Core.Costanti.Ruoli.AmministrazioneContabile, "Amministrazione contabile", "Amministrazione contabile: prefatturato, provvigioni, accordi, spettanze, segnalatori e consuntivo per area in sola lettura", 75),
        (Core.Costanti.Ruoli.Socio,               "Socio",                "Consultazione delle provvigioni e degli accordi (sola lettura)", 100),
        (Core.Costanti.Ruoli.Direzione,           "Direzione",            "Soci e direzione di laboratorio: cruscotto Direzione (indicatori economici, rendimento commerciali, territorio)", 105),
        (Core.Costanti.Ruoli.RefertiEsterni,      "Referti esterni",      "Solo i referti dei laboratori esterni (29/12/2026): per chi li deve vedere senza tutto il proprio ruolo", 107),
        (Core.Costanti.Ruoli.Consultazione,       "Consultazione",        "Ruolo base di chi entra per la prima volta: sola lettura di campioni, certificati, metodi, registri", 110),
        (Core.Costanti.Ruoli.Operatore,           "Operatore",            "Non più usato dall'11/10/2026 (sostituito da Tecnico, Accettazione, Consulente)", 900),
    ];

    /// <summary>Permessi iniziali di ogni ruolo (l'Amministratore li ha tutti).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Permessi = new Dictionary<string, string[]>
    {
        [Core.Costanti.Ruoli.Responsabile] = new[]
        {
            Core.Costanti.Permessi.ValidazioneVisualizza,
            Core.Costanti.Permessi.ValidazioneAnalizza,
            Core.Costanti.Permessi.ValidazioneAnalizzaLotto,
            Core.Costanti.Permessi.ConsultazioneCampioni,
            Core.Costanti.Permessi.ConsultazioneCertificati,
            Core.Costanti.Permessi.ConsultazioneClienti,
            Core.Costanti.Permessi.ConsultazioneRisultati,
            Core.Costanti.Permessi.MetodiConsulta,
            Core.Costanti.Permessi.MetodiPrezzi,
            Core.Costanti.Permessi.CommesseConsulta,
            Core.Costanti.Permessi.CommessePrezzi,
            Core.Costanti.Permessi.LaboratoriEsterniConsulta,
            Core.Costanti.Permessi.LaboratoriEsterniEsporta,
            Core.Costanti.Permessi.LaboratoriEsterniAccreditamento,
            Core.Costanti.Permessi.SoloEsterniVisualizza,
            Core.Costanti.Permessi.CertificatiEsterniGestione,
            Core.Costanti.Permessi.DvrGenera,
            Core.Costanti.Permessi.DvrLotto,
            Core.Costanti.Permessi.DvrRegistro,
            Core.Costanti.Permessi.PiscineGenera,
            Core.Costanti.Permessi.PiscineRegistro,
            Core.Costanti.Permessi.PrefatturatoTamponi,
            Core.Costanti.Permessi.PrefatturatoNonFatturare,
            Core.Costanti.Permessi.NutrizionaleMateriePrime,
            Core.Costanti.Permessi.NutrizionaleRicette,
            Core.Costanti.Permessi.TaraturaEsegui,
            Core.Costanti.Permessi.TaraturaRegistro,
            Core.Costanti.Permessi.TaraturaValidazione,
            Core.Costanti.Permessi.IncubatoriEsegui,
            Core.Costanti.Permessi.IncubatoriValidazione,
            Core.Costanti.Permessi.MappaturaEsegui,
            Core.Costanti.Permessi.MappaturaValidazione,
            Core.Costanti.Permessi.BilanceEsegui,
            Core.Costanti.Permessi.BilanceValidazione,
            Core.Costanti.Permessi.TempLogEsegui,
            Core.Costanti.Permessi.TempLogMappatura,
            Core.Costanti.Permessi.TempLogValidazione,
            Core.Costanti.Permessi.ScadenziarioVisualizza,
            Core.Costanti.Permessi.ScadenziarioGestione,
            Core.Costanti.Permessi.MonitorTemperatureVisualizza,
            Core.Costanti.Permessi.AccettazioneEsegui,
            Core.Costanti.Permessi.AccettazioneTrasmetti,
            Core.Costanti.Permessi.OrdiniAccettazioneGestione,
            Core.Costanti.Permessi.ControlliProponi,
            Core.Costanti.Permessi.ControlliApprova,
            Core.Costanti.Permessi.PreventiviGestione,
            Core.Costanti.Permessi.PreventiviApprova,
            Core.Costanti.Permessi.PreventiviConsulenza,
            Core.Costanti.Permessi.RapportiniCompila,
            Core.Costanti.Permessi.RapportiniGestione,
            Core.Costanti.Permessi.ClientiSeguire,
            Core.Costanti.Permessi.ClientiSubentri,
            Core.Costanti.Permessi.ClientiGestisci,
            Core.Costanti.Permessi.CondizioniGestione,
            Core.Costanti.Permessi.CondizioniFirmatari,
            Core.Costanti.Permessi.ProvvigioniProprie,
            Core.Costanti.Permessi.StatisticheVisualizza,
            Core.Costanti.Permessi.RicercaErroriVisualizza,
            Core.Costanti.Permessi.AmministrazioneUtenti,
            Core.Costanti.Permessi.AmministrazioneConfigurazioni,
            Core.Costanti.Permessi.AmministrazioneAudit,
        },
        [Core.Costanti.Ruoli.Qualita] = new[]
        {
            Core.Costanti.Permessi.ValidazioneAnalizza,
            Core.Costanti.Permessi.ConsultazioneCampioni,
            Core.Costanti.Permessi.ConsultazioneCertificati,
            Core.Costanti.Permessi.ConsultazioneClienti,
            Core.Costanti.Permessi.ConsultazioneRisultati,
            Core.Costanti.Permessi.MetodiConsulta,
            Core.Costanti.Permessi.MetodiPrezzi,
            Core.Costanti.Permessi.CommesseConsulta,
            Core.Costanti.Permessi.CommessePrezzi,
            Core.Costanti.Permessi.LaboratoriEsterniConsulta,
            Core.Costanti.Permessi.LaboratoriEsterniEsporta,
            Core.Costanti.Permessi.LaboratoriEsterniAccreditamento,
            Core.Costanti.Permessi.SoloEsterniVisualizza,
            Core.Costanti.Permessi.CertificatiEsterniGestione,
            Core.Costanti.Permessi.DvrGenera,
            Core.Costanti.Permessi.DvrLotto,
            Core.Costanti.Permessi.DvrRegistro,
            Core.Costanti.Permessi.PiscineGenera,
            Core.Costanti.Permessi.PiscineRegistro,
            Core.Costanti.Permessi.NutrizionaleMateriePrime,
            Core.Costanti.Permessi.NutrizionaleRicette,
            Core.Costanti.Permessi.TaraturaEsegui,
            Core.Costanti.Permessi.TaraturaRegistro,
            Core.Costanti.Permessi.TaraturaValidazione,
            Core.Costanti.Permessi.IncubatoriEsegui,
            Core.Costanti.Permessi.IncubatoriValidazione,
            Core.Costanti.Permessi.MappaturaEsegui,
            Core.Costanti.Permessi.MappaturaValidazione,
            Core.Costanti.Permessi.BilanceEsegui,
            Core.Costanti.Permessi.BilanceValidazione,
            Core.Costanti.Permessi.TempLogEsegui,
            Core.Costanti.Permessi.TempLogMappatura,
            Core.Costanti.Permessi.TempLogValidazione,
            Core.Costanti.Permessi.ScadenziarioVisualizza,
            Core.Costanti.Permessi.ScadenziarioGestione,
            Core.Costanti.Permessi.MonitorTemperatureVisualizza,
            Core.Costanti.Permessi.AccettazioneEsegui,
            Core.Costanti.Permessi.AccettazioneTrasmetti,
            Core.Costanti.Permessi.OrdiniAccettazioneGestione,
            Core.Costanti.Permessi.ControlliProponi,
            Core.Costanti.Permessi.ControlliApprova,
            Core.Costanti.Permessi.PreventiviGestione,
            Core.Costanti.Permessi.PreventiviConsulenza,
            Core.Costanti.Permessi.RapportiniCompila,
            Core.Costanti.Permessi.RapportiniGestione,
            Core.Costanti.Permessi.ClientiSeguire,
            Core.Costanti.Permessi.ClientiSubentri,
            Core.Costanti.Permessi.StatisticheVisualizza,
            Core.Costanti.Permessi.RicercaErroriVisualizza,
            Core.Costanti.Permessi.CondizioniFirmatari,   // 11/10/2026: Giulia Simoncelli compila con Ludo l'Excel delle firme
        },
        [Core.Costanti.Ruoli.Tecnico] = new[]
        {
            Core.Costanti.Permessi.ValidazioneVisualizza,
            Core.Costanti.Permessi.ValidazioneAnalizza,
            Core.Costanti.Permessi.ConsultazioneCampioni,
            Core.Costanti.Permessi.ConsultazioneCertificati,
            Core.Costanti.Permessi.ConsultazioneClienti,
            Core.Costanti.Permessi.ConsultazioneRisultati,
            Core.Costanti.Permessi.MetodiConsulta,
            Core.Costanti.Permessi.MetodiPrezzi,
            Core.Costanti.Permessi.CommesseConsulta,
            Core.Costanti.Permessi.LaboratoriEsterniConsulta,
            Core.Costanti.Permessi.LaboratoriEsterniEsporta,
            Core.Costanti.Permessi.LaboratoriEsterniAccreditamento,
            Core.Costanti.Permessi.SoloEsterniVisualizza,
            Core.Costanti.Permessi.CertificatiEsterniGestione,
            Core.Costanti.Permessi.NutrizionaleMateriePrime,
            Core.Costanti.Permessi.NutrizionaleRicette,
            Core.Costanti.Permessi.TaraturaEsegui,
            Core.Costanti.Permessi.TaraturaRegistro,
            Core.Costanti.Permessi.IncubatoriEsegui,
            Core.Costanti.Permessi.MappaturaEsegui,
            Core.Costanti.Permessi.BilanceEsegui,
            Core.Costanti.Permessi.TempLogEsegui,
            Core.Costanti.Permessi.ScadenziarioVisualizza,
            Core.Costanti.Permessi.ScadenziarioGestione,
            Core.Costanti.Permessi.MonitorTemperatureVisualizza,
            Core.Costanti.Permessi.AccettazioneEsegui,
            Core.Costanti.Permessi.ControlliProponi,
            Core.Costanti.Permessi.StatisticheVisualizza,
            Core.Costanti.Permessi.TempLogValidazione,
        },
        [Core.Costanti.Ruoli.Campionatore] = new[]
        {
            Core.Costanti.Permessi.ValidazioneAnalizza,
            Core.Costanti.Permessi.ConsultazioneCampioni,
            Core.Costanti.Permessi.ConsultazioneCertificati,
            Core.Costanti.Permessi.ConsultazioneClienti,
            Core.Costanti.Permessi.ConsultazioneRisultati,
            Core.Costanti.Permessi.MetodiConsulta,
            Core.Costanti.Permessi.MetodiPrezzi,
            Core.Costanti.Permessi.CommesseConsulta,
            Core.Costanti.Permessi.CommessePrezzi,
            Core.Costanti.Permessi.LaboratoriEsterniConsulta,
            Core.Costanti.Permessi.SoloEsterniVisualizza,
            Core.Costanti.Permessi.AccettazioneEsegui,
            Core.Costanti.Permessi.AccettazioneTrasmetti,
            Core.Costanti.Permessi.OrdiniAccettazioneGestione,
            Core.Costanti.Permessi.ControlliProponi,
            Core.Costanti.Permessi.ControlliApprova,
            Core.Costanti.Permessi.PreventiviGestione,
            Core.Costanti.Permessi.RapportiniCompila,
            Core.Costanti.Permessi.ClientiSeguire,
            Core.Costanti.Permessi.ClientiSubentri,
            Core.Costanti.Permessi.ProvvigioniProprie,
            Core.Costanti.Permessi.StatisticheVisualizza,
        },
        [Core.Costanti.Ruoli.ResponsabileQualita] = new[]
        {
            Core.Costanti.Permessi.ValidazioneAnalizza,
            Core.Costanti.Permessi.ValidazioneAnalizzaLotto,
            Core.Costanti.Permessi.ConsultazioneCampioni,
            Core.Costanti.Permessi.ConsultazioneCertificati,
            Core.Costanti.Permessi.ConsultazioneClienti,
            Core.Costanti.Permessi.ConsultazioneRisultati,
            Core.Costanti.Permessi.MetodiConsulta,
            Core.Costanti.Permessi.MetodiPrezzi,
            Core.Costanti.Permessi.CommesseConsulta,
            Core.Costanti.Permessi.CommessePrezzi,
            Core.Costanti.Permessi.LaboratoriEsterniConsulta,
            Core.Costanti.Permessi.LaboratoriEsterniEsporta,
            Core.Costanti.Permessi.LaboratoriEsterniAccreditamento,
            Core.Costanti.Permessi.SoloEsterniVisualizza,
            Core.Costanti.Permessi.CertificatiEsterniGestione,
            Core.Costanti.Permessi.NutrizionaleMateriePrime,
            Core.Costanti.Permessi.NutrizionaleRicette,
            Core.Costanti.Permessi.TaraturaEsegui,
            Core.Costanti.Permessi.TaraturaRegistro,
            Core.Costanti.Permessi.TaraturaValidazione,
            Core.Costanti.Permessi.IncubatoriEsegui,
            Core.Costanti.Permessi.IncubatoriValidazione,
            Core.Costanti.Permessi.MappaturaEsegui,
            Core.Costanti.Permessi.MappaturaValidazione,
            Core.Costanti.Permessi.BilanceEsegui,
            Core.Costanti.Permessi.BilanceValidazione,
            Core.Costanti.Permessi.StatisticheVisualizza,
        },
        [Core.Costanti.Ruoli.Accettazione] = new[]
        {
            Core.Costanti.Permessi.ConsultazioneCampioni,
            Core.Costanti.Permessi.ConsultazioneCertificati,
            Core.Costanti.Permessi.ConsultazioneClienti,
            Core.Costanti.Permessi.ConsultazioneRisultati,
            Core.Costanti.Permessi.MetodiConsulta,
            Core.Costanti.Permessi.MetodiPrezzi,
            Core.Costanti.Permessi.CommesseConsulta,
            Core.Costanti.Permessi.CommessePrezzi,
            Core.Costanti.Permessi.LaboratoriEsterniConsulta,
            Core.Costanti.Permessi.LaboratoriEsterniEsporta,
            Core.Costanti.Permessi.SoloEsterniVisualizza,
            Core.Costanti.Permessi.CertificatiEsterniGestione,
            Core.Costanti.Permessi.PrefatturatoTamponi,
            Core.Costanti.Permessi.PrefatturatoNonFatturare,
            Core.Costanti.Permessi.AccettazioneEsegui,
            Core.Costanti.Permessi.AccettazioneTrasmetti,
            Core.Costanti.Permessi.OrdiniAccettazioneGestione,
            Core.Costanti.Permessi.CondizioniFirmatari,
            Core.Costanti.Permessi.StatisticheVisualizza,
            Core.Costanti.Permessi.ClientiSubentri,
        },
        [Core.Costanti.Ruoli.Commerciale] = new[]
        {
            Core.Costanti.Permessi.ValidazioneAnalizza,
            Core.Costanti.Permessi.ConsultazioneCampioni,
            Core.Costanti.Permessi.ConsultazioneCertificati,
            Core.Costanti.Permessi.ConsultazioneClienti,
            Core.Costanti.Permessi.ConsultazioneRisultati,
            Core.Costanti.Permessi.MetodiConsulta,
            Core.Costanti.Permessi.MetodiPrezzi,
            Core.Costanti.Permessi.CommesseConsulta,
            Core.Costanti.Permessi.CommessePrezzi,
            Core.Costanti.Permessi.LaboratoriEsterniConsulta,
            Core.Costanti.Permessi.ControlliProponi,
            Core.Costanti.Permessi.PreventiviGestione,
            Core.Costanti.Permessi.PreventiviConsulenza,
            Core.Costanti.Permessi.ClientiSeguire,
            Core.Costanti.Permessi.ClientiSubentri,
            Core.Costanti.Permessi.CondizioniFirmatari,
            Core.Costanti.Permessi.ProvvigioniProprie,
            Core.Costanti.Permessi.StatisticheVisualizza,
            Core.Costanti.Permessi.DvrRegistro,
        },
        [Core.Costanti.Ruoli.Consulente] = new[]
        {
            Core.Costanti.Permessi.ValidazioneAnalizza,
            Core.Costanti.Permessi.ConsultazioneCampioni,
            Core.Costanti.Permessi.ConsultazioneCertificati,
            Core.Costanti.Permessi.ConsultazioneClienti,
            Core.Costanti.Permessi.ConsultazioneRisultati,
            Core.Costanti.Permessi.MetodiConsulta,
            Core.Costanti.Permessi.MetodiPrezzi,
            Core.Costanti.Permessi.CommesseConsulta,
            Core.Costanti.Permessi.CommessePrezzi,
            Core.Costanti.Permessi.DvrGenera,
            Core.Costanti.Permessi.DvrRegistro,
            Core.Costanti.Permessi.PiscineGenera,
            Core.Costanti.Permessi.PiscineRegistro,
            Core.Costanti.Permessi.NutrizionaleMateriePrime,
            Core.Costanti.Permessi.NutrizionaleRicette,
            Core.Costanti.Permessi.TaraturaEsegui,
            Core.Costanti.Permessi.TaraturaRegistro,
            Core.Costanti.Permessi.IncubatoriEsegui,
            Core.Costanti.Permessi.BilanceEsegui,
            Core.Costanti.Permessi.AccettazioneEsegui,
            Core.Costanti.Permessi.ControlliProponi,
            Core.Costanti.Permessi.PreventiviGestione,
            Core.Costanti.Permessi.PreventiviConsulenza,
            Core.Costanti.Permessi.RapportiniCompila,
            Core.Costanti.Permessi.RapportiniGestione,
            Core.Costanti.Permessi.ClientiSeguire,
            Core.Costanti.Permessi.ClientiSubentri,
            Core.Costanti.Permessi.ProvvigioniProprie,
            Core.Costanti.Permessi.StatisticheVisualizza,
        },
        [Core.Costanti.Ruoli.Consultazione] = new[]
        {
            Core.Costanti.Permessi.ConsultazioneCampioni,
            Core.Costanti.Permessi.ConsultazioneCertificati,
            Core.Costanti.Permessi.ConsultazioneClienti,
            Core.Costanti.Permessi.ConsultazioneRisultati,
            Core.Costanti.Permessi.MetodiConsulta,
            Core.Costanti.Permessi.TaraturaRegistro,
            Core.Costanti.Permessi.ScadenziarioVisualizza,
            Core.Costanti.Permessi.MonitorTemperatureVisualizza,
        },
        [Core.Costanti.Ruoli.AmministrazioneContabile] = PermessiAmministrazioneContabile,
        [Core.Costanti.Ruoli.Socio] = new[]
        {
            Core.Costanti.Permessi.ProvvigioniConsulta,
            Core.Costanti.Permessi.ConsuntiviConsulta,
            Core.Costanti.Permessi.CompensiSociConsulta,
        },
    };

    /// <summary>
    /// Ruolo Direzione (13/10/2026): soci e direzione di laboratorio, decisi da Mirko Maffei. Applicato una volta, quando
    /// il ruolo viene creato; poi si gestisce da Utenti e ruoli.
    /// </summary>
    public static readonly string[] PermessiDirezione = [Core.Costanti.Permessi.DirezioneConsulta, Core.Costanti.Permessi.DirezioneGestisci];

    /// <summary>
    /// Ruolo Amministrazione contabile (21/10/2026, deciso da Mirko Maffei): tutto in sola lettura. Applicato una volta, quando
    /// il ruolo viene creato; poi si gestisce da Utenti e ruoli.
    /// </summary>
    public static readonly string[] PermessiAmministrazioneContabile =
    [
        Core.Costanti.Permessi.PrefatturatoTamponi,
        Core.Costanti.Permessi.PrefatturatoNonFatturare,
        Core.Costanti.Permessi.ProvvigioniConsulta,   // provvigioni, accordi, spettanze consulenti, segnalatori e compensi
        Core.Costanti.Permessi.ConsuntiviConsulta,
    ];

    /// <summary>
    /// 29/12/2026 (decisione di Mirko Maffei): chi vede e abbina i referti dei laboratori esterni. Al primo avvio con il
    /// permesso nuovo, il permesso va ai ruoli di <see cref="RuoliRefertiEsterni"/> solo se ognuno comprende esclusivamente
    /// queste persone; chi resta scoperto riceve il ruolo «Referti esterni». Gli Amministratori hanno già tutti i permessi.
    /// </summary>
    public static readonly (string Email, string Nome)[] PersoneRefertiEsterni =
    [
        ("mmaffei@mare-a.com",     "Mirko Maffei"),
        ("dbertozzi@mare-a.com",   "Davide Bertozzi"),
        ("cprioli@mare-a.com",     "Chiara Prioli"),
        ("stafflab@mare-a.com",    "Staff laboratorio"),   // casella usata da Angelica Teodorani e Giulia Simoncelli L
        ("gsimoncelli@mare-a.com", "Giulia Simoncelli"),
        ("lzatterin@mare-a.com",   "Ludovico Zatterin"),
    ];

    /// <summary>Ruoli candidati per il permesso dei referti esterni (vedi <see cref="PersoneRefertiEsterni"/>).</summary>
    public static readonly string[] RuoliRefertiEsterni =
        [Core.Costanti.Ruoli.Responsabile, Core.Costanti.Ruoli.Tecnico, Core.Costanti.Ruoli.Qualita];

    public static readonly (string Email, string Nome)[] PersoneAmministrazioneContabile =
    [
        ("info@mare-a.com",       "Silvia Migani"),
        ("segreteria@mare-a.com", "Federica Volponi"),
    ];

    public static readonly (string Email, string Nome)[] PersoneDirezione =
    [
        ("mmaffei@mare-a.com",     "Mirko Maffei"),
        ("ggiulini@mare-a.com",    "Giuliana Giulini"),
        ("msertori@mare-a.com",    "Marco Sertori"),
        ("dvaccarini@mare-a.com",  "Daniele Vaccarini"),
        ("sscaramucci@mare-a.com", "Stefano Scaramucci"),
        ("dbertozzi@mare-a.com",   "Davide Bertozzi"),
    ];

    /// <summary>Assegnazioni iniziali per e-mail (account Microsoft con cui si entra), con eventuale nota.</summary>
    public static readonly (string Email, string Nome, string[] Ruoli, string? Note)[] Persone =
    [
        ("mmaffei@mare-a.com",       "Mirko Maffei",        [Core.Costanti.Ruoli.Amministratore], null),
        ("dbertozzi@mare-a.com",     "Davide Bertozzi",     [Core.Costanti.Ruoli.Responsabile], null),
        ("qualita@mare-a.com",       "Maura Pasini",        [Core.Costanti.Ruoli.ResponsabileQualita], "Casella qualita@ usata da Maura Pasini"),
        ("gsimoncelli@mare-a.com",   "Giulia Simoncelli",   [Core.Costanti.Ruoli.Qualita], null),
        ("cprioli@mare-a.com",       "Chiara Prioli",       [Core.Costanti.Ruoli.Tecnico], null),
        ("stafflab@mare-a.com",      "Staff laboratorio",   [Core.Costanti.Ruoli.Tecnico], "Casella condivisa: Angelica Teodorani e Giulia Simoncelli L"),
        ("campionamento@mare-a.com", "Matteo Buscaglia",    [Core.Costanti.Ruoli.Campionatore], "Casella campionamento@ usata da Matteo Buscaglia"),
        ("agiusti@mare-a.com",       "Asia Giusti",         [Core.Costanti.Ruoli.Campionatore], null),
        ("info@mare-a.com",          "Silvia Migani",       [Core.Costanti.Ruoli.Accettazione], "Casella info@ usata da Silvia Migani"),
        ("segreteria@mare-a.com",    "Federica Volponi",    [Core.Costanti.Ruoli.Accettazione], "Casella segreteria@ usata da Federica Volponi"),
        ("lzatterin@mare-a.com",     "Ludovico Zatterin",   [Core.Costanti.Ruoli.Commerciale], null),
        ("commerciale@mare-a.com",   "Andrea Carloni",      [Core.Costanti.Ruoli.Commerciale], "Casella commerciale@ usata da Andrea Carloni"),
        ("smussoni@mare-a.com",      "Sabrina Mussoni",     [Core.Costanti.Ruoli.Consulente], null),
        ("vdeangelis@mare-a.com",    "Valerio De Angelis",  [Core.Costanti.Ruoli.Consulente], null),
        ("lbonci@mare-a.com",        "Laura Bonci",         [Core.Costanti.Ruoli.Consulente], null),
        ("mbacchiani@mare-a.com",    "Matteo Bacchiani",    [Core.Costanti.Ruoli.Consulente], null),
        ("msertori@mare-a.com",      "Marco Sertori",       [Core.Costanti.Ruoli.Consulente, Core.Costanti.Ruoli.Socio], null),
        ("sscaramucci@mare-a.com",   "Stefano Scaramucci",  [Core.Costanti.Ruoli.Consulente, Core.Costanti.Ruoli.Socio], null),
        ("dvaccarini@mare-a.com",    "Daniele Vaccarini",   [Core.Costanti.Ruoli.Consulente, Core.Costanti.Ruoli.Socio], null),
        ("epivetta@mare-a.com",      "Elena Pivetta",       [Core.Costanti.Ruoli.Consulente], null),
        ("ggiulini@mare-a.com",      "Giuliana Giulini",    [Core.Costanti.Ruoli.Consulente, Core.Costanti.Ruoli.Socio], null),
        ("lara.e@mare-a.com",        "Lara Ergascov",       [Core.Costanti.Ruoli.Consulente], null),
        ("stamburini@mare-a.com",    "Selene Tamburini",    [Core.Costanti.Ruoli.Consulente], null),
        ("gremedia@mare-a.com",      "Gianluca Remedia",    [Core.Costanti.Ruoli.Consulente], null),
    ];
}
