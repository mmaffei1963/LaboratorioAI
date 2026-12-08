using LaboratorioAI.Core.Qualita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 07/12/2026 Procedure di prova, fase 1: riconoscimento di intestazione e sezioni (definizione-qualita-procedure-prova.md).
public class MotoreProcedureProvaTest
{
    private static BloccoPp P(string testo, bool numerato = false, bool grassetto = false) =>
        new(numerato ? FormaBloccoPp.Elenco : FormaBloccoPp.Paragrafo, testo, MotoreProcedureProva.Html(testo), numerato, grassetto);

    [Fact]
    public void Intestazione_NumeriSpezzati_PercorsoIgnorato()
    {
        var i = MotoreProcedureProva.LeggiIntestazione(
        [
            "PROCEDURA DI PROVA", "MARE. A srl.", "UNI EN 27888:1995", "PP07-36 ", "Conducibilità elettrica",
            "REVISIONE: N° 0 9 del 24 /0 3 /2 5", "Pagina 1 di 9", @"H:\MARE A\QUALITA\PP07-36 Conducibilità rev 08.doc",
        ]);
        Assert.Equal("PP07-36", i.Codice);
        Assert.Equal("UNI EN 27888:1995", i.Norma);
        Assert.Equal("Conducibilità elettrica", i.Parametro);
        Assert.Null(i.Matrice);
        Assert.Equal(9, i.NumeroRevisione);
        Assert.Equal(new DateOnly(2025, 3, 24), i.DataRevisione);
    }

    [Fact]
    public void Intestazione_MatriceTraParentesi_ParametroSuDueRighe()
    {
        var a = MotoreProcedureProva.LeggiIntestazione(["PROCEDURA DI PROVA", "MARE. A srl.", "ISO 11731", "PP07-70 Legionella spp (acque)", "REVISIONE: N° 05 del 26/02/26"]);
        Assert.Equal("Legionella spp", a.Parametro);
        Assert.Equal("acque", a.Matrice);

        var b = MotoreProcedureProva.LeggiIntestazione(["MARE. A srl.", "AFNOR 3M 01/09-04/03 B", "PP07-58 Stafilococchi coagulasi positivi (Staphylococcus aureus e altre", "specie)", "REVISIONE: N° 03 del 12/02//24"]);
        Assert.Equal("Stafilococchi coagulasi positivi (Staphylococcus aureus e altre specie)", b.Parametro);
        Assert.Null(b.Matrice); // la parentesi non è una matrice
        Assert.Equal(new DateOnly(2024, 2, 12), b.DataRevisione); // doppia barra tollerata
    }

    [Theory]
    [InlineData("Condizioni Ambientali", TipoSezionePp.Rimando, null, null)]
    [InlineData("Materiale di riferimento", TipoSezionePp.Riferimento, null, null)]
    [InlineData("Pagina 4, punto 8.1 Preparazione del campione di prova", TipoSezionePp.PuntoNorma, "8.1", 4)]
    [InlineData("Pagina 2, Metodo qualitativo,punto 4.1.4", TipoSezionePp.PuntoNorma, "4.1.4", 2)]
    [InlineData("Punto 5.8 Bagno ad ultrasuoni", TipoSezionePp.PuntoNorma, "5.8", null)]
    [InlineData(" 8.1 Preparazione del campione", TipoSezionePp.PuntoNorma, "8.1", null)]
    [InlineData("Pagina 7, punto A.2 Incertezza estesa delle soluzioni tampone", TipoSezionePp.PuntoNorma, "A.2", 7)]
    [InlineData("Pagina 8, Allegato B", TipoSezionePp.PuntoNorma, "Allegato B", 8)]
    [InlineData("VERIFICA PRESTAZIONALE", TipoSezionePp.VerificaPrestazionale, null, null)]
    [InlineData("STIMA DELL’INCERTEZZA", TipoSezionePp.Incertezza, null, null)]
    [InlineData("Campionamento", TipoSezionePp.Campionamento, null, null)]
    [InlineData("Pagina 4, punto 8 Campionamento", TipoSezionePp.PuntoNorma, "8", 4)]
    [InlineData("Premessa del laboratorio", TipoSezionePp.Altro, null, null)]
    public void Classifica_Titoli(string titolo, TipoSezionePp tipo, string? punto, int? pagina)
    {
        var c = MotoreProcedureProva.Classifica(titolo);
        Assert.Equal(tipo, c.Tipo);
        Assert.Equal(punto, c.Punto);
        Assert.Equal(pagina, c.Pagina);
    }

    [Fact]
    public void Rimandi_Normalizzati()
    {
        var r = MotoreProcedureProva.Rimandi("Vedi, IO N°07-08 e PRO N° 04; vedi anche IO 07-08, IO N° 13 - 01");
        Assert.Equal(["IO 07-08", "PRO 04", "IO 13-01"], r);
    }

    [Fact]
    public void Sezioni_ApplicatoEPuntatiDopoVerifica()
    {
        var s = MotoreProcedureProva.Sezioni(
        [
            P("Integrazioni e specifiche operative", grassetto: true),
            P("Misure di sicurezza", true, true), P("Vedi, IO N°07-10"),
            P("Punto 5.8 Bagno ad ultrasuoni", true, true), P("Non applicato"),
            P("Punto 8.3.2 Trattamento Acido", true, true), P("Applicato, come già descritto"),
            P("Taratura", grassetto: true), P("Semestrale"),
            P("VERIFICA PRESTAZIONALE", grassetto: true), P("Sr = 1,5"),
            P("a: valori di positività", true, true), // elenco nelle formule: non apre sezione
            P("STIMA DELL'INCERTEZZA", grassetto: true), P("Approccio olistico"),
        ]);
        Assert.Equal(5, s.Count);
        Assert.Equal(["IO 07-10"], s[0].Rimandi);
        Assert.Equal(ApplicatoPp.No, s[1].Applicato);
        Assert.Equal(ApplicatoPp.Si, s[2].Applicato);
        Assert.Contains("Taratura", s[2].Testo); // sottotitolo non puntato: resta nella sezione
        Assert.Equal(TipoSezionePp.VerificaPrestazionale, s[3].Tipo);
        Assert.Contains("<ul><li>a: valori", s[3].Html);
        Assert.Equal(TipoSezionePp.Incertezza, s[4].Tipo);
    }

    [Fact]
    public void Analizza_Avvisi()
    {
        var p = MotoreProcedureProva.Analizza(
            ["MARE. A srl.", "ISO 6222", "PP07-04 Microrganismi (acque)", "REVISIONE: N° 08 del 12/02/24"],
            [P("8 Procedura", true, true), P("8.1 Preparazione", true, true), P("testo"),
             P("8.3 Isolamento", true, true), P("x"), P("8.3 Conferma", true, true), P("y"),
             P("Campionamento", true, true), P("z")],
            "PP07-04 Microrganismi rev 07.docx");
        Assert.Contains(p.Avvisi, a => a.Contains("revisione 7, l'intestazione 8"));
        Assert.Contains(p.Avvisi, a => a.Contains("Punto 8.3 usato 2 volte"));
        Assert.Equal("Superfici", p.MatriceProposta); // c'è la sezione Campionamento: versione «superfici»
        Assert.Equal("Microbiologia", p.RepartoProposto);
        Assert.Contains(p.Avvisi, a => a.Contains("VERIFICA PRESTAZIONALE"));
        Assert.DoesNotContain(p.Avvisi, a => a.Contains("8 Procedura")); // capitolo con sottopunti: non è vuoto
    }

    [Theory]
    [InlineData("pH", "Chimica")]
    [InlineData("Conducibilità elettrica", "Chimica")]
    [InlineData("Ione Ammonio", "Chimica")]
    [InlineData("Legionella spp", "Microbiologia")]
    [InlineData("Escherichia coli beta-glucuronidasi (MPN)", "Microbiologia")]
    public void RepartoProposto_DalParametro(string parametro, string reparto) =>
        Assert.Equal(reparto, MotoreProcedureProva.RepartoProposto(parametro));

    [Fact]
    public void MatriceProposta_DallIntestazione()
    {
        var acque = new IntestazionePp("PP07-70", "Legionella spp", "acque", "ISO 11731", 5, null);
        Assert.Equal("Acque", MotoreProcedureProva.MatriceProposta(acque, []));
        var swab = acque with { Matrice = "superfici swab" };
        Assert.Equal("Superfici", MotoreProcedureProva.MatriceProposta(swab, []));
        Assert.Null(MotoreProcedureProva.MatriceProposta(acque with { Matrice = null }, []));
    }

    // ── Abbinamento ai metodi ArcLab (dati presi dai metodi accreditati veri) ──

    private static readonly PpPerAbbinamento[] Procedure =
    [
        new(55, "PP07-55", "Microrganismi aerobi mesofili", "AFNOR 3M 01/01-09/89", null),
        new(60, "PP07-60", "Microrganismi aerobi mesofili", "AFNOR 3M 01/01-09/89", "Superfici"),
        new(51, "PP07-51", "Microrganismi a 30°C", "UNI EN ISO 4833-2:2013", "Superfici"),
        new(52, "PP07-52", "Batteri coliformi, Escherichia coli", "ISO 9308-1:2014 (Con modifica incubazione AMD.1:2016)", "Acque"),
        new(04, "PP07-04", "Microrganismi vitali a 22°C e 36°C", "UNI EN ISO 6222:2001", "Acque"),
        new(68, "PP07-68", "Salmonella spp (ricerca)", "AFNOR BRD 07/11-12/05", null),
        new(69, "PP07-69", "Salmonella spp", "AFNOR BRD 07/11-12/05", null),
        new(35, "PP07-35", "pH", "UNI EN ISO 10523:2012", "Acque"),
    ];

    [Theory]
    [InlineData("UNI EN ISO 4833-2:2013", "4833-2")]
    [InlineData("AFNOR 3M 01/06-09/97", "01/06-09/97")]
    [InlineData("NordVal Compact dry EC n.36 2008", "36")]
    [InlineData("AOAC 997.02 2000", "997.02")]
    [InlineData("	UNI EN 27888:1995 Correzione a 25°C", "27888")]
    [InlineData("#link#ISO 11731:2017", "11731")] // il link tra cancelletti si ignora
    public void CodiceNorma_SenzaAnno(string norma, string? atteso) =>
        Assert.Equal(atteso, MotoreProcedureProva.CodiceNorma(norma));

    [Fact]
    public void ProponiPp_MatriceSeparaLeCoppie()
    {
        var sup = MotoreProcedureProva.ProponiPp(new(5073, "(Superfici) microrganismi a 30", "Microrganismi aerobi mesofili", "AFNOR 3M 01/01-09/89 - 72h 30°C"), Procedure);
        Assert.Equal([60], sup.IdProcedure);
        var ali = MotoreProcedureProva.ProponiPp(new(5009, "Conta di microrganismi a 30°C 1 U.C.", "Microrganismi aerobi mesofili", "AFNOR 3M 01/01-09/89 - 72h 30°C"), Procedure);
        Assert.Equal([55], ali.IdProcedure);
        // Norma con anno diverso (2013 nella PP, 2022 in ArcLab): stesso metodo.
        var iso = MotoreProcedureProva.ProponiPp(new(430, "(Superfici) microrganismi a 30", "Microrganismi a 30°C", "UNI EN ISO 4833-2:2022"), Procedure);
        Assert.Equal([51], iso.IdProcedure);
        Assert.Equal([52], MotoreProcedureProva.ProponiPp(new(4996, "(Acqua) Conta Escherichia coli in 100 ml", "Escherichia coli", "ISO 9308-1:2014/Amd 1:2016"), Procedure).IdProcedure);
        Assert.Equal([04], MotoreProcedureProva.ProponiPp(new(472, "(Acqua) Microrganismi vitali a 36 °C", "Microrganismi vitali a 36 °C", "UNI EN ISO 6222:2001 - 44 h 36°C"), Procedure).IdProcedure);
    }

    [Fact]
    public void ProponiPp_DuePpNonSeparabili_DaScegliere()
    {
        // Due PP senza matrice indicata con la stessa norma e parametro: si propongono tutte e due.
        var p = MotoreProcedureProva.ProponiPp(new(5454, "(Superfici) Salmonella spp.", "Salmonella spp.", "AFNOR BRD 07/11-12/05 short protocol"), Procedure);
        Assert.True(p.DaScegliere);
        Assert.Equal([68, 69], p.IdProcedure.Order());
        Assert.Empty(MotoreProcedureProva.ProponiPp(new(1, "(Acqua) Conducibilità", "Conducibilità", "UNI EN 27888:1995"), Procedure).IdProcedure);
        // Metodo alimenti, unica PP con quella norma è «Superfici»: proposta ma da scegliere a mano.
        var m421 = MotoreProcedureProva.ProponiPp(new(520, "Conta di microrganismi a 30°C 1 U.C.", "Microrganismi a 30°C", "UNI EN ISO 4833-2:2022"), Procedure);
        Assert.Equal([51], m421.IdProcedure);
        Assert.True(m421.DaScegliere);
        // Parametro corto: «pH» basta.
        Assert.Equal([35], MotoreProcedureProva.ProponiPp(new(4950, "(Acqua) pH", "pH", "EN ISO 10523:2012"), Procedure).IdProcedure);
    }

    [Fact]
    public void MatriceMetodo_DalPrefisso()
    {
        Assert.Equal("Acque", MotoreProcedureProva.MatriceMetodo("(Acqua) pH"));
        Assert.Equal("Superfici", MotoreProcedureProva.MatriceMetodo("(Superfici) Enterobacteriaceae"));
        Assert.Null(MotoreProcedureProva.MatriceMetodo("Conta di Lieviti"));
    }

    // ── Confronto ed evidenziazioni ──

    private static SezionePp S(int ordine, string titolo, string testo, string? punto = null) =>
        new(ordine, punto is null ? TipoSezionePp.Rimando : TipoSezionePp.PuntoNorma, titolo, punto, null, ApplicatoPp.NonIndicato, testo, testo, []);

    [Fact]
    public void Confronta_CambiateAggiunteTolte()
    {
        var vecchia = new[] { S(1, "Condizioni Ambientali", "Vedi IO 07-08"), S(2, "Pagina 4, punto 8.1 Prep", "testo A", "8.1"), S(3, "punto 9 Esame", "x", "9") };
        var nuova = new[] { S(1, "Condizioni ambientali", "Vedi  IO 07-08"), S(2, "Pagina 5, punto 8.1 Preparazione", "testo B", "8.1"), S(3, "punto 10 Risultati", "y", "10") };
        var c = MotoreProcedureProva.Confronta(vecchia, nuova);
        Assert.Equal(StatoConfrontoPp.Uguale, c[0].Stato);    // spazi e maiuscole non contano
        Assert.Equal(StatoConfrontoPp.Cambiata, c[1].Stato);  // stesso punto, testo diverso (titolo e pagina cambiati non importano)
        Assert.Equal(StatoConfrontoPp.Aggiunta, c[2].Stato);
        Assert.Equal(StatoConfrontoPp.Tolta, c[3].Stato);
        Assert.Null(c[3].OrdineNuova);
    }

    [Fact]
    public void Evidenzia_SoloNelTestoNonNeiTag()
    {
        var html = "<p>Vedi, IO N°07-08 e il GVPC</p><img src=\"pp-img:1\" alt=\"Figura\">";
        var r = MotoreProcedureProva.EvidenziaRimandi(html);
        Assert.Contains("<mark class=\"pp-rimando\">IO N°07-08</mark>", r);
        var e = MotoreProcedureProva.Evidenzia(html, "img");
        Assert.Contains("src=\"pp-img:1\"", e); // il tag non si tocca
        Assert.DoesNotContain("pp-trovato", e);
        Assert.Contains("<mark class=\"pp-trovato\">gvpc</mark>", MotoreProcedureProva.Evidenzia("il gvpc", "GVPC"));
        Assert.Contains("<mark class=\"pp-trovato\">GVPC</mark>", MotoreProcedureProva.Estratto("supplemento selettivo GVPC, è tossico", "gvpc"));
    }
}
