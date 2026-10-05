using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del ENGINEERING CONTEXT / Context Engine (ROADMAP_EVOLUCION_DELINEANTE_VIRTUAL.md,
/// SEMANA 2): que el grafo de ingeniería se transforme en un contexto con los siete ejes —familia,
/// complejidad, fabricación, montaje, referencias, restricciones, simetrías— usando SOLO señal real.
/// Puro y determinista.
/// </summary>
internal static class EngineeringContextTests
{
    public static void Run()
    {
        ContextoDeConjunto();
        SimetriaYFeatures();
        ComplejidadPorEscala();
        Console.WriteLine("Pruebas del Engineering Context / Context Engine (ROADMAP SEMANA 2): OK");
    }

    // Conjunto: fabricación agregada, uniones físicas (no la repetición), comerciales al BOM.
    private static void ContextoDeConjunto()
    {
        var nodes = new[]
        {
            new ProductNode(1, "Bastidor", ComponentType.Weldment, ComponentFunction.Estructura),
            new ProductNode(2, "Placa", ComponentType.SheetMetal, ComponentFunction.InterfazMontaje),
            new ProductNode(3, "Tornillo", ComponentType.Commercial, ComponentFunction.Comercial),
            new ProductNode(4, "Tornillo", ComponentType.Commercial, ComponentFunction.Comercial),
        };
        var edges = new[] { new ProductEdge(1, 2, ProductRelationKind.Contact) };
        var graph = new ProductGraph(nodes, edges);
        var u = EngineeringReasoningEngine.Understand(graph);
        var ctx = EngineeringContextEngine.Build(graph, u, family: "Estructuras");

        if (ctx.Family != "Estructuras") throw new Exception("La familia debía respetarse.");
        if (ctx.ComponentCount != 4) throw new Exception($"4 componentes esperados: {ctx.ComponentCount}");
        // Fabricación = unión de métodos: soldadura (weldment) + corte/plegado (chapa) + comprado.
        if (!ctx.Manufacturing.HasFlag(ManufacturingMethod.Welding) ||
            !ctx.Manufacturing.HasFlag(ManufacturingMethod.Bending) ||
            !ctx.Manufacturing.HasFlag(ManufacturingMethod.Purchased))
            throw new Exception($"Fabricación debía agregar soldadura+plegado+comprado: {ctx.Manufacturing}");
        // Montaje = 1 unión física (el contacto); la repetición no cuenta como unión.
        if (ctx.JointCount != 1) throw new Exception($"1 unión física esperada: {ctx.JointCount}");
        // Restricciones = 2 comerciales (van al BOM, no se acotan).
        if (ctx.CommercialCount != 2) throw new Exception($"2 comerciales esperados: {ctx.CommercialCount}");
        // Referencias funcionales incluye las piezas principales del conjunto.
        if (!u.PrincipalReferences.Contains(1))
            throw new Exception("El bastidor debía ser principal (base de la comprobación).");
        if (ctx.FunctionalReferenceCount < u.PrincipalReferences.Count)
            throw new Exception("Las referencias funcionales incluyen las piezas principales.");
    }

    // Simetría: repetición de componente + patrón de taladros; features críticos → referencias.
    private static void SimetriaYFeatures()
    {
        var nodes = new[]
        {
            new ProductNode(1, "Perfil", ComponentType.Profile, ComponentFunction.Estructura),
            new ProductNode(2, "Perfil", ComponentType.Profile, ComponentFunction.Estructura),
            new ProductNode(3, "Perfil", ComponentType.Profile, ComponentFunction.Estructura),
        };
        // Todos los enlaces son de REPETICIÓN → 0 uniones físicas, pero sí simetría.
        var edges = new[]
        {
            new ProductEdge(1, 2, ProductRelationKind.RepeatedComponent),
            new ProductEdge(2, 3, ProductRelationKind.RepeatedComponent),
        };
        var graph = new ProductGraph(nodes, edges);
        var u = EngineeringReasoningEngine.Understand(graph);
        // 6 agujeros (2 roscados), 1 patrón, 2 caras de montaje.
        var features = new FeatureSignal(6, 2, 1, 2, "6 agujeros; 1 patrón; 2 montaje");
        var ctx = EngineeringContextEngine.Build(graph, u, features, "Estructuras");

        if (ctx.JointCount != 0) throw new Exception($"La repetición no es unión física: {ctx.JointCount}");
        if (ctx.RepetitionCount != 2) throw new Exception($"2 enlaces de repetición esperados: {ctx.RepetitionCount}");
        if (ctx.HolePatternCount != 1) throw new Exception($"1 patrón esperado: {ctx.HolePatternCount}");
        if (!ctx.HasSymmetry) throw new Exception("Con repetición y patrón debía haber simetría.");
        if (ctx.MountingFaceCount != 2) throw new Exception($"2 caras de montaje esperadas: {ctx.MountingFaceCount}");
        // Referencias funcionales = principales + features críticos (roscas 2 + montaje 2 = 4).
        if (ctx.FunctionalReferenceCount < u.PrincipalReferences.Count + 4)
            throw new Exception($"Las referencias deben sumar los features críticos: {ctx.FunctionalReferenceCount}");
    }

    // Complejidad: una pieza suelta simple es Trivial; un grafo denso es Complex.
    private static void ComplejidadPorEscala()
    {
        var trivialGraph = new ProductGraph(
            new[] { new ProductNode(1, "Chapita", ComponentType.MachinedPart, ComponentFunction.Unknown) },
            Array.Empty<ProductEdge>());
        var trivial = EngineeringContextEngine.Build(
            trivialGraph, EngineeringReasoningEngine.Understand(trivialGraph));
        if (trivial.Complexity != ProductComplexity.Trivial)
            throw new Exception($"Una pieza suelta simple debía ser Trivial: {trivial.Complexity} (score {trivial.ComplexityScore})");

        // 12 nodos + 10 uniones + 2 funciones → score 26 → Complex.
        var many = new List<ProductNode>();
        for (var i = 1; i <= 12; i++)
            many.Add(new ProductNode(i, $"P{i}", ComponentType.MachinedPart,
                i % 2 == 0 ? ComponentFunction.Estructura : ComponentFunction.InterfazMontaje));
        var manyEdges = new List<ProductEdge>();
        for (var i = 1; i <= 10; i++) manyEdges.Add(new ProductEdge(i, i + 1, ProductRelationKind.Contact));
        var bigGraph = new ProductGraph(many, manyEdges);
        var big = EngineeringContextEngine.Build(bigGraph, EngineeringReasoningEngine.Understand(bigGraph));
        if (big.Complexity != ProductComplexity.Complex)
            throw new Exception($"Un grafo denso debía ser Complex: {big.Complexity} (score {big.ComplexityScore})");
    }
}
