using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas del motor de relaciones de producto (pla_sematica.md v3, Fase 2): reutiliza
/// PartGroupingEngine (no reimplementa el agrupado) y solo traduce grupos de ≥2 miembros.</summary>
internal static class ProductRelationshipEngineTests
{
    private static InventorComponentInfo Part(string fileName, double length, double width, double height, string material = "S275") =>
        new() { FileName = fileName, Type = ComponentType.MachinedPart, Material = material, Quantity = 1,
                LengthMm = length, WidthMm = width, HeightMm = height };

    public static void Run()
    {
        Sin_repeticion_no_produce_relaciones();
        Piezas_con_la_misma_firma_forman_relacion();
        Grupo_de_un_solo_miembro_no_es_relacion();

        Console.WriteLine("Pruebas del motor de relaciones de producto (Fase 2): OK");
    }

    private static void Sin_repeticion_no_produce_relaciones()
    {
        var parts = new[] { Part("A.ipt", 100, 50, 10), Part("B.ipt", 200, 60, 15) };
        if (ProductRelationshipEngine.Discover(parts).Count != 0)
            throw new Exception("Sin piezas repetidas no debía haber relaciones.");
    }

    private static void Piezas_con_la_misma_firma_forman_relacion()
    {
        var parts = new[] { Part("A.ipt", 100, 50, 10), Part("B.ipt", 100, 50, 10) };
        var relationships = ProductRelationshipEngine.Discover(parts);

        if (relationships.Count != 1)
            throw new Exception("Dos piezas con la misma firma debían formar una relación.");
        if (relationships[0].Kind != ProductRelationshipKind.RepeatedComponent)
            throw new Exception("El tipo debía ser RepeatedComponent.");
        if (relationships[0].Members.Count != 2)
            throw new Exception("La relación debía incluir las dos piezas.");
    }

    private static void Grupo_de_un_solo_miembro_no_es_relacion()
    {
        var parts = new[] { Part("Unica.ipt", 300, 80, 20) };
        if (ProductRelationshipEngine.Discover(parts).Count != 0)
            throw new Exception("Un grupo de un solo miembro no es una relación.");
    }
}
