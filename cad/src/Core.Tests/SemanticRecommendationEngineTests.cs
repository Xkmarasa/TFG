using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del motor de recomendaciones semánticas (pla_sematica.md Fase 4): traduce cada
/// relación RepeatedPattern en una recomendación "Agrupar patrón" con confianza 1,0
/// (detección determinista, sin calibración todavía).
/// </summary>
internal static class SemanticRecommendationEngineTests
{
    public static void Run()
    {
        Sin_relaciones_no_hay_recomendaciones();
        Patron_repetido_recomienda_agrupar_con_confianza_total();

        Console.WriteLine("Pruebas del motor de recomendaciones semánticas (Fase 4): OK");
    }

    private static void Sin_relaciones_no_hay_recomendaciones()
    {
        if (SemanticRecommendationEngine.Recommend(Array.Empty<SemanticRelationship>()).Count != 0)
            throw new Exception("Sin relaciones no debía haber recomendaciones.");
    }

    private static void Patron_repetido_recomienda_agrupar_con_confianza_total()
    {
        var dims = new[]
        {
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
            new DimensionMetadata("100", DimensionClassification.Manufacturing),
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
        };
        var relationships = SemanticRelationshipEngine.Discover(dims);
        var recommendations = SemanticRecommendationEngine.Recommend(relationships);

        if (recommendations.Count != 1)
            throw new Exception("Un grupo repetido debía producir exactamente una recomendación.");
        var recommendation = recommendations[0];
        if (recommendation.Action != SemanticRecommendationEngine.GroupPatternAction)
            throw new Exception("La acción recomendada debía ser 'Agrupar patrón'.");
        if (recommendation.Confidence != 1.0)
            throw new Exception("La confianza de una detección determinista debía ser 1,0.");
        if (!recommendation.DimensionIndices.Contains(0) || !recommendation.DimensionIndices.Contains(2))
            throw new Exception("La recomendación debía referenciar los mismos índices que la relación.");
    }
}
