namespace InventorDrawingAutomation.Core.Models;

/// <summary>
/// Piezas detectadas por <see cref="Rules.PartGroupingEngine"/> como el mismo objeto físico
/// (mismo tipo, material y medidas) aunque procedan de ficheros .ipt distintos. La representante
/// (la primera por orden alfabético de fichero) es la que da la cara en la BOM; todo el grupo
/// comparte <see cref="InventorComponentInfo.ReferenceNumber"/> (ver <see cref="Rules.PartNumberer"/>)
/// y el resto de <see cref="Members"/> reutiliza su plano en vez de generar uno nuevo (ver
/// <see cref="Interfaces.IPartDrawingReuseTracker"/>).
/// </summary>
public sealed class PartGroup
{
    public required Rules.PartSignature Signature { get; init; }
    public required InventorComponentInfo Representative { get; init; }
    public required IReadOnlyList<InventorComponentInfo> Members { get; init; }

    /// <summary>Suma de <see cref="InventorComponentInfo.Quantity"/> de todos los miembros — la
    /// cantidad que debe mostrarse en el renglón único de la BOM.</summary>
    public int TotalQuantity => Members.Sum(m => m.Quantity);
}
