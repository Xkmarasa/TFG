using InventorDrawingAutomation.Core.Dimensioning;

namespace InventorDrawingAutomation.Core.Drafting;

/// <summary>Coincidencia de un aspecto de layout (0-100 %).</summary>
public sealed record LayoutAspectMatch(string Aspect, double CoincidencePct);

/// <summary>Resultado de la Layout Similarity: coincidencia global + por aspecto.</summary>
public sealed record LayoutComparison(double OverallPct, IReadOnlyList<LayoutAspectMatch> Aspects)
{
    public string ToText() =>
        $"layout {OverallPct:0}% — " + string.Join(" · ", Aspects.Select(a => $"{a.Aspect} {a.CoincidencePct:0}%"));
}

/// <summary>
/// LAYOUT SIMILARITY (EVOLUCION_IDES_REMANENTE.md §9 / PENDIENTES V7-I5): el TERCER eje del Behaviour
/// Score — compara el ESTILO de colocación de dos planos desde su ADN de acotación
/// (<see cref="DimensioningDna"/>): cuántas cadenas, cuánto se encadena, grupos baseline, direcciones
/// H/V y dónde caen los textos respecto a su vista. Análogo de layout del
/// <see cref="DecisionComparator"/>/<see cref="DocumentComparator"/>. Todos los aspectos pesan igual
/// (D7). Puro y determinista.
/// </summary>
public static class LayoutComparator
{
    public static LayoutComparison Compare(DimensioningDna reference, DimensioningDna actual)
    {
        static double PctMatch(double r, double a) => Math.Max(0, 100 - Math.Abs(a - r));
        static double CountMatch(double r, double a) =>
            100 * (1 - Math.Abs(a - r) / Math.Max(Math.Max(Math.Abs(r), Math.Abs(a)), 1));

        var aspects = new List<LayoutAspectMatch>
        {
            new("cadenas", CountMatch(reference.ChainCount, actual.ChainCount)),
            new("encadenado", PctMatch(reference.ChainedLinearPct, actual.ChainedLinearPct)),
            new("baseline", CountMatch(reference.BaselineGroupCount, actual.BaselineGroupCount)),
            new("direccion", (PctMatch(reference.HorizontalPct, actual.HorizontalPct) +
                              PctMatch(reference.VerticalPct, actual.VerticalPct)) / 2),
            new("posicion_texto", (PctMatch(reference.BelowViewPct, actual.BelowViewPct) +
                                   PctMatch(reference.RightOfViewPct, actual.RightOfViewPct)) / 2),
            new("radiales", PctMatch(reference.RadialsRightPct, actual.RadialsRightPct)),
        };

        return new LayoutComparison(aspects.Average(a => a.CoincidencePct), aspects);
    }
}
