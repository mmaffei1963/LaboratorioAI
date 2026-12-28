using LaboratorioAI.Core.PubblicazionePortale;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 27/12/2026: gruppi del limite di velocità del portale (tappa 1 della sicurezza del portale).
public class LimiteVelocitaPortaleTest
{
    [Theory]
    [InlineData("/stato", CategoriaRichiestaPortale.Esclusa)]
    [InlineData("/api/accesso/entra", CategoriaRichiestaPortale.Accesso)]
    [InlineData("/api/accesso/verifica", CategoriaRichiestaPortale.Accesso)]
    [InlineData("/api/password/recupero/richiedi", CategoriaRichiestaPortale.Accesso)]
    [InlineData("/Firma/abc123/codice", CategoriaRichiestaPortale.Accesso)]
    [InlineData("/Firma/abc123", CategoriaRichiestaPortale.Accesso)]
    [InlineData("/Indica/abc123", CategoriaRichiestaPortale.Accesso)]
    [InlineData("/operatore/rientro", CategoriaRichiestaPortale.Accesso)]
    [InlineData("/api/documenti/15/file", CategoriaRichiestaPortale.Scarico)]
    [InlineData("/api/offerte/pdf", CategoriaRichiestaPortale.Scarico)]
    [InlineData("/api/ordini/77/pdf", CategoriaRichiestaPortale.Scarico)]
    [InlineData("/api/campioni/esporta", CategoriaRichiestaPortale.Scarico)]
    [InlineData("/api/accesso/stato", CategoriaRichiestaPortale.Generale)]
    [InlineData("/api/campioni/cerca", CategoriaRichiestaPortale.Generale)]
    [InlineData("/", CategoriaRichiestaPortale.Generale)]
    [InlineData(null, CategoriaRichiestaPortale.Generale)]
    public void Categoria(string? percorso, CategoriaRichiestaPortale attesa) =>
        Assert.Equal(attesa, LimiteVelocitaPortale.Categoria(percorso));
}
