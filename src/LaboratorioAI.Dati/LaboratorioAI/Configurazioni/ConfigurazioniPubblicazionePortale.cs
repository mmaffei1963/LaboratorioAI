using LaboratorioAI.Core.Entita;
using LaboratorioAI.Core.PubblicazionePortale;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

// 20/12/2026: «Pubblicazione nel portale» (definizione-pubblicazione-portale.md), schema portale.

public class ConfigurazioneSezionePortale : IEntityTypeConfiguration<SezionePortale>
{
    public void Configure(EntityTypeBuilder<SezionePortale> e)
    {
        e.ToTable("SezioniPortale", "portale");
        e.HasKey(x => x.IdSezionePortale);
        e.Property(x => x.Codice).HasMaxLength(30).IsRequired();
        e.HasIndex(x => x.Codice).IsUnique();
        e.Property(x => x.Stato).HasConversion<byte>();
        e.Property(x => x.ModificatoDa).HasMaxLength(100);
        // Stati iniziali decisi da Mirko (20/12/2026): tutto come oggi, accese per tutti; solo gli Ordini in modo manuale.
        e.HasData(SezioniPortale.Tutte.Select((c, i) => new SezionePortale
        {
            IdSezionePortale = i + 1,
            Codice = c,
            Stato = StatoSezionePortale.Tutti,
            OrdiniManuali = c == SezioniPortale.Ordini
        }));
    }
}

public class ConfigurazioneClientePortaleProva : IEntityTypeConfiguration<ClientePortaleProva>
{
    public void Configure(EntityTypeBuilder<ClientePortaleProva> e)
    {
        e.ToTable("ClientiProvaPortale", "portale");
        e.HasKey(x => x.IdClienteProvaPortale);
        e.Property(x => x.RagioneSociale).HasMaxLength(300).IsRequired();
        e.Property(x => x.Attivo).HasDefaultValue(true);
        e.Property(x => x.AggiuntoDa).HasMaxLength(100);
        e.Property(x => x.RimossoDa).HasMaxLength(100);
        e.HasIndex(x => new { x.IdSezionePortale, x.IdClienteArcLab }).IsUnique().HasFilter("[Attivo] = 1");
        e.HasOne(x => x.Sezione).WithMany(s => s.ClientiProva).HasForeignKey(x => x.IdSezionePortale).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConfigurazionePubblicazioneOrdinePortale : IEntityTypeConfiguration<PubblicazioneOrdinePortale>
{
    public void Configure(EntityTypeBuilder<PubblicazioneOrdinePortale> e)
    {
        e.ToTable("PubblicazioniOrdini", "portale");
        e.HasKey(x => x.IdPubblicazioneOrdine);
        e.Property(x => x.CodLotto).HasMaxLength(20).IsRequired();
        e.Property(x => x.Cliente).HasMaxLength(300);
        e.Property(x => x.DataRicezione).HasColumnType("date");
        e.Property(x => x.ImprontaDati).HasMaxLength(64).IsUnicode(false).IsRequired();
        e.Property(x => x.HashPdf).HasMaxLength(64).IsUnicode(false).IsRequired();
        e.Property(x => x.PercorsoFile).HasMaxLength(500).IsRequired();
        e.Property(x => x.NomeFile).HasMaxLength(260).IsRequired();
        e.Property(x => x.PubblicatoDa).HasMaxLength(100);
        e.Property(x => x.RitiratoDa).HasMaxLength(100);
        e.Property(x => x.MotivoRitiro).HasMaxLength(500);
        e.HasIndex(x => new { x.IdLotto, x.Versione }).IsUnique();
        e.HasIndex(x => x.IdClienteArcLab);
    }
}
