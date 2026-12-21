namespace LaboratorioAI.Core.Entita;

/// <summary>21/12/2026 (definizione-compenso-hse.md): tipo di eccezione di un cliente nel compenso del partner.</summary>
public enum TipoEccezioneCompenso : byte
{
    /// <summary>Il cliente non entra nel compenso.</summary>
    Escluso = 1,
    /// <summary>Il cliente entra solo con le fatture dalla data indicata.</summary>
    InclusoDal = 2,
    /// <summary>Il cliente entra per intero: conferma esplicita (toglie l'avviso «già presente prima di HSE»).</summary>
    InclusoConfermato = 3
}

/// <summary>21/12/2026: base del compenso del partner.</summary>
public enum BaseCompensoPartner : byte
{
    /// <summary>Incassi del periodo, riportati a imponibile.</summary>
    Riscosso = 1,
    /// <summary>Fatture del periodo (imponibile) meno note di credito del periodo.</summary>
    Fatturato = 2
}

/// <summary>
/// 21/12/2026 (definizione-compenso-hse.md): eccezione di un cliente nel compenso di un partner (es. HSE): escluso, incluso
/// da una data o incluso confermato. Si disattiva, non si cancella; ogni modifica va nell'audit.
/// </summary>
public class EccezioneCompensoPartner
{
    public int IdEccezioneCompensoPartner { get; set; }
    /// <summary>Codice venditore AZW del partner (ANACF.CODVET), es. «HSE».</summary>
    public string CodiceVenditore { get; set; } = null!;
    /// <summary>Codice cliente AZW (CODCF).</summary>
    public string CodiceCliente { get; set; } = null!;
    public TipoEccezioneCompenso Tipo { get; set; }
    /// <summary>Solo per «incluso dal».</summary>
    public DateOnly? DataDal { get; set; }
    public string Motivo { get; set; } = null!;
    public bool Attiva { get; set; } = true;
    public string? CreataDa { get; set; }
    public int? IdUtente { get; set; }
    public DateTime DataCreazione { get; set; }
    public string? ModificataDa { get; set; }
    public DateTime? DataModifica { get; set; }
}

/// <summary>
/// 21/12/2026 (definizione-compenso-hse.md): compenso pagato a un partner per un periodo, con base, percentuale, importi e il
/// dettaglio per cliente (JSON) com'era alla registrazione. Un errore si annulla, non si cancella.
/// </summary>
public class PagamentoCompensoPartner
{
    public int IdPagamentoCompensoPartner { get; set; }
    public string CodiceVenditore { get; set; } = null!;
    public DateOnly DataDal { get; set; }
    public DateOnly DataAl { get; set; }
    public BaseCompensoPartner Base { get; set; }
    public decimal Percentuale { get; set; }
    public decimal ImportoBase { get; set; }
    public decimal ImportoCompenso { get; set; }
    public int NumeroClienti { get; set; }
    /// <summary>Righe per cliente al momento della registrazione (JSON).</summary>
    public string Dettaglio { get; set; } = "[]";
    public string? Riferimento { get; set; }
    public string? Note { get; set; }
    public string? RegistratoDa { get; set; }
    public int? IdUtente { get; set; }
    public DateTime DataRegistrazione { get; set; }
    public bool Annullato { get; set; }
    public string? MotivoAnnullamento { get; set; }
    public string? AnnullatoDa { get; set; }
    public DateTime? DataAnnullamento { get; set; }
}
