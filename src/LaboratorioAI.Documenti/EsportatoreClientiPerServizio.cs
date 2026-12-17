using ClosedXML.Excel;

namespace LaboratorioAI.Documenti;

/// <summary>Una riga dell'Excel «Clienti per servizio»: un cliente e una macrocategoria (16/12/2026).</summary>
// 17/12/2026: colonna «C.F.» accanto alla P.IVA (associazioni e A.S.D. senza P.IVA, in ArcLab «99999999999»).
public sealed record RigaExcelClientiPerServizio(string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? CodiceFiscale, string Macrocategoria,
    string Esecutori, string? Responsabile, DateTime? UltimaFattura, DateTime? UltimaAttivitaArcLab, string? Incongruenza,
    string? Macrosettore, string? Settore, string? AltriMacrosettori, string Sedi, string Contatti, string Email);

/// <summary>
/// Esporta in Excel l'elenco filtrato della pagina «Clienti per servizio» (docs/definizioni/definizione-clienti-per-servizio.md §5):
/// una riga per cliente e macrocategoria, con la colonna «Email da usare» (senza doppioni e senza PEC).
/// </summary>
public interface IEsportatoreClientiPerServizio
{
    byte[] Genera(IReadOnlyList<RigaExcelClientiPerServizio> righe, string descrizioneFiltri);
    string NomeFile();
}

public sealed class EsportatoreClientiPerServizio : IEsportatoreClientiPerServizio
{
    public string NomeFile() => $"ClientiPerServizio_{DateTime.Now:yyyyMMdd}.xlsx";

    public byte[] Genera(IReadOnlyList<RigaExcelClientiPerServizio> righe, string descrizioneFiltri)
    {
        using var cartella = new XLWorkbook();
        var f = cartella.Worksheets.Add("Clienti per servizio");
        string[] h = { "Codice AZW", "Ragione sociale", "P.IVA", "C.F.", "Servizio", "Chi esegue il lavoro", "Responsabile del cliente",
            "Ultima fattura", "Ultima attività ArcLab", "Da controllare", "Macrosettore", "Settore", "Altri macrosettori",
            "Sedi attive", "Contatti", "Email da usare" };
        var riga = StileFoglio.Titolo(f, "Clienti per servizio", $"{descrizioneFiltri} Estratto il {DateTime.Now:dd/MM/yyyy HH:mm}.", h.Length);
        for (var i = 0; i < h.Length; i++) f.Cell(riga, i + 1).Value = h[i];
        StileFoglio.Intestazione(f, riga, h.Length, StileFoglio.Rosso);
        var prima = riga + 1;
        foreach (var r in righe)
        {
            riga++;
            f.Cell(riga, 1).Value = r.CodiceCliente ?? "";
            f.Cell(riga, 2).Value = r.RagioneSociale;
            f.Cell(riga, 3).Value = r.PartitaIva ?? "";
            f.Cell(riga, 4).Value = r.CodiceFiscale ?? "";
            f.Cell(riga, 5).Value = r.Macrocategoria;
            f.Cell(riga, 6).Value = r.Esecutori;
            f.Cell(riga, 7).Value = r.Responsabile ?? "";
            if (r.UltimaFattura is DateTime uf) { f.Cell(riga, 8).Value = uf; f.Cell(riga, 8).Style.DateFormat.Format = "dd/mm/yyyy"; }
            if (r.UltimaAttivitaArcLab is DateTime ua) { f.Cell(riga, 9).Value = ua; f.Cell(riga, 9).Style.DateFormat.Format = "dd/mm/yyyy"; }
            f.Cell(riga, 10).Value = r.Incongruenza ?? "";
            f.Cell(riga, 11).Value = r.Macrosettore ?? "";
            f.Cell(riga, 12).Value = r.Settore ?? "";
            f.Cell(riga, 13).Value = r.AltriMacrosettori ?? "";
            f.Cell(riga, 14).Value = r.Sedi;
            f.Cell(riga, 15).Value = r.Contatti;
            f.Cell(riga, 16).Value = r.Email;
        }
        if (riga >= prima)
        {
            StileFoglio.Rifinisci(f, prima, riga, h.Length);
            f.Range(prima, 14, riga, 15).Style.Alignment.WrapText = true;
        }
        f.Column(2).Width = 40; f.Column(3).Width = 14; f.Column(4).Width = 18; f.Column(6).Width = 30; f.Column(14).Width = 50; f.Column(15).Width = 45; f.Column(16).Width = 40;
        using var ms = new MemoryStream();
        cartella.SaveAs(ms);
        return ms.ToArray();
    }
}
