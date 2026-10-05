using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del puente de relaciones/recomendaciones semánticas al informe de calidad
/// (pla_sematica.md Fase 5, 61ª): solo Estadísticas, nunca incidencias, y nunca pisa una clave
/// ya escrita por otro puente (mismo contrato que CalibrationReportBridge).
/// </summary>
internal static class SemanticReportBridgeTests
{
    public static void Run()
    {
        Sin_patrones_no_anade_estadisticas();
        Patron_repetido_anade_estadisticas_de_patron_y_recomendacion();
        No_pisa_una_clave_ya_escrita();

        Console.WriteLine("Pruebas del puente de informe semántico (Fase 5): OK");
    }

    private static void Sin_patrones_no_anade_estadisticas()
    {
        var report = new QualityReport { DrawingName = "P000.idw" };
        var dims = new[] { new DimensionMetadata("100", DimensionClassification.Manufacturing) };

        SemanticReportBridge.ApplyTo(report, dims);

        if (report.Statistics.Count != 0)
            throw new Exception("Sin patrones repetidos no debía añadirse ninguna estadística.");
        if (report.Issues.Count != 0)
            throw new Exception("El puente semántico nunca debe añadir incidencias, solo estadísticas.");
    }

    private static void Patron_repetido_anade_estadisticas_de_patron_y_recomendacion()
    {
        var report = new QualityReport { DrawingName = "P000.idw" };
        var dims = new[]
        {
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
        };

        SemanticReportBridge.ApplyTo(report, dims);

        if (!report.Statistics.ContainsKey("patron_semantico_1"))
            throw new Exception("Debía registrarse el patrón semántico nº1.");
        if (!report.Statistics.ContainsKey("recomendacion_semantica_1"))
            throw new Exception("Debía registrarse la recomendación semántica nº1.");
        if (!report.Statistics["recomendacion_semantica_1"].Contains(SemanticRecommendationEngine.GroupPatternAction))
            throw new Exception("La recomendación debía mencionar la acción 'Agrupar patrón'.");
    }

    private static void No_pisa_una_clave_ya_escrita()
    {
        var report = new QualityReport { DrawingName = "P000.idw" };
        report.Statistics["patron_semantico_1"] = "ya escrita por otro puente";
        var dims = new[]
        {
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
        };

        SemanticReportBridge.ApplyTo(report, dims);

        if (report.Statistics["patron_semantico_1"] != "ya escrita por otro puente")
            throw new Exception("El puente semántico no debía pisar una clave ya presente.");
    }
}
