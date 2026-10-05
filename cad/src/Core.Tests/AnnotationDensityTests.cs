using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

internal static class AnnotationDensityTests
{
    public static void Run()
    {
        RunKnownNumbersCase();
        RunClippingCase();
        RunFullSheetCase();
        RunEmptyCase();
        RunEnrichedEqualsAreaWhenNoLeadersCase();
        RunLeadersAndCrossingsRaiseDensityCase();
    }

    // Hoja 10×10 (área 100), una vista de 50: disponible = 50; anotaciones de área 10 → 0,2.
    private static void RunKnownNumbersCase()
    {
        var sheet = new LayoutBox(0, 10, 0, 10);
        var views = new[] { new LayoutBox(0, 5, 0, 10) };
        var annotations = new[]
        {
            new LayoutBox(6, 8, 0, 2.5), // 5
            new LayoutBox(6, 8, 5, 7.5), // 5
        };

        var density = AnnotationDensity.Compute(annotations, sheet, views);
        if (Math.Abs(density - 0.2) > 1e-9)
            throw new Exception($"Densidad esperada 0,2, obtenida {density:F3}.");
    }

    // Lo que sobresale del borde útil no cuenta: anotación medio fuera aporta media área.
    private static void RunClippingCase()
    {
        var sheet = new LayoutBox(0, 10, 0, 10);
        var annotations = new[] { new LayoutBox(9, 11, 0, 2) }; // 4 de área, 2 dentro

        var density = AnnotationDensity.Compute(annotations, sheet, Array.Empty<LayoutBox>());
        if (Math.Abs(density - 0.02) > 1e-9)
            throw new Exception($"Densidad esperada 0,02 (solo la mitad dentro), obtenida {density:F3}.");
    }

    // Vistas que llenan la hoja: densidad 1 (no hay sitio para nada).
    private static void RunFullSheetCase()
    {
        var sheet = new LayoutBox(0, 10, 0, 10);
        var views = new[] { new LayoutBox(0, 10, 0, 10) };

        var density = AnnotationDensity.Compute(new[] { new LayoutBox(1, 2, 1, 2) }, sheet, views);
        if (density != 1.0)
            throw new Exception($"Con las vistas llenando la hoja la densidad debía ser 1, obtenida {density:F3}.");
    }

    // Sin anotaciones → 0.
    private static void RunEmptyCase()
    {
        var density = AnnotationDensity.Compute(
            Array.Empty<LayoutBox>(), new LayoutBox(0, 10, 0, 10), Array.Empty<LayoutBox>());
        if (density != 0)
            throw new Exception($"Sin anotaciones la densidad debía ser 0, obtenida {density:F3}.");
    }

    // Punto nº11: sin leaders ni cruces, la densidad efectiva == la de área == el valor histórico.
    private static void RunEnrichedEqualsAreaWhenNoLeadersCase()
    {
        var sheet = new LayoutBox(0, 10, 0, 10);
        var views = new[] { new LayoutBox(0, 5, 0, 10) };
        var annotations = new[] { new LayoutBox(6, 8, 0, 2.5), new LayoutBox(6, 8, 5, 7.5) };

        var report = AnnotationDensity.ComputeDetailed(
            annotations, sheet, views, Array.Empty<double>(), crossingCount: 0);

        if (Math.Abs(report.AreaDensity - 0.2) > 1e-9)
            throw new Exception($"AreaDensity debía ser 0,2, fue {report.AreaDensity:F3}.");
        if (Math.Abs(report.EffectiveDensity - report.AreaDensity) > 1e-9)
            throw new Exception("Sin leaders ni cruces, EffectiveDensity debía igualar AreaDensity.");
        if (report.TextCount != 2)
            throw new Exception($"TextCount debía ser 2, fue {report.TextCount}.");
    }

    // Punto nº11: leaders largos y cruces suben la densidad efectiva por encima de la de área —
    // una zona con pocos textos pero muchos leaders/cruces SÍ está saturada.
    private static void RunLeadersAndCrossingsRaiseDensityCase()
    {
        var sheet = new LayoutBox(0, 10, 0, 10); // área 100, sin vistas → disponible 100
        var annotations = new[] { new LayoutBox(0, 2, 0, 2.5) }; // área 5 → AreaDensity 0,05

        // Dos leaders de 8 cm: corredor 2×(8×0,4)=6,4 cm². Un cruce: +4 cm². Total extra 10,4.
        // Efectiva = (5 + 6,4 + 4) / 100 = 0,154.
        var report = AnnotationDensity.ComputeDetailed(
            annotations, sheet, Array.Empty<LayoutBox>(), new[] { 8.0, 8.0 }, crossingCount: 1);

        if (Math.Abs(report.AreaDensity - 0.05) > 1e-9)
            throw new Exception($"AreaDensity debía ser 0,05, fue {report.AreaDensity:F3}.");
        if (Math.Abs(report.EffectiveDensity - 0.154) > 1e-9)
            throw new Exception($"EffectiveDensity debía ser 0,154, fue {report.EffectiveDensity:F3}.");
        if (report.EffectiveDensity <= report.AreaDensity)
            throw new Exception("Con leaders y cruces la densidad efectiva debía superar a la de área.");
        if (report.LeaderCount != 2 || Math.Abs(report.AvgLeaderLengthCm - 8.0) > 1e-9)
            throw new Exception($"Métricas de leader mal: count={report.LeaderCount}, avg={report.AvgLeaderLengthCm:F1}.");
    }
}
