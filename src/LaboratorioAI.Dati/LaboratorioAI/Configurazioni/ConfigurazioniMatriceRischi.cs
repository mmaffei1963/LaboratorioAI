using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

// Matrice dei rischi per metodo (05/12/2026): schema «qualita». Definizione: claude/definizione-qualita-matrice-rischi.md

public class ConfigurazioneSchedaRischioMetodo : IEntityTypeConfiguration<SchedaRischioMetodo>
{
    public void Configure(EntityTypeBuilder<SchedaRischioMetodo> e)
    {
        e.ToTable("SchedeRischioMetodo", "qualita");
        e.HasKey(x => x.IdSchedaRischioMetodo);
        e.Property(x => x.Codice).HasMaxLength(100).IsRequired();
        e.Property(x => x.Nome).HasMaxLength(200).IsRequired();
        e.Property(x => x.Metodo).HasMaxLength(500).IsRequired();
        e.Property(x => x.Matrice).HasMaxLength(150);
        e.Property(x => x.Reparto).HasMaxLength(100);
        e.Property(x => x.Settore).HasMaxLength(200);
        e.HasIndex(x => x.Codice).IsUnique();
        e.HasMany(x => x.MetodiArcLab).WithOne().HasForeignKey(x => x.IdSchedaRischioMetodo).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConfigurazioneSchedaRischioMetodoArcLab : IEntityTypeConfiguration<SchedaRischioMetodoArcLab>
{
    public void Configure(EntityTypeBuilder<SchedaRischioMetodoArcLab> e)
    {
        e.ToTable("SchedeRischioMetodiArcLab", "qualita");
        e.HasKey(x => x.IdSchedaRischioMetodoArcLab);
        e.HasIndex(x => new { x.IdSchedaRischioMetodo, x.IdMetodoArcLab });
    }
}

public class ConfigurazioneRevisioneMatriceRischi : IEntityTypeConfiguration<RevisioneMatriceRischi>
{
    public void Configure(EntityTypeBuilder<RevisioneMatriceRischi> e)
    {
        e.ToTable("RevisioniMatriceRischi", "qualita");
        e.HasKey(x => x.IdRevisioneMatriceRischi);
        e.Property(x => x.Titolo).HasMaxLength(200).IsRequired();
        e.Property(x => x.DataRiesame).HasColumnType("date");
        e.Property(x => x.ApprovataDa).HasMaxLength(255);
        e.Property(x => x.CreataDa).HasMaxLength(255);
        e.Property(x => x.Note).HasMaxLength(1000);
    }
}

public class ConfigurazioneVoceMatriceRischi : IEntityTypeConfiguration<VoceMatriceRischi>
{
    public void Configure(EntityTypeBuilder<VoceMatriceRischi> e)
    {
        e.ToTable("VociMatriceRischi", "qualita");
        e.HasKey(x => x.IdVoceMatriceRischi);
        e.HasOne<RevisioneMatriceRischi>().WithMany().HasForeignKey(x => x.IdRevisioneMatriceRischi).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<SchedaRischioMetodo>().WithMany().HasForeignKey(x => x.IdSchedaRischioMetodo).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.IdRevisioneMatriceRischi, x.IdSchedaRischioMetodo });
        e.Property(x => x.Contesto).HasMaxLength(1000);
        e.Property(x => x.Azioni).HasMaxLength(2000);
        e.Property(x => x.ModificataDa).HasMaxLength(255);
    }
}

public class ConfigurazioneValutazioneSchedaRischio : IEntityTypeConfiguration<ValutazioneSchedaRischio>
{
    public void Configure(EntityTypeBuilder<ValutazioneSchedaRischio> e)
    {
        e.ToTable("ValutazioniSchedeRischio", "qualita");
        e.HasKey(x => x.IdValutazioneSchedaRischio);
        e.HasOne<RevisioneMatriceRischi>().WithMany().HasForeignKey(x => x.IdRevisioneMatriceRischi).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<SchedaRischioMetodo>().WithMany().HasForeignKey(x => x.IdSchedaRischioMetodo).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.IdRevisioneMatriceRischi, x.IdSchedaRischioMetodo }).IsUnique();
        foreach (var p in new[] { nameof(ValutazioneSchedaRischio.Riferibilita), nameof(ValutazioneSchedaRischio.Stabilita),
                     nameof(ValutazioneSchedaRischio.RichiesteClienti), nameof(ValutazioneSchedaRischio.DisponibilitaPt),
                     nameof(ValutazioneSchedaRischio.IdoneitaPt), nameof(ValutazioneSchedaRischio.Documentazione) })
            e.Property(p).HasMaxLength(500);
        e.Property(x => x.Decisione).HasMaxLength(1000);
        e.Property(x => x.ModificataDa).HasMaxLength(255);
    }
}

public class ConfigurazioneDicituraRdpScheda : IEntityTypeConfiguration<DicituraRdpScheda>
{
    public void Configure(EntityTypeBuilder<DicituraRdpScheda> e)
    {
        e.ToTable("DicitureRdpSchede", "qualita");
        e.HasKey(x => x.IdDicituraRdpScheda);
        e.HasOne<RevisioneMatriceRischi>().WithMany().HasForeignKey(x => x.IdRevisioneMatriceRischi).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<SchedaRischioMetodo>().WithMany().HasForeignKey(x => x.IdSchedaRischioMetodo).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.IdRevisioneMatriceRischi, x.IdSchedaRischioMetodo });
        e.Property(x => x.Testo).IsRequired();
    }
}

public class ConfigurazioneAreaCompetenzaPt : IEntityTypeConfiguration<AreaCompetenzaPt>
{
    public void Configure(EntityTypeBuilder<AreaCompetenzaPt> e)
    {
        e.ToTable("AreeCompetenzaPt", "qualita");
        e.HasKey(x => x.IdAreaCompetenzaPt);
        e.Property(x => x.Procedimento).HasMaxLength(300).IsRequired();
        e.Property(x => x.Metodi).HasMaxLength(2000);
        e.Property(x => x.Frequenza).HasMaxLength(200);
        e.Property(x => x.Note).HasMaxLength(1000);
    }
}
