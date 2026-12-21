namespace LaboratorioAI.Core.Entita;

// 21/12/2026 (Mirko): quota esterna dei controlli ArcLab e abbinamento laboratori esterni ↔ fornitori AZW,
// per la pagina «Analisi interne ed esterne: valori reali». Definizione: docs/definizioni/definizione-analisi-interne-esterne.md

/// <summary>Da dove viene una quota esterna.</summary>
public enum OrigineQuotaEsterna : byte
{
    /// <summary>Calcolata ogni notte dai prezzi di listino dei metodi del controllo.</summary>
    Calcolata = 1,
    /// <summary>Correzione a mano (con motivo); decade quando cambiano i metodi del controllo.</summary>
    Manuale = 2
}

/// <summary>
/// Quota esterna di un controllo ArcLab in un periodo di validità (schema dir).
/// Una riga nuova solo quando la quota cambia; la riga precedente si chiude (ValidaAl). Nessuna cancellazione.
/// </summary>
public class QuotaEsternaControllo
{
    public int IdQuotaEsternaControllo { get; set; }
    /// <summary>Controllo.IdControllo di ArcLab.</summary>
    public int IdControlloArcLab { get; set; }
    /// <summary>Nome del controllo (copia da ArcLab, solo per mostrarlo).</summary>
    public string NomeControllo { get; set; } = "";
    /// <summary>Primo giorno di validità (date).</summary>
    public DateTime ValidaDal { get; set; }
    /// <summary>Ultimo giorno di validità (date); vuoto = in vigore.</summary>
    public DateTime? ValidaAl { get; set; }
    /// <summary>Quota esterna da 0 a 1 (somma delle quote dei laboratori).</summary>
    public decimal QuotaEsterna { get; set; }
    /// <summary>Quota calcolata dai metodi quando la riga è nata (per le correzioni: quanto sarebbe senza correzione).</summary>
    public decimal QuotaCalcolata { get; set; }
    /// <summary>Somma dei prezzi di listino dei metodi: serve da peso quando una fattura cita più controlli.</summary>
    public decimal PrezzoListino { get; set; }
    public int NumeroMetodi { get; set; }
    public int MetodiSenzaPrezzo { get; set; }
    /// <summary>Impronta dei metodi e dei loro laboratori: se cambia, la correzione manuale decade.</summary>
    public string ImprontaMetodi { get; set; } = "";
    public OrigineQuotaEsterna Origine { get; set; } = OrigineQuotaEsterna.Calcolata;
    /// <summary>Motivo della correzione manuale.</summary>
    public string? Motivo { get; set; }
    /// <summary>Correzione manuale chiusa perché sono cambiati i metodi del controllo (avviso nella pagina).</summary>
    public bool Decaduta { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }

    public List<QuotaEsternaControlloLab> Laboratori { get; set; } = [];
}

/// <summary>Parte della quota esterna che va a un laboratorio esterno (LabEsterno di ArcLab).</summary>
public class QuotaEsternaControlloLab
{
    public int IdQuotaEsternaControlloLab { get; set; }
    public int IdQuotaEsternaControllo { get; set; }
    public int IdLabEsternoArcLab { get; set; }
    public string NomeLaboratorio { get; set; } = "";
    /// <summary>Quota da 0 a 1 sul totale del controllo.</summary>
    public decimal Quota { get; set; }
}

/// <summary>
/// Abbinamento tra un laboratorio esterno di ArcLab e un fornitore AZW (le cui fatture vanno nella voce EST).
/// Più righe possono legare lo stesso laboratorio a più fornitori e viceversa: nella pagina diventano un solo gruppo.
/// Il laboratorio può mancare (fornitore che non è in ArcLab). Non si cancella: si disattiva.
/// </summary>
public class LaboratorioEsternoFornitore
{
    public int IdLaboratorioEsternoFornitore { get; set; }
    /// <summary>LabEsterno.IdLabEsterno di ArcLab; vuoto = fornitore senza laboratorio in ArcLab.</summary>
    public int? IdLabEsternoArcLab { get; set; }
    public string? NomeLaboratorio { get; set; }
    /// <summary>Codice del fornitore in AZW (CodiceControparte delle registrazioni EST).</summary>
    public string CodiceFornitoreAzw { get; set; } = "";
    public string NomeFornitore { get; set; } = "";
    /// <summary>Abbinamento proposto in automatico che qualcuno deve controllare.</summary>
    public bool DaVerificare { get; set; }
    /// <summary>
    /// 21/12/2026: voci AZW (separate da «;») il cui ricavo va tutto a questo laboratorio, esterno al 100%,
    /// senza guardare i certificati (es. AND analisi droghe → Omega, che non è in ArcLab).
    /// </summary>
    public string? VociAzw { get; set; }
    public string? Note { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }
}
