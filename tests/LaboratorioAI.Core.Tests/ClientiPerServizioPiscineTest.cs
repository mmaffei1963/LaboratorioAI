using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 19/12/2026: Clienti per servizio – macrocategoria Piscine, aggiornamento una tantum, vista per cliente, consulente, servizio mancante.

public class AggiornamentoPiscineTest
{
    private static AbbinamentoMacrocategoria A(int id, string tipo, string valore, string macro, string? parole = null, bool attivo = true) =>
        new() { IdAbbinamentoMacrocategoria = id, Tipo = tipo, Valore = valore, Macrocategoria = macro, ParoleDescrizione = parole, Attivo = attivo };

    /// <summary>Gli abbinamenti come sono oggi in produzione (valori iniziali del 16/12/2026).</summary>
    private static List<AbbinamentoMacrocategoria> ComeInProduzione() => new()
    {
        A(3, TipiAbbinamento.TipoIncarico, "115-117", Macrocategorie.Legionella),
        A(44, TipiAbbinamento.VoceAzw, "MAP", Macrocategorie.Legionella),
        A(45, TipiAbbinamento.VoceAzw, "AT", Macrocategorie.Legionella, "legionell;piscin"),
        A(46, TipiAbbinamento.VoceAzw, "AT", Macrocategorie.Haccp),
        A(47, TipiAbbinamento.VoceAzw, "ATR", Macrocategorie.Legionella, "legionell;piscin"),
        A(48, TipiAbbinamento.VoceAzw, "ATR", Macrocategorie.Haccp),
        A(30, TipiAbbinamento.VoceAzw, "HAC", Macrocategorie.Haccp),
        A(51, TipiAbbinamento.Parola, "legionell", Macrocategorie.Legionella),
        A(52, TipiAbbinamento.Parola, "piscin", Macrocategorie.Legionella),
    };

    [Fact]
    public void DaProduzione_CinqueCambiateQuattroAggiunte()
    {
        var p = AggiornamentoPiscine.Calcola(ComeInProduzione());
        Assert.Equal(new[] { 3, 44, 45, 47, 52 }, p.DaCambiare.Select(x => x.Riga.IdAbbinamentoMacrocategoria).OrderBy(x => x));
        Assert.Equal(4, p.DaAggiungere.Count);
        Assert.Empty(p.NonFatte);
    }

    [Fact]
    public void DopoLAggiornamento_LeRegoleDannoPiscine()
    {
        var righe = ComeInProduzione();
        var p = AggiornamentoPiscine.Calcola(righe);
        foreach (var (r, m) in p.DaCambiare) { r.Valore = m.NuovoValore; r.ParoleDescrizione = m.NuoveParole; r.Macrocategoria = m.NuovaMacro; }
        righe.AddRange(p.DaAggiungere.Select(n => A(0, n.Tipo, n.Valore, n.Macro, n.Parole)));
        var regole = new RegoleMacrocategoria(righe);

        Assert.Equal(Macrocategorie.Piscine, regole.DaCommessa(5, 117, null));
        Assert.Equal(Macrocategorie.Legionella, regole.DaCommessa(5, 116, null));
        Assert.Equal(Macrocategorie.Piscine, regole.DaRigaFattura("05", "MAP", "Registro piscina"));
        Assert.Equal(Macrocategorie.Piscine, regole.DaRigaFattura("04", "AT", "Regolamento Piscina"));
        Assert.Equal(Macrocategorie.Legionella, regole.DaRigaFattura("04", "AT", "Valutazione rischio Legionellosi"));
        Assert.Equal(Macrocategorie.Haccp, regole.DaRigaFattura("04", "AT", "Manuale aziendale di autocontrollo"));
        Assert.Equal(Macrocategorie.Piscine, regole.DaRigaFattura("PRY", "HAC", "Manuale Piscina Hotel Venus"));
        Assert.Equal(Macrocategorie.Haccp, regole.DaRigaFattura("PRY", "HAC", "Manuale HACCP"));
        Assert.Equal(Macrocategorie.Piscine, regole.DaParole("Gestione ed assistenza manuale piscina"));
    }

    [Fact]
    public void SecondaVolta_NienteDaFare()
    {
        var righe = ComeInProduzione();
        var p = AggiornamentoPiscine.Calcola(righe);
        foreach (var (r, m) in p.DaCambiare) { r.Valore = m.NuovoValore; r.ParoleDescrizione = m.NuoveParole; r.Macrocategoria = m.NuovaMacro; }
        righe.AddRange(p.DaAggiungere.Select(n => A(0, n.Tipo, n.Valore, n.Macro, n.Parole)));

        var di_nuovo = AggiornamentoPiscine.Calcola(righe);
        Assert.Empty(di_nuovo.DaCambiare);
        Assert.Empty(di_nuovo.DaAggiungere);
        Assert.Empty(di_nuovo.NonFatte);
    }

    [Fact]
    public void RigaCambiataAMano_NonSiTocca()
    {
        var righe = ComeInProduzione();
        righe.Single(r => r.IdAbbinamentoMacrocategoria == 44).Macrocategoria = Macrocategorie.Haccp;   // MAP cambiata da qualcuno
        var p = AggiornamentoPiscine.Calcola(righe);
        Assert.DoesNotContain(p.DaCambiare, x => x.Riga.IdAbbinamentoMacrocategoria == 44);
        Assert.Single(p.NonFatte, n => n.Contains("MAP"));
    }

    [Fact]
    public void ValoriIniziali_ComeDopoLAggiornamento()
    {
        // Il database nuovo parte già con Piscine: il piano non ha niente da fare.
        var iniziali = ValoriInizialiClientiPerServizio.Abbinamenti().Select((a, i) => A(i + 1, a.Tipo, a.Valore, a.Macrocategoria, a.ParoleDescrizione)).ToList();
        var p = AggiornamentoPiscine.Calcola(iniziali);
        Assert.Empty(p.DaCambiare);
        Assert.Empty(p.DaAggiungere);
        Assert.Empty(p.NonFatte);
    }
}

public class VistaPerClienteTest
{
    private static ServizioCliente S(string macro, string? consulente = null, DateTime? fattura = null, DateTime? arclab = null) =>
        new(macro, arclab is not null, fattura is not null,
            consulente is null ? Array.Empty<EsecutoreServizio>() : new[] { new EsecutoreServizio(consulente, "Consulente " + consulente, 1) },
            fattura, arclab, null);

    private static ClienteConServizi C(params ServizioCliente[] servizi) =>
        new(new ClienteServizi(1, "C1", "Cliente", null, null, Array.Empty<SedeCliente>()), null, null, Array.Empty<string>(), servizi);

    private static readonly HashSet<string> Nessuno = new();

    [Fact]
    public void Consulente_MostraTuttiIServiziDelCliente()
    {
        var c = C(S(Macrocategorie.Sicurezza, "ROSSI"), S(Macrocategorie.Privacy, "BIANCHI"));
        var r = VistaPerCliente.Servizi(c, Nessuno, "ROSSI", null);
        Assert.NotNull(r);
        Assert.Equal(2, r!.Count);                                  // anche Privacy, seguita da un altro consulente
        Assert.Null(VistaPerCliente.Servizi(c, Nessuno, "VERDI", null));   // non segue niente: cliente escluso
    }

    [Fact]
    public void Consulente_FormazioneEUfficioFormazione()
    {
        var c = C(S(Macrocategorie.Formazione), S(Macrocategorie.Haccp, "ROSSI"));
        Assert.NotNull(VistaPerCliente.Servizi(c, Nessuno, MotoreClientiPerServizio.UfficioFormazione, null));
    }

    [Fact]
    public void ServizioMancante()
    {
        var conPrivacy = C(S(Macrocategorie.Sicurezza, "ROSSI"), S(Macrocategorie.Privacy, "ROSSI"));
        var senzaPrivacy = C(S(Macrocategorie.Sicurezza, "ROSSI"));
        var sicurezza = new HashSet<string> { Macrocategorie.Sicurezza };
        Assert.Null(VistaPerCliente.Servizi(conPrivacy, sicurezza, null, Macrocategorie.Privacy));
        Assert.Single(VistaPerCliente.Servizi(senzaPrivacy, sicurezza, null, Macrocategorie.Privacy)!);
        Assert.Null(VistaPerCliente.Servizi(C(S(Macrocategorie.Haccp)), sicurezza, null, Macrocategorie.Privacy));   // non ha Sicurezza
    }

    [Fact]
    // 22/12/2026 (Lara Ergascov con Laura Bonci): il consulente conta su TUTTI i servizi del cliente; si mostrano solo quelli scelti.
    public void Consulente_ConServiziScelti_ContaQualsiasiServizio()
    {
        var c = C(S(Macrocategorie.Sicurezza, "ROSSI"), S(Macrocategorie.RsppEsterno, "BIANCHI"));
        var r = VistaPerCliente.Servizi(c, new HashSet<string> { Macrocategorie.RsppEsterno }, "ROSSI", null);
        Assert.NotNull(r);
        Assert.Equal(Macrocategorie.RsppEsterno, Assert.Single(r!).Macrocategoria);   // solo il servizio scelto
        Assert.Null(VistaPerCliente.Servizi(c, new HashSet<string> { Macrocategorie.RsppEsterno }, "VERDI", null));
    }

    [Fact]
    public void UltimaData_LaPiuRecente()
    {
        Assert.Equal(new DateTime(2026, 5, 1), VistaPerCliente.UltimaData(S(Macrocategorie.Sicurezza, "R", new DateTime(2026, 5, 1), new DateTime(2026, 3, 1))));
        Assert.Equal(new DateTime(2026, 6, 1), VistaPerCliente.UltimaData(S(Macrocategorie.Sicurezza, "R", new DateTime(2026, 5, 1), new DateTime(2026, 6, 1))));
        Assert.Equal(new DateTime(2026, 3, 1), VistaPerCliente.UltimaData(S(Macrocategorie.Sicurezza, "R", null, new DateTime(2026, 3, 1))));
    }

    [Fact]
    public void TestoCella()
    {
        Assert.Equal("—", VistaPerCliente.TestoCella(null));
        Assert.Equal("Consulente R – 01/05/2026", VistaPerCliente.TestoCella(S(Macrocategorie.Sicurezza, "R", new DateTime(2026, 5, 1))));
        Assert.Equal("consulente non trovato – 01/05/2026", VistaPerCliente.TestoCella(S(Macrocategorie.Sicurezza, null, new DateTime(2026, 5, 1))));
    }
}

public class DateFutureClientiPerServizioTest
{
    private static readonly DateTime Oggi = new(2026, 12, 19, 15, 0, 0);

    [Fact]
    public void DataFutura_OrdinaComeOggi()
    {
        Assert.True(VistaPerCliente.EFutura(new DateTime(2027, 3, 1), Oggi));
        Assert.False(VistaPerCliente.EFutura(Oggi.Date, Oggi));
        Assert.Equal(Oggi.Date, VistaPerCliente.DataPerOrdine(new DateTime(2027, 3, 1), Oggi));
        Assert.Equal(new DateTime(2026, 5, 1), VistaPerCliente.DataPerOrdine(new DateTime(2026, 5, 1), Oggi));
        Assert.Null(VistaPerCliente.DataPerOrdine(null, Oggi));
    }

    [Fact]
    public void DataFutura_ConSegno()
    {
        Assert.Equal("01/03/2027 (data futura)", VistaPerCliente.TestoData(new DateTime(2027, 3, 1), Oggi));
        Assert.Equal("01/05/2026", VistaPerCliente.TestoData(new DateTime(2026, 5, 1), Oggi));
    }
}
