using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del banco de pruebas (42ª tanda, plan de evolución §14): ida-y-vuelta del CSV,
/// regla "mantener o mejorar" (score/errores/warnings), planos ausentes/nuevos y fallo alto
/// ante un banco corrupto. Desde la 45ª: columnas de métricas de presentación (informativas —
/// el veredicto nunca depende de ellas).
/// </summary>
internal static class QualityBaselineTests
{
    private static QualitySummaryEntry Entry(string name, int score, int errors, int warnings) =>
        new(name + ".quality.txt", name, score, errors, warnings, Array.Empty<string>(), Array.Empty<string>());

    private static QualitySummaryEntry Entry(
        string name, int score, int errors, int warnings, Dictionary<string, string> stats) =>
        new(name + ".quality.txt", name, score, errors, warnings,
            Array.Empty<string>(), Array.Empty<string>(), stats);

    public static void Run()
    {
        // 1. Ida-y-vuelta: corrida de referencia → CSV → Parse recupera las entradas, ordenadas
        //    por nombre (estabilidad del diff de git).
        var reference = new[] { Entry("P010.idw", 92, 0, 2), Entry("E01.idw", 98, 0, 1) };
        var csv = QualityBaseline.BuildCsv(reference);
        var parsed = QualityBaseline.ParseCsv(csv);

        if (parsed.Count != 2) throw new Exception($"Se esperaban 2 entradas, hay {parsed.Count}.");
        if (parsed[0].DrawingName != "E01.idw") throw new Exception("El banco debe ir ordenado por nombre.");
        if (parsed[1] != new QualityBaselineEntry("P010.idw", 92, 0, 2))
            throw new Exception($"Entrada mal parseada: {parsed[1]}.");

        // 2. Comentarios y líneas vacías se toleran; una línea malformada LANZA.
        var tolerant = QualityBaseline.ParseCsv("# comentario\r\n\r\n" + csv);
        if (tolerant.Count != 2) throw new Exception("Comentarios/vacías debían tolerarse.");
        try
        {
            QualityBaseline.ParseCsv("P010.idw;no-es-numero;0;0");
            throw new Exception("Un banco corrupto debía lanzar FormatException.");
        }
        catch (FormatException) { /* esperado */ }

        // 3. Regla "mantener o mejorar": igual, mejora (score sube / warnings bajan) y regresión
        //    por cada indicador (score baja, errores suben, warnings suben — aunque otro mejore).
        var baseline = QualityBaseline.ParseCsv(QualityBaseline.BuildCsv(new[]
        {
            Entry("Igual.idw",     95, 1, 2),
            Entry("Mejora.idw",    90, 0, 3),
            Entry("BajaScore.idw", 92, 0, 0),
            Entry("MasError.idw",  90, 1, 0),
            Entry("MasWarn.idw",   90, 0, 1),
            Entry("Ausente.idw",   88, 0, 0),
        }));

        var corrida = new[]
        {
            Entry("Igual.idw",     95, 1, 2),
            Entry("Mejora.idw",    94, 0, 1),
            Entry("BajaScore.idw", 91, 0, 0),
            Entry("MasError.idw",  95, 2, 0), // score mejora pero errores suben → regresión
            Entry("MasWarn.idw",   90, 0, 2),
            Entry("Nuevo.idw",    100, 0, 0),
        };

        var comparison = QualityBaseline.Compare(baseline, corrida);

        Verdict(comparison, "Igual.idw", BaselineVerdict.Igual);
        Verdict(comparison, "Mejora.idw", BaselineVerdict.Mejora);
        Verdict(comparison, "BajaScore.idw", BaselineVerdict.Regresion);
        Verdict(comparison, "MasError.idw", BaselineVerdict.Regresion);
        Verdict(comparison, "MasWarn.idw", BaselineVerdict.Regresion);
        if (!comparison.MissingDrawings.SequenceEqual(new[] { "Ausente.idw" }))
            throw new Exception("'Ausente.idw' debía figurar como ausente en la corrida.");
        if (!comparison.NewDrawings.SequenceEqual(new[] { "Nuevo.idw" }))
            throw new Exception("'Nuevo.idw' debía figurar como plano nuevo (informativo).");
        if (comparison.Passed) throw new Exception("Con regresiones y ausentes, Passed debía ser false.");

        // 4. Corrida idéntica a la referencia → pasa; una mejora pura también pasa.
        var selfCheck = QualityBaseline.Compare(
            QualityBaseline.ParseCsv(QualityBaseline.BuildCsv(reference)), reference);
        if (!selfCheck.Passed || selfCheck.Results.Any(r => r.Verdict != BaselineVerdict.Igual))
            throw new Exception("Una corrida idéntica a la referencia debía pasar con todo Igual.");

        var improved = QualityBaseline.Compare(
            QualityBaseline.ParseCsv(QualityBaseline.BuildCsv(new[] { Entry("P010.idw", 92, 1, 2) })),
            new[] { Entry("P010.idw", 96, 0, 1) });
        if (!improved.Passed || improved.Improvements.Count != 1)
            throw new Exception("Una mejora pura debía pasar y contarse como mejora.");

        // 5. Informe de texto: veredicto y detalle de la regresión con esperado vs real.
        var text = comparison.ToText();
        if (!text.Contains("REGRESIÓN")) throw new Exception("El informe debía anunciar REGRESIÓN.");
        if (!text.Contains("BajaScore.idw: score 91 (esperado 92)"))
            throw new Exception($"El informe debía detallar la regresión de score. Informe:\n{text}");
        if (!QualityBaseline.Compare(baseline, baseline.Select(b =>
                Entry(b.DrawingName, b.ExpectedScore, b.MaxErrors, b.MaxWarnings)).ToList())
            .ToText().Contains("OK"))
            throw new Exception("El informe de una corrida sin cambios debía anunciar OK.");

        RunMetricsCases();
        RunCalibrationMetricsCases();

        Console.WriteLine("Pruebas del banco de pruebas (42ª/45ª): OK");
    }

    // ── Métricas de presentación en el banco (45ª tanda, punto nº12) ─────────
    private static void RunMetricsCases()
    {
        var stats = new Dictionary<string, string>
        {
            ["leader_longitud_media_mm"] = "77,0", // coma decimal, como escribe el report
            ["alineacion_pct"] = "81",
            ["densidad_anotaciones"] = "4 %",      // sufijo no numérico
            ["detalle_vistas"] = "2",
            ["detalle_migracion_pct"] = "31",
            ["cotas"] = "16",                       // clave ajena a las métricas: se ignora
        };

        // 1. Extracción tipada tolerante desde las estadísticas del report.
        var m = BaselineMetrics.FromStatistics(stats);
        if (m != new BaselineMetrics(77.0, 81, 4, 2, 31))
            throw new Exception($"FromStatistics mal: {m}.");
        if (BaselineMetrics.FromStatistics(null) != BaselineMetrics.Empty)
            throw new Exception("Sin estadísticas debía dar Empty.");
        if (BaselineMetrics.FromStatistics(new Dictionary<string, string>
                { ["leader_longitud_media_mm"] = "n/d" }).LeaderMediaMm != null)
            throw new Exception("Un valor ilegible de report debía dar null (tolerante), no lanzar.");

        // 2. Ida-y-vuelta del CSV con métricas (decimales con punto — banco versionado,
        //    independiente de la cultura de la máquina) y con celdas vacías (estructura).
        var csv = QualityBaseline.BuildCsv(new[]
        {
            Entry("P010.idw", 92, 0, 3, stats),
            Entry("E01.idw", 98, 0, 0), // sin estadísticas → celdas vacías
        });
        if (!csv.Contains("P010.idw;92;0;3;77;81;4;2;31"))
            throw new Exception($"CSV con métricas inesperado:\n{csv}");

        var parsed = QualityBaseline.ParseCsv(csv);
        if (parsed[1].Metrics != new BaselineMetrics(77.0, 81, 4, 2, 31))
            throw new Exception($"Métricas mal parseadas: {parsed[1].Metrics}.");
        if (parsed[0].Metrics != null)
            throw new Exception("Celdas de métrica vacías debían normalizar a null.");

        // 3. Compatibilidad: el formato ANTIGUO de 4 columnas (con su cabecera antigua) sigue
        //    leyéndose, con métricas null; una celda de métrica corrupta en el banco LANZA.
        var old = QualityBaseline.ParseCsv("Plano;ScoreEsperado;ErroresMax;WarningsMax\r\nP010.idw;92;0;2\r\n");
        if (old.Count != 1 || old[0].Metrics != null)
            throw new Exception("El banco antiguo de 4 columnas debía parsear con métricas null.");
        try
        {
            QualityBaseline.ParseCsv("P010.idw;92;0;2;no-numero");
            throw new Exception("Una métrica corrupta del banco debía lanzar FormatException.");
        }
        catch (FormatException) { /* esperado */ }

        // 4. Los deltas de métricas son INFORMATIVOS: mismo score/errores/warnings con métricas
        //    distintas → veredicto Igual, Passed true, y el informe los lista como informativos.
        var baseline = QualityBaseline.ParseCsv(csv);
        var movedStats = new Dictionary<string, string>(stats)
        {
            ["leader_longitud_media_mm"] = "90,5",
            ["detalle_vistas"] = "3",
        };
        var comparison = QualityBaseline.Compare(baseline, new[]
        {
            Entry("P010.idw", 92, 0, 3, movedStats),
            Entry("E01.idw", 98, 0, 0),
        });
        if (!comparison.Passed || comparison.Results.Any(r => r.Verdict != BaselineVerdict.Igual))
            throw new Exception("Métricas movidas con los gating iguales debía seguir siendo Igual/Passed.");
        var p010 = comparison.Results.First(r => r.DrawingName == "P010.idw");
        if (p010.MetricDeltas is not { Count: 2 })
            throw new Exception($"Se esperaban 2 deltas de métrica, hay {p010.MetricDeltas?.Count ?? 0}.");
        var text = comparison.ToText();
        if (!text.Contains("informativo") || !text.Contains("leader_media_mm 77→90.5"))
            throw new Exception($"El informe debía listar los deltas informativos. Informe:\n{text}");

        // 5. Corrida antigua SIN estadísticas contra un banco CON métricas: sin deltas, sin fallo.
        var oldRun = QualityBaseline.Compare(baseline, new[]
        {
            Entry("P010.idw", 92, 0, 3),
            Entry("E01.idw", 98, 0, 0),
        });
        if (!oldRun.Passed || oldRun.Results.Any(r => r.MetricDeltas != null))
            throw new Exception("Una corrida sin estadísticas debía pasar sin deltas de métrica.");

        // 6. Warnings de reglas PRO (`pro-*`) EXCLUIDOS del gating (plan "reglas profesionales",
        // gate §10): una corrida con warnings pro por encima del máximo del banco sigue pasando;
        // BuildCsv registra WarningsMax sin los pro y pro_avisos como métrica informativa.
        var proBank = QualityBaseline.ParseCsv(QualityBaseline.BuildCsv(new[] { Entry("P.idw", 95, 0, 1) }));
        var proRun = new QualitySummaryEntry(
            "P.idw.quality.txt", "P.idw", 95, 0, 4,
            Array.Empty<string>(), new[] { "solape", "pro-estilo-lineas" },
            new Dictionary<string, string> { ["pro_avisos"] = "3" },
            ProWarningCount: 3); // 4 warnings, 3 son pro → gating = 1 = máx del banco
        var proComparison = QualityBaseline.Compare(proBank, new[] { proRun });
        if (!proComparison.Passed || proComparison.Results[0].Verdict != BaselineVerdict.Igual)
            throw new Exception("Los warnings pro-* no debían contar para el gating del banco.");

        var proCsv = QualityBaseline.BuildCsv(new[] { proRun });
        if (!proCsv.Contains("P.idw;95;0;1;"))
            throw new Exception($"BuildCsv debía registrar WarningsMax SIN los pro (4−3=1):\n{proCsv}");
        if (QualityBaseline.ParseCsv(proCsv)[0].Metrics?.ProAvisos != 3)
            throw new Exception("La métrica pro_avisos debía viajar al CSV del banco.");

        // 7. J2 — GATE NORMATIVO (nocturna 93ª-quater): una violación normativa con score intacto
        // se LISTA (informativo, la corrida pasa) y, con el gate DURO activo, es regresión por
        // encima del score («Normativa FILTRA», jamás se compensa con promedio).
        var gateBank = QualityBaseline.ParseCsv(QualityBaseline.BuildCsv(new[] { Entry("G.idw", 90, 1, 3) }));
        var gateRun = new QualitySummaryEntry(
            "G.idw.quality.txt", "G.idw", 90, 1, 3,
            new[] { "fuera-de-hoja" }, new[] { "solape" },
            new Dictionary<string, string> { ["violaciones_normativas"] = "[fuera-de-hoja] La geometría de la cota '266,86' se sale 358 mm." });
        var savedGate = QualityBaseline.EnforceNormativeGate;
        try
        {
            QualityBaseline.EnforceNormativeGate = false;
            var informativo = QualityBaseline.Compare(gateBank, new[] { gateRun });
            if (!informativo.Passed)
                throw new Exception("Con el gate informativo, la violación normativa no debía tumbar la corrida.");
            if (!informativo.ToText().Contains("GATE NORMATIVO"))
                throw new Exception("El veredicto debía LISTAR la violación normativa (informativo).");

            QualityBaseline.EnforceNormativeGate = true;
            var duro = QualityBaseline.Compare(gateBank, new[] { gateRun });
            if (duro.Passed || duro.Results[0].Verdict != BaselineVerdict.Regresion)
                throw new Exception("Con el gate DURO, la violación normativa debía ser regresión por encima del score.");
        }
        finally
        {
            QualityBaseline.EnforceNormativeGate = savedGate;
        }
    }

    // ── Métricas del plan de calibración automática en el banco (cruces_aprox/solapes_texto,
    // volcadas al report por CalibrationReportBridge): informativas, con compatibilidad total
    // hacia atrás (bancos de 10 columnas → null, sin deltas fantasma).
    private static void RunCalibrationMetricsCases()
    {
        var stats = new Dictionary<string, string>
        {
            ["cruces_aprox"] = "2",
            ["solapes_texto"] = "1",
        };

        // 1. Extracción tipada + ida-y-vuelta por el CSV del banco (columnas 11 y 12).
        var m = BaselineMetrics.FromStatistics(stats);
        if (m.CrucesAprox != 2 || m.SolapesTexto != 1)
            throw new Exception($"FromStatistics debía leer cruces/solapes: {m}.");

        var csv = QualityBaseline.BuildCsv(new[] { Entry("P.idw", 95, 0, 1, stats) });
        if (!csv.Contains(";2;1"))
            throw new Exception($"El CSV del banco debía llevar las columnas nuevas:\n{csv}");
        var parsed = QualityBaseline.ParseCsv(csv);
        if (parsed[0].Metrics?.CrucesAprox != 2 || parsed[0].Metrics?.SolapesTexto != 1)
            throw new Exception($"Round-trip de cruces/solapes perdido: {parsed[0].Metrics}.");

        // 2. Un banco ANTERIOR al plan (10 columnas, sin cruces/solapes) contra una corrida que
        // ya los emite: sin deltas de esas métricas (solo comparan si AMBOS lados las tienen).
        var oldBank = QualityBaseline.ParseCsv(
            "Plano;ScoreEsperado;ErroresMax;WarningsMax;LeaderMediaMm;AlineacionPct;DensidadPct;DetalleVistas;DetalleMigracionPct;ProAvisos\r\n" +
            "P.idw;95;0;1;18;80;4;1;20;0\r\n");
        var newRunStats = new Dictionary<string, string>(stats)
        {
            ["leader_longitud_media_mm"] = "18",
            ["alineacion_pct"] = "80",
            ["densidad_anotaciones"] = "4",
            ["detalle_vistas"] = "1",
            ["detalle_migracion_pct"] = "20",
            ["pro_avisos"] = "0",
        };
        var comparison = QualityBaseline.Compare(oldBank, new[] { Entry("P.idw", 95, 0, 1, newRunStats) });
        if (!comparison.Passed || comparison.Results[0].MetricDeltas != null)
            throw new Exception("Un banco sin columnas de calibración no debía producir deltas de cruces/solapes.");

        // 3. Con AMBOS lados emitiendo, un cambio de cruces sí aparece como delta informativo y
        // el asesor lo comenta — sin tocar el veredicto.
        var newBank = QualityBaseline.ParseCsv(QualityBaseline.BuildCsv(new[]
        {
            Entry("P.idw", 95, 0, 1, new Dictionary<string, string>(stats)),
        }));
        var moved = QualityBaseline.Compare(newBank, new[]
        {
            Entry("P.idw", 95, 0, 1, new Dictionary<string, string>
                { ["cruces_aprox"] = "5", ["solapes_texto"] = "1" }),
        });
        if (!moved.Passed || moved.Results[0].Verdict != BaselineVerdict.Igual)
            throw new Exception("Los cruces/solapes movidos NUNCA deben cambiar el veredicto.");
        if (moved.Results[0].MetricDeltas is not { Count: 1 } deltas || deltas[0].Name != "cruces_aprox")
            throw new Exception("Se esperaba exactamente el delta informativo de cruces_aprox.");
        if (!moved.ToText().Contains("cruces aproximados 2→5"))
            throw new Exception($"El asesor debía comentar la subida de cruces. Informe:\n{moved.ToText()}");
    }

    private static void Verdict(BaselineComparison comparison, string name, BaselineVerdict expected)
    {
        var result = comparison.Results.FirstOrDefault(r => r.DrawingName == name)
            ?? throw new Exception($"Falta el resultado de '{name}'.");
        if (result.Verdict != expected)
            throw new Exception($"'{name}': se esperaba {expected}, fue {result.Verdict}.");
    }
}
