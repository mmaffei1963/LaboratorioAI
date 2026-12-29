using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

// Referti dei laboratori esterni (29/12/2026, migrazione RefertiEsterni). Schema «esterni».
// Definizione: docs/definizioni/referti-laboratori-esterni.md.

public class ConfigurazioneMessaggioPosta : IEntityTypeConfiguration<MessaggioPosta>
{
    public void Configure(EntityTypeBuilder<MessaggioPosta> e)
    {
        e.ToTable("MessaggiPosta", "esterni");
        e.HasKey(x => x.IdMessaggioPosta);
        e.Property(x => x.IdGraph).HasMaxLength(300);
        e.Property(x => x.InternetMessageId).HasMaxLength(400).IsRequired();
        e.HasIndex(x => x.InternetMessageId).IsUnique();
        e.Property(x => x.Mittente).HasMaxLength(320).IsRequired();
        e.Property(x => x.DominioMittente).HasMaxLength(255).IsRequired();
        e.Property(x => x.Oggetto).HasMaxLength(500);
        e.Property(x => x.NomeLaboratorio).HasMaxLength(300);
        e.Property(x => x.Messaggio).HasMaxLength(1000);
        e.Property(x => x.NomeFileOrigine).HasMaxLength(260);
        e.Property(x => x.PercorsoEmail).HasMaxLength(500);
        e.Property(x => x.ImprontaEmail).HasMaxLength(64).IsFixedLength().IsRequired();
        e.HasIndex(x => x.ImprontaEmail);
        e.HasIndex(x => new { x.IdLabEsternoArcLab, x.DataRicezione });
        e.Property(x => x.DataLettura).HasDefaultValueSql("SYSUTCDATETIME()");
        e.HasMany(x => x.Referti).WithOne(r => r.Messaggio!)
            .HasForeignKey(r => r.IdMessaggioPosta).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConfigurazioneRefertoEsterno : IEntityTypeConfiguration<RefertoEsterno>
{
    public void Configure(EntityTypeBuilder<RefertoEsterno> e)
    {
        e.ToTable("Referti", "esterni");
        e.HasKey(x => x.IdRefertoEsterno);
        e.Property(x => x.NomeLaboratorio).HasMaxLength(300);
        e.Property(x => x.NumeroRapporto).HasMaxLength(100);
        e.Property(x => x.DataEmissione).HasColumnType("date");
        e.Property(x => x.NomeFile).HasMaxLength(260).IsRequired();
        e.Property(x => x.PercorsoFile).HasMaxLength(500);
        e.Property(x => x.ImprontaSha256).HasMaxLength(64).IsFixedLength().IsRequired();
        e.Property(x => x.RegolaUsata).HasMaxLength(100);
        e.Property(x => x.Note).HasMaxLength(1000);
        e.Property(x => x.FirmatoP7m).HasDefaultValue(false);
        e.Property(x => x.Annullato).HasDefaultValue(false);
        e.Property(x => x.NomeUtenteAnnullamento).HasMaxLength(100);
        e.Property(x => x.MotivoAnnullamento).HasMaxLength(500);
        e.HasIndex(x => x.ImprontaSha256);
        e.HasIndex(x => new { x.IdLabEsternoArcLab, x.NumeroRapporto });
        e.HasIndex(x => new { x.Stato, x.DataArrivo });
        e.HasOne<RefertoEsterno>().WithMany().HasForeignKey(x => x.IdRefertoSostituito).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<RefertoEsterno>().WithMany().HasForeignKey(x => x.IdRefertoOriginale).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Abbinamenti).WithOne(a => a.Referto!)
            .HasForeignKey(a => a.IdRefertoEsterno).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConfigurazioneAbbinamentoReferto : IEntityTypeConfiguration<AbbinamentoReferto>
{
    public void Configure(EntityTypeBuilder<AbbinamentoReferto> e)
    {
        e.ToTable("AbbinamentiReferti", "esterni");
        e.HasKey(x => x.IdAbbinamentoReferto);
        e.Property(x => x.NumeroCampione).HasMaxLength(50).IsRequired();
        e.Property(x => x.DoveTrovato).HasMaxLength(20).IsRequired();
        e.Property(x => x.NomeUtente).HasMaxLength(100);
        e.Property(x => x.Annullato).HasDefaultValue(false);
        e.Property(x => x.NomeUtenteAnnullamento).HasMaxLength(100);
        e.Property(x => x.MotivoAnnullamento).HasMaxLength(500);
        e.HasIndex(x => x.IdCampioneArcLab);
        // Un solo abbinamento attivo per coppia referto-campione.
        e.HasIndex(x => new { x.IdRefertoEsterno, x.IdCampioneArcLab }).IsUnique().HasFilter("[Annullato] = 0");
        e.HasOne<InvioLaboratorioEsterno>().WithMany().HasForeignKey(x => x.IdInvioLaboratorioEsterno).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConfigurazioneLetturaCasella : IEntityTypeConfiguration<LetturaCasella>
{
    public void Configure(EntityTypeBuilder<LetturaCasella> e)
    {
        e.ToTable("LettureCasella", "esterni");
        e.HasKey(x => x.IdLetturaCasella);
        e.Property(x => x.Casella).HasMaxLength(500).IsRequired();
        e.HasIndex(x => x.Casella).IsUnique();
        e.Property(x => x.UltimoErrore).HasMaxLength(2000);
    }
}
