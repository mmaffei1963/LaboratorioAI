using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Offerte;
using LaboratorioAI.Core.TitoliCliente;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 10/12/2026: titoli dei controlli per il cliente (docs/definizioni/analisi-titoli-cliente-controlli.md §3 e §4).
public class RegoleTitoliClienteTest
{
    private const byte P = CategorieParametro.Patogeni, F = CategorieParametro.IndicatoriFecali, M = CategorieParametro.AltriMicrobiologici,
        S = CategorieParametro.ChimiciSicurezza, C = CategorieParametro.ChimicoFisici, O = CategorieParametro.Organolettici;

    private static readonly VoceGlossarioMatrice[] Matrici =
    [
        new(100, "Acqua potabile", []),
        new(200, "Acqua di piscina", []),
        new(300, "Molluschi bivalvi vivi", []),
        new(400, "Superfici", []),
        .. RegoleTitoliCliente.FamiglieSuggerite.Select(f => new VoceGlossarioMatrice(null, f.Nome, RegoleTitoliCliente.ParoleDa(f.Parole)))
    ];

    private static (DatiControlloTitolo Dati, Dictionary<int, VoceGlossarioParametro> Glossario) Controllo(
        int id, string titolo, int? matrice, params (string Nome, byte Cat, short Prio)[] parametri)
    {
        var g = new Dictionary<int, VoceGlossarioParametro>();
        var righe = new List<ParametroControllo>();
        for (var i = 0; i < parametri.Length; i++)
        {
            g[i + 1] = new VoceGlossarioParametro(i + 1, parametri[i].Nome, parametri[i].Cat, parametri[i].Prio);
            righe.Add(new ParametroControllo(i + 1, parametri[i].Nome, null, 1, false, i));
        }
        return (new DatiControlloTitolo(id, titolo, righe, matrice, "matrice", matrice is null ? 0 : 0.95, matrice is null ? 0 : 100), g);
    }

    private static string Titolo((DatiControlloTitolo Dati, Dictionary<int, VoceGlossarioParametro> Glossario) c, out PreparazioneTitolo p)
    {
        p = RegoleTitoliCliente.Prepara(c.Dati, c.Glossario, Matrici);
        Assert.True(p.Pronta);
        var t = RegoleTitoliCliente.Componi(p);
        Assert.Empty(RegoleTitoliCliente.Verifica(t.Titolo, p, null));
        return t.Titolo;
    }

    [Fact]
    public void Acqua_potabile_mista_cita_un_parametro_per_tipo()
    {
        var c = Controllo(3747, "Acque consumo umano Microbiologico 100ml (EC,ENC,COL,C22)+D.Lgs 18(Chimico routine) No Pb", 100,
            ("E. coli", F, 10), ("enterococchi", F, 20), ("coliformi", F, 30), ("carica batterica a 22 °C", M, 10),
            ("pH", C, 10), ("ammonio", C, 20), ("conducibilità", C, 30), ("torbidità", O, 10), ("colore", O, 20), ("odore", O, 30), ("sapore", O, 40));
        Assert.Equal("Acqua potabile – Microbiologica e chimica (E. coli, enterococchi, pH e altri 8)", Titolo(c, out var p));
        Assert.True(p.Misto);
    }

    [Fact]
    public void Piscina_torna_stile_A_con_nome_breve_della_matrice()
    {
        // 3458: nitrati (chimici di sicurezza) vengono prima del cloro libero (chimico-fisici): sta in 80 caratteri.
        var c = Controllo(3458, "Acqua di piscina Vasca - 2021", 200,
            ("Pseudomonas", P, 10), ("Staphylococcus aureus", P, 20), ("E. coli", F, 10), ("enterococchi", F, 20),
            ("carica batterica a 36 °C", M, 10), ("carica batterica a 22 °C", M, 20), ("nitrati", S, 10), ("cloro libero", C, 10),
            ("cloro combinato", C, 20), ("pH", C, 30), ("solidi sospesi", C, 40), ("colore", O, 10), ("torbidità", O, 20), ("materiali grossolani", O, 30));
        var t = Titolo(c, out _);
        Assert.Equal("Acqua di piscina – Microbiologica e chimica (Pseudomonas, nitrati e altri 12)", t);
        Assert.True(t.Length <= 80);
    }

    [Fact]
    public void Profilo_lungo_si_accorcia_togliendo_parametri_dal_fondo()
    {
        var c = Controllo(4000, "Acque destinate al consumo umano - (profilo ULSS5 rev 2023) SIC", 100,
            ("E. coli", F, 10), ("enterococchi", F, 20), ("coliformi", F, 30), ("Clostridium perfringens", F, 40), ("carica batterica a 22 °C", M, 10),
            ("nitriti", S, 10), ("nitrati", S, 20), ("alluminio", S, 30), ("ferro", S, 40), ("ammonio", C, 10), ("cloro libero", C, 20),
            ("cloruri", C, 30), ("conducibilità", C, 40), ("durezza", C, 50), ("ossidabilità", C, 60), ("pH", C, 70), ("torbidità", O, 10),
            ("colore", O, 20), ("odore", O, 30), ("sapore", O, 40));
        // con 3 parametri sarebbero 85 caratteri
        Assert.Equal("Acqua potabile – Microbiologica e chimica (E. coli, nitriti e altri 18)", Titolo(c, out _));
    }

    [Fact]
    public void Un_solo_parametro_matrice_dalla_famiglia_del_titolo()
    {
        var c = Controllo(4102, "Contaminaziome microbica su aria (legionella spp) SAS", null, ("Legionella", P, 10));
        Assert.Equal("Aria ambiente – Legionella", Titolo(c, out _));
    }

    [Fact]
    public void Unita_campionarie_in_fondo()
    {
        var g = new Dictionary<int, VoceGlossarioParametro>
        {
            [1] = new(1, "E. coli", F, 10),
            [2] = new(2, "Salmonella", P, 10),
        };
        var d = new DatiControlloTitolo(2851, "Alimenti Microbiologico (Ecmpn- 5 U.C., S-5-25)",
            [new(1, "Escherichia coli 1 U.C.", "microbiologico", 5, true, 0), new(2, "Salmonella spp 1 U.C.", "microbiologico", 5, true, 5)], 300, "molluschi", 0.94, 200);
        var p = RegoleTitoliCliente.Prepara(d, g, Matrici);
        var t = RegoleTitoliCliente.Componi(p);
        Assert.Equal("Molluschi bivalvi vivi – Microbiologica (Salmonella, E. coli) su 5 unità", t.Titolo);
        Assert.Empty(RegoleTitoliCliente.Verifica(t.Titolo, p, null));
        Assert.Contains(RegoleTitoliCliente.Verifica("Molluschi bivalvi vivi – Microbiologica (Salmonella, E. coli)", p, null),
            e => e.Messaggio.Contains("su 5 unità"));
    }

    [Fact]
    public void Superfici_quattro_parametri_troppo_lunghi_diventano_tre()
    {
        var c = Controllo(3873, "Superfici swab (CBT, EB, MF, LV) 900 cm2", 400,
            ("enterobatteri", M, 10), ("carica batterica a 30 °C", M, 20), ("lieviti", M, 30), ("muffe", M, 40));
        Assert.Equal("Superfici – Microbiologica (enterobatteri, carica batterica a 30 °C e altri 2)", Titolo(c, out _));
    }

    [Fact]
    public void Parametro_senza_glossario_confermato_non_si_genera()
    {
        var c = Controllo(1, "Superfici (CBT)", 400, ("enterobatteri", M, 10));
        c.Glossario.Clear();
        var p = RegoleTitoliCliente.Prepara(c.Dati, c.Glossario, Matrici);
        Assert.False(p.Pronta);
        Assert.Single(p.ParametriSenzaGlossario);
    }

    [Fact]
    public void Matrice_netta_senza_glossario_non_si_genera()
    {
        var c = Controllo(1, "Qualcosa", 999, ("enterobatteri", M, 10));
        var p = RegoleTitoliCliente.Prepara(c.Dati, c.Glossario, Matrici);
        Assert.False(p.Pronta);
        Assert.Equal(999, p.MatriceSenzaGlossario!.Value.Id);
    }

    [Theory]
    [InlineData("Acqua potabile – Microbiologica e chimica completa (E. coli, enterococchi, pH e altri 8)", "vaga")]
    [InlineData("Acqua potabile – Microbiologica e chimica di routine (E. coli, enterococchi, pH e altri 8)", "vaga")]
    [InlineData("Acqua potabile – Microbiologica e chimica (E. coli, Enterococchi, pH e altri 8)", "come nel glossario")]
    [InlineData("Acqua potabile – Microbiologica e chimica (e. coli, enterococchi, pH e altri 8)", "come nel glossario")]
    [InlineData("Acqua potabile – Microbiologica (E. coli, enterococchi, coliformi e altri 8)", "Microbiologica e chimica")]
    [InlineData("Acqua potabile – Microbiologica e chimica (E. coli, enterococchi, coliformi e altri 8)", "almeno un parametro per tipo")]
    [InlineData("Acqua potabile – Microbiologica e chimica (E. coli, enterococchi, pH e altri 7)", "e altri 8")]
    [InlineData("Acqua potabile – Microbiologica e chimica (E. coli, enterococchi, piombo e altri 8)", "non è un parametro")]
    [InlineData("Acqua potabile – Microbiologica e chimica conforme al D.Lgs 18 (E. coli, pH e altri 9)", "norma")]
    [InlineData("Acqua potabile – Microbiologica e chimica accreditata (E. coli, pH e altri 9)", "accredit")]
    [InlineData("Acqua potabile – Profilo ULSS5 (E. coli, pH e altri 9)", "ente")]
    [InlineData("Acqua potabile – Microbiologica e chimica (EC, ENC, pH e altri 8)", "sigla interna")]
    [InlineData("Acqua potabile – Microbiologica e chimica CBT30-1 (E. coli, pH e altri 9)", "codice interno")]
    public void Controlli_automatici_bloccano(string titolo, string atteso)
    {
        var c = Controllo(3747, "x", 100,
            ("E. coli", F, 10), ("enterococchi", F, 20), ("coliformi", F, 30), ("carica batterica a 22 °C", M, 10),
            ("pH", C, 10), ("ammonio", C, 20), ("conducibilità", C, 30), ("torbidità", O, 10), ("colore", O, 20), ("odore", O, 30), ("sapore", O, 40));
        var p = RegoleTitoliCliente.Prepara(c.Dati, c.Glossario, Matrici);
        var esiti = RegoleTitoliCliente.Verifica(titolo, p, null, new HashSet<string> { "EC", "ENC", "CBT", "pH" });
        Assert.Contains(esiti, e => e.Gravita == GravitaVerifica.Errore && e.Messaggio.Contains(atteso, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Nome_del_laboratorio_bloccato()
    {
        var c = Controllo(1, "x", 400, ("enterobatteri", M, 10));
        var p = RegoleTitoliCliente.Prepara(c.Dati, c.Glossario, Matrici);
        var lab = new LaboratoriEsterniPerCliente([new LaboratorioAI.Core.Modelli.VoceLaboratorioEsterno(5, "EPTA Nord srl", "frase", true)]);
        Assert.Contains(RegoleTitoliCliente.Verifica("Superfici – enterobatteri EPTA", p, lab), e => e.Messaggio.Contains("laboratorio"));
    }

    [Fact]
    public void Ente_scritto_a_mano_e_solo_un_avviso()
    {
        var c = Controllo(1, "x", 100, ("E. coli", F, 10), ("enterococchi", F, 20));
        var p = RegoleTitoliCliente.Prepara(c.Dati, c.Glossario, Matrici);
        var esiti = RegoleTitoliCliente.Verifica("Acqua potabile – Microbiologica Comune di Gabicce (E. coli, enterococchi)", p, null, manuale: true);
        Assert.All(esiti, e => Assert.Equal(GravitaVerifica.Avviso, e.Gravita));
        Assert.NotEmpty(esiti);
    }

    [Fact]
    public void Scelta_dell_AI_cambia_ordine_e_tipo_ma_il_titolo_lo_compone_il_codice()
    {
        var c = Controllo(4001, "Alimenti chimico (Hg, Pb, Cd)", null, ("mercurio", S, 10), ("piombo", S, 20), ("cadmio", S, 30));
        var p = RegoleTitoliCliente.Prepara(c.Dati, c.Glossario, Matrici);
        var scelta = IstruzioniAiTitoli.LeggiScelta("""Ecco: { "tipo": "Metalli", "parametri": [2, 1] }""")!;
        var t = RegoleTitoliCliente.Componi(p, scelta.Tipo, scelta.Parametri);
        Assert.Equal("Alimenti – Metalli (piombo, mercurio, cadmio)", t.Titolo);
        Assert.Empty(RegoleTitoliCliente.Verifica(t.Titolo, p, null));
    }

    [Fact]
    public void Lettura_glossario_dall_AI()
    {
        var l = IstruzioniAiTitoli.LeggiElenco<PropostaParametroAi>("""[{"id": 7, "nome": "carica batterica a 22 °C", "categoria": 3, "priorita": "10"}]""");
        Assert.Single(l);
        Assert.Equal(3, l[0].Categoria);
        Assert.Equal(10, l[0].Priorita);
        Assert.Null(IstruzioniAiTitoli.NomePulito(new string('x', 61), IstruzioniAiTitoli.LunghezzaNomeParametro));
    }
}

// 14/12/2026: parametri mostrati accanto al titolo nella scheda Titoli.
public class ParametriDaRivedereTest
{
    [Fact]
    public void Elenco_in_ordine_con_citati_senza_glossario_ed_esclusi()
    {
        var righe = new List<ParametroControllo>
        {
            new(1, "CBT 22", null, 1, false, 0), new(2, "E. coli (Acqua)", null, 1, false, 1),
            new(3, "Prelievo", null, 1, false, 2), new(4, "Parametro nuovo", null, 1, false, 3)
        };
        var g = new Dictionary<int, VoceGlossarioParametro>
        {
            [1] = new(1, "carica batterica a 22 °C", CategorieParametro.AltriMicrobiologici, 10),
            [2] = new(2, "E. coli", CategorieParametro.IndicatoriFecali, 10),
            [3] = new(3, "prelievo", CategorieParametro.Escluso, 10)
        };
        var p = RegoleTitoliCliente.Prepara(new DatiControlloTitolo(9, "Ghiaccio micro", righe), g, [new VoceGlossarioMatrice(null, "Ghiaccio", ["ghiaccio"])]);
        var r = RegoleTitoliCliente.PerRevisione(p, righe.Count, "Ghiaccio – Microbiologica (E. coli)");
        Assert.Equal(["E. coli", "carica batterica a 22 °C"], r.Citabili.Select(x => x.Nome));
        Assert.Equal([true, false], r.Citabili.Select(x => x.Citato));
        Assert.Equal(["Parametro nuovo"], r.SenzaGlossario);
        Assert.Equal(1, r.NonNelTitolo);
    }
}

// 15/12/2026: invio n. 6 di produzione fermo per «An item with the same key has already been added. Key: Listeria monocytogenes».
public class ParametriConLoStessoNomeTest
{
    [Fact]
    public void Due_parametri_con_lo_stesso_nome_si_citano_una_volta_e_la_verifica_non_si_rompe()
    {
        var righe = new List<ParametroControllo>
        {
            new(1, "Listeria monocytogenes (ricerca)", null, 1, false, 0), new(2, "Listeria monocytogenes (conta)", null, 1, false, 1),
            new(3, "Salmonella spp.", null, 1, false, 2)
        };
        var g = new Dictionary<int, VoceGlossarioParametro>
        {
            [1] = new(1, "Listeria monocytogenes", CategorieParametro.Patogeni, 20),
            [2] = new(2, "listeria monocytogenes", CategorieParametro.Patogeni, 25),
            [3] = new(3, "Salmonella", CategorieParametro.Patogeni, 10)
        };
        var p = RegoleTitoliCliente.Prepara(new DatiControlloTitolo(9, "Gastronomia patogeni", righe, 100, "gastronomia", 0.95, 100), g,
            [new VoceGlossarioMatrice(100, "Gastronomia", [])]);
        Assert.Equal(["Salmonella", "Listeria monocytogenes"], p.Parametri.Select(x => x.Nome));
        var t = RegoleTitoliCliente.Componi(p, "Microbiologica", [2, 1, 3]);
        Assert.Equal("Gastronomia – Microbiologica (Listeria monocytogenes, Salmonella)", t.Titolo);
        Assert.DoesNotContain(RegoleTitoliCliente.Verifica(t.Titolo, p, null), e => e.Gravita == GravitaVerifica.Errore);
    }
}

// 15/12/2026: ripiego sulla matrice ArcLab più frequente quando il titolo non ha parole di famiglia.
public class FamigliaDallaMatricePrevalenteTest
{
    private static readonly Dictionary<int, VoceGlossarioParametro> Glossario = new() { [1] = new(1, "Salmonella", CategorieParametro.Patogeni, 10) };
    private static readonly List<ParametroControllo> Righe = [new(1, "Salmonella spp.", null, 1, false, 0)];
    private static readonly List<VoceGlossarioMatrice> Famiglie =
    [
        new(null, "Prodotti a base di carne", ["carne", "salsicc"]),
        new(null, "Conserve", ["sterilit", "conserv"]),
        new(null, "Prodotti della pesca", ["ittic", "pesca"])
    ];

    [Fact]
    public void Titolo_senza_parole_usa_la_matrice_piu_frequente_anche_sotto_soglia()
    {
        // 55% su 139 campioni: non è una matrice netta, ma il nome «prodotto a base di carne» contiene «carne».
        var p = RegoleTitoliCliente.Prepara(new DatiControlloTitolo(3581, "Microbiologico (COL, Lric_1, S1-25)", Righe, 50, "prodotto a base di carne", 0.55, 139), Glossario, Famiglie);
        Assert.Equal("Prodotti a base di carne", p.Matrice);
        Assert.False(p.MatriceNonTrovata);
    }

    [Fact]
    public void Il_titolo_vince_sulla_matrice_e_nella_matrice_vince_la_parola_piu_lunga()
    {
        var dalTitolo = RegoleTitoliCliente.Prepara(new DatiControlloTitolo(1, "Sterilità commerciale", Righe, 7, "prodotti della pesca - conserve ittiche", 0.5, 20), Glossario, Famiglie);
        Assert.Equal("Conserve", dalTitolo.Matrice);
        var dallaMatrice = RegoleTitoliCliente.Prepara(new DatiControlloTitolo(2, "Analisi microbiologico (EC-1)", Righe, 7, "prodotti della pesca - conserve ittiche", 0.5, 20), Glossario, Famiglie);
        Assert.Equal("Conserve", dallaMatrice.Matrice); // «conserv» (7) batte «pesca» e «ittic» (5)
    }

    [Fact]
    public void Senza_campioni_resta_non_riconosciuta()
    {
        var p = RegoleTitoliCliente.Prepara(new DatiControlloTitolo(3, "prova1", Righe), Glossario, Famiglie);
        Assert.Null(p.Matrice);
        Assert.True(p.MatriceNonTrovata);
    }
}

// 15/12/2026: filtro «Matrice cambiata» e «Riproponi i selezionati».
public class MatriceCambiataERiproposteTest
{
    private static PreparazioneTitolo Prepara(string famiglia, string titoloArcLab)
    {
        var g = new Dictionary<int, VoceGlossarioParametro>
        {
            [1] = new(1, "pH", CategorieParametro.ChimicoFisici, 10), [2] = new(2, "COD", CategorieParametro.ChimicoFisici, 20)
        };
        List<ParametroControllo> righe = [new(1, "pH", null, 1, false, 0), new(2, "COD", null, 1, false, 1)];
        return RegoleTitoliCliente.Prepara(new DatiControlloTitolo(2845, titoloArcLab, righe), g,
            [new(null, "Acqua", ["acqua", "acque"]), new(null, famiglia, ["acque reflue"])]);
    }

    [Fact]
    public void Titolo_confermato_con_la_vecchia_famiglia_ha_la_matrice_cambiata()
    {
        var p = Prepara("Acque reflue", "Acque Reflue (Profilo HERA + Azoto Totale)");
        Assert.Equal("Acque reflue", p.Matrice);
        Assert.True(RegoleTitoliCliente.MatriceCambiata("Acqua – Chimica (pH, COD)", p, manuale: false));
        Assert.False(RegoleTitoliCliente.MatriceCambiata("Acque reflue – Chimica (pH, COD)", p, manuale: false));
        Assert.False(RegoleTitoliCliente.MatriceCambiata("Acqua – Chimica (pH, COD)", p, manuale: true));   // scritto a mano: non si segnala
        Assert.Contains(RegoleTitoliCliente.Verifica("Acqua – Chimica (pH, COD)", p, null), e => e.Messaggio.Contains("Acque reflue"));
    }

    [Fact]
    public void Riproposto_al_cliente_resta_il_titolo_confermato_di_prima()
    {
        var t = new TitoloPerCliente { TitoloCliente = "Acque reflue – Chimica (pH, COD)", Confermato = false, TitoloConfermatoPrecedente = "Acqua – Chimica (pH, COD)" };
        Assert.Equal("Acqua – Chimica (pH, COD)", t.TitoloCheVaAlCliente());
        t.Confermato = true;   // riconfermato: va il nuovo
        Assert.Equal("Acque reflue – Chimica (pH, COD)", t.TitoloCheVaAlCliente());
        Assert.Null(new TitoloPerCliente { TitoloCliente = "proposta", Confermato = false }.TitoloCheVaAlCliente());   // mai confermato: ripiego
        Assert.Null(new TitoloPerCliente { TitoloCliente = "x", Confermato = true, Attivo = false }.TitoloCheVaAlCliente());
    }
}
