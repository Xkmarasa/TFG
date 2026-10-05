using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>Tipo de arista del Product Graph (plan_ev__automatic.md F1). Con señal real desde el
/// principio: repetición (firma física) y contacto (cajas 3D). <see cref="Geometric"/> (82ª,
/// FeatureRecognition.md §5): arista derivada del reconocimiento 3D (p.ej. montaje por caras de
/// apoyo + taladros coaxiales entre componentes) — la produce el consumidor cuando dispone de
/// los <c>Body3D</c> reales (adaptador COM pendiente) y se añade con
/// <see cref="ProductGraph.WithEdges"/>.</summary>
public enum ProductRelationKind
{
    RepeatedComponent,
    Contact,
    Geometric,
    /// <summary>evolucion.md §6 (85ª-bis): TRANSMISIÓN — un tramo de EJE de un componente dentro
    /// del ALOJAMIENTO coaxial de otro (Ø de ajuste). La produce
    /// <c>FeatureGraphBridge.DiscoverTransmissionEdges</c> con la señal 3D real.</summary>
    Transmission,
}

/// <summary>Nodo del grafo: un componente con su tipo y su función deducida
/// (<see cref="ComponentFunctionEngine"/>).</summary>
public sealed record ProductNode(int Reference, string Name, ComponentType Type, ComponentFunction Function);

/// <summary>Arista del grafo entre dos componentes (por número de referencia).</summary>
public sealed record ProductEdge(int FromReference, int ToReference, ProductRelationKind Kind);

/// <summary>Grafo de producto (plan_ev__automatic.md F1): componentes como nodos, relaciones como
/// aristas. Base para la Assembly Grammar (F2+, gated a feature recognition/mining).</summary>
public sealed record ProductGraph(IReadOnlyList<ProductNode> Nodes, IReadOnlyList<ProductEdge> Edges)
{
    public int RepeatedEdgeCount => Edges.Count(e => e.Kind == ProductRelationKind.RepeatedComponent);
    public int ContactEdgeCount => Edges.Count(e => e.Kind == ProductRelationKind.Contact);

    public string Summary() =>
        $"{Nodes.Count} nodo(s), {Edges.Count} arista(s) ({RepeatedEdgeCount} repetición, {ContactEdgeCount} contacto)";

    /// <summary>Enriquecimiento (FeatureRecognition.md §5/paso 6, 82ª): devuelve el grafo con
    /// aristas EXTRA (p.ej. geométricas del reconocimiento 3D) añadidas. Inmutable — el original
    /// no cambia.</summary>
    public ProductGraph WithEdges(IReadOnlyList<ProductEdge> extra) =>
        extra.Count == 0 ? this : new ProductGraph(Nodes, Edges.Concat(extra).ToList());
}

/// <summary>
/// Construye el PRODUCT GRAPH de un ensamblaje (plan_ev__automatic.md F1, "Construcción del
/// Product Graph"). Puro: compone motores ya existentes — <see cref="ComponentFunctionEngine"/>
/// (función del nodo), <see cref="ProductRelationshipEngine"/> (aristas de repetición, vía
/// <c>PartGroupingEngine</c>) y <see cref="ContactDetector"/> (aristas de contacto, vía cajas 3D
/// de <c>InventorComponentInfo</c>). NO reimplementa nada y NO inventa relaciones sin señal.
///
/// ⚠️ Es la BASE (F1). Las fases que se APOYAN en el grafo — F2 Assembly Grammar, F3 mining de
/// subgrafos frecuentes, F4-F11 aprendizaje del criterio del delineante — siguen GATED: exigen
/// (a) FEATURE RECOGNITION para las relaciones geométricas (coaxial/paralelo/perpendicular…),
/// (b) ANÁLISIS de los planos MANUALES del delineante (COM sobre sus .idw) y (c) VOLUMEN de
/// proyectos para minar patrones. Nada de eso es "falta de código": es falta de ENTRADA.
/// </summary>
public static class ProductGraphEngine
{
    public static ProductGraph Build(
        IReadOnlyList<InventorComponentInfo> components, double contactToleranceCm = 0.1)
    {
        var nodes = components
            .Select(c => new ProductNode(
                c.ReferenceNumber, c.FileName, c.Type, ComponentFunctionEngine.Describe(c).Function))
            .ToList();

        var edges = new List<ProductEdge>();

        // Aristas de REPETICIÓN: entre miembros consecutivos de cada grupo de firma repetida.
        foreach (var rel in ProductRelationshipEngine.Discover(components))
            for (var i = 0; i < rel.Members.Count - 1; i++)
                edges.Add(new ProductEdge(
                    rel.Members[i].ReferenceNumber, rel.Members[i + 1].ReferenceNumber,
                    ProductRelationKind.RepeatedComponent));

        // Aristas de CONTACTO: pares cuyas cajas de mundo se tocan (ContactDetector, por índice).
        var boxes = components
            .Select(c => new WorldBox(c.MinXCm, c.MaxXCm, c.MinYCm, c.MaxYCm, c.MinZCm, c.MaxZCm))
            .ToList();
        foreach (var (a, b) in ContactDetector.DetectContacts(boxes, contactToleranceCm))
            edges.Add(new ProductEdge(
                components[a].ReferenceNumber, components[b].ReferenceNumber, ProductRelationKind.Contact));

        return new ProductGraph(nodes, edges);
    }
}
