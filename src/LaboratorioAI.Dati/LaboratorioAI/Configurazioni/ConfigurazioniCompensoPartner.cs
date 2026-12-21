using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

// 21/12/2026 (definizione-compenso-hse.md): compenso al partner HSE (schema "provv").

public class ConfigurazioneEccezioneCompensoPartner : IEntityTypeConfiguration<EccezioneCompensoPartner>
{
    public void Configure(EntityTypeBuilder<EccezioneCompensoPartner> e)
    {
        e.ToTable("EccezioniCompensoPartner", "provv");
        e.HasKey(x => x.IdEccezioneCompensoPartner);
        e.Property(x => x.CodiceVenditore).HasMaxLength(20).IsRequired();
        e.Property(x => x.CodiceCliente).HasMaxLength(20).IsRequired();
        e.Property(x => x.Tipo).HasConversion<byte>();
        e.Property(x => x.Motivo).HasMaxLength(500).IsRequired();
        e.Property(x => x.CreataDa).HasMaxLength(150);
        e.Property(x => x.ModificataDa).HasMaxLength(150);
        e.HasIndex(x => new { x.CodiceVenditore, x.CodiceCliente }).IsUnique().HasFilter("[Attiva] = 1");
    }
}

public class ConfigurazionePagamentoCompensoPartner : IEntityTypeConfiguration<PagamentoCompensoPartner>
{
    public void Configure(EntityTypeBuilder<PagamentoCompensoPartner> e)
    {
        e.ToTable("PagamentiCompensoPartner", "provv");
        e.HasKey(x => x.IdPagamentoCompensoPartner);
        e.Property(x => x.CodiceVenditore).HasMaxLength(20).IsRequired();
        e.Property(x => x.Base).HasConversion<byte>();
        e.Property(x => x.Percentuale).HasPrecision(5, 2);
        e.Property(x => x.ImportoBase).HasPrecision(14, 2);
        e.Property(x => x.ImportoCompenso).HasPrecision(14, 2);
        e.Property(x => x.Dettaglio).IsRequired();
        e.Property(x => x.Riferimento).HasMaxLength(100);
        e.Property(x => x.Note).HasMaxLength(1000);
        e.Property(x => x.RegistratoDa).HasMaxLength(150);
        e.Property(x => x.MotivoAnnullamento).HasMaxLength(500);
        e.Property(x => x.AnnullatoDa).HasMaxLength(150);
        e.HasIndex(x => new { x.CodiceVenditore, x.DataDal, x.DataAl });
    }
}
