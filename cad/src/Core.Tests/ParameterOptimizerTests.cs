using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.Tests;

internal static class ParameterOptimizerTests
{
    public static void Run()
    {
        RunCoordinateDescentQuadraticCase();
        RunNelderMeadQuadraticCase();
        RunBoundsRespectedCase();
        RunIntegerParameterCase();
        RunEvaluationCacheCase();
        RunDeterminismCase();
        RunMissingParameterThrows();
    }

    private static ParameterSet Point(params (string Name, double Value)[] values) =>
        new(values.Select(v => new KeyValuePair<string, double>(v.Name, v.Value)));

    // Cuadrática convexa 2D con mínimo interior en (3, −2): ambos algoritmos deben acercarse.
    private static double Quadratic(ParameterSet p) =>
        Math.Pow(p["x"] - 3.0, 2) + Math.Pow(p["y"] + 2.0, 2);

    private static readonly ParameterDefinition[] QuadraticDefs =
    {
        new("x", -10, 10, 2.0),
        new("y", -10, 10, 2.0),
    };

    private static void RunCoordinateDescentQuadraticCase()
    {
        var result = ParameterOptimizer.Optimize(
            OptimizationAlgorithm.CoordinateDescent, QuadraticDefs, Point(("x", 0), ("y", 0)),
            Quadratic, new OptimizationSettings(MaxEvaluations: 60));

        if (result.BestCost > 0.05)
            throw new Exception($"El descenso coordinado debía bajar de 0,05 en la cuadrática; quedó en {result.BestCost:F4}.");
        if (Math.Abs(result.BestParameters["x"] - 3.0) > 0.5 || Math.Abs(result.BestParameters["y"] + 2.0) > 0.5)
            throw new Exception($"Mínimo esperado cerca de (3, −2); obtuve ({result.BestParameters["x"]:F2}, {result.BestParameters["y"]:F2}).");
    }

    private static void RunNelderMeadQuadraticCase()
    {
        var result = ParameterOptimizer.Optimize(
            OptimizationAlgorithm.NelderMead, QuadraticDefs, Point(("x", 0), ("y", 0)),
            Quadratic, new OptimizationSettings(MaxEvaluations: 80, MinImprovement: 1e-9));

        if (result.BestCost > 0.1)
            throw new Exception($"Nelder-Mead debía bajar de 0,1 en la cuadrática; quedó en {result.BestCost:F4}.");
    }

    // Mínimo sin restricciones en x = 15, pero el límite es 10: el mejor punto debe quedarse en
    // el borde, nunca salirse.
    private static void RunBoundsRespectedCase()
    {
        var defs = new[] { new ParameterDefinition("x", 0, 10, 2.0) };
        var result = ParameterOptimizer.Optimize(
            OptimizationAlgorithm.CoordinateDescent, defs, Point(("x", 5)),
            p => Math.Pow(p["x"] - 15.0, 2), new OptimizationSettings(MaxEvaluations: 30));

        if (result.BestParameters["x"] > 10.0 + 1e-9)
            throw new Exception($"El óptimo violó el límite superior: x = {result.BestParameters["x"]}.");
        if (Math.Abs(result.BestParameters["x"] - 10.0) > 1e-6)
            throw new Exception($"Con el mínimo fuera de rango, el óptimo debía ser el borde (10); obtuve {result.BestParameters["x"]}.");

        foreach (var point in result.History)
            if (point.Parameters["x"] < -1e-9 || point.Parameters["x"] > 10.0 + 1e-9)
                throw new Exception($"Se evaluó un punto fuera de límites: x = {point.Parameters["x"]}.");
    }

    // Un parámetro entero (p.ej. MaxScaleReductionRungs 0..2) solo debe evaluarse en enteros y el
    // booleano codificado [0,1] debe acabar exactamente en 0 o 1.
    private static void RunIntegerParameterCase()
    {
        var defs = new[]
        {
            new ParameterDefinition("peldanos", 0, 2, 1.0, IsInteger: true),
            new ParameterDefinition("confort", 0, 1, 1.0, IsInteger: true),
        };
        // Óptimo en peldanos = 1, confort = 1.
        var result = ParameterOptimizer.Optimize(
            OptimizationAlgorithm.CoordinateDescent, defs, Point(("peldanos", 0), ("confort", 0)),
            p => Math.Pow(p["peldanos"] - 1.0, 2) + (1.0 - p["confort"]),
            new OptimizationSettings(MaxEvaluations: 20));

        foreach (var point in result.History)
        {
            if (point.Parameters["peldanos"] % 1 != 0 || point.Parameters["confort"] % 1 != 0)
                throw new Exception($"Se evaluó un valor no entero: {point.Parameters}.");
        }
        if (result.BestParameters["peldanos"] != 1 || result.BestParameters["confort"] != 1)
            throw new Exception($"Óptimo entero esperado (1, 1); obtuve ({result.BestParameters["peldanos"]}, {result.BestParameters["confort"]}).");
    }

    // Cada punto del espacio se evalúa UNA vez aunque la búsqueda lo repita: con evaluaciones de
    // minutos (una generación real), repetir un punto es tirar una corrida.
    private static void RunEvaluationCacheCase()
    {
        var seen = new HashSet<string>();
        double Evaluate(ParameterSet p)
        {
            if (!seen.Add(p.CanonicalKey()))
                throw new Exception($"El punto '{p.CanonicalKey()}' se evaluó dos veces (la caché no funciona).");
            return Math.Pow(p["x"] - 3.0, 2);
        }

        var defs = new[] { new ParameterDefinition("x", 0, 10, 2.0) };
        var result = ParameterOptimizer.Optimize(
            OptimizationAlgorithm.CoordinateDescent, defs, Point(("x", 5)), Evaluate,
            new OptimizationSettings(MaxEvaluations: 40));

        if (result.Evaluations != result.History.Count)
            throw new Exception($"El recuento de evaluaciones ({result.Evaluations}) no cuadra con el histórico ({result.History.Count}).");
        if (result.Evaluations > 40)
            throw new Exception($"Se superó el presupuesto: {result.Evaluations} evaluaciones.");
    }

    // Sin aleatoriedad: dos búsquedas idénticas deben producir el MISMO histórico punto a punto.
    private static void RunDeterminismCase()
    {
        foreach (var algorithm in new[] { OptimizationAlgorithm.CoordinateDescent, OptimizationAlgorithm.NelderMead })
        {
            var a = ParameterOptimizer.Optimize(algorithm, QuadraticDefs, Point(("x", 1), ("y", 1)),
                Quadratic, new OptimizationSettings(MaxEvaluations: 30));
            var b = ParameterOptimizer.Optimize(algorithm, QuadraticDefs, Point(("x", 1), ("y", 1)),
                Quadratic, new OptimizationSettings(MaxEvaluations: 30));

            if (a.History.Count != b.History.Count)
                throw new Exception($"{algorithm}: históricos de distinta longitud ({a.History.Count} y {b.History.Count}).");
            for (var i = 0; i < a.History.Count; i++)
                if (a.History[i].Parameters.CanonicalKey() != b.History[i].Parameters.CanonicalKey())
                    throw new Exception($"{algorithm}: la evaluación {i} difiere entre dos búsquedas idénticas.");
        }
    }

    private static void RunMissingParameterThrows()
    {
        try
        {
            ParameterOptimizer.Optimize(
                OptimizationAlgorithm.CoordinateDescent,
                new[] { new ParameterDefinition("x", 0, 1, 0.1) },
                Point(("otro", 0)), _ => 0);
            throw new Exception("Un punto inicial sin el parámetro definido debía lanzar ArgumentException.");
        }
        catch (ArgumentException) { /* esperado */ }
    }
}
