using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del motor de relaciones semánticas (pla_sematica.md Fase 3): agrupa cotas del mismo
/// plano con el mismo texto+clasificación como patrón repetido candidato, de forma pura y
/// determinista (mismo orden de entrada → mismo orden de salida).
/// </summary>
internal static class SemanticRelationshipEngineTests
{
    public static void Run()
    {
        Sin_repeticion_no_produce_relaciones();
        Dos_cotas_identicas_forman_un_grupo();
        Distinta_clasificacion_no_agrupa_aunque_el_texto_coincida();
        Varios_grupos_se_devuelven_en_orden_de_primera_aparicion();

        Console.WriteLine("Pruebas del motor de relaciones semánticas (Fase 3): OK");
    }

    private static void Sin_repeticion_no_produce_relaciones()
    {
        var dims = new[]
        {
            new DimensionMetadata("100", DimensionClassification.Manufacturing),
            new DimensionMetadata("200", DimensionClassification.Manufacturing),
        };
        if (SemanticRelationshipEngine.Discover(dims).Count != 0)
            throw new Exception("Sin cotas repetidas no debía haber relaciones.");
    }

    private static void Dos_cotas_identicas_forman_un_grupo()
    {
        var dims = new[]
        {
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
            new DimensionMetadata("100", DimensionClassification.Manufacturing),
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
        };
        var relationships = SemanticRelationshipEngine.Discover(dims);
        if (relationships.Count != 1)
            throw new Exception("Dos cotas idénticas debían formar exactamente un grupo.");

        var group = relationships[0];
        if (group.Kind != SemanticRelationshipKind.RepeatedPattern)
            throw new Exception("El tipo de relación debía ser RepeatedPattern.");
        if (group.DimensionIndices.Count != 2 || !group.DimensionIndices.Contains(0) || !group.DimensionIndices.Contains(2))
            throw new Exception("El grupo debía contener los índices 0 y 2 (las dos ⌀9,00).");
    }

    private static void Distinta_clasificacion_no_agrupa_aunque_el_texto_coincida()
    {
        var dims = new[]
        {
            new DimensionMetadata("45°", DimensionClassification.Assembly),
            new DimensionMetadata("45°", DimensionClassification.Manufacturing),
        };
        if (SemanticRelationshipEngine.Discover(dims).Count != 0)
            throw new Exception("Mismo texto con distinta clasificación no debía agruparse.");
    }

    private static void Varios_grupos_se_devuelven_en_orden_de_primera_aparicion()
    {
        var dims = new[]
        {
            new DimensionMetadata("A", DimensionClassification.Manufacturing),
            new DimensionMetadata("B", DimensionClassification.Manufacturing),
            new DimensionMetadata("A", DimensionClassification.Manufacturing),
            new DimensionMetadata("B", DimensionClassification.Manufacturing),
        };
        var relationships = SemanticRelationshipEngine.Discover(dims);
        if (relationships.Count != 2)
            throw new Exception("Debían formarse dos grupos (A y B).");
        if (relationships[0].DimensionIndices[0] != 0 || relationships[1].DimensionIndices[0] != 1)
            throw new Exception("Los grupos debían devolverse en orden de primera aparición (A antes que B).");
    }
}
