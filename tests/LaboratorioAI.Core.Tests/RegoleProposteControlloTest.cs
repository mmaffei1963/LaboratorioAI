using LaboratorioAI.Core.Accreditamenti;
using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.Offerte;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>09/12/2026: versioni e approvazione delle proposte di controllo; righe dell'elenco ACCREDIA.</summary>
public class RegoleProposteControlloTest
{
    private static readonly DateTime V0 = new(2026, 12, 9, 10, 0, 0), V1 = new(2026, 12, 9, 11, 0, 0);

    private static PropostaRigaMetodo R(int? idMetodo = 5205, decimal costo = 21.49m) =>
        new() { IdMetodoArcLab = idMetodo, Metodo = "Salmonella", RifBiblio = "ISO 6579-1", CostoMetodoEuro = costo, CifreSignificative = 2, MaxDecimali = 0 };

    [Fact]
    public void NoteEOrdineNonSonoUnCambioDiMetodo()
    {
        var a = R(); var b = R(); b.Progressivo = 7; b.NoteMetodoNuovo = "altra nota";
        Assert.False(RegoleProposteControllo.MetodoCambiato(a, b));
    }

    [Theory]
    [InlineData("costo")] [InlineData("lab")] [InlineData("accr")] [InlineData("norma")]
    public void CostoLaboratorioAccreditamentoNormaSonoUnCambio(string cosa)
    {
        var a = R(); var b = R();
        switch (cosa)
        {
            case "costo": b.CostoMetodoEuro = 30m; break;
            case "lab": b.IdLabEsternoArcLab = 7; break;
            case "accr": b.AccreditatoLab = true; break;
            default: b.RifBiblio = "ISO 6579-2"; break;
        }
        Assert.True(RegoleProposteControllo.MetodoCambiato(a, b));
    }

    [Fact]
    public void ApprovataModificataNeiMetodi_TornaDaApprovare_SoloNoteResta()
    {
        Assert.Equal(StatoProposta.DaApprovare, RegoleProposteControllo.StatoDopoSalvataggio(StatoProposta.Approvato, V0, true, null));
        Assert.Equal(StatoProposta.Approvato, RegoleProposteControllo.StatoDopoSalvataggio(StatoProposta.Approvato, V0, false, null));
    }

    [Fact]
    public void DaRiapprovare_NonTornaInBozza_NonApprovabileDalModulo()
    {
        Assert.Equal(StatoProposta.DaApprovare, RegoleProposteControllo.StatoDopoSalvataggio(StatoProposta.DaApprovare, V0, false, StatoProposta.Bozza));
        Assert.Equal(StatoProposta.Bozza, RegoleProposteControllo.StatoDopoSalvataggio(StatoProposta.Bozza, null, true, StatoProposta.Approvato));
    }

    [Fact]
    public void RigaApprovata_SoloSullaVersioneApprovata()
    {
        var p = new PropostaControllo { Stato = StatoProposta.DaApprovare, DataUltimaModifica = V1, DataVersioneApprovata = V0 };
        Assert.True(RegoleProposteControllo.RigaApprovata(p, V0));     // preventivo fatto sulla versione approvata
        Assert.False(RegoleProposteControllo.RigaApprovata(p, V1));    // versione modificata, non ancora riapprovata
        Assert.False(RegoleProposteControllo.UsabileNeiPreventivi(p)); // da riapprovare: niente preventivi nuovi
    }

    [Fact]
    public void BozzaMaiApprovata_UsabileMaNonInviabile_ApprovataPrimaDelDicembre_VersioneAttuale()
    {
        var bozza = new PropostaControllo { Stato = StatoProposta.Bozza, DataUltimaModifica = V0 };
        Assert.True(RegoleProposteControllo.UsabileNeiPreventivi(bozza));
        Assert.False(RegoleProposteControllo.RigaApprovata(bozza, V0));
        var vecchia = new PropostaControllo { Stato = StatoProposta.Trasmesso, DataUltimaModifica = V0 };
        Assert.True(RegoleProposteControllo.RigaApprovata(vecchia, V0));
    }

    [Fact]
    public void ElencoAccredia_CercaEContieneRiga()
    {
        var righe = MotoreRigheAccredia.Normalizza("Alimenti  Salmonella spp. UNI EN ISO 6579-1:2020\nAcque Legionella ISO 11731:2017\n\n");
        var trovate = MotoreRigheAccredia.Cerca("ISO 6579-1", "Salmonella", righe);
        Assert.Equal("Alimenti Salmonella spp. UNI EN ISO 6579-1:2020", trovate[0].Riga);
        Assert.True(MotoreRigheAccredia.ContieneRiga(righe, "Alimenti Salmonella spp.  UNI EN ISO 6579-1:2020"));
        Assert.False(MotoreRigheAccredia.ContieneRiga(righe, "riga inventata ISO 6579-1"));
        Assert.Empty(MotoreRigheAccredia.Cerca(null, null, righe));
    }

    [Fact]
    public void ElencoAccredia_NormaPerInteroPassaDavanti()
    {
        var righe = MotoreRigheAccredia.Normalizza("Listeria spp ISO 11290-2:2017 conta\nListeria spp ISO 11290-1:2017 ricerca");
        Assert.Contains("11290-1", MotoreRigheAccredia.Cerca("ISO 11290-1", "Listeria", righe)[0].Riga);
    }
}
