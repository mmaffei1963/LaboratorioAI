using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

/// <summary>
/// 21/12/2026 (definizione-rapporti-taratura-emessi.md): rapporti di taratura emessi con PDF fisso e revisioni,
/// comuni a termometri, incubatori, mappatura e bilance (schema "tarature"). PDF nel database (scelta di Mirko).
/// </summary>
public class ConfigurazioneRapportoEmesso : IEntityTypeConfiguration<RapportoEmesso>
{
    public void Configure(EntityTypeBuilder<RapportoEmesso> e)
    {
        e.ToTable("RapportiEmessi", "tarature");
        e.HasKey(x => x.IdRapportoEmesso);
        e.Property(x => x.Modulo).HasMaxLength(20).IsRequired();
        e.Property(x => x.NumeroRapporto).HasMaxLength(30).IsRequired();
        e.Property(x => x.Motivo).HasMaxLength(1000);
        e.Property(x => x.Stato).HasConversion<byte>();
        e.Property(x => x.NomeFile).HasMaxLength(260);
        e.Property(x => x.HashPdf).HasMaxLength(64).IsUnicode(false);
        e.Property(x => x.ImprontaDati).HasMaxLength(64).IsUnicode(false);
        e.Property(x => x.EmessoDa).HasMaxLength(150);
        e.Ignore(x => x.PrimaDellArchivio);
        e.HasIndex(x => new { x.Modulo, x.IdTaratura, x.Revisione }).IsUnique();
        e.HasIndex(x => x.NumeroRapporto);
        e.HasOne<RapportoEmesso>().WithMany().HasForeignKey(x => x.IdRapportoSostituito).OnDelete(DeleteBehavior.Restrict);
    }
}
