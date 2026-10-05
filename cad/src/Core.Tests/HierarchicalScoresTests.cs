using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>PLAN_SCORES_JERARQUICOS J1 (90ª): clasificación por eje y veredicto jerárquico.</summary>
internal static class HierarchicalScoresTests
{
    public static void Run()
    {
        ClasificacionPorEje();
        VeredictoJerarquico();
        Console.WriteLine("Pruebas del desglose jerárquico de scores (J1): OK");
    }

    private static void ClasificacionPorEje()
    {
        var casos = new (string Category, QualityAxis Expected)[]
        {
            ("duplicados", QualityAxis.Normative),
            ("redundancia", QualityAxis.Normative),
            ("consistencia-geometrica", QualityAxis.Normative),
            ("fuera-de-hoja", QualityAxis.Normative),
            ("cobertura", QualityAxis.Manufacturing),
            ("cobertura-union", QualityAxis.Manufacturing),
            ("acotacion-general", QualityAxis.Manufacturing),
            ("fun-rosca", QualityAxis.Manufacturing),
            ("sem-funcional-omitida", QualityAxis.Manufacturing),
            ("solape", QualityAxis.Layout),
            ("cruce-linea", QualityAxis.Layout),
            ("invade-vista", QualityAxis.Layout),
            ("pro-alineacion", QualityAxis.Layout),
            ("categoria-futura-desconocida", QualityAxis.Layout), // lo desconocido jamás filtra
        };
        foreach (var (category, expected) in casos)
            if (HierarchicalScoreEngine.ClassifyCategory(category) != expected)
                throw new Exception($"'{category}' debía clasificar como {expected}.");
    }

    private static void VeredictoJerarquico()
    {
        // Violación normativa → DESCARTAR, aunque el resto esté limpio (la normativa no compite).
        var conViolacion = new QualityReport { DrawingName = "p1" };
        conViolacion.AddError("duplicados", "cota duplicada");
        conViolacion.AddWarning("solape", "solape leve");
        var b1 = HierarchicalScoreEngine.Build(conViolacion);
        if (!b1.Verdict.StartsWith("DESCARTAR") || b1.NormativeViolations.Count != 1)
            throw new Exception($"Con violación normativa debía descartar: {b1.Verdict}");
        if (b1.LayoutIssues.Count != 1)
            throw new Exception("El solape debía quedar en el eje de layout.");

        // Sin normativa pero con hueco de fabricación → PENALIZAR.
        var fabricacion = new QualityReport { DrawingName = "p2" };
        fabricacion.AddError("cobertura", "agujero sin cota", 0.5);
        var b2 = HierarchicalScoreEngine.Build(fabricacion);
        if (!b2.Verdict.StartsWith("PENALIZAR"))
            throw new Exception($"Con hueco de fabricación debía penalizar: {b2.Verdict}");

        // Solo layout → VÁLIDO (el eje delineante elige entre válidos).
        var limpio = new QualityReport { DrawingName = "p3" };
        limpio.AddWarning("cruce-linea", "cruce");
        limpio.AddInfo("cobertura", "estadística informativa"); // Info JAMÁS es incidencia
        var b3 = HierarchicalScoreEngine.Build(limpio);
        if (!b3.Verdict.StartsWith("VÁLIDO") || b3.ManufacturingIssues.Count != 0)
            throw new Exception($"Solo layout debía ser válido (Info no cuenta): {b3.Verdict}");
    }
}
