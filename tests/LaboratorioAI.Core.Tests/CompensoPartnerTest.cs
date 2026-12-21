using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Provvigioni;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>21/12/2026 (definizione-compenso-hse.md): motore del compenso al partner HSE.</summary>
public class CompensoPartnerTest
{
    private static readonly DateOnly Inizio = new(2026, 1, 1);
    private static ParametriCompensoPartner P(BaseCompensoPartner b = BaseCompensoPartner.Riscosso, int mDal = 4, int mAl = 6) =>
        new(new DateOnly(2026, mDal, 1), new DateOnly(2026, mAl, 1).AddMonths(1).AddDays(-1), b, 15m, Inizio);
    private static readonly ClientePartner A = new("100", "Cliente A", new DateOnly(2026, 2, 1));
    private static FatturaPartner F(string n, int mese, decimal netto, string cli = "100") =>
        new($"{cli}|2026|{n}", cli, $"{n}/2026", new DateOnly(2026, mese, 10), netto, netto * 1.22m, false);

    private static RisultatoCompensoPartner Calcola(ParametriCompensoPartner p, IEnumerable<FatturaPartner> f, IEnumerable<IncassoPartner>? i = null,
        IEnumerable<NotaPartner>? n = null, IEnumerable<EccezionePartner>? e = null, IEnumerable<ClientePartner>? c = null) =>
        MotoreCompensoPartner.Calcola(p, c ?? [A], f, i ?? [], n ?? [], e ?? []);

    [Fact]
    public void Riscosso_conta_la_data_dell_incasso_e_riporta_a_imponibile()
    {
        // fattura di marzo (fuori periodo) incassata ad aprile: conta; fattura di maggio non incassata: no
        var r = Calcola(P(), [F("1", 3, 100), F("2", 5, 200)], [new("100|2026|1", new(2026, 4, 5), 122m)]);
        var c = r.Clienti.Single();
        Assert.Equal(100m, c.Riscosso);
        Assert.Equal(200m, c.Fatturato);
        Assert.Equal(200m, c.DaIncassare);
        Assert.Equal(100m, r.Base);
        Assert.Equal(15m, r.Compenso);
    }

    [Fact]
    public void Incasso_parziale_conta_solo_la_parte_pagata()
    {
        var r = Calcola(P(), [F("1", 4, 100)], [new("100|2026|1", new(2026, 4, 20), 61m)]);
        var c = r.Clienti.Single();
        Assert.Equal(50m, c.Riscosso);
        Assert.Equal(50m, c.DaIncassare);
    }

    [Fact]
    public void Storno_riduce_il_riscosso()
    {
        var r = Calcola(P(), [F("1", 4, 100)], [new("100|2026|1", new(2026, 4, 20), 122m), new("100|2026|1", new(2026, 5, 2), -61m)]);
        Assert.Equal(50m, r.Riscosso);
    }

    [Fact]
    public void Fatturato_toglie_le_note_di_credito_riscosso_no()
    {
        var f = new[] { F("1", 4, 300) };
        var i = new IncassoPartner[] { new("100|2026|1", new(2026, 4, 30), 366m) };
        var n = new NotaPartner[] { new("100", "NC 1/2026", new(2026, 5, 3), 50m) };
        Assert.Equal(250m, Calcola(P(BaseCompensoPartner.Fatturato), f, i, n).Base);
        Assert.Equal(300m, Calcola(P(BaseCompensoPartner.Riscosso), f, i, n).Base);
    }

    [Fact]
    public void Escluso_resta_in_elenco_a_zero()
    {
        var r = Calcola(P(), [F("1", 4, 100)], [new("100|2026|1", new(2026, 4, 20), 122m)],
            e: [new("100", TipoEccezioneCompenso.Escluso, null, "cliente nostro")]);
        var c = r.Clienti.Single();
        Assert.True(c.Escluso);
        Assert.Equal(0m, c.Base);
        Assert.Equal(0m, r.Compenso);
        Assert.Single(c.Fatture);
    }

    [Fact]
    public void Incluso_dal_conta_solo_fatture_da_quella_data()
    {
        var r = Calcola(P(BaseCompensoPartner.Fatturato), [F("1", 4, 100), F("2", 6, 200)],
            e: [new("100", TipoEccezioneCompenso.InclusoDal, new DateOnly(2026, 5, 1), "dal passaggio a HSE")]);
        Assert.Equal(200m, r.Base);
    }

    [Fact]
    public void Avviso_gia_presente_prima_di_HSE_sparisce_con_un_eccezione()
    {
        var vecchio = new ClientePartner("200", "Vecchio", new DateOnly(2021, 3, 1));
        var r = Calcola(P(), [], c: [vecchio, A]);
        Assert.True(r.Clienti.Single(x => x.Codice == "200").AvvisoPresentePrima);
        Assert.False(r.Clienti.Single(x => x.Codice == "100").AvvisoPresentePrima);
        Assert.Single(r.Avvisi);
        var r2 = Calcola(P(), [], c: [vecchio], e: [new("200", TipoEccezioneCompenso.InclusoConfermato, null, "confermato da Mirko")]);
        Assert.False(r2.Clienti.Single().AvvisoPresentePrima);
        Assert.True(r2.Clienti.Single().PresentePrima);
        Assert.Empty(r2.Avvisi);
    }

    [Fact]
    public void Compenso_arrotondato_al_centesimo_per_cliente()
    {
        var r = Calcola(P(BaseCompensoPartner.Fatturato), [F("1", 4, 33.33m)]);
        Assert.Equal(5m, r.Compenso); // 33,33 × 15% = 4,9995 → 5,00
    }

    [Fact]
    public void Lordo_stimato_da_un_avviso()
    {
        var f = F("1", 4, 100) with { LordoStimato = true };
        var r = Calcola(P(), [f], [new("100|2026|1", new(2026, 4, 20), 122m)]);
        Assert.Single(r.Clienti.Single().Avvisi);
    }

    [Fact]
    public void Verifica_periodo_pagato_sovrapposto_libero()
    {
        var pag = new List<PagamentoCompensoPartner>
        {
            new() { DataDal = new(2026, 1, 1), DataAl = new(2026, 3, 31) },
            new() { DataDal = new(2026, 4, 1), DataAl = new(2026, 6, 30), Annullato = true }
        };
        var gia = MotoreCompensoPartner.VerificaPeriodo(pag, new(2026, 2, 1), new(2026, 2, 28));
        Assert.Equal(StatoPeriodoCompenso.GiaPagato, gia.Stato);
        Assert.Equal(new DateOnly(2026, 4, 1), gia.ProssimoInizio);
        Assert.Equal(StatoPeriodoCompenso.Sovrapposto, MotoreCompensoPartner.VerificaPeriodo(pag, new(2026, 3, 1), new(2026, 4, 30)).Stato);
        Assert.Equal(StatoPeriodoCompenso.Libero, MotoreCompensoPartner.VerificaPeriodo(pag, new(2026, 4, 1), new(2026, 6, 30)).Stato);
    }

    [Fact]
    public void Validazioni()
    {
        Assert.NotNull(MotoreCompensoPartner.ParametriNonValidi(P() with { Al = new(2026, 1, 1) }));
        Assert.NotNull(MotoreCompensoPartner.ParametriNonValidi(P() with { Percentuale = 120 }));
        Assert.Null(MotoreCompensoPartner.ParametriNonValidi(P()));
        Assert.NotNull(MotoreCompensoPartner.EccezioneNonValida(TipoEccezioneCompenso.InclusoDal, null, "motivo valido"));
        Assert.NotNull(MotoreCompensoPartner.EccezioneNonValida(TipoEccezioneCompenso.Escluso, null, "no"));
        Assert.Null(MotoreCompensoPartner.EccezioneNonValida(TipoEccezioneCompenso.Escluso, null, "cliente nostro da prima"));
    }
}
