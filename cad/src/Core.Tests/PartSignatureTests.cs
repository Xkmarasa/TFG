using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

internal static class PartSignatureTests
{
    public static void Run()
    {
        RunOrientationIndependenceCase();
        RunToleranceBucketCase();
        RunMaterialNormalizationCase();
        RunDifferentMaterialCase();
        RunDifferentTypeCase();
        RunThicknessDifferenceCase();
    }

    // Una pieza insertada girada 90° tiene Length y Width intercambiados en el bounding box de
    // mundo, pero sigue siendo físicamente la misma pieza: la firma debe ser idéntica.
    private static void RunOrientationIndependenceCase()
    {
        var upright = MakePart("A.ipt", length: 500, width: 200, height: 50);
        var rotated = MakePart("B.ipt", length: 200, width: 500, height: 50);

        if (PartSignature.From(upright) != PartSignature.From(rotated))
            throw new Exception("Dos piezas con las mismas medidas en distinto orden (rotadas) debían tener la misma firma.");
    }

    // Con tolerancia 1.0 mm: 100.1 y 100.4 caen en el mismo cubo (mismo redondeo) y deben
    // fusionarse; 100.4 y 101.4 caen en cubos contiguos y NO deben fusionarse — límite conocido
    // del bucketing (no es una bola métrica real), documentado aquí en vez de dejarlo implícito.
    private static void RunToleranceBucketCase()
    {
        const double tol = 1.0;

        var a = MakePart("A.ipt", length: 100.1, width: 10, height: 10);
        var b = MakePart("B.ipt", length: 100.4, width: 10, height: 10);
        var c = MakePart("C.ipt", length: 101.4, width: 10, height: 10);

        if (PartSignature.From(a, tol) != PartSignature.From(b, tol))
            throw new Exception("100.1 y 100.4 debían caer en el mismo cubo de tolerancia (1.0 mm).");

        if (PartSignature.From(b, tol) == PartSignature.From(c, tol))
            throw new Exception("100.4 y 101.4 no debían fusionarse (cubos de tolerancia contiguos).");
    }

    private static void RunMaterialNormalizationCase()
    {
        var a = MakePart("A.ipt", material: "Acero S275JR");
        var b = MakePart("B.ipt", material: "  acero s275jr  ");
        var c = MakePart("C.ipt", material: "ACERO   S275JR");

        if (PartSignature.From(a) != PartSignature.From(b) || PartSignature.From(a) != PartSignature.From(c))
            throw new Exception("Variantes de mayúsculas/espacios del mismo material debían normalizar a la misma firma.");
    }

    private static void RunDifferentMaterialCase()
    {
        var steel    = MakePart("A.ipt", material: "Acero S275JR");
        var aluminum = MakePart("B.ipt", material: "Aluminio 6063");

        if (PartSignature.From(steel) == PartSignature.From(aluminum))
            throw new Exception("Materiales distintos no debían producir la misma firma aunque coincidan tipo y medidas.");
    }

    private static void RunDifferentTypeCase()
    {
        var shaft   = MakePart("A.ipt", type: ComponentType.Shaft);
        var profile = MakePart("B.ipt", type: ComponentType.Profile);

        if (PartSignature.From(shaft) == PartSignature.From(profile))
            throw new Exception("Tipos de componente distintos no debían producir la misma firma aunque coincidan material y medidas.");
    }

    // ThicknessMm es una propiedad de diseño real (chapa), no del bounding box: una diferencia de
    // espesor por encima de la tolerancia debe romper la coincidencia aunque el resto encaje.
    private static void RunThicknessDifferenceCase()
    {
        var thin  = MakePart("A.ipt", thickness: 2.0);
        var thick = MakePart("B.ipt", thickness: 5.0);

        if (PartSignature.From(thin) == PartSignature.From(thick))
            throw new Exception("Espesores distintos no debían producir la misma firma.");
    }

    private static InventorComponentInfo MakePart(
        string fileName,
        ComponentType type = ComponentType.MachinedPart,
        string material = "Acero S275JR",
        double length = 100,
        double width = 50,
        double height = 10,
        double thickness = 0,
        int quantity = 1) => new()
        {
            FileName  = fileName,
            FullPath  = fileName,
            Type      = type,
            Material  = material,
            LengthMm  = length,
            WidthMm   = width,
            HeightMm  = height,
            ThicknessMm = thickness,
            Quantity  = quantity,
        };
}
