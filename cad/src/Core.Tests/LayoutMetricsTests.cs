using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

internal static class LayoutMetricsTests
{
    public static void Run()
    {
        RunLeadersEmptyCase();
        RunLeadersMixedCase();
        RunLeadersAllNonPositiveCase();
        RunAlignmentTrivialCase();
        RunAlignmentZeroToleranceCase();
        RunAlignmentPartialRowCase();
        RunAlignmentAllAlignedCase();
        RunAlignmentNoneAlignedCase();
    }

    // Sin leaders → (0, 0, 0).
    private static void RunLeadersEmptyCase()
    {
        var stats = LayoutMetrics.Leaders(Array.Empty<double>());
        if (stats.Count != 0 || stats.AverageLengthCm != 0 || stats.MaxLengthCm != 0)
            throw new Exception($"Sin leaders esperaba (0,0,0), obtuve ({stats.Count},{stats.AverageLengthCm},{stats.MaxLengthCm}).");
    }

    // {5, 0, -2, 10, 3}: solo cuentan los positivos {5,10,3} → count 3, media 6, máx 10.
    private static void RunLeadersMixedCase()
    {
        var stats = LayoutMetrics.Leaders(new[] { 5.0, 0.0, -2.0, 10.0, 3.0 });
        if (stats.Count != 3)
            throw new Exception($"Esperaba 3 leaders positivos, obtuve {stats.Count}.");
        if (Math.Abs(stats.AverageLengthCm - 6.0) > 1e-9)
            throw new Exception($"Media esperada 6, obtenida {stats.AverageLengthCm:F3}.");
        if (Math.Abs(stats.MaxLengthCm - 10.0) > 1e-9)
            throw new Exception($"Máx esperado 10, obtenido {stats.MaxLengthCm:F3}.");
    }

    // Todo ≤0 → como si no hubiera leaders.
    private static void RunLeadersAllNonPositiveCase()
    {
        var stats = LayoutMetrics.Leaders(new[] { 0.0, -1.0, -0.5 });
        if (stats.Count != 0 || stats.AverageLengthCm != 0 || stats.MaxLengthCm != 0)
            throw new Exception("Longitudes ≤0 no deben contar como leaders.");
    }

    // Menos de 2 cajas: no hay nada que desalinear → 1.
    private static void RunAlignmentTrivialCase()
    {
        if (LayoutMetrics.AlignedFraction(Array.Empty<LayoutBox>(), 1.0) != 1.0)
            throw new Exception("Sin cajas la alineación debía ser 1.");
        if (LayoutMetrics.AlignedFraction(new[] { new LayoutBox(0, 1, 0, 1) }, 1.0) != 1.0)
            throw new Exception("Con una sola caja la alineación debía ser 1.");
    }

    // Tolerancia 0 → nada se considera alineado (con ≥2 cajas).
    private static void RunAlignmentZeroToleranceCase()
    {
        var boxes = new[] { new LayoutBox(0, 1, 0, 1), new LayoutBox(0, 1, 0, 1) };
        if (LayoutMetrics.AlignedFraction(boxes, 0) != 0.0)
            throw new Exception("Con tolerancia 0 la alineación debía ser 0.");
    }

    // Tres cajas comparten fila (centro Y = 1) y una cuarta aislada → 3/4.
    private static void RunAlignmentPartialRowCase()
    {
        var boxes = new[]
        {
            new LayoutBox(-0.5, 0.5, 0.5, 1.5),   // centro (0, 1)
            new LayoutBox(9.5, 10.5, 0.5, 1.5),   // centro (10, 1)
            new LayoutBox(19.5, 20.5, 0.5, 1.5),  // centro (20, 1)
            new LayoutBox(99.5, 100.5, 49.5, 50.5), // centro (100, 50) — aislada
        };
        var pct = LayoutMetrics.AlignedFraction(boxes, 0.2);
        if (Math.Abs(pct - 0.75) > 1e-9)
            throw new Exception($"Esperaba 0,75 (3 de 4 en fila), obtuve {pct:F3}.");
    }

    // Todas comparten fila → 1.
    private static void RunAlignmentAllAlignedCase()
    {
        var boxes = new[]
        {
            new LayoutBox(-0.5, 0.5, 0.5, 1.5), // (0, 1)
            new LayoutBox(4.5, 5.5, 0.5, 1.5),  // (5, 1)
            new LayoutBox(8.5, 9.5, 0.5, 1.5),  // (9, 1)
        };
        if (Math.Abs(LayoutMetrics.AlignedFraction(boxes, 0.2) - 1.0) > 1e-9)
            throw new Exception("Tres cajas en la misma fila debían dar 1.");
    }

    // Ninguna comparte fila ni columna (escalera) → 0.
    private static void RunAlignmentNoneAlignedCase()
    {
        var boxes = new[]
        {
            new LayoutBox(-0.5, 0.5, -0.5, 0.5),   // (0, 0)
            new LayoutBox(9.5, 10.5, 9.5, 10.5),   // (10, 10)
            new LayoutBox(19.5, 20.5, 19.5, 20.5), // (20, 20)
        };
        if (LayoutMetrics.AlignedFraction(boxes, 0.2) != 0.0)
            throw new Exception("Una escalera sin filas/columnas comunes debía dar 0.");
    }
}
