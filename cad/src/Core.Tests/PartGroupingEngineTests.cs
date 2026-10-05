using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

internal static class PartGroupingEngineTests
{
    public static void Run()
    {
        RunQuantityAggregationCase();
        RunDeterministicOrderCase();
        RunDistinctSignaturesStayApartCase();
    }

    // Dos piezas con la misma firma (mismo tipo, material y medidas) aunque vengan de ficheros
    // .ipt distintos deben caer en el mismo grupo, con la cantidad total sumada.
    private static void RunQuantityAggregationCase()
    {
        var a = MakePart("PiezaA.ipt", quantity: 2);
        var b = MakePart("PiezaB.ipt", quantity: 3);

        var groups = PartGroupingEngine.Group(new List<InventorComponentInfo> { a, b });

        if (groups.Count != 1)
            throw new Exception($"Se esperaba 1 grupo (misma firma), se obtuvieron {groups.Count}.");
        if (groups[0].TotalQuantity != 5)
            throw new Exception($"Se esperaba cantidad total 5, se obtuvo {groups[0].TotalQuantity}.");
        if (groups[0].Members.Count != 2)
            throw new Exception($"Se esperaban 2 miembros en el grupo, se obtuvieron {groups[0].Members.Count}.");
    }

    // El orden de entrada no debe afectar qué pieza queda como representante ni cuántos grupos
    // resultan — la representante es siempre la primera alfabéticamente por nombre de fichero.
    private static void RunDeterministicOrderCase()
    {
        var a = MakePart("A_Pieza.ipt");
        var b = MakePart("B_Pieza.ipt");

        var forward  = PartGroupingEngine.Group(new List<InventorComponentInfo> { a, b });
        var reversed = PartGroupingEngine.Group(new List<InventorComponentInfo> { b, a });

        if (forward.Count != 1 || reversed.Count != 1)
            throw new Exception("Ambos órdenes debían producir un único grupo (misma firma).");
        if (forward[0].Representative.FileName != "A_Pieza.ipt" || reversed[0].Representative.FileName != "A_Pieza.ipt")
            throw new Exception("La representante debía ser siempre la primera alfabéticamente, sin importar el orden de entrada.");
    }

    private static void RunDistinctSignaturesStayApartCase()
    {
        var steel    = MakePart("A.ipt", material: "Acero S275JR");
        var aluminum = MakePart("B.ipt", material: "Aluminio 6063");

        var groups = PartGroupingEngine.Group(new List<InventorComponentInfo> { steel, aluminum });

        if (groups.Count != 2)
            throw new Exception($"Materiales distintos debían quedar en grupos separados, se obtuvieron {groups.Count}.");
    }

    private static InventorComponentInfo MakePart(
        string fileName,
        ComponentType type = ComponentType.MachinedPart,
        string material = "Acero S275JR",
        double length = 100,
        double width = 50,
        double height = 10,
        int quantity = 1) => new()
        {
            FileName = fileName,
            FullPath = fileName,
            Type     = type,
            Material = material,
            LengthMm = length,
            WidthMm  = width,
            HeightMm = height,
            Quantity = quantity,
        };
}
