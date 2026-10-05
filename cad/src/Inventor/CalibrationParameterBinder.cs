using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Catálogo y aplicador de los PARÁMETROS CALIBRABLES del generador (plan de calibración
/// automática, Fase 4): la única traducción entre los nombres estables que maneja el módulo de
/// calibración (Core, puro) y los interruptores reales de la capa Inventor. El optimizador nunca
/// conoce un campo del generador, y el generador nunca conoce al optimizador — mismo patrón
/// planner/executor del resto del proyecto.
///
/// Los límites de cada parámetro salen de los valores MEDIDOS del proyecto (vigente y REVERT del
/// historial §12): el optimizador explora alrededor de lo conocido, no en el vacío. Los booleanos
/// viajan como enteros 0/1. Añadir un parámetro calibrable = añadir UNA entrada al catálogo.
/// </summary>
public static class CalibrationParameterBinder
{
    private sealed record Knob(
        ParameterDefinition Definition,
        Func<double> Get,
        Action<double> Set);

    private static readonly IReadOnlyList<Knob> Catalog = new List<Knob>
    {
        // Jerarquía de anidadas (vigente 1500, REVERT 600): explorar entre "laxa" y "más cara
        // que un solape" (2000, el tope físico del optimizador de layout).
        new(new ParameterDefinition("layout.pro_order_inversion_cost", 400, 2000, 200),
            () => DrawingLayoutHelpers.ProOrderInversionCost,
            v => DrawingLayoutHelpers.ProOrderInversionCost = v),

        // Leader kilométrico (vigente 700, REVERT 450): entre apenas-castigo y el precio del
        // cruce (800).
        new(new ParameterDefinition("layout.pro_leader_high_cost", 200, 800, 100),
            () => DrawingLayoutHelpers.ProLeaderHighCost,
            v => DrawingLayoutHelpers.ProLeaderHighCost = v),

        // Profundidad de confort (vigente OFF desde el gate 54ª — paquete B; el entrenamiento
        // contra el delineante puede reactivarla por familia si compensa).
        new(new ParameterDefinition("layout.enable_comfort_depth", 0, 1, 1, IsInteger: true),
            () => DrawingLayoutHelpers.EnableComfortDepth ? 1 : 0,
            v => DrawingLayoutHelpers.EnableComfortDepth = v >= 0.5),

        // R9 (96ª) — EL PRECIO de la profundidad de confort, no solo su interruptor.
        // Por qué se expone: hasta ahora era un `private const = 12`, el MISMO valor que
        // `DisplacementCostPerCm`. Mover una cota desde `d` hasta los 3 cm gratis ahorra
        // `(d−3)×12` de confort y paga `(d−3)×12` de desplazamiento ⇒ **neto EXACTAMENTE CERO**,
        // sea d=10 cm o d=50. El gradiente es PLANO: el optimizador no distingue entre dejar una
        // cota exiliada a 29 cm y traerla a 4. Y como un cruce vale 800 y una invasión de vista
        // 4000, quedarse quieto es estrictamente mejor. Medido en P010 (auxiliares de 29,4 cm con
        // Score 94) y en la Virola (leader de 737 mm).
        // El rango arranca en 12 (= comportamiento actual EXACTO) para que la A/B tenga su A.
        new(new ParameterDefinition("layout.comfort_depth_cost_per_cm", 12, 120, 12),
            () => DrawingLayoutHelpers.ComfortDepthCostPerCm,
            v => DrawingLayoutHelpers.ComfortDepthCostPerCm = v),

        // Huecos nobles (vigente ON).
        new(new ParameterDefinition("layout.enable_noble_free_regions", 0, 1, 1, IsInteger: true),
            () => DrawingLayoutHelpers.EnableNobleFreeRegions ? 1 : 0,
            v => DrawingLayoutHelpers.EnableNobleFreeRegions = v >= 0.5),

        // Peldaño de redistribución de escala (vigente 1, REVERT 0; 2 se midió net-negativo SIN
        // guardia — con la guardia AcceptScaleReduction el optimizador puede reevaluarlo).
        new(new ParameterDefinition("layout.max_scale_reduction_rungs", 0, 2, 1, IsInteger: true),
            () => DrawingLayoutHelpers.MaxScaleReductionRungs,
            v => DrawingLayoutHelpers.MaxScaleReductionRungs = (int)Math.Round(v)),

        // Suelo semántico del optimizador (vigente ON; es uno de los interruptores de bisección
        // de las regresiones −2 del lote 51-52).
        new(new ParameterDefinition("pipeline.enable_semantic_layout_priority", 0, 1, 1, IsInteger: true),
            () => PartDimensionPipeline.EnableSemanticLayoutPriority ? 1 : 0,
            v => PartDimensionPipeline.EnableSemanticLayoutPriority = v >= 0.5),

        // Presión LOCAL (plan "planificación visual" 2026-07-20): vigente 150 (activada por el
        // usuario como sustituto del confort — validación en corrida pendiente; REVERT 0). El
        // tope 400 la deja por debajo del cruce (800) — repartir cotas hacia el papel libre
        // nunca debe comprarse al precio de un cruce visible.
        new(new ParameterDefinition("layout.local_pressure_cost", 0, 400, 50),
            () => DrawingLayoutHelpers.LocalPressureCost,
            v => DrawingLayoutHelpers.LocalPressureCost = v),

        // Diámetro objetivo del detalle como fracción del lado menor útil (vigente 0,5 ≈ el
        // "~¼ de hoja" histórico). Subirlo deja CRECER los detalles cuando hay hueco —
        // SearchSpot solo acepta un zoom mayor si le encuentra sitio libre.
        new(new ParameterDefinition("pipeline.detail_target_sheet_fraction", 0.4, 0.8, 0.1),
            () => PartDimensionPipeline.DetailTargetSheetFraction,
            v => PartDimensionPipeline.DetailTargetSheetFraction = v),

        // Asignación global cota→vista por puntuación (plan_calidad.md P1): vigente OFF =
        // criterio histórico exacto (menos cargada → prioridad).
        new(new ParameterDefinition("pipeline.enable_global_view_assignment", 0, 1, 1, IsInteger: true),
            () => PartDimensionPipeline.EnableGlobalViewAssignment ? 1 : 0,
            v => PartDimensionPipeline.EnableGlobalViewAssignment = v >= 0.5),

        // Huecos fríos del mapa de calor como regiones libres (plan_evolucion2 F3 v2, 55ª):
        // vigente OFF = rejilla de ocupación histórica exacta.
        new(new ParameterDefinition("layout.enable_heatmap_free_regions", 0, 1, 1, IsInteger: true),
            () => DrawingLayoutHelpers.EnableHeatMapFreeRegions ? 1 : 0,
            v => DrawingLayoutHelpers.EnableHeatMapFreeRegions = v >= 0.5),

        // Detalles por saturación LOCAL (plan_evolucion2 F5 v1, 55ª): vigente OFF = sin medir.
        new(new ParameterDefinition("pipeline.enable_saturation_detail_trigger", 0, 1, 1, IsInteger: true),
            () => PartDimensionPipeline.EnableSaturationDetailTrigger ? 1 : 0,
            v => PartDimensionPipeline.EnableSaturationDetailTrigger = v >= 0.5),

        // Bucle QA activo — peldaño de saturación post-layout con guardia (plan_evolucion2
        // F9 v1, 57ª): vigente OFF.
        new(new ParameterDefinition("layout.enable_qa_action_loop", 0, 1, 1, IsInteger: true),
            () => DrawingLayoutHelpers.EnableQaActionLoop ? 1 : 0,
            v => DrawingLayoutHelpers.EnableQaActionLoop = v >= 0.5),

        // PERF-2 (93ª): presupuesto de cotas por hoja. Vigente 0 = APAGADO (sin techo, previo
        // EXACTO). El rango arranca en la referencia del delineante ampliada con holgura
        // (SuggestedLimit: 120 pieza / 200 conjunto) — el valor fino es del A/B, no inventado.
        new(new ParameterDefinition("pipeline.dimension_budget_limit", 0, 300, 30, IsInteger: true),
            () => PartDimensionPipeline.DimensionBudgetLimit,
            v => PartDimensionPipeline.DimensionBudgetLimit = (int)Math.Round(v)),

        // PERF-4 (93ª): salto de peldaños de la escalada por densidad predicha. Vigente OFF =
        // escalada peldaño a peldaño EXACTA.
        new(new ParameterDefinition("layout.enable_density_sheet_jump", 0, 1, 1, IsInteger: true),
            () => DrawingLayoutHelpers.EnableDensitySheetJump ? 1 : 0,
            v => DrawingLayoutHelpers.EnableDensitySheetJump = v >= 0.5),

        // PERF-5 (93ª): presupuesto de tiempo por plano en segundos (0 = guardia apagada).
        // Vigente 300 s: solo degrada piezas patológicas (la mediana de pieza es de ~1-2 min).
        new(new ParameterDefinition("layout.plane_time_budget_s", 0, 900, 60, IsInteger: true),
            () => DrawingLayoutHelpers.PlaneTimeBudgetMs / 1000.0,
            v => DrawingLayoutHelpers.PlaneTimeBudgetMs = Math.Max(0, v) * 1000.0),

        // 98ª (plan de legibilidad, H2): el ALCANCE del optimizador — la restricción activa
        // medida (9,6 cm de alcance contra defectos a 23-29 cm). 12 = comportamiento previo
        // EXACTO; ampliarlo es la mitad del experimento «alcance + gradiente» (la otra mitad es
        // layout.comfort_depth_cost_per_cm, ya expuesto). Tope 36 ≈ 28,8 cm, cubre el peor
        // defecto medido (29,4 cm) sin disparar el nº de candidatas más allá de ×3.
        new(new ParameterDefinition("layout.max_stagger_attempts", 12, 36, 4, IsInteger: true),
            () => DrawingLayoutHelpers.MaxStaggerAttempts,
            v => DrawingLayoutHelpers.MaxStaggerAttempts = (int)Math.Round(v)),

        // 98ª (PLAN_SEPARACION_PLANNER_LAYOUT §15): umbral de «arista despreciable» para anclar
        // cotas de posición, en cm de MODELO (escala-consciente desde la 97ª — ARQUITECTURA
        // §22.5). Vigente 3,0 = lo que el umbral viejo de papel valía a 1:10, SIN CALIBRAR
        // (PENDIENTES 0.2); exponerlo por familia es justo lo que pide el plan: una pieza pequeña
        // y una estructura grande no comparten criterio. El rango cubre las dos sondas del plan
        // de la 98ª (1,5 y 4,5).
        new(new ParameterDefinition("structure.minimum_edge_model_cm", 1.0, 6.0, 0.5),
            () => StructureDrawingBuilder.MinimumEdgeModelCm,
            v => StructureDrawingBuilder.MinimumEdgeModelCm = v),
    };

    /// <summary>Definiciones para el optimizador (nombre, límites, paso, tipo).</summary>
    public static IReadOnlyList<ParameterDefinition> Definitions =>
        Catalog.Select(k => k.Definition).ToList();

    /// <summary>Los valores VIGENTES del generador como punto inicial de la búsqueda.</summary>
    public static ParameterSet CurrentValues() => new(Catalog.Select(k =>
        new KeyValuePair<string, double>(k.Definition.Name, k.Get())));

    /// <summary>
    /// Aplica un punto del espacio al generador (con Clamp de seguridad: un valor fuera de
    /// límites es un bug del llamador, pero jamás debe llegar al generador). Los parámetros no
    /// presentes en el conjunto conservan su valor — permite calibrar un subconjunto.
    /// </summary>
    public static void Apply(ParameterSet parameters, Action<string>? log = null)
    {
        foreach (var knob in Catalog)
        {
            if (!parameters.TryGet(knob.Definition.Name, out var value)) continue;
            var clamped = knob.Definition.Clamp(value);
            if (Math.Abs(knob.Get() - clamped) < 1e-12) continue;
            log?.Invoke($"[Calibración] {knob.Definition.Name}: {knob.Get():0.###} → {clamped:0.###}.");
            knob.Set(clamped);
        }
    }

    /// <summary>Restaura TODOS los parámetros del catálogo a un punto guardado (p.ej. los
    /// vigentes capturados antes de una búsqueda) — el generador nunca debe quedarse con los
    /// valores del último punto explorado por accidente.</summary>
    public static void Restore(ParameterSet saved, Action<string>? log = null) => Apply(saved, log);
}
