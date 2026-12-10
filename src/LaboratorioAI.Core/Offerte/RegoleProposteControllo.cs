using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.Offerte;

/// <summary>
/// Regole delle proposte di controllo (09/12/2026, definizione-proposta-controlli-preventivi.md §2-§3, decisioni di Mirko
/// del 09/12/2026):
/// - la «versione» di una proposta (DataUltimaModifica) cambia solo quando cambiano i metodi; le note e il nome no;
/// - una proposta approvata e poi modificata nei metodi torna «Da approvare» e non entra in preventivi nuovi;
/// - un preventivo si invia se ogni sua riga proposta è sulla versione approvata, anche se intanto la proposta è cambiata.
/// </summary>
public static class RegoleProposteControllo
{
    /// <summary>Chiave con cui una riga salvata si ritrova nella richiesta: l'ID della riga, se il modulo lo rimanda,
    /// altrimenti il metodo ArcLab (i metodi nuovi senza ID riga sono sempre righe nuove).</summary>
    public static string? Chiave(int? idRiga, int? idMetodoArcLab) =>
        idRiga is > 0 ? "r" + idRiga : idMetodoArcLab is > 0 ? "m" + idMetodoArcLab : null;

    /// <summary>
    /// Vero se tra due versioni di una riga cambia qualcosa del metodo (cosa si analizza, come, dove, a che costo, con che
    /// accreditamento). L'ordine e le note del metodo nuovo non contano.
    /// </summary>
    public static bool MetodoCambiato(PropostaRigaMetodo a, PropostaRigaMetodo b) =>
        a.IdMetodoArcLab != b.IdMetodoArcLab
        || !Uguale(a.Metodo, b.Metodo) || !Uguale(a.DenominazioneRiga, b.DenominazioneRiga) || !Uguale(a.RifBiblio, b.RifBiblio)
        || a.CostoMetodoEuro != b.CostoMetodoEuro || a.ScontoRiga != b.ScontoRiga
        || a.IdUnitaArcLab != b.IdUnitaArcLab || !Uguale(a.UnitaMisura, b.UnitaMisura)
        || a.IdLabEsternoArcLab != b.IdLabEsternoArcLab
        || a.CifreSignificative != b.CifreSignificative || a.MaxDecimali != b.MaxDecimali
        || a.MetodoNuovo != b.MetodoNuovo || !Uguale(a.Parametro, b.Parametro) || !Uguale(a.Matrice, b.Matrice)
        || a.AccreditatoLab != b.AccreditatoLab || a.IdRevisioneAccredia != b.IdRevisioneAccredia
        || !Uguale(a.TestoRigaAccredia, b.TestoRigaAccredia);

    private static bool Uguale(string? x, string? y) => string.Equals((x ?? "").Trim(), (y ?? "").Trim(), StringComparison.Ordinal);

    /// <summary>Stato dopo un salvataggio: se i metodi cambiano, una proposta approvata torna «Da approvare»; una mai
    /// approvata resta com'è (o va dove chiede il modulo, tra Bozza e Da approvare); una già approvata e da riapprovare
    /// resta «Da approvare» finché non la riapprova chi ha controlli.approva.</summary>
    public static StatoProposta StatoDopoSalvataggio(StatoProposta attuale, DateTime? versioneApprovata, bool metodiCambiati, StatoProposta? richiesto)
    {
        if (attuale == StatoProposta.Approvato) return metodiCambiati ? StatoProposta.DaApprovare : StatoProposta.Approvato;
        if (attuale is StatoProposta.Trasmesso or StatoProposta.Importato) return attuale;
        if (versioneApprovata is not null) return StatoProposta.DaApprovare;   // da riapprovare: non si torna in bozza
        return richiesto is StatoProposta.Bozza or StatoProposta.DaApprovare ? richiesto.Value : attuale;
    }

    /// <summary>La proposta si può aggiungere a un preventivo nuovo (o la riga si può aggiornare): sì, tranne se è da riapprovare.</summary>
    public static bool UsabileNeiPreventivi(PropostaControllo p) => p.Attivo && p.DataCancellazione is null && !p.DaRiapprovare;

    /// <summary>La riga del preventivo è sulla versione approvata della proposta (solo allora il preventivo si invia).</summary>
    public static bool RigaApprovata(PropostaControllo? p, DateTime? versioneRiga) =>
        p is not null && p.Attivo && p.VersioneApprovata is DateTime v && versioneRiga is DateTime r && r == v;
}
