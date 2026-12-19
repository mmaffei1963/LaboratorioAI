using ClosedXML.Excel;

namespace LaboratorioAI.Documenti;

/// <summary>Una riga dell'Excel «Clienti per servizio»: un cliente e una macrocategoria (16/12/2026).</summary>
// 17/12/2026: colonna «C.F.» accanto alla P.IVA (associazioni e A.S.D. senza P.IVA, in ArcLab «99999999999»).
public sealed record RigaExcelClientiPerServizio(string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? CodiceFiscale, string Macrocategoria,
    string Esecutori, string? Responsabile, DateTime? UltimaFattura, DateTime? UltimaAttivitaArcLab, string? Incongruenza,
    string? Macrosettore, string? Settore, string? AltriMacrosettori, string Sedi, string Contatti, string Email);

/// <summary>19/12/2026: una riga della vista per cliente: una colonna per servizio («consulente – data» oppure «—»).</summary>
public sealed record RigaExcelClientePerServizi(string? CodiceCliente, string RagioneSociale, string? PartitaIva, string? CodiceFiscale, string Comuni,
    string? Responsabile, string? Macrosettore, string? Settore, DateTime? UltimaAttivita, IReadOnlyList<string> Servizi, string Email);

/// <summary>
/// Esporta in Excel l'elenco filtrato della pagina «Clienti per servizio» (docs/definizioni/definizione-clienti-per-servizio.md §5):
/// una riga per cliente e macrocategoria, con la colonna «Email da usare» (senza doppioni e senza PEC).
/// </summary>
public interface IEsportatoreClientiPerServizio
{
    byte[] Genera(IReadOnlyList<RigaExcelClientiPerServizio> righe, string descrizioneFiltri);
    /// <summary>19/12/2026: vista per cliente (una riga per cliente, una colonna per servizio).</summary>
    byte[] GeneraPerCliente(IReadOnlyList<RigaExcelClientePerServizi> righe, IReadOnlyList<string> servizi, string descrizioneFiltri);
    string NomeFile();
}

public sealed class EsportatoreClientiPerServizio : IEsportatoreClientiPerServizio
{
    public string NomeFile() => $"ClientiPerServizio_{DateTime.Now:yyyyMMdd}.xlsx";

    public byte[] Genera(IReadOnlyList<RigaExcelClientiPerServizio> righe, string descrizioneFiltri)
    {
        using var cartella = new XLWorkbook();
        var f = cartella.Worksheets.Add("Clienti per servizio");
        // 19/12/2026: «Chi esegue il lavoro» → «Consulente»; «Responsabile del cliente» → «Responsabile del cliente (zona AZW)».
        string[] h = { "Codice AZW", "Ragione sociale", "P.IVA", "C.F.", "Servizio", "Consulente", "Responsabile del cliente (zona AZW)",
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
            // 19/12/2026: data futura in ArcLab: si scrive come testo con il segno «(data futura)».
            if (r.UltimaAttivitaArcLab is DateTime ua && ua.Date > DateTime.Today) f.Cell(riga, 9).Value = $"{ua:dd/MM/yyyy} (data futura)";
            else if (r.UltimaAttivitaArcLab is DateTime ub) { f.Cell(riga, 9).Value = ub; f.Cell(riga, 9).Style.DateFormat.Format = "dd/mm/yyyy"; }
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

    public byte[] GeneraPerCliente(IReadOnlyList<RigaExcelClientePerServizi> righe, IReadOnlyList<string> servizi, string descrizioneFiltri)
    {
        using var cartella = new XLWorkbook();
        var f = cartella.Worksheets.Add("Clienti e servizi");
        var h = new List<string> { "Codice AZW", "Ragione sociale", "P.IVA", "C.F.", "Comuni", "Responsabile del cliente (zona AZW)",
            "Macrosettore", "Settore", "Ultima attività" };
        var primoServizio = h.Count + 1;
        h.AddRange(servizi);
        h.Add("Email da usare");
        var riga = StileFoglio.Titolo(f, "Clienti per servizio – vista per cliente",
            $"{descrizioneFiltri} In ogni servizio: consulente e data dell'ultima fattura o attività; «—» = servizio assente. Estratto il {DateTime.Now:dd/MM/yyyy HH:mm}.", h.Count);
        for (var i = 0; i < h.Count; i++) f.Cell(riga, i + 1).Value = h[i];
        StileFoglio.Intestazione(f, riga, h.Count, StileFoglio.Rosso);
        var prima = riga + 1;
        foreach (var r in righe)
        {
            riga++;
            f.Cell(riga, 1).Value = r.CodiceCliente ?? "";
            f.Cell(riga, 2).Value = r.RagioneSociale;
            f.Cell(riga, 3).Value = r.PartitaIva ?? "";
            f.Cell(riga, 4).Value = r.CodiceFiscale ?? "";
            f.Cell(riga, 5).Value = r.Comuni;
            f.Cell(riga, 6).Value = r.Responsabile ?? "";
            f.Cell(riga, 7).Value = r.Macrosettore ?? "";
            f.Cell(riga, 8).Value = r.Settore ?? "";
            if (r.UltimaAttivita is DateTime ux && ux.Date > DateTime.Today) f.Cell(riga, 9).Value = $"{ux:dd/MM/yyyy} (data futura)";
            else if (r.UltimaAttivita is DateTime u) { f.Cell(riga, 9).Value = u; f.Cell(riga, 9).Style.DateFormat.Format = "dd/mm/yyyy"; }
            for (var i = 0; i < servizi.Count; i++) f.Cell(riga, primoServizio + i).Value = i < r.Servizi.Count ? r.Servizi[i] : "—";
            f.Cell(riga, h.Count).Value = r.Email;
        }
        if (riga >= prima)
        {
            StileFoglio.Rifinisci(f, prima, riga, h.Count);
            f.Range(prima, primoServizio, riga, primoServizio + servizi.Count - 1).Style.Alignment.WrapText = true;
        }
        f.Column(2).Width = 40; f.Column(5).Width = 22; f.Column(6).Width = 22;
        for (var i = 0; i < servizi.Count; i++) f.Column(primoServizio + i).Width = 24;
        f.Column(h.Count).Width = 40;
        using var ms = new MemoryStream();
        cartella.SaveAs(ms);
        return ms.ToArray();
    }
}
