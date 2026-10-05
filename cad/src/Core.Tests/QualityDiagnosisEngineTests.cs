using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas del motor de diagnóstico (pla_sematica.md v3, Fase 7): agrega incidencias
/// ya existentes, nunca las modifica ni añade nuevas.</summary>
internal static class QualityDiagnosisEngineTests
{
    public static void Run()
    {
        Sin_incidencias_no_hay_diagnostico();
        Agrupa_por_categoria_y_gravedad();
        El_resumen_prioriza_error_sobre_warning();
        ApplyTo_escribe_solo_estadisticas_sin_tocar_score();
        ApplyTo_no_escribe_en_plano_limpio_ni_pisa_claves();

        Console.WriteLine("Pruebas del motor de diagnóstico (Fase 7): OK");
    }

    private static void Sin_incidencias_no_hay_diagnostico()
    {
        var report = new QualityReport { DrawingName = "P000.idw" };
        if (QualityDiagnosisEngine.Diagnose(report).Count != 0)
            throw new Exception("Sin incidencias no debía haber diagnóstico.");
        if (QualityDiagnosisEngine.Summarize(report) != "")
            throw new Exception("Sin incidencias el resumen debía ser vacío.");
    }

    private static void Agrupa_por_categoria_y_gravedad()
    {
        var report = new QualityReport { DrawingName = "P000.idw" };
        report.AddError("Solape", "solape 1", weight: 1.0);
        report.AddError("Solape", "solape 2", weight: 0.5);
        report.AddWarning("Redundancia", "cota repetida");

        var diagnoses = QualityDiagnosisEngine.Diagnose(report);
        if (diagnoses.Count != 2)
            throw new Exception("Debían agruparse dos categorías distintas.");

        var solape = diagnoses.First(d => d.Category == "Solape");
        if (solape.Count != 2 || solape.TotalWeight != 1.5)
            throw new Exception("El grupo Solape debía tener 2 incidencias y peso total 1,5.");
    }

    private static void El_resumen_prioriza_error_sobre_warning()
    {
        var report = new QualityReport { DrawingName = "P000.idw" };
        report.AddWarning("Redundancia", "cota repetida");
        report.AddError("Solape", "solape crítico");

        var summary = QualityDiagnosisEngine.Summarize(report);
        if (!summary.Contains("Solape"))
            throw new Exception("El resumen debía priorizar el Error (Solape) sobre el Warning.");
    }

    // Contrato del cableado (70ª): SOLO Estadísticas, score y nº de incidencias intactos.
    private static void ApplyTo_escribe_solo_estadisticas_sin_tocar_score()
    {
        var report = new QualityReport { DrawingName = "P000.idw", OverallScore = 88 };
        report.AddError("Solape", "solape 1", weight: 1.0);
        report.AddError("Solape", "solape 2", weight: 0.5);
        report.AddWarning("Redundancia", "cota repetida");
        var issuesBefore = report.Issues.Count;

        QualityDiagnosisEngine.ApplyTo(report);

        if (report.OverallScore != 88)
            throw new Exception("ApplyTo NO debe tocar el score.");
        if (report.Issues.Count != issuesBefore)
            throw new Exception("ApplyTo NO debe añadir ni quitar incidencias.");
        if (!report.Statistics.TryGetValue("diagnostico_causa", out var causa) || !causa.Contains("Solape"))
            throw new Exception("Debía escribir 'diagnostico_causa' con la causa dominante (Solape).");
        if (!report.Statistics.ContainsKey("diagnostico_causa_1") ||
            !report.Statistics.ContainsKey("diagnostico_causa_2"))
            throw new Exception("Debía escribir las causas numeradas (2 categorías presentes).");
    }

    private static void ApplyTo_no_escribe_en_plano_limpio_ni_pisa_claves()
    {
        var limpio = new QualityReport { DrawingName = "P000.idw" };
        QualityDiagnosisEngine.ApplyTo(limpio);
        if (limpio.Statistics.Count != 0)
            throw new Exception("En un plano sin incidencias ApplyTo no debe escribir nada.");

        var report = new QualityReport { DrawingName = "P000.idw" };
        report.AddError("Solape", "solape 1");
        report.Statistics["diagnostico_causa"] = "VALOR PREVIO";
        QualityDiagnosisEngine.ApplyTo(report);
        if (report.Statistics["diagnostico_causa"] != "VALOR PREVIO")
            throw new Exception("ApplyTo no debe pisar una clave 'diagnostico_causa' ya existente.");
    }
}
