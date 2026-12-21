namespace LaboratorioAI.Core.Entita;

/// <summary>
/// 21/12/2026: stato di una revisione di un rapporto di taratura emesso.
/// </summary>
public enum StatoRapportoEmesso : byte
{
    /// <summary>Correzione aperta (taratura di nuovo modificabile), PDF non ancora emesso.</summary>
    CorrezioneInCorso = 0,
    /// <summary>Rapporto emesso: PDF definitivo salvato (o consegnato prima dell'archivio, senza PDF).</summary>
    Emesso = 1,
    /// <summary>Correzione aperta per errore e annullata (nessuna cancellazione fisica).</summary>
    Annullata = 2
}

/// <summary>
/// 21/12/2026 (definizione-rapporti-taratura-emessi.md): rapporto di taratura emesso, con PDF fisso. Comune a
/// termometri, incubatori, mappatura e bilance. Una correzione è una nuova revisione che sostituisce la precedente,
/// con motivo, chi e quando; le revisioni precedenti restano in archivio.
/// </summary>
public class RapportoEmesso
{
    public int IdRapportoEmesso { get; set; }
    /// <summary>Modulo: termometri, incubatori, mappatura, bilance (<see cref="Servizi.ModuliRapportiTaratura"/>).</summary>
    public string Modulo { get; set; } = null!;
    /// <summary>Id della taratura nella tabella del modulo (nessuna chiave esterna: le tabelle sono diverse).</summary>
    public int IdTaratura { get; set; }
    public string NumeroRapporto { get; set; } = null!;
    /// <summary>0 = prima emissione; 1, 2… = revisioni successive.</summary>
    public int Revisione { get; set; }
    /// <summary>Revisione sostituita (la precedente emessa).</summary>
    public int? IdRapportoSostituito { get; set; }
    /// <summary>Motivo della revisione (obbligatorio dalla rev. 1) o nota della «rev. 0 emessa prima dell'archivio».</summary>
    public string? Motivo { get; set; }
    public StatoRapportoEmesso Stato { get; set; }
    /// <summary>Giudizio al momento dell'emissione (null per i termometri, che non hanno giudizio).</summary>
    public bool? Conforme { get; set; }

    /// <summary>PDF definitivo (nel database, scelta di Mirko del 21/12/2026). Null finché la correzione è aperta o prima dell'archivio.</summary>
    public byte[]? PdfContenuto { get; set; }
    public string? NomeFile { get; set; }
    /// <summary>SHA-256 del PDF (esadecimale).</summary>
    public string? HashPdf { get; set; }
    /// <summary>SHA-256 dei dati stampati nel rapporto, al momento dell'emissione.</summary>
    public string? ImprontaDati { get; set; }

    /// <summary>«Rev. 0 emessa prima dell'archivio»: emessa ma senza PDF (consegnata prima del 21/12/2026).
    /// Chi ha aperto una correzione e quando sta nell'audit (rapporti.correzione.aperta).</summary>
    public bool PrimaDellArchivio => Stato == StatoRapportoEmesso.Emesso && HashPdf is null;

    public string? EmessoDa { get; set; }
    public int? IdUtente { get; set; }
    /// <summary>Data di emissione (UTC); per la rev. 0 prima dell'archivio è la data di consegna indicata.</summary>
    public DateTime? DataEmissione { get; set; }
}
