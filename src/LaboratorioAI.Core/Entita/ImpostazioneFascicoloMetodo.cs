namespace LaboratorioAI.Core.Entita;

/// <summary>
/// Fascicoli metodo in serie (08/12/2026, docs/definizioni/definizione-qualita-fascicoli-in-serie.md): impostazioni ricordate
/// per un metodo accreditato (revisioni unite con MotorePt.ChiaveMetodo). Per ogni sezione si ricorda un numero di anni fino
/// a oggi (4/6/8/10) oppure le date scritte a mano; tutto vuoto = periodo predefinito. Si salva con «Ricorda queste
/// impostazioni» (permesso qualita.gestisci). Nessuna cancellazione: una riga si aggiorna e basta.
/// </summary>
public class ImpostazioneFascicoloMetodo
{
    public int IdImpostazioneFascicoloMetodo { get; set; }

    /// <summary>Chiave del metodo «parametro|riferimento» (MotorePt.ChiaveMetodo).</summary>
    public string ChiaveMetodo { get; set; } = "";

    /// <summary>Metodo spuntato per la generazione in serie.</summary>
    public bool Scelto { get; set; }

    /// <summary>PT: anni fino a oggi (vuoto = predefinito o date a mano).</summary>
    public int? PtAnni { get; set; }
    /// <summary>PT: data di inizio scritta a mano.</summary>
    public DateTime? PtDal { get; set; }
    /// <summary>PT: data di fine scritta a mano.</summary>
    public DateTime? PtAl { get; set; }

    /// <summary>Prove in doppio: anni fino a oggi.</summary>
    public int? DoppiAnni { get; set; }
    /// <summary>Prove in doppio: data di inizio scritta a mano.</summary>
    public DateTime? DoppiDal { get; set; }
    /// <summary>Prove in doppio: data di fine scritta a mano.</summary>
    public DateTime? DoppiAl { get; set; }

    /// <summary>χ² diluizioni: anni fino a oggi.</summary>
    public int? DiluizioniAnni { get; set; }
    /// <summary>χ² diluizioni: data di inizio scritta a mano.</summary>
    public DateTime? DiluizioniDal { get; set; }
    /// <summary>χ² diluizioni: data di fine scritta a mano.</summary>
    public DateTime? DiluizioniAl { get; set; }

    /// <summary>Ultima modifica (UTC).</summary>
    public DateTime DataModificaUtc { get; set; }
    /// <summary>Chi ha salvato l'ultima volta.</summary>
    public string? ModificatoDa { get; set; }
}
