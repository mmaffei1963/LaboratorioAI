using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.PubblicazionePortale;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>20/12/2026: «Pubblicazione nel portale» (definizione-pubblicazione-portale.md).</summary>
public class PubblicazionePortaleTest
{
    private static StatoSezioneLetto Sezione(StatoSezionePortale stato, params int[] prova) =>
        new(SezioniPortale.Ordini, stato, true, prova.ToHashSet());

    [Fact]
    public void Visibile_SecondoStatoEClientiDiProva()
    {
        Assert.True(MotorePubblicazionePortale.Visibile(Sezione(StatoSezionePortale.Tutti), 5, false));
        Assert.False(MotorePubblicazionePortale.Visibile(Sezione(StatoSezionePortale.Spenta), 5, false));
        Assert.True(MotorePubblicazionePortale.Visibile(Sezione(StatoSezionePortale.Prova, 5, 7), 5, false));
        Assert.False(MotorePubblicazionePortale.Visibile(Sezione(StatoSezionePortale.Prova, 7), 5, false));
        Assert.False(MotorePubblicazionePortale.Visibile(Sezione(StatoSezionePortale.Prova, 7), null, false));
    }

    [Fact]
    public void Visibile_OperatoreVedeSempre_SezioneMancanteComePrima()
    {
        Assert.True(MotorePubblicazionePortale.Visibile(Sezione(StatoSezionePortale.Spenta), null, true));
        Assert.True(MotorePubblicazionePortale.Visibile(null, 5, false));
        Assert.Equal("spenta per i clienti", MotorePubblicazionePortale.NotaOperatore(Sezione(StatoSezionePortale.Spenta)));
        Assert.Equal("solo clienti di prova", MotorePubblicazionePortale.NotaOperatore(Sezione(StatoSezionePortale.Prova)));
        Assert.Null(MotorePubblicazionePortale.NotaOperatore(Sezione(StatoSezionePortale.Tutti)));
    }

    private static PubblicazioneOrdinePortale Versione(int v, bool ritirata = false, string impronta = "A") =>
        new() { IdLotto = 1, Versione = v, Ritirato = ritirata, ImprontaDati = impronta };

    [Fact]
    public void Stato_VersioneCorrenteEQuellaPiuAlta_RitirataNonTornaAllaPrecedente()
    {
        var s = MotorePubblicazionePortale.Stato(new[] { Versione(2, ritirata: true), Versione(1) });
        Assert.Equal(2, s.Corrente!.Versione);
        Assert.Equal(2, s.Versioni);
        Assert.False(s.Visibile);

        Assert.True(MotorePubblicazionePortale.Stato(new[] { Versione(1, ritirata: true), Versione(2) }).Visibile);
        var vuoto = MotorePubblicazionePortale.Stato(Array.Empty<PubblicazioneOrdinePortale>());
        Assert.Null(vuoto.Corrente);
        Assert.False(vuoto.Visibile);
    }

    [Fact]
    public void ProssimaVersione_EMotivoRitiro()
    {
        Assert.Equal(1, MotorePubblicazionePortale.ProssimaVersione(Array.Empty<int>()));
        Assert.Equal(4, MotorePubblicazionePortale.ProssimaVersione(new[] { 1, 3, 2 }));
        Assert.NotNull(MotorePubblicazionePortale.MotivoRitiroNonValido(null));
        Assert.NotNull(MotorePubblicazionePortale.MotivoRitiroNonValido("  ok "));
        Assert.Null(MotorePubblicazionePortale.MotivoRitiroNonValido("Prezzo sbagliato"));
    }

    [Fact]
    public void ModificatoDopo_SoloSeVisibileEImprontaDiversa()
    {
        var visibile = MotorePubblicazionePortale.Stato(new[] { Versione(1, impronta: "AAA") });
        Assert.False(MotorePubblicazionePortale.ModificatoDopo(visibile, "aaa"));
        Assert.True(MotorePubblicazionePortale.ModificatoDopo(visibile, "BBB"));
        var ritirata = MotorePubblicazionePortale.Stato(new[] { Versione(1, ritirata: true, impronta: "AAA") });
        Assert.False(MotorePubblicazionePortale.ModificatoDopo(ritirata, "BBB"));
    }

    private static OrdineAccettazione Ordine(decimal prezzo = 30m, bool invertiAnalisi = false, bool invertiCampioni = false, bool analisiInPiu = false)
    {
        AnalisiAccettazione A(string p) => new() { Parametro = p, Metodo = "ISO " + p, DenominazioneRiga = p, Accreditato = true };
        var analisi1 = new List<AnalisiAccettazione> { A("Listeria"), A("Salmonella") };
        if (invertiAnalisi) analisi1.Reverse();
        if (analisiInPiu) analisi1.Add(A("E. coli"));
        var campioni = new List<CampioneAccettazione>
        {
            new() { IdCampione = 10, CodCampione = "01", Denominazione = "Tampone", Prezzo = prezzo, Analisi = analisi1 },
            new() { IdCampione = 11, CodCampione = "02", Denominazione = "Acqua", Prezzo = 20m, Analisi = new() { A("Legionella") } }
        };
        if (invertiCampioni) campioni.Reverse();
        return new OrdineAccettazione { IdLotto = 1, CodLotto = "2026/00001", IdClienteArcLab = 5, ClienteRagioneSociale = "Cliente", Campioni = campioni };
    }

    [Fact]
    public void Impronta_StessiDatiStessaImpronta_AncheConRigheInAltroOrdine()
    {
        var base_ = MotorePubblicazionePortale.ImprontaDati(Ordine());
        Assert.Equal(64, base_.Length);
        Assert.Equal(base_, MotorePubblicazionePortale.ImprontaDati(Ordine(invertiAnalisi: true, invertiCampioni: true)));
    }

    [Fact]
    public void Impronta_CambiaConPrezzoOAnalisi_NonConLeImpostazioni()
    {
        var base_ = MotorePubblicazionePortale.ImprontaDati(Ordine());
        Assert.NotEqual(base_, MotorePubblicazionePortale.ImprontaDati(Ordine(prezzo: 35m)));
        Assert.NotEqual(base_, MotorePubblicazionePortale.ImprontaDati(Ordine(analisiInPiu: true)));

        var conImpostazioni = Ordine();
        conImpostazioni.RevisioneCondizioni = "Mod. Com. 05 Rev. 20";
        conImpostazioni.RiferimentoModulo = "Mod. Acc. 01 Rev. 1";
        conImpostazioni.Firma = new FirmaPrivato { EmailRapporto = "x@y.it" };
        Assert.Equal(base_, MotorePubblicazionePortale.ImprontaDati(conImpostazioni));
    }

    [Fact]
    public void Sezioni_CodiciENomi()
    {
        Assert.Equal(5, SezioniPortale.Tutte.Count);
        Assert.Equal("Ordini di accettazione", SezioniPortale.Nome(SezioniPortale.Ordini));
        Assert.True(SezioniPortale.Esiste("condizioni"));
        Assert.False(SezioniPortale.Esiste("tracciabilita"));
    }
}
