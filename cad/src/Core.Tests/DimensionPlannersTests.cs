using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

internal static class DimensionPlannersTests
{
    public static void Run()
    {
        RunOverallDimensionedCases();
        RunSpanCases();
        RunUseDiameterCases();
        RunLeastLoadedCases();
        Console.WriteLine("Pruebas de planners de cotas (34ª): OK");
    }

    // Regla del disco (P012): una LINEAL en banda cubre; un ⌀ solo cubre si la pieza es redonda.
    private static void RunOverallDimensionedCases()
    {
        var linear90 = new[] { (ContourDimKind.Linear, 90.0) };
        if (!ContourDimensionPlanner.IsOverallDimensioned(linear90, extentMaxCm: 100, extentMinCm: 20))
            throw new Exception("Una lineal de 90 sobre extensión 100 (banda 0,7–1,25) debía cubrir.");

        var dia104 = new[] { (ContourDimKind.Diameter, 104.0) };
        if (ContourDimensionPlanner.IsOverallDimensioned(dia104, extentMaxCm: 100, extentMinCm: 45))
            throw new Exception("Un ⌀ sobre una TIRA (100/45 no es disco) no debía contar como tamaño total (caso P012).");
        if (!ContourDimensionPlanner.IsOverallDimensioned(dia104, extentMaxCm: 100, extentMinCm: 90))
            throw new Exception("Un ⌀ sobre un DISCO (100/90) sí debía contar como tamaño total.");

        if (!ContourDimensionPlanner.IsOverallDimensioned(Array.Empty<(ContourDimKind, double)>(), 0, 0))
            throw new Exception("Sin extensión legible no se puede juzgar → se considera cubierto.");
    }

    private static void RunSpanCases()
    {
        var existing = new[] { (ContourDimKind.Linear, 44.85) };

        // Ya hay una lineal a <1 mm del tramo → no duplicar.
        if (ContourDimensionPlanner.ShouldDimensionSpan(existing, spanCm: 44.9))
            throw new Exception("Con una lineal a 0,5 mm no debía añadirse contorno.");
        // Tramo distinto → sí.
        if (!ContourDimensionPlanner.ShouldDimensionSpan(existing, spanCm: 105.96))
            throw new Exception("Un tramo no cubierto debía acotarse.");
        // Tramo diminuto (ruido) → no.
        if (ContourDimensionPlanner.ShouldDimensionSpan(existing, spanCm: 0.4))
            throw new Exception("Un tramo bajo el mínimo (0,5 cm) no debía acotarse.");
    }

    // Agujero (círculo completo pequeño) → ⌀; rodado/canto (grande) → RADIO; arco → RADIO.
    private static void RunUseDiameterCases()
    {
        if (!RadialCandidatePlanner.UseDiameter(isFullCircle: true, radiusCm: 0.35, viewExtentCm: 105))
            throw new Exception("Un agujero ⌀7 debía acotarse como diámetro.");
        if (RadialCandidatePlanner.UseDiameter(isFullCircle: true, radiusCm: 52.0, viewExtentCm: 105))
            throw new Exception("Un rodado ⌀1040 (2r > 0,5·vista y r > 10 cm) debía acotarse como RADIO.");
        if (RadialCandidatePlanner.UseDiameter(isFullCircle: false, radiusCm: 0.35, viewExtentCm: 105))
            throw new Exception("Un arco nunca se acota como diámetro.");
        // Grande en proporción pero por debajo del mínimo absoluto (r ≤ 10 cm) → sigue siendo ⌀.
        if (!RadialCandidatePlanner.UseDiameter(isFullCircle: true, radiusCm: 8.0, viewExtentCm: 20))
            throw new Exception("Un círculo r=8 (≤ mínimo de gran curvatura) debía seguir siendo ⌀.");
    }

    private static void RunLeastLoadedCases()
    {
        // Gana la MENOS cargada; empate → la primera (orden de prioridad de vista).
        if (RadialCandidatePlanner.PickLeastLoadedOption(new[] { 3, 1, 2 }) != 1)
            throw new Exception("Debía ganar la opción con carga 1 (índice 1).");
        if (RadialCandidatePlanner.PickLeastLoadedOption(new[] { 2, 2, 2 }) != 0)
            throw new Exception("En empate debía ganar la primera (prioridad de vista).");
        if (RadialCandidatePlanner.PickLeastLoadedOption(Array.Empty<int>()) != -1)
            throw new Exception("Sin opciones debía devolver −1.");
    }
}
