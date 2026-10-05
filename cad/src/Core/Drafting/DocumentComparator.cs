namespace InventorDrawingAutomation.Core.Drafting;

/// <summary>Coincidencia de un aspecto del documento (0-100 %).</summary>
public sealed record DocumentAspectMatch(string Aspect, double CoincidencePct);

/// <summary>Resultado de la Document Similarity: coincidencia global + por aspecto.</summary>
public sealed record DocumentComparison(double OverallPct, IReadOnlyList<DocumentAspectMatch> Aspects)
{
    public string ToText() =>
        $"documento {OverallPct:0}% — " + string.Join(" · ", Aspects.Select(a => $"{a.Aspect} {a.CoincidencePct:0}%"));
}

/// <summary>
/// DOCUMENT SIMILARITY (PLAN_ACCION_EVOLUCION_DELINEANTE_VIRTUAL.md Fase 11): compara la
/// ESTRATEGIA DOCUMENTAL de dos planos (nº de vistas, uso de isométrica, escala, ocupación,
/// balance, vista principal) — «la calidad deja de medirse solo por el layout». Todos los
/// aspectos pesan igual (primar exige medida, doctrina D7). Puro y determinista; el análogo de
/// documento del <see cref="DecisionComparator"/>.
/// </summary>
public static class DocumentComparator
{
    public static DocumentComparison Compare(DocumentFingerprint reference, DocumentFingerprint actual)
    {
        static double PctMatch(double r, double a) => Math.Max(0, 100 - Math.Abs(a - r));
        static double CountMatch(double r, double a) =>
            100 * (1 - Math.Abs(a - r) / Math.Max(Math.Max(Math.Abs(r), Math.Abs(a)), 1));
        static double BoolMatch(bool r, bool a) => r == a ? 100 : 0;

        var aspects = new List<DocumentAspectMatch>
        {
            new("vistas", CountMatch(reference.ViewCount, actual.ViewCount)),
            new("isométrica", BoolMatch(reference.HasIsometric, actual.HasIsometric)),
            new("detalles", CountMatch(reference.DetailCount, actual.DetailCount)),
            new("vista_principal", PctMatch(reference.MainViewAreaPct, actual.MainViewAreaPct)),
            new("ocupación", PctMatch(reference.SheetOccupationPct, actual.SheetOccupationPct)),
            new("balance", (PctMatch(reference.HorizontalBalancePct, actual.HorizontalBalancePct) +
                            PctMatch(reference.VerticalBalancePct, actual.VerticalBalancePct)) / 2),
            new("escala", ScaleMatch(reference.ScaleModal, actual.ScaleModal)),
        };

        return new DocumentComparison(aspects.Average(a => a.CoincidencePct), aspects);
    }

    // Escalas: iguales = 100; si no, proporción relativa (1:2 vs 1:5 no es "casi igual").
    private static double ScaleMatch(double r, double a)
    {
        if (r <= 0 || a <= 0) return r == a ? 100 : 0;
        var ratio = Math.Min(r, a) / Math.Max(r, a);
        return 100 * ratio;
    }
}
