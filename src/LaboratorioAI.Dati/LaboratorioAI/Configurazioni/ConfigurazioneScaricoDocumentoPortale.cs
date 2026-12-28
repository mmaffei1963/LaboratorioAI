using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

/// <summary>
/// 27/12/2026 (tappa 1 della sicurezza del portale): registro degli scarichi, solo aggiunta. Il trigger
/// TR_ScarichiDocumenti_SolaAggiunta è creato dalla migrazione RegistroScarichiPortale.
/// </summary>
public class ConfigurazioneScaricoDocumentoPortale : IEntityTypeConfiguration<ScaricoDocumentoPortale>
{
    public void Configure(EntityTypeBuilder<ScaricoDocumentoPortale> e)
    {
        e.ToTable("ScarichiDocumenti", "portale", t => t.HasTrigger("TR_ScarichiDocumenti_SolaAggiunta"));
        e.HasKey(x => x.IdScarico);
        e.Property(x => x.DataOraUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        e.Property(x => x.Tipo).HasMaxLength(20).IsRequired();
        e.Property(x => x.Riferimento).HasMaxLength(200);
        e.Property(x => x.CodiceSessione).HasMaxLength(50).IsRequired();
        e.Property(x => x.EmailOperatore).HasMaxLength(200);
        e.Property(x => x.IndirizzoIp).HasMaxLength(45);
        e.Property(x => x.UserAgent).HasMaxLength(300);
        e.Property(x => x.NomeFile).HasMaxLength(260);
        e.Property(x => x.ImprontaSha256).HasMaxLength(64).IsFixedLength();
        e.Property(x => x.Esito).HasMaxLength(20).IsRequired();
        e.Property(x => x.Motivo).HasMaxLength(200);
        e.HasIndex(x => new { x.IdClienteArcLab, x.DataOraUtc });
        e.HasIndex(x => new { x.Tipo, x.Riferimento });
    }
}
