using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>
/// Aggiornamento una tantum degli abbinamenti per la macrocategoria «Piscine» (19/12/2026, approvato da Mirko: si fa alla
/// pubblicazione, con audit prima/dopo). Motore puro: dagli abbinamenti attuali ricava le modifiche da fare.
/// <list type="bullet">
/// <item>Si modifica una riga solo se è ancora com'era nei valori iniziali (nessuno l'ha cambiata dalla pagina).</item>
/// <item>Si aggiunge una riga solo se non ce n'è già una attiva uguale (tipo, valore, parole).</item>
/// <item>Le righe cambiate a mano si lasciano stare e si segnalano nel riepilogo.</item>
/// </list>
/// </summary>
public static class AggiornamentoPiscine
{
    /// <summary>Riga esistente da cambiare: com'era nei valori iniziali → come deve diventare.</summary>
    public sealed record Modifica(string Tipo, string Valore, string? Parole, string Macro, string NuovoValore, string? NuoveParole, string NuovaMacro);

    /// <summary>Riga nuova da aggiungere.</summary>
    public sealed record Nuova(string Tipo, string Valore, string? Parole, string Macro);

    public static readonly IReadOnlyList<Modifica> Modifiche = new Modifica[]
    {
        new(TipiAbbinamento.TipoIncarico, "115-117", null, Macrocategorie.Legionella, "115-116", null, Macrocategorie.Legionella),
        new(TipiAbbinamento.VoceAzw, "MAP", null, Macrocategorie.Legionella, "MAP", null, Macrocategorie.Piscine),
        new(TipiAbbinamento.VoceAzw, "AT", "legionell;piscin", Macrocategorie.Legionella, "AT", "legionell", Macrocategorie.Legionella),
        new(TipiAbbinamento.VoceAzw, "ATR", "legionell;piscin", Macrocategorie.Legionella, "ATR", "legionell", Macrocategorie.Legionella),
        new(TipiAbbinamento.Parola, "piscin", null, Macrocategorie.Legionella, "piscin", null, Macrocategorie.Piscine),
    };

    public static readonly IReadOnlyList<Nuova> Nuove = new Nuova[]
    {
        new(TipiAbbinamento.TipoIncarico, "117", null, Macrocategorie.Piscine),
        new(TipiAbbinamento.VoceAzw, "AT", "piscin", Macrocategorie.Piscine),
        new(TipiAbbinamento.VoceAzw, "ATR", "piscin", Macrocategorie.Piscine),
        new(TipiAbbinamento.VoceAzw, "HAC", "piscin", Macrocategorie.Piscine),
    };

    /// <summary>Esito del piano: righe da cambiare (con la modifica), righe da aggiungere, modifiche non fatte e perché.</summary>
    public sealed record Piano(
        IReadOnlyList<(AbbinamentoMacrocategoria Riga, Modifica Modifica)> DaCambiare,
        IReadOnlyList<Nuova> DaAggiungere,
        IReadOnlyList<string> NonFatte);

    private static bool Uguale(string? a, string? b) =>
        string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    public static Piano Calcola(IReadOnlyList<AbbinamentoMacrocategoria> attuali) => Calcola(attuali, Modifiche, Nuove);

    /// <summary>21/12/2026: stesso piano con altre modifiche e righe nuove (usato anche per «RSPP esterno»).</summary>
    public static Piano Calcola(IReadOnlyList<AbbinamentoMacrocategoria> attuali, IReadOnlyList<Modifica> modifiche, IReadOnlyList<Nuova> nuoveRighe)
    {
        var cambiare = new List<(AbbinamentoMacrocategoria, Modifica)>();
        var nonFatte = new List<string>();
        foreach (var m in modifiche)
        {
            var riga = attuali.FirstOrDefault(a => a.Attivo && Uguale(a.Tipo, m.Tipo) && Uguale(a.Valore, m.Valore)
                                                   && Uguale(a.ParoleDescrizione, m.Parole) && Uguale(a.Macrocategoria, m.Macro));
            if (riga is not null) { cambiare.Add((riga, m)); continue; }
            var giaFatta = attuali.Any(a => a.Attivo && Uguale(a.Tipo, m.Tipo) && Uguale(a.Valore, m.NuovoValore)
                                            && Uguale(a.ParoleDescrizione, m.NuoveParole) && Uguale(a.Macrocategoria, m.NuovaMacro));
            if (!giaFatta)
                nonFatte.Add($"{m.Tipo} «{m.Valore}»{(m.Parole is null ? "" : $" con «{m.Parole}»")} → {m.Macro}: non trovata come nei valori iniziali (cambiata a mano?), da controllare nella scheda «Abbinamenti ai servizi»");
        }
        var aggiungere = nuoveRighe.Where(n => !attuali.Any(a => a.Attivo && Uguale(a.Tipo, n.Tipo) && Uguale(a.Valore, n.Valore)
                                                            && Uguale(a.ParoleDescrizione, n.Parole))).ToList();
        return new Piano(cambiare, aggiungere, nonFatte);
    }
}
