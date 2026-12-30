using LaboratorioAI.Core.Modelli;

namespace LaboratorioAI.Core.LaboratoriEsterni;

/// <summary>Stato di un campione nella ricerca negli invii ai laboratori esterni (30/12/2026).</summary>
public enum StatoInvioCampione
{
    DaInviare,
    Arretrato,
    Inviato,
    SegnatoAMano,
    SegnaturaAnnullata,
    NonRiuscito
}

/// <summary>Una riga del registro degli invii (LaboratorioAI): un invio, una prova. Data già in ora italiana.</summary>
public sealed record ProvaInviata(int IdInvio, int IdLab, string NomeLaboratorio, DateTime DataInvio, bool Riuscito,
    bool PerAltraStrada, bool Annullato, int IdCampione, int IdProva, string NumeroCampione);

/// <summary>Una riga della ricerca: un campione in un invio (o in attesa di invio) a un laboratorio.</summary>
public sealed record RigaStoricoInvio(int IdCampione, string NumeroCampione, int? IdCliente, string Cliente, string Sede,
    int IdLab, string Laboratorio, IReadOnlyList<string> Prove, DateTime? DataInvio, DateTime? DataAnalisi,
    StatoInvioCampione Stato, int? IdInvio);

/// <summary>
/// 30/12/2026, richiesta di Mirko: ricerca nella pagina «Invio campioni ai laboratori esterni» per cliente e periodo di
/// invio, che vale per gli invii fatti con e-mail, i segnati a mano, gli arretrati e quelli da inviare. Motore puro.
/// <list type="bullet">
/// <item>Inviati e segnati a mano: contano la data di invio (giorno, ora italiana).</item>
/// <item>Da inviare e arretrati (prove in attesa, mai inviate a quel laboratorio): non hanno una data di invio, conta la
/// data di analisi, cioè il giorno in cui il campione va consegnato. Arretrato = data di analisi prima di ieri (come
/// l'avviso in cima alla pagina con il periodo proposto, ieri–oggi).</item>
/// </list>
/// </summary>
public static class StoricoInviiCampioni
{
    /// <summary>Righe mostrate al massimo nella pagina (l'Excel le ha tutte).</summary>
    public const int RighePagina = 2000;

    public static string Etichetta(StatoInvioCampione s) => s switch
    {
        StatoInvioCampione.DaInviare => "Da inviare",
        StatoInvioCampione.Arretrato => "Arretrato",
        StatoInvioCampione.Inviato => "Inviato per e-mail",
        StatoInvioCampione.SegnatoAMano => "Segnato a mano",
        StatoInvioCampione.SegnaturaAnnullata => "Segnato a mano – annullato",
        StatoInvioCampione.NonRiuscito => "E-mail non riuscita",
        _ => s.ToString()
    };

    public static StatoInvioCampione StatoRegistrato(bool riuscito, bool perAltraStrada, bool annullato) =>
        perAltraStrada ? (annullato ? StatoInvioCampione.SegnaturaAnnullata : StatoInvioCampione.SegnatoAMano)
                       : (riuscito ? StatoInvioCampione.Inviato : StatoInvioCampione.NonRiuscito);

    public static StatoInvioCampione StatoInAttesa(DateTime? dataAnalisi, DateTime oggi) =>
        dataAnalisi is DateTime d && d.Date < oggi.Date.AddDays(-1) ? StatoInvioCampione.Arretrato : StatoInvioCampione.DaInviare;

    public static bool NelPeriodo(DateTime? giorno, DateTime? dal, DateTime? al) =>
        giorno is DateTime g && (dal is null || g.Date >= dal.Value.Date) && (al is null || g.Date <= al.Value.Date);

    /// <summary>
    /// Filtro «Stato» della ricerca: tutti (vuoto), «inviati» (e-mail), «mano» (segnati a mano, anche annullati),
    /// «dafare» (da inviare e arretrati), «arretrati».
    /// </summary>
    public static bool StatoScelto(StatoInvioCampione s, string? filtro) => (filtro ?? "").Trim().ToLowerInvariant() switch
    {
        "inviati" => s is StatoInvioCampione.Inviato or StatoInvioCampione.NonRiuscito,
        "mano" => s is StatoInvioCampione.SegnatoAMano or StatoInvioCampione.SegnaturaAnnullata,
        "dafare" => s is StatoInvioCampione.DaInviare or StatoInvioCampione.Arretrato,
        "arretrati" => s is StatoInvioCampione.Arretrato,
        _ => true
    };

    /// <summary>
    /// Compone le righe: una per campione e invio (prove di quell'invio) e una per campione e laboratorio in attesa (solo
    /// le prove mai inviate con successo a quel laboratorio, segnature annullate escluse). Applica periodo, stato e
    /// <paramref name="filtroCliente"/> (riceve la riga, vero = tenerla). Prima quelle in attesa (arretrati, poi da
    /// inviare, per data di analisi), poi gli invii dal più recente.
    /// </summary>
    public static IReadOnlyList<RigaStoricoInvio> Componi(
        IEnumerable<ProvaInviata> inviate,
        IEnumerable<ProvaCampioneEsterno> dettagli,
        IEnumerable<ProvaCampioneEsterno> inAttesa,
        IReadOnlySet<(int IdProva, int IdLab)> giaInviate,
        DateTime? dal, DateTime? al, DateTime oggi, string? stato,
        Func<RigaStoricoInvio, bool>? filtroCliente = null)
    {
        var perProva = dettagli.GroupBy(d => d.IdProva).ToDictionary(g => g.Key, g => g.First());
        var perCampione = dettagli.GroupBy(d => d.IdCampione).ToDictionary(g => g.Key, g => g.First());
        var righe = new List<RigaStoricoInvio>();

        foreach (var g in inviate.Where(i => NelPeriodo(i.DataInvio, dal, al)).GroupBy(i => (i.IdInvio, i.IdCampione)))
        {
            var f = g.First();
            perCampione.TryGetValue(f.IdCampione, out var c);
            var prove = g.Select(i => perProva.TryGetValue(i.IdProva, out var d) ? Pulito(d.Prova) : "")
                .Where(p => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
            righe.Add(new RigaStoricoInvio(f.IdCampione, c?.NumeroCampione is { Length: > 0 } n ? n : f.NumeroCampione,
                c?.IdCliente, Pulito(c?.Cliente), Pulito(c?.Sede), f.IdLab, f.NomeLaboratorio, prove, f.DataInvio, c?.DataAnalisi,
                StatoRegistrato(f.Riuscito, f.PerAltraStrada, f.Annullato), f.IdInvio));
        }

        foreach (var g in inAttesa.Where(p => !giaInviate.Contains((p.IdProva, p.IdLabEsterno)) && NelPeriodo(p.DataAnalisi, dal, al))
                     .GroupBy(p => (p.IdCampione, p.IdLabEsterno)))
        {
            var f = g.First();
            righe.Add(new RigaStoricoInvio(f.IdCampione, f.NumeroCampione, f.IdCliente, Pulito(f.Cliente), Pulito(f.Sede),
                f.IdLabEsterno, Pulito(f.LabEsterno),
                g.Select(p => Pulito(p.Prova)).Where(p => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)
                    .Order(StringComparer.CurrentCultureIgnoreCase).ToList(),
                null, f.DataAnalisi, StatoInAttesa(f.DataAnalisi, oggi), null));
        }

        return righe
            .Where(r => StatoScelto(r.Stato, stato) && (filtroCliente is null || filtroCliente(r)))
            .OrderBy(r => r.DataInvio is null ? 0 : 1)
            .ThenBy(r => r.Stato == StatoInvioCampione.Arretrato ? 0 : 1)
            .ThenBy(r => r.DataInvio is null ? r.DataAnalisi : null)
            .ThenByDescending(r => r.DataInvio)
            .ThenBy(r => r.NumeroCampione, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string Pulito(string? s) => s?.Trim() is { Length: > 0 } t && t != "-" ? t : "";
}
