namespace LaboratorioAI.Core.Entita;

// 20/12/2026 (Mirko): «Pubblicazione nel portale». Definizione: docs/definizioni/definizione-pubblicazione-portale.md.

/// <summary>Stato di una sezione del portale clienti.</summary>
public enum StatoSezionePortale
{
    /// <summary>Non compare nel menu; gli indirizzi rispondono «non disponibile».</summary>
    Spenta = 0,
    /// <summary>Solo per i clienti dell'elenco di prova.</summary>
    Prova = 1,
    /// <summary>Accesa per tutti i clienti.</summary>
    Tutti = 2
}

/// <summary>Una sezione del portale (campioni, offerte, ordini, documenti, condizioni) e il suo stato. Tabella portale.SezioniPortale.</summary>
public class SezionePortale
{
    public int IdSezionePortale { get; set; }
    /// <summary>Codice fisso (vedi <c>SezioniPortale</c> in Core/PubblicazionePortale).</summary>
    public string Codice { get; set; } = "";
    public StatoSezionePortale Stato { get; set; } = StatoSezionePortale.Tutti;
    /// <summary>Solo per la sezione «ordini»: vero = ogni Ordine compare al cliente solo dopo «Pubblica».</summary>
    public bool OrdiniManuali { get; set; }
    public string? ModificatoDa { get; set; }
    public DateTime? DataModifica { get; set; }

    public List<ClientePortaleProva> ClientiProva { get; set; } = new();
}

/// <summary>Cliente dell'elenco di prova di una sezione. Tolto = Attivo falso (resta nello storico). Tabella portale.ClientiProvaPortale.</summary>
public class ClientePortaleProva
{
    public int IdClienteProvaPortale { get; set; }
    public int IdSezionePortale { get; set; }
    public int IdClienteArcLab { get; set; }
    /// <summary>Copia della ragione sociale al momento dell'aggiunta, per l'elenco.</summary>
    public string RagioneSociale { get; set; } = "";
    public bool Attivo { get; set; } = true;
    public string? AggiuntoDa { get; set; }
    public DateTime DataAggiunta { get; set; }
    public string? RimossoDa { get; set; }
    public DateTime? DataRimozione { get; set; }

    public SezionePortale? Sezione { get; set; }
}

/// <summary>
/// Una versione pubblicata dell'Ordine di accettazione di un lotto (modo manuale). Il PDF è fisso: salvato su disco al
/// momento di «Pubblica» (percorso e impronta qui). La versione corrente è quella con il numero più alto; il cliente la
/// vede se non è ritirata. Ripubblicare = nuova versione, le precedenti restano. Tabella portale.PubblicazioniOrdini.
/// </summary>
public class PubblicazioneOrdinePortale
{
    public int IdPubblicazioneOrdine { get; set; }
    public int IdLotto { get; set; }
    public int Versione { get; set; }
    public string CodLotto { get; set; } = "";
    public int? IdClienteArcLab { get; set; }
    public string? Cliente { get; set; }
    public DateTime? DataRicezione { get; set; }
    public int NumeroCampioni { get; set; }
    /// <summary>Impronta SHA-256 dei dati del lotto letti da ArcLab al momento della pubblicazione (per «modificato dopo»).</summary>
    public string ImprontaDati { get; set; } = "";
    /// <summary>SHA-256 del PDF salvato.</summary>
    public string HashPdf { get; set; } = "";
    public string PercorsoFile { get; set; } = "";
    public string NomeFile { get; set; } = "";
    public string? PubblicatoDa { get; set; }
    public DateTime DataPubblicazione { get; set; }
    public bool Ritirato { get; set; }
    public string? RitiratoDa { get; set; }
    public DateTime? DataRitiro { get; set; }
    public string? MotivoRitiro { get; set; }
}
