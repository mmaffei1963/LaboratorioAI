namespace LaboratorioAI.Core.Offerte;

/// <summary>
/// 11/12/2026 (Mirko): numeri ACCREDIA vecchi (prima della rinumerazione 2025) dei laboratori esterni. Fino al
/// 10/12/2026 erano scritti in fondo al nome in ArcLab («EPTA NORD Srl n 0282»); Mirko li ha tolti dai nomi, ma possono
/// essere ancora nei titoli e nei metodi dei controlli. La pulizia dei documenti per il cliente li toglie insieme al
/// numero attuale della colonna <c>LabEsterno.NumeroAccredia</c>. Chiave: IdLabEsterno di ArcLab.
/// Il numero ACCREDIA dei laboratori esterni non deve mai comparire nei documenti per il cliente.
/// </summary>
public static class NumeriAccreditamentoStorici
{
    public static readonly IReadOnlyDictionary<int, string[]> PerLaboratorio = new Dictionary<int, string[]>
    {
        [128267681] = ["1488"],     // Agribiosearch
        [1548178828] = ["0548"],    // ALS Italia
        [-914812082] = ["0271"],    // ARPAM
        [1679306732] = ["0737"],    // BioAgriFood
        [-867474552] = ["0472"],    // Centro Ricerche Marine
        [1107789459] = ["0051"],    // Chelab
        [1403269539] = ["0282"],    // EPTA NORD
        [1592551070] = ["0773"],    // Genesi
        [1028307649] = ["0181"],    // Gruppo C.S.A.
        [-164473245] = ["0155"],    // IZS delle Venezie
        [1596617663] = ["0217"],    // IZS dell'Umbria e delle Marche
        [1674573663] = ["1619"],    // Protex Italia
        [1679914391] = ["1619"],    // Protex Italia (voce doppia, non attiva)
        [1479734752] = ["0548"],    // Synlab Toscana
        [-1792263698] = ["0447"],   // WHITE LAB - L.A.V.
        [1679914392] = ["0183L"],   // WHITE LAB S.r.l.
    };

    public static IEnumerable<string> Di(int idLabEsterno) =>
        PerLaboratorio.TryGetValue(idLabEsterno, out var n) ? n : [];
}
