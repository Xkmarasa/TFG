using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

internal static class FeatureExtractorTests
{
    public static void Run()
    {
        RunCsvRoundTrip();
        RunCsvMalformedThrows();
        RunDuplicateMetricThrows();
        RunEmptySheetCase();
        RunStructureCountsCase();
        RunLeaderAndCrossingCase();
        RunOverlapAndQuadrantCase();
        RunReportBridgeCase();
    }

    // El puente vuelca el subconjunto curado del vector en las Estadísticas del informe SIN
    // tocar el score y SIN pisar claves que el analizador clásico ya escribió.
    private static void RunReportBridgeCase()
    {
        var views = new[] { View(0, ViewKind.Ortho, new LayoutBox(10, 40, 10, 40), 1.0) };
        var dims = new[]
        {
            Dim(DimensionKind.Linear, new LayoutBox(12, 18, 42, 44), 0),
            Dim(DimensionKind.Linear, new LayoutBox(15, 21, 43, 45), 0), // solapa con la anterior
        };
        var vector = FeatureExtractor.Extract(Sheet(new LayoutBox(0, 100, 0, 70), views, dims));

        var report = new InventorDrawingAutomation.Core.Quality.QualityReport { DrawingName = "P.idw" };
        report.Statistics["solapes_texto"] = "escrito-por-el-analizador"; // clave ya presente
        var scoreBefore = report.OverallScore;

        CalibrationReportBridge.ApplyTo(report, vector);

        if (report.Statistics["cruces_aprox"] != "0")
            throw new Exception($"cruces_aprox esperaba '0', obtuve '{report.Statistics["cruces_aprox"]}'.");
        if (!report.Statistics.ContainsKey("equilibrio_horizontal_pct") ||
            !report.Statistics.ContainsKey("espacio_negativo_pct") ||
            !report.Statistics.ContainsKey("margen_borde_min_mm"))
            throw new Exception("Faltan estadísticas curadas del plan en el informe.");
        if (report.Statistics["solapes_texto"] != "escrito-por-el-analizador")
            throw new Exception("El puente no debía pisar una clave ya escrita por el analizador.");
        if (report.OverallScore != scoreBefore || report.Issues.Count != 0)
            throw new Exception("El puente debía ser pura observación: ni score ni incidencias.");

        // Y las claves del puente son las que el banco extrae tipadas (fiabilidad de punta a
        // punta: mismo número en el vector, el informe y el banco).
        var fresh = new InventorDrawingAutomation.Core.Quality.QualityReport { DrawingName = "P2.idw" };
        CalibrationReportBridge.ApplyTo(fresh, vector);
        var metrics = InventorDrawingAutomation.Core.Quality.BaselineMetrics.FromStatistics(fresh.Statistics);
        if (metrics.SolapesTexto != 1)
            throw new Exception($"El banco debía leer solapes_texto = 1, obtuve {metrics.SolapesTexto}.");
        if (metrics.CrucesAprox != 0)
            throw new Exception($"El banco debía leer cruces_aprox = 0, obtuve {metrics.CrucesAprox}.");
    }

    // ── Utilidades de construcción de snapshots sintéticos ───────────────────────
    private static ViewInfo View(int index, ViewKind kind, LayoutBox bounds, double scale, int fullCircles = 0)
    {
        var curves = Enumerable.Range(0, fullCircles)
            .Select(_ => new CurveInfo(CurveKind.Circle, null, null, null,
                new Point2D(bounds.MinX + 1, bounds.MinY + 1), 0.5, IsFullCircle: true, EdgeKey: null))
            .ToList();
        return new ViewInfo(index, $"V{index}", kind, bounds, scale, curves);
    }

    private static DimensionInfo Dim(
        DimensionKind kind, LayoutBox? box, int owner, params Point2D[] anchors) =>
        new(kind, 10.0, box,
            box is LayoutBox b ? new Point2D((b.MinX + b.MaxX) / 2, (b.MinY + b.MaxY) / 2) : default,
            anchors, owner);

    private static SheetSnapshot Sheet(
        LayoutBox? border, IReadOnlyList<ViewInfo> views, IReadOnlyList<DimensionInfo> dims) =>
        new(new SheetInfo(border, null, Array.Empty<LayoutBox>()), views, dims);

    // El CSV de un vector debe leerse de vuelta idéntico (misma regla de ida-y-vuelta que el
    // formato de quality reports).
    private static void RunCsvRoundTrip()
    {
        var vector = new FeatureVector(new Dictionary<string, double>
        {
            ["cotas_total"] = 12,
            ["leader_media_mm"] = 18.25,
            ["alineacion_pct"] = 77.5,
        });
        var parsed = FeatureVector.ParseCsv(vector.ToCsv());
        if (parsed.Count != 3) throw new Exception($"Esperaba 3 métricas tras el round-trip, obtuve {parsed.Count}.");
        if (Math.Abs(parsed["leader_media_mm"] - 18.25) > 1e-9)
            throw new Exception($"leader_media_mm esperaba 18,25, obtuve {parsed["leader_media_mm"]}.");
        if (parsed.Names[0] != "cotas_total")
            throw new Exception("El orden de inserción debía conservarse en el CSV.");
    }

    private static void RunCsvMalformedThrows()
    {
        try
        {
            FeatureVector.ParseCsv("Metrica;Valor\ncotas_total;doce\n");
            throw new Exception("Una línea con valor no numérico debía lanzar FormatException.");
        }
        catch (FormatException) { /* esperado: los ficheros de calibración fallan alto */ }
    }

    private static void RunDuplicateMetricThrows()
    {
        try
        {
            _ = new FeatureVector(new[]
            {
                new KeyValuePair<string, double>("a", 1),
                new KeyValuePair<string, double>("a", 2),
            });
            throw new Exception("Una métrica duplicada debía lanzar ArgumentException.");
        }
        catch (ArgumentException) { /* esperado */ }
    }

    // Hoja vacía: todas las métricas deben salir definidas (0 o neutras), nunca NaN.
    private static void RunEmptySheetCase()
    {
        var vector = FeatureExtractor.Extract(Sheet(null, Array.Empty<ViewInfo>(), Array.Empty<DimensionInfo>()));
        foreach (var name in vector.Names)
            if (!double.IsFinite(vector[name]))
                throw new Exception($"La métrica '{name}' no es finita en una hoja vacía.");
        if (vector["cotas_total"] != 0 || vector["vistas_total"] != 0)
            throw new Exception("Una hoja vacía debía dar recuentos 0.");
        if (vector["equilibrio_horizontal_pct"] != 100)
            throw new Exception("Sin masa, el equilibrio debía ser neutro (100).");
    }

    // 2 vistas (orto + detalle), 3 cotas (2 en la orto, 1 en el detalle): recuentos y escalas.
    private static void RunStructureCountsCase()
    {
        var views = new[]
        {
            View(0, ViewKind.Ortho, new LayoutBox(20, 50, 30, 60), 0.5, fullCircles: 3),
            View(1, ViewKind.Detail, new LayoutBox(70, 85, 40, 50), 1.0),
        };
        var dims = new[]
        {
            Dim(DimensionKind.Linear, new LayoutBox(22, 26, 62, 64), owner: 0),
            Dim(DimensionKind.Angular, new LayoutBox(30, 34, 62, 64), owner: 0),
            Dim(DimensionKind.Linear, new LayoutBox(72, 76, 52, 54), owner: 1),
        };
        var v = FeatureExtractor.Extract(Sheet(new LayoutBox(0, 100, 0, 70), views, dims));

        if (v["vistas_total"] != 2 || v["vistas_orto"] != 1 || v["vistas_detalle"] != 1)
            throw new Exception($"Recuento de vistas incorrecto: {v["vistas_total"]}/{v["vistas_orto"]}/{v["vistas_detalle"]}.");
        if (v["cotas_total"] != 3 || v["cotas_lineales"] != 2 || v["cotas_angulares"] != 1)
            throw new Exception("Recuento de cotas por tipo incorrecto.");
        if (v["cotas_en_detalle"] != 1)
            throw new Exception($"Esperaba 1 cota en detalle, obtuve {v["cotas_en_detalle"]}.");
        if (Math.Abs(v["cotas_en_detalle_pct"] - 100.0 / 3.0) > 0.01)
            throw new Exception($"cotas_en_detalle_pct esperaba 33,33, obtuve {v["cotas_en_detalle_pct"]:F2}.");
        if (Math.Abs(v["escala_principal"] - 0.5) > 1e-9)
            throw new Exception($"La escala principal debía ser la de la vista orto (0,5), obtuve {v["escala_principal"]}.");
        if (Math.Abs(v["escala_detalle_media"] - 1.0) > 1e-9)
            throw new Exception("La escala media de detalle debía ser 1.");
        if (v["circulos_completos"] != 3)
            throw new Exception($"Esperaba 3 círculos completos, obtuve {v["circulos_completos"]}.");
        if (v["cotas_sin_vista"] != 0)
            throw new Exception("Ninguna cota debía quedar sin vista.");
    }

    // Leader: radio con texto a 3 cm de su ancla → 30 mm. Cruce: dos segmentos ancla→texto en X.
    private static void RunLeaderAndCrossingCase()
    {
        var views = new[] { View(0, ViewKind.Ortho, new LayoutBox(10, 40, 10, 40), 1.0) };
        var dims = new[]
        {
            // Radio: texto centrado en (25, 45), ancla en (25, 42) → leader de 3 cm = 30 mm.
            Dim(DimensionKind.Radius, new LayoutBox(23, 27, 44, 46), 0, new Point2D(25, 42)),
            // Dos lineales cuyos segmentos ancla→texto se cruzan: (0,0)→(10,10) y (0,10)→(10,0).
            Dim(DimensionKind.Linear, new LayoutBox(9, 11, 9, 11), 0, new Point2D(0, 0)),
            Dim(DimensionKind.Linear, new LayoutBox(9, 11, -1, 1), 0, new Point2D(0, 10)),
        };
        var v = FeatureExtractor.Extract(Sheet(new LayoutBox(0, 50, 0, 50), views, dims));

        if (v["leader_n"] != 1)
            throw new Exception($"Esperaba 1 leader, obtuve {v["leader_n"]}.");
        if (Math.Abs(v["leader_media_mm"] - 30.0) > 0.01)
            throw new Exception($"Leader medio esperado 30 mm, obtuve {v["leader_media_mm"]:F2}.");
        if (v["cruces_leader_aprox"] < 1)
            throw new Exception($"Esperaba al menos 1 cruce aproximado, obtuve {v["cruces_leader_aprox"]}.");
    }

    // Solapes y métricas visuales: dos textos solapados en el cuadrante NO; el reparto por
    // cuadrantes debe sumar 100 y detectar el solape.
    private static void RunOverlapAndQuadrantCase()
    {
        var views = new[] { View(0, ViewKind.Ortho, new LayoutBox(10, 30, 40, 60), 1.0) };
        var dims = new[]
        {
            Dim(DimensionKind.Linear, new LayoutBox(12, 18, 50, 53), 0),
            Dim(DimensionKind.Linear, new LayoutBox(15, 21, 51, 54), 0), // solapa con la anterior
        };
        var v = FeatureExtractor.Extract(Sheet(new LayoutBox(0, 100, 0, 70), views, dims));

        if (v["solapes_texto"] != 1)
            throw new Exception($"Esperaba 1 solape de texto, obtuve {v["solapes_texto"]}.");
        var quadrantSum = v["cuadrante_no_pct"] + v["cuadrante_ne_pct"] + v["cuadrante_so_pct"] + v["cuadrante_se_pct"];
        if (Math.Abs(quadrantSum - 100.0) > 0.01)
            throw new Exception($"Los cuadrantes debían sumar 100 %, suman {quadrantSum:F2}.");
        if (v["cuadrante_no_pct"] < 99.9)
            throw new Exception($"Toda la masa está arriba-izquierda; esperaba ~100 en NO, obtuve {v["cuadrante_no_pct"]:F1}.");
        if (v["separacion_min_mm"] != 0)
            throw new Exception("Con solo cajas solapadas no hay separación positiva que medir (0).");
    }
}
