using System.Text.RegularExpressions;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.TitoliCliente;
using LaboratorioAI.Documenti;
using Xunit;
using D = LaboratorioAI.Core.Tests.DocumentiSenzaNomeLaboratorioTest;

namespace LaboratorioAI.Core.Tests;

/// <summary>
/// 11/12/2026 (Mirko): nei documenti per il cliente va il titolo confermato del controllo, se la descrizione è ancora
/// quella di ArcLab; il codice va a parte, «Cod. NNNN» (preventivo, offerta laboratorio e portale, ordine di
/// accettazione, ordine dei privati, contratto). Definizione: analisi-titoli-cliente-controlli.md §8.
/// </summary>
public class TitoliClienteNeiDocumentiTest
{
    private const string TitoloArcLab = "Acque di piscina (nostro + EPTA) accreditato";
    private const string Confermato = "Acqua di piscina – Chimica (pH, cloro attivo libero)";

    private static LaboratorioAI.Core.Offerte.LaboratoriEsterniPerCliente Lab() =>
        LaboratoriEsterniPerClienteTest.Laboratori([new TitoloConfermatoCliente(100, Confermato, TitoloArcLab)]);

    // ── regola ───────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Titolo_confermato_solo_se_la_descrizione_e_quella_di_ArcLab()
    {
        var lab = Lab();
        Assert.Equal(Confermato, lab.TitoloControllo(100, TitoloArcLab, subappalto: true));
        Assert.Equal(Confermato, lab.TitoloControllo(100, "  acque di piscina  (nostro + EPTA) ACCREDITATO ", subappalto: true));   // spazi e maiuscole
        Assert.Equal(Confermato, lab.TitoloControllo(100, null, subappalto: false));                                                // niente testo
        Assert.Equal(Confermato, lab.TitoloControllo(100, Confermato, subappalto: false));
        // Descrizione scritta dall'operatore: resta la sua, ripulita (decisione 2).
        Assert.Equal("Piscina hotel, vasca grande (nostro)", lab.TitoloControllo(100, "Piscina hotel, vasca grande (nostro + EPTA)", subappalto: true));
        // Senza titolo confermato o senza controllo (gruppi): il testo ripulito, come prima.
        Assert.Equal("Alimenti Chimico (Istamina)", lab.TitoloControllo(101, "Alimenti Chimico (Istamina) Chelab", subappalto: true));
        Assert.Equal("Acque di piscina (nostro)", lab.TitoloControllo(null, TitoloArcLab, subappalto: true));
        Assert.True(lab.HaTitoloConfermato(100));
        Assert.False(lab.HaTitoloConfermato(101));
    }

    [Theory]
    [InlineData(null, 3532, "Cod. 3532")]
    [InlineData("3532-3600", null, "Cod. 3532, 3600")]
    [InlineData("3532-L00002", null, "Cod. 3532")]     // il controllo libero non è in ArcLab: niente codice
    [InlineData("L00001-L00002", null, "")]
    [InlineData(null, null, "")]
    public void Riga_del_codice(string? gruppo, int? id, string atteso) =>
        Assert.Equal(atteso, TitoliNeiDocumenti.RigaCodice(gruppo, id));

    [Fact]
    public void Proposte_e_controlli_liberi_senza_codice()
    {
        // 11/12/2026 (Mirko): un controllo non ancora in ArcLab nei documenti per il cliente non ha codice.
        var p = D.Preventivo();
        p.Righe.Add(new RigaPreventivo { Progressivo = 3, Tipo = TipoRigaPreventivo.PropostaControllo, IdPropostaControllo = 12,
            Descrizione = "Tamponi superfici proposti", PrezzoBase = 30, PrezzoFinale = 30, Quantita = 1 });
        p.Righe.Add(new RigaPreventivo { Progressivo = 4, Tipo = TipoRigaPreventivo.ControlloLibero, RifLocale = "L00001",
            Descrizione = "Analisi a campo libero", PrezzoBase = 20, PrezzoFinale = 20, Quantita = 1 });
        var gen = new GeneratoreOffertaPreventivo();
        foreach (var testo in new[] { D.TestoWord(gen.GeneraWord(p, D.Modello, Lab())), D.TestoPdf(gen.GeneraPdf(p, D.Loghi, Lab())) })
        {
            Assert.Contains("Analisi di laboratorio – Tamponi superfici proposti", testo);
            Assert.Contains("Analisi di laboratorio – Analisi a campo libero", testo);
            Assert.DoesNotContain("P0012", testo);
            Assert.DoesNotContain("L00001", testo);
            Assert.DoesNotContain("Proposta", testo);
        }
    }

    // ── documenti veri ───────────────────────────────────────────────────────────────────────────────────

    private static void ControllaDocumento(string testo, string documento)
    {
        Assert.True(testo.Contains(Confermato), $"{documento}: manca il titolo confermato.");
        Assert.True(Regex.IsMatch(testo, @"Cod\.\s*100\b"), $"{documento}: manca «Cod. 100».");
        Assert.False(testo.Contains("ID controllo", StringComparison.OrdinalIgnoreCase), $"{documento}: c'è ancora «ID controllo».");
        Assert.False(Regex.IsMatch(testo, @"\(ID \d"), $"{documento}: c'è ancora «(ID …)» attaccato al titolo.");
        Assert.False(testo.Contains("ACQUA DI PISCINA"), $"{documento}: il titolo è stato scritto in maiuscolo.");
    }

    private static Preventivo PreventivoConTitoloArcLab()
    {
        var p = D.Preventivo();
        p.Righe[0].Descrizione = TitoloArcLab;
        return p;
    }

    [Fact]
    public void Preventivo_word_e_pdf()
    {
        var lab = Lab();
        var gen = new GeneratoreOffertaPreventivo();
        foreach (var (testo, nome) in new[]
        {
            (D.TestoWord(gen.GeneraWord(PreventivoConTitoloArcLab(), D.Modello, lab)), "Preventivo Word"),
            (D.TestoPdf(gen.GeneraPdf(PreventivoConTitoloArcLab(), D.Loghi, lab)), "Preventivo PDF"),
        })
        {
            ControllaDocumento(testo, nome);
            Assert.Contains(TitoliNeiDocumenti.PrefissoAnalisi + Confermato, testo);
            Assert.DoesNotContain("ANALISI DI LABORATORIO —", testo);
            // Il controllo senza titolo confermato resta con il testo ripulito e il suo codice.
            Assert.Contains("Analisi di laboratorio – Alimenti Chimico (Istamina)", testo);
            Assert.Matches(@"Cod\.\s*101\b", testo);
        }
    }

    [Fact]
    public void Preventivo_con_descrizione_dell_operatore()
    {
        var p = D.Preventivo();
        p.Righe[0].Descrizione = "Piscina dell'hotel, vasca grande";
        var testo = D.TestoWord(new GeneratoreOffertaPreventivo().GeneraWord(p, D.Modello, Lab()));
        Assert.Contains("Analisi di laboratorio – Piscina dell'hotel, vasca grande", testo);
        Assert.DoesNotContain(Confermato, testo);
        Assert.Matches(@"Cod\.\s*100\b", testo);
    }

    [Fact]
    public void Offerta_laboratorio_pdf_e_portale()
    {
        var lab = Lab();
        var o = D.OffertaPortale(TitoloArcLab);
        ControllaDocumento(D.TestoPdf(GeneratoreOffertaCliente.GeneraPdf(o, D.Loghi, lab)), "Offerta laboratorio PDF");
        // Portale: stessi testi (tabella prezzi e dettaglio); il codice lo scrive la pagina accanto.
        Assert.Equal(Confermato, GeneratoreOffertaCliente.Incarico(o, o.Righe[0], lab));
        var dett = GeneratoreOffertaCliente.Dettaglio(o, lab);
        Assert.Equal(Confermato, dett.Controlli[0].Titolo);
        Assert.Equal(100, dett.Controlli[0].IdControllo);
    }

    [Fact]
    public void Ordine_di_accettazione_word_e_pdf()
    {
        var lab = Lab();
        var gen = new GeneratoreOrdineAccettazione();
        ControllaDocumento(D.TestoWord(gen.GeneraWord(D.Ordine(), D.Modello, Array.Empty<LaboratorioAI.Core.Modelli.InsediamentoContatto>(), lab)), "Ordine Word");
        ControllaDocumento(D.TestoPdf(gen.GeneraPdf(D.Ordine(), D.WwwRoot, Array.Empty<LaboratorioAI.Core.Modelli.InsediamentoContatto>(), lab)), "Ordine PDF");
    }

    [Fact]
    public void Ordine_privati_word()
    {
        var dati = OrdinePrivatoDocx.DaLotto(D.Ordine(), null);
        var testo = D.TestoWord(OrdinePrivatoDocx.GeneraWord(dati, Path.Combine(D.WwwRoot, OrdinePrivatoDocx.PercorsoModello), Lab()));
        ControllaDocumento(testo, "Ordine privati Word");
        Assert.Contains("Analisi – " + Confermato, testo);
    }

    [Fact]
    public void Contratto_di_consulenza_word()
    {
        var c = D.Contratto();
        c.Analisi[0].Descrizione = TitoloArcLab;
        ControllaDocumento(D.TestoWord(ContrattoConsulenzaDocx.Genera(c, D.Modello, Lab())), "Contratto Word");
    }
}
