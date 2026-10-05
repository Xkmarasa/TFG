using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.VirtualDrafter;

/// <summary>Una recomendación del Virtual Drafter: el aspecto documental/de acotado, el valor
/// recomendado, la confianza y la política que lo respalda (explicable, Principio 1).</summary>
public sealed record DraftingRecommendation(string Aspect, string Value, double Confidence, string PolicyId);

/// <summary>
/// El PLAN recomendado por el Virtual Drafter para un componente
/// (PLAN_ACCION/EVOLUCION_IDES_REMANENTE Fase 9 / §5): «desde el modelo, decide qué documentar»
/// — pero como DECISIONES respaldadas por conocimiento, no cotas. Separado en la parte de DOCUMENTO
/// (vistas/iso) y la de ACOTADO (categorías/orden), cada una con su recomendación explicable.
/// </summary>
public sealed record DraftingPlanRecommendation(
    string Family,
    ComponentFunction Function,
    IReadOnlyList<DraftingRecommendation> Document,
    IReadOnlyList<DraftingRecommendation> Drafting)
{
    public bool IsEmpty => Document.Count == 0 && Drafting.Count == 0;

    public string Summary() =>
        IsEmpty
            ? $"[{Family}/{Function}] sin recomendaciones (conocimiento insuficiente)"
            : $"[{Family}/{Function}] documento: " +
              string.Join(", ", Document.Select(d => $"{d.Aspect}={d.Value}")) +
              " | acotado: " + string.Join(", ", Drafting.Select(d => $"{d.Aspect}={d.Value}"));
}

/// <summary>
/// VIRTUAL DRAFTER v1 (PLAN_ACCION Fase 9 / EVOLUCION_IDES_REMANENTE §5): el motor de DECISIÓN del
/// Delineante Virtual. Dado el conocimiento aprendido (<see cref="PolicyRepository"/>) y un
/// componente (familia + función), produce el plan RECOMENDADO — qué vistas, si isométrica, qué
/// categorías de cota — cada decisión respaldada por su política. Compone el
/// <see cref="PolicyEngine"/> (que ya resuelve el <see cref="DecisionContext"/>) y clasifica sus
/// decisiones en documento vs acotado. Puro y determinista.
///
/// ⚠️ **NO cambia la generación**: es un RECOMENDADOR. Que el generador CONSUMA este plan (decida
/// las vistas/cotas desde aquí en vez del perfil) cambia la salida del generador ya calibrado y está
/// GATED a una corrida de validación (PENDIENTES §I2/V5). Hoy se usa como explicabilidad/medida.
/// </summary>
public static class VirtualDrafterEngine
{
    public static DraftingPlanRecommendation Plan(PolicyRepository repo, string family, ComponentFunction function)
    {
        var context = PolicyEngine.Resolve(repo, family, function);

        var document = new List<DraftingRecommendation>();
        var drafting = new List<DraftingRecommendation>();
        foreach (var d in context.Decisions)
        {
            // El Aspect del PolicyDecision es "Dominio:antecedente" — separa documento vs acotado.
            var rec = new DraftingRecommendation(d.Aspect, d.Value, d.Confidence, d.PolicyId);
            if (d.Aspect.StartsWith(nameof(PolicyDomain.Document), StringComparison.Ordinal))
                document.Add(rec);
            else
                drafting.Add(rec);
        }

        return new DraftingPlanRecommendation(family, function, document, drafting);
    }
}
