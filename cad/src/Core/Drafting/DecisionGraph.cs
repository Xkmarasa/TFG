using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Drafting;

/// <summary>Tipo de nodo del grafo de decisiones (PLAN v3 «Delineante Virtual» FASE 2, Decision
/// Graph): la cadena del plan es Hoja → Vista → Datum → Grupo → Decisión → Motivo.</summary>
public enum DecisionNodeKind { Sheet, View, Datum, Group, Decision, Reason }

/// <summary>Un nodo del grafo: id, tipo y etiqueta legible.</summary>
public sealed record DecisionGraphNode(int Id, DecisionNodeKind Kind, string Label);

/// <summary>Una arista dirigida con su relación («contiene», «usa-datum», «agrupa», «decide»,
/// «porque»).</summary>
public sealed record DecisionGraphEdge(int FromId, int ToId, string Relation);

/// <summary>
/// GRAFO DE DECISIONES de un plano (PLAN v3 FASE 2: «no almacenar únicamente piezas — almacenar
/// decisiones; cada plano pasa a ser un grafo»): proyecta un <see cref="DraftingDecisionSet"/>
/// plano en la estructura Hoja→Vista→Datum→Grupo→Decisión→Motivo, consultable. Es el análogo de
/// DECISIÓN del <c>ProductGraph</c> (componentes) y del <c>DocumentationGraph</c> (necesidades
/// documentales). Inmutable y puro; no decide nada.
/// </summary>
public sealed record DecisionGraph(
    string Plan,
    IReadOnlyList<DecisionGraphNode> Nodes,
    IReadOnlyList<DecisionGraphEdge> Edges)
{
    public IReadOnlyList<DecisionGraphNode> OfKind(DecisionNodeKind kind) =>
        Nodes.Where(n => n.Kind == kind).ToList();

    /// <summary>Los nodos destino de un nodo dado por una relación («qué decide esta vista»).</summary>
    public IReadOnlyList<DecisionGraphNode> Out(int fromId, string relation)
    {
        var byId = Nodes.ToDictionary(n => n.Id);
        return Edges.Where(e => e.FromId == fromId && e.Relation == relation)
            .Select(e => byId[e.ToId]).ToList();
    }

    public string Summary() =>
        $"[{Plan}] {Nodes.Count} nodo(s) ({OfKind(DecisionNodeKind.View).Count} vista(s), " +
        $"{OfKind(DecisionNodeKind.Datum).Count} datum(s), {OfKind(DecisionNodeKind.Group).Count} grupo(s), " +
        $"{OfKind(DecisionNodeKind.Decision).Count} decisión(es), {OfKind(DecisionNodeKind.Reason).Count} motivo(s)), " +
        $"{Edges.Count} arista(s)";
}

/// <summary>
/// DECISION GRAPH BUILDER (PLAN v3 FASE 2): construye el grafo desde las decisiones ya extraídas
/// (<see cref="DraftingDecisionExtractor"/>) — no re-analiza el plano, PROYECTA. Datums y motivos
/// se deduplican (un mismo «cara-izquierda» o un mismo motivo de clasificación es UN nodo al que
/// apuntan muchas decisiones): eso es lo que vuelve el conocimiento consultable. Puro y determinista.
/// </summary>
public static class DecisionGraphBuilder
{
    public static DecisionGraph Build(string plan, DraftingDecisionSet set)
    {
        var nodes = new List<DecisionGraphNode>();
        var edges = new List<DecisionGraphEdge>();
        var nextId = 0;
        int Node(DecisionNodeKind kind, string label)
        {
            nodes.Add(new DecisionGraphNode(nextId, kind, label));
            return nextId++;
        }

        var sheetId = Node(DecisionNodeKind.Sheet, plan);
        var viewIds = new Dictionary<int, int>();       // ViewIndex → nodo
        var datumIds = new Dictionary<string, int>();   // etiqueta datum → nodo (dedup)
        var groupIds = new Dictionary<int, int>();      // GroupId → nodo (dedup)
        var reasonIds = new Dictionary<string, int>();  // motivo → nodo (dedup)

        foreach (var d in set.Decisions)
        {
            // Vista (una por índice; colgada de la hoja).
            if (!viewIds.TryGetValue(d.ViewIndex, out var viewId))
            {
                viewId = Node(DecisionNodeKind.View,
                    string.IsNullOrEmpty(d.ViewName) ? $"vista {d.ViewIndex}" : d.ViewName);
                viewIds[d.ViewIndex] = viewId;
                edges.Add(new DecisionGraphEdge(sheetId, viewId, "contiene"));
            }

            // Datum (deduplicado; la vista lo USA). Null = sin señal, no se inventa nodo.
            if (d.ReferenceGeometry is { } datum)
            {
                if (!datumIds.TryGetValue(datum, out var datumId))
                {
                    datumId = Node(DecisionNodeKind.Datum, datum);
                    datumIds[datum] = datumId;
                }
                if (!edges.Any(e => e.FromId == viewId && e.ToId == datumIds[datum] && e.Relation == "usa-datum"))
                    edges.Add(new DecisionGraphEdge(viewId, datumIds[datum], "usa-datum"));
            }

            // Decisión: colgada del grupo si pertenece a uno, si no directa de la vista.
            var decId = Node(DecisionNodeKind.Decision,
                $"{d.Geometry} {d.Value:0.##} [{d.SemanticCategory}]" +
                (d.Importance == DecisionImportance.Critical ? " ¡crítica!" : ""));
            if (d.GroupId is { } g)
            {
                if (!groupIds.TryGetValue(g, out var groupId))
                {
                    groupId = Node(DecisionNodeKind.Group, $"grupo {g}");
                    groupIds[g] = groupId;
                    edges.Add(new DecisionGraphEdge(viewId, groupId, "agrupa"));
                }
                edges.Add(new DecisionGraphEdge(groupIds[g], decId, "decide"));
            }
            else
            {
                edges.Add(new DecisionGraphEdge(viewId, decId, "decide"));
            }

            // Motivo (deduplicado; la decisión lo cita — FASE 10 del plan: cada decisión con su porqué).
            if (!string.IsNullOrWhiteSpace(d.Reason))
            {
                if (!reasonIds.TryGetValue(d.Reason, out var reasonId))
                {
                    reasonId = Node(DecisionNodeKind.Reason, d.Reason);
                    reasonIds[d.Reason] = reasonId;
                }
                edges.Add(new DecisionGraphEdge(decId, reasonIds[d.Reason], "porque"));
            }
        }

        return new DecisionGraph(plan, nodes, edges);
    }
}
