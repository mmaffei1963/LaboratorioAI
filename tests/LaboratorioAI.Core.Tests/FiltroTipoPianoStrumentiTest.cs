using LaboratorioAI.Core.Modelli;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>
/// (08/12/2026) Filtro «Tipo di piano» dell'elenco strumenti (definizione-qualita-strumenti.md): stato, scadenza e
/// piani riferiti solo ai piani delle attività scelte; «senza piano» = in uso senza piani di quel tipo.
/// </summary>
public class FiltroTipoPianoStrumentiTest
{
    private static readonly DateTime Oggi = new(2026, 12, 8);

    private static PianoStrumento Piano(int attivita, int giorni, DateTime? ultima, string nome) => new()
    {
        IdAttivita = attivita, FreqGiorni = giorni, UltimaEsecuzione = ultima, NomePiano = nome, Attivo = true
    };

    private static StrumentoElenco Strumento(int id, bool nonInUso, params PianoStrumento[] piani) => new()
    {
        IdApparecchio = id, Nome = $"S{id}", NonInUso = nonInUso, Piani = piani, PianiAttivi = piani.Length,
        Stato = MotoreScadenzeStrumenti.StatoStrumento(piani, Oggi)
    };

    // Taratura in regola (scade fra ~6 mesi) e pulizia scaduta.
    private static readonly StrumentoElenco ConDuePiani = Strumento(1, false,
        Piano(AttivitaStrumenti.TaraturaOrdinaria, 365, new DateTime(2026, 6, 1), "Taratura"),
        Piano(AttivitaStrumenti.Pulizia, 30, new DateTime(2026, 10, 1), "Pulizia mensile"));

    [Fact]
    public void Senza_tipo_scelto_lo_strumento_non_cambia()
    {
        var r = MotoreScadenzeStrumenti.PerAttivita(ConDuePiani, Array.Empty<int>(), Oggi);
        Assert.Same(ConDuePiani, r);
        Assert.Equal(StatoScadenza.Scaduto, r.Stato);
    }

    [Fact]
    public void Con_le_tarature_stato_e_scadenza_si_riferiscono_solo_alle_tarature()
    {
        var r = MotoreScadenzeStrumenti.PerAttivita(ConDuePiani,
            new[] { AttivitaStrumenti.TaraturaOrdinaria, AttivitaStrumenti.TaraturaPrimaria }, Oggi);
        Assert.Equal(StatoScadenza.InRegola, r.Stato);
        Assert.Equal(1, r.PianiAttivi);
        Assert.Equal(new DateTime(2027, 6, 1), r.ProssimaScadenza);
        Assert.Equal("Taratura", r.PianoProssimaScadenza);
        Assert.Single(r.Piani);
    }

    [Fact]
    public void Con_la_pulizia_lo_strumento_risulta_scaduto()
    {
        var r = MotoreScadenzeStrumenti.PerAttivita(ConDuePiani, new[] { AttivitaStrumenti.Pulizia }, Oggi);
        Assert.Equal(StatoScadenza.Scaduto, r.Stato);
        Assert.Equal("Pulizia mensile", r.PianoProssimaScadenza);
    }

    [Fact]
    public void Senza_piani_del_tipo_scelto_e_senza_piano_e_non_si_vede_di_base()
    {
        var r = MotoreScadenzeStrumenti.PerAttivita(ConDuePiani, new[] { AttivitaStrumenti.Manutenzione }, Oggi);
        Assert.Equal(StatoScadenza.SenzaPiano, r.Stato);
        Assert.Equal(0, r.PianiAttivi);
        Assert.Null(r.ProssimaScadenza);
        Assert.False(MotoreScadenzeStrumenti.Visibile(r, tipoScelto: true, stato: null));
        Assert.True(MotoreScadenzeStrumenti.Visibile(r, tipoScelto: true, stato: StatoScadenza.SenzaPiano));
        Assert.True(MotoreScadenzeStrumenti.Visibile(r, tipoScelto: false, stato: null));
    }

    [Fact]
    public void Il_filtro_toglie_i_non_in_uso_senza_piani_del_tipo_e_tiene_quelli_in_uso_come_senza_piano()
    {
        var elenco = new[]
        {
            ConDuePiani,
            Strumento(2, false, Piano(AttivitaStrumenti.Pulizia, 30, Oggi.AddDays(-5), "Pulizia")),
            Strumento(3, true, Piano(AttivitaStrumenti.Pulizia, 30, Oggi.AddDays(-5), "Pulizia")),
            Strumento(4, true, Piano(AttivitaStrumenti.TaraturaPrimaria, 365, null, "Primaria"))
        };
        var r = MotoreScadenzeStrumenti.FiltraPerAttivita(elenco, new[] { AttivitaStrumenti.TaraturaOrdinaria, AttivitaStrumenti.TaraturaPrimaria }, Oggi);
        Assert.Equal(new[] { 1, 2, 4 }, r.Select(s => s.IdApparecchio));
        Assert.Equal(StatoScadenza.SenzaPiano, r.Single(s => s.IdApparecchio == 2).Stato);
        Assert.Equal(StatoScadenza.MaiEseguito, r.Single(s => s.IdApparecchio == 4).Stato);
        Assert.Equal(4, MotoreScadenzeStrumenti.FiltraPerAttivita(elenco, Array.Empty<int>(), Oggi).Count);
    }

    [Fact]
    public void Attivita_valide_nell_ordine_del_filtro_senza_doppioni()
    {
        Assert.Equal(new[] { 26, 25, 24 }, AttivitaStrumenti.Valide(new[] { 24, 25, 99, 26, 25 }));
        Assert.Empty(AttivitaStrumenti.Valide(null));
        Assert.Equal("Taratura primaria", AttivitaStrumenti.Etichetta(25));
    }
}
