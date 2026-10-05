namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Recomendación de planificación derivada de una <see cref="SemanticRelationship"/>
/// (pla_sematica.md §9, Fase 4). Su salida NO modifica Inventor ni ninguna decisión existente —
/// es una sugerencia para que un futuro Planner (Fase 5) o un revisor humano la lea, igual que
/// <c>QualityActionAdvisor</c> SOLO propone (skill: la misma disciplina, medir → proponer →
/// decidir con corrida).
/// </summary>
public sealed record SemanticRecommendation(
    string Action,
    double Confidence,
    string Reason,
    IReadOnlyList<int> DimensionIndices);

/// <summary>
/// Motor de RECOMENDACIONES semánticas (pla_sematica.md Fase 4): traduce las relaciones que
/// descubre <see cref="SemanticRelationshipEngine"/> a una acción de planificación con nombre.
/// Hoy solo traduce <see cref="SemanticRelationshipKind.RepeatedPattern"/> → "Agrupar patrón"
/// (plan §8, primer ejemplo): es la única relación implementada, así que es la única
/// recomendación honesta. <see cref="SemanticRecommendation.Confidence"/> = 1,0 aquí porque la
/// detección es DETERMINISTA (mismo texto + misma clasificación, sin ambigüedad) — no hay
/// incertidumbre que calibrar todavía; si en el futuro se agrupa por criterios con ruido
/// (geometría aproximada, similitud), la confianza pasará a depender de una corrida como el
/// resto del sistema de calibración.
/// </summary>
public static class SemanticRecommendationEngine
{
    public const string GroupPatternAction = "Agrupar patrón";

    public static IReadOnlyList<SemanticRecommendation> Recommend(IReadOnlyList<SemanticRelationship> relationships) =>
        relationships
            .Where(r => r.Kind == SemanticRelationshipKind.RepeatedPattern)
            .Select(r => new SemanticRecommendation(GroupPatternAction, Confidence: 1.0, r.Reason, r.DimensionIndices))
            .ToList();
}
