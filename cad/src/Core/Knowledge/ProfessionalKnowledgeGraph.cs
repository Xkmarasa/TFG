using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>Tipo de nodo del Knowledge Graph del delineante (PLAN v3 FASE 11): las capas del plan
/// —producto, componentes, contexto, documento y conocimiento— unificadas.</summary>
public enum KnowledgeNodeKind { Product, Component, ContextAxis, Policy, Sheet, View, Datum, Group, Decision, Reason }

/// <summary>Un nodo unificado: id, tipo y etiqueta.</summary>
public sealed record KnowledgeNode(int Id, KnowledgeNodeKind Kind, string Label);

/// <summary>Arista dirigida con relación («contiene», «comprende», «gobierna», «documenta»…).</summary>
public sealed record KnowledgeEdge(int FromId, int ToId, string Relation);

/// <summary>
/// PROFESSIONAL KNOWLEDGE GRAPH (PLAN v3 «Delineante Virtual» FASE 11: «toda la información debe
/// unificarse — todo conectado»): un único grafo consultable que une el PRODUCTO (ProductGraph:
/// componentes+función), su COMPRENSIÓN (EngineeringContext: los 7 ejes como nodos), el DOCUMENTO
/// (DecisionGraph: hoja→vista→datum→grupo→decisión→motivo, reutilizado tal cual) y el CONOCIMIENTO
/// que lo gobierna (las políticas aplicables a la familia). No re-deriva nada: PROYECTA los grafos
/// y repositorios ya existentes en un espacio común de ids. Puro, inmutable, consultable.
/// </summary>
public sealed record ProfessionalKnowledgeGraph(
    string Family,
    IReadOnlyList<KnowledgeNode> Nodes,
    IReadOnlyList<KnowledgeEdge> Edges)
{
    public IReadOnlyList<KnowledgeNode> OfKind(KnowledgeNodeKind kind) =>
        Nodes.Where(n => n.Kind == kind).ToList();

    public IReadOnlyList<KnowledgeNode> Out(int fromId, string relation)
    {
        var byId = Nodes.ToDictionary(n => n.Id);
        return Edges.Where(e => e.FromId == fromId && e.Relation == relation)
            .Select(e => byId[e.ToId]).ToList();
    }

    public string Summary() =>
        $"[{Family}] {Nodes.Count} nodo(s): {OfKind(KnowledgeNodeKind.Component).Count} componente(s), " +
        $"{OfKind(KnowledgeNodeKind.ContextAxis).Count} eje(s) de contexto, " +
        $"{OfKind(KnowledgeNodeKind.Policy).Count} política(s), " +
        $"{OfKind(KnowledgeNodeKind.Decision).Count} decisión(es); {Edges.Count} arista(s)";
}

/// <summary>Constructor del Knowledge Graph unificado. Cada fuente es OPCIONAL (null = esa capa no
/// aporta nodos — no se inventa); con todas, el grafo cubre la cadena completa del plan:
/// Producto → Assembly → Función → Contexto → Vistas → Datums → Cotas → Decisiones → Motivos +
/// las políticas que gobiernan la familia.</summary>
public static class ProfessionalKnowledgeGraphBuilder
{
    public static ProfessionalKnowledgeGraph Build(
        string family,
        ProductGraph? product = null,
        EngineeringContext? context = null,
        DecisionGraph? document = null,
        PolicyRepository? policies = null)
    {
        var nodes = new List<KnowledgeNode>();
        var edges = new List<KnowledgeEdge>();
        var nextId = 0;
        int Node(KnowledgeNodeKind kind, string label)
        {
            nodes.Add(new KnowledgeNode(nextId, kind, label));
            return nextId++;
        }

        var productId = Node(KnowledgeNodeKind.Product, family);

        // — Capa producto: componentes con su función (ProductGraph) —
        if (product is { } pg)
        {
            var byRef = new Dictionary<int, int>();
            foreach (var n in pg.Nodes)
            {
                var id = Node(KnowledgeNodeKind.Component, $"{n.Name} [{n.Function}]");
                byRef[n.Reference] = id;
                edges.Add(new KnowledgeEdge(productId, id, "contiene"));
            }
            foreach (var e in pg.Edges)
                if (byRef.TryGetValue(e.FromReference, out var a) && byRef.TryGetValue(e.ToReference, out var b))
                    edges.Add(new KnowledgeEdge(a, b, e.Kind.ToString().ToLowerInvariant()));
        }

        // — Capa comprensión: los ejes del EngineeringContext como nodos «comprende» —
        if (context is { } c)
            foreach (var axis in new[]
            {
                $"complejidad: {c.Complexity}",
                $"fabricación: {c.Manufacturing}",
                $"montaje: {c.JointCount} unión(es)",
                $"referencias: {c.FunctionalReferenceCount}",
                $"simetrías: {(c.HasSymmetry ? "sí" : "no")}",
                $"restricciones: {c.CommercialCount} comercial(es)",
            })
                edges.Add(new KnowledgeEdge(productId, Node(KnowledgeNodeKind.ContextAxis, axis), "comprende"));

        // — Capa documento: el DecisionGraph entero, re-numerado en el espacio común —
        if (document is { } dg)
        {
            var map = new Dictionary<int, int>();
            foreach (var n in dg.Nodes)
                map[n.Id] = Node(n.Kind switch
                {
                    DecisionNodeKind.Sheet => KnowledgeNodeKind.Sheet,
                    DecisionNodeKind.View => KnowledgeNodeKind.View,
                    DecisionNodeKind.Datum => KnowledgeNodeKind.Datum,
                    DecisionNodeKind.Group => KnowledgeNodeKind.Group,
                    DecisionNodeKind.Decision => KnowledgeNodeKind.Decision,
                    _ => KnowledgeNodeKind.Reason,
                }, n.Label);
            foreach (var e in dg.Edges)
                edges.Add(new KnowledgeEdge(map[e.FromId], map[e.ToId], e.Relation));
            var sheet = dg.OfKind(DecisionNodeKind.Sheet).FirstOrDefault();
            if (sheet != null)
                edges.Add(new KnowledgeEdge(productId, map[sheet.Id], "documenta"));
        }

        // — Capa conocimiento: políticas aplicables a la familia (o globales) «gobierna» —
        if (policies is { } repo)
        {
            var famContext = $"Familia={family}";
            foreach (var p in repo.Policies.Where(p => p.Context == "Global" || p.Context == famContext))
                edges.Add(new KnowledgeEdge(productId,
                    Node(KnowledgeNodeKind.Policy, $"{p.Conditions} → {p.Decision} ({p.Confidence:P0})"),
                    "gobierna"));
        }

        return new ProfessionalKnowledgeGraph(family, nodes, edges);
    }
}
