using LaboratorioAI.Core.Servizi;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>21/12/2026 (definizione-ricerca-controlli-parametri.md): ricerca dei controlli anche dai parametri.</summary>
public class RicercaControlliTest
{
    private static ControlloDaCercare C(int id, string titolo, int uso, string[]? parametri = null, string[]? matrici = null,
        string? titoloCliente = null, string[]? metodi = null) =>
        new(id, titolo, titoloCliente, matrici ?? [], parametri ?? [], metodi ?? [], uso);

    private static readonly RicercaControlli Indice = new([
        C(10, "Potabilità completa D.Lgs 18/2023", 50, ["Escherichia coli", "Enterococchi", "pH", "Cloro residuo libero"], ["Acque destinate al consumo umano"]),
        C(11, "Legionella impianti", 300, ["Legionella spp.", "Legionella pneumophila"], ["Acque di impianto"], "Ricerca della Legionella"),
        C(12, "Pacchetto HACCP superfici", 900, ["Coliformi totali", "Carica batterica"], metodi: ["ISO 4833-1"]),
        C(13, "Pesce fresco", 5, ["Istamina"], ["Prodotti ittici"]),
        C(14, "Controllo vuoto", 0),
        C(1023, "Acque piscina", 20, ["pH", "Cloro combinato"]),
    ]);

    private static int[] Id(string q) => Indice.Cerca(q).Select(t => t.Controllo.IdControllo).ToArray();

    [Fact]
    public void TrovaDalParametro_NonSoloDalTitolo()
    {
        Assert.Equal(new[] { 13 }, Id("istamina"));
        Assert.Equal(new[] { 11 }, Id("pneumophila"));
    }

    [Fact]
    public void ParoleCorte_SoloInizioDiParola()
    {
        // «e. coli»: «E» solo come inizio di parola (Escherichia); il controllo 12 ha «coliformi» ma nessuna parola con E
        Assert.Equal(new[] { 10 }, Id("e. coli"));
        Assert.Equal(new[] { 12, 10 }, Id("coli"));   // «coli» (più di 2 lettere) anche dentro la parola: coliformi
        Assert.Equal(new[] { 10, 1023 }, Id("ph cloro"));
        Assert.Empty(Id("ia"));               // «ia» non è l'inizio di nessuna parola (anche se è dentro «Istamina»)
    }

    [Fact]
    public void TutteLeParole_QualunqueOrdine_AncheInCampiDiversi()
    {
        Assert.Equal(new[] { 10 }, Id("cloro consumo umano"));
        Assert.Equal(new[] { 10 }, Id("UMANO cloro"));
        Assert.Empty(Id("istamina cloro"));
    }

    [Fact]
    public void SenzaAccentiEMaiuscole()
    {
        Assert.Equal(new[] { 10 }, Id("POTABILITA"));
        Assert.Equal(new[] { 10 }, Id("potabilità"));
    }

    [Fact]
    public void CercaInTitoloCliente_MetodoEId()
    {
        Assert.Equal(new[] { 11 }, Id("ricerca della"));
        Assert.Equal(new[] { 12 }, Id("4833"));
        Assert.Equal(new[] { 1023 }, Id("1023"));
    }

    [Fact]
    public void Ordine_IdEsattoPoiPiuUsati()
    {
        Assert.Equal(new[] { 12, 10, 1023, 14 }, Id("c"));                                        // per uso
        var r = Indice.Cerca("10");
        Assert.Equal(10, r[0].Controllo.IdControllo);                                    // ID esatto per primo
        Assert.True(r[0].IdEsatto);
    }

    [Fact]
    public void ParametriTrovati_ConTrattiNelTestoOriginale()
    {
        var r = Indice.Cerca("e. coli").Single(t => t.Controllo.IdControllo == 10);
        var p = Assert.Single(r.ParametriTrovati.Where(x => x.Testo == "Escherichia coli"));
        Assert.Contains(p.Tratti, t => "Escherichia coli".Substring(t.Inizio, t.Lunghezza) == "coli");
        Assert.Contains(p.Tratti, t => t.Inizio == 0 && t.Lunghezza == 1);
        Assert.True(r.ParametriTrovati.Count <= RicercaControlli.MassimoParametriMostrati);
    }

    [Fact]
    public void ParametriMostrati_UnoPerOgniParola()
    {
        var r = Indice.Cerca("ph cloro").Single(t => t.Controllo.IdControllo == 10);
        Assert.Contains(r.ParametriTrovati, p => p.Testo == "pH");
        Assert.Contains(r.ParametriTrovati, p => p.Testo == "Cloro residuo libero");
    }

    [Fact]
    public void Piega_StessaLunghezza()
    {
        Assert.Equal("POTABILITA  D LGS", RicercaControlli.Piega("Potabilità, D.Lgs"));
        Assert.Equal("Potabilità, D.Lgs".Length, RicercaControlli.Piega("Potabilità, D.Lgs").Length);
    }

    [Fact]
    public void TestoVuoto_NessunRisultato() => Assert.Empty(Indice.Cerca("  ,. "));
}
