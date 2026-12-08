using LaboratorioAI.Core.Qualita;

namespace LaboratorioAI.Core.Entita;

// Procedure di prova (PP) consultabili in LaboratorioAI (07/12/2026), schema «qualita».
// Definizione: docs\definizioni\definizione-qualita-procedure-prova.md.
// Il Word in SharePoint resta il documento controllato: qui c'è una copia in sola lettura, legata alla revisione.
// Nessuna cancellazione fisica: una PP si disattiva, le revisioni vecchie restano in archivio.

/// <summary>Una procedura di prova (es. PP07-36 Conducibilità elettrica).</summary>
public class ProceduraProva
{
    public int IdProceduraProva { get; set; }
    /// <summary>Codice univoco, es. «PP07-36».</summary>
    public string Codice { get; set; } = "";
    public string Parametro { get; set; } = "";
    /// <summary>Matrice: proposta dall'intestazione (o «Superfici» se c'è la sezione Campionamento), confermata a mano.</summary>
    public string? Matrice { get; set; }
    public string? Norma { get; set; }
    /// <summary>«Microbiologia» o «Chimica»: proposto, confermato a mano.</summary>
    public string? Reparto { get; set; }
    public bool Attiva { get; set; } = true;
    public DateTime DataCreazioneUtc { get; set; }
    public DateTime DataUltimaModificaUtc { get; set; }
    public List<RevisioneProceduraProva> Revisioni { get; set; } = new();
    public List<ProceduraProvaMetodoArcLab> MetodiArcLab { get; set; } = new();
}

/// <summary>Una revisione caricata della PP, con la copia del Word originale. Una sola vigente per procedura.</summary>
public class RevisioneProceduraProva
{
    public int IdRevisioneProceduraProva { get; set; }
    public int IdProceduraProva { get; set; }
    public int NumeroRevisione { get; set; }
    /// <summary>Data della revisione scritta nell'intestazione (giorno).</summary>
    public DateTime? DataRevisione { get; set; }
    public bool Vigente { get; set; }
    public string NomeFile { get; set; } = "";
    /// <summary>Link al Word in SharePoint (facoltativo).</summary>
    public string? LinkSharePoint { get; set; }
    /// <summary>SHA-256 del file, in esadecimale: riconosce lo stesso file caricato due volte.</summary>
    public string ImprontaFile { get; set; } = "";
    /// <summary>Il .docx originale, per lo scarico.</summary>
    public byte[] FileDocx { get; set; } = [];
    public DateTime DataCaricamentoUtc { get; set; }
    public string? CaricataDa { get; set; }
    public string? Note { get; set; }
    public List<SezioneProceduraProva> Sezioni { get; set; } = new();
    public List<ImmagineProceduraProva> Immagini { get; set; } = new();
}

/// <summary>Una sezione riconosciuta nel Word (rimando, punto della norma, verifica prestazionale…).</summary>
public class SezioneProceduraProva
{
    public int IdSezioneProceduraProva { get; set; }
    public int IdRevisioneProceduraProva { get; set; }
    public int Ordine { get; set; }
    public TipoSezionePp Tipo { get; set; }
    /// <summary>Titolo come nel Word, es. «Pagina 4, punto 8.1 Preparazione del campione di prova».</summary>
    public string Titolo { get; set; } = "";
    /// <summary>Punto della norma, es. «8.4.6», «A.2», «Allegato B».</summary>
    public string? Punto { get; set; }
    public int? Pagina { get; set; }
    public ApplicatoPp Applicato { get; set; }
    /// <summary>Testo semplice: ricerca e confronto tra revisioni.</summary>
    public string Testo { get; set; } = "";
    /// <summary>HTML pulito con tabelle; le immagini sono segnaposto «pp-img:N» (vedi <see cref="ImmagineProceduraProva.Numero"/>).</summary>
    public string Html { get; set; } = "";
    /// <summary>Codici IO/PRO/MOD citati, separati da «; » (es. «IO 07-08; PRO 04»).</summary>
    public string? Rimandi { get; set; }
}

/// <summary>Un'immagine estratta dal Word, legata alla revisione; le sezioni la richiamano col numero.</summary>
public class ImmagineProceduraProva
{
    public int IdImmagineProceduraProva { get; set; }
    public int IdRevisioneProceduraProva { get; set; }
    public int Numero { get; set; }
    /// <summary>Es. «image/png».</summary>
    public string TipoContenuto { get; set; } = "";
    public byte[] Dati { get; set; } = [];
}

/// <summary>Metodo di ArcLab collegato alla PP: proposto per norma, parametro e matrice, confermato a mano.</summary>
public class ProceduraProvaMetodoArcLab
{
    public int IdProceduraProvaMetodoArcLab { get; set; }
    public int IdProceduraProva { get; set; }
    public int IdMetodoArcLab { get; set; }
    public bool Confermato { get; set; }
    public string? ConfermatoDa { get; set; }
    public DateTime? DataConfermaUtc { get; set; }
    /// <summary>Falso = collegamento tolto (non si cancella).</summary>
    public bool Attivo { get; set; } = true;
    public DateTime DataCreazioneUtc { get; set; }
}
