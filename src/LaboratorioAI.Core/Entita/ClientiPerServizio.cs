namespace LaboratorioAI.Core.Entita;

// 16/12/2026: Clienti per servizio (docs/definizioni/definizione-clienti-per-servizio.md).
// Le copie di ArcLab (contatti, commesse di servizio) si riscrivono a ogni import notturno; le altre tabelle si
// modificano dalla pagina, senza cancellazioni (si disattiva).

/// <summary>Le sette macrocategorie di servizio (fisse) e «Esclusa» (laboratorio).
/// 19/12/2026: «Piscine» (gestione piscine, Decreto Piscine), separata da Legionella.
/// 21/12/2026: «RSPP esterno» (incarico di RSPP: tipo incarico 95, voce AZW RSP), separata da Sicurezza (richiesta di Laura e Selene).</summary>
public static class Macrocategorie
{
    public const string Legionella = "Legionella";
    public const string Piscine = "Piscine";
    public const string Formazione = "Formazione";
    public const string Sicurezza = "Sicurezza";
    public const string RsppEsterno = "RSPP esterno";
    public const string Haccp = "HACCP";
    public const string Privacy = "Privacy";
    public const string Ambiente = "Ambiente";
    /// <summary>Riga di laboratorio: non è un servizio della pagina.</summary>
    public const string Esclusa = "Esclusa";

    public static readonly IReadOnlyList<string> Tutte = new[] { Legionella, Piscine, Formazione, Sicurezza, RsppEsterno, Haccp, Privacy, Ambiente };
    public static readonly IReadOnlyList<string> Scelte = new[] { Legionella, Piscine, Formazione, Sicurezza, RsppEsterno, Haccp, Privacy, Ambiente, Esclusa };
}

/// <summary>Tipi di riga dell'abbinamento alla macrocategoria.</summary>
public static class TipiAbbinamento
{
    /// <summary>Tipi_Incarico di ArcLab: un numero o un intervallo «93-111».</summary>
    public const string TipoIncarico = "TipoIncarico";
    /// <summary>Voce AZW della riga di fattura (es. 626, HAC, AT).</summary>
    public const string VoceAzw = "VoceAzw";
    /// <summary>Centro di costo AZW della riga di fattura (es. FOR).</summary>
    public const string CentroAzw = "CentroAzw";
    /// <summary>Parola nella descrizione (commesse scritte a mano, righe di fattura senza voce).</summary>
    public const string Parola = "Parola";

    public static readonly IReadOnlyList<string> Tutti = new[] { TipoIncarico, VoceAzw, CentroAzw, Parola };
}

/// <summary>Regola: tipo incarico, voce, centro o parola → macrocategoria (o «Esclusa»). Modificabile dalla pagina.</summary>
public class AbbinamentoMacrocategoria
{
    public int IdAbbinamentoMacrocategoria { get; set; }
    public string Tipo { get; set; } = TipiAbbinamento.VoceAzw;
    public string Valore { get; set; } = "";
    /// <summary>Facoltativa: la regola vale solo se la descrizione contiene una di queste parole (separate da «;»).</summary>
    public string? ParoleDescrizione { get; set; }
    public string Macrocategoria { get; set; } = Macrocategorie.Sicurezza;
    public bool Attivo { get; set; } = true;
    public int? IdUtenteModifica { get; set; }
    public string? NomeUtenteModifica { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// 19/12/2026 (Mirko): nome da mostrare per una commessa AZW (es. MARCO → «Sertori Marco»), in «Clienti per servizio» e in
/// «Ricerca documenti AZW». AZW non si tocca. Più commesse con lo stesso nome = un solo consulente nel filtro.
/// «Non è un consulente» (commerciali, campionatori, laboratorio): non compare nel filtro Consulente.
/// Nessuna cancellazione: si disattiva (riga disattivata = come se non ci fosse, vale il nome AZW).
/// </summary>
public class NomeConsulente
{
    public int IdNomeConsulente { get; set; }
    public string CodiceCommessaAzw { get; set; } = "";
    /// <summary>Vuoto = si usa il nome della commessa in AZW.</summary>
    public string? NomeDaMostrare { get; set; }
    public bool NonConsulente { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }
}

/// <summary>
/// 21/12/2026 (Laura e Selene, approvato da Mirko): nome da mostrare di un codice venditore AZW (ANACF.CODVET), es. ZAT →
/// «Zatterin Ludovico». Vuoto = si mostra il codice. AZW non si tocca. Nessuna cancellazione: si disattiva.
/// </summary>
public class NomeCommerciale
{
    public int IdNomeCommerciale { get; set; }
    public string CodiceVenditore { get; set; } = "";
    public string? NomeDaMostrare { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }
}

/// <summary>
/// 21/12/2026: commerciale scelto in LaboratorioAI («lo seguo io») per un cliente che in AZW non ha il codice venditore.
/// Se AZW ha un codice, vale AZW e la pagina lo segnala. Una sola assegnazione attiva per cliente; quando cambia, la
/// vecchia si disattiva (resta lo storico).
/// </summary>
public class AssegnazioneCommerciale
{
    public int IdAssegnazioneCommerciale { get; set; }
    public int IdClienteArcLab { get; set; }
    public string CodiceVenditore { get; set; } = "";
    public bool Attiva { get; set; } = true;
    public int? IdUtenteModifica { get; set; }
    public string? NomeUtenteModifica { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// 21/12/2026: mese di lavorazione programmato per cliente × servizio, per anno (1–12; vuoto = nessun mese).
/// Si svuota salvando un valore vuoto: niente cancellazioni.
/// </summary>
public class MeseLavorazione
{
    public int IdMeseLavorazione { get; set; }
    public int IdClienteArcLab { get; set; }
    public string Macrocategoria { get; set; } = "";
    public int Anno { get; set; }
    public byte? Mese { get; set; }
    public int? IdUtenteModifica { get; set; }
    public string? NomeUtenteModifica { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
}

/// <summary>Macrosettore di attività del cliente (es. «Strutture ricettive»). Modificabile dalla pagina.</summary>
public class Macrosettore
{
    public int IdMacrosettore { get; set; }
    public string Nome { get; set; } = "";
    /// <summary>Parole per la proposta con le regole (ragione sociale e nomi delle sedi), separate da «;».</summary>
    public string? Parole { get; set; }
    public int Ordine { get; set; }
    public bool Attivo { get; set; } = true;
    public int? IdUtenteModifica { get; set; }
    public string? NomeUtenteModifica { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
}

/// <summary>Settore dentro un macrosettore, collegato se c'è al pacchetto di consulenza.</summary>
public class Settore
{
    public int IdSettore { get; set; }
    public int IdMacrosettore { get; set; }
    public string Nome { get; set; } = "";
    public int? IdPacchettoConsulenza { get; set; }
    public string? Parole { get; set; }
    public int Ordine { get; set; }
    public bool Attivo { get; set; } = true;
    public int? IdUtenteModifica { get; set; }
    public string? NomeUtenteModifica { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
}

public static class OriginiMacrosettore
{
    public const string Regole = "Regole";
    public const string Ai = "AI";
    public const string Manuale = "Manuale";
}

/// <summary>
/// Macrosettore di un cliente ArcLab: uno principale (con settore facoltativo) e altri aggiuntivi. Le proposte (regole o AI)
/// non valgono nei filtri finché una persona non le conferma.
/// </summary>
public class MacrosettoreCliente
{
    public int IdMacrosettoreCliente { get; set; }
    public int IdClienteArcLab { get; set; }
    public int IdMacrosettore { get; set; }
    public int? IdSettore { get; set; }
    public bool Principale { get; set; } = true;
    public bool Confermato { get; set; }
    public string Origine { get; set; } = OriginiMacrosettore.Regole;
    /// <summary>alta, media, bassa (solo per le proposte).</summary>
    public string? Sicurezza { get; set; }
    public string? Motivazione { get; set; }
    public int? IdInvio { get; set; }
    public DateTime? DataProposta { get; set; }
    public int? IdUtenteConferma { get; set; }
    public string? NomeUtenteConferma { get; set; }
    public DateTime? DataConferma { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataCreazione { get; set; } = DateTime.UtcNow;
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
}

public enum StatoInvioMacrosettori { InCorso = 1, Completato = 2, Annullato = 3, Errore = 4 }

/// <summary>Un invio all'AI a lotti per proporre i macrosettori: traccia, stato e costo.</summary>
public class InvioMacrosettoriAi
{
    public int IdInvio { get; set; }
    public string? IdLottoAnthropic { get; set; }
    public string Modello { get; set; } = "";
    public StatoInvioMacrosettori Stato { get; set; } = StatoInvioMacrosettori.InCorso;
    public int NumeroClienti { get; set; }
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

/// <summary>
/// Copia di lavoro dei contatti delle sedi ArcLab (riscritta ogni notte). Servono solo alla pagina e all'Excel:
/// non si mandano mai all'AI (decisione di Mirko del 16/12/2026).
/// </summary>
public class ContattoSedeArcLab
{
    public int IdContattoArcLab { get; set; }
    public int IdContatto { get; set; }
    public int IdInsediamento { get; set; }
    public string? Nome { get; set; }
    public string? Cognome { get; set; }
    public string? Mansione { get; set; }
    public string? Telefono { get; set; }
    public string? Cellulare { get; set; }
    public string? Email { get; set; }
    public DateTime DataLettura { get; set; }
}

/// <summary>
/// Copia di lavoro delle commesse ArcLab di consulenza (5) e formazione (4) con data (niente segnaposto, niente
/// laboratorio), con la data dell'ultima prestazione. Riscritta ogni notte.
/// </summary>
public class CommessaServizioArcLab
{
    public int IdCommessaServizioArcLab { get; set; }
    public int IdCommessa { get; set; }
    public int IdInsediamento { get; set; }
    public int IdTipoCommessa { get; set; }
    public int? IdTipoIncarico { get; set; }
    public string? DescrizioneIncarico { get; set; }
    public DateTime DataCommessa { get; set; }
    public DateTime? DataScadenza { get; set; }
    public bool Chiusa { get; set; }
    public DateTime? UltimaPrestazione { get; set; }
    public DateTime DataLettura { get; set; }
}

/// <summary>
/// 21/12/2026 (Selene, approvato da Mirko): tipo di valutazione specifica dei rischi (DVR, piano di emergenza, rumore, stress…)
/// con la periodicità in anni, compilata dai consulenti (vuota = non decisa). Definizione:
/// docs/definizioni/definizione-valutazioni-specifiche.md. Nessuna cancellazione: si disattiva.
/// </summary>
public class TipoValutazione
{
    public int IdTipoValutazione { get; set; }
    public string Nome { get; set; } = "";
    /// <summary>Ogni quanti anni si rifà. Vuota = non decisa (la scadenza non si calcola).</summary>
    public int? PeriodicitaAnni { get; set; }
    /// <summary>Parole cercate nelle righe di fattura AZW della voce 626, separate da «;» (es. «rumore»).</summary>
    public string? Parole { get; set; }
    /// <summary>Tipo di incarico ArcLab (Tipi_Incarico.ID_Tipo_Incarico) delle commesse di questa valutazione (es. 100 rumore).</summary>
    public int? IdTipoIncaricoArcLab { get; set; }
    /// <summary>Vero per il DVR: le valutazioni «comprese nel DVR» prendono la sua data.</summary>
    public bool Dvr { get; set; }
    public int Ordine { get; set; }
    public bool Attivo { get; set; } = true;
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }
}

/// <summary>
/// 21/12/2026: valutazione di un cliente (ArcLab) per un tipo: data inserita a mano, «compresa nel DVR», «non dovuta», nota.
/// La data trovata nei dati (ArcLab, AZW) non si salva: si ricalcola. Una riga per cliente e tipo; nessuna cancellazione
/// (si svuotano i campi), audit prima/dopo su ogni modifica.
/// </summary>
public class ValutazioneCliente
{
    public int IdValutazioneCliente { get; set; }
    public int IdClienteArcLab { get; set; }
    public int IdTipoValutazione { get; set; }
    /// <summary>Data dell'ultima valutazione inserita o corretta a mano (date «giorno»).</summary>
    public DateTime? DataManuale { get; set; }
    /// <summary>La valutazione è dentro il DVR: prende la data dell'ultimo DVR del cliente.</summary>
    public bool CompresaNelDvr { get; set; }
    /// <summary>Il rischio non c'è per questo cliente: nessuna scadenza.</summary>
    public bool NonDovuta { get; set; }
    public string? Nota { get; set; }
    public DateTime DataUltimaModifica { get; set; } = DateTime.UtcNow;
    public string? NomeUtenteModifica { get; set; }
}
