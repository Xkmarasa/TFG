using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.DocumentationGrammar;

/// <summary>Tipo de nodo del grafo de conocimiento documental (delineante.md Fase 9).</summary>
public enum DocNodeKind { Family, View, Section, Detail, Dimension, Note }

/// <summary>Nodo del Documentation Graph: un elemento documental (o la familia raíz).</summary>
public sealed record DocNode(DocNodeKind Kind, string Label);

/// <summary>Arista dirigida familia → elemento documental, con su ORDEN de prioridad (0 = más
/// prioritario) dentro de su grupo. Relación "necesita".</summary>
public sealed record DocEdge(DocNode From, DocNode To, int Priority);

/// <summary>
/// GRAFO DE CONOCIMIENTO DOCUMENTAL (delineante.md Fase 9 "Documentation Knowledge Graph"): a
/// diferencia del <see cref="ProductGraph"/> (que representa el PRODUCTO), este representa CÓMO
/// documentarlo — la familia de un componente conectada con los elementos documentales que suele
/// necesitar (vistas, secciones, detalles, cotas, notas) y su prioridad. Inmutable.
/// </summary>
public sealed record DocumentationGraph(IReadOnlyList<DocNode> Nodes, IReadOnlyList<DocEdge> Edges)
{
    public int NeedCount => Edges.Count;

    public string Summary()
    {
        var family = Nodes.FirstOrDefault(n => n.Kind == DocNodeKind.Family)?.Label ?? "(sin familia)";
        var byKind = Edges
            .GroupBy(e => e.To.Kind)
            .OrderBy(g => (int)g.Key)
            .Select(g => $"{g.Count()} {g.Key.ToString().ToLowerInvariant()}");
        return $"familia {family}: {NeedCount} necesidad(es) documental(es) ({string.Join(", ", byKind)})";
    }
}

/// <summary>
/// Construye el <see cref="DocumentationGraph"/> proyectando una <see cref="DocumentationPattern"/>
/// (la gramática documental de grammar.md) en nodos/aristas. Puro y determinista — NO aprende de
/// datos (eso es la Fase 7/8, gated a volumen y a los planos del delineante): encoda la estrategia
/// DESCRIPTIVA como grafo, el substrato que el futuro Documentation Critic (Fase 8) consumirá.
/// </summary>
public static class DocumentationGraphBuilder
{
    public static DocumentationGraph FromFamily(ComponentFunction family) =>
        FromPattern(DocumentationGrammarEngine.For(family));

    public static DocumentationGraph FromPattern(DocumentationPattern pattern)
    {
        var root = new DocNode(DocNodeKind.Family, pattern.Family.ToString());
        var nodes = new List<DocNode> { root };
        var edges = new List<DocEdge>();

        void AddGroup(DocNodeKind kind, IReadOnlyList<string> labels)
        {
            for (var i = 0; i < labels.Count; i++)
            {
                var node = new DocNode(kind, labels[i]);
                nodes.Add(node);
                edges.Add(new DocEdge(root, node, i)); // i = orden de prioridad dentro del grupo
            }
        }

        AddGroup(DocNodeKind.View, pattern.Views);
        AddGroup(DocNodeKind.Section, pattern.Sections);
        AddGroup(DocNodeKind.Detail, pattern.Details);
        AddGroup(DocNodeKind.Dimension, pattern.DimensionPriority);
        AddGroup(DocNodeKind.Note, pattern.Notes);

        return new DocumentationGraph(nodes, edges);
    }
}
