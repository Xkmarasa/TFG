namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>
/// Asesor de ACCIONES del QA (plan_calidad.md, Fase 7 v1): traduce los síntomas medibles de un
/// plano (métricas del vector de características) a la acción que un delineante tomaría — crear
/// un detalle, revisar una vista, redistribuir cotas, recolocar. SOLO PROPONE, no ejecuta: la
/// misma disciplina que <c>SemanticCalibrationAdvisor</c> (medir → proponer → decidir con
/// corrida). Sus sugerencias viajan en las Estadísticas del <c>.quality.txt</c> (vía
/// <see cref="CalibrationReportBridge"/>) para que la revisión humana — y, en la Fase 7
/// completa, el bucle de escalada — las tenga delante del plano al que se refieren.
/// </summary>
public static class QualityActionAdvisor
{
    // Umbrales de disparo — configuración nombrada; calibrarlos es trabajo de corrida, no de
    // edición. Los de leader/cruces son coherentes con el optimizador y el QA (leader "largo"
    // >100 mm = LeaderLongCm; los planos del delineante casi nunca superan ~78 mm según
    // --patrones sobre los 227).
    public const double SaturatedPeakPressure = 2.0;   // presión máxima local "zona saturada"
    public const double LongLeaderMm = 100.0;          // leader máximo tolerable
    public const int ManyCrossings = 3;                // cruces aproximados "muchos"
    public const double LowBalancePct = 55.0;          // equilibrio H o V pobre
    // F4 v2 (plan_evolucion2, 55ª): detalle "pequeño" = ampliación real (escala detalle /
    // escala principal) apenas por encima del mínimo legible (MinZoomFactor 1,8); vista
    // "sobrecargada" = más cotas de las que una vista lee cómodamente.
    public const double SmallDetailZoomRatio = 2.0;
    public const int OverloadedViewDims = 12;

    /// <summary>Acciones sugeridas para el plano descrito por <paramref name="vector"/> (vacía =
    /// nada que proponer). Determinista y de coste nulo — puro examen de métricas.</summary>
    public static List<string> Advise(FeatureVector vector)
    {
        var actions = new List<string>();
        double Metric(string name) => vector.TryGet(name, out var v) ? v : 0.0;

        if (Metric("presion_max") > SaturatedPeakPressure)
            actions.Add(FormattableString.Invariant(
                $"zona saturada (presión máx {Metric("presion_max"):0.##}) → crear vista de detalle o migrar cotas de esa zona"));

        if (Metric("leader_max_mm") > LongLeaderMm)
            actions.Add(FormattableString.Invariant(
                $"leader excesivo ({Metric("leader_max_mm"):0} mm) → acercar la vista al elemento o reubicar el texto"));

        if (Metric("cruces_leader_aprox") >= ManyCrossings)
            actions.Add(FormattableString.Invariant(
                $"cruces concentrados ({Metric("cruces_leader_aprox"):0}) → redistribuir cotas entre vistas"));

        if (vector.TryGet("equilibrio_horizontal_pct", out var eh) && eh < LowBalancePct)
            actions.Add(FormattableString.Invariant(
                $"desequilibrio horizontal ({eh:0} %) → recolocar vistas o mover anotación al lado vacío"));

        if (vector.TryGet("equilibrio_vertical_pct", out var ev) && ev < LowBalancePct)
            actions.Add(FormattableString.Invariant(
                $"desequilibrio vertical ({ev:0} %) → recolocar vistas o mover anotación al lado vacío"));

        // F4 v2 — detalle pequeño → aumentar escala (mando: pipeline.detail_target_sheet_fraction).
        if (Metric("vistas_detalle") > 0 && Metric("escala_principal") > 0 &&
            Metric("escala_detalle_media") / Metric("escala_principal") < SmallDetailZoomRatio)
            actions.Add(FormattableString.Invariant(
                $"detalle pequeño (ampliación ×{Metric("escala_detalle_media") / Metric("escala_principal"):0.#}) → aumentar la escala del detalle si hay papel"));

        // F4 v2 — vista sobrecargada → migrar dimensiones (detalles o asignación global).
        if (Metric("cotas_por_vista_max") >= OverloadedViewDims)
            actions.Add(FormattableString.Invariant(
                $"vista sobrecargada ({Metric("cotas_por_vista_max"):0} cotas) → migrar dimensiones a detalle u otra vista"));

        return actions;
    }
}
