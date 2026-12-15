using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

// Titoli dei controlli per il cliente (10/12/2026, docs/definizioni/analisi-titoli-cliente-controlli.md §5.3), schema "controlli".
// Tabelle nuove, nate vuote: nessun dato caricato dalla migrazione. Nessuna scrittura su ArcLab.

public class ConfigurazioneTitoloPerCliente : IEntityTypeConfiguration<TitoloPerCliente>
{
    public void Configure(EntityTypeBuilder<TitoloPerCliente> e)
    {
        e.ToTable("TitoliPerCliente", "controlli");
        e.HasKey(x => x.IdTitoloPerCliente);
        e.Property(x => x.TitoloCliente).HasMaxLength(100).IsRequired();
        e.Property(x => x.Stile).HasMaxLength(1).IsFixedLength();
        e.Property(x => x.Origine).HasMaxLength(30).IsRequired();
        e.Property(x => x.TitoloArcLabAllaConferma).HasMaxLength(1000);
        e.Property(x => x.TitoloConfermatoPrecedente).HasMaxLength(100);   // 15/12/2026, «Riproponi i selezionati»
        e.Property(x => x.AvvisiControlli).HasMaxLength(500);
        e.Property(x => x.NomeUtenteConferma).HasMaxLength(100);
        e.Property(x => x.DataCreazione).HasDefaultValueSql("SYSUTCDATETIME()");
        e.Property(x => x.DataUltimaModifica).HasDefaultValueSql("SYSUTCDATETIME()");
        e.HasIndex(x => x.IdControlloArcLab).IsUnique();
        e.HasIndex(x => new { x.Confermato, x.Attivo });
    }
}

public class ConfigurazioneGlossarioParametro : IEntityTypeConfiguration<GlossarioParametro>
{
    public void Configure(EntityTypeBuilder<GlossarioParametro> e)
    {
        e.ToTable("GlossarioParametri", "controlli");
        e.HasKey(x => x.IdGlossarioParametro);
        e.Property(x => x.NomeArcLab).HasMaxLength(300);
        e.Property(x => x.NomeCliente).HasMaxLength(60).IsRequired();
        e.Property(x => x.Origine).HasMaxLength(30).IsRequired();
        e.Property(x => x.DataCreazione).HasDefaultValueSql("SYSUTCDATETIME()");
        e.Property(x => x.DataUltimaModifica).HasDefaultValueSql("SYSUTCDATETIME()");
        e.HasIndex(x => x.IdParametroArcLab).IsUnique();
    }
}

public class ConfigurazioneGlossarioMatrice : IEntityTypeConfiguration<GlossarioMatrice>
{
    public void Configure(EntityTypeBuilder<GlossarioMatrice> e)
    {
        e.ToTable("GlossarioMatrici", "controlli");
        e.HasKey(x => x.IdGlossarioMatrice);
        e.Property(x => x.NomeArcLab).HasMaxLength(300);
        e.Property(x => x.NomeCliente).HasMaxLength(40).IsRequired();
        e.Property(x => x.ParoleNelTitolo).HasMaxLength(300);
        e.Property(x => x.Origine).HasMaxLength(30).IsRequired();
        e.Property(x => x.DataCreazione).HasDefaultValueSql("SYSUTCDATETIME()");
        e.Property(x => x.DataUltimaModifica).HasDefaultValueSql("SYSUTCDATETIME()");
        e.HasIndex(x => x.IdMatriceArcLab).IsUnique().HasFilter("[IdMatriceArcLab] IS NOT NULL");
    }
}

public class ConfigurazioneGenerazioneTitoli : IEntityTypeConfiguration<GenerazioneTitoli>
{
    public void Configure(EntityTypeBuilder<GenerazioneTitoli> e)
    {
        e.ToTable("GenerazioniTitoli", "controlli");
        e.HasKey(x => x.IdGenerazione);
        e.Property(x => x.Tipo).HasConversion<int>();
        e.Property(x => x.Stato).HasConversion<int>();
        e.Property(x => x.IdLottoAnthropic).HasMaxLength(100);
        e.Property(x => x.Modello).HasMaxLength(50).IsRequired();
        e.Property(x => x.CostoStimatoUsd).HasPrecision(10, 2);
        e.Property(x => x.CostoUsd).HasPrecision(10, 2);
        e.Property(x => x.Esito).HasMaxLength(2000);
        e.Property(x => x.NomeUtente).HasMaxLength(100);
        e.Property(x => x.DataInvio).HasDefaultValueSql("SYSUTCDATETIME()");
        e.HasIndex(x => x.Stato);
    }
}
