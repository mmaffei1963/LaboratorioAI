using LaboratorioAI.Core.Qualita;

namespace LaboratorioAI.Core.Entita;

// Matrice dei rischi per metodo (05/12/2026), schema «qualita». Definizione: claude/definizione-qualita-matrice-rischi.md
// Sostituisce il file Excel Mod. Q03_A. Nessuna cancellazione fisica: le righe si disattivano o le revisioni si annullano.

/// <summary>Scheda della matrice: un parametro/metodo accreditato (un foglio del vecchio file Excel).</summary>
public class SchedaRischioMetodo
{
    public int IdSchedaRischioMetodo { get; set; }
    /// <summary>Nome del foglio Excel da cui è stata importata (chiave per i reimport), es. «LEGIONELLA (ACQUA)».</summary>
    public string Codice { get; set; } = "";
    public string Nome { get; set; } = "";
    /// <summary>Parametro e norma, es. «Legionella spp - ISO 11731:2017».</summary>
    public string Metodo { get; set; } = "";
    public string? Matrice { get; set; }
    public string? Reparto { get; set; }
    public string? Settore { get; set; }
    /// <summary>Metodo qualitativo (presenza/assenza): al posto delle prove in doppio si valutano i campioni contaminati.</summary>
    public bool Qualitativo { get; set; }
    public int Ordine { get; set; }
    public bool Attiva { get; set; } = true;
    public DateTime DataCreazione { get; set; }
    public DateTime DataUltimaModifica { get; set; }
    public List<SchedaRischioMetodoArcLab> MetodiArcLab { get; set; } = new();
}

/// <summary>Metodo di ArcLab collegato a una scheda (più revisioni dello stesso metodo). Usato per i conteggi (fase 2).</summary>
public class SchedaRischioMetodoArcLab
{
    public int IdSchedaRischioMetodoArcLab { get; set; }
    public int IdSchedaRischioMetodo { get; set; }
    public int IdMetodoArcLab { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataCreazione { get; set; }
}

/// <summary>Revisione della matrice (un riesame). Bozza → Approvata; l'approvata non si modifica più.</summary>
public class RevisioneMatriceRischi
{
    public int IdRevisioneMatriceRischi { get; set; }
    public string Titolo { get; set; } = "";
    /// <summary>Data del riesame (giorno, senza ora).</summary>
    public DateTime DataRiesame { get; set; }
    public StatoRevisioneMatrice Stato { get; set; }
    /// <summary>Caricata dal vecchio file Excel.</summary>
    public bool Importata { get; set; }
    public DateTime? DataApprovazione { get; set; }
    public string? ApprovataDa { get; set; }
    public string? CreataDa { get; set; }
    public string? Note { get; set; }
    public DateTime DataCreazione { get; set; }
    public DateTime DataUltimaModifica { get; set; }
}

/// <summary>Una riga di rischio di una scheda in una revisione.</summary>
public class VoceMatriceRischi
{
    public int IdVoceMatriceRischi { get; set; }
    public int IdRevisioneMatriceRischi { get; set; }
    public int IdSchedaRischioMetodo { get; set; }
    public AspettoRischio Aspetto { get; set; }
    public int Ordine { get; set; }
    /// <summary>Falso = rischio, vero = opportunità.</summary>
    public bool Opportunita { get; set; }
    /// <summary>Dimensioni del contesto (Aziendale, Normativo…) con le eventuali note.</summary>
    public string? Contesto { get; set; }
    /// <summary>Descrizione del rischio/opportunità (scostamento).</summary>
    public string? DescrizioneRischio { get; set; }
    /// <summary>Dettaglio scostamento calcolato da LabAI (fase 2).</summary>
    public string? DettaglioProposto { get; set; }
    public string? Dettaglio { get; set; }
    /// <summary>Probabilità proposta dai dati (fase 2).</summary>
    public int? ProbabilitaProposta { get; set; }
    /// <summary>0 = non applicabile, 1–3.</summary>
    public int Probabilita { get; set; }
    /// <summary>1–3.</summary>
    public int Gravita { get; set; }
    public string? Azioni { get; set; }
    /// <summary>Numeri usati per il dettaglio proposto (fase 2).</summary>
    public string? DatiCalcolatiJson { get; set; }
    public string? ModificataDa { get; set; }
    public DateTime DataUltimaModifica { get; set; }
}

/// <summary>Attribuzione dell'area di competenza PT, NC da clienti e valutazione complessiva di una scheda in una revisione.</summary>
public class ValutazioneSchedaRischio
{
    public int IdValutazioneSchedaRischio { get; set; }
    public int IdRevisioneMatriceRischi { get; set; }
    public int IdSchedaRischioMetodo { get; set; }
    public string? Riferibilita { get; set; }
    public string? Stabilita { get; set; }
    public string? RichiesteClienti { get; set; }
    public string? DisponibilitaPt { get; set; }
    public string? IdoneitaPt { get; set; }
    public string? Documentazione { get; set; }
    public string? Decisione { get; set; }
    public int? NumeroAreaCompetenza { get; set; }
    /// <summary>NC da clienti nell'anno (registrate su carta), inserite a mano. Predefinito 0.</summary>
    public int NcClienti { get; set; }
    public string? ValutazioneComplessiva { get; set; }
    public string? ModificataDa { get; set; }
    public DateTime DataUltimaModifica { get; set; }
}

/// <summary>Indicazione che deve comparire sul rapporto di prova per la scheda, in una revisione.</summary>
public class DicituraRdpScheda
{
    public int IdDicituraRdpScheda { get; set; }
    public int IdRevisioneMatriceRischi { get; set; }
    public int IdSchedaRischioMetodo { get; set; }
    public int Ordine { get; set; }
    public string Testo { get; set; } = "";
    public bool Verificata { get; set; }
    public bool Attiva { get; set; } = true;
}

/// <summary>Area di competenza per la partecipazione ai PT (ex foglio PIANIFICAZIONE).</summary>
public class AreaCompetenzaPt
{
    public int IdAreaCompetenzaPt { get; set; }
    public int Numero { get; set; }
    public string Procedimento { get; set; } = "";
    /// <summary>Metodi dell'area, uno per riga.</summary>
    public string? Metodi { get; set; }
    public string? Frequenza { get; set; }
    public string? Note { get; set; }
    public bool Attiva { get; set; } = true;
    public DateTime DataCreazione { get; set; }
    public DateTime DataUltimaModifica { get; set; }
}
