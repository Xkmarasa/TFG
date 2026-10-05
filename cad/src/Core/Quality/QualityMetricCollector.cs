using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Quality;

/// <summary>
/// COLLECTOR de métricas (plan de integración Fase 2, 86ª-quater): convierte la evidencia YA
/// disponible de un plano terminado (snapshot + FeatureVector + QualityReport + poda F1a) en un
/// <see cref="DrawingQualityResult"/> multinivel. NO duplica extractores: lo que el
/// FeatureExtractor ya mide se MAPEA; lo nuevo (percentiles de leader, cadenas cerradas) se
/// calcula del snapshot con los motores existentes. Lo que HOY no tiene señal se emite como
/// <see cref="MetricStatus.NotAvailable"/> (jamás 0) con confianza 0. Todo Informational, peso 0.
/// </summary>
public static class QualityMetricCollector
{
    public static DrawingQualityResult Collect(
        string drawingId,
        SheetSnapshot snapshot,
        FeatureVector vector,
        QualityReport? report,
        bool? montaje = null,
        int prunedCount = 0)
    {
        var metrics = new List<QualityMetricResult>();
        var findings = new List<QualityFinding>();
        var evidence = new List<QualityEvidence>
        {
            new("features", drawingId + ".features.csv"),
            new("quality", drawingId + ".quality.txt"),
        };

        void FromVector(string id, string vectorMetric, double confidence = 1.0)
        {
            if (vector.TryGet(vectorMetric, out var value))
                metrics.Add(Make(id, value, confidence, $"features:{vectorMetric}"));
            else
                metrics.Add(NotAvailable(id, $"features:{vectorMetric} ausente"));
        }

        // ── Técnicas mapeadas del FeatureVector (fuente única, sin duplicar extractor) ──
        FromVector("text_text_overlap_count", "solapes_texto");
        FromVector("dimension_geometry_crossing_count", "cruces_leader_aprox");
        FromVector("min_text_text_clearance_mm", "separacion_min_mm");
        FromVector("sheet_occupation_pct", "ocupacion_vistas_pct");
        FromVector("negative_space_pct", "espacio_negativo_pct");
        FromVector("local_legibility_min", "separacion_min_mm", confidence: 0.7); // proxy impreso

        // Normalización por oportunidad (plan §7.1): cruces por cota.
        if (vector.TryGet("cruces_leader_aprox", out var cruces) && vector.TryGet("cotas_total", out var cotas))
            metrics.Add(Make("crossings_per_dimension", cruces / Math.Max(1, cotas), 1.0, "features:cruces/cotas"));
        else
            metrics.Add(NotAvailable("crossings_per_dimension", "sin cruces o cotas en el vector"));

        // ── Percentiles de leader (nuevo, del snapshot — la misma noción que el extractor) ──
        var leaders = snapshot.Dimensions
            .Where(d => d.Kind is DimensionKind.Radius or DimensionKind.Diameter)
            .Where(d => d.TextBox != null && d.Anchors.Count > 0)
            .Select(d => d.Anchors.Min(a =>
            {
                var b = d.TextBox!.Value;
                var cx = (b.MinX + b.MaxX) / 2;
                var cy = (b.MinY + b.MaxY) / 2;
                return Math.Sqrt((cx - a.X) * (cx - a.X) + (cy - a.Y) * (cy - a.Y));
            }) * 10.0) // cm → mm
            .OrderBy(l => l)
            .ToList();
        if (leaders.Count > 0)
        {
            metrics.Add(Make("leader_length_p90_mm", Percentile(leaders, 0.90), 1.0, "snapshot:leaders"));
            metrics.Add(Make("leader_length_p95_mm", Percentile(leaders, 0.95), 1.0, "snapshot:leaders"));
        }
        else
        {
            metrics.Add(NotApplicable("leader_length_p90_mm", "sin leaders"));
            metrics.Add(NotApplicable("leader_length_p95_mm", "sin leaders"));
        }

        // ── Acotación: cadenas/baseline/redundancia (motores 86ª) ──
        var dna = DimensioningDnaExtractor.Extract(snapshot);
        var redundancy = RedundancyAdvisor.Analyze(snapshot);
        metrics.Add(Make("closed_chain_count", redundancy.Count(f => f.Rule == "cadena-cerrada"), 1.0, "snapshot:cadenas"));
        metrics.Add(Make("chained_dimension_pct", dna.ChainedLinearPct, 1.0, "snapshot:adn"));
        metrics.Add(Make("baseline_group_count", dna.BaselineGroupCount, 1.0, "snapshot:adn"));
        metrics.Add(Make("repeat_value_nx_candidate_count", redundancy.Count(f => f.Rule == "valor-repetido"), 1.0, "snapshot:redundancia"));
        metrics.Add(Make("redundant_dimension_pruned_count", prunedCount, 1.0, "pipeline:poda"));
        metrics.Add(Make("dimension_information_efficiency", dna.DimensionsPerViewMean, 1.0, "snapshot:adn"));

        // Detalles: utilidad = cotas en detalle por vista de detalle (NotApplicable sin detalles).
        var detailViews = snapshot.Views.Count(v => v.Kind == ViewKind.Detail);
        if (detailViews > 0 && vector.TryGet("cotas_en_detalle", out var enDetalle))
            metrics.Add(Make("detail_utility_score", enDetalle / detailViews, 1.0, "features:cotas_en_detalle"));
        else
            metrics.Add(NotApplicable("detail_utility_score", "sin vistas de detalle"));

        // ── F5 (auditoría 04-08): INFORMACIÓN EXCLUSIVA POR VISTA — la métrica llevaba
        // catalogada como NotAvailable («asociación pendiente») cuando su señal YA existía y se
        // consumía (las aristas que solo una vista enseña: el juez de la poda desde la 96ª y del
        // ViewAuthorityEngine en la 19ª). Aquí se cablea desde el snapshot: % de ortogonales con
        // ≥1 arista EXCLUSIVA. Sin EdgeKeys en las curvas se queda NotAvailable: no se afirma.
        var ortosConClave = snapshot.Views.Where(v => v.Kind == ViewKind.Ortho).ToList();
        var hayClaves = snapshot.Views.Any(v => v.Curves.Any(c => c.EdgeKey.HasValue));
        if (ortosConClave.Count > 0 && hayClaves)
        {
            var vecesPorClave = new Dictionary<int, int>();
            foreach (var v in snapshot.Views)
                foreach (var clave in v.Curves.Where(c => c.EdgeKey.HasValue)
                             .Select(c => c.EdgeKey!.Value).Distinct())
                    vecesPorClave[clave] = vecesPorClave.TryGetValue(clave, out var n) ? n + 1 : 1;
            var conExclusiva = ortosConClave.Count(v => v.Curves
                .Where(c => c.EdgeKey.HasValue).Select(c => c.EdgeKey!.Value).Distinct()
                .Any(c => vecesPorClave[c] == 1));
            metrics.Add(Make("view_unique_information_pct",
                100.0 * conExclusiva / ortosConClave.Count, 1.0, "snapshot:aristas-exclusivas"));
        }
        else
        {
            metrics.Add(NotAvailable("view_unique_information_pct",
                ortosConClave.Count == 0 ? "sin vistas ortogonales" : "sin EdgeKeys en las curvas"));
        }

        // ── Sin señal HOY (asociación fina / evaluadores no cableados) → NotAvailable ──
        foreach (var pending in new[]
        {
            "critical_feature_coverage", "datum_correctness",
            "functional_dimensions_from_correct_datum_pct", "toleranced_dimensions_baseline_pct",
            "incorrect_tolerance_chain_count",
            // view_unique_information_pct salió de esta lista (F5, 04-08): se calcula arriba.
            "redundant_view_count", "section_utility_score", "reading_path_cost",
            "adp_execution_fidelity", "adp_critical_goal_coverage", "adp_planned_view_execution_pct",
            "adp_missing_planned_view_count", "adp_unplanned_view_count",
            "dso_prediction_error", "dso_winning_strategy_regret",
            "bom_balloon_consistency", "run_instability_cost",
        })
            metrics.Add(NotAvailable(pending, "evaluador/asociación pendiente (PENDIENTES §F1e)"));

        // ── Candidatos a hard gate desde el QA oficial (observan, no bloquean) ──
        if (report != null)
        {
            evidence.Add(new QualityEvidence("score_oficial", report.OverallScore.ToString(CultureInfo.InvariantCulture)));
            if (report.Issues.Any(i => i.Category == "fuera-de-hoja"))
                findings.Add(new QualityFinding("hard_element_outside_usable_area",
                    MetricPolicy.InformationalCandidateGate, "el QA oficial reporta fuera-de-hoja"));
            if (report.Issues.Any(i => i.Category.StartsWith("fun-", StringComparison.Ordinal)))
                findings.Add(new QualityFinding("hard_missing_critical_thread",
                    MetricPolicy.InformationalCandidateGate, "aviso fun-* (rosca sin documentar)"));
        }

        var gate = HardGateEvaluator.Evaluate(findings);

        var context = new QualityContext(
            Family: "",                                   // clasificación por familia: la pone el llamador aguas arriba
            Purpose: montaje switch { true => "montaje", false => "comercial", null => "desconocido" },
            DocumentKind: montaje == true ? "iam" : "ipt",
            SheetFormat: "",
            SheetUsableWidthMm: (snapshot.Sheet.Border?.Width ?? 0) * 10.0,
            SheetUsableHeightMm: (snapshot.Sheet.Border?.Height ?? 0) * 10.0,
            ViewCount: snapshot.Views.Count,
            DimensionCount: snapshot.Dimensions.Count);

        return new DrawingQualityResult
        {
            DrawingId = drawingId,
            Versions = QualityVersionStamp.Current(),
            Context = context,
            HardGatePassed = gate.Passed,
            TechnicalScore = report?.OverallScore ?? -1,  // el score OFICIAL, sin tocar
            DocumentationScore = -1,                      // -1 = sin calcular (pesos 0; Fases 6-8)
            DimensioningScore = -1,
            PresentationScore = -1,
            ProfessionalSimilarityScore = -1,
            CalibrationCost = gate.Passed ? 0.0 : double.PositiveInfinity, // pesos 0 → coste 0
            Metrics = metrics,
            Findings = findings,
            Evidence = evidence,
        };
    }

    private static QualityMetricResult Make(string id, double value, double confidence, string evidenceRef)
    {
        var def = QualityMetricCatalog.Get(id);
        return new QualityMetricResult
        {
            MetricId = id, SchemaVersion = QualityMetricCatalog.SchemaVersion,
            RawValue = value, NormalizedValue = null,
            Weight = def.DefaultWeight, Confidence = confidence,
            Direction = def.Direction, Scope = def.Scope,
            Status = MetricStatus.Available, EvidenceRef = evidenceRef,
        };
    }

    private static QualityMetricResult NotAvailable(string id, string why) => Empty(id, MetricStatus.NotAvailable, why);
    private static QualityMetricResult NotApplicable(string id, string why) => Empty(id, MetricStatus.NotApplicable, why);

    private static QualityMetricResult Empty(string id, MetricStatus status, string why)
    {
        var def = QualityMetricCatalog.Get(id);
        return new QualityMetricResult
        {
            MetricId = id, SchemaVersion = QualityMetricCatalog.SchemaVersion,
            RawValue = null, NormalizedValue = null,
            Weight = def.DefaultWeight, Confidence = 0.0,
            Direction = def.Direction, Scope = def.Scope,
            Status = status, EvidenceRef = why,
        };
    }

    private static double Percentile(IReadOnlyList<double> sortedAscending, double p)
    {
        var index = (int)Math.Ceiling(p * sortedAscending.Count) - 1;
        return sortedAscending[Math.Clamp(index, 0, sortedAscending.Count - 1)];
    }
}

/// <summary>Serialización del resultado (Core construye el TEXTO; quien escribe ficheros es la
/// capa de E/S). JSON = fuente completa versionada; CSV = proyección plana para Excel
/// (`;` + punto decimal, cultura invariante — regla de los ficheros de calibración).</summary>
public static class QualityResultSerialization
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string ToJson(DrawingQualityResult result) => JsonSerializer.Serialize(result, Options);

    /// <summary>Lector tolerante: artefactos con campos de más se ignoran; los ausentes fallan
    /// alto SOLO si son required (contrato §2.3 — nunca inventar valores).</summary>
    public static DrawingQualityResult FromJson(string json) =>
        JsonSerializer.Deserialize<DrawingQualityResult>(json, Options)
        ?? throw new FormatException("quality.json vacío o nulo.");

    public const string MetricsCsvHeader = "Metrica;Estado;Valor;Peso;Confianza;Ambito;Evidencia";

    public static string ToMetricsCsv(DrawingQualityResult result)
    {
        var sb = new StringBuilder();
        sb.AppendLine(MetricsCsvHeader);
        foreach (var m in result.Metrics)
            sb.AppendLine(string.Join(';',
                m.MetricId,
                m.Status.ToString(),
                m.RawValue?.ToString("0.####", CultureInfo.InvariantCulture) ?? "", // vacío, JAMÁS 0
                m.Weight.ToString("0.####", CultureInfo.InvariantCulture),
                m.Confidence.ToString("0.##", CultureInfo.InvariantCulture),
                m.Scope.ToString(),
                m.EvidenceRef.Replace(';', ',')));
        return sb.ToString();
    }
}
