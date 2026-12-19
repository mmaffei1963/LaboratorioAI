using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 16/12/2026: Clienti per servizio (docs/definizioni/definizione-clienti-per-servizio.md).

public class RegoleMacrocategoriaTest
{
    private static RegoleMacrocategoria Regole() => new(ValoriInizialiClientiPerServizio.Abbinamenti()
        .Select(a => new AbbinamentoMacrocategoria { Tipo = a.Tipo, Valore = a.Valore, Macrocategoria = a.Macrocategoria, ParoleDescrizione = a.ParoleDescrizione }));

    [Theory]
    [InlineData(5, 93, null, "Sicurezza")]
    [InlineData(5, 111, null, "Sicurezza")]
    [InlineData(5, 113, null, "HACCP")]
    [InlineData(5, 115, null, "Legionella")]
    [InlineData(5, 116, null, "Legionella")]
    [InlineData(5, 117, null, "Piscine")]           // manuale piscine: Piscine dal 19/12/2026 (prima Legionella)
    [InlineData(5, null, "Manuale piscina", "Piscine")]
    [InlineData(5, 119, null, "Esclusa")]           // analisi di laboratorio
    [InlineData(5, 121, null, "Ambiente")]
    [InlineData(5, 124, null, "Privacy")]
    [InlineData(5, 150, null, "Formazione")]
    [InlineData(4, null, "qualsiasi", "Formazione")]  // commessa di formazione
    [InlineData(3, 93, null, "Esclusa")]            // laboratorio sempre escluso
    [InlineData(5, null, "DUVRI cantiere", "Sicurezza")]
    [InlineData(5, null, "Videosorveglianza negozio", "Privacy")]
    [InlineData(5, null, "Registro rifiuti", "Ambiente")]
    [InlineData(5, null, "Pratica Bollo CE", null)]
    public void DaCommessa(int tipo, int? incarico, string? descrizione, string? attesa) =>
        Assert.Equal(attesa, Regole().DaCommessa(tipo, incarico, descrizione));

    [Theory]
    [InlineData("FOR", "", "Corso", "Formazione")]
    [InlineData("05", "F62", "", "Formazione")]
    [InlineData("04", "ANA", "Analisi acque", "Esclusa")]
    [InlineData("05", "626", "", "Sicurezza")]
    [InlineData("PRY", "HAC", "", "HACCP")]
    [InlineData("04", "AT", "Aggiornamento documento valutazione rischio Legionella", "Legionella")]
    [InlineData("04", "AT", "Manuale autocontrollo PISCINA", "Piscine")]
    [InlineData("04", "ATR", "Regolamento piscina", "Piscine")]
    [InlineData("PRY", "HAC", "Manuale Piscina Hotel Venus - Gabicce", "Piscine")]   // 19/12/2026
    [InlineData("05", "AT", "Consulenza igienico sanitaria Reg. 852/04", "HACCP")]
    [InlineData("05", "MAP", "", "Piscine")]
    [InlineData("05", "RIF", "", "Ambiente")]
    [InlineData("05", "PRY", "", "Privacy")]
    [InlineData("05", "", "Corso antincendio", "Formazione")]     // senza voce: parole
    [InlineData("05", "", "Sopralluogo legionella", "Legionella")]
    [InlineData("05", "", "Registro piscina", "Piscine")]
    [InlineData("05", "XYZ", "", null)]                             // voce sconosciuta: da abbinare
    public void DaRigaFattura(string centro, string voce, string descrizione, string? attesa) =>
        Assert.Equal(attesa, Regole().DaRigaFattura(centro, voce, descrizione));

    [Fact]
    public void ParoleCorteSoloParoleIntere()
    {
        var r = Regole();
        Assert.Equal(Macrocategorie.Sicurezza, r.DaParole("Redazione POS cantiere"));
        Assert.Null(r.DaParole("Possibile sopralluogo"));                 // «pos» dentro «possibile» non vale
        Assert.Equal(Macrocategorie.Privacy, r.DaParole("Installazione GPS su furgoni"));
    }

    [Fact]
    public void AbbinamentiDisattivatiNonContano()
    {
        var r = new RegoleMacrocategoria(new[]
        {
            new AbbinamentoMacrocategoria { Tipo = TipiAbbinamento.VoceAzw, Valore = "626", Macrocategoria = Macrocategorie.Sicurezza, Attivo = false }
        });
        Assert.Null(r.DaRigaFattura("05", "626", ""));
    }

    [Theory]
    [InlineData("93-111", 93, 111)]
    [InlineData("117", 117, 117)]
    [InlineData(" 5 - 7 ", 5, 7)]
    public void Intervallo(string valore, int da, int a) => Assert.Equal((da, a), RegoleMacrocategoria.Intervallo(valore));

    [Theory]
    [InlineData("111-93")]
    [InlineData("abc")]
    public void IntervalloNonValido(string valore) => Assert.Null(RegoleMacrocategoria.Intervallo(valore));
}

public class MotoreClientiPerServizioTest
{
    private static readonly DateTime Oggi = new(2026, 12, 16);

    private static RegoleMacrocategoria Regole() => new(ValoriInizialiClientiPerServizio.Abbinamenti()
        .Select(a => new AbbinamentoMacrocategoria { Tipo = a.Tipo, Valore = a.Valore, Macrocategoria = a.Macrocategoria, ParoleDescrizione = a.ParoleDescrizione }));

    private static ClienteServizi Cliente(int id, string cod, params int[] sedi) =>
        new(id, cod, $"Cliente {id}", null, $"info{id}@esempio.it", sedi.Select(s => new SedeCliente(s, $"Sede {s}", null, null, "Rimini", "RN", null)).ToList());

    private static DatiClientiPerServizio Dati(IReadOnlyList<ClienteServizi> clienti, IReadOnlyList<CommessaServizio> commesse, IReadOnlyList<RigaFatturaServizio> righe,
        Dictionary<string, List<(string, string)>>? analitica = null) => new()
    {
        Clienti = clienti, Commesse = commesse, Righe = righe,
        Analitica = analitica ?? new(),
        NomiCommesseAzw = new Dictionary<string, string> { ["C01"] = "Consulente Uno", ["C02"] = "Consulente Due" },
        AnagraficaAzw = new Dictionary<string, (string?, string?)> { ["100"] = ("z1", "amministrazione@esempio.it") },
        NomiResponsabili = new Dictionary<string, string> { ["Z1"] = "Responsabile Uno" },
        Oggi = Oggi, Dal = Oggi.AddMonths(-24)
    };

    private static CommessaServizio Commessa(int id, int sede, int? incarico, DateTime data, DateTime? scadenza = null, bool chiusa = false, DateTime? prestazione = null, int tipo = 5) =>
        new(id, sede, tipo, incarico, null, data, scadenza, chiusa, prestazione);

    private static RigaFatturaServizio Riga(string cod, string voce, string? commessa, DateTime data, string centro = "05", string descr = "", string numero = "1") =>
        new(cod, data.Year, numero, data, centro, voce, commessa, descr);

    [Fact]
    public void EsecutoreDallaCommessaAzwEResponsabileDallaZona()
    {
        var e = MotoreClientiPerServizio.Calcola(Dati(new[] { Cliente(1, "100", 10) }, Array.Empty<CommessaServizio>(),
            new[] { Riga("100", "626", "c01", Oggi.AddMonths(-2)), Riga("100", "626", "C02", Oggi.AddMonths(-3)), Riga("100", "626", "C01", Oggi.AddMonths(-1)) }), Regole());
        var c = Assert.Single(e.Clienti);
        var s = Assert.Single(c.Servizi);
        Assert.Equal(Macrocategorie.Sicurezza, s.Macrocategoria);
        Assert.Equal(new[] { "Consulente Uno", "Consulente Due" }, s.Esecutori.Select(x => x.Nome));   // prima quella con più righe
        Assert.Equal("Z1", c.Zona);
        Assert.Equal("Responsabile Uno", c.Responsabile);
        Assert.Equal("Fatture senza commessa ArcLab attiva", s.Incongruenza);
    }

    [Fact]
    public void CommessaMancanteDallaContabilitaAnalitica()
    {
        var analitica = new Dictionary<string, List<(string, string)>> { ["100|2026|7"] = new() { ("05", "C02") } };
        var e = MotoreClientiPerServizio.Calcola(Dati(new[] { Cliente(1, "100", 10) }, Array.Empty<CommessaServizio>(),
            new[] { Riga("100", "HAC", null, new DateTime(2026, 6, 1), numero: "7") }, analitica), Regole());
        Assert.Equal("Consulente Due", Assert.Single(Assert.Single(e.Clienti).Servizi).Esecutori.Single().Nome);
        Assert.Equal(1, e.Contatori["commessa dalla contabilità analitica"]);
    }

    [Fact]
    public void FormazioneSempreUfficioFormazione()
    {
        var e = MotoreClientiPerServizio.Calcola(Dati(new[] { Cliente(1, "100", 10) }, Array.Empty<CommessaServizio>(),
            new[] { Riga("100", "F62", "C01", Oggi.AddMonths(-1), centro: "FOR") }), Regole());
        var s = Assert.Single(Assert.Single(e.Clienti).Servizi);
        Assert.Equal(Macrocategorie.Formazione, s.Macrocategoria);
        Assert.Equal(MotoreClientiPerServizio.UfficioFormazione, Assert.Single(s.Esecutori).Nome);
        Assert.Null(s.Incongruenza);
    }

    [Fact]
    public void LaboratorioEscluso()
    {
        var e = MotoreClientiPerServizio.Calcola(Dati(new[] { Cliente(1, "100", 10) },
            new[] { Commessa(1, 10, null, Oggi.AddMonths(-1), tipo: 3) },
            new[] { Riga("100", "ANA", "C01", Oggi.AddMonths(-1), centro: "04") }), Regole());
        Assert.Empty(e.Clienti);
        Assert.Equal(1, e.Contatori["righe di laboratorio escluse"]);
    }

    [Fact]
    public void CommesseChiuseScaduteOSenzaAttivitaNonContano()
    {
        var vecchia = Oggi.AddYears(-5);
        var e = MotoreClientiPerServizio.Calcola(Dati(new[] { Cliente(1, "100", 10) },
            new[]
            {
                Commessa(1, 10, 95, Oggi.AddMonths(-1), chiusa: true),
                Commessa(2, 10, 112, Oggi.AddMonths(-1), scadenza: Oggi.AddDays(-1)),
                Commessa(3, 10, 124, vecchia),                                   // nessuna attività nel periodo
                Commessa(4, 10, 115, vecchia, prestazione: Oggi.AddMonths(-3)),  // prestazione recente: attiva
            }, Array.Empty<RigaFatturaServizio>()), Regole());
        var s = Assert.Single(Assert.Single(e.Clienti).Servizi);
        Assert.Equal(Macrocategorie.Legionella, s.Macrocategoria);
        Assert.True(s.CommessaAttiva);
        Assert.Equal("Commessa attiva ma nessuna fattura nel periodo", s.Incongruenza);
        Assert.Equal(1, e.Contatori["commesse chiuse"]);
        Assert.Equal(1, e.Contatori["commesse scadute"]);
        Assert.Equal(1, e.Contatori["commesse senza attività nel periodo"]);
    }

    [Fact]
    public void CommessaVecchiaAttivaSeFatturataNelPeriodo()
    {
        var e = MotoreClientiPerServizio.Calcola(Dati(new[] { Cliente(1, "100", 10) },
            new[] { Commessa(1, 10, 116, Oggi.AddYears(-5)) },
            new[] { Riga("100", "AT", "C01", Oggi.AddMonths(-6), descr: "Gestione autocontrollo legionellosi") }), Regole());
        var s = Assert.Single(Assert.Single(e.Clienti).Servizi);
        Assert.True(s.CommessaAttiva);
        Assert.True(s.FattureNelPeriodo);
        Assert.Null(s.Incongruenza);
        Assert.Equal(1, e.Contatori["commesse attive solo per fattura"]);
    }

    [Fact]
    public void SedeNonAttivaEsclusa()
    {
        // La sede 99 non è tra le sedi attive del cliente: la commessa non conta.
        var e = MotoreClientiPerServizio.Calcola(Dati(new[] { Cliente(1, "100", 10) },
            new[] { Commessa(1, 99, 95, Oggi.AddMonths(-1)) }, Array.Empty<RigaFatturaServizio>()), Regole());
        Assert.Empty(e.Clienti);
        Assert.Equal(1, e.Contatori["commesse di sedi o clienti non attivi"]);
    }

    [Fact]
    public void RigheFuoriAbbinamentoDaAbbinare()
    {
        var e = MotoreClientiPerServizio.Calcola(Dati(new[] { Cliente(1, "100", 10) }, Array.Empty<CommessaServizio>(),
            new[] { Riga("100", "XYZ", "C01", Oggi.AddMonths(-1), descr: "Servizio strano"), Riga("100", "XYZ", "C01", Oggi.AddMonths(-2)) }), Regole());
        Assert.Empty(e.Clienti);
        var d = Assert.Single(e.DaAbbinare);
        Assert.Equal(2, d.Quante);
    }

    [Fact]
    public void EmailUnite()
    {
        var e = MotoreClientiPerServizio.Calcola(Dati(new[] { Cliente(1, "100", 10) }, Array.Empty<CommessaServizio>(),
            new[] { Riga("100", "PRY", "C01", Oggi.AddMonths(-1)) }), Regole());
        Assert.Equal(new[] { "info1@esempio.it", "amministrazione@esempio.it" }, Assert.Single(e.Clienti).Email);
    }

    [Fact]
    public void EmailUtilizzabiliSenzaPecNeDoppioni()
    {
        var l = MotoreClientiPerServizio.EmailUtilizzabili(new[]
        {
            "Info@Hotel.it; amministrazione@pec.hotel.it", "info@hotel.it", "ditta@legalmail.it", "x@arubapec.it", "rossi@postacert.it",
            "sbagliata@", null, "ufficio@specialisti.it, contabilita@hotel.it", "prova@cert.legalmail.it"
        });
        Assert.Equal(new[] { "info@hotel.it", "ufficio@specialisti.it", "contabilita@hotel.it" }, l);
    }

    [Fact]
    public void PeriodoValido()
    {
        Assert.Equal(24, MotoreClientiPerServizio.PeriodoValido(null));
        Assert.Equal(24, MotoreClientiPerServizio.PeriodoValido(18));
        Assert.Equal(48, MotoreClientiPerServizio.PeriodoValido(48));
    }

    [Fact]
    public void PrimoMeseRegolare()
    {
        var mesi = new[] { (2022, 7, 100), (2022, 8, 11), (2023, 2, 15), (2023, 3, 1053), (2023, 4, 250) };
        Assert.Equal(new DateTime(2023, 3, 1), MotoreClientiPerServizio.PrimoMeseRegolare(mesi));
        Assert.Null(MotoreClientiPerServizio.PrimoMeseRegolare(new[] { (2022, 1, 5) }));
    }
}

public class ControlloCopieArcLabTest
{
    [Theory]
    [InlineData(5000, 4900, true)]
    [InlineData(5000, 4000, true)]     // esattamente l'80%
    [InlineData(5000, 3999, false)]
    [InlineData(5000, 0, false)]
    [InlineData(0, 0, true)]           // prima volta, tabella vuota
    [InlineData(50, 10, true)]         // tabelle piccole: si accetta
    [InlineData(50, 0, false)]
    public void CopiaUsabile(int attuali, int nuove, bool usabile) =>
        Assert.Equal(usabile, ControlloCopieArcLab.Motivo("sedi", attuali, nuove) is null);
}

public class ProposteMacrosettoreTest
{
    private static readonly VoceMacrosettore[] Macro =
    {
        new(1, "Strutture ricettive", "hotel;albergo"),
        new(2, "Ristoranti, bar e gastronomie", "ristorante;bar;pizzeria"),
        new(3, "Sport e associazioni", "asd;a.s.d."),
        new(4, "Altro", null),
    };
    private static readonly VoceSettore[] Settori =
    {
        new(10, 1, "Albergo", "hotel;albergo", 3),
        new(11, 1, "Albergo con legionella", null, 2),
        new(20, 2, "Ristorante", "ristorante;pizzeria", 4),
        new(21, 2, "Bar", "bar", 5),
    };

    [Fact]
    public void ParolaNelNome() =>
        Assert.Equal((1, (int?)10), Coppia(ProposteMacrosettore.DaRegole("HOTEL MIRAMARE SRL", Array.Empty<string>(), null, Macro, Settori)));

    [Fact]
    public void ParolaNelNomeDellaSede() =>
        Assert.Equal((2, (int?)20), Coppia(ProposteMacrosettore.DaRegole("Rossi srl", new[] { "Pizzeria da Gino" }, null, Macro, Settori)));

    [Fact]
    public void BarSoloParolaIntera()
    {
        Assert.Null(ProposteMacrosettore.DaRegole("Barbieri Giovanni", Array.Empty<string>(), null, Macro, Settori));
        Assert.Equal((2, (int?)21), Coppia(ProposteMacrosettore.DaRegole("Bar Centrale snc", Array.Empty<string>(), null, Macro, Settori)));
    }

    [Fact]
    public void PacchettoDelPreventivoSeNessunaParola() =>
        Assert.Equal((1, (int?)11), Coppia(ProposteMacrosettore.DaRegole("Bianchi srl", Array.Empty<string>(), 2, Macro, Settori)));

    [Fact]
    public void NessunaProposta() =>
        Assert.Null(ProposteMacrosettore.DaRegole("Bianchi srl", Array.Empty<string>(), null, Macro, Settori));

    [Fact]
    public void RispostaAiControllataControLElenco()
    {
        var clienti = new HashSet<int> { 5 };
        var ok = ProposteMacrosettore.Valida(new RispostaMacrosettoreAi { Id = 5, Macrosettore = "strutture ricettive", Settore = "Albergo", Sicurezza = "ALTA", Motivazione = "Hotel" },
            Macro, Settori, clienti);
        Assert.NotNull(ok);
        Assert.Equal((1, (int?)10, "alta"), (ok!.IdMacrosettore, ok.IdSettore, ok.Sicurezza));
        // settore di un altro macrosettore: si tiene il macrosettore, il settore no
        var altro = ProposteMacrosettore.Valida(new RispostaMacrosettoreAi { Id = 5, Macrosettore = "Strutture ricettive", Settore = "Bar", Sicurezza = "boh" }, Macro, Settori, clienti);
        Assert.Equal((1, (int?)null, "bassa"), (altro!.IdMacrosettore, altro.IdSettore, altro.Sicurezza));
        // macrosettore inventato o cliente non inviato: scartata
        Assert.Null(ProposteMacrosettore.Valida(new RispostaMacrosettoreAi { Id = 5, Macrosettore = "Industria pesante" }, Macro, Settori, clienti));
        Assert.Null(ProposteMacrosettore.Valida(new RispostaMacrosettoreAi { Id = 6, Macrosettore = "Altro" }, Macro, Settori, clienti));
    }

    [Fact]
    public void MessaggioSenzaContatti()
    {
        var m = ProposteMacrosettore.Messaggio(new[] { new ClientePerAi(5, "Hotel Mare", new[] { "Hotel Mare, Rimini" }, new[] { "Legionella" }, Array.Empty<string>(), null) });
        Assert.Contains("Hotel Mare", m);
        Assert.DoesNotContain("@", m);
        Assert.DoesNotContain("incarichi", m);   // lista vuota: non inviata
    }

    private static (int, int?)? Coppia(PropostaMacrosettore? p) => p is null ? null : (p.IdMacrosettore, p.IdSettore);
}
