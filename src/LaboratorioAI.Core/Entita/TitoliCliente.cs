namespace LaboratorioAI.Core.Entita;

// Titoli dei controlli per il cliente (10/12/2026, docs/definizioni/analisi-titoli-cliente-controlli.md, schema "controlli").
// In ArcLab i titoli non si rinominano: qui c'è il titolo da mostrare al cliente, legato all'IdControllo ArcLab.
// Nessuna cancellazione: le righe si disattivano.

/// <summary>Da dove viene un titolo per il cliente o una voce di glossario.</summary>
public static class OriginiTitolo
{
    public const string Manuale = "Manuale";
    public const string PropostaControlli = "Proposta controlli";
    public const string Regole = "Regole";
    public const string Ai = "AI";
}

/// <summary>Titolo per il cliente di un controllo ArcLab: proposto (mai al cliente) o confermato.</summary>
public class TitoloPerCliente
{
    public int IdTitoloPerCliente { get; set; }
    public int IdControlloArcLab { get; set; }
    public string TitoloCliente { get; set; } = "";
    /// <summary>A, B o M (scritto a mano).</summary>
    public string? Stile { get; set; }
    public bool Confermato { get; set; }
    public string Origine { get; set; } = OriginiTitolo.Regole;
    public DateTime? DataProposta { get; set; }
    public int? IdGenerazione { get; set; }
    /// <summary>Titolo ArcLab al momento della conferma: se in ArcLab cambia, il controllo torna «Da confermare».</summary>
    public string? TitoloArcLabAllaConferma { get; set; }
    /// <summary>
    /// 15/12/2026: titolo confermato che continua ad andare al cliente mentre il controllo è riproposto («Riproponi i
    /// selezionati», es. dopo un cambio di famiglia della matrice). Si svuota alla nuova conferma.
    /// </summary>
    public string? TitoloConfermatoPrecedente { get; set; }
    /// <summary>Esito dei controlli automatici (righe separate da «; »).</summary>
    public string? AvvisiControlli { get; set; }
    public int? IdPropostaControllo { get; set; }
    public int? IdUtenteConferma { get; set; }
    public string? NomeUtenteConferma { get; set; }
    public DateTime? DataConferma { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataCreazione { get; set; } = DateTime.UtcNow;
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// 15/12/2026: titolo che va al cliente da questa riga: quello confermato, oppure, se il controllo è stato riproposto e
    /// non ancora riconfermato, quello confermato di prima. Null = nessun titolo valido (al cliente va il ripiego).
    /// </summary>
    public string? TitoloCheVaAlCliente() => !Attivo ? null : Confermato ? TitoloCliente : TitoloConfermatoPrecedente;
}

/// <summary>Nome per il cliente di un parametro ArcLab, con categoria e priorità per l'ordine nel titolo.</summary>
public class GlossarioParametro
{
    public int IdGlossarioParametro { get; set; }
    public int IdParametroArcLab { get; set; }
    /// <summary>Nome ArcLab al momento della proposta (solo per riconoscerlo nella pagina).</summary>
    public string? NomeArcLab { get; set; }
    /// <summary>Nome come va nel titolo: minuscolo per i nomi comuni, maiuscola per i nomi scientifici.</summary>
    public string NomeCliente { get; set; } = "";
    /// <summary>0 = non va nel titolo; 1–3 microbiologico; 4–6 chimico (vedi <see cref="TitoliCliente.CategorieParametro"/>).</summary>
    public byte Categoria { get; set; }
    /// <summary>Più basso = prima, a parità di categoria e di limite di legge.</summary>
    public short Priorita { get; set; } = 100;
    public bool Confermato { get; set; }
    public string Origine { get; set; } = OriginiTitolo.Ai;
    public int? IdGenerazione { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataCreazione { get; set; } = DateTime.UtcNow;
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public int? IdUtenteModifica { get; set; }
}

/// <summary>Nome breve per il cliente di una matrice ArcLab, o di una famiglia (IdMatriceArcLab vuoto, riconosciuta dalle parole nel titolo).</summary>
public class GlossarioMatrice
{
    public int IdGlossarioMatrice { get; set; }
    public int? IdMatriceArcLab { get; set; }
    public string? NomeArcLab { get; set; }
    public string NomeCliente { get; set; } = "";
    /// <summary>Parole separate da «;» che, trovate nel titolo ArcLab, fanno usare questa famiglia.</summary>
    public string? ParoleNelTitolo { get; set; }
    public bool Confermato { get; set; }
    public string Origine { get; set; } = OriginiTitolo.Ai;
    public int? IdGenerazione { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataCreazione { get; set; } = DateTime.UtcNow;
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public int? IdUtenteModifica { get; set; }
}

public enum TipoGenerazioneTitoli { Glossario = 1, Titoli = 2 }

public enum StatoGenerazioneTitoli { InCorso = 1, Completata = 2, Annullata = 3, Errore = 4 }

/// <summary>Un invio all'AI (a lotti): traccia, stato e costo.</summary>
public class GenerazioneTitoli
{
    public int IdGenerazione { get; set; }
    public TipoGenerazioneTitoli Tipo { get; set; }
    public string? IdLottoAnthropic { get; set; }
    public string Modello { get; set; } = "";
    public StatoGenerazioneTitoli Stato { get; set; } = StatoGenerazioneTitoli.InCorso;
    /// <summary>Controlli coinvolti (per il glossario: i controlli da cui vengono parametri e matrici).</summary>
    public int NumeroControlli { get; set; }
    public int NumeroRichieste { get; set; }
    public int NumeroRiusciti { get; set; }
    public int NumeroScartati { get; set; }
    public int? TokenIngresso { get; set; }
    public int? TokenUscita { get; set; }
    public decimal? CostoStimatoUsd { get; set; }
    public decimal? CostoUsd { get; set; }
    public string? Esito { get; set; }
    public int? IdUtente { get; set; }
    public string? NomeUtente { get; set; }
    public DateTime DataInvio { get; set; } = DateTime.UtcNow;
    public DateTime? DataUltimoControllo { get; set; }
    public DateTime? DataFine { get; set; }
}
