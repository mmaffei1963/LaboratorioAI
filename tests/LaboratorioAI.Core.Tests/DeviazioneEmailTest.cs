using LaboratorioAI.Core.Servizi;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>Regola delle prove (10/12/2026): le prove non devono mai mandare email vere.</summary>
public class DeviazioneEmailTest
{
    [Fact]
    public void Senza_indirizzo_di_prova_l_email_non_parte()
    {
        Assert.Null(DeviazioneEmail.Devia(new[] { "cliente@esempio.it" }, null, "Offerta", "<p>x</p>", null));
        Assert.Null(DeviazioneEmail.Devia(new[] { "cliente@esempio.it" }, null, "Offerta", "<p>x</p>", "  "));
    }

    [Fact]
    public void Con_indirizzo_di_prova_va_solo_li_e_riporta_i_destinatari_originali()
    {
        var e = DeviazioneEmail.Devia(new[] { "a@esempio.it", "b@esempio.it", "A@esempio.it" }, new[] { "c@esempio.it" },
            "Nuovo controllo", "<p>corpo</p>", "prova@esempio.it");

        Assert.NotNull(e);
        Assert.Equal(new[] { "prova@esempio.it" }, e!.Destinatari);
        Assert.Equal("[PROVA] Nuovo controllo", e.Oggetto);
        Assert.Contains("a@esempio.it, b@esempio.it", e.CorpoHtml);
        Assert.Contains("In copia: c@esempio.it", e.CorpoHtml);
        Assert.EndsWith("<p>corpo</p>", e.CorpoHtml);
        Assert.True(e.CorpoHtml.IndexOf("Destinatari originali", StringComparison.Ordinal) < e.CorpoHtml.IndexOf("<p>corpo</p>", StringComparison.Ordinal));
    }

    [Fact]
    public void Il_prefisso_non_si_ripete_e_gli_indirizzi_sono_codificati()
    {
        var e = DeviazioneEmail.Devia(new[] { "<x>@esempio.it" }, null, "[PROVA] Già prova", "", "prova@esempio.it")!;
        Assert.Equal("[PROVA] Già prova", e.Oggetto);
        Assert.Contains("&lt;x&gt;@esempio.it", e.CorpoHtml);
        Assert.DoesNotContain("In copia", e.CorpoHtml);
    }
}
