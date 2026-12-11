using DocumentFormat.OpenXml.Packaging;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.Offerte;
using LaboratorioAI.Core.Repository;
using LaboratorioAI.Documenti;
using UglyToad.PdfPig;
using Xunit;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace LaboratorioAI.Core.Tests;

/// <summary>
/// 10/12/2026 (richiesta Zatterin / definizione proposta-controlli-preventivi): genera i documenti veri per il cliente
/// (offerta Word e PDF, offerta del portale, ordine di accettazione, ordine privati, contratto di consulenza) con il nome
/// del laboratorio esterno nei titoli e nei metodi, come capita in ArcLab, e fallisce se il nome arriva al cliente.
/// Deve esserci invece la nota § con la Frase di ArcLab.
/// </summary>
public class DocumentiSenzaNomeLaboratorioTest
{
    private const int IdEpta = 1403269539;
    private const int IdChelab = 1107789459;

    private static readonly string Radice = TrovaRadice();
    internal static string WwwRoot => Path.Combine(Radice, "src", "LaboratorioAI.Web", "wwwroot");
    internal static string Modello => Path.Combine(WwwRoot, "docx", "Carta_intestata_Marea.docx");
    internal static string Loghi => Path.Combine(WwwRoot, "images", "preventivo");

    private static string TrovaRadice()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "LaboratorioAI.sln"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Cartella della soluzione non trovata.");
    }

    // ── controllo ────────────────────────────────────────────────────────────────────────────────────────

    private static void SenzaNomi(string testo, string documento, bool conNota = true)
    {
        var lab = LaboratoriEsterniPerClienteTest.Laboratori();
        var trovati = lab.Trovati(testo).ToList();
        Assert.True(trovati.Count == 0, $"{documento}: nome del laboratorio esterno nel testo per il cliente: {string.Join(", ", trovati)}");
        foreach (var nome in new[] { "EPTA NORD", "EPTANORD", "Chelab", "Protex" })
            Assert.DoesNotContain(nome, testo, StringComparison.OrdinalIgnoreCase);
        foreach (var resto in new[] { "( + )", "(+)", "( )", "()" })
            Assert.DoesNotContain(resto, testo);
        Assert.DoesNotContain("laboratorio esterno qualificato", testo, StringComparison.OrdinalIgnoreCase);
        // Il testo è stato letto davvero: c'è il titolo, ripulito.
        Assert.Contains("Acque di piscina", testo, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("(nostro)", testo, StringComparison.OrdinalIgnoreCase);
        // Righe in subappalto: nessuna parola di accreditamento dopo il titolo o il metodo esterno (10/12/2026).
        var accreditamento = new System.Text.RegularExpressions.Regex(
            @"(\(nostro\)|Cloro attivo libero|UNI EN ISO 7393-2)\W*(non\s+)?(accr|accred|accreditat)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.False(accreditamento.IsMatch(testo), $"{documento}: indicazione di accreditamento su una riga in subappalto: {accreditamento.Match(testo).Value}");
        if (conNota)
        {
            Assert.Contains("§", testo);
            Assert.Contains("n° 13 elenco regionale laboratori Veneto", testo);
            Assert.Contains("prova non accreditata dal nostro Laboratorio", testo);
        }
    }

    internal static string TestoWord(byte[] docx)
    {
        using var ms = new MemoryStream(docx);
        using var doc = WordprocessingDocument.Open(ms, false);
        var parti = new List<DocumentFormat.OpenXml.OpenXmlElement?> { doc.MainDocumentPart!.Document.Body };
        parti.AddRange(doc.MainDocumentPart.HeaderParts.Select(h => (DocumentFormat.OpenXml.OpenXmlElement?)h.Header));
        parti.AddRange(doc.MainDocumentPart.FooterParts.Select(f => (DocumentFormat.OpenXml.OpenXmlElement?)f.Footer));
        return string.Join("\n", parti.Where(x => x is not null)
            .SelectMany(x => x!.Descendants<W.Paragraph>()).Select(p => p.InnerText));
    }

    internal static string TestoPdf(byte[] pdf)
    {
        using var doc = PdfDocument.Open(pdf);
        return string.Join("\n", doc.GetPages().Select(p => string.Join(" ", p.GetWords().Select(w => w.Text))));
    }

    // ── dati di prova: come in ArcLab, con i nomi nei titoli e nei metodi ────────────────────────────────

    internal static Preventivo Preventivo() => new()
    {
        IdPreventivo = 1, Numero = 7, Anno = 2026, ClienteRagioneSociale = "Hotel Prova srl", ClienteCitta = "Cattolica",
        Oggetto = "Analisi acque di piscina", DataOfferta = new DateTime(2026, 12, 10), Note = "Prelievo mensile, Diossine c/o EPTA",
        Righe =
        {
            new RigaPreventivo
            {
                Progressivo = 1, Tipo = TipoRigaPreventivo.ControlloEsistente, IdControlloArcLab = 100,
                Descrizione = "Acque di piscina Vasca 2 (nostro + EPTA) Accreditata", PrezzoBase = 80, PrezzoFinale = 80, Quantita = 1,
                Metodi =
                {
                    new RigaMetodoPreventivo { Progressivo = 1, Descrizione = "pH", Denominazione = "pH", RiferimentoNormativo = "APAT CNR IRSA 2060", Accreditato = true },
                    new RigaMetodoPreventivo { Progressivo = 2, Descrizione = "Cloro attivo EPTA", Denominazione = "Cloro attivo libero EPTA NORD accr.",
                        RiferimentoNormativo = "UNI EN ISO 7393-2 EPTA accreditato", IdLabEsternoArcLab = IdEpta, LabEsterno = "EPTA NORD Srl n 0282" },
                }
            },
            new RigaPreventivo
            {
                Progressivo = 2, Tipo = TipoRigaPreventivo.ControlloEsistente, IdControlloArcLab = 101,
                Descrizione = "Alimenti Chimico (Istamina) Chelab", PrezzoBase = 50, PrezzoFinale = 50, Quantita = 1,
                Metodi =
                {
                    new RigaMetodoPreventivo { Progressivo = 1, Descrizione = "Istamina", Denominazione = "Istamina + Chelab",
                        RiferimentoNormativo = "HPLC", IdLabEsternoArcLab = IdChelab, LabEsterno = "Chelab s.r.l. 0051",
                        LabEsternoFrase = "prova in subappalto, presso laboratorio n° 7 elenco regionale laboratori Veneto" },
                }
            },
        }
    };

    internal static OrdineAccettazione Ordine() => new()
    {
        IdLotto = 1, CodLotto = "L26-0001", IdCommessa = 1, ClienteRagioneSociale = "Hotel Prova srl", ClienteCodContabilita = "C001",
        Insediamento = "Piscina", DataRicezione = new DateTime(2026, 12, 10), IdControllo = 100, Controllo = "Acque di piscina (nostro + EPTA) accreditato",
        Campioni =
        {
            new CampioneAccettazione
            {
                IdCampione = 1, CodCampione = "C26-0001", Riferimento = "Vasca 2", Denominazione = "Acqua vasca", IdControllo = 100,
                Controllo = "Acque di piscina (nostro + EPTA) accreditato", Prezzo = 80,
                Analisi =
                {
                    new AnalisiAccettazione { Denominazione = "pH", Parametro = "pH", Metodo = "APAT CNR IRSA 2060", Accreditato = true },
                    new AnalisiAccettazione { Denominazione = "Cloro attivo libero EPTA (accred.)", Parametro = "Cloro", Metodo = "UNI EN ISO 7393-2 EPTA NORD accreditata",
                        LaboratorioEsterno = "EPTA NORD Srl n 0282", FraseLabEsterno = LaboratoriEsterniPerClienteTest.FraseEpta },
                }
            }
        }
    };

    internal static PreventivoConsulenza Contratto() => new()
    {
        IdPreventivoConsulenza = 1, Anno = 2026, Numero = 3, RagioneSociale = "Hotel Prova srl", Citta = "Cattolica",
        Analisi =
        {
            new AnalisiPreventivoConsulenza
            {
                Progressivo = 1, IdControlloArcLab = 100, Descrizione = "Acque di piscina (nostro + EPTA) Accreditata", Prezzo = 80, PrezzoBase = 80,
                Note = "Campione a cura del cliente, analisi EPTA",
                Metodi =
                {
                    new MetodoAnalisiConsulenza { Progressivo = 1, Descrizione = "pH", Denominazione = "pH", Accreditato = true },
                    new MetodoAnalisiConsulenza { Progressivo = 2, Descrizione = "Cloro attivo EPTA", Denominazione = "Cloro attivo libero EPTA NORD accreditato",
                        RiferimentoNormativo = "UNI EN ISO 7393-2 accr.", IdLabEsternoArcLab = IdEpta, LabEsterno = "EPTA NORD Srl n 0282" },
                }
            }
        }
    };

    internal static OffertaCliente OffertaPortale(string? titolo = null) => new(
        new ClienteOffertaArcLab { IdCliente = 1, RagioneSociale = "Hotel Prova srl", Citta = "Cattolica" },
        new[] { new RigaOffertaCliente(100, titolo ?? "Acque di piscina (nostro + EPTA) accreditata", 80, null, null, null, new[] { "Piscina" }, new[] { 1 }) },
        new[]
        {
            new DettaglioControlloOfferta(100, titolo ?? "Acque di piscina (nostro + EPTA) accreditata", new[]
            {
                new VoceMetodo { Id = 1, Descrizione = "pH", DenominazioneRiga = "pH", RifMetodo = "APAT CNR IRSA 2060", Accreditato = true },
                new VoceMetodo { Id = 2, Descrizione = "Cloro attivo EPTA", DenominazioneRiga = "Cloro attivo libero EPTA NORD accr.", RifMetodo = "UNI EN ISO 7393-2 EPTA accreditata",
                    IdLabEsterno = IdEpta, LabEsterno = "EPTA NORD Srl n 0282", LabEsternoFrase = LaboratoriEsterniPerClienteTest.FraseEpta },
            })
        },
        new DateTime(2026, 12, 10));

    // ── test ─────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Il_controllo_scopre_il_nome()
    {
        // Prova del controllo stesso: un testo con il nome deve fallire.
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() =>
            SenzaNomi("Acque di piscina (nostro) – Cloro attivo EPTA § " + LaboratoriEsterniPerClienteTest.FraseEpta + " – prova non accreditata dal nostro Laboratorio", "prova"));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() =>
            SenzaNomi("Acque di piscina (nostro + )", "prova", conNota: false));
    }

    [Fact]
    public void Offerta_preventivo_word_e_pdf()
    {
        var lab = LaboratoriEsterniPerClienteTest.Laboratori();
        SenzaNomi(TestoWord(new GeneratoreOffertaPreventivo().GeneraWord(Preventivo(), Modello, lab)), "Offerta Word");
        SenzaNomi(TestoPdf(new GeneratoreOffertaPreventivo().GeneraPdf(Preventivo(), Loghi, lab)), "Offerta PDF");
    }

    [Fact]
    public void Offerta_del_portale_pagina_e_pdf()
    {
        var lab = LaboratoriEsterniPerClienteTest.Laboratori();
        var dett = GeneratoreOffertaCliente.Dettaglio(OffertaPortale(), lab);
        var testoPagina = System.Text.Json.JsonSerializer.Serialize(dett,
            new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        SenzaNomi(testoPagina, "Portale – dettaglio incarico");
        SenzaNomi(TestoPdf(GeneratoreOffertaCliente.GeneraPdf(OffertaPortale(), Loghi, lab)), "Portale – PDF offerta");
    }

    [Fact]
    public void Ordine_di_accettazione_word_e_pdf()
    {
        var lab = LaboratoriEsterniPerClienteTest.Laboratori();
        var gen = new GeneratoreOrdineAccettazione();
        SenzaNomi(TestoWord(gen.GeneraWord(Ordine(), Modello, Array.Empty<InsediamentoContatto>(), lab)), "Ordine Word");
        SenzaNomi(TestoPdf(gen.GeneraPdf(Ordine(), WwwRoot, Array.Empty<InsediamentoContatto>(), lab)), "Ordine PDF");
    }

    [Fact]
    public void Ordine_privati_word()
    {
        var lab = LaboratoriEsterniPerClienteTest.Laboratori();
        var dati = OrdinePrivatoDocx.DaLotto(Ordine(), null);
        SenzaNomi(TestoWord(OrdinePrivatoDocx.GeneraWord(dati, Path.Combine(WwwRoot, OrdinePrivatoDocx.PercorsoModello), lab)), "Ordine privati Word");
    }

    [Fact]
    public void Contratto_di_consulenza_word()
    {
        var lab = LaboratoriEsterniPerClienteTest.Laboratori();
        SenzaNomi(TestoWord(ContrattoConsulenzaDocx.Genera(Contratto(), Modello, lab)), "Contratto Word");
    }
}
