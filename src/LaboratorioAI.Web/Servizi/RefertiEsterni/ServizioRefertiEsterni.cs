using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.LaboratoriEsterni;
using LaboratorioAI.Dati.LaboratorioAI;
using LaboratorioAI.Dati.RefertiEsterni;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LaboratorioAI.Web.Servizi.RefertiEsterni;

/// <summary>Impostazioni dei referti esterni (sezione «RefertiEsterni» di appsettings).</summary>
public sealed class OpzioniRefertiEsterni
{
    public const string Sezione = "RefertiEsterni";

    /// <summary>«Spento» (predefinito), «Cartella» (solo sviluppo) o «Casella» (Microsoft Graph, tappa 4).</summary>
    public string Origine { get; set; } = "Spento";
    /// <summary>Indirizzo della casella condivisa (tappa 4).</summary>
    public string? Casella { get; set; }
    /// <summary>Cartella di file .eml/.msg letti in sviluppo. In produzione è ignorata.</summary>
    public string? CartellaEsempi { get; set; }
    /// <summary>Dove si salvano le email e i PDF ricevuti (sottocartelle anno\mese).</summary>
    public string CartellaArchivio { get; set; } = @"\\SRVMAREA\marea\LaboratorioAI\RefertiEsterni";
    /// <summary>Ogni quanti minuti si legge nelle ore di lavoro (7-20, lun-sab); fuori orario una volta l'ora.</summary>
    public int IntervalloMinuti { get; set; } = 15;

    public bool DaCartella => string.Equals(Origine, "Cartella", StringComparison.OrdinalIgnoreCase);
    public bool DaCasella => string.Equals(Origine, "Casella", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Esito della lettura di un gruppo di email.</summary>
public sealed record EsitoLetturaReferti(int Lette, int Nuove, int Referti, int GiaPresenti, int Errori, string? Messaggio);

/// <summary>
/// 29/12/2026 (referti esterni, tappa 1): legge le email dei laboratori esterni, le salva nell'archivio con l'impronta,
/// riconosce il laboratorio dal mittente e salva ogni PDF allegato come referto (anche dai .p7m firmati).
/// Le email non si toccano: una email già letta si riconosce dal Message-ID (o dall'impronta del file).
/// Lo stesso PDF arrivato di nuovo diventa «Duplicato» dell'originale, senza una seconda copia del file.
/// L'abbinamento ai campioni arriva con la tappa 2.
/// </summary>
public sealed class ServizioRefertiEsterni
{
    private readonly ContestoLaboratorioAI _ctx;
    private readonly OpzioniRefertiEsterni _opzioni;
    private readonly IWebHostEnvironment _ambiente;
    private readonly ILogger<ServizioRefertiEsterni> _log;

    public ServizioRefertiEsterni(ContestoLaboratorioAI ctx, IOptions<OpzioniRefertiEsterni> opzioni, IWebHostEnvironment ambiente,
        ILogger<ServizioRefertiEsterni> log)
    {
        _ctx = ctx; _opzioni = opzioni.Value; _ambiente = ambiente; _log = log;
    }

    public OpzioniRefertiEsterni Opzioni => _opzioni;

    /// <summary>La cartella di prova si legge solo fuori dalla produzione.</summary>
    public bool CartellaUsabile => _opzioni.DaCartella && !_ambiente.IsProduction() && !string.IsNullOrWhiteSpace(_opzioni.CartellaEsempi);

    /// <summary>Chiave della lettura in esterni.LettureCasella.</summary>
    public string ChiaveLettura => _opzioni.DaCasella ? (_opzioni.Casella ?? "casella") : "cartella:" + _opzioni.CartellaEsempi;

    // ── Lettura della cartella di prova (sviluppo) ──
    public async Task<EsitoLetturaReferti> LeggiCartellaAsync(CancellationToken ct)
    {
        if (!CartellaUsabile)
            return new EsitoLetturaReferti(0, 0, 0, 0, 0, "La lettura da cartella è spenta (o siamo in produzione).");
        var cartella = _opzioni.CartellaEsempi!;
        if (!Directory.Exists(cartella))
            return await RegistraLetturaAsync(new EsitoLetturaReferti(0, 0, 0, 0, 1, $"Cartella non trovata: {cartella}"), ct);

        var file = Directory.EnumerateFiles(cartella, "*.*", SearchOption.AllDirectories)
            .Where(f => LettoreEmail.Estensioni.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .OrderBy(f => f).ToList();
        // Le email già lette si saltano dall'impronta del file, senza rileggerle.
        var impronte = (await _ctx.MessaggiPosta.AsNoTracking().Select(m => m.ImprontaEmail).ToListAsync(ct)).ToHashSet();
        int nuove = 0, referti = 0, gia = 0, errori = 0;
        foreach (var f in file)
        {
            ct.ThrowIfCancellationRequested();
            byte[] dati;
            try { dati = await File.ReadAllBytesAsync(f, ct); }
            catch (IOException ex) { errori++; _log.LogWarning(ex, "Referti esterni: file non leggibile {File}", Path.GetFileName(f)); continue; }
            if (impronte.Contains(LettoreEmail.Impronta(dati))) { gia++; continue; }
            var esito = await ElaboraAsync(dati, Path.GetFileName(f), OrigineMessaggioPosta.Cartella, null, null, ct);
            if (esito.Nuovo) { nuove++; referti += esito.Referti; } else gia++;
            if (esito.Errore) errori++;
        }
        return await RegistraLetturaAsync(new EsitoLetturaReferti(file.Count, nuove, referti, gia, errori, null), ct);
    }

    private async Task<EsitoLetturaReferti> RegistraLetturaAsync(EsitoLetturaReferti esito, CancellationToken ct)
    {
        var chiave = ChiaveLettura.Length > 500 ? ChiaveLettura[..500] : ChiaveLettura;
        var l = await _ctx.LettureCasella.FirstOrDefaultAsync(x => x.Casella == chiave, ct);
        if (l is null) { l = new LetturaCasella { Casella = chiave }; _ctx.LettureCasella.Add(l); }
        l.DataUltimaLettura = DateTime.UtcNow;
        l.MessaggiUltimaLettura = esito.Nuove;
        if (esito.Messaggio is not null) { l.DataUltimoErrore = DateTime.UtcNow; l.UltimoErrore = Tronca(esito.Messaggio, 2000); }
        await _ctx.SaveChangesAsync(ct);
        return esito;
    }

    public sealed record EsitoElaborazione(bool Nuovo, int Referti, bool Errore, int? IdMessaggio, string Descrizione);

    /// <summary>Elabora un'email (byte del file .eml/.msg o MIME da Graph).</summary>
    public async Task<EsitoElaborazione> ElaboraAsync(byte[] contenuto, string? nomeFile, OrigineMessaggioPosta origine,
        string? idGraph, int? idUtente, CancellationToken ct)
    {
        var impronta = LettoreEmail.Impronta(contenuto);
        EmailLetta email;
        try { email = LettoreEmail.Leggi(contenuto); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Referti esterni: email non leggibile {File}", nomeFile);
            if (await _ctx.MessaggiPosta.AnyAsync(m => m.ImprontaEmail == impronta, ct))
                return new EsitoElaborazione(false, 0, true, null, "Email non leggibile, già registrata.");
            var errata = new MessaggioPosta
            {
                Origine = origine, IdGraph = idGraph, InternetMessageId = "sha256:" + impronta, Mittente = "", DominioMittente = "",
                DataRicezione = DateTime.UtcNow, DataLettura = DateTime.UtcNow, Esito = EsitoMessaggioPosta.Errore,
                Messaggio = Tronca("Email non leggibile: " + ex.Message, 1000), NomeFileOrigine = Tronca(nomeFile, 260),
                ImprontaEmail = impronta, IdUtente = idUtente
            };
            errata.PercorsoEmail = SalvaFile(contenuto, DateTime.UtcNow, $"email_{impronta[..12]}", Path.GetExtension(nomeFile ?? ".eml"));
            _ctx.MessaggiPosta.Add(errata);
            await _ctx.SaveChangesAsync(ct);
            return new EsitoElaborazione(true, 0, true, errata.IdMessaggioPosta, "Email non leggibile.");
        }

        var esistente = await _ctx.MessaggiPosta.AsNoTracking()
            .FirstOrDefaultAsync(m => m.InternetMessageId == email.InternetMessageId || m.ImprontaEmail == impronta, ct);
        if (esistente is not null)
            return new EsitoElaborazione(false, 0, false, esistente.IdMessaggioPosta, "Email già letta.");

        var messaggio = new MessaggioPosta
        {
            Origine = origine, IdGraph = idGraph, InternetMessageId = email.InternetMessageId,
            Mittente = Tronca(MittentiLaboratori.PulisciIndirizzo(email.Mittente), 320)!,
            DominioMittente = Tronca(MittentiLaboratori.Dominio(email.Mittente), 255)!,
            Oggetto = Tronca(email.Oggetto, 500), DataRicezione = email.DataUtc, DataLettura = DateTime.UtcNow,
            NomeFileOrigine = Tronca(nomeFile, 260), ImprontaEmail = impronta, IdUtente = idUtente
        };
        var estensione = nomeFile is not null && Path.GetExtension(nomeFile).Equals(".msg", StringComparison.OrdinalIgnoreCase) ? ".msg" : ".eml";
        messaggio.PercorsoEmail = SalvaFile(contenuto, email.DataUtc, $"email_{impronta[..12]}", estensione);

        var nReferti = await ApplicaLaboratorioEPdfAsync(messaggio, email, ct);
        _ctx.MessaggiPosta.Add(messaggio);
        await _ctx.SaveChangesAsync(ct);
        _log.LogInformation("Referti esterni: email {Id} da {Dominio}: {Esito}, {N} referti.",
            messaggio.IdMessaggioPosta, messaggio.DominioMittente, messaggio.Esito, nReferti);
        return new EsitoElaborazione(true, nReferti, false, messaggio.IdMessaggioPosta, Descrivi(messaggio.Esito, nReferti));
    }

    /// <summary>
    /// Rielabora le email con mittente non riconosciuto (dopo aver aggiunto un dominio): rilegge la copia in archivio.
    /// </summary>
    public async Task<int> RielaboraNonRiconosciuteAsync(CancellationToken ct)
    {
        var daRifare = await _ctx.MessaggiPosta
            .Where(m => m.Esito == EsitoMessaggioPosta.MittenteNonRiconosciuto && m.PercorsoEmail != null)
            .ToListAsync(ct);
        int riconosciute = 0;
        foreach (var m in daRifare)
        {
            byte[] dati;
            try { dati = await File.ReadAllBytesAsync(m.PercorsoEmail!, ct); }
            catch (IOException ex) { _log.LogWarning(ex, "Referti esterni: copia dell'email {Id} non leggibile.", m.IdMessaggioPosta); continue; }
            var email = LettoreEmail.Leggi(dati);
            await ApplicaLaboratorioEPdfAsync(m, email, ct);
            if (m.Esito != EsitoMessaggioPosta.MittenteNonRiconosciuto) riconosciute++;
            await _ctx.SaveChangesAsync(ct);
        }
        return riconosciute;
    }

    private async Task<int> ApplicaLaboratorioEPdfAsync(MessaggioPosta messaggio, EmailLetta email, CancellationToken ct)
    {
        var contatti = await _ctx.ContattiLaboratoriEsterni.AsNoTracking()
            .Where(c => c.Attivo && c.DominiMittente != null)
            .Select(c => new { c.IdLabEsternoArcLab, c.NomeLaboratorio, c.DominiMittente })
            .ToListAsync(ct);
        var idLab = MittentiLaboratori.Riconosci(messaggio.Mittente, contatti.Select(c => (c.IdLabEsternoArcLab, c.DominiMittente)));
        if (idLab is null)
        {
            messaggio.Esito = EsitoMessaggioPosta.MittenteNonRiconosciuto;
            messaggio.Messaggio = Tronca($"Il dominio «{messaggio.DominioMittente}» non è tra i domini dei laboratori." +
                (email.Pdf.Count > 0 ? $" Allegati PDF: {email.Pdf.Count}." : ""), 1000);
            return 0;
        }
        messaggio.IdLabEsternoArcLab = idLab;
        messaggio.NomeLaboratorio = contatti.First(c => c.IdLabEsternoArcLab == idLab).NomeLaboratorio;

        var avvisi = new List<string>(email.Avvisi);
        int n = 0;
        foreach (var allegato in email.Pdf)
        {
            var improntaPdf = LettoreEmail.Impronta(allegato.Pdf);
            var originale = await _ctx.RefertiEsterni.AsNoTracking()
                .Where(r => r.ImprontaSha256 == improntaPdf && !r.Annullato && r.Stato != StatoRefertoEsterno.Duplicato)
                .OrderBy(r => r.IdRefertoEsterno).FirstOrDefaultAsync(ct)
                ?? messaggio.Referti.FirstOrDefault(r => r.ImprontaSha256 == improntaPdf);
            var referto = new RefertoEsterno
            {
                IdLabEsternoArcLab = idLab, NomeLaboratorio = messaggio.NomeLaboratorio, DataArrivo = messaggio.DataRicezione,
                NomeFile = Tronca(allegato.NomeFile, 260)!, Dimensione = allegato.Pdf.LongLength, ImprontaSha256 = improntaPdf,
                FirmatoP7m = allegato.FirmatoP7m
            };
            if (originale is not null)
            {
                referto.Stato = StatoRefertoEsterno.Duplicato;
                referto.IdRefertoOriginale = originale.IdRefertoEsterno == 0 ? null : originale.IdRefertoEsterno;
                referto.PercorsoFile = originale.PercorsoFile;   // nessuna seconda copia del file
                referto.Note = "Stesso PDF già arrivato" + (originale.IdRefertoEsterno == 0 ? " nella stessa email." : $" (referto {originale.IdRefertoEsterno}).");
            }
            else
            {
                referto.Stato = StatoRefertoEsterno.DaAbbinare;
                referto.PercorsoFile = SalvaFile(allegato.Pdf, messaggio.DataRicezione, $"referto_{improntaPdf[..12]}", ".pdf");
                n++;
            }
            messaggio.Referti.Add(referto);
        }
        messaggio.Esito = email.Pdf.Count > 0 ? EsitoMessaggioPosta.ConReferti : EsitoMessaggioPosta.SenzaPdf;
        messaggio.Messaggio = avvisi.Count > 0 ? Tronca(string.Join(" ", avvisi), 1000) : null;
        return n;
    }

    /// <summary>Salva un file nell'archivio (anno\mese); se c'è già un file con lo stesso nome lo lascia (stesso contenuto).</summary>
    private string SalvaFile(byte[] dati, DateTime dataUtc, string nomeBase, string estensione)
    {
        var cartella = Path.Combine(_opzioni.CartellaArchivio, dataUtc.ToLocalTime().ToString("yyyy"), dataUtc.ToLocalTime().ToString("MM"));
        Directory.CreateDirectory(cartella);
        var percorso = Path.Combine(cartella, $"{dataUtc.ToLocalTime():yyyyMMdd_HHmmss}_{nomeBase}{estensione}");
        if (!File.Exists(percorso)) File.WriteAllBytes(percorso, dati);
        return percorso;
    }

    private static string Descrivi(EsitoMessaggioPosta esito, int referti) => esito switch
    {
        EsitoMessaggioPosta.ConReferti => referti > 0 ? $"Email letta: {referti} referti nuovi." : "Email letta: PDF già arrivati (duplicati).",
        EsitoMessaggioPosta.SenzaPdf => "Email letta: nessun PDF allegato.",
        EsitoMessaggioPosta.MittenteNonRiconosciuto => "Email letta: mittente non tra i domini dei laboratori.",
        _ => "Email non leggibile."
    };

    private static string? Tronca(string? s, int max) => s is null ? null : s.Length > max ? s[..max] : s;
}
