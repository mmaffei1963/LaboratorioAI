using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.PubblicazionePortale;
using LaboratorioAI.Documenti;
using UglyToad.PdfPig;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>
/// 29/12/2026: correzioni al PDF dell'Ordine di accettazione (Mod. Acc. 01): T° al prelievo, nome del file, email dei
/// recapiti non spezzate, blocco di ogni campione sulla stessa pagina. Dati inventati.
/// </summary>
public class OrdineAccettazioneCorrezioniTest
{
    // ── T° al prelievo ──
    [Theory]
    [InlineData(26.0, "26 °C")]
    [InlineData(4.5, "4,5 °C")]
    [InlineData(-18.0, "-18 °C")]
    [InlineData(null, "Non comunicata dal Cliente")]
    public void Temperatura_al_prelievo_in_testo(double? valore, string atteso) =>
        Assert.Equal(atteso, new CampioneAccettazione { TemperaturaPrelievo = valore }.TemperaturaPrelievoTesto);

    [Fact]
    public void La_temperatura_al_prelievo_non_cambia_l_impronta_degli_ordini_gia_pubblicati()
    {
        static OrdineAccettazione O(double? t) => new()
        {
            IdLotto = 1, CodLotto = "9999",
            Campioni = { new CampioneAccettazione { IdCampione = 1, CodCampione = "01", TemperaturaPrelievo = t, Analisi = { new AnalisiAccettazione { Denominazione = "pH" } } } }
        };
        Assert.Equal(MotorePubblicazionePortale.ImprontaDati(O(null)), MotorePubblicazionePortale.ImprontaDati(O(26)));
    }

    // ── Nome del file ──
    [Fact]
    public void Nome_del_file_breve_e_chiaro()
    {
        var o = new OrdineAccettazione { IdLotto = 179998, CodLotto = "12052", ClienteRagioneSociale = "CLIENTE DI PROVA S.R.L.", DataRicezione = new DateTime(2026, 12, 29) };
        Assert.Equal("Ordine_accettazione_12052_CLIENTE_DI_PROVA_20261229.pdf", new GeneratoreOrdineAccettazione().NomeFile(o, "pdf"));

        var lungo = new OrdineAccettazione { CodLotto = "12053", ClienteRagioneSociale = "CONSORZIO INTERCOMUNALE PER LA GESTIONE DEI SERVIZI DI ACQUA E AMBIENTE SOC. COOP.", DataRicezione = new DateTime(2026, 12, 29) };
        var nome = new GeneratoreOrdineAccettazione().NomeFile(lungo, "docx");
        Assert.True(nome.Length <= 80, nome);
        Assert.StartsWith("Ordine_accettazione_12053_CONSORZIO", nome);
        Assert.EndsWith("_20261229.docx", nome);
    }

    // ── Email dei recapiti ──
    [Fact]
    public void Email_un_indirizzo_per_riga_senza_spezzarlo()
    {
        Assert.Equal(new[] { "mario.rossi@cliente-prova.example", "ufficio.qualita@cliente-prova.example" },
            RigheEmail.Righe("mario.rossi@cliente-prova.example; ufficio.qualita@cliente-prova.example", 40));
        Assert.Equal(new[] { "a@b.example", "c@d.example" }, RigheEmail.Righe(" a@b.example , c@d.example ", 40));
        // Solo un indirizzo più lungo della riga si divide, e solo dopo la @.
        Assert.Equal(new[] { "nome.cognome.molto.lungo@", "sottodominio.cliente-prova.example" },
            RigheEmail.Righe("nome.cognome.molto.lungo@sottodominio.cliente-prova.example", 40));
        Assert.Empty(RigheEmail.Righe("  ", 40));
    }

    // ── PDF: riga nuova e blocchi non spezzati ──
    private static OrdineAccettazione OrdineConMoltiCampioni(int campioni, int analisi)
    {
        var o = new OrdineAccettazione
        {
            IdLotto = 1, CodLotto = "9999", ClienteRagioneSociale = "Cliente di prova srl", DataRicezione = new DateTime(2026, 12, 29),
            DataPrelievo = new DateTime(2026, 12, 28)
        };
        for (var c = 1; c <= campioni; c++)
        {
            var camp = new CampioneAccettazione
            {
                IdCampione = c, CodCampione = c.ToString("00"), Riferimento = $"9999-{c:00}", Denominazione = $"Punto prova {c}",
                Matrice = "Acqua", TemperaturaPrelievo = c % 2 == 0 ? 20 + c : null
            };
            for (var a = 1; a <= analisi; a++)
                camp.Analisi.Add(new AnalisiAccettazione { Denominazione = $"Parametro C{c}A{a}", Parametro = $"P{a}", Metodo = "Metodo di prova" });
            o.Campioni.Add(camp);
        }
        return o;
    }

    [Fact]
    public void Pdf_con_t_al_prelievo_e_blocchi_dei_campioni_interi()
    {
        var lab = LaboratoriEsterniPerClienteTest.Laboratori();
        var ins = new[] { new InsediamentoContatto("Sede di prova", "Via Prova 1", "nome.cognome@cliente-di-prova.example; altro.indirizzo@cliente-di-prova.example") };
        var pdf = new GeneratoreOrdineAccettazione().GeneraPdf(OrdineConMoltiCampioni(12, 7), DocumentiSenzaNomeLaboratorioTest.WwwRoot, ins, lab);

        using var doc = PdfDocument.Open(pdf);
        var pagine = doc.GetPages().Select(p => string.Join(" ", p.GetWords().Select(w => w.Text))).ToList();
        var tutto = string.Join("\n", pagine);
        Assert.Contains("al prelievo", tutto);
        Assert.Contains("Non comunicata dal Cliente", tutto);
        Assert.Contains("22 °C", tutto);
        Assert.Contains("nome.cognome@cliente-di-prova.example", tutto);   // indirizzo intero, non spezzato
        Assert.Equal("Ordine_accettazione_9999_Cliente_di_prova_20261229", doc.Information.Title);

        // Ogni campione: titolo e ultima analisi sulla stessa pagina.
        for (var c = 1; c <= 12; c++)
        {
            var titolo = pagine.FindIndex(p => p.Contains($"9999-{c:00} —"));
            var ultima = pagine.FindIndex(p => p.Contains($"C{c}A7"));
            Assert.True(titolo >= 0 && titolo == ultima, $"Campione {c}: titolo a pagina {titolo + 1}, ultima analisi a pagina {ultima + 1}");
        }
    }

    [Fact]
    public void Pdf_campione_lunghissimo_non_lascia_una_riga_sola()
    {
        var lab = LaboratoriEsterniPerClienteTest.Laboratori();
        var pdf = new GeneratoreOrdineAccettazione().GeneraPdf(OrdineConMoltiCampioni(2, 60), DocumentiSenzaNomeLaboratorioTest.WwwRoot,
            Array.Empty<InsediamentoContatto>(), lab);
        using var doc = PdfDocument.Open(pdf);
        var pagine = doc.GetPages().Select(p => string.Join(" ", p.GetWords().Select(w => w.Text))).ToList();
        for (var c = 1; c <= 2; c++)
            Assert.Equal(pagine.FindIndex(p => p.Contains($"C{c}A59 ")), pagine.FindIndex(p => p.Contains($"C{c}A60 ")));
    }
}
