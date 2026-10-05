using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

internal static class LeaderPlannerTests
{
    public static void Run()
    {
        RunLeaderCrossingCase();
        RunCurveCrossingTiebreakCase();
        RunTextOverlapCase();
    }

    // Dos leaders que se cruzan puntúan el coste de cruce; dos paralelos, cero.
    private static void RunLeaderCrossingCase()
    {
        var crossing = new[]
        {
            new LayoutSegment(0, 0, 10, 10),
            new LayoutSegment(0, 10, 10, 0),
        };
        var parallel = new[]
        {
            new LayoutSegment(0, 0, 10, 0),
            new LayoutSegment(0, 5, 10, 5),
        };
        var noBoxes = Array.Empty<LayoutBox>();
        var noSegs  = Array.Empty<LayoutSegment>();

        var crossed = LeaderPlanner.Score(crossing, noBoxes, noSegs, noSegs, noBoxes, gap: 1.0);
        if (crossed < LeaderPlanner.LeaderCrossesLeaderCost)
            throw new Exception("Dos leaders cruzados debían puntuar el coste de cruce.");

        if (LeaderPlanner.Score(parallel, noBoxes, noSegs, noSegs, noBoxes, gap: 1.0) != 0)
            throw new Exception("Dos leaders paralelos no debían puntuar nada.");
    }

    // Entre dos orientaciones candidatas, la que no cruza la curva de la pieza gana.
    private static void RunCurveCrossingTiebreakCase()
    {
        var curve = new[] { new LayoutSegment(5, -10, 5, 10) }; // línea de pieza vertical en x=5
        var noBoxes = Array.Empty<LayoutBox>();
        var noSegs  = Array.Empty<LayoutSegment>();

        var candidateThrough = new[] { new LayoutSegment(0, 0, 10, 0) }; // la cruza
        var candidateClear   = new[] { new LayoutSegment(0, 0, -10, 0) }; // sale hacia el otro lado

        var through = LeaderPlanner.Score(candidateThrough, noBoxes, curve, noSegs, noBoxes, gap: 1.0);
        var clear   = LeaderPlanner.Score(candidateClear, noBoxes, curve, noSegs, noBoxes, gap: 1.0);
        if (clear >= through)
            throw new Exception("La orientación que evita la curva de la pieza debía puntuar menos.");
    }

    // Un texto que pisa (o queda a menos del gap de) otro ya colocado puntúa el coste de solape.
    private static void RunTextOverlapCase()
    {
        var noSegs = Array.Empty<LayoutSegment>();
        var box    = new[] { new LayoutBox(0, 2, 0, 1) };
        var placedNear = new[] { new LayoutBox(2.5, 4.5, 0, 1) }; // a 0,5 < gap
        var placedFar  = new[] { new LayoutBox(10, 12, 0, 1) };

        var near = LeaderPlanner.Score(noSegs, box, noSegs, noSegs, placedNear, gap: 1.0);
        if (near < LeaderPlanner.TextOverlapCost)
            throw new Exception("Un texto a menos del gap de otro debía puntuar el coste de solape.");

        if (LeaderPlanner.Score(noSegs, box, noSegs, noSegs, placedFar, gap: 1.0) != 0)
            throw new Exception("Un texto lejos de los demás no debía puntuar nada.");
    }
}
