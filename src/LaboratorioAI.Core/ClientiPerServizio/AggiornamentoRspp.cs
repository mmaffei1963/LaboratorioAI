using LaboratorioAI.Core.Entita;
using static LaboratorioAI.Core.ClientiPerServizio.AggiornamentoPiscine;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>
/// Aggiornamento una tantum degli abbinamenti per la macrocategoria «RSPP esterno» (21/12/2026, richiesta di Laura e Selene
/// approvata da Mirko: si fa alla pubblicazione, con audit prima/dopo, come Piscine). Stesse regole di
/// <see cref="AggiornamentoPiscine"/>: si cambiano solo le righe ancora com'erano nei valori iniziali, si aggiungono solo
/// quelle che mancano, nessuna cancellazione.
/// <list type="bullet">
/// <item>Tipo incarico «93-111» Sicurezza → «93-94» Sicurezza; in più «95» RSPP esterno e «96-111» Sicurezza.</item>
/// <item>Voce AZW RSP → RSPP esterno.</item>
/// <item>Parola «RSPP» → RSPP esterno; in più «responsabile del servizio prevenzione». Le parole di RSPP esterno si guardano
/// dopo quelle di Formazione: «corso RSPP» resta Formazione.</item>
/// </list>
/// </summary>
public static class AggiornamentoRspp
{
    public static readonly IReadOnlyList<Modifica> Modifiche = new Modifica[]
    {
        new(TipiAbbinamento.TipoIncarico, "93-111", null, Macrocategorie.Sicurezza, "93-94", null, Macrocategorie.Sicurezza),
        new(TipiAbbinamento.VoceAzw, "RSP", null, Macrocategorie.Sicurezza, "RSP", null, Macrocategorie.RsppEsterno),
        new(TipiAbbinamento.Parola, "RSPP", null, Macrocategorie.Sicurezza, "RSPP", null, Macrocategorie.RsppEsterno),
    };

    public static readonly IReadOnlyList<Nuova> Nuove = new Nuova[]
    {
        new(TipiAbbinamento.TipoIncarico, "95", null, Macrocategorie.RsppEsterno),
        new(TipiAbbinamento.TipoIncarico, "96-111", null, Macrocategorie.Sicurezza),
        new(TipiAbbinamento.Parola, "responsabile del servizio prevenzione", null, Macrocategorie.RsppEsterno),
    };

    public static Piano Calcola(IReadOnlyList<AbbinamentoMacrocategoria> attuali) => AggiornamentoPiscine.Calcola(attuali, Modifiche, Nuove);
}
