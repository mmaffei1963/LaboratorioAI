using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.PubblicazionePortale;
using LaboratorioAI.Documenti;
using UglyToad.PdfPig;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>
/// 29/12/2026: Ordine di accettazione allineato alle Condizioni Generali Rev. 19 (avviso art. 3.2, offerta art. 14.1,
/// comunicazione anticipata art. 7.3, prelievo art. 1.8, autocontrollo art. 7.2). Dati inventati.
/// </summary>
public class OrdineAccettazioneCondizioniRev19Test
{
    // ── Avviso sulle nuove Condizioni (art. 3.2) ──
    [Fact]
    public void Avviso_acceso_con_testo_e_data_di_fine()
    {
        var oggi = new DateOnly(2027, 1, 10);
        Assert.Equal("Dal 01/01/2027 sono in vigore le Condizioni Generali Rev. 19 pubblicate su www.mare-a.com/condizioni; " +
                     "entro 30 giorni il Cliente può recedere scrivendo a refertazione@mare-a.com.",
            AvvisoCondizioni.Testo("sì", "19", "01/01/2027", "31/01/2027", oggi));
        Assert.NotNull(AvvisoCondizioni.Testo("si", "19", "01/01/2027", "10/01/2027", oggi));   // ultimo giorno compreso
        Assert.Null(AvvisoCondizioni.Testo("sì", "19", "01/01/2027", "09/01/2027", oggi));     // scaduto
        Assert.Null(AvvisoCondizioni.Testo("no", "19", "01/01/2027", "31/01/2027", oggi));     // spento
        Assert.Null(AvvisoCondizioni.Testo(null, "19", "01/01/2027", "31/01/2027", oggi));
        Assert.Null(AvvisoCondizioni.Testo("sì", "", "01/01/2027", "31/01/2027", oggi));       // incompleto
        Assert.Null(AvvisoCondizioni.Testo("sì", "19", "1 gennaio", "31/01/2027", oggi));
    }

    // ── Acque e testo del prelievo (art. 1.8) ──
    [Theory]
    [InlineData("Acqua sanitaria", true)]
    [InlineData("acqua destinata al consumo umano", true)]
    [InlineData("acqua di piscina - in vasca", true)]
    [InlineData("Acque reflue industriali", true)]
    [InlineData("Piadina", false)]
    [InlineData("ghiaccio", false)]
    [InlineData(null, false)]
    public void Campione_di_acqua_dalla_matrice(string? matrice, bool atteso) =>
        Assert.Equal(atteso, new CampioneAccettazione { Matrice = matrice }.EAcqua);

    [Fact]
    public void Testo_del_prelievo_con_e_senza_acque()
    {
        Assert.Contains("unità, punti, quantità, modalità e momento del prelievo", TestiCondizioniAccettazione.Prelievo(false));
        Assert.Contains("unità, punti, quantità, modalità (per le acque, pre o post flussaggio) e momento del prelievo",
            TestiCondizioniAccettazione.Prelievo(true));
    }

    [Fact]
    public void Autocontrollo_dichiarato_solo_alla_consegna()
    {
        Assert.Contains("non ha comunicato al momento della Consegna che rientrano nelle procedure di autocontrollo (Condizioni Generali, Art. 7.2)",
            TestiCondizioniAccettazione.Verifica);
        Assert.Contains("per le prove affidate in subappalto non sono quindi applicate le verifiche e le garanzie previste dall'Art. 7.2.",
            TestiCondizioniAccettazione.Verifica);
        Assert.DoesNotContain("entro il termine di verifica del presente Ordine", TestiCondizioniAccettazione.Verifica);
    }

    [Fact]
    public void I_dati_nuovi_non_cambiano_l_impronta()
    {
        static OrdineAccettazione O(bool nuovi) => new()
        {
            IdLotto = 1, CodLotto = "9999",
            AvvisoCondizioni = nuovi ? "avviso" : null,
            Campioni = { new CampioneAccettazione { IdCampione = 1, Matrice = "Acqua sanitaria", Analisi = { new AnalisiAccettazione { Denominazione = "pH" } } } }
        };
        Assert.Equal(MotorePubblicazionePortale.ImprontaDati(O(false)), MotorePubblicazionePortale.ImprontaDati(O(true)));
    }

    // ── PDF ──
    private static string TestoPdf(OrdineAccettazione o)
    {
        var pdf = new GeneratoreOrdineAccettazione().GeneraPdf(o, DocumentiSenzaNomeLaboratorioTest.WwwRoot,
            Array.Empty<InsediamentoContatto>(), LaboratoriEsterniPerClienteTest.Laboratori());
        using var doc = PdfDocument.Open(pdf);
        return string.Join(" ", doc.GetPages().SelectMany(p => p.GetWords()).Select(w => w.Text));
    }

    private static CampioneAccettazione Campione(int id, string matrice, bool subappalto) => new()
    {
        IdCampione = id, CodCampione = $"0{id}", Riferimento = $"9999-0{id}", Denominazione = $"Campione {id}", Matrice = matrice,
        RichiesteClienteLette = true,
        Analisi =
        {
            subappalto
                ? new AnalisiAccettazione { Denominazione = "Analisi esterna", Metodo = "Metodo", LaboratorioEsterno = "EPTA NORD Srl n 0282", FraseLabEsterno = LaboratoriEsterniPerClienteTest.FraseEpta }
                : new AnalisiAccettazione { Denominazione = "Analisi interna", Metodo = "Metodo", Accreditato = true }
        }
    };

    [Fact]
    public void Pdf_alimenti_senza_flussaggio_e_comunicazione_solo_in_subappalto()
    {
        var o = new OrdineAccettazione
        {
            IdLotto = 1, CodLotto = "9999", ClienteRagioneSociale = "Cliente di prova srl", DataRicezione = new DateTime(2026, 12, 29),
            AvvisoCondizioni = AvvisoCondizioni.Testo("sì", "19", "01/01/2027", "31/01/2027", new DateOnly(2027, 1, 2)),
            Campioni = { Campione(1, "Piadina", subappalto: false), Campione(2, "prodotto da forno", subappalto: true) }
        };
        var t = TestoPdf(o);
        Assert.Contains("Prezzi da All. 1 Offerta analisi di laboratorio", t);
        Assert.DoesNotContain("Offerta di riferimento", t);
        Assert.Contains("Dal 01/01/2027 sono in vigore le Condizioni Generali Rev. 19", t);
        Assert.Contains("quantità, modalità e momento del prelievo", t);
        Assert.DoesNotContain("flussaggio", t);
        // Una sola riga «Comunicazione anticipata»: quella del campione in subappalto.
        Assert.Equal(1, t.Split("Comunicazione anticipata dei fuori limite").Length - 1);
    }

    [Fact]
    public void Pdf_con_acque_ha_il_flussaggio()
    {
        var o = new OrdineAccettazione
        {
            IdLotto = 1, CodLotto = "9999", ClienteRagioneSociale = "Cliente di prova srl", DataRicezione = new DateTime(2026, 12, 29),
            Campioni = { Campione(1, "Acqua sanitaria", subappalto: false), Campione(2, "Piadina", subappalto: false) }
        };
        var t = TestoPdf(o);
        Assert.Contains("modalità (per le acque, pre o post flussaggio) e momento del prelievo", t);
        Assert.Contains("Prezzi da All. 1 Offerta analisi di laboratorio", t);
        Assert.DoesNotContain("Comunicazione anticipata dei fuori limite", t);
        Assert.DoesNotContain("sono in vigore le Condizioni Generali", t);
    }
}
