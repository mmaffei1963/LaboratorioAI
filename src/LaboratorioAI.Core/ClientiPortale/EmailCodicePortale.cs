using System.Net;

namespace LaboratorioAI.Core.ClientiPortale;

/// <summary>
/// Email col codice cliente per il portale clienti Palomar (16/12/2026). Indirizzo del portale e indirizzo per il ripristino
/// arrivano dalle impostazioni (CodicePortale:UrlPortale, CodicePortale:RispondiA). Riga della password sempre uguale: non
/// si può sapere se il cliente l'ha cambiata su Palomar. Mai la password né il numero di partita IVA.
/// </summary>
public static class EmailCodicePortale
{
    public const string Oggetto = "MARE.A – codice cliente per il portale";

    public static string Testo(string ragioneSociale, string? codiceCliente, string urlPortale, string rispondiA)
    {
        static string H(string? s) => WebUtility.HtmlEncode(s ?? "");
        return $"""
            <p>Gentile cliente {H(ragioneSociale)},</p>
            <p>ecco come entrare nel portale clienti di MARE.A, dove trovate rapporti di prova e documenti:</p>
            <ul>
              <li>Indirizzo: <a href="{H(urlPortale)}">{H(urlPortale)}</a></li>
              <li>Codice cliente: <strong>{H(codiceCliente)}</strong></li>
              <li>Password: la partita IVA della vostra azienda. Se l'avete cambiata e non la ricordate, chiedete il ripristino a
                <a href="mailto:{H(rispondiA)}">{H(rispondiA)}</a>.</li>
            </ul>
            <p>Se non avete chiesto voi questo messaggio, potete ignorarlo.</p>
            <p>MARE.A srl</p>
            """;
    }
}
