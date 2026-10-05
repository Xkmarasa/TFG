using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la ASSEMBLY GRAMMAR v1 (evolucion.md §7, 85ª-bis): el motor traduce las aristas con
/// señal real del Product Graph a configuraciones funcionales con nombre — nunca inventa
/// configuraciones sin arista. Determinista.
/// </summary>
internal static class AssemblyGrammarTests
{
    public static void Run()
    {
        var nodes = new[]
        {
            new ProductNode(1, "Perfil A", ComponentType.Profile, ComponentFunction.Estructura),
            new ProductNode(2, "Perfil B", ComponentType.Profile, ComponentFunction.Estructura),
            new ProductNode(3, "Placa", ComponentType.SheetMetal, ComponentFunction.Unknown),
            new ProductNode(4, "Eje", ComponentType.Shaft, ComponentFunction.Unknown),
        };
        var edges = new[]
        {
            new ProductEdge(1, 3, ProductRelationKind.Geometric),          // unión atornillada
            new ProductEdge(3, 4, ProductRelationKind.Transmission),       // eje en alojamiento
            new ProductEdge(1, 2, ProductRelationKind.RepeatedComponent),  // grupo repetido
            new ProductEdge(1, 2, ProductRelationKind.Contact),            // contacto estructural
        };

        var patterns = AssemblyGrammarEngine.Recognize(new ProductGraph(nodes, edges));

        if (patterns.Count != 4)
            throw new Exception($"Debían reconocerse 4 configuraciones (hubo {patterns.Count}).");

        var bolted = patterns.Single(p => p.Kind == AssemblyPatternKind.BoltedJoint);
        if (!bolted.Description.Contains("Perfil A") || !bolted.Description.Contains("Placa"))
            throw new Exception("La unión atornillada debía nombrar Perfil A y Placa.");

        var transmission = patterns.Single(p => p.Kind == AssemblyPatternKind.Transmission);
        if (!transmission.References.Contains(3) || !transmission.References.Contains(4))
            throw new Exception("La transmisión debía unir Placa (3) y Eje (4).");

        var repeated = patterns.Single(p => p.Kind == AssemblyPatternKind.RepeatedGroup);
        if (repeated.References.Count != 2)
            throw new Exception("El grupo repetido debía tener 2 miembros (1 y 2).");

        var structural = patterns.Single(p => p.Kind == AssemblyPatternKind.StructuralContact);
        if (!structural.References.Contains(1) || !structural.References.Contains(2))
            throw new Exception("El contacto estructural debía unir los dos perfiles.");

        // Sin aristas no hay configuraciones — el motor no inventa.
        if (AssemblyGrammarEngine.Recognize(new ProductGraph(nodes, Array.Empty<ProductEdge>())).Count != 0)
            throw new Exception("Sin aristas no debía reconocerse ninguna configuración.");

        Console.WriteLine("Pruebas de la Assembly Grammar v1 (evolucion.md §7): OK");
    }
}
