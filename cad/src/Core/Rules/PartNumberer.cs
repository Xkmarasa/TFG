using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Asigna números de referencia correlativos a las piezas de un ensamblaje. Antes de numerar,
/// agrupa las piezas por <see cref="PartSignature"/> (mismo tipo, material y medidas): varias
/// piezas detectadas como el mismo objeto físico —aunque procedan de ficheros .ipt distintos—
/// reciben el MISMO número, así comparten un único renglón en la tabla de piezas
/// (<c>DrawingCreator.AddPartsListTable</c>, que colapsa las filas por
/// <see cref="InventorComponentInfo.ReferenceNumber"/>) y el mismo número en los globos del plano
/// de conjunto/despiece. El nombre del fichero de plano individual de cada pieza sigue siendo el
/// suyo propio (ver <see cref="Interfaces.IPartDrawingReuseTracker"/> para la reutilización del
/// contenido de ese plano entre piezas del mismo grupo).
/// </summary>
public static class PartNumberer
{
    /// <summary>F1a (86ª-ter): la numeración EJECUTA el orden del <see cref="BomPlanner"/> —
    /// fabricación primero, comerciales/normalizados agrupados AL FINAL (convención del
    /// delineante). Como la tabla nativa y los globos colapsan/ordenan por
    /// <c>ReferenceNumber</c>, numerar en ese orden ES ordenar la BOM real.
    /// REVERT: false → numeración por orden de aparición (comportamiento previo).</summary>
    public static bool EnableBomOrder = true;

    public static void AssignReferenceNumbers(
        IReadOnlyList<InventorComponentInfo> components,
        double toleranceMm = PartSignature.DefaultToleranceMm)
    {
        var groups = PartGroupingEngine.Group(components, toleranceMm);

        if (EnableBomOrder)
        {
            // OrderBy es ESTABLE: dentro de cada categoría se conserva el orden del agrupador
            // (alfabético por representante, el de siempre) — solo los comerciales van al final.
            groups = groups
                .OrderBy(g => BomPlanner.IsCommercial(g.Members[0].Type))
                .ToList();
        }

        for (var i = 0; i < groups.Count; i++)
        {
            var referenceNumber = i + 1;
            foreach (var member in groups[i].Members)
                member.ReferenceNumber = referenceNumber;
        }
    }

    /// <summary>
    /// Igual, pero para estructuras: numera <see cref="StructureInfo.ReferenceNumber"/> y lo
    /// sincroniza en <see cref="StructureInfo.Info"/> (que es lo que consume
    /// <c>DrawingCreator.CreateAssemblyOverviewDrawing</c> para los globos). Las estructuras NO se
    /// agrupan por firma: cada subensamblaje de primer nivel mantiene su propio número (skill
    /// Assembly Hierarchy: "cada ensamblaje tiene su propia BOM; las listas nunca se mezclan").
    /// </summary>
    public static void AssignReferenceNumbers(IReadOnlyList<StructureInfo> structures)
    {
        for (var i = 0; i < structures.Count; i++)
        {
            structures[i].ReferenceNumber = i + 1;
            structures[i].Info.ReferenceNumber = i + 1;
        }
    }
}
