using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Vuelca en la sección «Estadísticas:» del informe de calidad los patrones y recomendaciones
/// que descubren <see cref="SemanticRelationshipEngine"/>/<see cref="SemanticRecommendationEngine"/>
/// (pla_sematica.md Fase 5): mismo patrón que <c>CalibrationReportBridge</c> — Estadísticas,
/// NUNCA incidencias; el score no cambia, es información adicional para revisión humana y para
/// que un futuro Planner la consuma (Fase 6/7 aún no implementadas). Claves propias, no pisan
/// ninguna existente (regla del bridge de calibración).
/// </summary>
public static class SemanticReportBridge
{
    public static void ApplyTo(QualityReport report, IReadOnlyList<DimensionMetadata> keptDimensions)
    {
        var relationships = SemanticRelationshipEngine.Discover(keptDimensions);
        for (var i = 0; i < relationships.Count; i++)
        {
            var key = $"patron_semantico_{i + 1}";
            if (!report.Statistics.ContainsKey(key))
                report.Statistics[key] = relationships[i].Reason;
        }

        var recommendations = SemanticRecommendationEngine.Recommend(relationships);
        for (var i = 0; i < recommendations.Count; i++)
        {
            var key = $"recomendacion_semantica_{i + 1}";
            if (!report.Statistics.ContainsKey(key))
                report.Statistics[key] = $"{recommendations[i].Action} (confianza {recommendations[i].Confidence:P0}): {recommendations[i].Reason}";
        }
    }
}
