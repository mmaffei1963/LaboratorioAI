namespace LaboratorioAI.Core.Entita;

/// <summary>
/// Registro degli scarichi dal portale (27/12/2026, tappa 1 della sicurezza del portale): chi ha scaricato cosa, quando,
/// da quale indirizzo e con quale impronta. Prova di consegna. Solo aggiunta: un trigger nel database impedisce modifiche
/// e cancellazioni. Tabella portale.ScarichiDocumenti.
/// </summary>
public class ScaricoDocumentoPortale
{
    public long IdScarico { get; set; }
    public DateTime DataOraUtc { get; set; }
    /// <summary>Documento, Offerta, Ordine, Campioni (vedi <see cref="TipiScaricoPortale"/>).</summary>
    public string Tipo { get; set; } = "";
    /// <summary>Id del documento in Marea, «lotto L123 v2», cliente dell'offerta, filtri dell'Excel…</summary>
    public string? Riferimento { get; set; }
    /// <summary>Cliente di cui è il documento (per l'operatore: il cliente scelto, se c'è).</summary>
    public int? IdClienteArcLab { get; set; }
    /// <summary>Chi: codice cliente della sessione, oppure il codice delle sessioni operatore.</summary>
    public string CodiceSessione { get; set; } = "";
    public bool Operatore { get; set; }
    public string? EmailOperatore { get; set; }
    public string? IndirizzoIp { get; set; }
    public string? UserAgent { get; set; }
    public string? NomeFile { get; set; }
    public long? Dimensione { get; set; }
    /// <summary>SHA-256 (esadecimale maiuscolo) dei byte consegnati.</summary>
    public string? ImprontaSha256 { get; set; }
    /// <summary>Consegnato o Rifiutato (vedi <see cref="TipiScaricoPortale"/>).</summary>
    public string Esito { get; set; } = "";
    public string? Motivo { get; set; }
}

/// <summary>Valori di Tipo ed Esito del registro degli scarichi.</summary>
public static class TipiScaricoPortale
{
    public const string Documento = "Documento";
    public const string Offerta = "Offerta";
    public const string Ordine = "Ordine";
    public const string Campioni = "Campioni";
    public const string Consegnato = "Consegnato";
    public const string Rifiutato = "Rifiutato";
}
