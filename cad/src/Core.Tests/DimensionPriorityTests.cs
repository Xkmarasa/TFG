using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Prioridad funcional de la 27ª tanda: detección de cadenas (DimensionChainDetector), pesos
/// (DimensionPriorityAnalyzer) y su efecto real en el optimizador — la funcional resiste y la
/// auxiliar es quien se mueve — más la penalización progresiva de leaders largos.
/// </summary>
internal static class DimensionPriorityTests
{
    /// <summary>PERF-2 (93ª) — presupuesto de cotas por hoja. Caso REAL que lo motiva: una pieza
    /// del Inkjet conservó 979 cotas y costó 19 min, cuando la receta minada del delineante da
    /// 6-9 en fabricación. El recorte es por PRIORIDAD y **nunca toca las críticas**.</summary>
    private static void RunDimensionBudgetCase()
    {
        // Sin techo (default) = comportamiento previo EXACTO.
        var pesos = new[] { 1.0, 3.0, 2.0, 1.0 };
        var criticas = new[] { false, false, false, false };
        var sinTecho = DimensionBudgetPlanner.Plan(pesos, criticas, DimensionBudgetPlanner.Unlimited);
        if (sinTecho.KeptIndexes.Count != 4 || sinTecho.AppliedCut)
            throw new Exception("Sin techo no se recorta nada (comportamiento previo).");

        // Techo por debajo del total: sobreviven las de MAYOR peso, devueltas en orden de plano.
        var recorte = DimensionBudgetPlanner.Plan(pesos, criticas, 2);
        if (recorte.KeptIndexes.Count != 2 || recorte.KeptIndexes[0] != 1 || recorte.KeptIndexes[1] != 2)
            throw new Exception($"Debían quedar las de peso 3 y 2, en orden de plano: [{string.Join(",", recorte.KeptIndexes)}]");
        if (recorte.DroppedIndexes.Count != 2 || !recorte.Summary().Contains("DESCARTADAS"))
            throw new Exception("Lo descartado se DECLARA, nunca en silencio.");

        // Las CRÍTICAS entran siempre, aunque su peso sea el más bajo y aunque revienten el techo.
        var conCriticas = new[] { true, false, false, true };
        var protegidas = DimensionBudgetPlanner.Plan(pesos, conCriticas, 2);
        if (!protegidas.KeptIndexes.Contains(0) || !protegidas.KeptIndexes.Contains(3))
            throw new Exception("Una cota crítica JAMÁS se recorta por presupuesto.");
        var todasCriticas = DimensionBudgetPlanner.Plan(pesos, new[] { true, true, true, true }, 1);
        if (todasCriticas.KeptIndexes.Count != 4 || todasCriticas.AppliedCut)
            throw new Exception("Si todas son críticas, el techo cede: la fabricación manda sobre el presupuesto.");

        // Determinismo: a igualdad de peso decide el orden de entrada, no el azar.
        var empate = DimensionBudgetPlanner.Plan(new[] { 1.0, 1.0, 1.0 }, new[] { false, false, false }, 2);
        if (empate.KeptIndexes[0] != 0 || empate.KeptIndexes[1] != 1)
            throw new Exception("Con pesos iguales manda el orden de entrada (determinismo).");

        // El techo sugerido sale de lo que hace el delineante, y es holgado a propósito.
        if (DimensionBudgetPlanner.SuggestedLimit(InventorDrawingAutomation.Core.Rules.PlaneDocumentKind.Part) >= 979)
            throw new Exception("El techo sugerido debe cortar la patología de las 979 cotas.");
    }

    public static void Run()
    {
        RunChainDetectionCase();
        RunChainRequiresSameRowCase();
        RunWeightsCase();
        RunDimensionBudgetCase();
        RunHeavyDimensionStaysCase();
        RunLongLeaderRetractsCase();
        Console.WriteLine("Pruebas de prioridad funcional (27ª): OK");
    }

    // Tres lineales consecutivas de la misma fila que comparten anclajes → UNA cadena de 3;
    // una cuarta paralela pero en otra fila queda fuera.
    private static void RunChainDetectionCase()
    {
        var shapes = new LinearShape?[]
        {
            new(0, 10, 5, 10, 1, 0, 2.5, 14),    // tramo A: anclas x=0 y x=5
            new(5, 10, 12, 10, 1, 0, 8.5, 14),   // tramo B: comparte ancla x=5 con A
            new(12, 10, 20, 10, 1, 0, 16, 14),   // tramo C: comparte ancla x=12 con B
            new(0, 10, 20, 10, 1, 0, 10, 18),    // envolvente: misma geometría pero OTRA fila
            null,                                // no lineal (radio/ángulo)
        };

        var chains = DimensionChainDetector.DetectChains(shapes);

        if (chains.Count != 1)
            throw new Exception($"Se esperaba 1 cadena, se detectaron {chains.Count}.");
        if (chains[0].Count != 3 || !chains[0].Contains(0) || !chains[0].Contains(1) || !chains[0].Contains(2))
            throw new Exception("La cadena debía ser {0,1,2} (los tres tramos encadenados de la misma fila).");
    }

    // Compartir anclaje NO basta: si las líneas de cota viven en filas distintas no es cadena.
    private static void RunChainRequiresSameRowCase()
    {
        var shapes = new LinearShape?[]
        {
            new(0, 10, 5, 10, 1, 0, 2.5, 14),
            new(5, 10, 12, 10, 1, 0, 8.5, 19),   // comparte ancla pero 5 cm más arriba
        };

        if (DimensionChainDetector.DetectChains(shapes).Count != 0)
            throw new Exception("Dos lineales de filas distintas no deben formar cadena.");
    }

    // Pesos: general (banda ≥0,7 del mayor valor lineal) > cadena > resto.
    private static void RunWeightsCase()
    {
        var values = new double[] { 100, 80, 20, 0, 15 }; // 0 = no lineal
        var chains = new List<IReadOnlyList<int>> { new List<int> { 2, 4 } };

        var weights = DimensionPriorityAnalyzer.ComputeWeights(values, chains);

        if (weights[0] != DimensionPriorityAnalyzer.GeneralWeight)
            throw new Exception("El mayor valor lineal debía ser dimensión general.");
        if (weights[1] != DimensionPriorityAnalyzer.GeneralWeight)
            throw new Exception("80 está en la banda ≥0,7×100: también general.");
        if (weights[2] != DimensionPriorityAnalyzer.ChainWeight || weights[4] != DimensionPriorityAnalyzer.ChainWeight)
            throw new Exception("Los miembros de cadena debían llevar peso de cadena.");
        if (weights[3] != DimensionPriorityAnalyzer.DefaultWeight)
            throw new Exception("Una cota sin valor lineal ni cadena debía quedar en peso 1.");
    }

    // Dos textos solapados, uno funcional (peso alto) y otro auxiliar: quien se aparta es el
    // auxiliar; la funcional se queda donde estaba.
    private static void RunHeavyDimensionStaysCase()
    {
        var settings = new DimensionLayoutOptimizer.Settings(
            new LayoutBox(0, 60, 0, 60),
            Array.Empty<ViewObstacles>(),
            ViewGap: 1.0,
            DimensionGap: 1.0,
            StepCm: 1.0,
            MaxStepsPerDirection: 8);

        var items = new List<DimensionLayoutOptimizer.Item>
        {
            new(new LayoutBox(20, 26, 20, 22), HorizontalText: true, DisplacementWeight: DimensionPriorityAnalyzer.GeneralWeight),
            new(new LayoutBox(20, 26, 20, 22), HorizontalText: true),
        };

        var result = DimensionLayoutOptimizer.Arrange(items, settings);

        var heavyMoved = Math.Abs(result.Placements[0].Dx) + Math.Abs(result.Placements[0].Dy);
        var lightMoved = Math.Abs(result.Placements[1].Dx) + Math.Abs(result.Placements[1].Dy);

        if (result.UnresolvedConflicts != 0)
            throw new Exception("El solape debía resolverse (hay hoja de sobra).");
        if (heavyMoved > 1e-9)
            throw new Exception($"La cota funcional no debía moverse (se movió {heavyMoved:F2} cm).");
        if (lightMoved < 1.0)
            throw new Exception("La cota auxiliar debía ser quien se aparta.");
    }

    // Un radio con leader de 12 cm y sin ningún conflicto alrededor: la penalización por tramos
    // debe retraer el texto hacia el ancla hasta salir del tramo caro.
    private static void RunLongLeaderRetractsCase()
    {
        var settings = new DimensionLayoutOptimizer.Settings(
            new LayoutBox(0, 60, 0, 60),
            Array.Empty<ViewObstacles>(),
            ViewGap: 1.0,
            DimensionGap: 1.0,
            StepCm: 1.0,
            MaxStepsPerDirection: 8);

        // Ancla en (10,30), texto en (22,30): leader de 12 cm sobre el eje X.
        var shape = new LeaderShape(10, 30, 22, 30);
        var items = new List<DimensionLayoutOptimizer.Item>
        {
            new(new LayoutBox(21, 24, 29, 31), HorizontalText: true, DirX: 1, DirY: 0, Shape: shape),
        };

        var result = DimensionLayoutOptimizer.Arrange(items, settings);

        var finalLeader = 12.0 + result.Placements[0].Dx;
        if (finalLeader >= 12.0 - 1e-9)
            throw new Exception($"El leader de 12 cm debía retraerse hacia el ancla (quedó en {finalLeader:F1} cm).");
        if (finalLeader > DimensionLayoutOptimizer.LeaderLongCm + 1e-9)
            throw new Exception($"El leader debía salir del tramo caro (>10 cm), quedó en {finalLeader:F1} cm.");
    }
}
