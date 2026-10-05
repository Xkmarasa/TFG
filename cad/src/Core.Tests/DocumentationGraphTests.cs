using InventorDrawingAutomation.Core.DocumentationGrammar;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del GRAFO DE CONOCIMIENTO DOCUMENTAL (delineante.md Fase 9, 85ª): proyección determinista
/// de la gramática documental en nodos/aristas familia→elemento con su prioridad. Puro.
/// </summary>
internal static class DocumentationGraphTests
{
    public static void Run()
    {
        ProyectaLaFamiliaYSusNecesidades();
        PrioridadOrdenadaDentroDelGrupo();
        FamiliaSinDetalleNoCreaNodosDeDetalle();

        Console.WriteLine("Pruebas del grafo de conocimiento documental (delineante.md F9): OK");
    }

    private static void ProyectaLaFamiliaYSusNecesidades()
    {
        var graph = DocumentationGraphBuilder.FromFamily(ComponentFunction.InterfazMontaje);

        var family = graph.Nodes.SingleOrDefault(n => n.Kind == DocNodeKind.Family);
        if (family is null || family.Label != nameof(ComponentFunction.InterfazMontaje))
            throw new Exception("Debía existir un único nodo raíz con la familia.");
        if (graph.NeedCount == 0 || graph.Edges.Any(e => e.From.Kind != DocNodeKind.Family))
            throw new Exception("Todas las aristas debían salir de la familia hacia sus necesidades.");
        if (!graph.Edges.Any(e => e.To.Kind == DocNodeKind.Section))
            throw new Exception("La familia de montaje debía necesitar una sección en el grafo.");
        if (!graph.Summary().Contains("InterfazMontaje"))
            throw new Exception("El resumen debía nombrar la familia.");
    }

    private static void PrioridadOrdenadaDentroDelGrupo()
    {
        var graph = DocumentationGraphBuilder.FromFamily(ComponentFunction.Estructura);
        var dims = graph.Edges.Where(e => e.To.Kind == DocNodeKind.Dimension).OrderBy(e => e.Priority).ToList();
        if (dims.Count < 2 || dims[0].Priority != 0)
            throw new Exception("Las cotas debían llevar prioridad 0,1,2… en orden.");
        // La primera prioridad de cota de Estructura es "Exterior" (grammar.md).
        if (dims[0].To.Label != "Exterior")
            throw new Exception("La cota más prioritaria de Estructura debía ser 'Exterior'.");
    }

    private static void FamiliaSinDetalleNoCreaNodosDeDetalle()
    {
        var graph = DocumentationGraphBuilder.FromFamily(ComponentFunction.Seguridad);
        if (graph.Edges.Any(e => e.To.Kind == DocNodeKind.Detail))
            throw new Exception("Seguridad no lleva detalle → el grafo no debía crear nodos de detalle.");
        if (!graph.Edges.Any(e => e.To.Kind == DocNodeKind.Note))
            throw new Exception("Seguridad debía llevar notas en el grafo.");
    }
}
