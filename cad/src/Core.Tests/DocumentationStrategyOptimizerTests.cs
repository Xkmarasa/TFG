using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Documentation;
using InventorDrawingAutomation.Core.Optimization;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del DOCUMENTATION STRATEGY OPTIMIZER (optimizador.md, 85ª): variantes deterministas
/// del plan del ADP, puntuadas sin dibujar (cobertura/eficiencia/similitud estratégica minada/
/// Critic) y elección del mejor. Con el delineante parco en detalles (mining real), el plan
/// COMPACTO debe ganar al completo; recortar lo oculto (mínimo) debe salir caro.
/// </summary>
internal static class DocumentationStrategyOptimizerTests
{
    public static void Run()
    {
        var goals = new[]
        {
            new DocumentationGoal("g1", DocumentationGoalKind.OverallDimensions, "Dimensiones", DocumentationPriority.MuyAlta, false),
            new DocumentationGoal("g2", DocumentationGoalKind.MountingInterface, "Interfaz 1", DocumentationPriority.Alta, false),
            new DocumentationGoal("g3", DocumentationGoalKind.MountingInterface, "Interfaz 2", DocumentationPriority.Alta, false),
            new DocumentationGoal("g4", DocumentationGoalKind.Transmission, "Transmisión", DocumentationPriority.MuyAlta, true),
        };
        var basePlan = new AssemblyDocumentPlan("Montaje", goals,
            new[]
            {
                new PlannedViewSpec("Frontal", PlannedViewKind.Exterior, new[] { "g1" }, Array.Empty<string>()),
                new PlannedViewSpec("Detalle A", PlannedViewKind.Detail, new[] { "g2", "g3" }, Array.Empty<string>()),
                new PlannedViewSpec("Sección A-A", PlannedViewKind.Section, new[] { "g4" }, Array.Empty<string>()),
            },
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());

        // Delineante parco en detalles (el perfil que el mining REAL midió en Estructuras).
        var mined = new MinedDecisionProfile("Estructuras", 110, 0.05, 1, 0.2, 0, 0.2);

        var candidates = DocumentationStrategyOptimizer.GenerateCandidates(basePlan);
        if (candidates.Count != 3)
            throw new Exception($"Debían generarse 3 candidatas (A completo, B compacto, C mínimo) — hubo {candidates.Count}.");

        var result = DocumentationStrategyOptimizer.Optimize(basePlan, mined);
        if (!result.Best.Name.Contains("compacto"))
            throw new Exception($"Con el delineante parco en detalles debía ganar el plan COMPACTO (ganó {result.Best.Name}).");
        if (Math.Abs(result.Best.Plan.CoverageScorePct - 100.0) > 1e-9)
            throw new Exception("El compacto debía mantener la cobertura al 100 % (reasigna, no recorta).");

        var minimo = result.Ranking.Single(r => r.Candidate.Name.Contains("mínimo"));
        if (minimo.Score.CoveragePct >= 100.0 || result.Ranking[^1].Candidate.Name != minimo.Candidate.Name)
            throw new Exception("Recortar lo OCULTO debía hundir la cobertura y dejar al mínimo el último.");

        // Sin perfil minado: similitud neutra, el compacto sigue ganando por eficiencia.
        var neutral = DocumentationStrategyOptimizer.Optimize(basePlan);
        if (!neutral.Best.Name.Contains("compacto"))
            throw new Exception("Sin referencia minada, la eficiencia debía decidir (compacto).");
        if (!result.Summary().Contains("mejor estrategia"))
            throw new Exception("El resumen debía nombrar la mejor estrategia.");

        Console.WriteLine("Pruebas del Documentation Strategy Optimizer (optimizador.md): OK");
    }
}
