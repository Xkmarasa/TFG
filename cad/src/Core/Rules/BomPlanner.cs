using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>Categoría de una línea de BOM a efectos de agrupación (plan_evolucion4.md F8).</summary>
public enum BomCategory { Fabricated, Commercial }

/// <summary>Una línea planificada de la lista de materiales: referencia (globo), ítem
/// (PartNumber o fichero), cantidad, material y si es comercial.</summary>
public sealed record BomLine(int Reference, string Item, int Quantity, string Material, BomCategory Category);

/// <summary>Lista de materiales PLANIFICADA (plan_evolucion4.md F8): las líneas ya ordenadas y
/// clasificadas, con los recuentos por categoría.</summary>
public sealed record BomPlan(IReadOnlyList<BomLine> Lines)
{
    public int FabricatedCount => Lines.Count(l => l.Category == BomCategory.Fabricated);
    public int CommercialCount => Lines.Count(l => l.Category == BomCategory.Commercial);

    public string Summary() =>
        $"{Lines.Count} línea(s): {FabricatedCount} de fabricación, {CommercialCount} comercial(es)";
}

/// <summary>
/// Motor INTELIGENTE de BOM (plan_evolucion4.md F8, "el sistema decidirá qué componentes deben
/// aparecer y en qué orden"): a partir de los componentes de un plano decide la lista de
/// materiales — clasifica cada uno en fabricación vs comercial/normalizado (por
/// <see cref="ComponentType"/>) y los ORDENA con la convención del delineante: primero lo que se
/// fabrica (por número de referencia), después los comerciales AGRUPADOS al final. Puro y
/// determinista; no toca Inventor. Es la LÓGICA de la BOM lista para que la generación del
/// despiece la consuma (hoy la tabla nativa de Inventor la produce sin este orden — cablearlo es
/// el siguiente paso, en la capa COM).
/// </summary>
public static class BomPlanner
{
    public static BomPlan Plan(IReadOnlyList<InventorComponentInfo> components)
    {
        var lines = components.Select(c => new BomLine(
            Reference: c.ReferenceNumber,
            Item: string.IsNullOrWhiteSpace(c.PartNumber) ? c.FileName : c.PartNumber,
            Quantity: c.Quantity <= 0 ? 1 : c.Quantity,
            Material: c.Material ?? "",
            Category: IsCommercial(c.Type) ? BomCategory.Commercial : BomCategory.Fabricated));

        // Fabricación primero (Commercial=false ordena antes que true), luego por referencia.
        // Determinista: a igual categoría+referencia, por ítem.
        var ordered = lines
            .OrderBy(l => l.Category == BomCategory.Commercial)
            .ThenBy(l => l.Reference)
            .ThenBy(l => l.Item, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new BomPlan(ordered);
    }

    /// <summary>Público desde la 86ª-ter: <see cref="PartNumberer"/> ejecuta este mismo criterio
    /// al numerar (fabricación primero, comerciales al final) — una sola definición.</summary>
    public static bool IsCommercial(ComponentType type) =>
        type is ComponentType.Commercial or ComponentType.StandardPart;
}
