using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del motor de informe de decisiones (plan_evolucion4.md F13 / plan_evolucion3.md F8,
/// 80ª): consolida las razones ya calculadas (dispersas en Estadísticas) en un informe ordenado;
/// no fabrica nada; sin razones → informe vacío. Puro y determinista.
/// </summary>
internal static class DecisionReportEngineTests
{
    public static void Run()
    {
        ConsolidaEnOrdenLasRazonesConocidas();
        AgregaRecomendacionesYAcciones();
        SinRazonesInformeVacio();

        Console.WriteLine("Pruebas del motor de informe de decisiones (F13): OK");
    }

    private static void ConsolidaEnOrdenLasRazonesConocidas()
    {
        var stats = new Dictionary<string, string>
        {
            ["diagnostico_causa"] = "Causa principal: 'solape'",
            ["plan_documental"] = "3 vistas, 1 detalle",
            ["intencion_documental"] = "fabricación [Machining]",
            ["documentos_recomendados"] = "Part + Inspection",
            ["cotas"] = "24", // no es de decisión → no debe aparecer
        };

        var report = DecisionReportEngine.Compose(stats);

        // Orden de lectura: composición, documentos, intención, diagnóstico.
        if (report.Entries.Count != 4)
            throw new Exception($"Debían consolidarse 4 decisiones conocidas (hubo {report.Entries.Count}).");
        if (report.Entries[0].Answer != "3 vistas, 1 detalle")
            throw new Exception("La composición (plan_documental) debía ir primera.");
        if (report.ToText().Contains("24"))
            throw new Exception("Las estadísticas que NO son decisiones no debían entrar en el informe.");
    }

    private static void AgregaRecomendacionesYAcciones()
    {
        var stats = new Dictionary<string, string>
        {
            ["plan_documental"] = "2 vistas",
            ["recomendacion_semantica_1"] = "Agrupar patrón (confianza 100%)",
            ["accion_sugerida_1"] = "zona saturada → crear detalle",
        };
        var report = DecisionReportEngine.Compose(stats);

        var recomendacion = report.Entries.SingleOrDefault(e => e.Question.Contains("recomienda"));
        if (recomendacion is null)
            throw new Exception("Las recomendaciones/acciones debían agregarse en una entrada.");
        if (!recomendacion.Answer.Contains("Agrupar patrón") || !recomendacion.Answer.Contains("crear detalle"))
            throw new Exception("La entrada de recomendaciones debía reunir recomendación y acción.");
    }

    private static void SinRazonesInformeVacio()
    {
        var report = DecisionReportEngine.Compose(new Dictionary<string, string> { ["cotas"] = "10" });
        if (!report.IsEmpty)
            throw new Exception("Sin claves de decisión, el informe debía quedar vacío (no inventar).");
    }
}
