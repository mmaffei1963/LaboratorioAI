using LaboratorioAI.Core.Direzione;
using LaboratorioAI.Core.Entita;
using Xunit;
using M = LaboratorioAI.Core.Direzione.MotoreAnalisiInterneEsterne;
using Q = LaboratorioAI.Core.Direzione.MotoreQuoteEsterne;

namespace LaboratorioAI.Core.Tests;

/// <summary>21/12/2026 — Analisi interne ed esterne: valori reali (docs/definizioni/definizione-analisi-interne-esterne.md).</summary>
public class AnalisiInterneEsterneTest
{
    private const int Epta = 1403269539;
    private const int Sicural = 1679914393;
    private static readonly DateTime Oggi = new(2026, 12, 21);

    private static MetodoControllo Met(int ctrl, int metodo, int? lab, decimal? prezzo) =>
        new(ctrl, "Controllo " + ctrl, metodo, lab, lab is null ? null : "Lab " + lab, prezzo);

    // ── Quota del controllo ──

    [Fact]
    public void Quota_sul_prezzo_di_listino_non_sul_numero_dei_metodi()
    {
        var q = Q.CalcolaControllo([Met(1, 10, null, 30m), Met(1, 11, null, 30m), Met(1, 12, Epta, 40m)]);
        Assert.Equal(0.4m, q.Quota);
        Assert.Equal(0.4m, q.Laboratori[Epta]);
        Assert.Equal(100m, q.PrezzoListino);
        Assert.Equal(0, q.MetodiSenzaPrezzo);
    }

    [Fact]
    public void Quota_divisa_tra_piu_laboratori()
    {
        var q = Q.CalcolaControllo([Met(1, 10, null, 50m), Met(1, 11, Epta, 30m), Met(1, 12, Sicural, 20m)]);
        Assert.Equal(0.5m, q.Quota);
        Assert.Equal(0.3m, q.Laboratori[Epta]);
        Assert.Equal(0.2m, q.Laboratori[Sicural]);
    }

    [Fact]
    public void Id_laboratorio_zero_o_vuoto_e_interno_negativo_e_esterno()
    {
        var q = Q.CalcolaControllo([Met(1, 10, 0, 50m), Met(1, 11, null, 25m), Met(1, 12, -867474552, 25m)]);
        Assert.Equal(0.25m, q.Quota);
        Assert.True(q.Laboratori.ContainsKey(-867474552));
    }

    [Fact]
    public void Metodi_senza_prezzo_quota_sugli_altri()
    {
        var q = Q.CalcolaControllo([Met(1, 10, null, 60m), Met(1, 11, Epta, 40m), Met(1, 12, Epta, null)]);
        Assert.Equal(0.4m, q.Quota);
        Assert.Equal(1, q.MetodiSenzaPrezzo);
        Assert.False(q.SenzaPrezzi);
    }

    [Fact]
    public void Nessun_prezzo_quota_sul_numero_dei_metodi()
    {
        var q = Q.CalcolaControllo([Met(1, 10, null, null), Met(1, 11, Epta, 0m), Met(1, 12, Epta, null), Met(1, 13, null, null)]);
        Assert.Equal(0.5m, q.Quota);
        Assert.True(q.SenzaPrezzi);
    }

    [Fact]
    public void Impronta_cambia_coi_metodi_e_i_laboratori_non_coi_prezzi()
    {
        var a = Q.Impronta([Met(1, 10, null, 30m), Met(1, 11, Epta, 40m)]);
        Assert.Equal(a, Q.Impronta([Met(1, 11, Epta, 99m), Met(1, 10, null, 1m)]));
        Assert.NotEqual(a, Q.Impronta([Met(1, 10, null, 30m), Met(1, 11, Sicural, 40m)]));
        Assert.NotEqual(a, Q.Impronta([Met(1, 10, null, 30m), Met(1, 11, Epta, 40m), Met(1, 12, null, 5m)]));
    }

    // ── Decisione notturna ──

    private static QuotaInVigore InVigore(QuotaCalcolataControllo c, OrigineQuotaEsterna o = OrigineQuotaEsterna.Calcolata, DateTime? dal = null, decimal? quota = null) =>
        new(o, dal ?? new DateTime(2000, 1, 1), quota ?? c.Quota, c.Laboratori, c.PrezzoListino, c.Impronta);

    [Fact]
    public void Prima_volta_riga_valida_da_sempre()
    {
        var c = Q.CalcolaControllo([Met(1, 10, Epta, 10m)]);
        Assert.Equal(AzioneQuota.Prima, Q.Decidi(null, false, c, Oggi));
    }

    [Fact]
    public void Niente_cambia_niente_da_fare()
    {
        var c = Q.CalcolaControllo([Met(1, 10, Epta, 10m), Met(1, 11, null, 10m)]);
        Assert.Equal(AzioneQuota.Nessuna, Q.Decidi(InVigore(c), true, c, Oggi));
    }

    [Fact]
    public void Prezzo_cambiato_riga_nuova_da_oggi()
    {
        var prima = Q.CalcolaControllo([Met(1, 10, Epta, 10m), Met(1, 11, null, 10m)]);
        var dopo = Q.CalcolaControllo([Met(1, 10, Epta, 30m), Met(1, 11, null, 10m)]);
        Assert.Equal(AzioneQuota.NuovaRiga, Q.Decidi(InVigore(prima), true, dopo, Oggi));
        Assert.Equal(AzioneQuota.AggiornaRigaDiOggi, Q.Decidi(InVigore(prima, dal: Oggi), true, dopo, Oggi));
    }

    [Fact]
    public void Correzione_manuale_resta_se_cambia_solo_il_prezzo_decade_se_cambiano_i_metodi()
    {
        var prima = Q.CalcolaControllo([Met(1, 10, Epta, 10m), Met(1, 11, null, 10m)]);
        var manuale = InVigore(prima, OrigineQuotaEsterna.Manuale, quota: 0.8m);
        Assert.Equal(AzioneQuota.Nessuna, Q.Decidi(manuale, true, Q.CalcolaControllo([Met(1, 10, Epta, 50m), Met(1, 11, null, 10m)]), Oggi));
        Assert.Equal(AzioneQuota.DecadeCorrezione, Q.Decidi(manuale, true, Q.CalcolaControllo([Met(1, 10, Epta, 10m), Met(1, 11, Sicural, 10m)]), Oggi));
    }

    [Fact]
    public void Quota_valida_alla_data()
    {
        var righe = new[]
        {
            new PeriodoQuotaControllo(1, 5, new DateTime(2000, 1, 1), new DateTime(2025, 6, 30), 0.2m, 100m, new Dictionary<int, decimal>()),
            new PeriodoQuotaControllo(2, 5, new DateTime(2025, 7, 1), null, 0.6m, 100m, new Dictionary<int, decimal>()),
        };
        Assert.Equal(0.2m, Q.ValidaIl(righe, new DateTime(2025, 6, 30), x => x.Dal, x => x.Al, x => x.Id)!.Quota);
        Assert.Equal(0.6m, Q.ValidaIl(righe, new DateTime(2025, 7, 1), x => x.Dal, x => x.Al, x => x.Id)!.Quota);
    }

    // ── Abbinamenti per nome ──

    [Theory]
    [InlineData("EPTA NORD Srl ", "EPTA NORD S.R.L.", true)]
    [InlineData("Centro Ricerche Marine ", "FONDAZIONE CENTRO RICERCHE MARINE", true)]
    [InlineData("Centro Ricerche Marine ", "CENTRO DI ASSISTENZA FISCALE", false)]
    [InlineData("WHITE LAB - L.A.V. srl ", "L.A.V. S.R.L.", true)]
    [InlineData("Gruppo C.S.A. Spa", "GRUPPO C.S.A. S.P.A.", true)]
    [InlineData("BioAgriFood S.r.l. A Socio Unico", "BIOAGRIFOOD S.R.L.", true)]
    [InlineData("IZS delle Venezie ", "ISTITUTO ZOOPROFILATTICO SPERIMENTALE", true)]
    [InlineData("ARPAM ", "ARPA MARCHE DIREZIONE GENERALE", true)]
    [InlineData("Green Analytics Srl", "LIFEANALYTICS FIRENZE S.R.L.", false)]
    public void Stesso_nome(string lab, string fornitore, bool atteso) => Assert.Equal(atteso, Q.StessoNome(lab, fornitore));

    [Fact]
    public void Abbinamenti_dubbi_da_verificare_e_fornitori_senza_laboratorio()
    {
        var labs = new[]
        {
            new Q.LaboratorioArcLab(Epta, "EPTA NORD Srl ", true),
            new Q.LaboratorioArcLab(1, "WHITE LAB - L.A.V. srl ", true),
            new Q.LaboratorioArcLab(2, "WHITE LAB S.r.l. ", true),
        };
        var forn = new[]
        {
            new Q.FornitoreEst("0413", "EPTA NORD S.R.L.", 2026),
            new Q.FornitoreEst("0786", "WHITE LAB S.R.L.", 2025),
            new Q.FornitoreEst("0335", "OMEGA LABORATORIES, INC.", 2026),
            new Q.FornitoreEst("0637", "CONSAL S.A.S.", 2021),
        };
        var p = Q.ProponiAbbinamenti(labs, forn, 2024);
        Assert.Contains(p, a => a.IdLab == Epta && a.Codice == "0413" && !a.DaVerificare);
        Assert.Equal(2, p.Count(a => a.Codice == "0786" && a.DaVerificare));
        Assert.Contains(p, a => a.IdLab is null && a.Codice == "0335" && a.DaVerificare);
        Assert.DoesNotContain(p, a => a.Codice == "0637");
    }

    // ── Calcolo del periodo ──

    [Fact]
    public void Numeri_di_certificato_nella_descrizione()
    {
        var c = M.Certificati("Analisi di laboratorio. Rif cert. n. 8420-03-47A25,8420-02-46a25 e 1416-01-89A25");
        Assert.Equal(["8420-03-47A25", "8420-02-46A25", "1416-01-89A25"], c);
        Assert.Empty(M.Certificati("Importo forfetario II parte saldo 2025"));
        // Legionella: numero lungo.
        Assert.Equal(["12000134-04-54A25", "12000134-05-55A25"], M.Certificati("Rif cert. n. 12000134-04-54A25,12000134-05-55A25,120001"));
    }

    private static DatiAnalisiInterneEsterne Dati(IReadOnlyList<RigaVenditaAnalisi> vendite, decimal ricaviAna = 1000m, decimal ricaviAne = 500m) => new()
    {
        Dal = new DateTime(2025, 1, 1), Al = new DateTime(2025, 12, 31),
        RicaviVoci = new Dictionary<string, (string, decimal)> { ["ANA"] = ("analisi", ricaviAna), ["ANE"] = ("esterne", ricaviAne) },
        VociEsterneOggi = new HashSet<string> { "ANE" },
        Vendite = vendite,
        Certificati =
        [
            new CertificatoControllo("1-01-01A25", new DateTime(2025, 3, 1), 10),
            new CertificatoControllo("2-01-01A25", new DateTime(2025, 3, 1), 20),
            new CertificatoControllo("3-01-01A25", new DateTime(2025, 9, 1), 10),
        ],
        Quote =
        [
            new PeriodoQuotaControllo(1, 10, new DateTime(2000, 1, 1), new DateTime(2025, 6, 30), 0.25m, 100m, new Dictionary<int, decimal> { [Epta] = 0.25m }),
            new PeriodoQuotaControllo(2, 10, new DateTime(2025, 7, 1), null, 0.5m, 100m, new Dictionary<int, decimal> { [Epta] = 0.5m }),
            new PeriodoQuotaControllo(3, 20, new DateTime(2000, 1, 1), null, 1m, 300m, new Dictionary<int, decimal> { [Sicural] = 1m }),
        ],
        CostiInterni = 600m,
        CostiEsterni = [new CostoFornitoreMese("0413", "EPTA NORD", 2025, 3, 100m), new CostoFornitoreMese("0821", "SICURAL", 2025, 4, 200m)],
        Abbinamenti = [new AbbinamentoFornitore(Epta, "EPTA", "0413", "EPTA NORD", false), new AbbinamentoFornitore(Sicural, "SICURAL", "0821", "SICURAL", false)],
        NomiLaboratori = new Dictionary<int, string> { [Epta] = "EPTA NORD Srl", [Sicural] = "SICURAL" },
    };

    [Fact]
    public void Quota_della_voce_dalle_righe_e_storico_alla_data_del_certificato()
    {
        var r = M.Calcola(Dati(
        [
            new RigaVenditaAnalisi("ANA", new DateTime(2025, 4, 1), 100m, "Rif cert. n. 1-01-01A25"),  // quota di allora: 25%
            new RigaVenditaAnalisi("ANA", new DateTime(2025, 10, 1), 100m, "Rif cert. n. 3-01-01A25"), // quota nuova: 50%
            new RigaVenditaAnalisi("ANE", new DateTime(2025, 4, 1), 100m, "Rif cert. n. 2-01-01A25"),
        ]));
        var ana = r.Voci.Single(v => v.Voce == "ANA");
        Assert.Equal(0.375m, ana.Quota);
        Assert.Equal(375m, ana.RicaviEsterni);
        Assert.Equal(0m, ana.PesoStimato);
        Assert.Equal(1m, r.Voci.Single(v => v.Voce == "ANE").Quota);
        Assert.Equal(875m, r.RicaviEsterni);
        Assert.Equal(500m, r.RicaviEsterniOggi);
        Assert.Equal(875m - 300m, r.MargineEsterne);
        Assert.Equal(625m - 600m, r.MargineInterne);
        var epta = r.Gruppi.Single(g => g.Laboratori.Contains(Epta));
        Assert.Equal(375m, epta.Ricavi);
        Assert.Equal(100m, epta.Costi);
    }

    [Fact]
    public void Righe_senza_certificati_prendono_la_media_della_voce_e_sono_stimate()
    {
        var r = M.Calcola(Dati(
        [
            new RigaVenditaAnalisi("ANA", new DateTime(2025, 4, 1), 100m, "Rif cert. n. 1-01-01A25"),
            new RigaVenditaAnalisi("ANA", new DateTime(2025, 4, 1), 300m, "Forfait annuale"),
        ]));
        var ana = r.Voci.Single(v => v.Voce == "ANA");
        Assert.Equal(0.25m, ana.Quota);
        Assert.Equal(0.75m, ana.PesoStimato);
        // ANE senza righe: 100% esterna (voce esterna oggi), tutta stimata, laboratorio non determinato.
        var ane = r.Voci.Single(v => v.Voce == "ANE");
        Assert.Equal(1m, ane.Quota);
        Assert.Equal(1m, ane.PesoStimato);
        Assert.Contains(r.Gruppi, g => g.Chiave == M.ChiaveNonDeterminato && g.Ricavi == 500m);
    }

    [Fact]
    public void Piu_certificati_pesati_sul_listino_del_controllo()
    {
        // Controllo 10 (25%, peso 100) e 20 (100%, peso 300): (25 + 300) / 400 = 81,25%.
        var r = M.Calcola(Dati([new RigaVenditaAnalisi("ANA", new DateTime(2025, 4, 1), 100m, "Rif cert. n. 1-01-01A25,2-01-01A25")]));
        Assert.Equal(0.8125m, r.Voci.Single(v => v.Voce == "ANA").Quota);
    }

    [Fact]
    public void Laboratori_e_fornitori_collegati_diventano_un_gruppo()
    {
        var d = Dati([]);
        d = new DatiAnalisiInterneEsterne
        {
            Dal = d.Dal, Al = d.Al, RicaviVoci = d.RicaviVoci, VociEsterneOggi = d.VociEsterneOggi, Certificati = d.Certificati, Quote = d.Quote,
            CostiInterni = 0m, NomiLaboratori = new Dictionary<int, string> { [1] = "WHITE LAB - L.A.V.", [2] = "WHITE LAB S.r.l." },
            CostiEsterni = [new CostoFornitoreMese("0786", "WHITE LAB", 2025, 1, 10m), new CostoFornitoreMese("0134", "L.A.V.", 2025, 1, 5m),
                            new CostoFornitoreMese("0335", "OMEGA", 2025, 1, 7m), new CostoFornitoreMese("", "", 2025, 1, 1m)],
            Abbinamenti = [new AbbinamentoFornitore(1, "WL", "0786", "WHITE LAB", true), new AbbinamentoFornitore(2, "WL2", "0786", "WHITE LAB", true),
                           new AbbinamentoFornitore(1, "WL", "0134", "L.A.V.", false), new AbbinamentoFornitore(null, null, "0335", "OMEGA", true)],
        };
        var r = M.Calcola(d);
        var wl = r.Gruppi.Single(g => g.Laboratori.Contains(1));
        Assert.Contains(2, wl.Laboratori);
        Assert.Equal(15m, wl.Costi);
        Assert.True(wl.DaVerificare);
        Assert.Contains(r.Gruppi, g => g.Laboratori.Count == 0 && g.Costi == 7m && g.Nome.Contains("OMEGA"));
        Assert.Contains(r.Gruppi, g => g.Nome == "Fornitore non indicato" && g.Costi == 1m);
        Assert.Equal(23m, r.CostiEsterni);
    }

    [Fact]
    public void Voce_dedicata_tutta_esterna_al_suo_fornitore()
    {
        var d = Dati([new RigaVenditaAnalisi("ANA", new DateTime(2025, 4, 1), 100m, "Rif cert. n. 1-01-01A25"),
                      new RigaVenditaAnalisi("AND", new DateTime(2025, 4, 1), 50m, "Analisi droghe")]);
        var voci = new Dictionary<string, (string, decimal)>(d.RicaviVoci) { ["AND"] = ("droghe", 200m) };
        d = new DatiAnalisiInterneEsterne
        {
            Dal = d.Dal, Al = d.Al, RicaviVoci = voci, VociEsterneOggi = d.VociEsterneOggi, Vendite = d.Vendite, Certificati = d.Certificati,
            Quote = d.Quote, CostiInterni = d.CostiInterni, NomiLaboratori = d.NomiLaboratori,
            CostiEsterni = [.. d.CostiEsterni, new CostoFornitoreMese("0335", "OMEGA", 2025, 5, 80m)],
            Abbinamenti = [.. d.Abbinamenti, new AbbinamentoFornitore(null, null, "0335", "OMEGA LABORATORIES", false)],
            VociDedicate = new Dictionary<string, string> { ["AND"] = "0335" },
        };
        var r = M.Calcola(d);
        var and = r.Voci.Single(v => v.Voce == "AND");
        Assert.Equal(1m, and.Quota);
        Assert.Equal(0m, and.PesoStimato);
        Assert.Equal("OMEGA LABORATORIES", and.TuttaDi);
        var omega = r.Gruppi.Single(g => g.Fornitori.Any(f => f.StartsWith("0335")));
        Assert.Equal(200m, omega.Ricavi);
        Assert.Equal(80m, omega.Costi);
        Assert.Equal(120m, omega.Margine);
        Assert.DoesNotContain(omega.Avvisi, a => a.Contains("senza ricavi"));
    }

    [Fact]
    public void Nome_del_laboratorio_nella_descrizione_riga_tutta_sua()
    {
        var r = M.Calcola(Dati(
        [
            new RigaVenditaAnalisi("ANA", new DateTime(2025, 4, 1), 100m, "Rif cert. n. 1-01-01A25"),                       // 25% EPTA
            new RigaVenditaAnalisi("ANA", new DateTime(2025, 4, 1), 100m, "Analisi di laboratorio. Rif. rapporto di prova Sicural n. 12"),
            new RigaVenditaAnalisi("ANA", new DateTime(2025, 4, 1), 200m, "Forfait annuale"),                                 // media 25%
        ]));
        var ana = r.Voci.Single(v => v.Voce == "ANA");
        Assert.Equal(0.4375m, ana.Quota);   // (25 + 100 + 200 × 25%) / 400
        Assert.Equal(0.5m, ana.PesoStimato);
        Assert.Equal(0.25m, ana.PesoDaNome);
        Assert.Equal(250m, r.Gruppi.Single(g => g.Laboratori.Contains(Sicural)).Ricavi);
        Assert.Equal(187.5m, r.Gruppi.Single(g => g.Laboratori.Contains(Epta)).Ricavi);
    }

    [Theory]
    [InlineData("Rif. rapporto di prova Gruppo C.S.A. n. 2411841-001.", "F:LAB001")]
    [InlineData("Rif. rapporto di prova CSA n.2420328-001", "F:LAB001")]
    [InlineData("Rif. rapporto di prova Epta Nord n. 25LB0064569.", "L:1403269539")]
    [InlineData("Rif. rapporto di prova Istituto Italiano dei plastici n. 1136/2024.", "F:0800")]
    [InlineData("Importo forfetario II parte saldo 2025", null)]
    public void Laboratorio_riconosciuto_dal_nome(string descrizione, string? atteso)
    {
        var candidati = new List<M.CandidatoNome>
        {
            new("L:1403269539", Q.ParoleInOrdine("EPTA NORD Srl")),
            new("F:LAB001", Q.ParoleInOrdine("GRUPPO C.S.A. S.P.A.")),
            new("F:0800", Q.ParoleInOrdine("ISTITUTO ITALIANO DEI PLASTICI S.R.L.")),
            new("F:0821", Q.ParoleInOrdine("SICURAL S.R.L. CONSORTILE")),
        };
        Assert.Equal(atteso, M.LaboratorioNellaDescrizione(descrizione, candidati));
    }
}
