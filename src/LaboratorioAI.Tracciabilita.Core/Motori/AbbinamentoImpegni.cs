namespace LaboratorioAI.Tracciabilita.Core.Motori;

/// <summary>Una fornitura (bolla) di un lotto.</summary>
public sealed record FornituraDelLotto(int IdAccettazione, int IdLotto, DateOnly DataArrivo);

/// <summary>Un impegno (messa in uso) di un lotto; <c>IdAccettazione</c> è vuoto per quelli registrati prima dell'impegno per fornitura.</summary>
public sealed record ImpegnoDelLotto(int IdLottoInUso, int IdLotto, int? IdAccettazione, DateOnly Data);

/// <summary>
/// Collega ogni impegno alla sua fornitura (bolla). Gli impegni che hanno già la fornitura la tengono. Gli altri (importati
/// dal vecchio programma, dove ogni arrivo aveva il suo impegno) si abbinano in ordine di data alle forniture ancora libere
/// dello stesso lotto: il primo impegno alla prima bolla, il secondo alla seconda, e così via. Si preferisce una bolla già
/// arrivata alla data dell'impegno; se non c'è si prende comunque la prima libera. Funzione pura, senza accesso al db.
/// </summary>
public static class AbbinamentoImpegni
{
    /// <returns>Per ogni impegno, la fornitura abbinata (vuota se il lotto non ha forniture o sono finite).</returns>
    public static Dictionary<int, int?> Abbina(IEnumerable<FornituraDelLotto> forniture, IEnumerable<ImpegnoDelLotto> impegni)
    {
        var perLotto = forniture.GroupBy(f => f.IdLotto)
            .ToDictionary(g => g.Key, g => g.OrderBy(f => f.DataArrivo).ThenBy(f => f.IdAccettazione).ToList());
        var esito = new Dictionary<int, int?>();
        foreach (var gruppo in impegni.GroupBy(i => i.IdLotto))
        {
            var sue = perLotto.TryGetValue(gruppo.Key, out var l) ? l : new List<FornituraDelLotto>();
            var valide = sue.Select(f => f.IdAccettazione).ToHashSet();
            var usate = new HashSet<int>();
            foreach (var i in gruppo)
                if (i.IdAccettazione is { } a && valide.Contains(a) && usate.Add(a)) esito[i.IdLottoInUso] = a;
            foreach (var i in gruppo.Where(x => !esito.ContainsKey(x.IdLottoInUso)).OrderBy(x => x.Data).ThenBy(x => x.IdLottoInUso))
            {
                var scelta = sue.FirstOrDefault(f => !usate.Contains(f.IdAccettazione) && f.DataArrivo <= i.Data)
                             ?? sue.FirstOrDefault(f => !usate.Contains(f.IdAccettazione));
                if (scelta is null) { esito[i.IdLottoInUso] = null; continue; }
                usate.Add(scelta.IdAccettazione);
                esito[i.IdLottoInUso] = scelta.IdAccettazione;
            }
        }
        return esito;
    }
}
