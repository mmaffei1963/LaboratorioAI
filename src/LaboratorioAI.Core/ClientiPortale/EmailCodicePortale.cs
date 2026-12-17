using System.Net;

namespace LaboratorioAI.Core.ClientiPortale;

/// <summary>
/// Email col codice cliente per il portale clienti Palomar (16/12/2026). Indirizzo del portale e indirizzo per il ripristino
/// arrivano dalle impostazioni (CodicePortale:UrlPortale, CodicePortale:RispondiA). Riga della password sempre uguale: non
/// si può sapere se il cliente l'ha cambiata su Palomar. Mai la password né il numero di partita IVA.
/// 17/12/2026: eccezione decisa da Mirko: se la P.IVA di ArcLab è un segnaposto («99999999999», estera «SM…», con lettere, non di
/// 11 cifre) la riga dice il valore esatto («Password: 99999999999»), perché il cliente non lo potrebbe indovinare.
/// </summary>
public static class EmailCodicePortale
{
    public const string Oggetto = "MARE.A – codice cliente per il portale";

    public static string Testo(string ragioneSociale, string? codiceCliente, string urlPortale, string rispondiA, string? partitaIva = null)
    {
        static string H(string? s) => WebUtility.HtmlEncode(s ?? "");
        var password = PartitaIvaSegnaposto.PasswordDaMostrare(partitaIva) is { } valore
            ? $"<strong>{H(valore)}</strong>"
            : "la partita IVA della vostra azienda";
        return $"""
            <p>Gentile cliente {H(ragioneSociale)},</p>
            <p>ecco come entrare nel portale clienti di MARE.A, dove trovate rapporti di prova e documenti:</p>
            <ul>
              <li>Indirizzo: <a href="{H(urlPortale)}">{H(urlPortale)}</a></li>
              <li>Codice cliente: <strong>{H(codiceCliente)}</strong></li>
              <li>Password: {password}. Se l'avete cambiata e non la ricordate, chiedete il ripristino a
                <a href="mailto:{H(rispondiA)}">{H(rispondiA)}</a>.</li>
            </ul>
            <p>Se non avete chiesto voi questo messaggio, potete ignorarlo.</p>
            <p>MARE.A srl</p>
            """;
    }
}
