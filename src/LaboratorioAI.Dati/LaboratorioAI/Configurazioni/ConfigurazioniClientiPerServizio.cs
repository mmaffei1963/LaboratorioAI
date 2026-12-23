using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

// 16/12/2026: Clienti per servizio (schema "clienti", docs/definizioni/definizione-clienti-per-servizio.md).
// ArcLab e AZW restano in sola lettura: gli Id sono solo riferimenti.

public class ConfigurazioneContattoArcLab : IEntityTypeConfiguration<ContattoSedeArcLab>
{
    public void Configure(EntityTypeBuilder<ContattoSedeArcLab> e)
    {
        e.ToTable("ContattiArcLab", "clienti");
        e.HasKey(x => x.IdContattoArcLab);
        e.Property(x => x.Nome).HasMaxLength(50);
        e.Property(x => x.Cognome).HasMaxLength(50);
        e.Property(x => x.Mansione).HasMaxLength(50);
        e.Property(x => x.Telefono).HasMaxLength(30);
        e.Property(x => x.Cellulare).HasMaxLength(30);
        e.Property(x => x.Email).HasMaxLength(100);
        e.HasIndex(x => x.IdInsediamento);
    }
}

public class ConfigurazioneCommessaServizioArcLab : IEntityTypeConfiguration<CommessaServizioArcLab>
{
    public void Configure(EntityTypeBuilder<CommessaServizioArcLab> e)
    {
        e.ToTable("CommesseServizioArcLab", "clienti");
        e.HasKey(x => x.IdCommessaServizioArcLab);
        e.Property(x => x.DescrizioneIncarico).HasMaxLength(500);
        e.HasIndex(x => x.IdInsediamento);
    }
}

public class ConfigurazioneAbbinamentoMacrocategoria : IEntityTypeConfiguration<AbbinamentoMacrocategoria>
{
    public void Configure(EntityTypeBuilder<AbbinamentoMacrocategoria> e)
    {
        e.ToTable("AbbinamentiMacrocategoria", "clienti");
        e.HasKey(x => x.IdAbbinamentoMacrocategoria);
        e.Property(x => x.Tipo).HasMaxLength(20).IsRequired();
        e.Property(x => x.Valore).HasMaxLength(100).IsRequired();
        e.Property(x => x.ParoleDescrizione).HasMaxLength(200);
        e.Property(x => x.Macrocategoria).HasMaxLength(20).IsRequired();
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => new { x.Tipo, x.Valore });
    }
}

// 19/12/2026: nomi da mostrare delle commesse AZW (consulenti).
public class ConfigurazioneNomeConsulente : IEntityTypeConfiguration<NomeConsulente>
{
    public void Configure(EntityTypeBuilder<NomeConsulente> e)
    {
        e.ToTable("NomiConsulenti", "clienti");
        e.HasKey(x => x.IdNomeConsulente);
        e.Property(x => x.CodiceCommessaAzw).HasMaxLength(20).IsRequired();
        e.Property(x => x.NomeDaMostrare).HasMaxLength(100);
        e.Property(x => x.NonConsulente).HasDefaultValue(false);
        e.Property(x => x.Attivo).HasDefaultValue(true);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => x.CodiceCommessaAzw).IsUnique();
    }
}

// 21/12/2026: commerciali (nomi dei codici venditore AZW, assegnazioni «lo seguo io») e mesi di lavorazione.
public class ConfigurazioneNomeCommerciale : IEntityTypeConfiguration<NomeCommerciale>
{
    public void Configure(EntityTypeBuilder<NomeCommerciale> e)
    {
        e.ToTable("NomiCommerciali", "clienti");
        e.HasKey(x => x.IdNomeCommerciale);
        e.Property(x => x.CodiceVenditore).HasMaxLength(20).IsRequired();
        e.Property(x => x.NomeDaMostrare).HasMaxLength(150);
        e.Property(x => x.Attivo).HasDefaultValue(true);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => x.CodiceVenditore).IsUnique();
    }
}

public class ConfigurazioneAssegnazioneCommerciale : IEntityTypeConfiguration<AssegnazioneCommerciale>
{
    public void Configure(EntityTypeBuilder<AssegnazioneCommerciale> e)
    {
        e.ToTable("AssegnazioniCommerciale", "clienti");
        e.HasKey(x => x.IdAssegnazioneCommerciale);
        e.Property(x => x.CodiceVenditore).HasMaxLength(20).IsRequired();
        e.Property(x => x.Attiva).HasDefaultValue(true);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        // Una sola assegnazione attiva per cliente.
        e.HasIndex(x => x.IdClienteArcLab).IsUnique().HasFilter("[Attiva] = 1");
    }
}

public class ConfigurazioneMeseLavorazione : IEntityTypeConfiguration<MeseLavorazione>
{
    public void Configure(EntityTypeBuilder<MeseLavorazione> e)
    {
        e.ToTable("MesiLavorazione", "clienti");
        e.HasKey(x => x.IdMeseLavorazione);
        e.Property(x => x.Macrocategoria).HasMaxLength(20).IsRequired();
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => new { x.IdClienteArcLab, x.Macrocategoria, x.Anno }).IsUnique();
        e.HasIndex(x => x.Anno);
    }
}

public class ConfigurazioneMacrosettore : IEntityTypeConfiguration<Macrosettore>
{
    public void Configure(EntityTypeBuilder<Macrosettore> e)
    {
        e.ToTable("Macrosettori", "clienti");
        e.HasKey(x => x.IdMacrosettore);
        e.Property(x => x.Nome).HasMaxLength(100).IsRequired();
        e.Property(x => x.Parole).HasMaxLength(500);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => x.Nome).IsUnique();
    }
}

public class ConfigurazioneSettore : IEntityTypeConfiguration<Settore>
{
    public void Configure(EntityTypeBuilder<Settore> e)
    {
        e.ToTable("Settori", "clienti");
        e.HasKey(x => x.IdSettore);
        e.Property(x => x.Nome).HasMaxLength(100).IsRequired();
        e.Property(x => x.Parole).HasMaxLength(500);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => new { x.IdMacrosettore, x.Nome }).IsUnique();
        e.HasOne<Macrosettore>().WithMany().HasForeignKey(x => x.IdMacrosettore).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConfigurazioneMacrosettoreCliente : IEntityTypeConfiguration<MacrosettoreCliente>
{
    public void Configure(EntityTypeBuilder<MacrosettoreCliente> e)
    {
        e.ToTable("MacrosettoriClienti", "clienti");
        e.HasKey(x => x.IdMacrosettoreCliente);
        e.Property(x => x.Origine).HasMaxLength(20).IsRequired();
        e.Property(x => x.Sicurezza).HasMaxLength(10);
        e.Property(x => x.Motivazione).HasMaxLength(500);
        e.Property(x => x.NomeUtenteConferma).HasMaxLength(100);
        // Un cliente non ha due volte lo stesso macrosettore attivo, e ha un solo principale attivo.
        e.HasIndex(x => new { x.IdClienteArcLab, x.IdMacrosettore }).IsUnique().HasFilter("[Attivo] = 1");
        e.HasIndex(x => x.IdClienteArcLab).IsUnique().HasFilter("[Attivo] = 1 AND [Principale] = 1")
            .HasDatabaseName("IX_MacrosettoriClienti_UnPrincipale");
        e.HasOne<Macrosettore>().WithMany().HasForeignKey(x => x.IdMacrosettore).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Settore>().WithMany().HasForeignKey(x => x.IdSettore).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConfigurazioneInvioMacrosettoriAi : IEntityTypeConfiguration<InvioMacrosettoriAi>
{
    public void Configure(EntityTypeBuilder<InvioMacrosettoriAi> e)
    {
        e.ToTable("InviiMacrosettoriAi", "clienti");
        e.HasKey(x => x.IdInvio);
        e.Property(x => x.IdLottoAnthropic).HasMaxLength(100);
        e.Property(x => x.Modello).HasMaxLength(100).IsRequired();
        e.Property(x => x.Stato).HasConversion<byte>();
        e.Property(x => x.CostoStimatoUsd).HasPrecision(10, 4);
        e.Property(x => x.CostoUsd).HasPrecision(10, 4);
        e.Property(x => x.Esito).HasMaxLength(2000);
        e.Property(x => x.NomeUtente).HasMaxLength(100);
    }
}

/// <summary>21/12/2026: tipi di valutazione specifica (periodicità compilata dai consulenti).</summary>
public class ConfigurazioneTipoValutazione : IEntityTypeConfiguration<TipoValutazione>
{
    public void Configure(EntityTypeBuilder<TipoValutazione> e)
    {
        e.ToTable("TipiValutazione", "clienti");
        e.HasKey(x => x.IdTipoValutazione);
        e.Property(x => x.Nome).HasMaxLength(100).IsRequired();
        e.Property(x => x.Parole).HasMaxLength(300);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => x.Nome).IsUnique();
    }
}

/// <summary>21/12/2026: valutazioni dei clienti (una riga per cliente e tipo).</summary>
public class ConfigurazioneValutazioneCliente : IEntityTypeConfiguration<ValutazioneCliente>
{
    public void Configure(EntityTypeBuilder<ValutazioneCliente> e)
    {
        e.ToTable("ValutazioniCliente", "clienti");
        e.HasKey(x => x.IdValutazioneCliente);
        e.Property(x => x.DataManuale).HasColumnType("date");
        e.Property(x => x.Nota).HasMaxLength(300);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => new { x.IdClienteArcLab, x.IdTipoValutazione }).IsUnique();
        e.HasOne<TipoValutazione>().WithMany().HasForeignKey(x => x.IdTipoValutazione).OnDelete(DeleteBehavior.Restrict);
    }
}

// 22/12/2026: programma attività (definizione-clienti-per-servizio.md §11): copia dei cicli ArcLab e tabelle di LaboratorioAI.
public class ConfigurazionePrestazioneServizioArcLab : IEntityTypeConfiguration<PrestazioneServizioArcLab>
{
    public void Configure(EntityTypeBuilder<PrestazioneServizioArcLab> e)
    {
        e.ToTable("PrestazioniServizioArcLab", "clienti");
        e.HasKey(x => x.IdPrestazioneServizioArcLab);
        e.Property(x => x.DescrizioneIncarico).HasMaxLength(500);
        e.Property(x => x.Responsabile).HasMaxLength(100);
        e.Property(x => x.CommessaResponsabile).HasMaxLength(20);
        e.HasIndex(x => x.IdInsediamento);
        e.HasIndex(x => x.IdCommessa);
    }
}

public class ConfigurazioneAttivitaProgramma : IEntityTypeConfiguration<AttivitaProgramma>
{
    public void Configure(EntityTypeBuilder<AttivitaProgramma> e)
    {
        e.ToTable("AttivitaProgramma", "clienti");
        e.HasKey(x => x.IdAttivitaProgramma);
        e.Property(x => x.Macrocategoria).HasMaxLength(20).IsRequired();
        e.Property(x => x.Descrizione).HasMaxLength(300);
        e.Property(x => x.DataSvolta).HasColumnType("date");
        e.Property(x => x.ConsulenteSvolta).HasMaxLength(100);
        e.Property(x => x.Note).HasMaxLength(500);
        e.Property(x => x.Origine).HasMaxLength(20).IsRequired();
        e.Property(x => x.NomeUtenteCreazione).HasMaxLength(100);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        // 23/12/2026: per sede (0 = «sede non indicata»).
        e.Property(x => x.IdInsediamento).HasDefaultValue(0);
        e.HasIndex(x => new { x.IdClienteArcLab, x.IdInsediamento, x.Macrocategoria, x.Anno });
        e.HasIndex(x => x.Anno);
    }
}

// 23/12/2026: lavoro per sede: ImpostazioniServizioCliente → ImpostazioniServizioSede, DatiClienti → DatiSedi (0 = «sede non indicata»).
public class ConfigurazioneImpostazioniServizioSede : IEntityTypeConfiguration<ImpostazioniServizioSede>
{
    public void Configure(EntityTypeBuilder<ImpostazioniServizioSede> e)
    {
        e.ToTable("ImpostazioniServizioSede", "clienti");
        e.HasKey(x => x.IdImpostazioniServizioSede);
        e.Property(x => x.Macrocategoria).HasMaxLength(20).IsRequired();
        e.Property(x => x.CodiceConsulenteRiferimento).HasMaxLength(20);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => new { x.IdClienteArcLab, x.IdInsediamento, x.Macrocategoria }).IsUnique();
    }
}

public class ConfigurazioneDatiSede : IEntityTypeConfiguration<DatiSede>
{
    public void Configure(EntityTypeBuilder<DatiSede> e)
    {
        e.ToTable("DatiSedi", "clienti");
        e.HasKey(x => x.IdDatiSede);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => new { x.IdClienteArcLab, x.IdInsediamento }).IsUnique();
    }
}

public class ConfigurazioneContattoCliente : IEntityTypeConfiguration<ContattoCliente>
{
    public void Configure(EntityTypeBuilder<ContattoCliente> e)
    {
        e.ToTable("ContattiClienti", "clienti");
        e.HasKey(x => x.IdContattoCliente);
        e.Property(x => x.Nome).HasMaxLength(150).IsRequired();
        e.Property(x => x.Ruolo).HasMaxLength(50).IsRequired();
        e.Property(x => x.Telefono).HasMaxLength(50);
        e.Property(x => x.Email).HasMaxLength(150);
        e.Property(x => x.Note).HasMaxLength(300);
        e.Property(x => x.Attivo).HasDefaultValue(true);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => x.IdClienteArcLab);
    }
}
