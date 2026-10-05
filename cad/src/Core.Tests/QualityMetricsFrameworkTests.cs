using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Documentation;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del SISTEMA INTEGRAL DE MÉTRICAS (plan de integración 2026-07-23, Fases 1-2 + F1d
/// puro): contratos (ausente ≠ 0, confianza 0 no puntúa, gate no compensable), catálogo,
/// versionado/compatibilidad, collector sobre snapshot sintético, serialización con cultura
/// invariante y evaluador de ejecución del ADP.
/// </summary>
internal static class QualityMetricsFrameworkTests
{
    public static void Run()
    {
        ContratosYPoliticas();
        CatalogoYVersionado();
        CollectorSobreSnapshot();
        SerializacionInvariante();
        EvaluadorAdp();
        AgregadorYRegresiones();
        NormalizadorRobusto();

        Console.WriteLine("Pruebas del sistema integral de métricas (Fases 1-2 + ADP): OK");
    }

    // ── F1e-6: escala robusta IQR/MAD con outliers (plan §7.1) ──────────────────
    private static void NormalizadorRobusto()
    {
        // 9 valores ~10 y un outlier brutal: la escala robusta NO se deforma.
        var values = new List<double> { 9, 9.5, 10, 10, 10, 10.5, 10.5, 11, 11, 500 };
        var scale = RobustMetricNormalizer.Fit(values);
        if (Math.Abs(scale.Median - 10) > 0.51)
            throw new Exception($"La mediana robusta debía rondar 10 (fue {scale.Median}).");
        if (scale.Effective > 3)
            throw new Exception($"El outlier no debía inflar la escala (IQR/MAD): {scale.Effective}.");
        if (RobustMetricNormalizer.Distance(500, scale) != RobustMetricNormalizer.DefaultMaxDistance)
            throw new Exception("La distancia debía SATURAR en maxDistance (outlier no domina).");
        if (RobustMetricNormalizer.Distance(scale.Median, scale) != 0)
            throw new Exception("La mediana debía distar 0.");

        // Métrica CONSTANTE: escala con suelo, distancia finita, marcada como constante.
        var constant = RobustMetricNormalizer.Fit(new List<double> { 5, 5, 5, 5 });
        if (!constant.IsConstant || double.IsInfinity(RobustMetricNormalizer.Distance(7, constant)))
            throw new Exception("Una métrica constante debía marcarse y no fabricar distancia infinita.");
    }

    // ── F1e-4: agregación por corrida y regresiones clasificadas ────────────────
    private static void AgregadorYRegresiones()
    {
        if (RegressionClassifier.Classify(98, 92) != RegressionSeverity.Critical ||
            RegressionClassifier.Classify(98, 94) != RegressionSeverity.Major ||
            RegressionClassifier.Classify(98, 97) != RegressionSeverity.Minor ||
            RegressionClassifier.Classify(94, 96) != RegressionSeverity.None ||
            RegressionClassifier.Classify(94, 89) != RegressionSeverity.Critical)
            throw new Exception("La clasificación de regresiones (umbrales de laboratorio) falló.");

        DrawingQualityResult R(string id, double score, string purpose, double? cadenas)
        {
            var snapshot = Snap(Lin(5, 0, 5, 1.2));
            var report = new QualityReport { DrawingName = id };
            report.OverallScore = (int)score;
            var r = QualityMetricCollector.Collect(id, snapshot,
                FeatureExtractor.Extract(snapshot), report, montaje: purpose == "montaje");
            // Fuerza un valor conocido en closed_chain_count para la distribución.
            var metrics = r.Metrics
                .Select(m => m.MetricId == "closed_chain_count" && cadenas is double c
                    ? m with { RawValue = c }
                    : m)
                .ToList();
            return r with { Metrics = metrics };
        }

        var results = new List<DrawingQualityResult>
        {
            R("A.idw", 98, "comercial", 0), R("B.idw", 94, "comercial", 2), R("C.idw", 96, "montaje", 1),
        };

        var porProposito = QualityAggregator.Distributions(results, r => r.Context.Purpose);
        var fila = porProposito.Single(d => d.Key == "comercial:closed_chain_count");
        if (fila.Count != 2 || fila.WorstDrawing != "B.idw" || fila.Min != 0)
            throw new Exception($"La distribución por propósito falló: {fila}.");

        var referencia = new Dictionary<string, double> { ["A.idw"] = 98, ["B.idw"] = 98, ["C.idw"] = 97 };
        var regresiones = QualityAggregator.Regressions(referencia, results);
        if (regresiones.Count != 2 || regresiones[0].DrawingId != "B.idw" ||
            regresiones[0].Severity != RegressionSeverity.Major ||
            regresiones[1].Severity != RegressionSeverity.Minor)
            throw new Exception("Las regresiones debían ser B mayor (98→94) y C menor (97→96).");

        if (!QualityAggregator.ToCsv(porProposito).StartsWith(QualityAggregator.DistributionCsvHeader))
            throw new Exception("El CSV de distribuciones debía llevar cabecera plana.");
    }

    private static void ContratosYPoliticas()
    {
        // Ausente/no-aplicable/confianza-0 JAMÁS aportan coste (plan §3.3/§7.2).
        var na = new QualityMetricResult
        {
            MetricId = "closed_chain_count", SchemaVersion = "1.0.0",
            RawValue = null, Weight = 5, Confidence = 0,
            Status = MetricStatus.NotAvailable, EvidenceRef = "x",
        };
        if (na.Contribution(normalizedDistance: 10) != 0)
            throw new Exception("Una métrica NotAvailable no debía aportar coste.");
        var sinConfianza = na with { Status = MetricStatus.Available, RawValue = 3.0 };
        if (sinConfianza.Contribution(10) != 0)
            throw new Exception("Confianza 0 no debía aportar coste.");

        // Hard gate NO compensable: un gate ACTIVO fallado → coste infinito; los candidatos
        // (InformationalCandidateGate) observan sin bloquear.
        var candidato = new QualityFinding("hard_wrong_purpose", MetricPolicy.InformationalCandidateGate, "x");
        if (!HardGateEvaluator.Evaluate(new[] { candidato }).Passed)
            throw new Exception("Un candidato informativo no debía bloquear.");
        var activo = new QualityFinding("hard_generation_or_com_error", MetricPolicy.HardGate, "x");
        var gate = HardGateEvaluator.Evaluate(new[] { candidato, activo });
        if (gate.Passed || !double.IsPositiveInfinity(gate.CostOverride))
            throw new Exception("Un hard gate activo fallado debía dar coste infinito (no compensable).");
    }

    private static void CatalogoYVersionado()
    {
        // Ids únicos, estables, snake_case; todos los pesos nacen a 0 (D7).
        if (QualityMetricCatalog.All.Select(d => d.Id).Distinct(StringComparer.Ordinal).Count()
            != QualityMetricCatalog.All.Count)
            throw new Exception("El catálogo tenía ids duplicados.");
        foreach (var d in QualityMetricCatalog.All)
        {
            if (d.Id.Any(char.IsUpper) || d.Id.Contains(' '))
                throw new Exception($"Id no snake_case: '{d.Id}'.");
            if (d.DefaultWeight != 0)
                throw new Exception($"'{d.Id}' nació con peso ≠ 0 — la promoción exige decisión registrada.");
            if (d.Policy is MetricPolicy.Weighted or MetricPolicy.HardGate)
                throw new Exception($"'{d.Id}' nació ponderada/gate sin calibración.");
        }

        // Compatibilidad: cambiar pesos/esquema/biblioteca invalida; el commit no.
        var a = QualityVersionStamp.Current("abc");
        if (!QualityCompatibilityChecker.Check(a, QualityVersionStamp.Current("def")).Compatible)
            throw new Exception("Un commit distinto no debía invalidar la comparación.");
        var otroPeso = a with { WeightSetVersion = "1.0.0" };
        var v = QualityCompatibilityChecker.Check(a, otroPeso);
        if (v.Compatible || v.Reasons.Count == 0)
            throw new Exception("Un WeightSetVersion distinto debía marcar Incompatible con razón.");
    }

    private static SheetSnapshot Snap(params DimensionInfo[] dims) =>
        new(new SheetInfo(new LayoutBox(0, 29.7, 0, 21), null, Array.Empty<LayoutBox>()),
            new[] { new ViewInfo(0, "Frontal", ViewKind.Ortho, new LayoutBox(0, 10, 0, 10), 1.0, Array.Empty<CurveInfo>()) },
            dims);

    private static DimensionInfo Lin(double v, double x1, double x2, double ty) =>
        new(DimensionKind.Linear, v,
            new LayoutBox((x1 + x2) / 2 - 0.5, (x1 + x2) / 2 + 0.5, ty - 0.2, ty + 0.2),
            new Point2D((x1 + x2) / 2, ty), new[] { new Point2D(x1, 0), new Point2D(x2, 0) }, 0);

    private static void CollectorSobreSnapshot()
    {
        // Cadena 5+4 cerrada por 9 → closed_chain_count = 1; propósito montaje declarado.
        var snapshot = Snap(Lin(5, 0, 5, 1.2), Lin(4, 5, 9, 1.2), Lin(9, 0, 9, 3.0));
        var vector = FeatureExtractor.Extract(snapshot);
        var report = new QualityReport { DrawingName = "T.idw" };
        report.OverallScore = 96;

        var result = QualityMetricCollector.Collect("T.idw", snapshot, vector, report, montaje: true, prunedCount: 2);

        double Raw(string id) => result.Metrics.Single(m => m.MetricId == id).RawValue
            ?? throw new Exception($"'{id}' debía tener valor.");
        if (Raw("closed_chain_count") != 1) throw new Exception("closed_chain_count debía ser 1.");
        if (Raw("redundant_dimension_pruned_count") != 2) throw new Exception("podadas debía ser 2.");
        if (result.Context.Purpose != "montaje") throw new Exception("El propósito debía ser montaje.");
        if (result.TechnicalScore != 96) throw new Exception("TechnicalScore debía ser el score OFICIAL.");
        if (result.CalibrationCost != 0) throw new Exception("Con pesos 0 y sin gates el coste debía ser 0.");

        // Lo sin señal es NotAvailable con valor NULL (jamás 0) y confianza 0.
        var datum = result.Metrics.Single(m => m.MetricId == "datum_correctness");
        if (datum.Status != MetricStatus.NotAvailable || datum.RawValue != null || datum.Confidence != 0)
            throw new Exception("datum_correctness debía ser NotAvailable/null/confianza 0.");

        // Sin leaders → NotApplicable, no cero.
        var p95 = result.Metrics.Single(m => m.MetricId == "leader_length_p95_mm");
        if (p95.Status != MetricStatus.NotApplicable || p95.RawValue != null)
            throw new Exception("Sin leaders, p95 debía ser NotApplicable sin valor.");
    }

    private static void SerializacionInvariante()
    {
        var snapshot = Snap(Lin(5, 0, 5, 1.2));
        var result = QualityMetricCollector.Collect("T.idw", snapshot,
            FeatureExtractor.Extract(snapshot), null, montaje: false);

        var json = QualityResultSerialization.ToJson(result);
        if (json.Contains("5,0") || !json.Contains("\"Purpose\""))
            throw new Exception("El JSON debía usar cultura invariante y campos con nombre.");
        var back = QualityResultSerialization.FromJson(json);
        if (back.DrawingId != "T.idw" || back.Metrics.Count != result.Metrics.Count)
            throw new Exception("El round-trip JSON perdió información.");
        if (back.Versions.WeightSetVersion != "0.0.0")
            throw new Exception("El stamp de versiones debía sobrevivir el round-trip.");

        var csv = QualityResultSerialization.ToMetricsCsv(result);
        if (!csv.StartsWith(QualityResultSerialization.MetricsCsvHeader))
            throw new Exception("El CSV debía llevar la cabecera plana.");
        if (csv.Split('\n').Any(l => l.Contains("NotAvailable;0;")))
            throw new Exception("Una métrica ausente no debía proyectarse como 0 en el CSV.");
    }

    private static void EvaluadorAdp()
    {
        var g1 = new DocumentationGoal("g1", DocumentationGoalKind.OverallDimensions, "generales", DocumentationPriority.MuyAlta, false);
        var g2 = new DocumentationGoal("g2", DocumentationGoalKind.OverallDimensions, "local", DocumentationPriority.Media, false);
        var plan = new AssemblyDocumentPlan("Montaje", new[] { g1, g2 },
            new[]
            {
                new PlannedViewSpec("Frontal", PlannedViewKind.Exterior, new[] { "g1" }, Array.Empty<string>()),
                new PlannedViewSpec("Detalle A", PlannedViewKind.Detail, new[] { "g2" }, Array.Empty<string>()),
            },
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());

        SheetSnapshot Drawn(int ortho, int detail, int section = 0)
        {
            var views = new List<ViewInfo>();
            for (var i = 0; i < ortho; i++)
                views.Add(new(i, $"V{i}", ViewKind.Ortho, new LayoutBox(0, 5, 0, 5), 1, Array.Empty<CurveInfo>()));
            for (var i = 0; i < detail; i++)
                views.Add(new(ortho + i, $"D{i}", ViewKind.Detail, new LayoutBox(6, 9, 0, 3), 2, Array.Empty<CurveInfo>()));
            for (var i = 0; i < section; i++)
                views.Add(new(ortho + detail + i, $"S{i}", ViewKind.Section, new LayoutBox(10, 14, 0, 4), 1, Array.Empty<CurveInfo>()));
            return new SheetSnapshot(new SheetInfo(null, null, Array.Empty<LayoutBox>()), views,
                Array.Empty<DimensionInfo>());
        }

        var completo = AdpExecutionEvaluator.Evaluate(plan, Drawn(ortho: 1, detail: 1));
        if (completo.ExecutionFidelity != 1.0 || completo.MissingPlannedViewCount != 0)
            throw new Exception("Plan ejecutado al completo debía dar fidelidad 1.");
        if (completo.CriticalGoalCoverage != 1.0)
            throw new Exception("El objetivo crítico cubierto por vista ejecutada debía contar.");

        var sinDetalle = AdpExecutionEvaluator.Evaluate(plan, Drawn(ortho: 1, detail: 0));
        if (sinDetalle.ExecutionFidelity >= 1.0 || sinDetalle.MissingPlannedViewCount != 1)
            throw new Exception("El detalle planificado ausente debía bajar la fidelidad.");
        if (!sinDetalle.Deviations.Any(d => d.StartsWith("PlannedMissing")))
            throw new Exception("La desviación debía clasificarse como PlannedMissing.");
        if (sinDetalle.CriticalGoalCoverage != 1.0)
            throw new Exception("El crítico (g1, en la vista ejecutada) seguía cubierto.");

        var conExtra = AdpExecutionEvaluator.Evaluate(plan, Drawn(ortho: 3, detail: 1));
        if (conExtra.UnplannedViewCount != 2)
            throw new Exception("Dos vistas extra debían contarse como no planificadas (sin penalizar).");

        // C2/E7: las secciones planificadas se emparejan contra vistas Section del snapshot.
        var planConSeccion = new AssemblyDocumentPlan("Montaje", new[] { g1 },
            new[]
            {
                new PlannedViewSpec("Frontal", PlannedViewKind.Exterior, new[] { "g1" }, Array.Empty<string>()),
                new PlannedViewSpec("Sección A-A", PlannedViewKind.Section, Array.Empty<string>(), Array.Empty<string>()),
            },
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());

        var seccionEjecutada = AdpExecutionEvaluator.Evaluate(planConSeccion, Drawn(ortho: 1, detail: 0, section: 1));
        if (seccionEjecutada.ExecutionFidelity != 1.0 || seccionEjecutada.MissingPlannedViewCount != 0)
            throw new Exception("La sección dibujada (ViewKind.Section) debía contar como ejecutada.");

        var seccionAusente = AdpExecutionEvaluator.Evaluate(planConSeccion, Drawn(ortho: 1, detail: 0, section: 0));
        if (seccionAusente.MissingPlannedViewCount != 1 ||
            !seccionAusente.Deviations.Any(d => d.StartsWith("PlannedMissing") && d.Contains("Sección")))
            throw new Exception("La sección planificada sin vista Section debía marcarse PlannedMissing.");
    }
}
