using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 19/12/2026: nomi da mostrare dei consulenti (clienti.NomiConsulenti), «non è un consulente», nomi iniziali.

public class NomiConsulentiTest
{
    private static NomeConsulente N(string codice, string? nome, bool non = false, bool attivo = true) =>
        new() { CodiceCommessaAzw = codice, NomeDaMostrare = nome, NonConsulente = non, Attivo = attivo };

    private static readonly Dictionary<string, string?> Azw = new() { ["MARCO"] = "Marco", ["GIANLU"] = "Gianluca", ["REMEDI"] = "Gianluca Remedia", ["PRE"] = "Prelievo campioni laboratorio" };

    [Fact]
    public void Applica_NomeDaMostrareAlPostoDiAzw()
    {
        var r = NomiConsulenti.Applica(Azw, new[] { N("marco ", "Sertori Marco"), N("PRE", null, non: true), N("GIANLU", "Remedia Gianluca", attivo: false) });
        Assert.Equal("Sertori Marco", r["MARCO"]);
        Assert.Equal("Prelievo campioni laboratorio", r["PRE"]);   // nome vuoto: resta AZW
        Assert.Equal("Gianluca", r["GIANLU"]);                     // riga disattivata: resta AZW
        Assert.Equal("Gianluca Remedia", r["remedi"]);             // senza riga: AZW
    }

    [Fact]
    public void NonConsulenti_SoloRigheAttive()
    {
        var s = NomiConsulenti.NonConsulenti(new[] { N("PRE", null, non: true), N("LUDO", "x", non: true, attivo: false), N("MARCO", "y") });
        Assert.Equal(new[] { "PRE" }, s.ToArray());
    }

    [Theory]
    [InlineData("  Sertori   Marco ", "Sertori Marco")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void NomePulito(string? dato, string? atteso) => Assert.Equal(atteso, NomiConsulenti.NomePulito(dato));

    [Fact]
    public void Iniziali_SoloQuelleCheMancano()
    {
        Assert.Equal(27, NomiConsulenti.Iniziali.Count);   // 21/12/2026: +GSIMON, CARAND, GIOELE, SABRIN, SCHERP
        var d = NomiConsulenti.DaInserire(new[] { "marco", "PRE" });
        Assert.Equal(25, d.Count);
        Assert.DoesNotContain(d, i => i.Codice == "MARCO");
        Assert.Empty(NomiConsulenti.DaInserire(NomiConsulenti.Iniziali.Select(i => i.Codice)));
        Assert.Equal(new[] { "ANDREA", "BUSCAG", "CARAND", "CHIARA", "LUDO", "PRE", "ZATT" },
            NomiConsulenti.Iniziali.Where(i => i.NonConsulente).Select(i => i.Codice).Order().ToArray());
        Assert.DoesNotContain(NomiConsulenti.Iniziali, i => i.Codice is "LUIPEL" or "MARTI");
        Assert.Equal("Massi Andrea", NomiConsulenti.Iniziali.Single(i => i.Codice == "ANDREA").Nome);
        Assert.Equal(NomiConsulenti.Iniziali.Count, NomiConsulenti.Iniziali.Select(i => i.Codice).Distinct().Count());
    }

    [Fact]
    public void Correzioni_SoloSeIlNomeEAncoraQuelloDiPrima()
    {
        var tabella = new[]
        {
            new NomeConsulente { CodiceCommessaAzw = "ANDREA", NomeDaMostrare = "Carloni Andrea" },
            new NomeConsulente { CodiceCommessaAzw = "SIMONC", NomeDaMostrare = "Simoncelli G." },          // cambiato a mano: resta
            new NomeConsulente { CodiceCommessaAzw = "MARCO", NomeDaMostrare = "Sertori Marco" },
        };
        var d = NomiConsulenti.DaCorreggere(tabella);
        Assert.Single(d);
        Assert.Equal("Massi Andrea", d[0].Correzione.NomeDopo);
        tabella[0].Attivo = false;
        Assert.Empty(NomiConsulenti.DaCorreggere(tabella));
    }

    private static ServizioCliente S(params EsecutoreServizio[] e) =>
        new(Macrocategorie.Sicurezza, false, true, e, new DateTime(2026, 5, 1), null, null);

    [Fact]
    public void Consulenti_StessoNomeUnaVolta_SenzaNonConsulenti()
    {
        var s = S(new EsecutoreServizio("GIANLU", "Remedia Gianluca", 3), new EsecutoreServizio("REMEDI", "Remedia Gianluca", 2), new EsecutoreServizio("PRE", "Prelievo", 1, NonConsulente: true));
        Assert.Equal("Remedia Gianluca", VistaPerCliente.Consulenti(s));
        Assert.Equal(NomiConsulenti.NessunConsulente, VistaPerCliente.Consulenti(S(new EsecutoreServizio("BUSCAG", "Buscaglia Matteo", 4, NonConsulente: true))));
        Assert.Equal("", VistaPerCliente.Consulenti(S()));
    }

    [Fact]
    public void SegueServizio_PerNomeOCodice_MaiINonConsulenti()
    {
        var s = S(new EsecutoreServizio("REMEDI", "Remedia Gianluca", 2), new EsecutoreServizio("BUSCAG", "Buscaglia Matteo", 1, NonConsulente: true));
        Assert.True(VistaPerCliente.SegueServizio(s, "Remedia Gianluca"));
        Assert.True(VistaPerCliente.SegueServizio(s, "remedi"));
        Assert.False(VistaPerCliente.SegueServizio(s, "Buscaglia Matteo"));
    }
}

// 19/12/2026: casella «solo i servizi del consulente».
public class SoloServiziDelConsulenteTest
{
    private static ServizioCliente S(string macro, string codice, string nome) =>
        new(macro, false, true, new[] { new EsecutoreServizio(codice, nome, 1) }, new DateTime(2026, 5, 1), null, null);

    [Fact]
    public void Spenta_TuttiIServizi()
    {
        var privacy = S(Macrocategorie.Privacy, "BONLA", "Bonci Laura");
        Assert.True(VistaPerCliente.InElenco(privacy, "Sertori Marco", casella: false));
    }

    [Fact]
    public void Accesa_SoloQuelliDelConsulente()
    {
        Assert.True(VistaPerCliente.InElenco(S(Macrocategorie.Sicurezza, "MARCO", "Sertori Marco"), "Sertori Marco", casella: true));
        Assert.False(VistaPerCliente.InElenco(S(Macrocategorie.Privacy, "BONLA", "Bonci Laura"), "Sertori Marco", casella: true));
    }

    [Fact]
    public void SenzaConsulente_LaCasellaNonConta()
    {
        Assert.False(VistaPerCliente.SoloDelConsulente(null, true));
        Assert.False(VistaPerCliente.SoloDelConsulente("", true));
        Assert.True(VistaPerCliente.InElenco(S(Macrocategorie.Privacy, "BONLA", "Bonci Laura"), "", casella: true));
        Assert.Equal("·", VistaPerCliente.SegnoAltri);
    }
}
