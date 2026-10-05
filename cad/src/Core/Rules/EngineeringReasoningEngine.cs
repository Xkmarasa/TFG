namespace InventorDrawingAutomation.Core.Rules;

/// <summary>Rol de una pieza en el conjunto (EVOLUCION_IDES_REMANENTE.md §4).</summary>
public enum PartRole { Principal, Secondary }

/// <summary>Una pieza razonada: su nodo, su rol y su grado de conectividad en el grafo.</summary>
public sealed record ReasonedPart(ProductNode Node, PartRole Role, int Degree);

/// <summary>Resultado del Engineering Reasoning (§4): piezas clasificadas + los criterios usados.</summary>
public sealed record EngineeringUnderstanding(
    IReadOnlyList<ReasonedPart> Parts,
    IReadOnlyList<int> PrincipalReferences)
{
    public string Summary() =>
        $"{Parts.Count} pieza(s): {Parts.Count(p => p.Role == PartRole.Principal)} principal(es), " +
        $"{Parts.Count(p => p.Role == PartRole.Secondary)} secundaria(s)";
}

/// <summary>
/// ENGINEERING REASONING ENGINE (EVOLUCION_IDES_REMANENTE.md §4): convierte el grafo de ingeniería
/// (<see cref="ProductGraph"/>) en COMPRENSIÓN del producto — qué piezas son PRINCIPALES y cuáles
/// SECUNDARIAS. **No decide cotas, vistas ni layout**: su única responsabilidad es comprender.
///
/// Criterio v1 (la única señal disponible sin geometría fina): una pieza es PRINCIPAL si su GRADO
/// de conectividad en el grafo (nº de aristas que la tocan — repetición/contacto/geométrica/
/// transmisión) está en el tercio superior, o si su función es Estructura/Elevación (portante).
/// El resto, secundaria. Puro y determinista. El refinamiento por TAMAÑO (volumen del bbox) y por
/// cadenas de fabricación (§4) es ampliación cuando esa señal viaje al grafo — ver Roadmap.
/// </summary>
public static class EngineeringReasoningEngine
{
    public static EngineeringUnderstanding Understand(ProductGraph graph)
    {
        var degree = new Dictionary<int, int>();
        foreach (var n in graph.Nodes) degree[n.Reference] = 0;
        foreach (var e in graph.Edges)
        {
            if (degree.ContainsKey(e.FromReference)) degree[e.FromReference]++;
            if (degree.ContainsKey(e.ToReference)) degree[e.ToReference]++;
        }

        // Umbral: tercio superior del grado (al menos 1). Con grafo sin aristas, nadie es principal
        // por conectividad — mandan entonces solo las funciones portantes.
        var maxDegree = degree.Count > 0 ? degree.Values.Max() : 0;
        var threshold = Math.Max(1, (int)Math.Ceiling(maxDegree * 2.0 / 3.0));

        var parts = new List<ReasonedPart>();
        foreach (var n in graph.Nodes)
        {
            var d = degree[n.Reference];
            var portante = n.Function is ComponentFunction.Estructura or ComponentFunction.Elevacion;
            var role = (d >= threshold && maxDegree > 0) || portante ? PartRole.Principal : PartRole.Secondary;
            parts.Add(new ReasonedPart(n, role, d));
        }

        var principals = parts.Where(p => p.Role == PartRole.Principal).Select(p => p.Node.Reference).ToList();
        return new EngineeringUnderstanding(parts, principals);
    }
}
