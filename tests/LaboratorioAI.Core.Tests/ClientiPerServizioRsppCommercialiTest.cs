using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 21/12/2026: Clienti per servizio – RSPP esterno, commerciale, mese di lavorazione (richieste di Laura e Selene).

public class AggiornamentoRsppTest
{
    private static AbbinamentoMacrocategoria A(int id, string tipo, string valore, string macro, string? parole = null) =>
        new() { IdAbbinamentoMacrocategoria = id, Tipo = tipo, Valore = valore, Macrocategoria = macro, ParoleDescrizione = parole };

    /// <summary>Le regole di Sicurezza e Formazione come sono oggi in produzione.</summary>
    private static List<AbbinamentoMacrocategoria> ComeInProduzione() => new()
    {
        A(1, TipiAbbinamento.TipoIncarico, "93-111", Macrocategorie.Sicurezza),
        A(8, TipiAbbinamento.TipoIncarico, "126-183", Macrocategorie.Formazione),
        A(41, TipiAbbinamento.VoceAzw, "626", Macrocategorie.Sicurezza),
        A(42, TipiAbbinamento.VoceAzw, "RSP", Macrocategorie.Sicurezza),
        A(15, TipiAbbinamento.VoceAzw, "O62", Macrocategorie.Formazione),
        A(70, TipiAbbinamento.Parola, "DUVRI", Macrocategorie.Sicurezza),
        A(74, TipiAbbinamento.Parola, "RSPP", Macrocategorie.Sicurezza),
        A(75, TipiAbbinamento.Parola, "corso", Macrocategorie.Formazione),
    };

    private static List<AbbinamentoMacrocategoria> Aggiornate()
    {
        var righe = ComeInProduzione();
        var p = AggiornamentoRspp.Calcola(righe);
        foreach (var (r, m) in p.DaCambiare) { r.Valore = m.NuovoValore; r.ParoleDescrizione = m.NuoveParole; r.Macrocategoria = m.NuovaMacro; }
        righe.AddRange(p.DaAggiungere.Select(n => A(0, n.Tipo, n.Valore, n.Macro, n.Parole)));
        return righe;
    }

    [Fact]
    public void DaProduzione_TreCambiateTreAggiunte()
    {
        var p = AggiornamentoRspp.Calcola(ComeInProduzione());
        Assert.Equal(new[] { 1, 42, 74 }, p.DaCambiare.Select(x => x.Riga.IdAbbinamentoMacrocategoria).OrderBy(x => x));
        Assert.Equal(3, p.DaAggiungere.Count);
        Assert.Empty(p.NonFatte);
    }

    [Fact]
    public void DopoLAggiornamento_RsppSeparatoDaSicurezza()
    {
        var regole = new RegoleMacrocategoria(Aggiornate());
        Assert.Equal(Macrocategorie.Sicurezza, regole.DaCommessa(5, 93, null));
        Assert.Equal(Macrocategorie.Sicurezza, regole.DaCommessa(5, 94, null));
        Assert.Equal(Macrocategorie.RsppEsterno, regole.DaCommessa(5, 95, null));
        Assert.Equal(Macrocategorie.Sicurezza, regole.DaCommessa(5, 96, null));
        Assert.Equal(Macrocategorie.Sicurezza, regole.DaCommessa(5, 111, null));
        Assert.Equal(Macrocategorie.RsppEsterno, regole.DaRigaFattura("05", "RSP", "Incarico RSPP esterno anno 2026"));
        Assert.Equal(Macrocategorie.Sicurezza, regole.DaRigaFattura("05", "626", "Aggiornamento DVR"));
        Assert.Equal(Macrocategorie.RsppEsterno, regole.DaParole("Incarico di RSPP"));
        Assert.Equal(Macrocategorie.RsppEsterno, regole.DaParole("Nomina responsabile del servizio prevenzione e protezione"));
        Assert.Equal(Macrocategorie.Sicurezza, regole.DaParole("Redazione DUVRI"));
    }

    [Fact]
    public void CorsoRspp_RestaFormazione()
    {
        var regole = new RegoleMacrocategoria(Aggiornate());
        Assert.Equal(Macrocategorie.Formazione, regole.DaParole("Corso RSPP datore di lavoro"));
        Assert.Equal(Macrocategorie.Formazione, regole.DaRigaFattura("FOR", "O62", "RSPP-DL rischio basso"));
        Assert.Equal(Macrocategorie.Formazione, regole.DaCommessa(4, null, "Corso RSPP-DL"));
    }

    [Fact]
    public void SecondaVolta_NienteDaFare()
    {
        var p = AggiornamentoRspp.Calcola(Aggiornate());
        Assert.Empty(p.DaCambiare);
        Assert.Empty(p.DaAggiungere);
        Assert.Empty(p.NonFatte);
    }

    [Fact]
    public void RigaCambiataAMano_NonSiToccaESiSegnala()
    {
        var righe = ComeInProduzione();
        righe.Single(r => r.IdAbbinamentoMacrocategoria == 42).Macrocategoria = Macrocategorie.Formazione;
        var p = AggiornamentoRspp.Calcola(righe);
        Assert.DoesNotContain(p.DaCambiare, x => x.Riga.IdAbbinamentoMacrocategoria == 42);
        Assert.Single(p.NonFatte);
    }

    [Fact]
    public void DatabaseNuovo_IValoriInizialiHannoGiaRspp()
    {
        var iniziali = ValoriInizialiClientiPerServizio.Abbinamenti()
            .Select((a, i) => A(i + 1, a.Tipo, a.Valore, a.Macrocategoria, a.ParoleDescrizione)).ToList();
        var p = AggiornamentoRspp.Calcola(iniziali);
        Assert.Empty(p.DaCambiare);
        Assert.Empty(p.DaAggiungere);
        var regole = new RegoleMacrocategoria(iniziali);
        Assert.Equal(Macrocategorie.RsppEsterno, regole.DaCommessa(5, 95, null));
        Assert.Equal(Macrocategorie.RsppEsterno, regole.DaRigaFattura("05", "RSP", null));
        Assert.Equal(Macrocategorie.Formazione, regole.DaParole("corso RSPP"));
    }

    [Fact]
    public void RsppEsterno_TraLeMacrocategorie()
    {
        Assert.Contains(Macrocategorie.RsppEsterno, Macrocategorie.Tutte);
        Assert.Contains(Macrocategorie.RsppEsterno, Macrocategorie.Scelte);
        Assert.True(Macrocategorie.RsppEsterno.Length <= 20);   // colonna Macrocategoria nvarchar(20)
    }
}

public class CommercialiTest
{
    private static readonly Dictionary<string, string?> Nomi = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ZAT"] = "Zatterin Ludovico", ["CAR"] = "Carloni Andrea", ["TPA"] = null,
    };

    [Fact]
    public void ValeAzw()
    {
        var c = Commerciali.Risolvi(" zat ", null, Nomi);
        Assert.Equal("ZAT", c.Codice);
        Assert.Equal("Zatterin Ludovico", c.Nome);
        Assert.True(c.DaAzw);
        Assert.Null(c.Avviso);
    }

    [Fact]
    public void SenzaAzw_ValeLoSeguoIo()
    {
        var c = Commerciali.Risolvi("", "CAR", Nomi);
        Assert.Equal("CAR", c.Codice);
        Assert.False(c.DaAzw);
        Assert.Equal("CAR", c.Assegnato);
    }

    [Fact]
    public void AzwDiverso_ValeAzwESiSegnala()
    {
        var c = Commerciali.Risolvi("ZAT", "CAR", Nomi);
        Assert.Equal("ZAT", c.Codice);
        Assert.NotNull(c.Avviso);
        Assert.Contains("Carloni Andrea", c.Avviso);
        Assert.Null(Commerciali.Risolvi("ZAT", "zat", Nomi).Avviso);
    }

    [Fact]
    public void Nessuno_ENomeMancante()
    {
        var c = Commerciali.Risolvi(null, null, Nomi);
        Assert.Null(c.Codice);
        Assert.Equal(Commerciali.Nessuno, c.Nome);
        Assert.Equal("TPA", Commerciali.Risolvi("TPA", null, Nomi).Nome);   // nome non ancora scritto: si vede il codice
        Assert.Equal("SER", Commerciali.Risolvi("SER", null, Nomi).Nome);
    }

    [Fact]
    public void Filtro()
    {
        var zat = Commerciali.Risolvi("ZAT", null, Nomi);
        var nessuno = Commerciali.Risolvi(null, null, Nomi);
        Assert.True(Commerciali.Passa(zat, null));
        Assert.True(Commerciali.Passa(zat, "zat"));
        Assert.False(Commerciali.Passa(zat, "CAR"));
        Assert.False(Commerciali.Passa(zat, Commerciali.FiltroNessuno));
        Assert.True(Commerciali.Passa(nessuno, Commerciali.FiltroNessuno));
    }

    [Fact]
    public void NomiIniziali_SoloQuelliCheMancano()
    {
        Assert.Contains(Commerciali.Iniziali, i => i.Codice == "ZAT" && i.Nome == "Zatterin Ludovico");
        Assert.Contains(Commerciali.Iniziali, i => i.Codice == "HSE");
        Assert.DoesNotContain(Commerciali.Iniziali, i => i.Codice == "TPA");   // lo scrive Mirko
        var da = Commerciali.DaInserire(new[] { "zat", "CAR " });
        Assert.DoesNotContain(da, i => i.Codice is "ZAT" or "CAR");
        Assert.Equal(Commerciali.Iniziali.Count - 2, da.Count);
        Assert.Equal(Commerciali.Iniziali.Count, Commerciali.Iniziali.Select(i => i.Codice).Distinct().Count());
    }
}

public class MesiLavorazioneTest
{
    [Fact]
    public void Validita()
    {
        Assert.True(MesiLavorazione.Valido(null));
        Assert.True(MesiLavorazione.Valido(1));
        Assert.True(MesiLavorazione.Valido(12));
        Assert.False(MesiLavorazione.Valido(0));
        Assert.False(MesiLavorazione.Valido(13));
        Assert.Equal("marzo", MesiLavorazione.Nome(3));
        Assert.Equal("", MesiLavorazione.Nome(null));
        Assert.Equal(new[] { 2025, 2026, 2027 }, MesiLavorazione.Anni(new DateTime(2026, 12, 21)));
        Assert.False(MesiLavorazione.AnnoValido(2030, new DateTime(2026, 12, 21)));
    }

    [Fact]
    public void Filtro_EOrdine()
    {
        Assert.True(MesiLavorazione.Passa(5, null));
        Assert.True(MesiLavorazione.Passa(5, 5));
        Assert.False(MesiLavorazione.Passa(5, 6));
        Assert.True(MesiLavorazione.Passa(null, MesiLavorazione.FiltroNessuno));
        Assert.False(MesiLavorazione.Passa(5, MesiLavorazione.FiltroNessuno));
        Assert.True(MesiLavorazione.Ordine(12) < MesiLavorazione.Ordine(null));
        Assert.True(MesiLavorazione.Ordine(1) < MesiLavorazione.Ordine(2));
    }

    [Fact]
    public void Copia_SoloDoveNonCeNiente()
    {
        var prima = new[]
        {
            new MesiLavorazione.Riga(1, "Sicurezza", 3),
            new MesiLavorazione.Riga(1, "HACCP", 5),
            new MesiLavorazione.Riga(2, "Sicurezza", null),   // svuotato: non si copia
            new MesiLavorazione.Riga(3, "Legionella", 9),
        };
        var ora = new[]
        {
            new MesiLavorazione.Riga(1, "HACCP", 7),          // già scritto: non cambia
            new MesiLavorazione.Riga(3, "legionella", null),  // svuotato apposta quest'anno: non si riempie
        };
        var c = MesiLavorazione.DaCopiare(prima, ora);
        Assert.Single(c);
        Assert.Equal(new MesiLavorazione.Riga(1, "Sicurezza", 3), c[0]);
    }
}
