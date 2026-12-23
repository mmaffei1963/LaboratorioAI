namespace LaboratorioAI.Core.Entita;

// 22/12/2026 — Clienti per servizio → «Programma attività» (richiesta di Lara Ergascov con Laura Bonci, approvata da Mirko;
// docs/definizioni/definizione-clienti-per-servizio.md §11). Schema «clienti». ArcLab resta in sola lettura: gli Id sono
// solo riferimenti. Nessuna cancellazione: le attività si annullano, i contatti si disattivano.

/// <summary>
/// Copia di lavoro dei cicli annuali (tabella ArcLab Prestazioni) delle commesse di consulenza (5) e formazione (4):
/// i cicli aperti e quelli iniziati negli ultimi 3 anni. Riscritta ogni notte. Data prevista = inizio del ciclo + durata
/// della commessa (come lo scadenzario Access).
/// </summary>
public class PrestazioneServizioArcLab
{
    public int IdPrestazioneServizioArcLab { get; set; }
    public int IdPrestazione { get; set; }
    public int IdCommessa { get; set; }
    public int IdInsediamento { get; set; }
    public int IdTipoCommessa { get; set; }
    public int? IdTipoIncarico { get; set; }
    public string? DescrizioneIncarico { get; set; }
    public DateTime DataInizio { get; set; }
    /// <summary>Chiusura del ciclo in ArcLab (fa partire la fatturazione).</summary>
    public DateTime? DataFine { get; set; }
    public DateTime? DataFattura { get; set; }
    /// <summary>commessa.Durata in giorni (di solito 365).</summary>
    public int? DurataCommessa { get; set; }
    public DateTime DataPrevista { get; set; }
    public int? IdOrganicoResponsabile { get; set; }
    public string? Responsabile { get; set; }
    /// <summary>Codice della commessa AZW del responsabile (Organico.Commessa), per collegarlo al consulente.</summary>
    public string? CommessaResponsabile { get; set; }
    public bool CommessaChiusa { get; set; }
    public DateTime? ScadenzaCommessa { get; set; }
    /// <summary>23/12/2026: Prestazioni.DurataPres = numero di TAMPONI compresi nel ciclo (non i sopralluoghi). Solo da mostrare.</summary>
    public int? TamponiCompresi { get; set; }
    public DateTime DataLettura { get; set; }
}

/// <summary>Attività del programma di un cliente per un servizio e un anno (sopralluogo, riunione periodica, prova di evacuazione…).</summary>
public class AttivitaProgramma
{
    public int IdAttivitaProgramma { get; set; }
    public int IdClienteArcLab { get; set; }
    /// <summary>Sede ArcLab della riga. 23/12/2026 (lavoro per sede): obbligatoria, 0 = «sede non indicata».</summary>
    public int IdInsediamento { get; set; }
    public string Macrocategoria { get; set; } = "";
    public int Anno { get; set; }
    /// <summary>Commessa ArcLab collegata (facoltativa).</summary>
    public int? IdCommessaArcLab { get; set; }
    public byte Tipo { get; set; }
    public string? Descrizione { get; set; }
    public byte? MesePrevisto { get; set; }
    /// <summary>0 da fare, 1 svolta, 2 annullata.</summary>
    public byte Stato { get; set; }
    public DateTime? DataSvolta { get; set; }
    public string? ConsulenteSvolta { get; set; }
    public string? Note { get; set; }
    /// <summary>Automatica («Crea il programma dell'anno»), Copia (dall'anno prima) o Manuale.</summary>
    public string Origine { get; set; } = "Manuale";
    public DateTime DataCreazione { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteCreazione { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }
}

/// <summary>Cosa prevede il contratto di una sede per un servizio: sopralluoghi all'anno, riunione periodica, prova di evacuazione.
/// 23/12/2026 (lavoro per sede, Lara Ergascov con Laura Bonci, approvato da Mirko): per sede (0 = «sede non indicata»),
/// con il consulente di riferimento scelto a mano.</summary>
public class ImpostazioniServizioSede
{
    public int IdImpostazioniServizioSede { get; set; }
    public int IdClienteArcLab { get; set; }
    /// <summary>Sede ArcLab; 0 = «sede non indicata» (servizio che risulta solo da AZW su un cliente con più sedi).</summary>
    public int IdInsediamento { get; set; }
    public string Macrocategoria { get; set; } = "";
    /// <summary>Codice della commessa AZW del consulente di riferimento (es. LARA). Vuoto = automatico (responsabile ArcLab, poi AZW).</summary>
    public string? CodiceConsulenteRiferimento { get; set; }
    public byte? SopralluoghiAnno { get; set; }
    public bool RiunioneInContratto { get; set; }
    public bool ProvaEvacuazioneInContratto { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }
}

/// <summary>Dati di una sede scritti in LaboratorioAI (per ora il numero dei lavoratori). 23/12/2026: per sede (0 = «sede non indicata»).</summary>
public class DatiSede
{
    public int IdDatiSede { get; set; }
    public int IdClienteArcLab { get; set; }
    public int IdInsediamento { get; set; }
    public int? NumeroLavoratori { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }
}

/// <summary>Contatto del cliente scritto in LaboratorioAI (datore di lavoro, RLS, referente…). Mai all'AI.</summary>
public class ContattoCliente
{
    public int IdContattoCliente { get; set; }
    public int IdClienteArcLab { get; set; }
    /// <summary>Sede (facoltativa): vuota = vale per tutte le sedi del cliente (es. il titolare).</summary>
    public int? IdInsediamento { get; set; }
    public string Nome { get; set; } = "";
    public string Ruolo { get; set; } = "";
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? Note { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }
}
