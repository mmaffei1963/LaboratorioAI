using LaboratorioAI.Tracciabilita.Core.Motori;
using Xunit;

namespace LaboratorioAI.Tracciabilita.Tests;

/// <summary>Regola delle prove (10/12/2026): le prove non devono mai mandare email vere.</summary>
public class DeviazionePostaTests
{
    [Fact]
    public void Senza_indirizzo_di_prova_l_email_non_parte()
    {
        Assert.Null(DeviazionePosta.Devia("fornitore@esempio.it", "Ordine", "<p>x</p>", null));
        Assert.Null(DeviazionePosta.Devia("fornitore@esempio.it", "Ordine", "<p>x</p>", " "));
    }

    [Fact]
    public void Con_indirizzo_di_prova_va_solo_li_e_riporta_il_destinatario_vero()
    {
        var e = DeviazionePosta.Devia("fornitore@esempio.it", "Ordine 12", "<p>corpo</p>", "prova@esempio.it");
        Assert.NotNull(e);
        Assert.Equal("prova@esempio.it", e!.Destinatario);
        Assert.Equal("[PROVA] Ordine 12", e.Oggetto);
        Assert.Contains("Destinatario originale: fornitore@esempio.it", e.CorpoHtml);
        Assert.EndsWith("<p>corpo</p>", e.CorpoHtml);
    }

    [Fact]
    public void Il_prefisso_non_si_ripete_e_l_indirizzo_e_codificato()
    {
        var e = DeviazionePosta.Devia("<x>@esempio.it", "[PROVA] Ordine", "", "prova@esempio.it")!;
        Assert.Equal("[PROVA] Ordine", e.Oggetto);
        Assert.Contains("&lt;x&gt;@esempio.it", e.CorpoHtml);
    }
}
