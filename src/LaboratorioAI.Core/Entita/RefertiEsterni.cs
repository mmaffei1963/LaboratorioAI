namespace LaboratorioAI.Core.Entita;

// Referti dei laboratori esterni (29/12/2026, tappa 1; definizione docs/definizioni/referti-laboratori-esterni.md).
// Le email dei laboratori arrivano in una casella condivisa (Microsoft Graph) o, in sviluppo, da una cartella di file
// .eml/.msg. Ogni email letta è un MessaggioPosta; ogni PDF allegato è un RefertoEsterno; gli abbinamenti ai campioni
// ArcLab sono AbbinamentoReferto. Nessuna cancellazione: si annulla con motivo.

/// <summary>Da dove è stata letta l'email.</summary>
public enum OrigineMessaggioPosta
{
    Casella = 1,     // casella condivisa via Microsoft Graph
    Cartella = 2,    // cartella di file .eml/.msg (solo sviluppo)
    Caricamento = 3  // caricata a mano dalla pagina
}

/// <summary>Esito della lettura di un'email.</summary>
public enum EsitoMessaggioPosta
{
    /// <summary>Almeno un PDF salvato come referto.</summary>
    ConReferti = 1,
    /// <summary>Mittente di un laboratorio, ma nessun PDF allegato (offerte, fatture, solleciti…).</summary>
    SenzaPdf = 2,
    /// <summary>Il dominio del mittente non è nell'elenco di nessun laboratorio: si rielabora dopo averlo aggiunto.</summary>
    MittenteNonRiconosciuto = 3,
    /// <summary>Email non leggibile o allegato rovinato.</summary>
    Errore = 4
}

/// <summary>Stato di un referto esterno.</summary>
public enum StatoRefertoEsterno
{
    DaAbbinare = 1,
    Abbinato = 2,
    DaConfermare = 3,
    Sostituito = 4,
    Duplicato = 5,
    NonReferto = 6,
    Annullato = 7
}

/// <summary>Un'email letta dalla casella dei laboratori esterni (o da una cartella / caricata a mano).</summary>
public class MessaggioPosta
{
    public int IdMessaggioPosta { get; set; }
    public OrigineMessaggioPosta Origine { get; set; }
    /// <summary>Identificativo del messaggio in Microsoft Graph (vuoto per cartella e caricamento).</summary>
    public string? IdGraph { get; set; }
    /// <summary>Message-ID dell'email: unico, serve a non leggere due volte la stessa email.</summary>
    public string InternetMessageId { get; set; } = "";
    public string Mittente { get; set; } = "";
    public string DominioMittente { get; set; } = "";
    public string? Oggetto { get; set; }
    /// <summary>Data dell'email (UTC).</summary>
    public DateTime DataRicezione { get; set; }
    /// <summary>Quando LaboratorioAI l'ha letta (UTC).</summary>
    public DateTime DataLettura { get; set; }
    /// <summary>LabEsterno.IdLabEsterno di ArcLab riconosciuto dal mittente (sola lettura, nessuna vera FK).</summary>
    public int? IdLabEsternoArcLab { get; set; }
    public string? NomeLaboratorio { get; set; }
    public EsitoMessaggioPosta Esito { get; set; }
    public string? Messaggio { get; set; }
    /// <summary>Nome del file di origine (cartella o caricamento).</summary>
    public string? NomeFileOrigine { get; set; }
    /// <summary>Copia dell'email salvata nell'archivio (percorso completo).</summary>
    public string? PercorsoEmail { get; set; }
    /// <summary>SHA-256 dell'email salvata (64 caratteri esadecimali maiuscoli).</summary>
    public string ImprontaEmail { get; set; } = "";
    public int? IdUtente { get; set; }

    public List<RefertoEsterno> Referti { get; set; } = new();
}

/// <summary>Un PDF ricevuto da un laboratorio esterno.</summary>
public class RefertoEsterno
{
    public int IdRefertoEsterno { get; set; }
    public int IdMessaggioPosta { get; set; }
    public MessaggioPosta? Messaggio { get; set; }
    public int? IdLabEsternoArcLab { get; set; }
    public string? NomeLaboratorio { get; set; }
    /// <summary>Numero del rapporto di prova del laboratorio (letto dalle regole del laboratorio, tappa 2).</summary>
    public string? NumeroRapporto { get; set; }
    public DateTime? DataEmissione { get; set; }
    /// <summary>Data di arrivo = data dell'email (UTC).</summary>
    public DateTime DataArrivo { get; set; }
    /// <summary>Nome dell'allegato com'era nell'email.</summary>
    public string NomeFile { get; set; } = "";
    /// <summary>PDF salvato nell'archivio (percorso completo). Per i duplicati è quello dell'originale.</summary>
    public string? PercorsoFile { get; set; }
    public long Dimensione { get; set; }
    /// <summary>SHA-256 del PDF (64 caratteri esadecimali maiuscoli).</summary>
    public string ImprontaSha256 { get; set; } = "";
    /// <summary>L'allegato era firmato digitalmente (.p7m): il PDF è stato estratto dalla busta.</summary>
    public bool FirmatoP7m { get; set; }
    public StatoRefertoEsterno Stato { get; set; } = StatoRefertoEsterno.DaAbbinare;
    /// <summary>Per le revisioni: il referto che questo sostituisce.</summary>
    public int? IdRefertoSostituito { get; set; }
    /// <summary>Per i duplicati: il referto già arrivato con lo stesso PDF.</summary>
    public int? IdRefertoOriginale { get; set; }
    /// <summary>Regola di lettura usata (laboratorio e versione), tappa 2.</summary>
    public string? RegolaUsata { get; set; }
    public string? Note { get; set; }

    public bool Annullato { get; set; }
    public DateTime? DataAnnullamento { get; set; }
    public int? IdUtenteAnnullamento { get; set; }
    public string? NomeUtenteAnnullamento { get; set; }
    public string? MotivoAnnullamento { get; set; }

    public List<AbbinamentoReferto> Abbinamenti { get; set; } = new();
}

/// <summary>Collegamento di un referto a un campione ArcLab (un referto può riguardare più campioni).</summary>
public class AbbinamentoReferto
{
    public int IdAbbinamentoReferto { get; set; }
    public int IdRefertoEsterno { get; set; }
    public RefertoEsterno? Referto { get; set; }
    /// <summary>Campione.IdCampione di ArcLab (sola lettura, nessuna vera FK).</summary>
    public int IdCampioneArcLab { get; set; }
    /// <summary>Numero MARE.A del campione, es. 9535/03.</summary>
    public string NumeroCampione { get; set; } = "";
    /// <summary>Invio registrato nella pagina degli invii, se c'è.</summary>
    public int? IdInvioLaboratorioEsterno { get; set; }
    /// <summary>true = fatto a mano da un collega; false = automatico.</summary>
    public bool Manuale { get; set; }
    /// <summary>true = certo (numero nel campo giusto del PDF); false = probabile, da confermare.</summary>
    public bool Certo { get; set; }
    /// <summary>Dove è stato trovato il numero: «Pdf», «Oggetto», «Testo» o «Manuale».</summary>
    public string DoveTrovato { get; set; } = "";
    public DateTime DataAbbinamento { get; set; }
    public int? IdUtente { get; set; }
    public string? NomeUtente { get; set; }

    public bool Annullato { get; set; }
    public DateTime? DataAnnullamento { get; set; }
    public int? IdUtenteAnnullamento { get; set; }
    public string? NomeUtenteAnnullamento { get; set; }
    public string? MotivoAnnullamento { get; set; }
}

/// <summary>Stato della lettura di una casella (o cartella): segnalibro di Graph, ultima lettura, ultimo errore.</summary>
public class LetturaCasella
{
    public int IdLetturaCasella { get; set; }
    /// <summary>Indirizzo della casella, oppure «cartella:» + percorso in sviluppo.</summary>
    public string Casella { get; set; } = "";
    /// <summary>Segnalibro delta di Microsoft Graph (tappa 4).</summary>
    public string? SegnalibroDelta { get; set; }
    public DateTime? DataUltimaLettura { get; set; }
    public int MessaggiUltimaLettura { get; set; }
    public DateTime? DataUltimoErrore { get; set; }
    public string? UltimoErrore { get; set; }
}
