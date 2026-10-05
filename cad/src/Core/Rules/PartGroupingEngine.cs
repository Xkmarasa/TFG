using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Agrupa una lista de piezas — siempre dentro del mismo ámbito de BOM (una estructura o el
/// conjunto de piezas sueltas; nunca mezcla piezas de estructuras distintas, ver skill Assembly
/// Hierarchy: "cada ensamblaje tiene su propia BOM") — por <see cref="PartSignature"/>: instancias
/// del mismo objeto físico, aunque vengan de ficheros distintos, quedan en el mismo
/// <see cref="PartGroup"/>.
/// </summary>
public static class PartGroupingEngine
{
    public static List<PartGroup> Group(
        IReadOnlyList<InventorComponentInfo> parts,
        double toleranceMm = PartSignature.DefaultToleranceMm)
    {
        return parts
            .Select(part => (Part: part, Signature: PartSignature.From(part, toleranceMm)))
            .GroupBy(x => x.Signature)
            .Select(g =>
            {
                var members = g
                    .Select(x => x.Part)
                    .OrderBy(p => p.FileName, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                return new PartGroup
                {
                    Signature = g.Key,
                    Representative = members[0],
                    Members = members,
                };
            })
            .OrderBy(group => group.Representative.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
