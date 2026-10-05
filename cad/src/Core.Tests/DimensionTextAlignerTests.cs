using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

internal static class DimensionTextAlignerTests
{
    private static readonly LayoutBox Sheet = new(0, 100, 0, 100);

    public static void Run()
    {
        RunRowSnapCase();
        RunOverlapGuardCase();
        RunAlreadyAlignedCase();
        RunColumnSnapCase();
        RunDistinctRowsUntouchedCase();
    }

    // Dos textos casi a la misma altura y lejos en X: ambos se ajustan a la Y media.
    private static void RunRowSnapCase()
    {
        var boxes = new[]
        {
            new LayoutBox(0, 2, 1.0, 2.0),   // cy = 1,5
            new LayoutBox(10, 12, 1.3, 2.3), // cy = 1,8
        };

        var adjust = DimensionTextAligner.Align(boxes, Sheet, snapTolerance: 0.5, gap: 0.2);

        if (Math.Abs(adjust[0].Dy - 0.15) > 1e-6 || Math.Abs(adjust[1].Dy + 0.15) > 1e-6)
            throw new Exception($"Ambos textos debían converger a la Y media (obtenido {adjust[0].Dy:F3} y {adjust[1].Dy:F3}).");
        if (adjust[0].Dx != 0 || adjust[1].Dx != 0)
            throw new Exception("La alineación de filas no debía tocar la X.");
    }

    // Un ajuste que acercaría dos cajas por debajo del gap se descarta: esa caja se queda quieta
    // y las demás del grupo sí se alinean.
    private static void RunOverlapGuardCase()
    {
        var boxes = new[]
        {
            new LayoutBox(0, 2, 1.0, 2.0),     // A: cy = 1,5 — bajar la pegaría a C
            new LayoutBox(10, 12, 0.6, 1.6),   // B: cy = 1,1 — libre para subir
            new LayoutBox(0, 2, 0.05, 0.75),   // C: debajo de A, separada 0,25 > gap 0,2
        };

        var adjust = DimensionTextAligner.Align(boxes, Sheet, snapTolerance: 0.5, gap: 0.2);

        if (adjust[0].Dy != 0)
            throw new Exception("El texto cuyo ajuste crearía un solape nuevo debía quedarse quieto.");
        if (Math.Abs(adjust[1].Dy - 0.2) > 1e-6)
            throw new Exception($"El texto libre debía subir a la Y media del grupo (obtenido {adjust[1].Dy:F3}).");
    }

    // Textos ya alineados: cero ajustes (idempotencia).
    private static void RunAlreadyAlignedCase()
    {
        var boxes = new[]
        {
            new LayoutBox(0, 2, 1.0, 2.0),
            new LayoutBox(10, 12, 1.0, 2.0),
        };

        var adjust = DimensionTextAligner.Align(boxes, Sheet, snapTolerance: 0.5, gap: 0.2);
        if (DimensionTextAligner.CountAdjusted(adjust) != 0)
            throw new Exception("Textos ya alineados no debían recibir ajuste.");
    }

    // Columnas: dos textos casi en la misma vertical convergen a la X media.
    private static void RunColumnSnapCase()
    {
        var boxes = new[]
        {
            new LayoutBox(1.0, 3.0, 0, 1),   // cx = 2,0
            new LayoutBox(1.4, 3.4, 10, 11), // cx = 2,4
        };

        var adjust = DimensionTextAligner.Align(boxes, Sheet, snapTolerance: 0.5, gap: 0.2);
        if (Math.Abs(adjust[0].Dx - 0.2) > 1e-6 || Math.Abs(adjust[1].Dx + 0.2) > 1e-6)
            throw new Exception($"Ambos textos debían converger a la X media (obtenido {adjust[0].Dx:F3} y {adjust[1].Dx:F3}).");
    }

    // Dos filas separadas más que la tolerancia NO se fusionan — el snap no puede deshacer el
    // escalonado por filas.
    private static void RunDistinctRowsUntouchedCase()
    {
        var boxes = new[]
        {
            new LayoutBox(0, 2, 1.0, 2.0),   // fila 1: cy = 1,5
            new LayoutBox(10, 12, 2.0, 3.0), // fila 2: cy = 2,5 (a 1,0 > tolerancia 0,5)
        };

        var adjust = DimensionTextAligner.Align(boxes, Sheet, snapTolerance: 0.5, gap: 0.2);
        if (DimensionTextAligner.CountAdjusted(adjust) != 0)
            throw new Exception("Filas separadas más que la tolerancia no debían fusionarse.");
    }
}
