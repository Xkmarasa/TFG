using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Huella de una pieza como objeto físico: mismo tipo, mismo material y mismas medidas dentro de
/// una tolerancia, aunque procedan de ficheros .ipt distintos (p.ej. dos pletinas cortadas
/// iguales guardadas con nombres diferentes). Dos piezas con la misma firma se tratan como el
/// mismo objeto para BOM, globos y reutilización de plano (ver <see cref="PartGroupingEngine"/>
/// y <see cref="Interfaces.IPartDrawingReuseTracker"/>).
///
/// Las tres dimensiones del bounding box se comparan ORDENADAS, no eje a eje: dependen de cómo
/// esté rotada cada ocurrencia en el ensamblaje, así que una pieza insertada girada 90° tendría
/// Length y Width intercambiados pero sigue siendo la misma pieza. El espesor (ThicknessMm) es
/// una propiedad de diseño real (lectura directa de Inventor, no del bounding box) y se compara
/// aparte, sin ordenar.
/// </summary>
public sealed record PartSignature(
    ComponentType Type,
    string NormalizedMaterial,
    double ThicknessBucket,
    double DimBucket1,
    double DimBucket2,
    double DimBucket3)
{
    public const double DefaultToleranceMm = 0.5;

    public static PartSignature From(InventorComponentInfo component, double toleranceMm = DefaultToleranceMm)
    {
        if (toleranceMm <= 0)
            throw new ArgumentOutOfRangeException(nameof(toleranceMm), "La tolerancia debe ser positiva.");

        var dims = new[] { component.LengthMm, component.WidthMm, component.HeightMm };
        Array.Sort(dims);

        return new PartSignature(
            component.Type,
            NormalizeMaterial(component.Material),
            Bucket(component.ThicknessMm, toleranceMm),
            Bucket(dims[0], toleranceMm),
            Bucket(dims[1], toleranceMm),
            Bucket(dims[2], toleranceMm));
    }

    private static string NormalizeMaterial(string material) =>
        string.Join(' ', (material ?? string.Empty)
            .Trim()
            .ToUpperInvariant()
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static double Bucket(double valueMm, double toleranceMm) =>
        Math.Round(valueMm / toleranceMm) * toleranceMm;
}
