using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Motor de SEMÁNTICA DOCUMENTAL (pla_sematica.md v3, Fase 3): "transformar conocimiento
/// industrial en decisiones documentales". No decide vistas/escalas/distribución — esas
/// preguntas del plan (§7) exigen geometría de layout que esta capa de dominio puro no tiene
/// (las sigue resolviendo el Layout hoy; ver Fase 5 del plan, GATED). Lo que SÍ puede responder
/// con la señal real disponible es "Agrupaciones"/"Simplificación" (§7): compone
/// <see cref="ProductRelationshipEngine"/> (componentes repetidos) con
/// <see cref="SemanticRelationshipEngine"/>+<see cref="SemanticRecommendationEngine"/> (cotas
/// repetidas, ya implementados) en una única lista de recomendaciones — un componente repetido
/// se traduce en "Agrupar componente" con el mismo criterio de confianza (determinista, 1,0)
/// que las cotas repetidas.
/// </summary>
/// <summary>Recomendación documental unificada — deliberadamente MÁS SIMPLE que
/// <see cref="SemanticRecommendation"/> (sin índices): agrega tanto recomendaciones de cota
/// como de componente, dos dominios sin un índice común, así que no se fuerza un campo que solo
/// tendría sentido para uno de los dos (evita el olor de reutilizar un tipo con un campo que no
/// aplica a la mitad de sus casos).</summary>
public sealed record DocumentationRecommendation(string Action, double Confidence, string Reason);

public static class DocumentationSemanticEngine
{
    public const string GroupComponentAction = "Agrupar componente";

    public static IReadOnlyList<DocumentationRecommendation> Recommend(
        IReadOnlyList<InventorComponentInfo> components,
        IReadOnlyList<DimensionMetadata> dimensions)
    {
        var recommendations = new List<DocumentationRecommendation>();

        var dimensionRelationships = SemanticRelationshipEngine.Discover(dimensions);
        recommendations.AddRange(SemanticRecommendationEngine.Recommend(dimensionRelationships)
            .Select(r => new DocumentationRecommendation(r.Action, r.Confidence, r.Reason)));

        var componentRelationships = ProductRelationshipEngine.Discover(components);
        recommendations.AddRange(componentRelationships
            .Select(r => new DocumentationRecommendation(GroupComponentAction, Confidence: 1.0, r.Reason)));

        return recommendations;
    }
}
