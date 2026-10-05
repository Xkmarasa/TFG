using InventorDrawingAutomation.Core.Documentation;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del ASSEMBLY DOCUMENTATION PLANNER (evolucion_documental.md, 85ª): los objetivos nacen
/// de la comprensión (ontología + grafo + gramática de ensamblaje), las vistas nacen de los
/// objetivos (nunca al revés), lo oculto pide sección, la complejidad pide detalle, y el Critic
/// revisa el plan antes de dibujar. Todo puro y determinista.
/// </summary>
internal static class AssemblyDocumentationPlannerTests
{
    public static void Run()
    {
        PlanConObjetivosVistasYMetricas();
        CriticDetectaHuecosYRedundancias();

        Console.WriteLine("Pruebas del Assembly Documentation Planner (evolucion_documental.md): OK");
    }

    private static InventorComponentInfo C(int reference, string file, ComponentType type) =>
        new() { ReferenceNumber = reference, FileName = file, DisplayName = file, Type = type };

    private static void PlanConObjetivosVistasYMetricas()
    {
        var components = new List<InventorComponentInfo>
        {
            C(1, "Motor Reductor.ipt", ComponentType.Commercial),   // interfaz crítica (Funcional)
            C(2, "P002.ipt", ComponentType.SheetMetal),             // placa sin vocabulario
            C(3, "Perfil UPN 100 A.ipt", ComponentType.Profile),    // estructural (agrupado)
            C(4, "Perfil UPN 100 B.ipt", ComponentType.Profile),
            C(5, "Rodamiento 6205.ipt", ComponentType.Commercial),  // interfaz crítica (Funcional)
        };

        var nodes = components
            .Select(c => new ProductNode(c.ReferenceNumber, c.FileName, c.Type,
                ComponentFunctionEngine.Describe(c).Function))
            .ToList();
        var edges = new[]
        {
            new ProductEdge(2, 1, ProductRelationKind.Geometric),   // placa con 3 uniones → compleja
            new ProductEdge(2, 3, ProductRelationKind.Geometric),
            new ProductEdge(2, 4, ProductRelationKind.Geometric),
            new ProductEdge(1, 5, ProductRelationKind.Transmission) // eje del motor en el rodamiento
        };
        var graph = new ProductGraph(nodes, edges);
        var patterns = AssemblyGrammarEngine.Recognize(graph);

        var plan = AssemblyDocumentationPlanner.Plan(components, graph, patterns, purpose: "Montaje");

        // Paso 1+3: dimensiones generales + posiciones críticas (motor y rodamiento) + perfiles
        // agrupados + interfaces + transmisión. La placa sin vocabulario NO genera objetivo propio.
        if (!plan.Goals.Any(g => g.Kind == DocumentationGoalKind.OverallDimensions))
            throw new Exception("Debía existir el objetivo de dimensiones exteriores.");
        if (plan.Goals.Count(g => g.Kind == DocumentationGoalKind.ComponentPosition) != 2)
            throw new Exception("Motor y rodamiento (interfaces críticas) debían tener objetivo propio.");
        if (!plan.Goals.Any(g => g.Kind == DocumentationGoalKind.StructuralLayout))
            throw new Exception("Los perfiles debían generar el objetivo agrupado de estructura.");
        if (plan.Goals.Count(g => g.Kind == DocumentationGoalKind.MountingInterface) != 3)
            throw new Exception("Cada unión atornillada debía ser un objetivo de interfaz.");
        var transmission = plan.Goals.Single(g => g.Kind == DocumentationGoalKind.Transmission);
        if (!transmission.HiddenFromOutside)
            throw new Exception("La transmisión es información OCULTA (Paso 2).");

        // Pasos 2+4+5+7: frontal + superior, detalle por complejidad (placa con 3 uniones) y
        // sección por lo oculto; la Lateral no nace porque ningún objetivo la pide.
        if (!plan.Views.Any(v => v.Name == "Frontal" && v.Kind == PlannedViewKind.Exterior))
            throw new Exception("Debía planificarse la vista Frontal.");
        if (!plan.Views.Any(v => v.Name == "Superior"))
            throw new Exception("Debía planificarse la vista Superior (planta de perfiles).");
        if (plan.Views.Any(v => v.Name.StartsWith("Lateral")))
            throw new Exception("Ningún objetivo pedía la Lateral — no debía existir (Paso 7).");
        var detail = plan.Views.SingleOrDefault(v => v.Kind == PlannedViewKind.Detail)
            ?? throw new Exception("La placa con 3 uniones debía producir un detalle (Paso 5).");
        if (detail.CoveredGoalIds.Count != 3)
            throw new Exception("El detalle debía cubrir las 3 interfaces de la zona compleja.");
        var section = plan.Views.SingleOrDefault(v => v.Kind == PlannedViewKind.Section)
            ?? throw new Exception("La transmisión oculta debía producir una sección (Paso 2).");
        if (!section.DimensionStrategy.Any(s => s.Contains("ajustes")))
            throw new Exception("La sección debía llevar estrategia de acotación de ajustes (Paso 6).");

        // Paso 8 + métricas: todo cubierto → cobertura 100 % y eficiencia > 1 objetivo/vista.
        if (plan.UncoveredGoals.Count != 0 || Math.Abs(plan.CoverageScorePct - 100.0) > 1e-9)
            throw new Exception($"Todos los objetivos debían quedar cubiertos (cobertura {plan.CoverageScorePct:0.#} %).");
        if (plan.InformationEfficiency <= 1.0)
            throw new Exception("La eficiencia debía superar 1 objetivo por vista.");
        if (!plan.Summary().Contains("cobertura 100"))
            throw new Exception("El resumen debía llevar la cobertura.");

        // Paso 10: un plan completo no merece hallazgos del Critic.
        if (DocumentationPlanCritic.Critique(plan).Count != 0)
            throw new Exception("Un plan con cobertura total y sin redundancias no debía tener hallazgos.");
    }

    private static void CriticDetectaHuecosYRedundancias()
    {
        var g1 = new DocumentationGoal("g1", DocumentationGoalKind.OverallDimensions,
            "Dimensiones exteriores", DocumentationPriority.MuyAlta, false);
        var g2 = new DocumentationGoal("g2", DocumentationGoalKind.MountingInterface,
            "Fijación del motor", DocumentationPriority.Alta, false);
        var v1 = new PlannedViewSpec("Frontal", PlannedViewKind.Exterior, new[] { "g1" }, Array.Empty<string>());
        var v2 = new PlannedViewSpec("Lateral", PlannedViewKind.Exterior, new[] { "g1" }, Array.Empty<string>());

        var plan = new AssemblyDocumentPlan("Montaje", new[] { g1, g2 }, new[] { v1, v2 },
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());

        var findings = DocumentationPlanCritic.Critique(plan);
        if (!findings.Any(f => f.Contains("Falta cubrir") && f.Contains("Fijación del motor")))
            throw new Exception("El Critic debía señalar el objetivo sin cubrir.");
        if (!findings.Any(f => f.Contains("Lateral") && f.Contains("redundante")))
            throw new Exception("El Critic debía señalar la vista redundante.");
        if (Math.Abs(plan.CoverageScorePct - 50.0) > 1e-9)
            throw new Exception("La cobertura debía ser del 50 % (1 de 2 objetivos).");
    }
}
