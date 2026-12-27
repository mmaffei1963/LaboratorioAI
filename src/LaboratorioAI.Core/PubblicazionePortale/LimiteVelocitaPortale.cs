namespace LaboratorioAI.Core.PubblicazionePortale;

/// <summary>Gruppo di richieste del portale per il limite di velocità (27/12/2026, tappa 1 della sicurezza del portale).</summary>
public enum CategoriaRichiestaPortale
{
    /// <summary>Non conta (controllo di stato del sito).</summary>
    Esclusa,
    /// <summary>Pagine e API: conta solo nel limite generale.</summary>
    Generale,
    /// <summary>Accesso, codici, password, /Firma, /Indica, rientro Microsoft: limite stretto, in più del generale.</summary>
    Accesso,
    /// <summary>Scarichi di PDF ed Excel: limite proprio, in più del generale.</summary>
    Scarico
}

/// <summary>
/// Regola pura che assegna una richiesta del portale al suo gruppo, in base al percorso. I limiti (richieste al minuto per
/// indirizzo IP) sono in OpzioniPortale; il limitatore è quello di ASP.NET Core (Program.cs del portale).
/// </summary>
public static class LimiteVelocitaPortale
{
    private static readonly string[] PrefissiAccesso =
        { "/api/accesso/entra", "/api/accesso/verifica", "/api/password/", "/firma/", "/indica/", "/operatore/" };

    public static CategoriaRichiestaPortale Categoria(string? percorso, string? metodo = "GET")
    {
        var p = (percorso ?? "").Trim().ToLowerInvariant();
        if (p is "/stato" or "/stato/") return CategoriaRichiestaPortale.Esclusa;
        if (PrefissiAccesso.Any(x => p.StartsWith(x, StringComparison.Ordinal) || p + "/" == x)) return CategoriaRichiestaPortale.Accesso;
        if (p.StartsWith("/api/", StringComparison.Ordinal)
            && (p.EndsWith("/pdf", StringComparison.Ordinal) || p.EndsWith("/file", StringComparison.Ordinal) || p.EndsWith("/esporta", StringComparison.Ordinal)))
            return CategoriaRichiestaPortale.Scarico;
        return CategoriaRichiestaPortale.Generale;
    }
}
