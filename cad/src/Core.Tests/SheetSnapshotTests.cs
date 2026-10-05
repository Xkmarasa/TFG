using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de los tipos de dominio de la Fase B (snapshot) y sus consultas puras. Verifican que la
/// lógica que la capa Inventor delega en Core (vista propietaria de una cota) funciona sin tocar
/// Inventor — el objetivo mismo de la fase.
/// </summary>
internal static class SheetSnapshotTests
{
    public static void Run()
    {
        RunOwnerViewInside();
        RunOwnerViewOnBorder();
        RunOwnerViewNone();
        RunOwnerViewFirstWins();
        RunRecordEquality();
        RunCurveObstacles();
        Console.WriteLine("Pruebas de snapshot de dominio (Fase B): OK");
    }

    private static ViewInfo View(int index, double minX, double maxX, double minY, double maxY) =>
        new(index, $"V{index}", ViewKind.Ortho, new LayoutBox(minX, maxX, minY, maxY), 1.0,
            Array.Empty<CurveInfo>());

    private static void RunOwnerViewInside()
    {
        var views = new[] { View(0, 0, 10, 0, 10), View(1, 20, 30, 0, 10) };
        var owner = SnapshotQueries.OwnerViewIndex(views, new Point2D(25, 5));
        if (owner != 1) throw new Exception($"Se esperaba vista propietaria 1, salió {owner}.");
    }

    private static void RunOwnerViewOnBorder()
    {
        var views = new[] { View(0, 0, 10, 0, 10) };
        // El borde cuenta como dentro (≤/≥) — mismo criterio que la lectura COM que sustituye.
        if (SnapshotQueries.OwnerViewIndex(views, new Point2D(10, 10)) != 0)
            throw new Exception("Un punto en la esquina del rectángulo debe pertenecer a la vista.");
    }

    private static void RunOwnerViewNone()
    {
        var views = new[] { View(0, 0, 10, 0, 10) };
        if (SnapshotQueries.OwnerViewIndex(views, new Point2D(50, 50)) != -1)
            throw new Exception("Un punto fuera de toda vista debe dar −1.");
    }

    private static void RunOwnerViewFirstWins()
    {
        // Dos vistas solapadas: gana la PRIMERA por orden (índice de enumeración), no la de índice
        // menor arbitrario — el índice ES el orden, así que aquí coinciden, pero fijamos el criterio.
        var views = new[] { View(3, 0, 10, 0, 10), View(7, 5, 15, 5, 15) };
        var owner = SnapshotQueries.OwnerViewIndex(views, new Point2D(7, 7));
        if (owner != 3) throw new Exception($"En solape, gana la primera de la lista (índice 3); salió {owner}.");
    }

    private static void RunCurveObstacles()
    {
        var segs = new List<LayoutSegment>();

        // Recta: un único segmento inicio→fin.
        CurveObstacles.Append(
            new CurveInfo(CurveKind.Line, new Point2D(0, 0), new Point2D(10, 0), null, null, null, false, null), segs);
        if (segs.Count != 1 || segs[0] != new LayoutSegment(0, 0, 10, 0))
            throw new Exception("Una recta debe dar exactamente su segmento inicio→fin.");

        // Recta con un extremo null: 0 segmentos (no se inventa (0,0)) — el motivo de que los
        // puntos de CurveInfo sean nullables.
        segs.Clear();
        CurveObstacles.Append(
            new CurveInfo(CurveKind.Line, new Point2D(0, 0), null, null, null, null, false, null), segs);
        if (segs.Count != 0) throw new Exception("Una recta sin un extremo no debe generar segmento.");

        // Círculo: polilínea cerrada (radio = distancia centro→punto en papel), sin excepción.
        segs.Clear();
        CurveObstacles.Append(
            new CurveInfo(CurveKind.Circle, null, null, new Point2D(1, 0), new Point2D(0, 0), 1.0, true, null), segs);
        if (segs.Count == 0) throw new Exception("Un círculo debe generar su polilínea de obstáculo.");

        // Elipse/spline (Other) con inicio/medio/fin: dos segmentos (inicio→medio, medio→fin).
        segs.Clear();
        CurveObstacles.Append(
            new CurveInfo(CurveKind.Other, new Point2D(0, 0), new Point2D(2, 0), new Point2D(1, 1), null, null, false, null), segs);
        if (segs.Count != 2) throw new Exception($"Other con 3 puntos debe dar 2 segmentos, dio {segs.Count}.");
    }

    private static void RunRecordEquality()
    {
        // Inmutabilidad + igualdad por valor: dos snapshots con los mismos datos son iguales.
        var a = new DimensionInfo(DimensionKind.Radius, 1.25, new LayoutBox(0, 1, 0, 1),
            new Point2D(0.5, 0.5), new[] { new Point2D(0, 0) }, 0);
        var b = a with { }; // copia
        if (!a.Equals(b)) throw new Exception("Un record copiado con 'with {}' debe ser igual por valor.");

        var c = a with { Value = 9.9 };
        if (a.Equals(c)) throw new Exception("Cambiar el valor debe romper la igualdad por valor.");
    }
}
