using LaboratorioAI.Core.ClientiPerServizio;
using Xunit;

namespace LaboratorioAI.Core.Tests;

// 22/12/2026: programma attività di «Clienti per servizio» (Lara Ergascov con Laura Bonci).
public class ProgrammaAttivitaTest
{
    private static readonly DateTime Oggi = new(2026, 12, 22);

    [Fact]
    public void DataPrevista_InizioPiuDurata_365SeManca()
    {
        Assert.Equal(new DateTime(2027, 3, 1), ProgrammaAttivita.DataPrevista(new DateTime(2026, 3, 1), 365));
        Assert.Equal(new DateTime(2027, 3, 1), ProgrammaAttivita.DataPrevista(new DateTime(2026, 3, 1), 0));
        Assert.Equal(new DateTime(2027, 3, 1), ProgrammaAttivita.DataPrevista(new DateTime(2026, 3, 1), null));
        Assert.Equal(new DateTime(2026, 9, 28), ProgrammaAttivita.DataPrevista(new DateTime(2026, 3, 1), 211));
    }

    [Fact]
    public void StatoCiclo()
    {
        var prev = new DateTime(2026, 6, 1);
        Assert.Equal(Core.ClientiPerServizio.StatoCiclo.Fatturato, ProgrammaAttivita.Stato(prev, prev, prev, Oggi));
        Assert.Equal(Core.ClientiPerServizio.StatoCiclo.ChiusoDaFatturare, ProgrammaAttivita.Stato(prev, null, prev, Oggi));
        Assert.Equal(Core.ClientiPerServizio.StatoCiclo.DaFare, ProgrammaAttivita.Stato(null, null, prev, Oggi));
        // aperto con la data prevista di più di 12 mesi fa: da verificare in ArcLab
        Assert.Equal(Core.ClientiPerServizio.StatoCiclo.DaVerificare, ProgrammaAttivita.Stato(null, null, new DateTime(2025, 12, 1), Oggi));
        Assert.Equal(Core.ClientiPerServizio.StatoCiclo.DaFare, ProgrammaAttivita.Stato(null, null, new DateTime(2025, 12, 23), Oggi));
    }

    [Fact]
    public void InRitardo_MesePassato()
    {
        Assert.True(ProgrammaAttivita.InRitardo(2026, 11, StatoAttivita.DaFare, Oggi));
        Assert.False(ProgrammaAttivita.InRitardo(2026, 12, StatoAttivita.DaFare, Oggi));   // dicembre non è finito
        Assert.False(ProgrammaAttivita.InRitardo(2026, 11, StatoAttivita.Svolta, Oggi));
        Assert.False(ProgrammaAttivita.InRitardo(2026, null, StatoAttivita.DaFare, Oggi));  // senza mese: a fine anno
        Assert.True(ProgrammaAttivita.InRitardo(2025, null, StatoAttivita.DaFare, Oggi));
        Assert.True(ProgrammaAttivita.CicloInRitardo(Core.ClientiPerServizio.StatoCiclo.DaFare, new DateTime(2026, 10, 15), Oggi));
        Assert.False(ProgrammaAttivita.CicloInRitardo(Core.ClientiPerServizio.StatoCiclo.DaVerificare, new DateTime(2024, 10, 15), Oggi));
    }

    [Fact]
    public void MesiSopralluoghi_Distribuiti()
    {
        Assert.Equal(new int?[] { 3, 9 }, ProgrammaAttivita.MesiSopralluoghi(2, 3));
        Assert.Equal(new int?[] { 11, 3, 7 }, ProgrammaAttivita.MesiSopralluoghi(3, 11));
        Assert.Equal(new int?[] { null, null }, ProgrammaAttivita.MesiSopralluoghi(2, null));
        Assert.Empty(ProgrammaAttivita.MesiSopralluoghi(0, 3));
    }

    [Fact]
    public void DaCreare_SoloQuelloCheManca_RiunioneEProvaSoloSeInContratto()
    {
        var imp = new ImpostazioniServizio(2, Riunione: true, ProvaEvacuazione: false);
        var nuove = ProgrammaAttivita.DaCreare(imp, Array.Empty<AttivitaEsistente>(), 4);
        Assert.Equal(3, nuove.Count);
        Assert.Equal(2, nuove.Count(n => n.Tipo == TipoAttivita.Sopralluogo));
        Assert.Contains(nuove, n => n.Tipo == TipoAttivita.RiunionePeriodica && n.Mese == 4);
        Assert.DoesNotContain(nuove, n => n.Tipo == TipoAttivita.ProvaEvacuazione);

        // rilanciato: non crea doppioni; un'attività annullata conta come presente
        var esistenti = new[]
        {
            new AttivitaEsistente(TipoAttivita.Sopralluogo, StatoAttivita.Svolta, 4),
            new AttivitaEsistente(TipoAttivita.Sopralluogo, StatoAttivita.Annullata, 10),
            new AttivitaEsistente(TipoAttivita.RiunionePeriodica, StatoAttivita.DaFare, 4)
        };
        Assert.Empty(ProgrammaAttivita.DaCreare(imp, esistenti, 4));
        // un sopralluogo in più nel contratto: ne crea uno solo, con il terzo mese
        var tre = ProgrammaAttivita.DaCreare(imp with { Sopralluoghi = 3 }, esistenti, 4);
        Assert.Equal(TipoAttivita.Sopralluogo, Assert.Single(tre).Tipo);
        Assert.Equal(12, tre[0].Mese);
    }

    [Fact]
    public void DaCopiare_SenzaAnnullate_SenzaDoppioni()
    {
        var prima = new[]
        {
            new AttivitaEsistente(TipoAttivita.Sopralluogo, StatoAttivita.Svolta, 3),
            new AttivitaEsistente(TipoAttivita.Sopralluogo, StatoAttivita.DaFare, 9),
            new AttivitaEsistente(TipoAttivita.ProvaEvacuazione, StatoAttivita.Annullata, 5),
            new AttivitaEsistente(TipoAttivita.Altro, StatoAttivita.Svolta, 6, "Formazione preposti")
        };
        var tutte = ProgrammaAttivita.DaCopiare(prima, Array.Empty<AttivitaEsistente>());
        Assert.Equal(3, tutte.Count);
        Assert.DoesNotContain(tutte, n => n.Tipo == TipoAttivita.ProvaEvacuazione);
        Assert.Contains(tutte, n => n.Tipo == TipoAttivita.Altro && n.Descrizione == "Formazione preposti");

        var giaUno = ProgrammaAttivita.DaCopiare(prima, new[] { new AttivitaEsistente(TipoAttivita.Sopralluogo, StatoAttivita.DaFare, 2) });
        Assert.Equal(9, giaUno.Single(n => n.Tipo == TipoAttivita.Sopralluogo).Mese);
    }
}
