using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del parser del resumen agregado (mejora 36ª): ida-y-vuelta contra el formato REAL de
/// <see cref="QualityReport.ToText"/> (si ToText cambia de formato, esto lo detecta) y orden de
/// revisión peor-primero.
/// </summary>
internal static class QualityRunSummaryTests
{
    public static void Run()
    {
        // 1. Ida-y-vuelta: un QualityReport real → ToText → Parse recupera los datos clave.
        var report = new QualityReport { DrawingName = "P010.idw" };
        report.OverallScore = 87;
        report.AddError("tabla-colocacion", "La tabla sobresale del borde útil.");
        report.AddError("fuera-de-hoja", "Texto de '1800' fuera del borde.");
        report.AddWarning("solape-tabla", "El texto de 'R10' pisa la tabla.");
        report.AddWarning("solape-tabla", "El texto de 'R2' pisa la tabla.");
        report.AddInfo("cobertura", "cobertura_agujeros_pct: 100");
        report.Statistics["cotas"] = "24";
        report.Statistics["leader_longitud_media_mm"] = "77,0";
        report.Statistics["densidad_anotaciones"] = "4 %";

        var parsed = QualityReportText.Parse(@"Piezas\P010.idw.quality.txt", report.ToText())
            ?? throw new Exception("Parse devolvió null para un informe válido.");

        if (parsed.DrawingName != "P010.idw") throw new Exception($"Nombre mal parseado: '{parsed.DrawingName}'.");
        if (parsed.Score != 87) throw new Exception($"Score mal parseado: {parsed.Score}.");
        if (parsed.ErrorCount != 2) throw new Exception($"Errores mal parseados: {parsed.ErrorCount}.");
        if (parsed.WarningCount != 2) throw new Exception($"Warnings mal parseados: {parsed.WarningCount}.");
        if (!parsed.ErrorCategories.SequenceEqual(new[] { "tabla-colocacion", "fuera-de-hoja" }))
            throw new Exception($"Categorías de error mal parseadas: {string.Join(",", parsed.ErrorCategories)}.");
        if (!parsed.WarningCategories.SequenceEqual(new[] { "solape-tabla" }))
            throw new Exception("Las categorías de warning repetidas deben quedar deduplicadas.");

        // Sección Estadísticas (45ª): clave→valor en crudo, sin convertir.
        if (parsed.Statistics is null) throw new Exception("Las estadísticas debían parsearse.");
        if (parsed.Statistics["cotas"] != "24" ||
            parsed.Statistics["leader_longitud_media_mm"] != "77,0" ||
            parsed.Statistics["densidad_anotaciones"] != "4 %")
            throw new Exception($"Estadísticas mal parseadas: {string.Join(",", parsed.Statistics)}.");

        // 1b. Warnings de reglas PROFESIONALES (`pro-*`): cuentan en WarningCount pero el
        // parser los separa en ProWarningCount (el banco los excluye del gating).
        var proReport = new QualityReport { DrawingName = "P020.idw" };
        proReport.AddWarning("solape", "warning normal");
        proReport.AddWarning("pro-estilo-lineas", "auxiliar kilométrica");
        proReport.AddWarning("pro-tolerancias", "toleradas dispersas");
        var proParsed = QualityReportText.Parse("x", proReport.ToText())
            ?? throw new Exception("Parse devolvió null para el informe con avisos pro.");
        if (proParsed.WarningCount != 3 || proParsed.ProWarningCount != 2)
            throw new Exception($"Esperaba 3 warnings (2 pro), obtuve {proParsed.WarningCount} ({proParsed.ProWarningCount} pro).");

        // 1c. Los avisos de QA SEMÁNTICO (`sem-*`, 71ª) también son NO-GATING: cuentan en
        // WarningCount pero se excluyen del gating igual que los `pro-*` (mismo ProWarningCount).
        var semReport = new QualityReport { DrawingName = "P030.idw" };
        semReport.AddWarning("solape", "warning normal gating");
        semReport.AddWarning("sem-interfaz-oculta", "interfaz funcional omitida");
        var semParsed = QualityReportText.Parse("x", semReport.ToText())
            ?? throw new Exception("Parse devolvió null para el informe con avisos sem.");
        if (semParsed.WarningCount != 2 || semParsed.ProWarningCount != 1)
            throw new Exception($"Un aviso sem- debía contar como no-gating: {semParsed.WarningCount} warnings, {semParsed.ProWarningCount} no-gating.");

        // 1d. Los avisos de QA FUNCIONAL (`fun-*`, 85ª-bis) también son NO-GATING.
        var funReport = new QualityReport { DrawingName = "P040.idw" };
        funReport.AddWarning("solape", "warning normal gating");
        funReport.AddWarning("fun-rosca-sin-cota", "roscados 3D sin cota de rosca");
        var funParsed = QualityReportText.Parse("x", funReport.ToText())
            ?? throw new Exception("Parse devolvió null para el informe con avisos fun.");
        if (funParsed.WarningCount != 2 || funParsed.ProWarningCount != 1)
            throw new Exception($"Un aviso fun- debía contar como no-gating: {funParsed.WarningCount} warnings, {funParsed.ProWarningCount} no-gating.");

        // 2. Texto ajeno/corrupto → null, sin lanzar.
        if (QualityReportText.Parse("x", "esto no es un quality report") != null)
            throw new Exception("Un texto ajeno debía parsear a null.");
        if (QualityReportText.Parse("x", "") != null)
            throw new Exception("Un texto vacío debía parsear a null.");

        // 3. Orden de revisión: peor score primero; a igual score, más errores primero.
        var a = new QualitySummaryEntry("a", "A", 100, 0, 0, Array.Empty<string>(), Array.Empty<string>());
        var b = new QualitySummaryEntry("b", "B", 87, 2, 1, Array.Empty<string>(), Array.Empty<string>());
        var c = new QualitySummaryEntry("c", "C", 87, 0, 5, Array.Empty<string>(), Array.Empty<string>());
        var d = new QualitySummaryEntry("d", "D", 94, 1, 0, Array.Empty<string>(), Array.Empty<string>());

        var ordered = QualityReportText.OrderForReview(new[] { a, b, c, d });
        var expected = new[] { "B", "C", "D", "A" };
        if (!ordered.Select(e => e.DrawingName).SequenceEqual(expected))
            throw new Exception($"Orden de revisión incorrecto: {string.Join(",", ordered.Select(e => e.DrawingName))}.");

        Console.WriteLine("Pruebas del resumen de corrida (36ª): OK");
    }
}
