using LaboratorioAI.Core.Entita;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LaboratorioAI.Dati.LaboratorioAI.Configurazioni;

// Cruscotto Direzione (13/10/2026): schema «dir».

public class ConfigurazioneMovimentoAnaliticoMensile : IEntityTypeConfiguration<MovimentoAnaliticoMensile>
{
    public void Configure(EntityTypeBuilder<MovimentoAnaliticoMensile> e)
    {
        e.ToTable("MovimentiAnalitici", "dir");
        e.HasKey(x => x.IdMovimentoAnalitico);
        e.Property(x => x.Centro).HasMaxLength(10).IsRequired();
        e.Property(x => x.Voce).HasMaxLength(10).IsRequired();
        e.Property(x => x.Commessa).HasMaxLength(20).IsRequired();
        e.Property(x => x.Conto).HasMaxLength(20).IsRequired();
        e.Property(x => x.Importo).HasPrecision(18, 2);
        e.HasIndex(x => new { x.Anno, x.Centro });
        e.HasIndex(x => x.Voce);
        e.HasIndex(x => x.Commessa);
    }
}

public class ConfigurazioneRegistrazioneAnalitica : IEntityTypeConfiguration<RegistrazioneAnalitica>
{
    public void Configure(EntityTypeBuilder<RegistrazioneAnalitica> e)
    {
        e.ToTable("RegistrazioniAnalitiche", "dir");
        e.HasKey(x => x.IdRegistrazioneAnalitica);
        e.Property(x => x.DataRegistrazione).HasColumnType("date");
        e.Property(x => x.TipoDocumento).HasMaxLength(5);
        e.Property(x => x.NumeroDocumento).HasMaxLength(20);
        e.Property(x => x.Centro).HasMaxLength(10).IsRequired();
        e.Property(x => x.Voce).HasMaxLength(10).IsRequired();
        e.Property(x => x.Commessa).HasMaxLength(20).IsRequired();
        e.Property(x => x.Conto).HasMaxLength(20).IsRequired();
        e.Property(x => x.Descrizione).HasMaxLength(200);
        e.Property(x => x.Importo).HasPrecision(18, 2);
        e.Property(x => x.ClienteFornitore).HasMaxLength(1);
        e.Property(x => x.CodiceControparte).HasMaxLength(20);
        e.Property(x => x.RagioneSocialeControparte).HasMaxLength(200);
        e.HasIndex(x => x.DataRegistrazione);
        e.HasIndex(x => new { x.Voce, x.Centro });
    }
}

public class ConfigurazioneClassificazioneVoce : IEntityTypeConfiguration<ClassificazioneVoce>
{
    public void Configure(EntityTypeBuilder<ClassificazioneVoce> e)
    {
        e.ToTable("ClassificazioniVoci", "dir");
        e.HasKey(x => x.IdClassificazioneVoce);
        e.Property(x => x.CodiceVoce).HasMaxLength(10).IsRequired();
        e.Property(x => x.Descrizione).HasMaxLength(100);
        e.Property(x => x.TipoCosto).HasMaxLength(20);
        e.Property(x => x.Macrocategoria).HasMaxLength(30).IsRequired();
        e.HasIndex(x => x.CodiceVoce).IsUnique();
    }
}

public class ConfigurazioneCentroCostoAzw : IEntityTypeConfiguration<CentroCostoAzw>
{
    public void Configure(EntityTypeBuilder<CentroCostoAzw> e)
    {
        e.ToTable("CentriCosto", "dir");
        e.HasKey(x => x.IdCentroCosto);
        e.Property(x => x.Codice).HasMaxLength(10).IsRequired();
        e.Property(x => x.Descrizione).HasMaxLength(100);
    }
}

public class ConfigurazioneCommessaAzw : IEntityTypeConfiguration<CommessaAzw>
{
    public void Configure(EntityTypeBuilder<CommessaAzw> e)
    {
        e.ToTable("CommesseAzw", "dir");
        e.HasKey(x => x.IdCommessaAzw);
        e.Property(x => x.Codice).HasMaxLength(20).IsRequired();
        e.Property(x => x.Descrizione).HasMaxLength(100);
    }
}

public class ConfigurazioneFatturatoClienteMensile : IEntityTypeConfiguration<FatturatoClienteMensile>
{
    public void Configure(EntityTypeBuilder<FatturatoClienteMensile> e)
    {
        e.ToTable("FatturatoClienti", "dir");
        e.HasKey(x => x.IdFatturatoCliente);
        e.Property(x => x.CodiceCliente).HasMaxLength(20).IsRequired();
        e.Property(x => x.Centro).HasMaxLength(10).IsRequired();
        e.Property(x => x.Voce).HasMaxLength(10).IsRequired();
        e.Property(x => x.Commessa).HasMaxLength(20).IsRequired();
        e.Property(x => x.Importo).HasPrecision(18, 2);
        e.HasIndex(x => new { x.Anno, x.CodiceCliente });
    }
}

public class ConfigurazioneCommentoAiDirezione : IEntityTypeConfiguration<CommentoAiDirezione>
{
    public void Configure(EntityTypeBuilder<CommentoAiDirezione> e)
    {
        e.ToTable("CommentiAi", "dir");
        e.HasKey(x => x.IdCommentoAiDirezione);
        e.Property(x => x.Pagina).HasMaxLength(20).IsRequired();
        e.Property(x => x.Filtri).HasMaxLength(1000).IsRequired();
        e.Property(x => x.DescrizioneFiltri).HasMaxLength(500).IsRequired();
        e.Property(x => x.DatiInviati).IsRequired();
        e.Property(x => x.Testo).IsRequired();
        e.Property(x => x.Modello).HasMaxLength(100).IsRequired();
        e.Property(x => x.CostoStimato).HasPrecision(10, 4);
        e.Property(x => x.NomeUtente).HasMaxLength(200);
        e.HasIndex(x => new { x.Pagina, x.DataCreazione });
    }
}

/// <summary>21/12/2026: corrispondenze operatore ↔ voce e commesse AZW («Costo e fatturato per operatore»).</summary>
public class ConfigurazioneOperatoreCosti : IEntityTypeConfiguration<OperatoreCosti>
{
    public void Configure(EntityTypeBuilder<OperatoreCosti> e)
    {
        e.ToTable("OperatoriCosti", "dir");
        e.HasKey(x => x.IdOperatoreCosti);
        e.Property(x => x.Nome).HasMaxLength(100).IsRequired();
        e.Property(x => x.Tipo).HasMaxLength(20).IsRequired();
        e.Property(x => x.VoceCostoAzw).HasMaxLength(10);
        e.Property(x => x.CommesseAzw).HasMaxLength(200);
        e.Property(x => x.Note).HasMaxLength(300);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        // Una voce di costo appartiene a una sola persona attiva.
        e.HasIndex(x => x.VoceCostoAzw).IsUnique().HasFilter("[Attivo] = 1 AND [VoceCostoAzw] IS NOT NULL");
    }
}

/// <summary>21/12/2026: quota esterna dei controlli ArcLab per periodo di validità («Analisi interne ed esterne»).</summary>
public class ConfigurazioneQuotaEsternaControllo : IEntityTypeConfiguration<QuotaEsternaControllo>
{
    public void Configure(EntityTypeBuilder<QuotaEsternaControllo> e)
    {
        e.ToTable("QuoteEsterneControlli", "dir");
        e.HasKey(x => x.IdQuotaEsternaControllo);
        e.Property(x => x.NomeControllo).HasMaxLength(300).IsRequired();
        e.Property(x => x.ValidaDal).HasColumnType("date");
        e.Property(x => x.ValidaAl).HasColumnType("date");
        e.Property(x => x.QuotaEsterna).HasPrecision(9, 6);
        e.Property(x => x.QuotaCalcolata).HasPrecision(9, 6);
        e.Property(x => x.PrezzoListino).HasPrecision(12, 2);
        e.Property(x => x.ImprontaMetodi).HasMaxLength(64).IsRequired();
        e.Property(x => x.Origine).HasConversion<byte>();
        e.Property(x => x.Motivo).HasMaxLength(500);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => new { x.IdControlloArcLab, x.ValidaDal });
        e.HasMany(x => x.Laboratori).WithOne().HasForeignKey(x => x.IdQuotaEsternaControllo).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>21/12/2026: parte della quota esterna di ogni laboratorio.</summary>
public class ConfigurazioneQuotaEsternaControlloLab : IEntityTypeConfiguration<QuotaEsternaControlloLab>
{
    public void Configure(EntityTypeBuilder<QuotaEsternaControlloLab> e)
    {
        e.ToTable("QuoteEsterneControlliLab", "dir");
        e.HasKey(x => x.IdQuotaEsternaControlloLab);
        e.Property(x => x.NomeLaboratorio).HasMaxLength(200).IsRequired();
        e.Property(x => x.Quota).HasPrecision(9, 6);
    }
}

/// <summary>21/12/2026: abbinamento laboratorio esterno ArcLab ↔ fornitore AZW.</summary>
public class ConfigurazioneLaboratorioEsternoFornitore : IEntityTypeConfiguration<LaboratorioEsternoFornitore>
{
    public void Configure(EntityTypeBuilder<LaboratorioEsternoFornitore> e)
    {
        e.ToTable("LaboratoriEsterniFornitori", "dir");
        e.HasKey(x => x.IdLaboratorioEsternoFornitore);
        e.Property(x => x.NomeLaboratorio).HasMaxLength(200);
        e.Property(x => x.CodiceFornitoreAzw).HasMaxLength(20).IsRequired();
        e.Property(x => x.NomeFornitore).HasMaxLength(200).IsRequired();
        e.Property(x => x.VociAzw).HasMaxLength(100);
        e.Property(x => x.Note).HasMaxLength(500);
        e.Property(x => x.NomeUtenteModifica).HasMaxLength(100);
        e.HasIndex(x => x.CodiceFornitoreAzw);
        e.HasIndex(x => x.IdLabEsternoArcLab);
    }
}
