using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

// Procedure di prova (07/12/2026): schema «qualita». Definizione: docs\definizioni\definizione-qualita-procedure-prova.md

public class ConfigurazioneProceduraProva : IEntityTypeConfiguration<ProceduraProva>
{
    public void Configure(EntityTypeBuilder<ProceduraProva> e)
    {
        e.ToTable("ProcedureProva", "qualita");
        e.HasKey(x => x.IdProceduraProva);
        e.Property(x => x.Codice).HasMaxLength(20).IsRequired();
        e.Property(x => x.Parametro).HasMaxLength(300).IsRequired();
        e.Property(x => x.Matrice).HasMaxLength(150);
        e.Property(x => x.Norma).HasMaxLength(300);
        e.Property(x => x.Reparto).HasMaxLength(50);
        e.HasIndex(x => x.Codice).IsUnique();
        e.HasMany(x => x.Revisioni).WithOne().HasForeignKey(x => x.IdProceduraProva).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.MetodiArcLab).WithOne().HasForeignKey(x => x.IdProceduraProva).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConfigurazioneRevisioneProceduraProva : IEntityTypeConfiguration<RevisioneProceduraProva>
{
    public void Configure(EntityTypeBuilder<RevisioneProceduraProva> e)
    {
        e.ToTable("RevisioniProcedureProva", "qualita");
        e.HasKey(x => x.IdRevisioneProceduraProva);
        e.Property(x => x.DataRevisione).HasColumnType("date");
        e.Property(x => x.NomeFile).HasMaxLength(260).IsRequired();
        e.Property(x => x.LinkSharePoint).HasMaxLength(1000);
        e.Property(x => x.ImprontaFile).HasMaxLength(64).IsUnicode(false).IsRequired();
        e.Property(x => x.FileDocx).IsRequired();
        e.Property(x => x.CaricataDa).HasMaxLength(255);
        e.Property(x => x.Note).HasMaxLength(1000);
        // Una sola revisione per numero; una sola vigente per procedura.
        e.HasIndex(x => new { x.IdProceduraProva, x.NumeroRevisione }).IsUnique();
        e.HasIndex(x => x.IdProceduraProva).IsUnique().HasFilter("[Vigente] = 1").HasDatabaseName("IX_RevisioniProcedureProva_Vigente");
        e.HasIndex(x => x.ImprontaFile);
        e.HasMany(x => x.Sezioni).WithOne().HasForeignKey(x => x.IdRevisioneProceduraProva).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Immagini).WithOne().HasForeignKey(x => x.IdRevisioneProceduraProva).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConfigurazioneSezioneProceduraProva : IEntityTypeConfiguration<SezioneProceduraProva>
{
    public void Configure(EntityTypeBuilder<SezioneProceduraProva> e)
    {
        e.ToTable("SezioniProcedureProva", "qualita");
        e.HasKey(x => x.IdSezioneProceduraProva);
        e.Property(x => x.Titolo).HasMaxLength(500).IsRequired();
        e.Property(x => x.Punto).HasMaxLength(30);
        e.Property(x => x.Testo).IsRequired();
        e.Property(x => x.Html).IsRequired();
        e.Property(x => x.Rimandi).HasMaxLength(500);
        e.HasIndex(x => new { x.IdRevisioneProceduraProva, x.Ordine }).IsUnique();
    }
}

public class ConfigurazioneImmagineProceduraProva : IEntityTypeConfiguration<ImmagineProceduraProva>
{
    public void Configure(EntityTypeBuilder<ImmagineProceduraProva> e)
    {
        e.ToTable("ImmaginiProcedureProva", "qualita");
        e.HasKey(x => x.IdImmagineProceduraProva);
        e.Property(x => x.TipoContenuto).HasMaxLength(100).IsRequired();
        e.Property(x => x.Dati).IsRequired();
        e.HasIndex(x => new { x.IdRevisioneProceduraProva, x.Numero }).IsUnique();
    }
}

public class ConfigurazioneProceduraProvaMetodoArcLab : IEntityTypeConfiguration<ProceduraProvaMetodoArcLab>
{
    public void Configure(EntityTypeBuilder<ProceduraProvaMetodoArcLab> e)
    {
        e.ToTable("ProcedureProvaMetodiArcLab", "qualita");
        e.HasKey(x => x.IdProceduraProvaMetodoArcLab);
        e.Property(x => x.ConfermatoDa).HasMaxLength(255);
        e.HasIndex(x => new { x.IdProceduraProva, x.IdMetodoArcLab }).IsUnique();
        e.HasIndex(x => x.IdMetodoArcLab);
    }
}
