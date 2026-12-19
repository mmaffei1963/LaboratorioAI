using LaboratorioAI.Core.Modelli;

namespace LaboratorioAI.Core.LaboratoriEsterni;

/// <summary>
/// Arretrati dell'invio campioni ai laboratori esterni (19/12/2026, approvato da Mirko): oltre alle prove del periodo
/// scelto, le prove con data di analisi precedente al periodo, ancora in attesa (non esitate, non escluse, campione non
/// certificato: lo filtra già la query ArcLab) e senza un invio riuscito registrato allo stesso laboratorio.
/// Si guarda indietro al massimo <see cref="GiorniIndietro"/> giorni, per non riportare a galla campioni vecchi.
/// </summary>
public static class ArretratiInvio
{
    /// <summary>Quanti giorni prima dell'inizio del periodo si cercano gli arretrati.</summary>
    public const int GiorniIndietro = 90;

    /// <summary>Prima data da chiedere ad ArcLab: inizio del periodo, o 90 giorni prima se si vogliono gli arretrati.</summary>
    public static DateTime InizioRicerca(DateTime dal, bool conArretrati) =>
        conArretrati ? dal.Date.AddDays(-GiorniIndietro) : dal.Date;

    /// <summary>La prova è arretrata: data di analisi prima dell'inizio del periodo.</summary>
    public static bool EArretrata(ProvaDaInviare p, DateTime dal) =>
        p.DataAnalisi is DateTime d && d.Date < dal.Date;

    /// <summary>
    /// Tiene le prove del periodo e, tra quelle arretrate, solo quelle mai inviate (<paramref name="giaInviate"/> =
    /// id delle prove con un invio riuscito allo stesso laboratorio).
    /// </summary>
    public static List<ProvaDaInviare> Filtra(IEnumerable<ProvaDaInviare> prove, DateTime dal, IReadOnlySet<int> giaInviate) =>
        prove.Where(p => !EArretrata(p, dal) || !giaInviate.Contains(p.IdProva)).ToList();

    // ── Segnati a mano (19/12/2026): campioni spediti per altra strada ──

    /// <summary>Testo del campo Destinatari di una segnatura a mano.</summary>
    public const string DestinatariAltraStrada = "spedito per altra strada";
    /// <summary>Oggetto di una segnatura a mano.</summary>
    public const string OggettoAltraStrada = "Segnato come già inviato";
    /// <summary>Lunghezza massima del motivo di annullamento.</summary>
    public const int MotivoMassimo = 500;

    /// <summary>Errore sulla data di invio indicata (vuota, futura o prima della data di ricezione), oppure null se va bene.</summary>
    public static string? ErroreDataInvio(DateTime? data, DateTime oggi, DateTime? primaRicezione)
    {
        if (data is null) return "Indica la data di invio.";
        if (data.Value.Date > oggi.Date) return "La data di invio non può essere nel futuro.";
        if (primaRicezione is DateTime r && data.Value.Date < r.Date)
            return $"La data di invio è prima della ricezione del campione ({r:dd/MM/yyyy}).";
        return null;
    }

    /// <summary>
    /// Errore sull'annullamento di un invio, oppure null se si può annullare: solo le segnature a mano, non già annullate,
    /// con un motivo.
    /// </summary>
    public static string? ErroreAnnullamento(bool perAltraStrada, bool giaAnnullato, string? motivo)
    {
        if (!perAltraStrada) return "Gli invii fatti con e-mail non si annullano.";
        if (giaAnnullato) return "Questa segnatura è già annullata.";
        if (string.IsNullOrWhiteSpace(motivo)) return "Scrivi il motivo dell'annullamento.";
        return null;
    }

    /// <summary>Numero di campioni con almeno una prova arretrata (dopo <see cref="Filtra"/>).</summary>
    public static int CampioniArretrati(IEnumerable<ProvaDaInviare> prove, DateTime dal) =>
        prove.Where(p => EArretrata(p, dal)).Select(p => p.IdCampione).Distinct().Count();
}
