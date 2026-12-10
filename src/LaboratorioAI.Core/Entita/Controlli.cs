namespace LaboratorioAI.Core.Entita;

/// <summary>Stato di una proposta di controllo verso ArcLab (via import supervisionato).</summary>
public enum StatoProposta { Bozza = 0, DaApprovare = 1, Approvato = 2, Trasmesso = 3, Importato = 4 }

/// <summary>
/// Proposta di un nuovo controllo, creata da consulente/cliente. NON scrive su ArcLab:
/// è una copia di staging da cui si genera un XML per l'import supervisionato (routine Palomar).
/// Il proponente indica solo il NOME e sceglie i METODI; il prezzo si somma dai metodi scelti.
/// </summary>
public class PropostaControllo
{
    public int IdPropostaControllo { get; set; }

    /// <summary>Chiave locale stabile (GUID) per idempotenza dell'import.</summary>
    public string CodiceLocale { get; set; } = Guid.NewGuid().ToString("N");

    public StatoProposta Stato { get; set; } = StatoProposta.Bozza;

    /// <summary>Nome del controllo proposto (Controllo.Controllo).</summary>
    public string? Controllo { get; set; }
    public string? Note { get; set; }

    /// <summary>Se valorizzato, è la MODIFICA del controllo ArcLab con questo IdControllo (non un nuovo controllo).</summary>
    public int? IdControlloEsistenteArcLab { get; set; }

    /// <summary>Chi propone: "consulente" o "cliente".</summary>
    public string? Origine { get; set; }

    public DateTime? DataTrasmissione { get; set; }
    public string? NomeFileTracciato { get; set; }

    public bool Attivo { get; set; } = true;
    public DateTime? DataCancellazione { get; set; }
    public DateTime DataCreazione { get; set; }
    public DateTime DataUltimaModifica { get; set; }
    public int? IdUtente { get; set; }

    // 09/12/2026: abbinamento al controllo creato davvero in ArcLab (definizione-proposta-controlli-preventivi.md §3).
    /// <summary>Controllo ArcLab creato a partire da questa proposta (abbinato a mano o da quello proposto).</summary>
    public int? IdControlloArcLab { get; set; }
    /// <summary>Quando è stato fatto l'abbinamento (UTC).</summary>
    public DateTime? DataAbbinamento { get; set; }
    /// <summary>Chi ha fatto l'abbinamento.</summary>
    public int? IdUtenteAbbinamento { get; set; }

    /// <summary>09/12/2026: proposta approvata (approvata, trasmessa o importata): solo allora il preventivo che la
    /// contiene si può inviare o stampare in definitivo.</summary>
    public bool Approvata => Stato is StatoProposta.Approvato or StatoProposta.Trasmesso or StatoProposta.Importato;

    // 09/12/2026 (definizione-proposta-controlli-preventivi.md §2, decisione di Mirko del 09/12/2026).
    // DataUltimaModifica è la «versione» dei metodi: cambia solo quando cambiano i metodi (righe aggiunte, tolte, costi,
    // laboratorio, accreditamento…), non per le note o il nome. I preventivi salvano la versione in DataVersioneProposta.
    /// <summary>Versione dei metodi approvata per ultima (= DataUltimaModifica al momento dell'approvazione).</summary>
    public DateTime? DataVersioneApprovata { get; set; }

    /// <summary>Versione approvata da usare: la colonna; per le proposte approvate prima del 09/12/2026, la versione attuale.</summary>
    public DateTime? VersioneApprovata => DataVersioneApprovata ?? (Approvata ? DataUltimaModifica : null);

    /// <summary>Approvata in passato, poi modificata nei metodi: va riapprovata e intanto non entra in preventivi nuovi.</summary>
    public bool DaRiapprovare => Stato == StatoProposta.DaApprovare && DataVersioneApprovata is not null;

    public List<PropostaRigaMetodo> Righe { get; set; } = new();
}

/// <summary>Una riga metodo della proposta: un metodo scelto dal catalogo ArcLab (snapshot) oppure, dal 09/12/2026,
/// un «metodo nuovo» non ancora in ArcLab (definizione-proposta-controlli-preventivi.md §2).</summary>
public class PropostaRigaMetodo
{
    public int IdPropostaRigaMetodo { get; set; }
    public int IdPropostaControllo { get; set; }
    public PropostaControllo? Proposta { get; set; }

    public int Progressivo { get; set; }
    /// <summary>Metodo ArcLab; vuoto per un metodo nuovo (09/12/2026).</summary>
    public int? IdMetodoArcLab { get; set; }
    /// <summary>Descrizione metodo (NomeParametro / RifMetodo).</summary>
    public string? Metodo { get; set; }
    /// <summary>Denominazione della riga (da rigametodo; non modificabile dal proponente).</summary>
    public string? DenominazioneRiga { get; set; }
    /// <summary>Riferimento bibliografico del metodo (metodo.RifBiblio).</summary>
    public string? RifBiblio { get; set; }
    /// <summary>Costo del metodo (snapshot di metodo.CostoMetodoEuro).</summary>
    public decimal? CostoMetodoEuro { get; set; }
    /// <summary>Sconto riga (rigametodo.ScontoRiga). Al momento della proposta = 0 (lo imposta il laboratorio).</summary>
    public double ScontoRiga { get; set; }
    public int? IdUnitaArcLab { get; set; }
    public string? UnitaMisura { get; set; }
    /// <summary>Laboratorio esterno (rigametodo.IdLabEsterno → LabEsterno).</summary>
    public int? IdLabEsternoArcLab { get; set; }
    public string? LabEsterno { get; set; }
    /// <summary>Cifre significative (rigametodo.Arrotonda).</summary>
    public int? CifreSignificative { get; set; }
    public int? MaxDecimali { get; set; }

    // ── 09/12/2026: metodo nuovo (non ancora in ArcLab). Norma/metodo in RifBiblio, costo proposto in CostoMetodoEuro,
    // laboratorio esterno in IdLabEsternoArcLab (vuoto = metodo interno, «da validare, non accreditato»). ──
    public bool MetodoNuovo { get; set; }
    public string? Parametro { get; set; }
    public string? Matrice { get; set; }
    /// <summary>Accreditato presso il laboratorio esterno: sì solo se scelto da una riga dell'elenco prove ACCREDIA di
    /// quel laboratorio (decisione 4). Mai per i metodi interni nuovi (decisione 3). Non è l'accreditamento MARE.A.</summary>
    public bool AccreditatoLab { get; set; }
    /// <summary>Revisione dell'elenco prove ACCREDIA (labesterni.Revisioni) da cui è presa la riga.</summary>
    public int? IdRevisioneAccredia { get; set; }
    /// <summary>Testo della riga dell'elenco prove ACCREDIA scelta.</summary>
    public string? TestoRigaAccredia { get; set; }
    public string? NoteMetodoNuovo { get; set; }

    /// <summary>09/12/2026: le righe tolte si disattivano (nessuna cancellazione fisica); le letture vedono solo le attive.</summary>
    public bool Attiva { get; set; } = true;
}
