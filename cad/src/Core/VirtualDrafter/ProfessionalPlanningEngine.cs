using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.VirtualDrafter;

/// <summary>
/// EL PLAN PROFESIONAL de un componente (PLAN v3 «Delineante Virtual» FASE 12: «no generará cotas —
/// generará un PLAN»): lo que un delineante decidiría ANTES de dibujar, compuesto desde el
/// conocimiento aprendido. Cada campo null/vacío = el conocimiento no alcanza a decidirlo (el
/// perfil vigente manda ahí; Principio 1: nunca se inventa). Es una RECOMENDACIÓN explicable —
/// que la generación lo CONSUMA sigue gated a corrida (I2/E2), igual que el Virtual Drafter.
/// </summary>
public sealed record ProfessionalPlan(
    string Family,
    ComponentFunction Function,
    EngineeringContext? Context,               // el diagnóstico del producto (SEMANA 2 / FASE 11)
    bool? IncludeIsometric,                    // documento: ¿iso? (política uso-isometrica)
    int? RecommendedViewCount,                 // documento: nº de vistas (política numero-vistas)
    string? PreferredDatum,                    // referencias: desde dónde mide la familia
    IReadOnlyList<DimensionClassification> DimensionOrder,   // estrategia: secuencia de acotación
    double OrderConfidence,
    IReadOnlyList<DraftingRecommendation> Drafting,          // resto de recomendaciones de acotado
    IReadOnlyList<string> Notes)
{
    public bool IsEmpty =>
        IncludeIsometric is null && RecommendedViewCount is null &&
        PreferredDatum is null && DimensionOrder.Count == 0 && Drafting.Count == 0;

    /// <summary>El plan en el formato del PLAN v3 (FASE 12): legible, campo a campo.</summary>
    public string ToReport()
    {
        var lines = new List<string> { $"=== Plan Profesional — [{Family}/{Function}] ===" };
        if (Context is { } c) lines.Add($"Producto: {c.Summary()}");
        if (IsEmpty)
        {
            lines.Add("Sin conocimiento suficiente para planificar (el perfil vigente manda).");
            return string.Join(Environment.NewLine, lines);
        }
        if (IncludeIsometric is { } iso) lines.Add($"Isométrica: {(iso ? "sí" : "no")}");
        if (RecommendedViewCount is { } v) lines.Add($"Vistas: {v}");
        if (PreferredDatum is { } d) lines.Add($"Datum preferido: {d}");
        if (DimensionOrder.Count > 0)
            lines.Add(FormattableString.Invariant(
                $"Orden de acotación: {string.Join(" → ", DimensionOrder)} (confianza {OrderConfidence:P0})"));
        foreach (var r in Drafting)
            lines.Add(FormattableString.Invariant(
                $"Acotado: {r.Aspect} = {r.Value} ({r.Confidence:P0}, política {r.PolicyId})"));
        foreach (var n in Notes) lines.Add($"  · {n}");
        return string.Join(Environment.NewLine, lines);
    }
}

/// <summary>
/// PROFESSIONAL PLANNING ENGINE (PLAN v3 FASE 12, «la pieza central»): compone TODO el conocimiento
/// ya existente en un único plan — el <see cref="DocumentStrategyEngine"/> (documento: iso/vistas),
/// la <see cref="ProfessionalStrategyLibrary"/> (datum y secuencia de la familia), el
/// <see cref="VirtualDrafterEngine"/> (recomendaciones de acotado con su política) y el
/// <see cref="EngineeringContext"/> (comprender el producto antes de documentarlo). No re-mina ni
/// re-decide: PROYECTA el conocimiento en el formato del plan. Puro y determinista.
/// «El Layout únicamente ejecutará este plan» = FASE 12 plena, gated a corrida (E2/E3).
/// </summary>
public static class ProfessionalPlanningEngine
{
    public static ProfessionalPlan Plan(
        PolicyRepository policies,
        ProfessionalStrategyLibrary library,
        string family,
        ComponentFunction function,
        EngineeringContext? context = null)
    {
        var document = DocumentStrategyEngine.Decide(policies, family);
        var strategy = library.OfFamily(family);
        var drafter = VirtualDrafterEngine.Plan(policies, family, function);

        var notes = new List<string>(document.Notes);
        if (strategy is { } s && s.Support > 0)
            notes.Add($"estrategia de familia sobre {s.Support} plano(s) observado(s)");

        return new ProfessionalPlan(
            Family: family,
            Function: function,
            Context: context,
            IncludeIsometric: document.IncludeIsometric,
            RecommendedViewCount: document.RecommendedViewCount,
            PreferredDatum: strategy?.PreferredDatum,
            DimensionOrder: strategy?.Sequence ?? Array.Empty<DimensionClassification>(),
            OrderConfidence: strategy?.SequenceConfidence ?? 0,
            Drafting: drafter.Drafting,
            Notes: notes);
    }
}
