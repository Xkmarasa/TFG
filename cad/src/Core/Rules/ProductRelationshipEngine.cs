using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>Tipo de relación entre componentes de un ensamblaje (pla_sematica.md v3 §6,
/// "Relaciones"). Solo <see cref="RepeatedComponent"/> está implementado: es la única con señal
/// 100% real (<c>PartSignature</c>). "Contacto" ya lo resuelve <c>SemanticBridge.ContactDetector</c>
/// (Core/Layout, cajas 3D) y no se duplica aquí; "dependencia"/"simetría"/"referencia"/"montaje"
/// no tienen detector — no se fabrican sin evidencia.</summary>
public enum ProductRelationshipKind
{
    RepeatedComponent,
}

public sealed record ProductRelationship(
    ProductRelationshipKind Kind,
    IReadOnlyList<InventorComponentInfo> Members,
    string Reason);

/// <summary>
/// Motor de RELACIONES entre componentes de un ensamblaje (pla_sematica.md v3, Fase 2). No
/// reimplementa el agrupado: reutiliza <see cref="PartGroupingEngine"/> (regla de las tres
/// preguntas: "¿existe ya una solución? reutilízala") y solo traduce sus grupos de ≥2 miembros a
/// <see cref="ProductRelationship"/> — el mismo concepto de "patrón repetido" de
/// <see cref="SemanticRelationshipEngine"/> pero a nivel de COMPONENTE en vez de cota.
/// </summary>
public static class ProductRelationshipEngine
{
    public static IReadOnlyList<ProductRelationship> Discover(
        IReadOnlyList<InventorComponentInfo> parts, double toleranceMm = PartSignature.DefaultToleranceMm) =>
        PartGroupingEngine.Group(parts, toleranceMm)
            .Where(group => group.Members.Count >= 2)
            .Select(group => new ProductRelationship(
                ProductRelationshipKind.RepeatedComponent,
                group.Members,
                $"{group.Members.Count} componentes con la misma firma física " +
                $"({group.Representative.FileName}) — mismo objeto repetido."))
            .ToList();
}
