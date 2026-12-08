using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

// Fascicoli metodo in serie (08/12/2026): schema «qualita». Definizione: docs\definizioni\definizione-qualita-fascicoli-in-serie.md

public class ConfigurazioneImpostazioneFascicoloMetodo : IEntityTypeConfiguration<ImpostazioneFascicoloMetodo>
{
    public void Configure(EntityTypeBuilder<ImpostazioneFascicoloMetodo> e)
    {
        e.ToTable("ImpostazioniFascicoloMetodo", "qualita");
        e.HasKey(x => x.IdImpostazioneFascicoloMetodo);
        // Parametro (max 300) + «|» + riferimento (max 500): 850 caratteri stanno nel limite di 1700 byte di un indice.
        e.Property(x => x.ChiaveMetodo).HasMaxLength(850).IsRequired();
        e.HasIndex(x => x.ChiaveMetodo).IsUnique();
        e.Property(x => x.PtDal).HasColumnType("date");
        e.Property(x => x.PtAl).HasColumnType("date");
        e.Property(x => x.DoppiDal).HasColumnType("date");
        e.Property(x => x.DoppiAl).HasColumnType("date");
        e.Property(x => x.DiluizioniDal).HasColumnType("date");
        e.Property(x => x.DiluizioniAl).HasColumnType("date");
        e.Property(x => x.ModificatoDa).HasMaxLength(255);
    }
}
