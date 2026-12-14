using LaboratorioAI.Core.TitoliCliente;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>
/// 14/12/2026: invii 1 e 2 del glossario in produzione (11/12 e 14/12) → «0 parametri proposti». Le risposte dell'AI sui
/// parametri erano tagliate dal limite di token (stop_reason «max_tokens»): l'array JSON non si chiudeva e veniva scartato
/// tutto. Il file Dati è la risposta reale «par-0» del lotto msgbatch_01DmMZTCh3CDxibYyLxqjc4k.
/// </summary>
public class RisposteAiTitoliTest
{
    private static string Risposta(string nome) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Dati", nome));

    [Fact]
    public void Risposta_reale_tagliata_salva_le_voci_complete()
    {
        var testo = Risposta("risposta-glossario-troncata-20261211.txt");
        Assert.DoesNotContain("]", testo);   // davvero tagliata: l'array non si chiude
        var voci = IstruzioniAiTitoli.LeggiElenco<PropostaParametroAi>(testo);
        Assert.Equal(32, voci.Count);
        Assert.Equal(17, voci[0].Id);
        Assert.Equal("anidride carbonica", voci[0].Nome);
        Assert.Contains(voci, v => v.Nome == "attività dell'acqua" && v.Categoria == 5);
        Assert.Equal(185, voci[^1].Id);
        Assert.All(voci, v => Assert.False(string.IsNullOrWhiteSpace(v.Nome)));
    }

    [Fact]
    public void Risposta_completa_con_riquadro_json_si_legge_tutta()
    {
        var voci = IstruzioniAiTitoli.LeggiElenco<PropostaMatriceAi>("```json\n[ { \"id\": 35, \"nome\": \"Acqua potabile\" },\n { \"id\": 50, \"nome\": \"Molluschi bivalvi\" } ]\n```");
        Assert.Equal([35, 50], voci.Select(v => v.Id));
    }

    [Fact]
    public void Oggetto_rovinato_salta_solo_quello()
    {
        var voci = IstruzioniAiTitoli.LeggiElenco<PropostaMatriceAi>("[ { \"id\": 35, \"nome\": \"Acqua potabile\" }, { \"id\": \"x\", \"nome\": 3 }, { \"id\": 50, \"nome\": \"Ghiaccio\" }");
        Assert.Equal([35, 50], voci.Select(v => v.Id));
    }

    [Fact]
    public void Testo_senza_json_da_elenco_vuoto() =>
        Assert.Empty(IstruzioniAiTitoli.LeggiElenco<PropostaMatriceAi>("Non posso rispondere."));
}
