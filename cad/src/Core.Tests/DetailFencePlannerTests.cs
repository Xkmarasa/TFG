using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

internal static class DetailFencePlannerTests
{
    public static void Run()
    {
        RunComputeFenceCase();
        RunExpandAbsorbsNeighborsCase();
        RunExpandNoOpWhenCappedCase();
        RunExpandFallbackCapWithoutStandardZoomCase();
        RunZoomCandidatesCases();
        Console.WriteLine("Pruebas de valla de detalle (34ª): OK");
    }

    // Centro = promedio de TODOS los puntos (los lineales aportan sus dos anclajes); radio =
    // máx(dist + extra) + holgura. Números elegidos a mano: puntos (0,0,extra 1) y (4,0,0) →
    // centro (2,0); contains: 2+1=3 y 2+0=2 → base = 3 + 0,5 = 3,5.
    private static void RunComputeFenceCase()
    {
        var (cx, cy, radius) = DetailFencePlanner.ComputeFence(new[]
        {
            (X: 0.0, Y: 0.0, ExtraCm: 1.0),
            (X: 4.0, Y: 0.0, ExtraCm: 0.0),
        });

        if (Math.Abs(cx - 2.0) > 1e-9 || Math.Abs(cy) > 1e-9)
            throw new Exception($"El centro de la valla debía ser (2,0); obtuvo ({cx}, {cy}).");
        if (Math.Abs(radius - 3.5) > 1e-9)
            throw new Exception($"El radio base debía ser 3,5 cm (3 + holgura 0,5); obtuvo {radius}.");
    }

    // Escala 1:1 → zoom estándar mínimo legible = 2 → maxByZoom = 12/(2·2) = 3; tope por vista
    // = 20·0,35 = 7 → maxFence 3. Vecinas brutas [2,5 · 2,9 · 3,5] + margen 0,3 → [2,8 · 3,2 ·
    // 3,8]; dentro de (2, 3] solo 2,8 → radio final 2,8 con 1 absorbida.
    private static void RunExpandAbsorbsNeighborsCase()
    {
        var (radius, absorbed) = DetailFencePlanner.ExpandForDensity(
            fenceRadiusCm: 2.0, viewScale: 1.0, targetDiameterCm: 12.0, viewExtentCm: 20.0,
            neighborContainRadii: new[] { 2.5, 2.9, 3.5 });

        if (Math.Abs(radius - 2.8) > 1e-9)
            throw new Exception($"La valla debía crecer a 2,8 cm; obtuvo {radius}.");
        if (absorbed != 1)
            throw new Exception($"Debía absorber 1 vecina; obtuvo {absorbed}.");
    }

    // Si el tope (por zoom o por fracción de vista) no supera la valla actual, NO se expande.
    private static void RunExpandNoOpWhenCappedCase()
    {
        var (radius, absorbed) = DetailFencePlanner.ExpandForDensity(
            fenceRadiusCm: 4.0, viewScale: 1.0, targetDiameterCm: 12.0, viewExtentCm: 8.0,
            neighborContainRadii: new[] { 5.0, 6.0 });

        if (Math.Abs(radius - 4.0) > 1e-9 || absorbed != 0)
            throw new Exception($"Con el tope por debajo de la valla no debía expandirse; obtuvo {radius} ({absorbed} absorbidas).");
    }

    // Vista a escala GRANDE (3:1 de modelo): ningún estándar da zoom ≥ 1,8 → el tope cae a la
    // fórmula histórica 9/(2·1,8) = 2,5.
    private static void RunExpandFallbackCapWithoutStandardZoomCase()
    {
        var (radius, absorbed) = DetailFencePlanner.ExpandForDensity(
            fenceRadiusCm: 1.0, viewScale: 3.0, targetDiameterCm: 30.0, viewExtentCm: 100.0,
            neighborContainRadii: new[] { 2.0, 2.4 }); // +0,3 → 2,3 y 2,7; tope 2,5 → entra 2,3

        if (Math.Abs(radius - 2.3) > 1e-9 || absorbed != 1)
            throw new Exception($"Con tope de fórmula histórica 2,5 debía crecer a 2,3 (1 absorbida); obtuvo {radius} ({absorbed}).");
    }

    private static void RunZoomCandidatesCases()
    {
        // Vista 1:5 (escala 0,2): estándares dan {25, 15, 10, 5}; con valla 1 cm y objetivo
        // 13,85 solo pasa z ≤ 6,925 → {5}; la reserva 9/(2·1) = 4,5 (≥1,8, < tope 6) se añade.
        var candidates = DetailFencePlanner.ZoomCandidates(viewScale: 0.2, fenceRadiusCm: 1.0, targetDiameterCm: 13.85);
        if (candidates.Count != 2 || Math.Abs(candidates[0] - 5.0) > 1e-9 || Math.Abs(candidates[1] - 4.5) > 1e-9)
            throw new Exception($"A 1:5 con valla 1 cm se esperaba [5; 4,5]; obtuvo [{string.Join("; ", candidates)}].");

        // Valla demasiado grande para todo estándar y reserva por debajo del zoom mínimo → vacío
        // (el clúster no es tan pequeño: el detalle no aporta).
        var none = DetailFencePlanner.ZoomCandidates(viewScale: 0.2, fenceRadiusCm: 3.0, targetDiameterCm: 10.0);
        if (none.Count != 0)
            throw new Exception($"Con valla 3 cm y objetivo 10 cm no debía haber candidatos; obtuvo {none.Count}.");
    }
}
