using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

/// <summary>Richieste di analisi ai laboratori esterni (02/12/2026), schema «accettazione».</summary>
public class ConfigurazioneRichiestaAnalisiEsterna : IEntityTypeConfiguration<RichiestaAnalisiEsterna>
{
    public void Configure(EntityTypeBuilder<RichiestaAnalisiEsterna> e)
    {
        e.ToTable("RichiesteAnalisiEsterne", "accettazione");
        e.HasKey(x => x.IdRichiestaAnalisiEsterna);
        e.Ignore(x => x.NumeroCompleto);
        e.HasIndex(x => new { x.Anno, x.Numero }).IsUnique();
        e.Property(x => x.DataRichiesta).HasColumnType("date");
        e.Property(x => x.NomeLaboratorio).HasMaxLength(255).IsRequired();
        e.Property(x => x.IndirizzoLaboratorio).HasMaxLength(500);
        e.Property(x => x.OffertaLaboratorio).HasMaxLength(200);
        e.Property(x => x.EmailRisultati).HasMaxLength(255);
        e.Property(x => x.Cliente).HasMaxLength(255);
        e.Property(x => x.Insediamento).HasMaxLength(255);
        e.Property(x => x.IndirizzoInsediamento).HasMaxLength(300);
        e.Property(x => x.Note).HasMaxLength(2000);
        e.Property(x => x.NoteCommessa).HasMaxLength(2000);
        e.Property(x => x.DestinatariLaboratorio).HasMaxLength(500);
        e.Property(x => x.NomeCommessaInserita).HasMaxLength(100);
        e.Property(x => x.NomeUtente).HasMaxLength(100);
        e.HasMany(x => x.Parametri).WithOne().HasForeignKey(p => p.IdRichiestaAnalisiEsterna).OnDelete(DeleteBehavior.Cascade);
        e.HasMany(x => x.Campioni).WithOne().HasForeignKey(c => c.IdRichiestaAnalisiEsterna).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ConfigurazioneParametroRichiestaAnalisiEsterna : IEntityTypeConfiguration<ParametroRichiestaAnalisiEsterna>
{
    public void Configure(EntityTypeBuilder<ParametroRichiestaAnalisiEsterna> e)
    {
        e.ToTable("ParametriRichiesteAnalisiEsterne", "accettazione");
        e.HasKey(x => x.IdParametroRichiestaAnalisiEsterna);
        e.Property(x => x.Parametro).HasMaxLength(300).IsRequired();
        e.Property(x => x.Metodo).HasMaxLength(300);
        e.Property(x => x.Note).HasMaxLength(500);
    }
}

public class ConfigurazioneCampioneRichiestaAnalisiEsterna : IEntityTypeConfiguration<CampioneRichiestaAnalisiEsterna>
{
    public void Configure(EntityTypeBuilder<CampioneRichiestaAnalisiEsterna> e)
    {
        e.ToTable("CampioniRichiesteAnalisiEsterne", "accettazione");
        e.HasKey(x => x.IdCampioneRichiestaAnalisiEsterna);
        e.Property(x => x.Protocollo).HasMaxLength(30);
        e.Property(x => x.Denominazione).HasMaxLength(500).IsRequired();
    }
}
