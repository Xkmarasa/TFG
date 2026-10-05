using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// La cobertura de unión convertida en incidencias de informe: un plano de estructura con
/// tramos de montaje sin cota debe generar un error POR EJE afectado (accionable, no uno por
/// tramo), y las omisiones deliberadas (cortos) o cubiertas (dedup) no deben penalizar. Es el
/// cierre de la deuda de QA "E03 con 0 cotas puntuaba 100" (CONTEXTO 2026-07-06).
/// </summary>
internal static class UnionCoverageTests
{
    public static void Run()
    {
        RunFullyCoveredCase();
        RunMissingSegmentsCase();
        RunDeliberateOmissionsCase();
        RunMissingCountCase();
        RunProportionalWeightCase();
        Console.WriteLine("Pruebas de cobertura de unión: OK");
    }

    private static QualityReport NewReport() => new() { DrawingName = "E-test" };

    private static void RunFullyCoveredCase()
    {
        var coverage = new UnionCoverage();
        coverage.Expected[0] = 3; coverage.Placed[0] = 3;
        coverage.Expected[1] = 2; coverage.Placed[1] = 1; coverage.Dedup[1] = 1;

        var report = NewReport();
        coverage.ApplyTo(report);

        if (report.ErrorCount != 0)
            throw new Exception($"Cobertura completa no debe generar errores, pero generó {report.ErrorCount}.");
        if (!report.Statistics.ContainsKey("union_eje_x") || !report.Statistics.ContainsKey("union_eje_z"))
            throw new Exception("Faltan las estadísticas por eje de la cobertura de unión.");
    }

    private static void RunMissingSegmentsCase()
    {
        var coverage = new UnionCoverage();
        coverage.Expected[0] = 4; coverage.Placed[0] = 2; coverage.NoAnchor[0] = 2; // eje X con huecos
        coverage.Expected[1] = 3; coverage.NoView[1] = 3;                           // eje Y sin vista (caso E03)
        coverage.Expected[2] = 2; coverage.Placed[2] = 1; coverage.Failed[2] = 1;   // eje Z con cota rota

        var report = NewReport();
        coverage.ApplyTo(report);

        if (report.ErrorCount != 3)
            throw new Exception($"Se esperaba 1 error por eje con huecos (3), pero hubo {report.ErrorCount}.");
        if (report.Issues.Any(i => i.Category != UnionCoverage.Category))
            throw new Exception("Las incidencias deben llevar la categoría de cobertura de unión.");
    }

    private static void RunDeliberateOmissionsCase()
    {
        var coverage = new UnionCoverage();
        coverage.Expected[0] = 3; coverage.Placed[0] = 1; coverage.TooShort[0] = 1; coverage.Dedup[0] = 1;

        var report = NewReport();
        coverage.ApplyTo(report);

        if (report.ErrorCount != 0)
            throw new Exception("Tramos cortos (omitidos adrede) o cubiertos por dedup no deben contar como falta.");
    }

    // QA proporcional (40ª): el peso de la incidencia de cada eje es la FRACCIÓN de tramos
    // faltantes — eje totalmente vacío pesa 1 (el techo histórico), a medias pesa la mitad.
    private static void RunProportionalWeightCase()
    {
        var coverage = new UnionCoverage();
        coverage.Expected[0] = 14; coverage.Placed[0] = 12; coverage.NoAnchor[0] = 2; // 2/14
        coverage.Expected[1] = 4;  coverage.NoView[1] = 4;                            // 4/4 (E03)
        coverage.Expected[2] = 6;  coverage.Placed[2] = 3; coverage.NoAnchor[2] = 3;  // 3/6

        var report = NewReport();
        coverage.ApplyTo(report);

        var weights = report.Issues.Select(i => i.Weight).ToList();
        if (weights.Count != 3)
            throw new Exception($"Se esperaban 3 incidencias con peso, hubo {weights.Count}.");
        if (Math.Abs(weights[0] - 2.0 / 14.0) > 1e-9)
            throw new Exception($"Peso del eje X debía ser 2/14, fue {weights[0]:F3}.");
        if (Math.Abs(weights[1] - 1.0) > 1e-9)
            throw new Exception($"Un eje totalmente vacío debía pesar 1, fue {weights[1]:F3}.");
        if (Math.Abs(weights[2] - 0.5) > 1e-9)
            throw new Exception($"Peso del eje Z debía ser 0,5, fue {weights[2]:F3}.");

        // Las incidencias sin peso explícito (resto del QA) siguen pesando 1 — histórico intacto.
        report.AddError("solape", "texto pisado");
        if (Math.Abs(report.Issues[^1].Weight - 1.0) > 1e-9)
            throw new Exception("Una incidencia sin peso explícito debía pesar 1.");
    }

    private static void RunMissingCountCase()
    {
        var coverage = new UnionCoverage();
        coverage.NoAnchor[1] = 2; coverage.NoView[1] = 1; coverage.Failed[1] = 1;
        coverage.TooShort[1] = 5; coverage.Dedup[1] = 3; coverage.Placed[1] = 4;

        if (coverage.MissingCount(1) != 4)
            throw new Exception($"MissingCount debe sumar sin_ancla+sin_vista+error (4), pero dio {coverage.MissingCount(1)}.");
        if (coverage.MissingCount(0) != 0)
            throw new Exception("Un eje sin contadores debe tener 0 faltantes.");

        // 41ª (pata 3): un tramo SACRIFICADO por cruces también falta (la medida no está en el
        // plano) — cuenta en MissingCount y aparece en el resumen del eje.
        coverage.CrossingSkipped[1] = 2;
        if (coverage.MissingCount(1) != 6)
            throw new Exception($"MissingCount debe incluir los sacrificados por cruce (6), pero dio {coverage.MissingCount(1)}.");
        if (!coverage.DescribeAxis(1).Contains("cruce:2"))
            throw new Exception($"DescribeAxis debía mostrar cruce:2 — fue '{coverage.DescribeAxis(1)}'.");
    }
}
