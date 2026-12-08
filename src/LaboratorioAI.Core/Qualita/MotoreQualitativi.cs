using System.Globalization;

namespace LaboratorioAI.Core.Qualita;

// Metodi qualitativi (presenza/assenza): sensibilità e specificità dai PT (08/12/2026, decisioni di Mirko; regole delle query
// Access CQQ, CQVP, CQVN, CQFN, CQFP del report CQest, EL 18). Definizione: docs/definizioni/definizione-qualita-pt.md.
// Un metodo è qualitativo se in ArcLab il suo «Tipo metodo» è «qualitativo» (ProvaPt.Qualitativo).

/// <summary>
/// Conteggi di un metodo qualitativo. VP: trovato + atteso = 2; VN: trovato + atteso = 0; FN: z = −4; FP: z = +4
/// (come Access, alla lettera). <see cref="Incoerenti"/>: righe con trovato ≠ atteso ma z = 0, non contate (nota sotto il riquadro).
/// </summary>
public sealed record ContiQualitativo(int Vp, int Fn, int Vn, int Fp, IReadOnlyList<ProvaPt> Incoerenti)
{
    /// <summary>Sensibilità in %: VP / (VP + FN) × 100; null se il denominatore è 0 («n.d.»).</summary>
    public double? Sensibilita => Vp + Fn == 0 ? null : 100.0 * Vp / (Vp + Fn);
    /// <summary>Specificità in %: VN / (VN + FP) × 100; null se il denominatore è 0 («n.d.»).</summary>
    public double? Specificita => Vn + Fp == 0 ? null : 100.0 * Vn / (Vn + Fp);
    /// <summary>Sensibilità sotto il 100%.</summary>
    public bool SensibilitaBassa => Sensibilita is double s && s < 100 - 1e-9;
    /// <summary>Specificità sotto il 100%.</summary>
    public bool SpecificitaBassa => Specificita is double s && s < 100 - 1e-9;
    /// <summary>Sensibilità o specificità sotto il 100% (evidenziare in rosso; nella matrice dei rischi probabilità almeno 2).</summary>
    public bool Bassa => SensibilitaBassa || SpecificitaBassa;
    /// <summary>Nessuna prova contata.</summary>
    public bool Vuoto => Vp + Fn + Vn + Fp == 0;
    /// <summary>«S 100% / Sp 100%» (con «n.d.»).</summary>
    public string Breve => $"S {MotoreQualitativi.Percento(Sensibilita)} / Sp {MotoreQualitativi.Percento(Specificita)}";
}

public static class MotoreQualitativi
{
    private static readonly CultureInfo It = CultureInfo.GetCultureInfo("it-IT");

    /// <summary>Conta VP, FN, VN, FP sulle prove date (già filtrate per periodo, tipo, operatore).</summary>
    public static ContiQualitativo Calcola(IEnumerable<ProvaPt> prove)
    {
        int vp = 0, fn = 0, vn = 0, fp = 0;
        var incoerenti = new List<ProvaPt>();
        foreach (var p in prove)
        {
            if (p.Trovato is double t && p.Atteso is double a)
            {
                if (Math.Abs(t + a - 2) < 1e-9) vp++;
                else if (Math.Abs(t + a) < 1e-9) vn++;
                if (Math.Abs(t - a) > 1e-9 && p.Z is double z0 && Math.Abs(z0) < 1e-9) incoerenti.Add(p);
            }
            if (p.Z is double z)
            {
                if (Math.Abs(z + 4) < 1e-9) fn++;
                else if (Math.Abs(z - 4) < 1e-9) fp++;
            }
        }
        return new ContiQualitativo(vp, fn, vn, fp, incoerenti.OrderBy(p => p.Data).ToList());
    }

    /// <summary>Percentuale senza decimali inutili («100%», «97,4%»), «n.d.» se non calcolabile.</summary>
    public static string Percento(double? v) => v is double x ? x.ToString("0.#", It) + "%" : "n.d.";

    /// <summary>
    /// Testo per il dettaglio della matrice dei rischi: conteggi, S e Sp; con «n.d.» lo dice esplicitamente.
    /// <paramref name="dove"/>: «nei circuiti esterni del periodo», «tra i campioni contaminati del periodo».
    /// </summary>
    public static string TestoMatrice(ContiQualitativo c, string dove)
    {
        var s = $"Metodo qualitativo: VP {c.Vp}, FN {c.Fn}, VN {c.Vn}, FP {c.Fp}; sensibilità {Percento(c.Sensibilita)}, specificità {Percento(c.Specificita)}.";
        if (c.Sensibilita is null) s += $" Nessun campione positivo {dove}: sensibilità non valutabile.";
        if (c.Specificita is null) s += $" Nessun campione negativo {dove}: specificità non valutabile.";
        if (c.Bassa) s += " Sensibilità o specificità sotto il 100%: probabilità almeno 2.";
        return s;
    }
}
