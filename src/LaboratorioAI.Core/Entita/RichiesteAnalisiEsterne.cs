namespace LaboratorioAI.Core.Entita;

// Richieste di analisi ai laboratori esterni (02/12/2026, richiesta di Ludo): quando servono analisi nuove a un
// laboratorio esterno (es. CSA) la «richiesta analisi lab ext» di ArcLab non basta, perché i parametri non sono ancora
// in commessa. Da qui escono la richiesta per il laboratorio (PDF, anche per e-mail) e la richiesta di inserimento
// commessa per Bertozzi. ArcLab si legge soltanto.

public enum StatoRichiestaAnalisiEsterna
{
    Bozza = 0,
    Inviata = 1,
    CommessaInserita = 2,
    Annullata = 3
}

/// <summary>Richiesta di esecuzione analisi a un laboratorio esterno.</summary>
public class RichiestaAnalisiEsterna
{
    public int IdRichiestaAnalisiEsterna { get; set; }
    public int Anno { get; set; }
    /// <summary>Numero progressivo nell'anno, assegnato alla creazione.</summary>
    public int Numero { get; set; }
    public DateTime DataRichiesta { get; set; }
    /// <summary>LabEsterno.IdLabEsterno in ArcLab (sola lettura, nessuna vera FK).</summary>
    public int IdLabEsternoArcLab { get; set; }
    public string NomeLaboratorio { get; set; } = "";
    /// <summary>Indirizzo del laboratorio per l'intestazione «Spettabile» (si ripropone quello dell'ultima richiesta).</summary>
    public string? IndirizzoLaboratorio { get; set; }
    /// <summary>Riferimento all'offerta del laboratorio esterno (numero e data).</summary>
    public string? OffertaLaboratorio { get; set; }
    public int GiorniConsegna { get; set; } = 10;
    /// <summary>Dove il laboratorio deve mandare i risultati.</summary>
    public string? EmailRisultati { get; set; }
    /// <summary>Se falso, il cliente non compare nella richiesta per il laboratorio (resta in quella per la commessa).</summary>
    public bool MostraCliente { get; set; } = true;
    public int? IdClienteArcLab { get; set; }
    public string? Cliente { get; set; }
    public string? Insediamento { get; set; }
    public string? IndirizzoInsediamento { get; set; }
    /// <summary>Note per il laboratorio esterno (compaiono nella sua richiesta).</summary>
    public string? Note { get; set; }
    /// <summary>Note per chi inserisce la commessa (prezzo al cliente, controllo da creare...).</summary>
    public string? NoteCommessa { get; set; }
    public StatoRichiestaAnalisiEsterna Stato { get; set; } = StatoRichiestaAnalisiEsterna.Bozza;
    public DateTime? DataInvioLaboratorio { get; set; }
    public string? DestinatariLaboratorio { get; set; }
    public DateTime? DataInvioCommessa { get; set; }
    public DateTime? DataCommessaInserita { get; set; }
    public string? NomeCommessaInserita { get; set; }
    public DateTime DataCreazione { get; set; }
    public DateTime DataUltimaModifica { get; set; }
    public int? IdUtente { get; set; }
    public string? NomeUtente { get; set; }
    public List<ParametroRichiestaAnalisiEsterna> Parametri { get; set; } = new();
    public List<CampioneRichiestaAnalisiEsterna> Campioni { get; set; } = new();

    public string NumeroCompleto => $"{Numero}/{Anno}";
}

/// <summary>Parametro richiesto: dal catalogo metodi di ArcLab o scritto liberamente.</summary>
public class ParametroRichiestaAnalisiEsterna
{
    public int IdParametroRichiestaAnalisiEsterna { get; set; }
    public int IdRichiestaAnalisiEsterna { get; set; }
    public int Ordine { get; set; }
    /// <summary>Metodo.IdMetodo in ArcLab se scelto dal catalogo; vuoto se scritto liberamente.</summary>
    public int? IdMetodoArcLab { get; set; }
    public string Parametro { get; set; } = "";
    public string? Metodo { get; set; }
    public string? Note { get; set; }
}

/// <summary>Nostro riferimento: campione (lotto/campione) e denominazione.</summary>
public class CampioneRichiestaAnalisiEsterna
{
    public int IdCampioneRichiestaAnalisiEsterna { get; set; }
    public int IdRichiestaAnalisiEsterna { get; set; }
    public int Ordine { get; set; }
    public int? IdCampioneArcLab { get; set; }
    /// <summary>Lotto/campione, es. «10834/01».</summary>
    public string? Protocollo { get; set; }
    public string Denominazione { get; set; } = "";
    public DateTime? DataRicevimento { get; set; }
}
