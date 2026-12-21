using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.Servizi;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>21/12/2026 (definizione-rapporti-taratura-emessi.md): regole di emissione e revisione dei rapporti di taratura.</summary>
public class RapportiEmessiTest
{
    private static RapportoEmesso R(int rev, StatoRapportoEmesso stato, bool conPdf = true, int id = 0) => new()
    {
        IdRapportoEmesso = id == 0 ? rev + 1 : id, Modulo = ModuliRapportiTaratura.Bilance, IdTaratura = 7, NumeroRapporto = "B26-002",
        Revisione = rev, Stato = stato, HashPdf = conPdf && stato == StatoRapportoEmesso.Emesso ? "AB" : null,
        DataEmissione = new DateTime(2026, 10, 5, 10, 0, 0, DateTimeKind.Utc)
    };

    [Fact]
    public void MaiEmesso_SiModificaESiEmetteRev0()
    {
        var s = MotoreRapportiEmessi.Stato([]);
        Assert.True(s.MaiEmesso); Assert.False(s.Bloccata);
        Assert.Null(MotoreRapportiEmessi.NonEmettibile(s));
        Assert.NotNull(MotoreRapportiEmessi.NonCorreggibile(s));
        var e = MotoreRapportiEmessi.ProssimaEmissione(s, "B26-014", DateTime.UtcNow);
        Assert.Equal(0, e.Revisione); Assert.Null(e.Sostituisce); Assert.False(e.Anteprima);
    }

    [Fact]
    public void Emesso_Bloccato_NonSiRiemette()
    {
        var s = MotoreRapportiEmessi.Stato([R(0, StatoRapportoEmesso.Emesso)]);
        Assert.True(s.Bloccata);
        Assert.NotNull(MotoreRapportiEmessi.NonEmettibile(s));
        Assert.Null(MotoreRapportiEmessi.NonCorreggibile(s));
        Assert.NotNull(MotoreRapportiEmessi.NonRegistrabilePrecedente(s));
    }

    [Fact]
    public void CorrezioneAperta_SbloccaEEmetteRev1ConSostituisce()
    {
        var s = MotoreRapportiEmessi.Stato([R(0, StatoRapportoEmesso.Emesso, conPdf: false),
            new RapportoEmesso { IdRapportoEmesso = 9, Revisione = 1, Stato = StatoRapportoEmesso.CorrezioneInCorso, Motivo = "Carico errato", NumeroRapporto = "B26-002", Modulo = "bilance" }]);
        Assert.False(s.Bloccata);
        Assert.NotNull(MotoreRapportiEmessi.NonCorreggibile(s));   // una correzione alla volta
        var e = MotoreRapportiEmessi.ProssimaEmissione(s, "B26-002", DateTime.UtcNow);
        Assert.Equal(1, e.Revisione);
        Assert.StartsWith("Sostituisce il rapporto n. B26-002 rev. 0 del ", e.Sostituisce);
        Assert.Equal("Carico errato", e.Motivo);
    }

    [Fact]
    public void PrimaDellArchivio_EmessoSenzaPdf()
    {
        var r = R(0, StatoRapportoEmesso.Emesso, conPdf: false);
        Assert.True(r.PrimaDellArchivio);
        Assert.False(R(0, StatoRapportoEmesso.Emesso).PrimaDellArchivio);
        Assert.Contains("prima dell'archivio", MotoreRapportiEmessi.Descrizione(MotoreRapportiEmessi.Stato([r])));
    }

    [Fact]
    public void CorrezioneAnnullata_NonConta()
    {
        var s = MotoreRapportiEmessi.Stato([R(0, StatoRapportoEmesso.Emesso), R(1, StatoRapportoEmesso.Annullata)]);
        Assert.True(s.Bloccata); Assert.Null(s.CorrezioneAperta);
        Assert.Equal(0, s.UltimoEmesso!.Revisione);
    }

    [Fact]
    public void Rev2_SostituisceLaRev1()
    {
        var s = MotoreRapportiEmessi.Stato([R(0, StatoRapportoEmesso.Emesso), R(1, StatoRapportoEmesso.Emesso),
            new RapportoEmesso { IdRapportoEmesso = 3, Revisione = 2, Stato = StatoRapportoEmesso.CorrezioneInCorso, Motivo = "Refuso", NumeroRapporto = "B26-002", Modulo = "bilance" }]);
        Assert.Contains("rev. 1", MotoreRapportiEmessi.ProssimaEmissione(s, "B26-002", DateTime.UtcNow).Sostituisce);
    }

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData("  ab ")]
    public void MotivoTroppoCorto_Rifiutato(string? motivo) => Assert.NotNull(MotoreRapportiEmessi.MotivoNonValido(motivo));

    [Fact]
    public void Impronta_NonDipendeDallEmissione()
    {
        var d = new DatiRapportoBilancia { NumeroRapporto = "B26-002", Portata = 5000, Risultato = new RisultatoBilancia() };
        var a = MotoreRapportiEmessi.ImprontaDati(d);
        Assert.Equal(a, MotoreRapportiEmessi.ImprontaDati(d with { Emissione = new DatiEmissioneRapporto { Revisione = 3 } }));
        Assert.NotEqual(a, MotoreRapportiEmessi.ImprontaDati(d with { Portata = 6000 }));
        Assert.Equal(64, a.Length);
    }

    [Fact]
    public void ModuliNoti()
    {
        Assert.True(ModuliRapportiTaratura.Esiste("termometri"));
        Assert.False(ModuliRapportiTaratura.Esiste("altro"));
    }
}
