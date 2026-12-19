using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Provvigioni;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 19/12/2026: docenze a ore dei corsi pubblici (MotoreDocenzeOrarie).
public class DocenzeOrarieTest
{
    private static readonly DateTime Oggi = new(2026, 12, 19);

    private static readonly ContrattoConsulente[] Contratti =
    {
        new() { ValidoDal = new DateTime(2025, 5, 27), ValidoAl = new DateTime(2026, 6, 30), TariffaDocenzaSicurezza = 30m },
        new() { ValidoDal = new DateTime(2026, 7, 1), TariffaDocenzaSicurezza = 35m, TariffaDocenzaAltro = 50m },
        new() { ValidoDal = new DateTime(2026, 1, 1), TariffaDocenzaSicurezza = 99m, Annullato = true },
    };

    private static DocenzaOrariaConsulente D(int id, string data, string corso, decimal ore, decimal tariffa, bool annullata = false) =>
        new() { IdDocenzaOraria = id, Data = DateTime.Parse(data), Corso = corso, Tipo = MotoreDocenzeOrarie.Sicurezza, Ore = ore, Tariffa = tariffa, Annullata = annullata };

    [Fact]
    public void TariffaDalContrattoAllaData()
    {
        Assert.Equal(30m, MotoreDocenzeOrarie.TariffaContratto(Contratti, new DateTime(2026, 3, 10), MotoreDocenzeOrarie.Sicurezza));
        Assert.Null(MotoreDocenzeOrarie.TariffaContratto(Contratti, new DateTime(2026, 3, 10), MotoreDocenzeOrarie.Altro));
        Assert.Equal(35m, MotoreDocenzeOrarie.TariffaContratto(Contratti, new DateTime(2026, 9, 1), MotoreDocenzeOrarie.Sicurezza));
        Assert.Equal(50m, MotoreDocenzeOrarie.TariffaContratto(Contratti, new DateTime(2026, 9, 1), MotoreDocenzeOrarie.Altro));
        Assert.Null(MotoreDocenzeOrarie.TariffaContratto(Contratti, new DateTime(2024, 1, 1), MotoreDocenzeOrarie.Sicurezza));   // prima del contratto
    }

    [Fact]
    public void Valida_TariffaDelContrattoSenzaNote()
    {
        Assert.Null(MotoreDocenzeOrarie.Valida(new DateTime(2026, 9, 1), "Formazione lavoratori", "Sicurezza", 4m, 35m, 35m, null, false, Oggi));
    }

    [Fact]
    public void Valida_TariffaDiversaSoloConNota()
    {
        Assert.NotNull(MotoreDocenzeOrarie.Valida(new DateTime(2026, 9, 1), "Corso", "Sicurezza", 4m, 40m, 35m, " ", false, Oggi));
        Assert.Null(MotoreDocenzeOrarie.Valida(new DateTime(2026, 9, 1), "Corso", "Sicurezza", 4m, 40m, 35m, "Accordo con Selene per corso serale", false, Oggi));
        Assert.NotNull(MotoreDocenzeOrarie.Valida(new DateTime(2026, 9, 1), "Corso", "Altro", 4m, 50m, null, null, false, Oggi));   // contratto senza tariffa
    }

    [Theory]
    [InlineData("", "Sicurezza", 4, false)]           // corso mancante
    [InlineData("Corso", "Boh", 4, false)]            // tipo non valido
    [InlineData("Corso", "Sicurezza", 0, false)]      // ore zero
    [InlineData("Corso", "Sicurezza", 25, false)]     // più di 24 ore in un giorno
    [InlineData("Corso", "Sicurezza", 4, true)]       // anno chiuso
    public void Valida_Errori(string corso, string tipo, decimal ore, bool chiuso) =>
        Assert.NotNull(MotoreDocenzeOrarie.Valida(new DateTime(2026, 9, 1), corso, tipo, ore, 35m, 35m, null, chiuso, Oggi));

    [Fact]
    public void Dovuto_SenzaAnnullateESoloDellAnno()
    {
        var d = new[] { D(1, "2026-03-10", "A", 4m, 35m), D(2, "2026-04-10", "B", 2.5m, 50m), D(3, "2026-05-10", "C", 8m, 35m, annullata: true), D(4, "2025-12-10", "D", 4m, 35m) };
        Assert.Equal(265m, MotoreDocenzeOrarie.Dovuto(d, 2026));   // 4×35 + 2,5×50
        Assert.Equal(140m, MotoreDocenzeOrarie.Importo(4m, 35m));
    }

    [Fact]
    public void PossibiliDoppi_StessaDocenzaDueVolte()
    {
        var a = MotoreDocenzeOrarie.PossibiliDoppi(new[] { D(1, "2026-03-10", "Formazione  lavoratori", 4m, 35m), D(2, "2026-03-10", "formazione lavoratori", 4m, 35m) }, []);
        Assert.Single(a);
        Assert.Equal(2, a[0].IdDocenzaOraria);
    }

    [Fact]
    public void PossibiliDoppi_FatturaConLaSuaCommessaVicina()
    {
        var fatt = new[] { new RigaDocenzaFatturata(new DateTime(2026, 4, 20), "Fatt. 120/2026", "C001", "SFU"),
                           new RigaDocenzaFatturata(new DateTime(2026, 12, 1), "Fatt. 900/2026", "C002", "HFU") };
        var a = MotoreDocenzeOrarie.PossibiliDoppi(new[] { D(1, "2026-03-10", "Antincendio", 4m, 35m), D(2, "2026-06-30", "Primo soccorso", 4m, 35m, annullata: true) }, fatt);
        Assert.Single(a);
        Assert.Contains("Fatt. 120/2026", a[0].Testo);
        Assert.Empty(MotoreDocenzeOrarie.PossibiliDoppi(new[] { D(1, "2026-08-01", "Antincendio", 4m, 35m) }, fatt.Take(1)));   // fattura 3 mesi prima: niente
    }
}
