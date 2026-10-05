using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

internal static class PartNumbererTests
{
    public static void Run()
    {
        RunSharedReferenceNumberForIdenticalPartsCase();
        RunSequentialNumberingWithoutDuplicatesCase();
    }

    // Tres piezas con ficheros distintos pero la misma firma (mismo tipo, material y medidas)
    // deben recibir el MISMO ReferenceNumber — así comparten un único renglón de BOM y el mismo
    // número de globo. Una cuarta pieza con firma distinta debe recibir un número diferente.
    private static void RunSharedReferenceNumberForIdenticalPartsCase()
    {
        var a = MakePart("A_Pieza.ipt");
        var b = MakePart("B_Pieza.ipt");
        var c = MakePart("C_Pieza.ipt");
        var distinct = MakePart("D_Distinta.ipt", material: "Aluminio 6063");

        var components = new List<InventorComponentInfo> { a, b, c, distinct };
        PartNumberer.AssignReferenceNumbers(components);

        if (a.ReferenceNumber != b.ReferenceNumber || a.ReferenceNumber != c.ReferenceNumber)
            throw new Exception("Las tres piezas idénticas debían compartir el mismo ReferenceNumber.");

        if (distinct.ReferenceNumber == a.ReferenceNumber)
            throw new Exception("La pieza con firma distinta no debía compartir número con el grupo idéntico.");

        var distinctNumbers = components.Select(x => x.ReferenceNumber).Distinct().Count();
        if (distinctNumbers != 2)
            throw new Exception($"Se esperaban 2 números distintos (2 grupos), se obtuvieron {distinctNumbers}.");
    }

    // Sin piezas duplicadas, el comportamiento debe ser el mismo de siempre: numeración
    // secuencial 1..N en el orden de la lista (compatibilidad con el comportamiento previo).
    private static void RunSequentialNumberingWithoutDuplicatesCase()
    {
        var a = MakePart("A.ipt", material: "Acero S275JR");
        var b = MakePart("B.ipt", material: "Aluminio 6063");
        var c = MakePart("C.ipt", material: "Latón");

        var components = new List<InventorComponentInfo> { a, b, c };
        PartNumberer.AssignReferenceNumbers(components);

        if (a.ReferenceNumber != 1 || b.ReferenceNumber != 2 || c.ReferenceNumber != 3)
            throw new Exception("Sin duplicados, la numeración debía seguir siendo 1, 2, 3 en orden de lista.");
    }

    private static InventorComponentInfo MakePart(
        string fileName,
        ComponentType type = ComponentType.MachinedPart,
        string material = "Acero S275JR",
        double length = 100,
        double width = 50,
        double height = 10) => new()
        {
            FileName = fileName,
            FullPath = fileName,
            Type     = type,
            Material = material,
            LengthMm = length,
            WidthMm  = width,
            HeightMm = height,
            Quantity = 1,
        };
}
