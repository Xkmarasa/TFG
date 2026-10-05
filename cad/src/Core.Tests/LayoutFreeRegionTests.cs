using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la reubicación a región libre en el optimizador (plan de evolución, punto nº4):
/// una cota con leader atrapada fuera de hoja se reubica al hueco ofrecido; una lineal NO se
/// reubica (estiraría su línea de cota); sin puntos libres el comportamiento es el de siempre.
/// </summary>
internal static class LayoutFreeRegionTests
{
    public static void Run()
    {
        Un_radio_atrapado_se_reubica_al_hueco();
        Una_lineal_no_se_reubica();
        Sin_puntos_libres_no_cambia_nada();

        Console.WriteLine("Pruebas de reubicación a región libre (punto 4): OK");
    }

    // Hoja 40×20. La caja del texto sobresale por la derecha (MaxX 44 > 40): ningún paso local
    // (4×0,8 = 3,2 cm) la mete en hoja. Se ofrece un hueco libre en (10,10).
    private static DimensionLayoutOptimizer.Settings SettingsWithFreeRegion(params (double X, double Y)[] free) =>
        new(new LayoutBox(0, 40, 0, 20),
            Array.Empty<ViewObstacles>(),
            ViewGap: 1.0,
            DimensionGap: 1.0,
            StepCm: 0.8,
            MaxStepsPerDirection: 4,
            FreeRegionPoints: free);

    private static void Un_radio_atrapado_se_reubica_al_hueco()
    {
        var settings = SettingsWithFreeRegion((10, 10));
        var items = new List<DimensionLayoutOptimizer.Item>
        {
            // Radio (leader): caja centrada en (41,10), fuera de hoja; ancla en (39,10).
            new(new LayoutBox(38, 44, 9, 11), HorizontalText: true,
                Shape: new LeaderShape(39, 10, 41, 10)),
        };

        var result = DimensionLayoutOptimizer.Arrange(items, settings);

        // Debe haber saltado a la izquierda, al hueco (centro del texto ~x=10, desde x=41).
        if (result.Placements[0].Dx > -20)
            throw new Exception($"El radio atrapado debía reubicarse al hueco; Dx={result.Placements[0].Dx:F1}.");
        // Y ya no queda fuera de hoja.
        if (result.UnresolvedConflicts != 0)
            throw new Exception("Tras reubicarse al hueco no debía quedar conflicto duro.");
    }

    private static void Una_lineal_no_se_reubica()
    {
        var settings = SettingsWithFreeRegion((10, 10));
        var items = new List<DimensionLayoutOptimizer.Item>
        {
            // Misma caja fuera de hoja, pero LINEAL: reubicarla lejos estiraría su línea de cota,
            // así que NO recibe la candidata de región libre. Se queda en su rango local.
            new(new LayoutBox(38, 44, 9, 11), HorizontalText: true,
                Shape: new LinearShape(39, 9, 43, 9, 1, 0, 41, 10)),
        };

        var result = DimensionLayoutOptimizer.Arrange(items, settings);

        var maxLocal = settings.StepCm * settings.MaxStepsPerDirection + 1e-6; // 3,2 cm
        if (Math.Abs(result.Placements[0].Dx) > maxLocal || Math.Abs(result.Placements[0].Dy) > maxLocal)
            throw new Exception($"Una lineal no debía dar el salto a región libre; " +
                                $"Dx={result.Placements[0].Dx:F1}, Dy={result.Placements[0].Dy:F1}.");
    }

    private static void Sin_puntos_libres_no_cambia_nada()
    {
        // Mismo radio atrapado, pero SIN puntos libres (comportamiento por defecto): se queda en
        // su rango local — la reubicación solo actúa cuando se le ofrecen huecos.
        var settings = SettingsWithFreeRegion(); // vacío
        var items = new List<DimensionLayoutOptimizer.Item>
        {
            new(new LayoutBox(38, 44, 9, 11), HorizontalText: true,
                Shape: new LeaderShape(39, 10, 41, 10)),
        };

        var result = DimensionLayoutOptimizer.Arrange(items, settings);

        var maxLocal = settings.StepCm * settings.MaxStepsPerDirection + 1e-6;
        if (Math.Abs(result.Placements[0].Dx) > maxLocal || Math.Abs(result.Placements[0].Dy) > maxLocal)
            throw new Exception("Sin puntos libres, la cota no debía reubicarse lejos.");
    }
}
