namespace InventorDrawingAutomation.Core.Quality;

/// <summary>Definición declarativa de una métrica del catálogo (plan §5): id ESTABLE en
/// snake_case (jamás se reutiliza con otro significado), unidad, dirección, ámbito, política y
/// peso por defecto (0 salvo decisión registrada — hoy TODAS a 0).</summary>
public sealed record QualityMetricDefinition(
    string Id,
    string Description,
    string Unit,
    MetricDirection Direction,
    MetricScope Scope,
    MetricPolicy Policy,
    double DefaultWeight = 0.0,
    string ApplicablePurposes = "todas",
    double MinimumConfidence = 0.0);

/// <summary>
/// CATÁLOGO INICIAL de métricas (plan §5, primer incremento §15): registro declarativo — el
/// collector solo emite ids que existan aquí. Todas Informational (o candidatas a gate SIN
/// activar) y con peso 0: la promoción a Weighted/HardGate exige biblioteca regenerada +
/// validación humana + decisión registrada (Fases 6-8, PENDIENTES).
/// </summary>
public static class QualityMetricCatalog
{
    public const string SchemaVersion = "1.0.0";

    public static readonly IReadOnlyList<QualityMetricDefinition> All = new List<QualityMetricDefinition>
    {
        // ── Técnicas ya observables (Fase 2; fuente: FeatureVector/snapshot/QualityReport) ──
        new("text_text_overlap_count", "Solapes de texto de cota", "n", MetricDirection.LowerIsBetter, MetricScope.Technical, MetricPolicy.Informational),
        new("dimension_geometry_crossing_count", "Cruces aproximados ancla→texto", "n", MetricDirection.LowerIsBetter, MetricScope.Technical, MetricPolicy.Informational),
        new("crossings_per_dimension", "Cruces por cota (normalizado por oportunidad)", "n/cota", MetricDirection.LowerIsBetter, MetricScope.Technical, MetricPolicy.Informational),
        new("min_text_text_clearance_mm", "Separación mínima entre textos", "mm", MetricDirection.HigherIsBetter, MetricScope.Technical, MetricPolicy.Informational),
        new("leader_length_p90_mm", "Percentil 90 de longitud de leader", "mm", MetricDirection.LowerIsBetter, MetricScope.Technical, MetricPolicy.Informational),
        new("leader_length_p95_mm", "Percentil 95 de longitud de leader", "mm", MetricDirection.LowerIsBetter, MetricScope.Technical, MetricPolicy.Informational),
        new("sheet_occupation_pct", "Ocupación de hoja (vistas)", "%", MetricDirection.TargetRange, MetricScope.Presentation, MetricPolicy.Informational),
        new("negative_space_pct", "Espacio negativo", "%", MetricDirection.TargetRange, MetricScope.Presentation, MetricPolicy.Informational),
        new("closed_chain_count", "Cadenas de cotas cerradas residuales", "n", MetricDirection.LowerIsBetter, MetricScope.Dimensioning, MetricPolicy.Informational),
        new("chained_dimension_pct", "Lineales encadenadas", "%", MetricDirection.TargetRange, MetricScope.Dimensioning, MetricPolicy.Informational),
        new("baseline_group_count", "Grupos desde referencia común", "n", MetricDirection.TargetRange, MetricScope.Dimensioning, MetricPolicy.Informational),
        new("repeat_value_nx_candidate_count", "Valores repetidos candidatos a nota N×", "n", MetricDirection.LowerIsBetter, MetricScope.Dimensioning, MetricPolicy.Informational),
        new("redundant_dimension_pruned_count", "Redundantes podadas por el pipeline (F1a)", "n", MetricDirection.TargetRange, MetricScope.Dimensioning, MetricPolicy.Informational),

        // ── Prioritarias §15 con señal disponible hoy ──
        new("dimension_information_efficiency", "Cotas por vista (economía de información)", "cotas/vista", MetricDirection.TargetRange, MetricScope.Dimensioning, MetricPolicy.Informational),
        new("local_legibility_min", "Legibilidad local mínima (separación mínima impresa)", "mm", MetricDirection.HigherIsBetter, MetricScope.Presentation, MetricPolicy.Informational),
        new("critical_feature_coverage", "Features críticos con cota (roscas 3D documentadas)", "fraccion", MetricDirection.HigherIsBetter, MetricScope.Documentation, MetricPolicy.Informational, MinimumConfidence: 0.3),
        new("run_instability_cost", "Coste de inestabilidad entre repeticiones", "coste", MetricDirection.LowerIsBetter, MetricScope.Runtime, MetricPolicy.Informational),

        // ── ADP medido contra el plano real (Fase 4; evaluador puro, cableado COM pendiente) ──
        new("adp_execution_fidelity", "Fidelidad de ejecución del plan ADP", "fraccion", MetricDirection.HigherIsBetter, MetricScope.Adp, MetricPolicy.Informational),
        new("adp_critical_goal_coverage", "Objetivos CRÍTICOS del ADP cubiertos por vistas ejecutadas", "fraccion", MetricDirection.HigherIsBetter, MetricScope.Adp, MetricPolicy.Informational),
        new("adp_planned_view_execution_pct", "Vistas planificadas ejecutadas", "%", MetricDirection.HigherIsBetter, MetricScope.Adp, MetricPolicy.Informational),
        new("adp_missing_planned_view_count", "Vistas planificadas ausentes", "n", MetricDirection.LowerIsBetter, MetricScope.Adp, MetricPolicy.Informational),
        new("adp_unplanned_view_count", "Vistas no planificadas presentes", "n", MetricDirection.TargetRange, MetricScope.Adp, MetricPolicy.Informational),

        // ── DSO medido (modo ObservedSelectedOnly; error/regret exigen observación por
        //    estrategia = modo EvaluateAllStrategies, gated a corrida de calibración) ──
        new("dso_prediction_error", "|score predicho − calidad observada| de la estrategia elegida", "puntos", MetricDirection.LowerIsBetter, MetricScope.Dso, MetricPolicy.Informational),
        new("dso_winning_strategy_regret", "Regret de la estrategia elegida vs mejor observada", "puntos", MetricDirection.LowerIsBetter, MetricScope.Dso, MetricPolicy.Informational),

        // ── Acotación profesional (datums: exigen asociación cota→datum = mining fino F3a) ──
        new("datum_correctness", "Cotas funcionales desde el datum correcto (ponderado)", "fraccion", MetricDirection.HigherIsBetter, MetricScope.Dimensioning, MetricPolicy.Informational, MinimumConfidence: 0.5),
        new("functional_dimensions_from_correct_datum_pct", "Funcionales desde datum correcto", "%", MetricDirection.HigherIsBetter, MetricScope.Dimensioning, MetricPolicy.Informational, MinimumConfidence: 0.5),
        new("toleranced_dimensions_baseline_pct", "Toleradas acotadas en baseline", "%", MetricDirection.HigherIsBetter, MetricScope.Dimensioning, MetricPolicy.Informational),
        new("incorrect_tolerance_chain_count", "Toleradas dentro de cadena (acumulan)", "n", MetricDirection.LowerIsBetter, MetricScope.Dimensioning, MetricPolicy.Informational),

        // ── Vistas (exigen asociación información↔vista fina — v1 parcial) ──
        new("view_unique_information_pct", "Vistas con información exclusiva", "%", MetricDirection.HigherIsBetter, MetricScope.Documentation, MetricPolicy.Informational),
        new("redundant_view_count", "Vistas sin información exclusiva", "n", MetricDirection.LowerIsBetter, MetricScope.Documentation, MetricPolicy.Informational),
        new("section_utility_score", "Utilidad de secciones", "score", MetricDirection.HigherIsBetter, MetricScope.Documentation, MetricPolicy.Informational),
        new("detail_utility_score", "Utilidad de detalles (cotas migradas por detalle)", "cotas/detalle", MetricDirection.HigherIsBetter, MetricScope.Documentation, MetricPolicy.Informational),
        new("reading_path_cost", "Coste de la trayectoria de lectura", "coste", MetricDirection.LowerIsBetter, MetricScope.Presentation, MetricPolicy.Informational),

        // ── BOM/globos (solo montaje) ──
        new("bom_balloon_consistency", "Consistencia BOM↔globos", "fraccion", MetricDirection.HigherIsBetter, MetricScope.Documentation, MetricPolicy.Informational, ApplicablePurposes: "montaje"),

        // ── Candidatos a hard gate (plan §5.1) — detectores SIN fiabilidad demostrada:
        //    observan, JAMÁS bloquean hasta pruebas de falsos positivos (Fase 8) ──
        new("hard_element_outside_usable_area", "Elemento fuera del área útil", "hallazgo", MetricDirection.LowerIsBetter, MetricScope.Technical, MetricPolicy.InformationalCandidateGate),
        new("hard_generation_or_com_error", "Generación incompleta o COM inválido", "hallazgo", MetricDirection.LowerIsBetter, MetricScope.Runtime, MetricPolicy.InformationalCandidateGate),
        new("hard_wrong_purpose", "Comercial y montaje cruzados", "hallazgo", MetricDirection.LowerIsBetter, MetricScope.Professional, MetricPolicy.InformationalCandidateGate),
        new("hard_missing_critical_thread", "Rosca crítica sin indicar (fun-*)", "hallazgo", MetricDirection.LowerIsBetter, MetricScope.Documentation, MetricPolicy.InformationalCandidateGate),
    };

    private static readonly Dictionary<string, QualityMetricDefinition> ById =
        All.ToDictionary(d => d.Id, StringComparer.Ordinal);

    public static QualityMetricDefinition Get(string id) =>
        ById.TryGetValue(id, out var d)
            ? d
            : throw new KeyNotFoundException($"Métrica desconocida en el catálogo: '{id}'.");

    public static bool Contains(string id) => ById.ContainsKey(id);
}
