using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

internal static class DetailMigrationPlannerTests
{
    public static void Run()
    {
        RunCalibrationCancelsLabelOffsetCase();
        RunNoPairsCase();
        RunToleranceScalingCase();
        RunNearestIndexCases();
        Console.WriteLine("Pruebas de migración a detalle (32ª): OK");
    }

    // El caso del bug real (corrida _101116): el centro de la caja de la vista de detalle
    // incluye su etiqueta y queda desplazado respecto a la imagen del centro de la valla. La
    // calibración con pares de puntos correspondientes debe recuperar el origen VERDADERO
    // aunque el centro de caja esté en cualquier otra parte, y el mapeo debe reproducir
    // exactamente la imagen de un punto no usado en la calibración.
    private static void RunCalibrationCancelsLabelOffsetCase()
    {
        var fence = (X: 10.0, Y: 10.0);
        const double zoom = 3.0;
        var trueOrigin = (X: 50.0, Y: 40.0); // donde de verdad cae la imagen de la valla

        (double X, double Y) ImageOf((double X, double Y) p) =>
            (trueOrigin.X + (p.X - fence.X) * zoom, trueOrigin.Y + (p.Y - fence.Y) * zoom);

        var parents = new[] { (X: 11.0, Y: 12.0), (X: 9.0, Y: 8.5), (X: 12.0, Y: 9.0) };
        var pairs = parents.Select(p => (Parent: p, Detail: ImageOf(p))).ToList();

        var origin = DetailMigrationPlanner.CalibrateOrigin(fence, zoom, pairs);
        if (origin is not (double ox, double oy) ||
            Math.Abs(ox - trueOrigin.X) > 1e-9 || Math.Abs(oy - trueOrigin.Y) > 1e-9)
            throw new Exception($"La calibración debía recuperar el origen verdadero ({trueOrigin.X}, {trueOrigin.Y}); obtuvo {origin}.");

        var probe = (X: 10.7, Y: 9.3); // punto NO usado en la calibración
        var mapped = DetailMigrationPlanner.MapPoint((ox, oy), fence, zoom, probe);
        var expected = ImageOf(probe);
        if (Math.Abs(mapped.X - expected.X) > 1e-9 || Math.Abs(mapped.Y - expected.Y) > 1e-9)
            throw new Exception("El mapeo calibrado debía reproducir exactamente la imagen de un punto nuevo.");
    }

    private static void RunNoPairsCase()
    {
        var origin = DetailMigrationPlanner.CalibrateOrigin((0, 0), 2.0,
            Array.Empty<((double X, double Y), (double X, double Y))>());
        if (origin != null)
            throw new Exception("Sin pares de calibración el origen debía ser null (reserva del llamador).");
    }

    // La tolerancia parte de la base y crece con el zoom (el error residual escala con la
    // ampliación; las features del detalle también se separan ×zoom).
    private static void RunToleranceScalingCase()
    {
        if (Math.Abs(DetailMigrationPlanner.AnchorTolerance(1.0) - DetailMigrationPlanner.BaseAnchorToleranceCm) > 1e-9)
            throw new Exception("A zoom bajo la tolerancia debía ser la base.");
        if (Math.Abs(DetailMigrationPlanner.AnchorTolerance(6.0) - 0.48) > 1e-9)
            throw new Exception("A zoom ×6 la tolerancia debía escalar a 0,48 cm.");
    }

    private static void RunNearestIndexCases()
    {
        var candidates = new List<(double X, double Y)> { (0, 0), (1, 0), (0.4, 0.0) };

        var nearest = DetailMigrationPlanner.NearestIndex(candidates, (0.45, 0.0), 0.3);
        if (nearest != 2)
            throw new Exception($"Debía elegir el candidato más cercano dentro de tolerancia (índice 2, obtuvo {nearest}).");

        var none = DetailMigrationPlanner.NearestIndex(candidates, (5.0, 5.0), 0.3);
        if (none != -1)
            throw new Exception("Sin candidato dentro de tolerancia debía devolver −1.");
    }
}
