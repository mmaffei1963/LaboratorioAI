using LaboratorioAI.Core.ClientiPerServizio;
using Xunit;
using V = LaboratorioAI.Core.ClientiPerServizio.ValutazioniSpecifiche;

namespace LaboratorioAI.Core.Tests;

/// <summary>21/12/2026 — Valutazioni specifiche (docs/definizioni/definizione-valutazioni-specifiche.md).</summary>
public class ValutazioniSpecificheTest
{
    private static readonly DateTime Oggi = new(2026, 12, 21);
    private static readonly TipoValutazioneDati Dvr = new(1, "DVR", 4, "dvr;valutazione dei rischi", 93, true, 10);
    private static readonly TipoValutazioneDati Rumore = new(2, "Rumore", 4, "rumor", 100, false, 20);
    private static readonly TipoValutazioneDati Stress = new(3, "Stress lavoro correlato", null, "stress", 105, false, 30);
    private static readonly TipoValutazioneDati Chimico = new(4, "Rischio chimico", 3, "chimic", 98, false, 40);
    private static readonly TipoValutazioneDati Cem = new(5, "CEM", 4, "elettromagnetic;cem", null, false, 50);
    private static readonly TipoValutazioneDati[] Tipi = { Dvr, Rumore, Stress, Chimico, Cem };

    private static FatturaValutazione F(string data, string testo, string voce = "626") => new(DateTime.Parse(data), voce, testo, "fattura " + data);
    private static Dictionary<int, ValutazioneManuale> Nessuna() => new();

    [Theory]
    [InlineData("Redazione DVR rumore", "dvr", true)]
    [InlineData("Fornitura cemento", "cem", false)]
    [InlineData("Valutazione CEM ufficio", "cem", true)]
    [InlineData("valutazione rischio rumore", "rumor", true)]
    [InlineData("tamburo", "rumor", false)]
    [InlineData("analisi microbiologiche", "biologic", false)]
    [InlineData("rischio biologico", "biologic", true)]
    [InlineData("", "dvr", false)]
    public void Contiene_rispetta_parole_intere_e_inizio_parola(string testo, string parola, bool atteso) =>
        Assert.Equal(atteso, V.Contiene(testo, parola));

    [Fact]
    public void Parole_separate_da_punto_e_virgola()
    {
        Assert.Equal(new[] { "dvr", "valutazione dei rischi" }, V.Parole(" DVR ; valutazione dei rischi;;"));
        Assert.Empty(V.Parole(null));
    }

    [Fact]
    public void Trovate_prende_la_data_piu_recente_da_commesse_e_fatture_626()
    {
        var commesse = new[] { new CommessaValutazione(100, new DateTime(2022, 3, 1), "commessa 1"), new CommessaValutazione(93, new DateTime(2024, 5, 2), "commessa 2") };
        var fatture = new[]
        {
            F("2023-05-18", "Redazione documento valutazione rischio rumore"),
            F("2025-12-18", "Competenze per analisi chimico ambientali", "AMB"),   // non 626: non conta
            F("2025-01-10", "Aggiornamento rischio chimico")
        };
        var t = V.Trovate(Tipi, commesse, fatture, Oggi);
        Assert.Equal(new DateTime(2023, 5, 18), t[2].Data);
        Assert.Equal("fattura 2023-05-18", t[2].Fonte);
        Assert.Equal(new DateTime(2024, 5, 2), t[1].Data);
        Assert.Equal(new DateTime(2025, 1, 10), t[4].Data);
        Assert.False(t.ContainsKey(3));
    }

    [Fact]
    public void Trovate_ignora_date_future_e_valori_di_comodo()
    {
        var commesse = new[] { new CommessaValutazione(93, new DateTime(1942, 7, 2), "vecchia"), new CommessaValutazione(93, new DateTime(2027, 2, 1), "futura") };
        Assert.Empty(V.Trovate(Tipi, commesse, Array.Empty<FatturaValutazione>(), Oggi));
    }

    [Fact]
    public void La_data_a_mano_vale_piu_di_quella_dei_dati()
    {
        var trovate = new Dictionary<int, DataTrovata> { [2] = new(new DateTime(2025, 6, 1), "fattura") };
        var man = new Dictionary<int, ValutazioneManuale> { [2] = new(2, new DateTime(2021, 3, 1), false, false, "corretta") };
        var r = V.Calcola(Tipi, trovate, man, Oggi).Single(x => x.IdTipo == 2);
        Assert.Equal(new DateTime(2021, 3, 1), r.Data);
        Assert.Equal(V.FonteManuale, r.Fonte);
        Assert.Equal(new DateTime(2025, 3, 1), r.Scadenza);
        Assert.Equal(V.StatoScaduta, r.Stato);
        Assert.Equal(new DateTime(2025, 6, 1), r.DataTrovata);
    }

    [Fact]
    public void Compresa_nel_dvr_prende_la_data_del_dvr_se_piu_recente()
    {
        var trovate = new Dictionary<int, DataTrovata>
        {
            [1] = new(new DateTime(2026, 2, 23), "commessa DVR"),
            [2] = new(new DateTime(2023, 5, 18), "fattura rumore")
        };
        var man = new Dictionary<int, ValutazioneManuale>
        {
            [2] = new(2, null, true, false, null),
            [3] = new(3, null, true, false, null),
            [4] = new(4, new DateTime(2026, 6, 1), true, false, null)   // a mano, dopo il DVR: resta la sua
        };
        var righe = V.Calcola(Tipi, trovate, man, Oggi);
        var rumore = righe.Single(x => x.IdTipo == 2);
        Assert.Equal(new DateTime(2026, 2, 23), rumore.Data);
        Assert.Equal(V.FonteDvr, rumore.Fonte);
        Assert.Equal(new DateTime(2030, 2, 23), rumore.Scadenza);
        Assert.Equal(V.StatoInRegola, rumore.Stato);
        var stress = righe.Single(x => x.IdTipo == 3);
        Assert.Equal(new DateTime(2026, 2, 23), stress.Data);
        Assert.Equal(V.StatoSenzaPeriodicita, stress.Stato);
        var chimico = righe.Single(x => x.IdTipo == 4);
        Assert.Equal(new DateTime(2026, 6, 1), chimico.Data);
        Assert.Equal(V.FonteManuale, chimico.Fonte);
    }

    [Fact]
    public void Il_dvr_a_mano_trascina_le_valutazioni_comprese()
    {
        var man = new Dictionary<int, ValutazioneManuale>
        {
            [1] = new(1, new DateTime(2024, 9, 9), false, false, null),
            [2] = new(2, null, true, false, null),
        };
        var r = V.Calcola(Tipi, new Dictionary<int, DataTrovata>(), man, Oggi).Single(x => x.IdTipo == 2);
        Assert.Equal(new DateTime(2024, 9, 9), r.Data);
        Assert.Equal(new DateTime(2028, 9, 9), r.Scadenza);
    }

    [Fact]
    public void Non_dovuta_non_ha_scadenza_e_il_dvr_non_e_compreso_in_se_stesso()
    {
        var trovate = new Dictionary<int, DataTrovata> { [2] = new(new DateTime(2020, 1, 1), "fattura") };
        var man = new Dictionary<int, ValutazioneManuale>
        {
            [2] = new(2, null, false, true, "nessuna macchina rumorosa"),
            [1] = new(1, null, true, false, null)
        };
        var righe = V.Calcola(Tipi, trovate, man, Oggi);
        var rumore = righe.Single(x => x.IdTipo == 2);
        Assert.Equal(V.StatoNonDovuta, rumore.Stato);
        Assert.Null(rumore.Scadenza);
        Assert.Null(rumore.Data);
        Assert.False(righe.Single(x => x.IdTipo == 1).CompresaNelDvr);
        Assert.Equal(V.StatoSenzaData, righe.Single(x => x.IdTipo == 1).Stato);
    }

    [Theory]
    [InlineData("2027-03-01", V.StatoInRegola)]
    [InlineData("2026-12-30", V.StatoQuestAnno)]
    [InlineData("2026-12-20", V.StatoScaduta)]
    public void Stato_della_scadenza(string scadenza, string atteso) =>
        Assert.Equal(atteso, V.Stato(false, new DateTime(2020, 1, 1), 3, DateTime.Parse(scadenza), Oggi));

    [Fact]
    public void Riepilogo_conta_per_anno_e_tipo()
    {
        var trovate = new Dictionary<int, DataTrovata>
        {
            [1] = new(new DateTime(2023, 5, 1), "a"),   // scade 2027
            [2] = new(new DateTime(2021, 1, 1), "b"),   // scaduta (2025)
            [4] = new(new DateTime(2024, 2, 1), "c"),   // scade 2027
        };
        var man = new Dictionary<int, ValutazioneManuale> { [5] = new(5, null, false, true, null) };   // CEM non dovuta: non conta
        var righe = V.Calcola(Tipi, trovate, man, Oggi);
        var r = V.Riepilogo(righe, Tipi.Select(t => t.Nome), Oggi);
        Assert.Equal(new int?[] { 0, 2027, null }, r.Anni);
        Assert.Equal(1, r.Conteggi[V.ChiaveRiepilogo(2027, "DVR")]);
        Assert.Equal(1, r.Conteggi[V.ChiaveRiepilogo(2027, "Rischio chimico")]);
        Assert.Equal(1, r.Conteggi[V.ChiaveRiepilogo(0, "Rumore")]);
        Assert.Equal(1, r.Conteggi[V.ChiaveRiepilogo(null, "Stress lavoro correlato")]);
        Assert.False(r.Conteggi.ContainsKey(V.ChiaveRiepilogo(null, "CEM")));
    }

    [Fact]
    public void Tipi_iniziali_senza_periodicita_con_dvr_ed_emergenza()
    {
        var t = V.Iniziali();
        Assert.All(t, x => Assert.Null(x.PeriodicitaAnni));
        Assert.Single(t, x => x.Dvr);
        Assert.Contains(t, x => x.IdTipoIncarico == 109);
        Assert.Contains(t, x => x.Nome.Contains("ROA"));
        Assert.Contains(t, x => x.Nome.Contains("CEM"));
        Assert.Equal(t.Count, t.Select(x => x.Nome).Distinct().Count());
    }

    [Theory]
    [InlineData("18/05/2023", true, "2023-05-18")]
    [InlineData("2023-05-18", true, "2023-05-18")]
    [InlineData("", true, null)]
    [InlineData("45065", true, "2023-05-19")]
    [InlineData("maggio", false, null)]
    public void LeggiData(string testo, bool ok, string? atteso)
    {
        Assert.Equal(ok, V.LeggiData(testo, out var d));
        Assert.Equal(atteso is null ? null : DateTime.Parse(atteso), d);
    }

    [Fact]
    public void Confronta_restituisce_solo_le_righe_che_cambiano_e_gli_errori()
    {
        var tipi = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Rumore"] = 2, ["Stress lavoro correlato"] = 3 };
        var clienti = new Dictionary<int, string> { [10] = "Garage", [11] = "Panificio" };
        var attuali = new Dictionary<(int, int), ValutazioneManuale> { [(10, 2)] = new(2, new DateTime(2023, 5, 18), false, false, null) };
        var righe = new[]
        {
            new V.RigaImport(2, 10, "Rumore", "18/05/2023", "", "", ""),          // uguale: niente
            new V.RigaImport(3, 10, "Stress lavoro correlato", "", "sì", "", ""), // compresa nel DVR: modifica
            new V.RigaImport(4, 11, "Rumore", "01/02/2027", "", "", ""),          // futura: errore
            new V.RigaImport(5, 99, "Rumore", "", "", "", ""),                    // cliente sconosciuto
            new V.RigaImport(6, 11, "Vibrazioni", "", "", "", ""),                // tipo sconosciuto
            new V.RigaImport(7, 11, "rumore", "", "", "x", "nessun rumore"),      // non dovuta con nota
            new V.RigaImport(8, 11, "Rumore", "", "", "", ""),                    // ripetuta
        };
        var (mod, err) = V.Confronta(righe, tipi, clienti, attuali, Oggi);
        Assert.Equal(new[] { 3, 7 }, mod.Select(m => m.Riga));
        Assert.True(mod[0].Compresa);
        Assert.True(mod[1].NonDovuta);
        Assert.Equal("nessun rumore", mod[1].Nota);
        Assert.Equal(4, err.Count);
    }
}
