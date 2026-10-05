using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas de la Semántica Documental (pla_sematica.md v3, Fase 3): compone
/// recomendaciones de cota (existentes) y de componente (nuevas) en una sola lista.</summary>
internal static class DocumentationSemanticEngineTests
{
    private static InventorComponentInfo Part(string fileName, double length, double width, double height) =>
        new() { FileName = fileName, Type = ComponentType.MachinedPart, Material = "S275", Quantity = 1,
                LengthMm = length, WidthMm = width, HeightMm = height };

    public static void Run()
    {
        Sin_repeticiones_no_hay_recomendaciones();
        Combina_recomendaciones_de_cota_y_de_componente();

        Console.WriteLine("Pruebas de la Semántica Documental (Fase 3): OK");
    }

    private static void Sin_repeticiones_no_hay_recomendaciones()
    {
        var components = new[] { Part("A.ipt", 100, 50, 10) };
        var dimensions = new[] { new DimensionMetadata("100", DimensionClassification.Manufacturing) };

        if (DocumentationSemanticEngine.Recommend(components, dimensions).Count != 0)
            throw new Exception("Sin patrones repetidos no debía haber recomendaciones.");
    }

    private static void Combina_recomendaciones_de_cota_y_de_componente()
    {
        var components = new[] { Part("A.ipt", 100, 50, 10), Part("B.ipt", 100, 50, 10) };
        var dimensions = new[]
        {
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
        };

        var recommendations = DocumentationSemanticEngine.Recommend(components, dimensions);
        if (recommendations.Count != 2)
            throw new Exception("Debían combinarse una recomendación de cota y una de componente.");
        if (!recommendations.Any(r => r.Action == SemanticRecommendationEngine.GroupPatternAction))
            throw new Exception("Faltaba la recomendación de patrón de cotas.");
        if (!recommendations.Any(r => r.Action == DocumentationSemanticEngine.GroupComponentAction))
            throw new Exception("Faltaba la recomendación de componente repetido.");
    }
}
