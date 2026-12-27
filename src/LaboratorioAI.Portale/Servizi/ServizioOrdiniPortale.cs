using LaboratorioAI.Core.Servizi;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Documenti;
using Microsoft.EntityFrameworkCore;
using LaboratorioAI.Core.PubblicazionePortale;
using LaboratorioAI.Dati.Portale;

namespace LaboratorioAI.Portale.Servizi;

/// <summary>
/// Ordini di accettazione sul portale (18/11/2026): elenco dei lotti ricevuti del cliente e PDF dell'Ordine, lo stesso
/// documento dell'anteprima di LaboratorioAI (stesso repository e stesso generatore). Destinato a sostituire la
/// pubblicazione di Palomar. I privati (MAF2) restano solo in LaboratorioAI. Sola lettura su ArcLab.
/// Revisione delle Condizioni: quella pubblicata in vigore alla data di ricezione del lotto (Condizioni e firme), se
/// registrata; altrimenti quella delle impostazioni, come in LaboratorioAI.
/// </summary>
public class ServizioOrdiniPortale
{
    // Stesse chiavi e valori predefiniti di OrdiniAccettazioneController (Web).
    private const string ChiaveRevisione = "Preventivi.RevisioneCondizioni";
    private const string RevisioneDefault = "Mod. Com. 05 Rev. 19";
    private const string ChiaveModuloOA = "OrdineAccettazione.ModuloRevisione";
    private const string ModuloDefault = "Mod. Acc. 01 Rev. 0 del 16/09/2026";

    public record Documento(byte[] Contenuto, string NomeFile);

    private readonly IRepositoryOrdineAccettazione _repo;
    private readonly IGeneratoreOrdineAccettazione _generatore;
    private readonly IRepositoryAnagrafiche _anagrafiche;
    private readonly ContestoLaboratorioAI _ctx;
    private readonly IWebHostEnvironment _ambiente;
    private readonly IFonteLaboratoriPerCliente _laboratori;
    private readonly ServizioSezioniPortale _sezioni;
    private readonly ILogger<ServizioOrdiniPortale> _log;

    public ServizioOrdiniPortale(IRepositoryOrdineAccettazione repo, IGeneratoreOrdineAccettazione generatore,
        IRepositoryAnagrafiche anagrafiche, ContestoLaboratorioAI ctx, IWebHostEnvironment ambiente, IFonteLaboratoriPerCliente laboratori,
        ServizioSezioniPortale sezioni, ILogger<ServizioOrdiniPortale> log)
    {
        _repo = repo; _generatore = generatore; _anagrafiche = anagrafiche; _ctx = ctx; _ambiente = ambiente; _laboratori = laboratori;
        _sezioni = sezioni; _log = log;
    }

    /// <summary>
    /// 20/12/2026 (modo manuale, «Pubblicazione nel portale»): versione corrente visibile dei lotti indicati, per lotto.
    /// </summary>
    private async Task<Dictionary<int, PubblicazioneOrdinePortale>> PubblicatiAsync(IReadOnlyCollection<int> idLotti, CancellationToken ct)
    {
        var ids = idLotti.Distinct().ToList();
        var righe = await _ctx.PubblicazioniOrdiniPortale.AsNoTracking().Where(p => ids.Contains(p.IdLotto)).ToListAsync(ct);
        return righe.GroupBy(r => r.IdLotto).Select(g => MotorePubblicazionePortale.Stato(g))
            .Where(st => st.Visibile).ToDictionary(st => st.Corrente!.IdLotto, st => st.Corrente!);
    }

    /// <summary>Lotti ricevuti dal cliente nel periodo (al massimo 2000, i più recenti), filtrabili per insediamento e codice lotto.</summary>
    public async Task<IReadOnlyList<LottoCandidato>> LottiAsync(int idCliente, DateTime? dal, DateTime? al, int? idInsediamento,
        string? codLotto, CancellationToken ct)
    {
        var lotti = await _repo.LottiRicevutiAsync(dal?.Date, al?.Date.AddDays(1), new FiltroLotti(idCliente, idInsediamento), ct);
        var cod = codLotto?.Trim();
        var elenco = string.IsNullOrEmpty(cod) ? lotti : lotti.Where(l => l.CodLotto.Contains(cod, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!await _sezioni.OrdiniManualiAsync(ct)) return elenco;
        // Modo manuale: solo i lotti pubblicati (versione corrente non ritirata), sempre «pronti» (il PDF è già fatto).
        var pubblicati = await PubblicatiAsync(elenco.Select(l => l.IdLotto).ToList(), ct);
        return elenco.Where(l => pubblicati.ContainsKey(l.IdLotto))
            .Select(l => l with { NumeroCampioni = pubblicati[l.IdLotto].NumeroCampioni, CampioniConParametri = pubblicati[l.IdLotto].NumeroCampioni })
            .ToList();
    }

    /// <summary>
    /// PDF dell'Ordine del lotto, solo se il lotto è del cliente indicato (null = operatore senza vincolo), non è di un
    /// privato ed è pronto. Restituisce un messaggio d'errore al posto del documento.
    /// </summary>
    public async Task<(Documento? Documento, string? Errore)> DocumentoAsync(int idLotto, int? idCliente, CancellationToken ct)
    {
        if (await _sezioni.OrdiniManualiAsync(ct))
        {
            // Modo manuale: il PDF fisso della versione pubblicata, solo se è del cliente indicato.
            var pubblicati = await PubblicatiAsync(new[] { idLotto }, ct);
            if (!pubblicati.TryGetValue(idLotto, out var v) || (idCliente is not null && v.IdClienteArcLab != idCliente))
                return (null, "Ordine non trovato.");
            if (!File.Exists(v.PercorsoFile))
            {
                _log.LogError("PDF dell'Ordine pubblicato non trovato: lotto {IdLotto} versione {Versione} ({Percorso}).", idLotto, v.Versione, v.PercorsoFile);
                return (null, "L'Ordine non è disponibile in questo momento: riprova più tardi o contatta MARE.A.");
            }
            // 27/12/2026 (tappa 1 della sicurezza del portale): il file deve avere la stessa impronta SHA-256 registrata alla
            // pubblicazione; se è stato cambiato o rovinato non si consegna.
            var contenuto = await File.ReadAllBytesAsync(v.PercorsoFile, ct);
            var impronta = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(contenuto));
            if (!string.Equals(impronta, v.HashPdf, StringComparison.OrdinalIgnoreCase))
            {
                _log.LogError("PDF dell'Ordine pubblicato con impronta diversa: lotto {IdLotto} versione {Versione} ({Percorso}). Registrata {Attesa}, trovata {Trovata}.",
                    idLotto, v.Versione, v.PercorsoFile, v.HashPdf, impronta);
                return (null, "L'Ordine non è disponibile in questo momento: riprova più tardi o contatta MARE.A.");
            }
            return (new Documento(contenuto, v.NomeFile), null);
        }

        var ordine = await _repo.LeggiPerLottoAsync(idLotto, ct);
        // Lotto inesistente o di un altro cliente: stessa risposta, per non rivelare quali lotti esistono.
        if (ordine is null || (idCliente is not null && ordine.IdClienteArcLab != idCliente) || GeneratoreOrdineAccettazione.EPrivato(ordine))
            return (null, "Ordine non trovato.");
        if (!ordine.Pronto)
            return (null, $"L'Ordine del lotto {ordine.CodLotto} è in preparazione: riprova più tardi.");

        ordine.RevisioneCondizioni = await RevisioneAllaDataAsync(ordine.DataRicezione ?? DateTime.Today, ct);
        ordine.RiferimentoModulo = await ConfigAsync(ChiaveModuloOA, ModuloDefault, ct);
        var insediamenti = ordine.IdClienteArcLab is int idc
            ? await _anagrafiche.InsediamentiConEmailAsync(idc, ct)
            : Array.Empty<InsediamentoContatto>();

        var pdf = _generatore.GeneraPdf(ordine, _ambiente.WebRootPath, insediamenti, await _laboratori.CaricaAsync(ct));
        return (new Documento(pdf, _generatore.NomeFile(ordine, "pdf")), null);
    }

    /// <summary>Revisione pubblicata delle Condizioni in vigore alla data; se non registrata, quella delle impostazioni.</summary>
    private async Task<string> RevisioneAllaDataAsync(DateTime data, CancellationToken ct)
    {
        var codice = await _ctx.RevisioniCondizioni.AsNoTracking()
            .Where(r => r.Attivo && r.Stato == StatoRevisioneCondizioni.Pubblicata && r.DataEntrataVigore != null && r.DataEntrataVigore <= data)
            .OrderByDescending(r => r.DataEntrataVigore).ThenByDescending(r => r.NumeroRevisione)
            .Select(r => r.Codice).FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(codice) ? await ConfigAsync(ChiaveRevisione, RevisioneDefault, ct) : codice;
    }

    private async Task<string> ConfigAsync(string chiave, string predefinito, CancellationToken ct)
    {
        var valore = await _ctx.Configurazioni.AsNoTracking().Where(x => x.Chiave == chiave).Select(x => x.Valore).FirstOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(valore) ? predefinito : valore;
    }
}
