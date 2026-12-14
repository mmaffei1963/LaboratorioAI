using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LaboratorioAI.Core.TitoliCliente;

// Istruzioni e lettura delle risposte dell'AI per glossario e titoli (10/12/2026, analisi-titoli-cliente-controlli.md §4.2).
// L'AI dei titoli NON riceve il titolo ArcLab né i nomi dei laboratori: solo matrice, parametri (nomi del glossario) e regole.
// Il titolo lo compone sempre il codice (RegoleTitoliCliente.Componi) e lo verificano i controlli automatici.

/// <summary>Parametro da proporre nel glossario.</summary>
public sealed record ParametroDaProporre(int IdParametro, string NomeArcLab, string? TipoArcLab, IReadOnlyList<string> Acronimi, IReadOnlyList<string> Denominazioni);

public sealed record MatriceDaProporre(int IdMatrice, string NomeArcLab);

public sealed class PropostaParametroAi
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("nome")] public string? Nome { get; set; }
    [JsonPropertyName("categoria")] public int Categoria { get; set; }
    [JsonPropertyName("priorita")] public int Priorita { get; set; }
}

public sealed class PropostaMatriceAi
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("nome")] public string? Nome { get; set; }
}

public sealed class SceltaTitoloAi
{
    [JsonPropertyName("tipo")] public string? Tipo { get; set; }
    [JsonPropertyName("parametri")] public List<int>? Parametri { get; set; }
}

public static class IstruzioniAiTitoli
{
    public const int ParametriPerRichiesta = 40;
    public const int MatriciPerRichiesta = 60;
    public const int LunghezzaNomeParametro = 60;
    public const int LunghezzaNomeMatrice = 40;

    public const string SistemaGlossarioParametri = """
        Lavori per un laboratorio di analisi italiano accreditato (alimenti, acque, superfici, aria).
        Per ogni PARAMETRO del gestionale proponi il nome da mostrare al CLIENTE nel titolo di un'offerta.

        Regole per "nome":
        - italiano chiaro, il più breve possibile (di solito 1-4 parole, mai oltre 60 caratteri);
        - minuscolo per i nomi comuni (enterococchi, coliformi, carica batterica a 30 °C, muffe, lieviti, nitrati, cloro libero,
          attività dell'acqua, umidità, mercurio); maiuscola SOLO per i nomi scientifici di genere e specie (E. coli, Salmonella,
          Listeria monocytogenes, Pseudomonas, Legionella, Staphylococcus aureus, Clostridium perfringens);
        - Escherichia coli si scrive "E. coli"; le temperature come "a 22 °C";
        - le sigle si tengono solo se sono il nome comune del parametro (pH, COD, BOD5); mai sigle interne (CBT, EB, SF, ENC, C22…);
        - niente prefissi o dettagli di metodo: togli "(Acqua)", "U.C.", "unità campionaria", "in 100 ml", "conta", "ricerca",
          "determinazione", unità di misura, norme, nomi di laboratori, "accreditato";
        - nomi uguali per parametri uguali.

        "categoria" (numero):
        0 = non va nel titolo (preparativa, prelievo, trasporto, spese, prestazioni non analitiche);
        1 = patogeni e ricerche (Salmonella, Listeria monocytogenes, Legionella, E. coli STEC, Campylobacter, Vibrio,
            norovirus; Pseudomonas e Staphylococcus aureus);
        2 = indicatori di contaminazione fecale (E. coli, enterococchi, coliformi, Clostridium perfringens);
        3 = altri microbiologici (cariche batteriche, enterobatteri, lieviti, muffe, stafilococchi coagulasi positivi, Bacillus cereus);
        4 = chimici di sicurezza (metalli, nitriti, nitrati, allergeni, istamina, micotossine, fitofarmaci, IPA, migrazione da imballaggi);
        5 = chimico-fisici di processo o composizione (pH, attività dell'acqua, umidità, cloro, COD, BOD5, solidi sospesi, grassi,
            proteine, valori nutrizionali, ammonio, conducibilità, durezza);
        6 = organolettici e di aspetto (colore, odore, sapore, torbidità, materiali grossolani).

        "priorita" (numero da 10 a 200): più basso = più importante per il cliente dentro la stessa categoria
        (es. Salmonella 10, Listeria monocytogenes 20, E. coli 10, enterococchi 20, coliformi 30).

        Rispondi SOLO con un array JSON, senza altro testo:
        [ { "id": numero, "nome": "…", "categoria": numero, "priorita": numero } ]
        """;

    public const string SistemaGlossarioMatrici = """
        Lavori per un laboratorio di analisi italiano. Per ogni MATRICE del gestionale proponi il nome BREVE da mostrare al
        cliente all'inizio del titolo di un'offerta («Matrice – Tipo di analisi (parametri)»): il titolo deve stare in 80
        caratteri, quindi la matrice deve essere corta (di solito 1-3 parole, mai oltre 25 caratteri).
        Esempi: "acqua destinata al consumo umano" → "Acqua potabile"; "acqua di piscina in vasca" → "Acqua di piscina";
        "contaminazione microbica su superfici" → "Superfici"; "insaccati e salumi crudi stagionati" → "Salumi stagionati";
        "prodotto di gastronomia" → "Gastronomia".
        Maiuscola iniziale, poi minuscolo. Mai nomi di clienti, enti, laboratori o norme.

        Rispondi SOLO con un array JSON, senza altro testo:
        [ { "id": numero, "nome": "…" } ]
        """;

    public const string SistemaTitoli = """
        Lavori per un laboratorio di analisi italiano. Ricevi i dati di un CONTROLLO (un pacchetto di analisi) già preparati:
        matrice, tipo di analisi predefinito e parametri con il loro nome per il cliente, in ordine di importanza.
        Il titolo per il cliente avrà la forma «Matrice – Tipo di analisi (parametro, parametro e altri N)» e lo compone il
        programma: tu scegli solo il TIPO e QUALI parametri citare.

        "tipo":
        - se "misto" è true deve essere esattamente "Microbiologica e chimica";
        - altrimenti "Microbiologica", "Chimica" o "Chimico-fisica"; oppure il nome di un gruppo riconoscibile quando TUTTI i
          parametri ne fanno parte (es. "Allergeni", "Metalli", "Valori nutrizionali", "Migrazione da imballaggi");
        - maiuscola iniziale, al massimo 30 caratteri, mai parole vaghe o che sembrano promesse ("completo", "routine",
          "di legge", "conforme", "standard"), mai nomi di profili, enti, clienti, laboratori o norme.
        "parametri": da 1 a 4 id dei parametri da citare, nell'ordine in cui vanno nel titolo: i più significativi per il cliente;
        di norma tieni l'ordine ricevuto. Se "misto" è true cita almeno un parametro microbiologico (categoria 1-3) e uno
        chimico (categoria 4-6).

        Rispondi SOLO con un oggetto JSON, senza altro testo: { "tipo": "…", "parametri": [id, id] }
        """;

    public static string MessaggioParametri(IEnumerable<ParametroDaProporre> parametri)
    {
        var sb = new StringBuilder("PARAMETRI (id | nome nel gestionale | tipo | sigle | esempi di nome della prova):\n");
        foreach (var p in parametri)
            sb.Append(p.IdParametro).Append(" | ").Append(p.NomeArcLab).Append(" | ").Append(p.TipoArcLab ?? "")
              .Append(" | ").Append(string.Join(", ", p.Acronimi.Take(4)))
              .Append(" | ").Append(string.Join(" ; ", p.Denominazioni.Take(3))).Append('\n');
        return sb.ToString();
    }

    public static string MessaggioMatrici(IEnumerable<MatriceDaProporre> matrici)
    {
        var sb = new StringBuilder("MATRICI (id | nome nel gestionale):\n");
        foreach (var m in matrici) sb.Append(m.IdMatrice).Append(" | ").Append(m.NomeArcLab).Append('\n');
        return sb.ToString();
    }

    private static readonly JsonSerializerOptions Scrittura = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string MessaggioTitolo(PreparazioneTitolo p) => JsonSerializer.Serialize(new
    {
        matrice = p.Matrice,
        tipoPredefinito = p.TipoPredefinito,
        misto = p.Misto,
        unitaCampionarie = p.UnitaCampionarie,
        parametri = p.Parametri.Select(x => new { id = x.IdParametro, nome = x.Nome, categoria = (int)x.Categoria, limiteDiLegge = x.LimiteDiLegge })
    }, Scrittura);

    private static readonly JsonSerializerOptions Lettura = new() { PropertyNameCaseInsensitive = true, AllowTrailingCommas = true, NumberHandling = JsonNumberHandling.AllowReadingFromString };

    /// <summary>
    /// Legge l'array JSON della risposta. 14/12/2026: se la risposta è tagliata (limite di token raggiunto) o un elemento è
    /// rovinato, salva comunque gli oggetti completi uno per uno, invece di buttare tutta la risposta.
    /// </summary>
    public static List<T> LeggiElenco<T>(string testo)
    {
        var i = testo.IndexOf('['); var f = testo.LastIndexOf(']');
        if (i >= 0 && f > i)
            try { return JsonSerializer.Deserialize<List<T>>(testo[i..(f + 1)], Lettura) ?? []; }
            catch (JsonException) { /* ripiego qui sotto */ }
        var elenco = new List<T>();
        foreach (System.Text.RegularExpressions.Match m in OggettoSemplice.Matches(i >= 0 ? testo[i..] : testo))
            try { if (JsonSerializer.Deserialize<T>(m.Value, Lettura) is { } x) elenco.Add(x); }
            catch (JsonException) { /* oggetto rovinato: saltato */ }
        return elenco;
    }

    // Un oggetto JSON piatto { … } senza oggetti o array dentro (le voci del glossario sono così).
    private static readonly System.Text.RegularExpressions.Regex OggettoSemplice = new(@"\{[^{}\[\]]*\}");

    public static SceltaTitoloAi? LeggiScelta(string testo)
    {
        var i = testo.IndexOf('{'); var f = testo.LastIndexOf('}');
        if (i < 0 || f <= i) return null;
        try { return JsonSerializer.Deserialize<SceltaTitoloAi>(testo[i..(f + 1)], Lettura); }
        catch (JsonException) { return null; }
    }

    /// <summary>Nome proposto ripulito: spazi, lunghezza; null se vuoto o troppo lungo.</summary>
    public static string? NomePulito(string? nome, int massimo)
    {
        var n = string.Join(' ', (nome ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return n.Length == 0 || n.Length > massimo ? null : n;
    }

    /// <summary>Stima dei token di un testo italiano (circa 3,5 caratteri per token): solo per il costo stimato.</summary>
    public static int StimaToken(string testo) => (int)Math.Ceiling(testo.Length / 3.5);

    /// <summary>Costo in dollari: prezzi per milione di token, sconto dell'invio a lotti (0,5 = metà prezzo).</summary>
    public static decimal Costo(long tokenIngresso, long tokenUscita, decimal prezzoIngresso, decimal prezzoUscita, decimal fattoreLotti) =>
        Math.Round((tokenIngresso * prezzoIngresso + tokenUscita * prezzoUscita) / 1_000_000m * fattoreLotti, 4);

    public static string Dollari(decimal d) => "$" + d.ToString("0.00", CultureInfo.InvariantCulture);
}
