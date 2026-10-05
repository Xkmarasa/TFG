using Inventor;
using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Inventor;

/// <summary>
/// Coordinador del PIPELINE DE COTAS de un plano de pieza (la fase <c>produceDimensions</c> de la
/// escalada): recuperar → normalizar → perfil → deduplicar → validar contra geometría → radiales
/// que faltan → sacar ⌀ interiores → abanicar concéntricos → detalles de clústeres densos →
/// contorno del blank. Extraído de <see cref="PartDrawingBuilder"/> (35ª tanda, cierre del punto
/// #1 de la revisión: el builder queda como ORQUESTADOR de fases y este coordinador concentra el
/// dominio "generación de cotas"). Las DECISIONES viven en los planners de Core (perfil,
/// prioridad, abanico, leaders, alineación, optimizador, migración, valla, contorno, radiales);
/// aquí solo la ejecución COM y el encadenado de pasos.
///
/// Ciclo de vida: UNA instancia por <c>Build</c>, compartiendo el <see cref="PartBuildContext"/>
/// de esa generación (tabla de información + vistas de detalle persisten entre vueltas de la
/// escalada de hoja).
///
/// Los mensajes de log usan el prefijo <c>[PartDimensionPipeline]</c> desde la 48ª tanda
/// (hasta entonces conservaban <c>[PartDrawingBuilder]</c> para la comparación 1:1 de logs del
/// refactor; la corrida promovida como referencia en la 48ª ya lleva el prefijo nuevo).
/// </summary>
internal sealed class PartDimensionPipeline
{
    private const int MaxCurvesScannedPerView = 4000;

    // Por debajo de esto una discrepancia entre la Model Dimension y la geometría medida se
    // considera ruido de redondeo, no una cota realmente desactualizada (unidades API: cm).
    private const double GeometryMismatchToleranceCm = 0.01; // 0,1 mm

    private readonly Application _inventorApp;
    private readonly Action<string> _log;
    private readonly DetailClusterPlanner _clusterPlanner;
    private readonly DetailDimensionMigrator _detailMigrator;
    private readonly PartBuildContext _context;
    private readonly IPlaneProfile _profile;

    // Interruptor del plan de acotado §7: la semántica aporta un SUELO de peso al optimizador
    // (críticas: toleradas/funcionales/envolvente resisten como una dimensión general). Con
    // false, SemanticWeightFloorOf devuelve siempre 1,0 = comportamiento previo.
    // MUTABLE e internal (plan de calibración automática): el único escritor legítimo además
    // de este inicializador es CalibrationParameterBinder; el default vigente no cambia.
    // Bisección 54ª (corrida 20260720_110902, semántica OFF a solas): las 3 regresiones del
    // gate NO cambian (P010 82, P011 98, P015 98 — idénticas) y P008 sube 98→100. Este
    // interruptor queda EXONERADO como causa del gate; apagarlo es score-neutral (+2) y es la
    // dirección del estilo del delineante (entrenamiento contra los 227). Default vigente: true
    // (cambiarlo es decisión del gate, no de la bisección).
    internal static bool EnableSemanticLayoutPriority = true;

    // Plan "planificación visual" (2026-07-20), punto 6 — "los detalles podrían crecer":
    // diámetro objetivo del detalle como FRACCIÓN del lado menor útil de la hoja. El vigente
    // 0,5 es el "~¼ de hoja" histórico (25ª); subirlo deja entrar zooms estándar mayores en
    // ZoomCandidates, y SearchSpot solo acepta un zoom si ENCUENTRA HUECO libre para él — es
    // decir, los detalles crecen únicamente cuando sobra papel, nunca a costa de otra cosa.
    // MUTABLE e internal (calibración): el único escritor legítimo además de este inicializador
    // es CalibrationParameterBinder (knob pipeline.detail_target_sheet_fraction); el default
    // vigente NO cambia el comportamiento.
    internal static double DetailTargetSheetFraction = 0.5;

    // plan_calidad.md Fase 1 (P1) — asignación GLOBAL de cotas a vistas: cuando la misma medida
    // es válida en varias vistas, la propietaria se decide por PUNTUACIÓN
    // (DimensionViewAssignmentPlanner: carga + escala + prioridad) en vez del criterio histórico
    // "menos cargada, luego prioridad". OFF por defecto = decisión actual EXACTA. MUTABLE con la
    // disciplina del binder (knob pipeline.enable_global_view_assignment).
    internal static bool EnableGlobalViewAssignment = true; // ⚡79ª ACTIVADO (usuario); REVERT: false

    /// <summary>
    /// 🕳️ **ATRIBUCIÓN DEL Ø A LA VISTA DONDE EL TALADRO SE VE REDONDO** (31ª) — «la mitad
    /// BENIGNA» que PENDIENTES §0.4 lleva pendiente de A/B desde la 98ª, y que hasta hoy **no se
    /// podía medir** porque su productor estaba muerto.
    ///
    /// **Qué gobierna**: si `MatchesHoleView` llega al `DimensionViewAssignmentPlanner` (Core) con
    /// el hecho real o con `false`. El hecho lo extrae `EsRedonda` de `ArbitrationRequiredView`
    /// —la señal VIVA de `HoleViewSelector`, la misma que consume el `ViewAuthorityEngine`—.
    ///
    /// **Por qué nace aquí y OFF** (⚠️ revisar si se retoma): en la limpieza de la 31ª se borró
    /// `EnableHoleViewSelection` por inerte, y con él `RequiredHoleView`, que era **la única
    /// fuente** de `EsRedonda`. Dejar la señal sin fuente habría tirado geometría buena junto con
    /// el mecanismo malo (matiz del usuario, y correcto: *«borrar el flag es correcto, borrar la
    /// señal NO»*). Re-cablearla a la fuente viva la resucita — pero entonces `MatchesHoleView`
    /// pasa de ser `false` SIEMPRE (lo que era en producción) a ser cierto a veces ⇒ **cambia la
    /// salida**, y eso no cabe en una limpieza.
    ///
    /// ⇒ Con **OFF la salida es IDÉNTICA** a la de antes del borrado; con **ON la A/B de §0.4 por
    /// fin es POSIBLE**. El saldo de la limpieza es que un frente que estaba *muerto y disfrazado
    /// de pendiente* pasa a estar *vivo y medible*.
    ///
    /// **Su A/B, cuando toque**: A = producción · B = este flag ON. Gates: score plano a plano ·
    /// **Document de los pares** (es una decisión de dónde vive la cota: el eje que la juzga es el
    /// del delineante, no el del QA) · banco = los 7 rojos declarados. Sujeto natural: el canario
    /// (P100 es el plano de taladros; `[ViewPlan] Required:Top` ya declarado). REVERT: false.
    /// </summary>
    internal static bool EnableHoleDiameterViewAttribution = false;

    // plan_evolucion2 F5 v1 (55ª) — detalles por SATURACIÓN LOCAL: si alguna zona de la hoja
    // supera SaturationDetailPressure en el mapa de calor (medido ANTES de decidir clústeres),
    // la migración a detalles se vuelve agresiva (mínimo 2 cotas por clúster) aunque la
    // densidad GLOBAL no llegue al umbral — la versión zonal del "esta zona está demasiado
    // cargada". OFF por defecto = coste y comportamiento vigentes EXACTOS (ni siquiera se mide);
    // knob pipeline.enable_saturation_detail_trigger.
    internal static bool EnableSaturationDetailTrigger = true; // ⚡79ª ACTIVADO (usuario); REVERT: false
    internal static double SaturationDetailPressure = 1.0;

    // Suelo semántico por cota del conjunto de trabajo VIGENTE (se reconstruye por vuelta de
    // la escalada, junto con las cotas). Identidad de referencia: mismas claves que las cotas
    // reales del plano.
    private readonly Dictionary<GeneralDimension, double> _semanticFloors =
        new(ReferenceEqualityComparer.Instance);

    // ── PERF-3 (93ª): CACHÉ de cajas de texto — la regla de la casa "leer COM una vez" que este
    // pipeline incumplía: la MISMA caja se re-leía en dedup (mapa de calor + puntuación),
    // detección de abanicos, densidad y presión, por fase y por vuelta (~114 ms/cota medidos,
    // cross-process). La caché devuelve valores IDÉNTICOS mientras el texto no se mueva; se
    // INVALIDA en cada escritura de Text.Origin del pipeline y se VACÍA tras cada migración a
    // detalle (el migrador recoloca cotas) y al inicio de cada Produce (cotas nuevas por vuelta).
    // REVERT: false → cada consulta vuelve a leer COM (comportamiento previo EXACTO).
    internal static bool EnableTextBoxCache = true;
    private readonly Dictionary<GeneralDimension, LayoutBox?> _textBoxCache =
        new(ReferenceEqualityComparer.Instance);

    /// <summary>Caja del texto de una cota, cacheada por vuelta (PERF-3). Con la caché apagada
    /// delega tal cual en <see cref="InventorDimensions.TryTextBox"/>.</summary>
    private LayoutBox? CachedTextBox(GeneralDimension dim)
    {
        if (!EnableTextBoxCache) return InventorDimensions.TryTextBox(dim);
        if (_textBoxCache.TryGetValue(dim, out var cached)) return cached;
        var box = InventorDimensions.TryTextBox(dim);
        _textBoxCache[dim] = box;
        return box;
    }

    /// <summary>El texto de esta cota acaba de moverse: su caja cacheada ya no vale.</summary>
    private void InvalidateTextBox(GeneralDimension dim) => _textBoxCache.Remove(dim);

    // pla_sematica.md v3 Fase 5 (64ª): política de detalles que ESTA vuelta obedece. La capa de
    // layout ya NO lee _profile.Details para decidir detalles — recibe la política del
    // DocumentPlan (el planner) y la EJECUTA. Se fija al inicio de cada Produce (mismo patrón que
    // _semanticFloors). Default = la del perfil, para el caso legado sin plan (y hasta que
    // Produce la reciba) — por construcción, mismos valores que antes.
    private ProfileDetailConfig _detailPolicy = ProfileDetailConfig.Default;

    /// <summary>Suelo de peso semántico de una cota del conjunto de trabajo (1,0 si no tiene
    /// semántica crítica o el interruptor está apagado). Lo consume el optimizador vía
    /// <c>ComputeDimensionArrangement</c> — cableado del plan de acotado §7.</summary>
    public double SemanticWeightFloorOf(GeneralDimension dim) =>
        _semanticFloors.TryGetValue(dim, out var floor) ? floor : 1.0;

    /// <summary>Nº de cotas que la ÚLTIMA <see cref="Produce"/> migró a vistas de detalle (suma de
    /// radiales+angulares+lineales de todos los clústeres). Se reinicia en cada vuelta de la
    /// escalada, así que tras el bucle refleja la vuelta final (la que se conserva). Lo lee
    /// <c>PartDrawingBuilder</c> para la estadística <c>detalle_migracion_pct</c> del punto nº12 —
    /// una observación, no toca el score.</summary>
    public int LastDetailMigratedCount { get; private set; }

    /// <summary>F1a (86ª-ter): PODA DE REDUNDANTES ejecutada — la regla cadena-cerrada
    /// (ISO 129, siguientes.txt motor 4) deja de ser aviso: el eslabón derivable se BORRA del
    /// plano. REVERT: false → ninguna cota se elimina (aviso solo, comportamiento previo).</summary>
    internal static bool EnableRedundancyPruning = true;

    // PERF-2 (93ª) — PRESUPUESTO DE COTAS POR HOJA (DimensionBudgetPlanner): techo duro de
    // cotas tras el filtro de perfil, con la prioridad que YA consume el optimizador (generales
    // por banda + suelo semántico de críticas). Las CRÍTICAS jamás se recortan; lo descartado se
    // DECLARA en el log y en la estadística `presupuesto_descartadas`. Motivación medida (Inkjet
    // 29-07): 979 cotas conservadas → 19 min de pieza; el coste es COM × cotas × vueltas, y
    // recortar ANTES del dedup abarata todas las fases posteriores. Unlimited (0) = APAGADO,
    // comportamiento previo EXACTO. Activar exige corrida A/B (techo sugerido:
    // DimensionBudgetPlanner.SuggestedLimit). Knob de calibración: pipeline.dimension_budget_limit.
    // ⚡ ADOPTADO en la A/B nocturna 93ª-quater (contexto_ausente.md ciclo 3): 14142 con 0
    // diferencias y jueces verdes; Inkjet pasa de MORIR a 90 min a TERMINAR en 3h30 (117
    // planos) con score medio IDÉNTICO (75,9 vs 75,9 en los 46 comunes). 120 = SuggestedLimit
    // de pieza. REVERT: DimensionBudgetPlanner.Unlimited.
    // 🏛️ NATURALEZA (98ª, PLAN_SEPARACION_PLANNER_LAYOUT §3): esto es una GUARDIA DE SEGURIDAD
    // contra piezas patológicas (coste COM), NO una regla de delineación — 120 no es «el máximo
    // profesional de cotas». Cuántas cotas lleva un plano lo decide el DimensionPlan (el
    // delineante lleva 8,3 de media contra nuestras 3,5: el problema es acotar DE MENOS).
    internal static int DimensionBudgetLimit = 120;

    /// <summary>Cotas descartadas por el presupuesto en la ÚLTIMA <see cref="Produce"/> (vuelta
    /// final de la escalada, mismo patrón que <see cref="LastRedundantPrunedCount"/>).</summary>
    public int LastBudgetDroppedCount { get; private set; }

    /// <summary>Cotas redundantes podadas en la ÚLTIMA <see cref="Produce"/> (vuelta final de la
    /// escalada, mismo patrón que <see cref="LastDetailMigratedCount"/>).</summary>
    public int LastRedundantPrunedCount { get; private set; }

    /// <summary>Metadatos (dominio, sin COM) de las cotas que sobrevivieron el filtro de perfil
    /// en la ÚLTIMA <see cref="Produce"/> — mismo criterio de "vuelta final" que
    /// <see cref="LastDetailMigratedCount"/>. Lo lee <c>PartDrawingBuilder</c> para
    /// <c>SemanticReportBridge</c> (pla_sematica.md Fase 5): descubrir relaciones semánticas
    /// entre cotas del plano ya construido, sin volver a tocar Inventor.</summary>
    public IReadOnlyList<DimensionMetadata> LastKeptDimensionMetadata { get; private set; } =
        Array.Empty<DimensionMetadata>();

    // Cotas FUNCIONALES por valor (puente final §3): decisión humana en cotas-funcionales.csv,
    // ligada por el builder a la pieza en curso. Null = sin registro (comportamiento previo).
    private readonly Func<double, bool>? _isFunctionalValueMm;

    public PartDimensionPipeline(
        Application inventorApp, Action<string> log,
        DetailClusterPlanner clusterPlanner, DetailDimensionMigrator detailMigrator,
        PartBuildContext context, IPlaneProfile profile,
        Func<double, bool>? isFunctionalValueMm = null)
    {
        _inventorApp = inventorApp;
        _log = log;
        _clusterPlanner = clusterPlanner;
        _detailMigrator = detailMigrator;
        _context = context;
        _profile = profile;
        _isFunctionalValueMm = isFunctionalValueMm;
    }

    /// <summary>
    /// Ejecuta el pipeline completo sobre las vistas acotables y devuelve el conjunto de trabajo
    /// final de cotas del plano (las mismas que consumirá el optimizador/QA y los chequeos
    /// finales de tabla). <paramref name="ensureContour"/> añade el contorno del blank (chapa:
    /// Retrieve casi nunca lo trae del desarrollo); <paramref name="aggressiveDetails"/> baja el
    /// mínimo de cotas por clúster a 2 (reintento de chapa plana saturada).
    /// <paramref name="detailPolicy"/> (pla_sematica.md v3 Fase 5): la política de detalles que el
    /// generador OBEDECE — viene del <c>DocumentPlan</c>, no se lee ya del perfil aquí dentro.
    /// </summary>
    public List<GeneralDimension> Produce(
        Sheet sheet, DrawingView[] orthoViews, BuildProfiler profiler,
        bool ensureContour, bool aggressiveDetails, ProfileDetailConfig detailPolicy)
    {
        _detailPolicy = detailPolicy;
        LastDetailMigratedCount = 0; // esta vuelta de la escalada empieza sin migraciones contadas
        _deletionsByReason.Clear();  // 99.3: el desglose de borrados es de ESTA vuelta (patrón Last*)
        _textBoxCache.Clear();       // PERF-3: las cotas de la vuelta anterior ya no existen
        AlignmentRegistry.Clear();   // ALIGN A1: el registro N1 es de ESTA vuelta (las cotas anteriores ya no existen)
        _log("[PartDimensionPipeline] Recuperando cotas de modelo (Retrieve Dimensions)...");
        var retrievedByView = profiler.Measure("retrieve", () => RetrieveDimensions(sheet, orthoViews));

        var normalized = NormalizeRetrievedDimensions(retrievedByView);
        LastRetrievedCount = normalized.Count; // 99.3 (DimensionSource): el origen Retrieved, contado

        // El perfil (dominio) decide sobre metadatos construidos UNA vez con el texto
        // cacheado en la normalización; el emparejado metadato→cota es por posición.
        // Nunca re-leer Dim.Text aquí: una cota corrupta lanza E_FAIL al leer su texto
        // (P002/P004 de 14142-9077-301, perdía la pieza entera), y emparejar por texto
        // confundía cotas distintas con el mismo valor.
        var metadata = normalized
            .Select(e => new DimensionMetadata(
                e.Text, e.Classification.Classification, WithFunctionalTag(e.Dim, e.Classification.Tags)))
            .ToList();
        var keptMetadata = _profile
            .FilterDimensions(metadata)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        var profileFiltered = normalized
            .Where((entry, index) => keptMetadata.Contains(metadata[index]))
            .Select(entry => (entry.Dim, entry.View))
            .ToList();

        // pla_sematica.md Fase 5: metadatos de la vuelta final que SÍ terminan en el plano —
        // el builder los lee después de Produce (mismo patrón que LastDetailMigratedCount) para
        // descubrir relaciones/recomendaciones semánticas y volcarlas como Estadísticas del QA
        // (nunca inciden en el score ni en la geometría).
        LastKeptDimensionMetadata = metadata.Where(keptMetadata.Contains).ToList();

        // SUELO SEMÁNTICO por cota (plan de acotado §7): las críticas — toleradas → Inspection,
        // funcionales, globales — resisten en el optimizador como una dimensión general. Se
        // reconstruye por vuelta (las cotas de la vuelta anterior ya no existen).
        _semanticFloors.Clear();
        if (EnableSemanticLayoutPriority)
        {
            for (var i = 0; i < normalized.Count; i++)
            {
                if (!keptMetadata.Contains(metadata[i])) continue;
                var info = DimensionSemanticClassifier.Instance.Classify(metadata[i], _profile.Context);
                if (info.IsCritical)
                    _semanticFloors[normalized[i].Dim] = SemanticPriority.CriticalWeightFloor;
            }
        }

        _log($"[PartDimensionPipeline] {profileFiltered.Count} cotas conservadas tras aplicar el perfil {_profile.Name}. Eliminando duplicadas entre vistas...");

        // PERF-2 (93ª): presupuesto de cotas ANTES del dedup — con techo, las de menor prioridad
        // se eliminan del plano aquí y ninguna fase posterior (dedup/radiales/detalles, todas
        // COM × cotas) paga por ellas. Gated: sin techo, ni una lectura extra.
        LastBudgetDroppedCount = 0;
        // 93ª-septies: el techo puede venir de la RECETA del estrato (la mediana MEDIDA de cotas de
        // ese grupo: 2 en Estructuras×Chapa×simple, 5 en Tolvas, 23 en Chapa×media) en vez de del
        // número único. Este es el pipeline de PIEZA, así que el nivel es `fabricacion` por
        // construcción. Con `EnableRecipeBudget` OFF devuelve el límite de siempre.
        var budgetLimit = Core.VirtualDrafter.PolicyConsumptionGate.EffectiveDimensionBudget(
            DimensionBudgetLimit, Core.Pke.PlanoLevel.Fabricacion);
        if (budgetLimit != DimensionBudgetLimit)
            _log($"[PartDimensionPipeline] Presupuesto de cotas POR RECETA del estrato: {budgetLimit} " +
                 $"(el techo general era {DimensionBudgetLimit}).");

        if (budgetLimit > DimensionBudgetPlanner.Unlimited &&
            profileFiltered.Count > budgetLimit)
        {
            profileFiltered = profiler.Measure("presupuesto", () => ApplyDimensionBudget(profileFiltered, budgetLimit));
        }

        var deduped = profiler.Measure("dedup", () => DeduplicateAcrossViews(profileFiltered));

        ValidateAgainstGeometry(deduped);

        // F1a (86ª-ter): PODA DE REDUNDANTES — «¿esta cota aporta información nueva?» ejecutado.
        // La decisión (qué eslabón sobra en una cadena cerrada por su envolvente) es de Core
        // (RedundancyResolutionPlanner, testeado); aquí solo se ejecuta el borrado COM con
        // verificación. Las críticas (_semanticFloors) jamás se podan. Antes de radiales/detalles:
        // las lineales de Retrieve ya están todas y ninguna fase posterior crea cadenas nuevas.
        LastRedundantPrunedCount = 0;
        if (EnableRedundancyPruning)
            profiler.Measure("redundantes", () => PruneClosedChainRedundancy(deduped));

        var added = profiler.Measure("radiales", () => AddMissingRadialDimensions(sheet, orthoViews, deduped));
        deduped.AddRange(added);

        // Ø con el texto DENTRO de la pieza (Ø305 de P010, revisión del delineante):
        // el texto sale fuera de la vista con leader corto ANTES del abanico, que
        // después refina los grupos concéntricos partiendo de esta posición.
        RelocateInsideDiameterTexts(sheet, orthoViews, deduped);

        // Abanico UNIFICADO de radios concéntricos: recuperadas + añadidas juntas —
        // los radios pequeños casi concéntricos recuperados (P010 R10/R2) salían por
        // rayos casi iguales y el abanicado de creación no los tocaba.
        FanConcentricRadialDimensions(sheet, orthoViews, deduped);

        // Clústeres densos de cotas LOCALES (radiales pequeñas, angulares y lineales
        // cortas) → vistas de DETALLE ampliadas y las cotas migran allí (24ª tanda:
        // hasta 3 detalles por plano, uno por clúster, ordenados por densidad; la
        // densidad de anotaciones de la hoja relaja el mínimo de cotas por clúster;
        // en el reintento de chapa plana saturada el mínimo baja SIEMPRE a 2 —
        // petición 2026-07-10: una sola vista, la congestión se descarga en detalles).
        // Ante cualquier fallo, el estado original se conserva.
        // El PLAN DOCUMENTAL decide si este plano migra clústeres a detalles (pla_sematica.md v3
        // Fase 5 — antes lo leía el layout del perfil): pieza/chapa lo hacen (default), estructura
        // no (ni pasa por aquí). Mismos valores que antes: el plan se construye desde el perfil.
        if (_detailPolicy.MigrateDenseClusters)
            profiler.Measure("detalles", () => TryMoveDenseClustersToDetailViews(sheet, orthoViews, deduped, profiler, aggressiveDetails));

        // Chapa: garantizar el CONTORNO del desarrollo (largo×ancho del blank) — casi
        // nunca lo trae Retrieve y sin él la vista única quedaría sin acotar el
        // contorno exterior (petición del usuario: 1 vista debe acotar la pieza por
        // completo). Taladros/radios los cubre AddMissingRadialDimensions + Retrieve.
        if (ensureContour && orthoViews.Length > 0)
        {
            var contour = AddOverallContourDimensions(sheet, orthoViews[0], deduped);
            // El contorno del blank ES la dimensión global de la pieza (CreatorTags.Overall →
            // semántica Overall crítica): suelo de peso de general — el cableado de la
            // etiqueta en el punto de creación que pedía el plan de acotado §2.
            if (EnableSemanticLayoutPriority)
            {
                foreach (var dim in contour)
                    _semanticFloors[dim] = SemanticPriority.CriticalWeightFloor;
            }
            deduped.AddRange(contour);
        }

        return deduped;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  PERF-2 (93ª): ejecución COM del presupuesto de cotas. La DECISIÓN (qué cotas entran) es
    //  de Core (DimensionBudgetPlanner, testeado); aquí solo se leen los valores para los pesos,
    //  se borran las descartadas con verificación y se declara el recorte — mismo reparto de
    //  responsabilidades que la poda de redundantes (F1a).
    // ─────────────────────────────────────────────────────────────────────────

    private List<(GeneralDimension Dim, DrawingView View)> ApplyDimensionBudget(
        List<(GeneralDimension Dim, DrawingView View)> entries, int limit)
    {
        var n = entries.Count;
        var values   = new double[n];
        var floors   = new double[n];
        var critical = new bool[n];
        for (var i = 0; i < n; i++)
        {
            var dim = entries[i].Dim;
            // Valor lineal para la banda de "generales" (≤0 = no lineal: no compite por banda).
            // Lectura de ModelValue, nunca de Text (blindaje P002/P004).
            if (dim is LinearGeneralDimension)
                try { values[i] = DrawingLayoutHelpers.EffectiveModelValue(dim); } catch { }
            if (_semanticFloors.TryGetValue(dim, out var floor))
            {
                floors[i]   = floor;
                critical[i] = true;
            }
        }

        // La MISMA prioridad que consume el optimizador (generales por banda + suelo semántico).
        // Cadenas: aún no detectadas en esta fase — lista vacía, el planner lo admite.
        var weights = DimensionPriorityAnalyzer.ComputeWeights(
            values, Array.Empty<IReadOnlyList<int>>(), floors);
        var budget = DimensionBudgetPlanner.Plan(weights, critical, limit);
        _log($"[PartDimensionPipeline] {budget.Summary()}");
        if (!budget.AppliedCut) return entries;

        foreach (var idx in budget.DroppedIndexes)
            TryDeleteDimension(entries[idx].Dim, "una cota fuera del presupuesto de la hoja");
        LastBudgetDroppedCount = budget.DroppedIndexes.Count;

        // Los metadatos de la vuelta van índice-alineados con las entradas: siguen al recorte.
        var keptSet = new HashSet<int>(budget.KeptIndexes);
        if (LastKeptDimensionMetadata.Count == n)
            LastKeptDimensionMetadata = LastKeptDimensionMetadata.Where((_, i) => keptSet.Contains(i)).ToList();
        return budget.KeptIndexes.Select(i => entries[i]).ToList();
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Cotas de CONTORNO del blank (largo/ancho totales del desarrollo). La clasificación de
    //  chapa y la construcción de sus vistas viven ahora en SheetMetalDrawingBuilder (32ª tanda);
    //  esto se queda aquí porque forma parte del pipeline general de cotas (produceDimensions).
    // ─────────────────────────────────────────────────────────────────────────

    // (El mínimo de contorno y la regla de tramo ya cubierto viven en Core —
    //  ContourDimensionPlanner, Fase C.4.)

    // Extremo del contorno en un eje: la curva y el intent (inicio/fin) cuyo punto es el más
    // externo, para anclar ahí la cota general.
    private readonly record struct ContourExtreme(DrawingCurve Curve, PointIntentEnum Intent, double Coord);

    /// <summary>
    /// Cotas de CONTORNO del blank (largo y ancho totales), ancladas a los VÉRTICES extremos del
    /// contorno de la vista — funciona con contornos rectos, curvos o girados (una chapa rodada
    /// desenrollada suele ser un sector con aristas curvas: buscar solo aristas
    /// horizontales/verticales no encontraba nada, ver ejecución _115412). Retrieve casi nunca
    /// trae estas cotas sobre el desarrollo, así que sin ellas la pieza no se puede fabricar. Se
    /// omite el eje si ya hay una lineal o un DIÁMETRO con ese valor (un disco acotado por ⌀ no
    /// necesita una lineal redundante).
    /// </summary>
    private List<GeneralDimension> AddOverallContourDimensions(
        Sheet sheet, DrawingView flatView, List<GeneralDimension> existing)
    {
        var created = new List<GeneralDimension>();

        // Si la pieza YA está bien acotada (Retrieve trajo la envolvente — típico de chapa plana
        // por la vista de cara), NO se añade contorno: el span entre vértices extremos de una forma
        // CURVADA/girada es la diagonal del bounding-box, no coincide con la cota real (no se
        // deduplica) y acaba cruzando todo (visto en P010: 1059,57 y 448,43 cruzando 6+ cotas). El
        // contorno solo hace falta cuando Retrieve no trajo la envolvente (flat pattern rodado con
        // Retrieve=0). Mismo criterio que el QA (0,7·envolvente).
        // Solo se salta el contorno si el TAMAÑO TOTAL ya está acotado (lineal del orden del largo,
        // o ⌀ si la pieza es un disco). Un ⌀ de curvatura/rodado NO cuenta, así que en tiras/rodadas
        // SÍ se añade el contorno lineal que falta (P012/P021/P022 quedaban sin largo desarrollado).
        double extentMaxCm = 0, extentMinCm = 0;
        try
        {
            var s = flatView.Scale;
            if (s > 0) { extentMaxCm = Math.Max(flatView.Width, flatView.Height) / s; extentMinCm = Math.Min(flatView.Width, flatView.Height) / s; }
        }
        catch { }
        if (DrawingLayoutHelpers.IsOverallDimensioned(existing, extentMaxCm, extentMinCm))
        {
            _log("[PartDimensionPipeline] Tamaño total del blank ya acotado — no se añade contorno.");
            return created;
        }

        ContourExtreme? minX = null, maxX = null, minY = null, maxY = null;

        try
        {
            var scanned = 0;
            foreach (DrawingCurve curve in flatView.DrawingCurves)
            {
                if (scanned++ >= MaxCurvesScannedPerView) break;
                try
                {
                    // Se consideran los dos extremos de cada curva (inicio y fin) — los vértices
                    // del contorno, sea cual sea la orientación de la arista.
                    ConsiderEndpoint(curve, PointIntentEnum.kStartPointIntent, curve.StartPoint, ref minX, ref maxX, ref minY, ref maxY);
                    ConsiderEndpoint(curve, PointIntentEnum.kEndPointIntent,   curve.EndPoint,   ref minX, ref maxX, ref minY, ref maxY);
                }
                catch { }
            }

            var dimensions = sheet.DrawingDimensions.GeneralDimensions;
            double viewScale = 1;
            try { viewScale = flatView.Scale; } catch { }
            var geometry = _inventorApp.TransientGeometry;

            // La DECISIÓN por eje (¿merece cota este tramo?) es del planner de Core (Fase C.4):
            // tramo por encima del mínimo y sin cota existente que ya lo mida (lineal o ⌀).
            var existingContour = DrawingLayoutHelpers.ToContourDims(existing);

            // Largo (horizontal) entre los vértices extremos izquierdo/derecho.
            if (minX is ContourExtreme lx && maxX is ContourExtreme rx && !ReferenceEquals(lx.Curve, rx.Curve))
            {
                var spanCm = (rx.Coord - lx.Coord) / Math.Max(viewScale, 1e-6);
                if (ContourDimensionPlanner.ShouldDimensionSpan(existingContour, spanCm))
                {
                    var textPoint = geometry.CreatePoint2d((lx.Coord + rx.Coord) / 2.0,
                        SafeViewBottom(flatView) - DrawingLayoutHelpers.BaseDimensionOffsetCm);
                    TryAddOverall(dimensions, sheet, lx, rx, textPoint, DimensionTypeEnum.kHorizontalDimensionType, created);
                }
            }

            // Ancho (vertical) entre los vértices extremos inferior/superior.
            if (minY is ContourExtreme by && maxY is ContourExtreme ty && !ReferenceEquals(by.Curve, ty.Curve))
            {
                var spanCm = (ty.Coord - by.Coord) / Math.Max(viewScale, 1e-6);
                if (ContourDimensionPlanner.ShouldDimensionSpan(existingContour, spanCm))
                {
                    var textPoint = geometry.CreatePoint2d(
                        SafeViewLeft(flatView) - DrawingLayoutHelpers.BaseDimensionOffsetCm, (by.Coord + ty.Coord) / 2.0);
                    TryAddOverall(dimensions, sheet, by, ty, textPoint, DimensionTypeEnum.kVerticalDimensionType, created);
                }
            }

            if (created.Count > 0)
                _log($"[PartDimensionPipeline] {created.Count} cota(s) de contorno del blank añadida(s).");
            else
                _log("[PartDimensionPipeline] No se pudo añadir cota de contorno del blank (revisar acotación general).");
        }
        catch (Exception ex)
        {
            _log($"[PartDimensionPipeline] No se pudieron añadir cotas de contorno del blank: {ex.Message}");
        }

        return created;
    }

    private static void ConsiderEndpoint(
        DrawingCurve curve, PointIntentEnum intent, Point2d? point,
        ref ContourExtreme? minX, ref ContourExtreme? maxX, ref ContourExtreme? minY, ref ContourExtreme? maxY)
    {
        if (point == null) return;
        if (minX == null || point.X < minX.Value.Coord) minX = new ContourExtreme(curve, intent, point.X);
        if (maxX == null || point.X > maxX.Value.Coord) maxX = new ContourExtreme(curve, intent, point.X);
        if (minY == null || point.Y < minY.Value.Coord) minY = new ContourExtreme(curve, intent, point.Y);
        if (maxY == null || point.Y > maxY.Value.Coord) maxY = new ContourExtreme(curve, intent, point.Y);
    }

    private void TryAddOverall(
        GeneralDimensions dimensions, Sheet sheet, ContourExtreme a, ContourExtreme b,
        Point2d textPoint, DimensionTypeEnum type, List<GeneralDimension> created)
    {
        try
        {
            var i1 = sheet.CreateGeometryIntent(a.Curve, a.Intent);
            var i2 = sheet.CreateGeometryIntent(b.Curve, b.Intent);
            var linear = (GeneralDimension)dimensions.AddLinear(textPoint, i1, i2, type);
            // ALIGN A1 (93ª-septies): aquí SABEMOS las curvas — se registra el enlace N1 en vez de
            // tirarlo y tener que re-descubrirlo luego por intent (null en Retrieve) o proximidad.
            AlignmentRegistry.Register(linear, a.Curve, b.Curve);
            created.Add(linear);
        }
        catch (Exception ex)
        {
            _log($"[PartDimensionPipeline] No se pudo crear una cota de contorno: {ex.Message}");
        }
    }

    private static double SafeViewBottom(DrawingView view)
    {
        try { return view.Top - view.Height; } catch { return 0; }
    }

    private static double SafeViewLeft(DrawingView view)
    {
        try { return view.Left; } catch { return 0; }
    }

    // (La regla "¿ya hay una cota que mida este tramo?" vive en Core —
    //  ContourDimensionPlanner.HasDimensionSpanning/ShouldDimensionSpan, Fase C.4.)

    // ─────────────────────────────────────────────────────────────────────────
    //  Paso 3: Retrieve Dimensions (Model Dimensions nativas de Inventor)
    // ─────────────────────────────────────────────────────────────────────────

    private List<(GeneralDimension Dim, DrawingView View)> RetrieveDimensions(Sheet sheet, DrawingView[] orthoViews)
    {
        var generalDimensions = sheet.DrawingDimensions.GeneralDimensions;
        var retrieved = new List<(GeneralDimension, DrawingView)>();

        foreach (var view in orthoViews)
        {
            try
            {
                var result = generalDimensions.Retrieve(view, Type.Missing);
                foreach (GeneralDimension dim in result)
                    retrieved.Add((dim, view));
                _log($"[PartDimensionPipeline] '{view.Name}': {result.Count} cotas de modelo recuperadas.");
            }
            catch (Exception ex)
            {
                _log($"[PartDimensionPipeline] No se pudieron recuperar cotas en '{view.Name}': {ex.Message}");
            }
        }

        return retrieved;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Paso 3a: normalización de las cotas recuperadas (fase Normalize del pipeline). Una sola
    //  pasada COM por cota — el texto se lee UNA vez y queda cacheado en la entrada normalizada;
    //  nada aguas abajo vuelve a tocar Dim.Text. Elimina:
    //   - Cotas ROTAS: el objeto COM lanza al leer el texto. Visto en P002/P004 de
    //     14142-9077-301 como E_FAIL determinista: la cota sobrevivía aquí (se conservaba con
    //     texto null) y reventaba la pieza entera dos pasos después al re-leer el texto sin
    //     blindar. Se eliminan del plano y del flujo; la cobertura del QA avisará si de verdad
    //     faltaba información.
    //   - Cotas de REFERENCIA (entre paréntesis): conducidas (driven) — valores derivados de
    //     otras cotas o de relaciones con otras piezas del contexto de ensamblaje, no
    //     información de fabricación propia. No hay propiedad COM accesible que las distinga
    //     (probado por reflexión: Reference/Driven no existen en GeneralDimension), pero el
    //     formato '(...)' lo pone el propio Inventor y es inequívoco. Si el texto se leyó pero
    //     no es interpretable, la cota se CONSERVA (mejor una de más que borrar fabricación).
    //   - Cotas DEGENERADAS: valor ≈ 0 (la '0,00' de P010) — ruido de aristas coincidentes,
    //     sin significado de fabricación; solo generan solapes y confusión en el plano.
    // ─────────────────────────────────────────────────────────────────────────

    // Por debajo de esto la cota se mostraría como '0,00' mm (formato de 2 decimales): no
    // comunica ninguna medida. Deliberadamente menor que GeometryMismatchToleranceCm — aquí
    // solo se eliminan cotas literalmente vacías, no medidas pequeñas legítimas.
    private const double DegenerateDimensionToleranceCm = 0.0005; // 0,005 mm

    private sealed record NormalizedDimension(
        GeneralDimension Dim, DrawingView View, string Text, DimensionClassificationResult Classification);

    private List<NormalizedDimension> NormalizeRetrievedDimensions(
        List<(GeneralDimension Dim, DrawingView View)> retrieved)
    {
        var kept = new List<NormalizedDimension>();
        var broken = 0;
        var references = 0;
        var degenerate = 0;

        foreach (var (dim, view) in retrieved)
        {
            string? text;
            try
            {
                text = dim.Text.Text?.Trim();
            }
            catch (Exception ex)
            {
                broken++;
                _log($"[PartDimensionPipeline] Cota rota descartada: su objeto COM no responde ({ex.Message}).");
                TryDeleteDimension(dim, "la cota rota");
                continue;
            }

            var isReference = text != null && text.StartsWith("(") && text.EndsWith(")");
            if (isReference && TryDeleteDimension(dim, $"la cota de referencia '{text}'"))
            {
                references++;
                continue;
            }

            if (!isReference && IsDegenerate(dim) && TryDeleteDimension(dim, $"la cota degenerada '{text}'"))
            {
                degenerate++;
                continue;
            }

            kept.Add(new NormalizedDimension(
                dim, view, string.IsNullOrEmpty(text) ? "cota" : text!, InferClassification(dim, text)));
        }

        if (broken > 0)
            _log($"[PartDimensionPipeline] {broken} cota(s) rota(s) eliminadas: su objeto COM no respondía tras el Retrieve.");
        if (references > 0)
            _log($"[PartDimensionPipeline] {references} cota(s) de referencia (entre paréntesis) descartadas: no son de fabricación de la pieza.");
        if (degenerate > 0)
            _log($"[PartDimensionPipeline] {degenerate} cota(s) degenerada(s) (valor ≈ 0) eliminadas: no comunican ninguna medida.");

        return kept;
    }

    /// <summary>Etiqueta «funcional» del registro externo (puente final §3): si el VALOR de
    /// modelo de la cota (mm) coincide con uno marcado por el usuario para esta pieza, se
    /// añade <see cref="CreatorTags.Functional"/> — el clasificador la eleva a Functional
    /// crítica (suelo 3,0, visible en los perfiles que la permiten). Lectura de ModelValue,
    /// nunca de Text (blindaje P002/P004).</summary>
    private IReadOnlyList<string>? WithFunctionalTag(GeneralDimension dim, IReadOnlyList<string>? tags)
    {
        if (_isFunctionalValueMm == null) return tags;
        double valueMm;
        try { valueMm = DrawingLayoutHelpers.EffectiveModelValue(dim) * 10.0; }
        catch { return tags; }
        if (valueMm <= 0 || !_isFunctionalValueMm(valueMm)) return tags;

        if (tags?.Contains(CreatorTags.Functional) == true) return tags;
        var enriched = tags == null ? new List<string>(1) : new List<string>(tags);
        enriched.Add(CreatorTags.Functional);
        return enriched;
    }

    // ── 99.3 (FASE 99, observación) — DimensionSource y desglose de borrados por MOTIVO ─────
    // Ninguna política nueva: solo hacer VISIBLE y MEDIBLE lo que el sistema ya decide. El
    // builder lee la vuelta final (patrón Last*) y lo vuelca al log/Estadísticas.
    public int LastRetrievedCount { get; private set; }
    private readonly Dictionary<string, int> _deletionsByReason = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Desglose «N× motivo» de los borrados de la vuelta final — la materia prima del
    /// futuro DimensionPlan (reconstruir decisiones reales, no inventar reglas). Vacío = "".</summary>
    public string LastDeletionBreakdown =>
        string.Join(" · ", _deletionsByReason.OrderByDescending(kv => kv.Value)
                                             .Select(kv => $"{kv.Value}× {kv.Key}"));

    private bool TryDeleteDimension(GeneralDimension dim, string what)
    {
        // R5 (98ª, auditoría F-08): TODO borrado deja su rastro — quién (este único punto del
        // pipeline) y por qué (el motivo del llamador). Antes el borrado era invisible salvo por
        // recuentos agregados; con esto, `[BorradoCota]` en el log reconstruye la historia cota a
        // cota y alimenta al futuro DimensionPlan con datos en vez de opinión.
        string etiqueta;
        try { etiqueta = dim.Text?.Text ?? "?"; } catch { etiqueta = "?"; }
        try
        {
            dim.Delete();
            _deletionsByReason[what] = _deletionsByReason.GetValueOrDefault(what) + 1;
            _log($"[BorradoCota] '{etiqueta}' — {what}.");
            return true;
        }
        catch (Exception ex)
        {
            _log($"[PartDimensionPipeline] No se pudo eliminar {what}: {ex.Message}");
            return false;
        }
    }

    private static bool IsDegenerate(GeneralDimension dim)
    {
        try
        {
            return dim is LinearGeneralDimension or RadiusGeneralDimension or DiameterGeneralDimension
                && Math.Abs(dim.ModelValue) < DegenerateDimensionToleranceCm;
        }
        catch
        {
            // Si el valor no se puede leer no hay evidencia para eliminarla — se conserva.
            return false;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Deduplicación entre vistas: Retrieve Dimensions puede traer la MISMA cota de
    //  modelo en más de una vista (p.ej. una arista visible tanto en Frontal como en
    //  Trasera). Se agrupan por la arista real de modelo a la que está anclada cada cota
    //  (Edge.TransientKey de sus dos extremos + el valor) y solo se conserva UNA por
    //  grupo — la de la vista "mejor" según ViewPriority — borrando el resto
    //  (GeneralDimension.Delete()) para que no queden cotas repetidas en el plano.
    // ─────────────────────────────────────────────────────────────────────────

    // Orden de preferencia cuando la misma cota aparece en varias vistas: las vistas
    // principales antes que Trasera (espejo de Frontal, la menos informativa).
    private static readonly string[] ViewPriority = { "Frontal", "Lateral", "Superior", "Trasera" };

    private static int ViewPriorityIndexByName(string? name)
    {
        var idx = Array.IndexOf(ViewPriority, name ?? string.Empty);
        return idx < 0 ? int.MaxValue : idx;
    }

    /// <summary>
    /// ⭐ **COPIAS DE LA MISMA MEDIDA ENTRE VISTAS** (97ª). `1` = comportamiento histórico exacto:
    /// de cada medida repetida sobrevive UNA, en la vista elegida por carga/prioridad.
    ///
    /// **Por qué se expone**: el eje `agrupaciones` del Behaviour suspende en los TRES proyectos con
    /// línea base —canario **63**, Soportación **57**, Depósito **52**, sobre umbral 90— y es el
    /// único que falla en los tres. La señal que lo alimenta está medida: `repetidas-pct` **motor
    /// 12,5 % vs humano 37 %**. El delineante repite la misma cota en varias vistas y el motor la
    /// deja una sola vez.
    ///
    /// ⚠️ **El default NO se toca sin A/B**: esta poda existe por un defecto real (P011, el `1800`
    /// recuperado en 4 vistas apilaba los textos y el optimizador los expulsaba de la hoja). Subir a
    /// 2 es el experimento; el criterio de aceptación es `agrupaciones` arriba **sin** que Document
    /// ni Layout regresen y con el banco verde.
    ///
    /// 🏛️ NATURALEZA (98ª, PLAN_SEPARACION_PLANNER_LAYOUT §7): este knob es un LÍMITE DE
    /// SEGURIDAD, no la regla profesional. La regla real —«una medida se repite si existe una razón
    /// documental para repetirla» (misma medida, dos necesidades documentales en dos vistas)— es
    /// una decisión del DimensionPlan que hoy no existe; mientras tanto el knob acota el daño.
    /// </summary>
    internal static int MaxCopiesPerDimensionValue = 1;

    // F1a (86ª-ter): PODA DE REDUNDANTES ejecutada. La geometría llega del snapshot
    // (TryReadLayoutInput: las MISMAS LinearShape que optimizador y QA — anti-divergencia), la
    // DECISIÓN de qué eslabón sobra es de Core (RedundancyResolutionPlanner, testeado) y aquí
    // solo se ejecuta el borrado (una cota que no aporta información nueva desaparece del
    // plano, como haría el delineante). Blindado: cualquier fallo deja el plano como estaba.
    private void PruneClosedChainRedundancy(List<GeneralDimension> dims)
    {
        try
        {
            var prunables = new List<PrunableLinear>(dims.Count);
            foreach (var dim in dims)
            {
                prunables.Add(
                    SnapshotReader.TryReadLayoutInput(dim) is { IsLinear: true } input &&
                    input.Shape is LinearShape shape
                        ? new PrunableLinear(shape, input.LinearValueCm, _semanticFloors.ContainsKey(dim))
                        : new PrunableLinear(null, 0, IsCritical: false));
            }

            // De mayor a menor índice: cada RemoveAt no desplaza los índices pendientes.
            foreach (var removal in RedundancyResolutionPlanner.PlanRemovals(prunables)
                         .OrderByDescending(r => r.Index))
            {
                try
                {
                    dims[removal.Index].Delete();
                    dims.RemoveAt(removal.Index);
                    LastRedundantPrunedCount++;
                    _log($"[PartDimensionPipeline] Redundante PODADA: {removal.Reason}.");
                }
                catch (Exception ex)
                {
                    _log($"[PartDimensionPipeline] No se pudo podar la redundante: {ex.Message} — se conserva.");
                }
            }
        }
        catch (Exception ex)
        {
            _log($"[PartDimensionPipeline] Poda de redundantes falló: {ex.Message} — se continúa sin podar.");
        }
    }

    // El texto llega cacheado desde la normalización — nunca re-leer Dim.Text aquí (una cota
    // corrupta lanza E_FAIL al leerlo; la re-lectura sin blindar era el crash de P002/P004).
    // La DECISIÓN vive en Core (DimensionClassificationEngine, 36ª tanda — Rule Engine con
    // prioridad/confianza/razón, testeado); aquí solo se mapea el tipo COM a dominio. El juego
    // de reglas por defecto reproduce la heurística previa 1:1 (contrato de la validación).
    private static DimensionClassificationResult InferClassification(GeneralDimension dim, string? text)
    {
        RetrievedDimensionKind kind;
        try
        {
            kind = dim switch
            {
                RadiusGeneralDimension   => RetrievedDimensionKind.Radius,
                DiameterGeneralDimension => RetrievedDimensionKind.Diameter,
                AngularGeneralDimension  => RetrievedDimensionKind.Angular,
                LinearGeneralDimension   => RetrievedDimensionKind.Linear,
                _                        => RetrievedDimensionKind.Other,
            };
        }
        catch
        {
            return new DimensionClassificationResult(
                DimensionClassification.Manufacturing, "com-ilegible", 0.0,
                "El tipo COM de la cota no se pudo leer: se asume fabricación (conservador).");
        }

        return DimensionClassificationEngine.Classify(kind, text);
    }

    private List<GeneralDimension> DeduplicateAcrossViews(List<(GeneralDimension Dim, DrawingView View)> retrieved)
    {
        var groups    = new Dictionary<string, List<(GeneralDimension Dim, DrawingView View)>>();
        var ungrouped = new List<(GeneralDimension Dim, DrawingView View)>();

        foreach (var entry in retrieved)
        {
            var key = TryGetSourceKey(entry.Dim);
            if (key == null)
            {
                ungrouped.Add(entry);
                continue;
            }

            if (!groups.TryGetValue(key, out var list))
                groups[key] = list = new List<(GeneralDimension, DrawingView)>();
            list.Add(entry);
        }

        var survivors = new List<GeneralDimension>();
        var duplicatesRemoved = 0;

        // Reparto por CARGA entre vistas: cuando la misma cota es válida en varias vistas, se
        // conserva la copia de la vista con MENOS cotas hasta ahora (desempate por prioridad
        // Frontal>Lateral>Superior>Trasera), no siempre la de mayor prioridad. Antes el dedup
        // amontonaba en Frontal/Superior aunque Trasera tuviera sitio — con el texto grande eso
        // saturaba una vista mientras otra quedaba casi vacía (petición del usuario 2026-07-08:
        // "repartir mejor las cotas entre las diferentes vistas"). No mueve cotas entre vistas
        // (una GeneralDimension está anclada a su vista): solo decide QUÉ copia ya existente
        // conservar, así que no hay recreación COM ni riesgo añadido.
        var viewLoad = new Dictionary<string, int>();
        void Account(DrawingView view) => viewLoad[ViewName(view)] = viewLoad.GetValueOrDefault(ViewName(view)) + 1;
        int LoadOf(DrawingView view) => viewLoad.GetValueOrDefault(ViewName(view));

        // Escala blindada (COM): sin escala legible la vista puntúa como 1:1 — solo afecta al
        // factor de legibilidad del planner de asignación, nunca rompe la deduplicación.
        static double SafeScale(DrawingView view)
        {
            try { return view.Scale > 0 ? view.Scale : 1.0; }
            catch { return 1.0; }
        }

        // F2 v2 (plan_evolucion2, 56ª): con la asignación global activa, la PRESIÓN local
        // alrededor del texto de cada copia entra en la puntuación — una vista poco cargada
        // pero con la zona del texto CALIENTE pierde la cota. El mapa se construye UNA vez por
        // deduplicación y SOLO con el interruptor encendido (apagado: ni una lectura extra).
        SheetHeatMap? heat = null;
        if (EnableGlobalViewAssignment)
        {
            try
            {
                var boxes = new List<LayoutBox>();
                foreach (var e in retrieved)
                    if (CachedTextBox(e.Dim) is LayoutBox b)
                        boxes.Add(b);
                var viewBounds = retrieved
                    .Select(e => e.View).DistinctBy(ViewName)
                    .Select(v => InventorViews.TryBox(v))
                    .Where(b => b.HasValue).Select(b => b!.Value)
                    .ToList();
                var all = boxes.Concat(viewBounds).ToList();
                if (all.Count > 0)
                {
                    var canvas = new LayoutBox(
                        all.Min(b => b.MinX), all.Max(b => b.MaxX),
                        all.Min(b => b.MinY), all.Max(b => b.MaxY));
                    heat = SheetHeatMap.Build(canvas, 5.0, viewBounds, boxes, Array.Empty<LayoutSegment>());
                }
            }
            catch
            {
                heat = null; // sin mapa, el factor de presión puntúa 0 — nunca rompe el dedup
            }
        }

        double PressureAround(GeneralDimension dim) =>
            heat != null && CachedTextBox(dim) is LayoutBox box
                ? heat.PressureAt((box.MinX + box.MaxX) / 2.0, (box.MinY + box.MaxY) / 2.0)
                : 0.0;

        // Elección de la vista propietaria entre candidatas (plan_calidad.md P1): con el
        // interruptor apagado, el criterio histórico exacto (menos cargada → prioridad); con él
        // encendido, la puntuación del planner de Core (carga + escala + prioridad + presión).
        DrawingView PickOwnerView(IReadOnlyList<(GeneralDimension Dim, DrawingView View)> candidates)
        {
            // ── ⭐ EL DIÁMETRO DE UN TALADRO VA DONDE SE VE REDONDO (97ª, petición del usuario) ──
            // La regla de oficio completa no es solo «que la vista esté»: es que **la cota del
            // taladro viva en ella**. Mirado de perfil, un taladro es un par de líneas ocultas y su
            // Ø no se puede acotar ahí sin que el plano mienta sobre lo que mide.
            //
            // Por eso esto va AQUÍ y no solo en la composición: cuando la misma medida aparece en
            // varias vistas, el criterio histórico elige por CARGA (la vista menos poblada), que no
            // sabe nada de si el agujero se ve redondo. Con taladros reconocidos, la vista que su
            // eje señala GANA — y solo para diámetros: el resto de cotas sigue con el criterio de
            // siempre.
            // 98ª (plan de separación §8, fase B.4): la regla ya NO decide aquí — este método
            // solo EXTRAE el hecho («¿esta vista es donde el taladro se ve redondo?») y el
            // planner de Core fija la precedencia.
            //
            // ⚰️➡️ **31ª — LA SEÑAL SE CONSERVA; LO QUE SE BORRÓ ES EL FLAG** (matiz del usuario,
            // y es el correcto): `EsRedonda` no es un residuo del parche — es **reconocimiento de
            // taladros**, parte del contrato de `HoleViewSelector`, y alimenta al planner REAL de
            // Core vía `MatchesHoleView`. Borrarla habría tirado geometría buena junto con el
            // mecanismo malo.
            // Lo que cambia es su FUENTE: antes leía `RequiredHoleView`, que solo escribía el flag
            // muerto (⇒ null SIEMPRE en producción, luego `MatchesHoleView` era false siempre);
            // ahora lee **`ArbitrationRequiredView`**, la señal VIVA y verificada que el
            // `HoleViewSelector` produce en cada pieza con taladros y que el `ViewAuthorityEngine`
            // ya consume (100.3, adoptada).
            bool EsRedonda((GeneralDimension Dim, DrawingView View) c) =>
                DrawingLayoutHelpers.ArbitrationRequiredView is { } redonda &&
                candidates.Count > 1 &&
                candidates[0].Dim is DiameterGeneralDimension &&
                DrawingLayoutHelpers.OrientationOfViewName(ViewName(c.View)) == redonda;

            if (!EnableGlobalViewAssignment)
            {
                // ⚠️ **La rama legacy consume `EsRedonda` SIN gatear, y por eso va gateada aquí
                // también.** Al re-cablear la señal a la fuente viva, esta rama habría empezado a
                // devolver la vista redonda donde antes nunca lo hacía (con `RequiredHoleView`
                // muerto, `EsRedonda` era false siempre). Hoy la rama no corre —
                // `EnableGlobalViewAssignment` lleva ON desde la 79ª— pero un cambio de
                // comportamiento escondido en un camino apagado es una mina: aparece el día que
                // alguien vuelva a apagar el otro flag, y para entonces nadie recordará por qué.
                if (EnableHoleDiameterViewAttribution)
                {
                    var enRedonda = candidates.FirstOrDefault(EsRedonda);
                    if (enRedonda.View != null) return enRedonda.View;
                }
                return candidates.Select(c => c.View).OrderBy(LoadOf).ThenBy(ViewPriorityIndex).First();
            }

            // ⚠️ **El CONSUMO va gateado, y ese es el punto**: al re-cablear la señal a la fuente
            // viva, `MatchesHoleView` pasaría de ser `false` SIEMPRE (lo que era en producción con
            // el flag muerto) a ser cierto a veces ⇒ **cambiaría la salida**. Y eso no entra en una
            // limpieza: es exactamente **la mitad benigna cuya A/B sigue pendiente**
            // (PENDIENTES §0.4, «la atribución del Ø, ya en el planner de Core, puede re-medirse
            // SOLA»). Con el flag OFF la salida es IDÉNTICA a la de hoy; con él ON, la A/B por fin
            // es POSIBLE — antes no lo era, porque su productor estaba muerto.
            var facts = candidates
                .Select(c => new ViewAssignmentCandidate(
                    ViewName(c.View), SafeScale(c.View), LoadOf(c.View), ViewPriorityIndex(c.View),
                    PressureAround(c.Dim),
                    MatchesHoleView: EnableHoleDiameterViewAttribution && EsRedonda(c)))
                .ToList();
            return candidates[DimensionViewAssignmentPlanner.PickBest(facts)].View;
        }

        foreach (var group in groups.Values)
        {
            if (group.Count == 1)
            {
                survivors.Add(group[0].Dim);
                Account(group[0].View);
                continue;
            }

            var ownerView = PickOwnerView(group);
            var best = group.First(e => ViewName(e.View) == ViewName(ownerView));

            foreach (var entry in group)
            {
                if (ReferenceEquals(entry.Dim, best.Dim)) continue;
                if (TryDeleteDimension(entry.Dim, "una cota duplicada"))
                    duplicatesRemoved++;
                else
                {
                    survivors.Add(entry.Dim);
                    Account(entry.View);
                }
            }

            survivors.Add(best.Dim);
            Account(best.View);
        }

        // 2ª vía, por (tipo, valor): las cotas de Retrieve no exponen Intent.Geometry (devuelve
        // null — mismo hallazgo documentado en DrawingQualityAnalyzer.AnalyzeCoverage), así que
        // la vía por arista no agrupa NADA de lo recuperado y la misma medida repetida en varias
        // vistas sobrevivía multiplicada. Antes lo tapaba por accidente el emparejado por texto
        // del filtrado de perfil (First por texto + DistinctBy colapsaba las repetidas); al
        // corregirlo, P011 mostró el síntoma real: su '1800' recuperado en las 4 vistas acababa
        // con los 4 textos apilados y el optimizador los echaba de la hoja (fuera-de-hoja ×4).
        // Se conserva UNA por (tipo, valor) — solo entre vistas DISTINTAS: dos medidas iguales
        // en la MISMA vista (ancho y alto de una pieza cuadrada) son cotas legítimas y se
        // conservan ambas.
        var valueGroups = new Dictionary<string, List<(GeneralDimension Dim, DrawingView View)>>();
        foreach (var entry in ungrouped)
        {
            var key = DrawingLayoutHelpers.TryGetDimensionValueKey(entry.Dim);
            if (key == null)
            {
                survivors.Add(entry.Dim);
                Account(entry.View);
                continue;
            }

            if (!valueGroups.TryGetValue(key, out var list))
                valueGroups[key] = list = new List<(GeneralDimension, DrawingView)>();
            list.Add(entry);
        }

        // Mismo reparto por carga en la vía por valor (la que de verdad agrupa lo recuperado):
        // la vista destino es la MENOS cargada entre las que muestran esta medida (desempate por
        // prioridad). Se conservan las copias de esa vista y se borran las de las demás — dos
        // medidas iguales en la MISMA vista siguen siendo legítimas y se conservan ambas.
        foreach (var group in valueGroups.Values)
        {
            var candidatas = group.DistinctBy(e => ViewName(e.View)).ToList();
            var targetView = PickOwnerView(candidatas);
            var targetName = ViewName(targetView);

            // ── ⭐ CUÁNTAS COPIAS DE LA MISMA MEDIDA SE CONSERVAN (97ª) ──────────────────────────
            // `MaxCopiesPerDimensionValue = 1` reproduce EXACTAMENTE el comportamiento previo. El
            // knob existe porque la medida dice que aquí hay un hueco: el eje `agrupaciones` del
            // Behaviour suspende en los TRES proyectos con línea base (63 · 57 · 52 sobre umbral 90)
            // y la señal que lo alimenta es `repetidas-pct` — **motor 12,5 % vs humano 37 %** en el
            // Depósito. El delineante REPITE la misma medida en varias vistas; nosotros dejamos una.
            //
            // ⚠️ Y no se sube a ciegas: esta poda nació de un defecto real (el `1800` de P011
            // recuperado en las 4 vistas apilaba los cuatro textos y el optimizador los echaba de la
            // hoja). Por eso es un knob con default conservador y su A/B, no un cambio de criterio.
            var extras = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (MaxCopiesPerDimensionValue > 1)
                foreach (var v in candidatas
                             .Select(c => ViewName(c.View))
                             .Where(n => n != targetName)
                             .OrderBy(ViewPriorityIndexByName)
                             .Take(MaxCopiesPerDimensionValue - 1))
                    extras.Add(v);

            foreach (var entry in group)
            {
                if (ViewName(entry.View) == targetName || extras.Contains(ViewName(entry.View)))
                {
                    survivors.Add(entry.Dim);
                    Account(entry.View);
                }
                else if (TryDeleteDimension(entry.Dim, "una cota repetida entre vistas"))
                {
                    duplicatesRemoved++;
                }
                else
                {
                    survivors.Add(entry.Dim);
                    Account(entry.View);
                }
            }
        }

        if (duplicatesRemoved > 0)
            _log($"[PartDimensionPipeline] {duplicatesRemoved} cota(s) duplicada(s) entre vistas eliminadas.");

        return survivors;
    }

    private static int ViewPriorityIndex(DrawingView view)
    {
        try
        {
            var idx = Array.IndexOf(ViewPriority, view.Name);
            return idx < 0 ? int.MaxValue : idx;
        }
        catch
        {
            return int.MaxValue;
        }
    }

    // Wrapper fino: la lectura COM blindada vive en InventorViews (compartida con el reajuste
    // final de tabla de PartDrawingBuilder).
    private static string ViewName(DrawingView view) => InventorViews.Name(view);

    /// <summary>
    /// Clave de identidad de la arista real de modelo a la que está anclada la cota (para
    /// cotas lineales, las dos más comunes en Retrieve Dimensions). Si no se puede determinar
    /// (cota de radio/diámetro/ángulo, u otra geometría), se devuelve null y esa cota no
    /// participa en la deduplicación — mejor conservarla de más que borrar algo por error.
    /// </summary>
    private static string? TryGetSourceKey(GeneralDimension dim)
    {
        try
        {
            if (dim is not LinearGeneralDimension linear) return null;

            var k1 = (linear.IntentOne.Geometry as Edge)?.TransientKey;
            var k2 = (linear.IntentTwo.Geometry as Edge)?.TransientKey;
            if (k1 == null || k2 == null) return null;

            var a = Math.Min(k1.Value, k2.Value);
            var b = Math.Max(k1.Value, k2.Value);
            var value = (long)Math.Round(dim.ModelValue * 10000);
            return $"{a}_{b}_{value}";
        }
        catch
        {
            return null;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Paso 3b: cotas de radio/diámetro que Retrieve Dimensions NO trae del modelo.
    //  El caso sistemático es la chapa rodada (virolas): el radio de curvado no existe como
    //  Model Dimension recuperable, pero sin él la pieza no se puede fabricar (visto en
    //  14142-9077-301: R497-520 sin cota en P002/P004/P010/P011/P012, ver CONTEXTO_PROYECTO.md
    //  2026-07-06 tarde). Mismo criterio que DrawingQualityAnalyzer.AnalyzeCoverage — aristas
    //  circulares visibles emparejadas por VALOR de radio: lo que aquel chequeo marcaría como
    //  "sin cota" es exactamente lo que aquí se añade. Círculo completo → cota de diámetro
    //  (convención para agujeros), arco → cota de radio. Una cota por valor de radio distinto:
    //  cubre todas las aristas idénticas, igual que en delineación manual. No es una vuelta al
    //  pipeline heurístico de §8: no se infiere QUÉ features importan — solo se completa con su
    //  cota la geometría que las vistas ya muestran. La posición del texto es provisional: el
    //  optimizador compartido recoloca todas las cotas después.
    // ─────────────────────────────────────────────────────────────────────────

    // Igual que DrawingQualityAnalyzer.CoverageRadiusToleranceCm: ambos valores salen del mismo
    // modelo, la tolerancia solo absorbe error de coma flotante.
    private const double CoveredRadiusToleranceCm = 0.001; // 0,01 mm

    // Curva circular visible sin cota. Center/OnCurve pueden venir null (círculos completos sin
    // StartPoint, proyecciones sin CenterPoint accesible): en ese caso la cota se crea IGUAL con
    // una colocación de reserva — nunca se descarta, o reaparecería como error de cobertura.
    private sealed record RadialCandidate(
        DrawingCurve Curve, double RadiusCm, bool IsFullCircle, bool UseDiameter, DrawingView View,
        (double X, double Y)? Center, (double X, double Y)? OnCurve);

    // Un círculo completo se acota como DIÁMETRO (⌀, convención de agujeros) solo si es pequeño;
    // si es una gran curvatura (rodado, canto de disco) se acota como RADIO con leader corto — un
    // diámetro de circunferencia grande dibuja una línea de 1 m que cruza toda la vista (visto en
    // P021/P022 ⌀1000/⌀1040 y P006 ⌀395 concéntricos). La regla y sus umbrales viven en Core
    // (RadialCandidatePlanner, Fase C.4).

    // Dos curvas se consideran concéntricas si sus centros en hoja están a menos de esto.
    private const double ConcentricCenterToleranceCm = 0.5;
    // Abanicado: separación angular entre radios concéntricos y apertura total máxima del abanico.
    // El paso y la apertura del abanico viven ahora en Core (RadialFanPlanner, 24ª tanda) —
    // lógica pura testeable, con agrupación por FAMILIAS de tamaño incluida.

    private List<GeneralDimension> AddMissingRadialDimensions(
        Sheet sheet, DrawingView[] orthoViews, List<GeneralDimension> existing)
    {
        var coveredRadiiCm = new List<double>();
        foreach (var dim in existing)
        {
            try
            {
                // Valor EFECTIVO (corregido por ValidateAgainstGeometry si divergía): el mismo
                // criterio que usa el QA para decidir qué radio está cubierto.
                double? r = dim switch
                {
                    RadiusGeneralDimension rad   => DrawingLayoutHelpers.EffectiveModelValue((GeneralDimension)rad),
                    DiameterGeneralDimension dia => DrawingLayoutHelpers.EffectiveModelValue((GeneralDimension)dia) / 2.0,
                    _ => null,
                };
                if (r is > 0) coveredRadiiCm.Add(r.Value);
            }
            catch { }
        }

        // Se recorre en el mismo orden de preferencia que la deduplicación: si el mismo radio es
        // visible en varias vistas, la cota nueva acaba en la vista más informativa.
        var orderedViews = orthoViews
            .OrderBy(v =>
            {
                var idx = Array.IndexOf(ViewPriority, v.Name);
                return idx < 0 ? int.MaxValue : idx;
            })
            .ToArray();

        var sheetBorder = InventorSheet.TryBorder(sheet);

        // 1. Recolectar candidatos (una cota por valor de radio; entre las vistas donde el radio
        //    es visible gana la MENOS cargada de cotas — no la primera por prioridad).
        var candidates = CollectRadialCandidates(orderedViews, coveredRadiiCm, existing);

        var added = new List<GeneralDimension>();
        var dimensions = sheet.DrawingDimensions.GeneralDimensions;

        // 2a. Concéntricos con geometría completa: agrupar por vista+centro y abanicar la salida
        //     para que no se amontonen todos sobre el mismo rayo (P004: R125/R500/R497 de la virola).
        var fannable = candidates.Where(c => c.Center != null && c.OnCurve != null).ToList();
        foreach (var group in GroupConcentric(fannable))
        {
            var directions = FanDirections(group);
            for (var i = 0; i < group.Count; i++)
            {
                var c = group[i];
                var (dx, dy) = directions[i];
                var reach = RadialExitDistance(c.OnCurve!.Value.X, c.OnCurve.Value.Y, dx, dy, c.View, sheetBorder, 1.5);
                var textPoint = _inventorApp.TransientGeometry.CreatePoint2d(
                    c.OnCurve.Value.X + dx * reach, c.OnCurve.Value.Y + dy * reach);
                TryCreateRadial(sheet, c, textPoint, dimensions, added);
            }
        }

        // 2b. Sin geometría completa (centro o punto de curva no accesible): se crean IGUAL con una
        //     colocación de reserva — el optimizador las recoloca luego. Sin esto reaparecerían
        //     como error de cobertura (regresión vista en P100/P021/P022: R150/R152/R158, R4,5).
        foreach (var c in candidates.Where(c => c.Center == null || c.OnCurve == null))
            TryCreateRadial(sheet, c, ComputeFallbackRadialTextPoint(c, sheetBorder), dimensions, added);

        if (added.Count > 0)
            _log($"[PartDimensionPipeline] {added.Count} cota(s) radial(es) añadida(s) que Retrieve Dimensions no traía.");

        return added;
    }

    private void TryCreateRadial(
        Sheet sheet, RadialCandidate c, Point2d textPoint, GeneralDimensions dimensions, List<GeneralDimension> added)
    {
        try
        {
            var dim = c.UseDiameter
                ? (GeneralDimension)dimensions.AddDiameter(textPoint, sheet.CreateGeometryIntent(c.Curve))
                : (GeneralDimension)dimensions.AddRadius(textPoint, sheet.CreateGeometryIntent(c.Curve));

            added.Add(dim);
            AlignmentRegistry.Register(dim, c.Curve);   // ALIGN A1: enlace N1 de las radiales propias
            _log(c.UseDiameter
                ? $"[PartDimensionPipeline] Cota de diámetro {c.RadiusCm * 20:F2} mm añadida en '{c.View.Name}' (no venía del modelo)."
                : $"[PartDimensionPipeline] Cota de radio {c.RadiusCm * 10:F2} mm añadida en '{c.View.Name}' (no venía del modelo).");
        }
        catch (Exception ex)
        {
            // Una arista concreta que no acepte la cota (silueta, intent no resoluble) no debe
            // frenar el resto — el chequeo de cobertura del informe lo señalará si de verdad falta.
            _log($"[PartDimensionPipeline] No se pudo añadir cota radial en '{c.View.Name}': {ex.Message}");
        }
    }

    // Punto de reserva cuando falta geometría: el mejor punto disponible (curva o centro) empujado
    // hacia fuera de la vista en diagonal; si no hay ninguno, una esquina útil de la hoja. El
    // optimizador lo recoloca — lo único imprescindible es que la cota EXISTA (cobertura).
    private Point2d ComputeFallbackRadialTextPoint(RadialCandidate c, Box2d? sheetBorder)
    {
        var tg = _inventorApp.TransientGeometry;
        var basePoint = c.OnCurve ?? c.Center;

        if (basePoint.HasValue)
        {
            var (bx, by) = basePoint.Value;
            const double dx = 0.7071, dy = 0.7071;
            var reach = RadialExitDistance(bx, by, dx, dy, c.View, sheetBorder, 1.5);
            return tg.CreatePoint2d(bx + dx * reach, by + dy * reach);
        }

        try { return tg.CreatePoint2d(c.View.Left + 1.5, c.View.Top + 1.5); } catch { }
        return tg.CreatePoint2d(1.5, 1.5);
    }

    private List<RadialCandidate> CollectRadialCandidates(
        DrawingView[] orderedViews, List<double> coveredRadiiCm, List<GeneralDimension> existing)
    {
        // Carga inicial por vista (cotas existentes cuyo texto cae en la vista o su corredor):
        // la mejor vista para una cota nueva es la MENOS cargada de las que muestran su radio —
        // antes ganaba siempre la primera por prioridad aunque estuviera saturada (petición del
        // usuario 2026-07-09: "algunos radios podrían representarse en una vista más limpia").
        var load  = new Dictionary<DrawingView, int>();
        var rects = new List<(DrawingView View, double L, double R, double B, double T)>();
        foreach (var view in orderedViews)
        {
            load[view] = 0;
            try { rects.Add((view, view.Left, view.Left + view.Width, view.Top - view.Height, view.Top)); }
            catch { }
        }

        foreach (var dim in existing)
        {
            try
            {
                var origin = dim.Text.Origin;
                foreach (var r in rects)
                {
                    if (origin.X >= r.L - DrawingLayoutHelpers.DimensionMarginCm &&
                        origin.X <= r.R + DrawingLayoutHelpers.DimensionMarginCm &&
                        origin.Y >= r.B - DrawingLayoutHelpers.DimensionMarginCm &&
                        origin.Y <= r.T + DrawingLayoutHelpers.DimensionMarginCm)
                    {
                        load[r.View]++;
                        break;
                    }
                }
            }
            catch { }
        }

        // Opciones por VALOR de radio: un candidato por vista donde ese radio es visible. El
        // orden de inserción (vistas por prioridad) queda como desempate estable.
        var byValue = new List<(double RadiusCm, List<RadialCandidate> Options)>();

        foreach (var view in orderedViews)
        {
            double viewScale = 0;
            try { viewScale = view.Scale; } catch { }

            // Extensión de la vista en cm de modelo — para decidir qué círculo es "gran curvatura".
            double viewExtentCm = 0;
            try { if (viewScale > 0) viewExtentCm = Math.Max(view.Width, view.Height) / viewScale; } catch { }

            var scanned = 0;
            foreach (DrawingCurve curve in view.DrawingCurves)
            {
                if (scanned++ >= MaxCurvesScannedPerView) break;
                try
                {
                    var isFullCircle = curve.ProjectedCurveType == Curve2dTypeEnum.kCircleCurve2d;
                    if (!isFullCircle && curve.ProjectedCurveType != Curve2dTypeEnum.kCircularArcCurve2d)
                        continue;
                    if (curve.ModelGeometry is not Edge edge) continue;

                    // Misma cascada que el QA (AnalyzeCoverage): primero el radio de la arista 3D,
                    // si no lo expone, el de la curva proyectada ÷ escala.
                    var radiusCm = DrawingQualityAnalyzer.TryGetEdgeRadiusCm(edge)
                        ?? DrawingQualityAnalyzer.TryGetCurveRadiusCm(curve, viewScale);
                    if (radiusCm is not double r) continue;
                    if (coveredRadiiCm.Any(c => Math.Abs(c - r) <= CoveredRadiusToleranceCm))
                        continue;

                    var groupIndex = byValue.FindIndex(g => Math.Abs(g.RadiusCm - r) <= CoveredRadiusToleranceCm);
                    if (groupIndex < 0)
                    {
                        byValue.Add((r, new List<RadialCandidate>()));
                        groupIndex = byValue.Count - 1;
                    }
                    // Una opción por vista (una cota cubre todos los agujeros idénticos de la vista).
                    if (byValue[groupIndex].Options.Any(o => ReferenceEquals(o.View, view)))
                        continue;

                    // Círculo completo grande (rodado/canto de disco) → RADIO; pequeño (agujero)
                    // → ⌀. La regla es del planner de Core (RadialCandidatePlanner, Fase C.4).
                    var useDiameter = RadialCandidatePlanner.UseDiameter(isFullCircle, r, viewExtentCm);

                    // Center/OnCurve pueden venir null (círculo completo, proyección sin centro):
                    // NO se descarta el candidato — se crea con colocación de reserva (ver 2b).
                    (double X, double Y)? center = null, onCurve = null;
                    try { if (curve.CenterPoint is Point2d cp) center = (cp.X, cp.Y); } catch { }
                    try { if (curve.MidPoint is Point2d mp) onCurve = (mp.X, mp.Y); } catch { }
                    if (onCurve == null)
                        try { if (curve.StartPoint is Point2d sp) onCurve = (sp.X, sp.Y); } catch { }

                    byValue[groupIndex].Options.Add(new RadialCandidate(curve, r, isFullCircle, useDiameter, view, center, onCurve));
                }
                catch (Exception ex)
                {
                    _log($"[PartDimensionPipeline] No se pudo evaluar una arista circular en '{view.Name}': {ex.Message}");
                }
            }
        }

        // Asignación: cada radio a la vista con MENOS carga entre sus opciones (desempate por
        // prioridad de vista, que es el orden de inserción — mínimo estable). La decisión es del
        // planner de Core (RadialCandidatePlanner, Fase C.4); aquí solo se aplica y se actualiza
        // la carga.
        var candidates = new List<RadialCandidate>();
        foreach (var group in byValue)
        {
            if (group.Options.Count == 0) continue;
            var loads = group.Options
                .Select(o => load.TryGetValue(o.View, out var n) ? n : 0)
                .ToList();
            var best = group.Options[RadialCandidatePlanner.PickLeastLoadedOption(loads)];
            candidates.Add(best);
            load[best.View] = (load.TryGetValue(best.View, out var current) ? current : 0) + 1;
        }

        return candidates;
    }

    /// <summary>
    /// Abanica TODOS los radios/diámetros concéntricos o casi concéntricos de cada vista —
    /// también los RECUPERADOS por Retrieve, que el abanicado de creación
    /// (<see cref="AddMissingRadialDimensions"/>) no tocaba: los radios pequeños casi
    /// concéntricos de una cara diminuta (P010 R10/R2, CONTEXTO 4ª tanda) salían por rayos casi
    /// iguales y se amontonaban. El centro de una cota recuperada no es accesible por
    /// <c>Intent.Geometry</c> (null en recuperadas, CONTEXTO 2026-07-06): se resuelve contra las
    /// curvas circulares de su vista emparejando por VALOR de radio y exigiendo que el ancla de
    /// la cota esté SOBRE esa curva (|dist(ancla, centro) − r| pequeño — distingue dos agujeros
    /// del mismo radio). Una escritura nativa por cota movida, ANTES del optimizador, que parte
    /// del abanico y lo preserva salvo conflicto (mismo patrón que la ordenación por tamaño).
    /// </summary>
    // Orientaciones candidatas del abanico completo (mejora nº3, 24ª tanda): giros de 15° hasta
    // ±45° respecto a la orientación natural, con un pequeño recargo por desviarse — así solo se
    // gira cuando de verdad elimina cruces o solapes.
    private const double FanRotationStepRad   = Math.PI / 12; // 15°
    private const int    FanRotationSteps     = 3;            // hasta ±45°
    private const double FanRotationPenaltyPerRad = 60;

    private void FanConcentricRadialDimensions(Sheet sheet, DrawingView[] orthoViews, List<GeneralDimension> dims)
    {
        var sheetBorder = InventorSheet.TryBorder(sheet);

        var entries = _clusterPlanner.ResolveRadialEntries(orthoViews, dims);

        // Agrupar por (vista, centro) y abanicar los grupos de ≥2 — un solo radio conserva su
        // colocación natural.
        var groups = new List<List<RadialFanEntry>>();
        foreach (var entry in entries)
        {
            var group = groups.FirstOrDefault(g =>
                ReferenceEquals(g[0].View, entry.View) &&
                Math.Abs(g[0].Center.X - entry.Center.X) <= ConcentricCenterToleranceCm &&
                Math.Abs(g[0].Center.Y - entry.Center.Y) <= ConcentricCenterToleranceCm);
            if (group == null)
            {
                group = new List<RadialFanEntry>();
                groups.Add(group);
            }
            group.Add(entry);
        }

        var fanGroups = groups.Where(g => g.Count >= 2).ToList();
        if (fanGroups.Count == 0) return;

        // Contexto para ELEGIR la orientación de cada abanico (LeaderPlanner, mejora nº3):
        // curvas reales de las vistas implicadas + cajas de texto del resto de cotas del plano.
        // Una lectura COM por vista y por cota, acotada.
        var obstaclesByView = new Dictionary<DrawingView, IReadOnlyList<LayoutSegment>>();
        foreach (var view in fanGroups.Select(g => g[0].View).Distinct())
        {
            obstaclesByView[view] =
                DrawingLayoutHelpers.ReadViewObstacles(view)?.Segments ?? Array.Empty<LayoutSegment>();
        }

        var textBoxByDim = new Dictionary<GeneralDimension, LayoutBox>();
        foreach (var dim in dims)
        {
            if (CachedTextBox(dim) is LayoutBox box)
                textBoxByDim[dim] = box;
        }

        // Los abanicos ya decididos cuentan como "colocados" para los siguientes: dos grupos
        // vecinos no eligen orientaciones que se crucen entre sí.
        var placedLeaders = new List<LayoutSegment>();
        var placedBoxes   = new List<LayoutBox>();

        var moved = 0;
        foreach (var group in fanGroups)
        {
            var angles = new double[group.Count];
            var radii  = new double[group.Count];
            for (var i = 0; i < group.Count; i++)
            {
                angles[i] = Math.Atan2(group[i].Anchor.Y - group[i].Center.Y,
                                       group[i].Anchor.X - group[i].Center.X);
                radii[i] = group[i].RadiusCm;
            }

            var baseDirections = RadialFanPlanner.PlanDirections(angles, radii);

            var groupDims = group.Select(e => e.Dim).ToHashSet();
            var otherBoxes = textBoxByDim
                .Where(kv => !groupDims.Contains(kv.Key))
                .Select(kv => kv.Value)
                .Concat(placedBoxes)
                .ToList();
            var obstacles = obstaclesByView.TryGetValue(group[0].View, out var segs)
                ? segs : Array.Empty<LayoutSegment>();

            var bestScore   = double.MaxValue;
            var bestLeaders = Array.Empty<LayoutSegment>();
            var bestBoxes   = Array.Empty<LayoutBox>();

            for (var s = -FanRotationSteps; s <= FanRotationSteps; s++)
            {
                var offset  = s * FanRotationStepRad;
                var leaders = new LayoutSegment[group.Count];
                var boxes   = new LayoutBox[group.Count];

                for (var i = 0; i < group.Count; i++)
                {
                    var angle = Math.Atan2(baseDirections[i].Y, baseDirections[i].X) + offset;
                    var (dx, dy) = (Math.Cos(angle), Math.Sin(angle));
                    var reach = RadialExitDistance(
                        group[i].Anchor.X, group[i].Anchor.Y, dx, dy, group[i].View, sheetBorder, 1.5);
                    var tx = group[i].Anchor.X + dx * reach;
                    var ty = group[i].Anchor.Y + dy * reach;
                    leaders[i] = new LayoutSegment(group[i].Anchor.X, group[i].Anchor.Y, tx, ty);

                    // Caja del texto en esta candidata: su tamaño actual centrado en el extremo.
                    boxes[i] = textBoxByDim.TryGetValue(group[i].Dim, out var tb)
                        ? new LayoutBox(tx - tb.Width / 2, tx + tb.Width / 2, ty - tb.Height / 2, ty + tb.Height / 2)
                        : new LayoutBox(tx - 1.0, tx + 1.0, ty - 0.4, ty + 0.4);
                }

                var score = LeaderPlanner.Score(
                        leaders, boxes, obstacles, placedLeaders, otherBoxes,
                        DrawingLayoutHelpers.MinDimensionTextSpacingCm)
                    + Math.Abs(offset) * FanRotationPenaltyPerRad;

                if (score < bestScore)
                {
                    bestScore   = score;
                    bestLeaders = leaders;
                    bestBoxes   = boxes;
                }
            }

            for (var i = 0; i < group.Count; i++)
            {
                try
                {
                    group[i].Dim.Text.Origin = _inventorApp.TransientGeometry.CreatePoint2d(
                        bestLeaders[i].Bx, bestLeaders[i].By);
                    InvalidateTextBox(group[i].Dim); // PERF-3: su caja cacheada ya no vale
                    moved++;
                }
                catch (Exception ex)
                {
                    _log($"[PartDimensionPipeline] No se pudo abanicar una cota radial: {ex.Message}");
                }
            }

            placedLeaders.AddRange(bestLeaders);
            placedBoxes.AddRange(bestBoxes);
        }

        if (moved > 0)
            _log($"[PartDimensionPipeline] {moved} cota(s) radiales concéntricas abanicadas (recuperadas incluidas, orientación elegida por coste de cruces).");
    }

    /// <summary>
    /// Mueve fuera de su vista el texto de las cotas de DIÁMETRO que quedaron sobre la pieza —
    /// Retrieve suele colocarlas en el centro del círculo y la línea de cota atraviesa la pieza
    /// entera (el Ø305 de P010; mejoras nº5 y nº10 de la revisión del delineante, 25ª tanda):
    /// el texto sale por el rayo centro-de-vista→ancla hasta justo fuera del rectángulo de la
    /// vista, con leader corto. Una escritura nativa por cota movida, ANTES del abanico y del
    /// optimizador, que parten de esta posición y la conservan salvo conflicto.
    /// </summary>
    private void RelocateInsideDiameterTexts(Sheet sheet, DrawingView[] orthoViews, List<GeneralDimension> dims)
    {
        var sheetBorder = InventorSheet.TryBorder(sheet);

        var rects = new List<(DrawingView View, double L, double R, double B, double T)>();
        foreach (var view in orthoViews)
        {
            try { rects.Add((view, view.Left, view.Left + view.Width, view.Top - view.Height, view.Top)); }
            catch { }
        }

        var moved = 0;
        foreach (var dim in dims)
        {
            if (dim is not DiameterGeneralDimension diameter) continue;

            try
            {
                var origin = diameter.Text.Origin;

                // Vista propietaria: la que contiene el texto. Fuera de toda vista = ya está bien.
                (DrawingView View, double L, double R, double B, double T)? owner = null;
                foreach (var r in rects)
                {
                    if (origin.X >= r.L && origin.X <= r.R && origin.Y >= r.B && origin.Y <= r.T)
                    {
                        owner = r;
                        break;
                    }
                }
                if (owner == null) continue;

                (double X, double Y) anchor;
                try { var p = diameter.Intent.PointOnSheet; anchor = (p.X, p.Y); }
                catch { continue; }

                var vcx = (owner.Value.L + owner.Value.R) / 2.0;
                var vcy = (owner.Value.B + owner.Value.T) / 2.0;
                var (dx, dy) = NormalizeDir(anchor.X - vcx, anchor.Y - vcy);
                if (Math.Abs(dx) < 1e-9 && Math.Abs(dy) < 1e-9) (dx, dy) = (0.7071, 0.7071);

                var reach = RadialExitDistance(anchor.X, anchor.Y, dx, dy, owner.Value.View, sheetBorder, 1.5);
                diameter.Text.Origin = _inventorApp.TransientGeometry.CreatePoint2d(
                    anchor.X + dx * reach, anchor.Y + dy * reach);
                InvalidateTextBox(dim); // PERF-3: su caja cacheada ya no vale
                moved++;
            }
            catch (Exception ex)
            {
                _log($"[PartDimensionPipeline] No se pudo sacar el texto de un diámetro fuera de la pieza: {ex.Message}");
            }
        }

        if (moved > 0)
            _log($"[PartDimensionPipeline] {moved} texto(s) de diámetro movidos fuera de su vista con leader corto (la línea de cota deja de atravesar la pieza).");
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Vistas de DETALLE para clústeres densos — la solución correcta anotada desde la 4ª tanda
    //  para casos tipo P010: cuando varias cotas LOCALES (radiales pequeñas, angulares,
    //  lineales cortas) se concentran en pocos centímetros de una vista, ni el abanico ni el
    //  optimizador pueden hacerlas legibles; se crean vistas de detalle ampliadas (hasta 3 por
    //  plano, una por clúster — 24ª tanda) y esas cotas se acotan ALLÍ. Firma de AddDetailView
    //  verificada por reflexión contra el interop 2027 (patrón §4).
    // ─────────────────────────────────────────────────────────────────────────

    // Corredor alrededor del detalle para los TEXTOS de sus cotas migradas (abanico radial).
    private const double DetailDimCorridorCm = 3.0;

    // Hasta 3 detalles por plano (24ª tanda; antes 1): piezas con varios focos de congestión
    // (radios + ángulos + taladros en zonas distintas) reparten cada clúster a su propio
    // detalle en vez de dejar los demás amontonados en la vista principal.
    // Tope DURO de etiquetas de detalle (A..Z): el tope operativo por hoja lo decide el perfil
    // (ProfileDetailConfig.MaxDetailViews; vigente 3), este solo protege el etiquetado.
    private const int MaxDetailLabels = 26;

    // (Detección de clústeres y dimensionado de valla — Resolve*Entries/CollectDenseClusters/
    // ExpandFenceForDensity/BuildZoomCandidates y sus constantes — viven en DetailClusterPlanner
    // desde la 32ª tanda; aquí solo la CREACIÓN del detalle y su colocación.)

    /// <summary>
    /// Si las vistas concentran cotas LOCALES (radiales pequeñas, angulares y/o lineales cortas)
    /// en vecindarios diminutos (ver <see cref="DetailClusterPlanner"/>), crea hasta
    /// las vistas de detalle ampliadas que permita el perfil — UN clúster
    /// por detalle, atendidos por densidad de cotas descendente (24ª tanda; antes: máximo un
    /// detalle) — y MIGRA allí esas cotas. La densidad de anotaciones de la hoja (mejora nº8)
    /// relaja el mínimo de cotas por clúster cuando la hoja está saturada: la decisión depende
    /// de la cantidad real de información, no solo del nº de conflictos. Con
    /// <paramref name="aggressive"/> (reintento de chapa plana saturada, petición 2026-07-10:
    /// una sola vista — la congestión se descarga en detalles) el mínimo baja SIEMPRE a 2.
    /// Las grandes curvaturas nunca migran; ante cualquier fallo se conserva el estado original.
    /// </summary>
    private void TryMoveDenseClustersToDetailViews(
        Sheet sheet, DrawingView[] orthoViews, List<GeneralDimension> dims, BuildProfiler profiler,
        bool aggressive = false)
    {
        try
        {
            // Sub-fases cronometradas (plan v3 punto 2, medir antes de optimizar): dentro de
            // "detalles" se distingue densidad/resolución/detección de hueco/vista/migración.
            var density = profiler.Measure("detalles-densidad", () => ComputeSheetAnnotationDensity(sheet, dims));

            // Las cotas locales se resuelven UNA vez por vuelta (49ª): detección y clústeres
            // comparten el conjunto — antes cada clúster re-escaneaba las curvas COM de su vista.
            var entries = profiler.Measure("detalles-resolver", () => _clusterPlanner.ResolveAllEntries(orthoViews, dims));
            // Migración agresiva por perfil (petición 2026-07-14): mínimo relajado y valla
            // expandida SIEMPRE, no solo con hoja saturada o en el reintento de chapa.
            var effectiveAggressive = aggressive || _detailPolicy.AggressiveMigration;

            // F5 v1 (plan_evolucion2, 55ª): saturación LOCAL como tercer disparador de la
            // agresividad. Solo se mide con el interruptor encendido — apagado no añade ni una
            // lectura COM.
            if (!effectiveAggressive && EnableSaturationDetailTrigger)
            {
                var peak = profiler.Measure("detalles-presion", () => ComputeLocalPeakPressure(sheet, dims));
                if (peak > SaturationDetailPressure)
                {
                    _log($"[PartDimensionPipeline] Zona SATURADA (presión local {peak:0.##} > {SaturationDetailPressure:0.##}): migración de detalles agresiva.");
                    effectiveAggressive = true;
                }
            }
            var clusters = profiler.Measure("detalles-detect", () => _clusterPlanner.DetectClusters(
                entries, orthoViews, density, effectiveAggressive,
                _detailPolicy.DenseDensityThreshold, _detailPolicy.MinDimsPerCluster,
                _detailPolicy.LocalNeighborhoodFraction));

            // Originales ya migrados a ALGÚN detalle: el barrido de cotas ASOCIADAS a la zona
            // (petición 2026-07-10) puede absorber cotas que también pertenecen a un clúster
            // posterior — ningún original debe migrar dos veces (duplicaría la cota).
            var alreadyMigrated = new HashSet<GeneralDimension>(ReferenceEqualityComparer.Instance);

            var created = 0;
            // El tope de detalles por hoja es del PERFIL desde la petición 2026-07-14 (P010 se
            // quedaba sin migrar clústeres nuevos por el tope de 3, no por falta de candidatos).
            var maxDetails = Math.Min(_detailPolicy.MaxDetailViews, MaxDetailLabels);
            foreach (var cluster in clusters)
            {
                if (created >= maxDetails) break;
                if (TryCreateDetailForCluster(sheet, cluster, dims, created, alreadyMigrated, profiler, entries))
                    created++;
            }
        }
        catch (Exception ex)
        {
            _log($"[PartDimensionPipeline] Detección de clústeres densos fallida (se sigue sin vista de detalle): {ex.Message}");
        }
    }

    /// <summary>
    /// Crea la vista de detalle de UN clúster — colocada preferentemente a la derecha de la hoja
    /// (petición 2026-07-09) — y migra allí sus cotas: los radios se recrean sobre la curva del
    /// detalle (emparejada por valor), los ángulos sobre la pareja de rectas con la misma
    /// apertura y las lineales cortas sobre los puntos equivalentes (mapeo valla→detalle); cada
    /// original solo se borra si la nueva se creó y verificó bien. Además del clúster que motivó
    /// el detalle, migran TODAS las cotas ASOCIADAS a la zona detallada (petición 2026-07-10):
    /// cualquier cota de la vista padre cuya geometría cae entera dentro de la valla — lineales
    /// con ambos anclajes en ella, angulares con el vértice, radiales/⌀ cuyo círculo completo
    /// cabe — acompaña a la figura al detalle y se ahorra en la vista. La zona queda MARCADA en
    /// la vista principal por la valla circular y la etiqueta que Inventor dibuja para todo
    /// detalle (el "globo" que dice dónde mirar).
    /// </summary>
    private bool TryCreateDetailForCluster(
        Sheet sheet, DenseCluster cluster, List<GeneralDimension> dims, int detailIndex,
        HashSet<GeneralDimension> alreadyMigrated, BuildProfiler profiler, DetailEntrySet entries)
    {
        var view  = cluster.View;
        var scale = cluster.Scale;

        // Escala objetivo del detalle (25ª tanda, criterio ISO del delineante): AMPLIACIÓN
        // ESTÁNDAR respecto al modelo (5:1 > 3:1 > 2:1 > 1:1) apuntando a ~¼ de la hoja
        // (diámetro ≈ la mitad del lado útil menor). Se calcula ANTES de la expansión de la
        // valla porque limita hasta dónde puede crecer.
        var usableMinCm = 20.0;
        if (InventorSheet.TryBorder(sheet) is Box2d borderBox)
            usableMinCm = Math.Min(borderBox.MaxPoint.X - borderBox.MinPoint.X,
                                   borderBox.MaxPoint.Y - borderBox.MinPoint.Y)
                          - 2 * DrawingLayoutHelpers.OuterMarginCm;
        var targetDiameterCm = DetailTargetSheetFraction * usableMinCm;

        // Cotas de la vista aún DISPONIBLES (ni del clúster ni migradas a otro detalle): base
        // común de la expansión de valla por densidad y del barrido de cotas asociadas.
        var inCluster = new HashSet<GeneralDimension>(ReferenceEqualityComparer.Instance);
        foreach (var e in cluster.Radials)  inCluster.Add(e.Dim);
        foreach (var a in cluster.Angulars) inCluster.Add(a.Dim);
        foreach (var l in cluster.Linears)  inCluster.Add(l.Dim);
        bool Fresh(GeneralDimension d) => !inCluster.Contains(d) && !alreadyMigrated.Contains(d);

        // Cotas de la vista padre desde el conjunto resuelto UNA vez por vuelta (49ª): filtrar
        // por vista + frescura sustituye a re-resolver (que re-escaneaba las curvas COM). Entre
        // la detección y este punto ninguna cota de la vista padre se ha movido, y las migradas
        // a detalles anteriores quedan fuera por alreadyMigrated.
        var swPlan = System.Diagnostics.Stopwatch.StartNew();
        var freeRadials  = entries.Radials .Where(e => ReferenceEquals(e.View, view) && Fresh(e.Dim)).ToList();
        var freeAngulars = entries.Angulars.Where(a => ReferenceEquals(a.View, view) && Fresh(a.Dim)).ToList();
        var freeLinears  = entries.Linears .Where(l => ReferenceEquals(l.View, view) && Fresh(l.Dim)).ToList();

        // PLAN de valla (Fase C.1): el "qué" — centro, radio base, expansión por densidad
        // (petición 2026-07-10: el detalle se lleva las cotas vecinas para que la densidad de la
        // figura quede aceptable — en P010 un detalle salía con UNA sola cota mientras sus
        // vecinas seguían apiñadas) y zooms candidatos — lo decide el planner (aritmética en
        // Core, testeada). Este método solo EJECUTA: busca hueco, crea la vista y migra.
        var fencePlan = _clusterPlanner.PlanFence(cluster, targetDiameterCm, freeRadials, freeAngulars, freeLinears);
        swPlan.Stop();
        profiler.Record("detalles-plan", swPlan.Elapsed.TotalMilliseconds);
        var cx = fencePlan.CenterX;
        var cy = fencePlan.CenterY;
        double DistToCenter((double X, double Y) p) =>
            Math.Sqrt((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy));

        var fenceRadius = fencePlan.RadiusCm;
        var zoomCandidates = fencePlan.ZoomCandidates;
        if (zoomCandidates.Count == 0 && fencePlan.Expanded)
        {
            fenceRadius = fencePlan.BaseRadiusCm;
            zoomCandidates = fencePlan.FallbackZoomCandidates;
        }
        if (zoomCandidates.Count == 0) return false; // el clúster no es tan pequeño: no aporta

        // Búsqueda de hueco en dos rondas: PRIMERO todos los zooms con CORREDOR para los textos
        // de las cotas migradas (salen en abanico alrededor del detalle — sin corredor acababan
        // pisando la tabla o la vista vecina: R7 de P010, solape-tabla + invade-vista), y solo
        // si ningún zoom cabe holgado se aceptan huecos ajustados: un detalle algo menor CON
        // sitio para sus textos vale más que uno grande asfixiado.
        (double Zoom, bool Corridor, Point2d? Pos) SearchSpot(IReadOnlyList<double> zooms)
        {
            var swSpot = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                foreach (var withCorridor in new[] { true, false })
                {
                    foreach (var z in zooms)
                    {
                        var margin = withCorridor ? DetailDimCorridorCm : 1.0;
                        // P1: el hueco se elige respecto al ORIGEN del detalle (centro de la
                        // valla) — con el flag OFF la sobrecarga reproduce el histórico exacto.
                        var pos = FindFreeSpotForDetailView(sheet, z * fenceRadius + margin, cx, cy);
                        if (pos != null) return (z, withCorridor, pos);
                    }
                }
                return (0, false, null);
            }
            finally
            {
                swSpot.Stop();
                profiler.Record("detalles-hueco", swSpot.Elapsed.TotalMilliseconds);
            }
        }

        var (zoom, corridorUsed, position) = SearchSpot(zoomCandidates);

        // La valla AMPLIADA produce un detalle mayor y puede quedarse sin hueco: antes de
        // renunciar al detalle se reintenta con la valla mínima del clúster (comportamiento
        // previo a la expansión — mejor un detalle pequeño que ninguno).
        if (position == null && fenceRadius > fencePlan.BaseRadiusCm)
        {
            _log("[PartDimensionPipeline] La valla ampliada por densidad no encontró hueco — se reintenta el detalle con la valla mínima del clúster.");
            fenceRadius = fencePlan.BaseRadiusCm;
            (zoom, corridorUsed, position) = SearchSpot(fencePlan.FallbackZoomCandidates);
        }

        // detail_origin_distance (P1, petición del usuario): LA variable que el planner de
        // colocación intenta reducir — se registra SIEMPRE (flag ON u OFF) para que la A/B
        // pueda atribuir: sin ella se vería el efecto final sin saber si P1 actuó.
        if (position != null)
            _log($"[DetallePlan] detail_origin_distance: {DistToCenter((position.X, position.Y)):F1} cm " +
                 $"(origen valla {cx:F1},{cy:F1} → detalle {position.X:F1},{position.Y:F1}).");
        if (position != null && !corridorUsed)
            _log("[PartDimensionPipeline] Detalle colocado en hueco AJUSTADO (sin corredor para textos): puede haber roces alrededor.");
        if (position == null)
        {
            _log("[PartDimensionPipeline] Clúster denso detectado pero sin hueco libre para la vista de detalle (ni a escala estándar ni reducida) — se conserva el layout actual.");
            return false;
        }

        var tg = _inventorApp.TransientGeometry;
        DrawingView detail;
        var swView = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            // DetailDrawingView deriva de DrawingView solo por conversión explícita en
            // el interop COM — el cast es seguro. Nombre único por detalle (A, B, C...):
            // dos vistas con el mismo nombre pueden hacer fallar AddDetailView.
            detail = (DrawingView)sheet.DrawingViews.AddDetailView(
                view, position, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle,
                CircularFence: true, tg.CreatePoint2d(cx, cy), fenceRadius,
                Type.Missing, scale * zoom, true, $"DETALLE {(char)('A' + detailIndex)}");
        }
        catch (Exception ex)
        {
            _log($"[PartDimensionPipeline] AddDetailView falló ({ex.Message}) — el clúster denso se queda en la vista principal.");
            return false;
        }
        finally
        {
            swView.Stop();
            profiler.Record("detalles-vista", swView.Elapsed.TotalMilliseconds);
        }

        _context.DetailViews.Add(detail);

        // Cotas ASOCIADAS a la zona detallada (petición 2026-07-10): al detalle no migran solo
        // las cotas que formaron el clúster — TODA cota disponible cuya geometría cae entera
        // dentro de la valla FINAL (la expandida por densidad, o la mínima si hubo reintento)
        // acompaña a la figura: lineales con AMBOS anclajes en la valla, angulares con el
        // vértice en ella y radiales/⌀ cuyo círculo completo cabe (su curva existe seguro en
        // el detalle).
        {
            var extraRadials = freeRadials
                .Where(e => DistToCenter(e.Center) + e.RadiusCm * scale <= fenceRadius - 0.1)
                .ToList();
            var extraAngulars = freeAngulars
                .Where(a => DistToCenter(a.Vertex) <= fenceRadius - 0.1)
                .ToList();
            var extraLinears = freeLinears
                .Where(l => DistToCenter(l.Anchor1) <= fenceRadius - 0.1 &&
                            DistToCenter(l.Anchor2) <= fenceRadius - 0.1)
                .ToList();

            if (extraRadials.Count + extraAngulars.Count + extraLinears.Count > 0)
            {
                cluster.Radials.AddRange(extraRadials);
                cluster.Angulars.AddRange(extraAngulars);
                cluster.Linears.AddRange(extraLinears);
                _log($"[PartDimensionPipeline] {extraRadials.Count + extraAngulars.Count + extraLinears.Count} cota(s) " +
                     $"asociadas a la zona del detalle se suman a la migración " +
                     $"({extraRadials.Count} radial(es), {extraAngulars.Count} angular(es), {extraLinears.Count} lineal(es)).");
            }
        }

        // Migración de las cotas del clúster al detalle — recreación de radios/⌀, ángulos y
        // lineales, abanico y verificación por valor. Toda la mecánica vive en
        // DetailDimensionMigrator (32ª tanda, refactor): emparejado por IDENTIDAD de arista
        // (radios por TransientKey — distingue dos agujeros del mismo radio; lineales vía
        // DetailAnchorResolver), mapeo calibrado de reserva. PartDrawingBuilder solo detecta el
        // clúster y crea la vista; la migración es responsabilidad del migrador.
        var sheetBorder = InventorSheet.TryBorder(sheet);

        var counts = profiler.Measure("detalles-migrar", () => _detailMigrator.Migrate(
            sheet, view, detail, cluster, (cx, cy), zoom, dims, alreadyMigrated, sheetBorder));

        // PERF-3: el migrador recoloca cotas (y crear el detalle puede recolocar vecinas) — la
        // caché entera se vacía y se rellena perezosamente con las posiciones nuevas.
        _textBoxCache.Clear();

        LastDetailMigratedCount += counts.Radials + counts.Angulars + counts.Linears;

        // ── 🛡️ 26ª entrega: GUARDIA DE ROLLBACK DEL DETALLE VACÍO ───────────────────────────
        // El caso medido (Fijacion 80-B `20260804_113352`): el detalle se creó para un clúster
        // de 3 y la migración fracasó COMPLETA (identidad de arista / sin punto anclable) — las
        // guardias del migrador hicieron su trabajo, pero la vista quedó VACÍA en el plano
        // ([E9-geom] la marcaba MUDA y nadie actuaba), costando −14,3 del eje documento por
        // nada. La regla: **una decisión de creación que no consigue materializarse no
        // contamina el plano** — no cambia el CRITERIO del planner (eso es P2, investigación
        // separada); solo impide que su fracaso sobreviva. Borrar la vista de detalle se lleva
        // consigo la valla y la etiqueta (son suyas en el modelo COM).
        // ⚠️ OFF por defecto: cambia la salida ⇒ su A/B (el «Detail integrity gate» de la 26ª:
        // todo detalle del plano final tiene migradas > 0, o no existe). REVERT: false.
        if (EnableEmptyDetailRollback && counts.Radials + counts.Angulars + counts.Linears == 0)
        {
            try { detail.Delete(); } catch (Exception ex)
            { _log($"[PartDimensionPipeline] 🛡️ no se pudo revertir el detalle vacío: {ex.Message}"); }
            // La vista revertida sale también del contexto: la Statistic `detalle_vistas` cuenta
            // `_context.DetailViews` (dejaba «1» con DetailCount final 0 — matiz de la 26ª) y los
            // barridos posteriores (MoveDetailViewsOffTable, DeleteStaleDetailViews) no deben
            // iterar una vista COM ya borrada.
            _context.DetailViews.Remove(detail);
            _textBoxCache.Clear();
            _log($"[PartDimensionPipeline] 🛡️ ROLLBACK del detalle '{(char)('A' + detailIndex)}': " +
                 $"0 cotas migradas de un clúster de {cluster.Count} en '{view.Name}' — " +
                 "la decisión no se materializó y el detalle NO permanece.");
            return false;
        }

        _log($"[PartDimensionPipeline] Vista de detalle ×{zoom:F1} '{(char)('A' + detailIndex)}' creada para un clúster de " +
             $"{cluster.Count} cotas en '{view.Name}': {counts.Radials} radial(es), {counts.Angulars} angular(es) y " +
             $"{counts.Linears} lineal(es) migradas — la zona queda marcada con la valla y etiqueta del detalle.");
        return true;
    }

    /// <summary>🛡️ 26ª entrega: rollback del DETALLE VACÍO — si la migración de un detalle
    /// recién creado fracasa por completo (0 cotas), la vista se revierte. No toca el criterio
    /// de creación (P2, investigación aparte): solo la consistencia decisión↔materialización.
    /// OFF hasta su A/B (gate de integridad: 0 detalles vacíos en el plano final). REVERT: false.</summary>
    /// ✅ A/B 26ª POSITIVA (con `EnableInformedViewSuppression`; B `20260804_120709`): 2
    /// rollbacks ejecutados, 0 MUDA-DETALLE en planos finales, 1 detalle legítimo intacto,
    /// gate R1 PASA. OFF esperando la orden de adopción del paquete (detalle en el flag de la
    /// supresión y en el INFORME). REVERT: false.
    /// ⚡ ADOPTADO (04-08, orden del usuario, 27ª entrega): `=true` EN PRODUCCIÓN como PAQUETE
    /// con `EnableInformedViewSuppression` (medidos juntos en la A/B positiva). REVERT: false.
    public static bool EnableEmptyDetailRollback = true;

    // Densidad ENRIQUECIDA (plan de evolución, punto nº11): ACTIVA desde la 38ª tanda (tras
    // validar la 37ª como IDENTICAS). La densidad de la hoja suma el corredor barrido por los
    // leaders de radios/⌀ (invisible a la densidad de área) — una hoja con pocos textos pero
    // muchos leaders largos pasa a contar como saturada y dispara antes las vistas de detalle.
    // Con false, se usa AnnotationDensity.Compute (densidad de área) — comportamiento previo.
    // `static readonly` (no const) a propósito: se lee en runtime y no deja código "inaccesible".
    private static readonly bool EnableEnrichedDensity = true;

    /// <summary>
    /// Densidad de anotaciones de la hoja (mejora nº8, enriquecida en la 37ª — punto nº11): cajas
    /// de texto de las cotas frente al espacio útil que dejan las vistas y la tabla. Cálculo puro
    /// en Core (<see cref="AnnotationDensity"/>); aquí solo se leen las cajas reales. Con
    /// <see cref="EnableEnrichedDensity"/> se añade el corredor de los leaders. 0 si algo falla.
    /// </summary>
    private double ComputeSheetAnnotationDensity(Sheet sheet, List<GeneralDimension> dims)
    {
        try
        {
            // Fase B: la geometría de HOJA (borde, cajas de vistas y de tablas) sale del snapshot de
            // dominio; los textos de cota siguen viniendo del conjunto de trabajo (dims) por su caja.
            // Sin curvas (la densidad no las usa). Idéntico al cálculo anterior: el borde útil es el
            // borde del snapshot encogido por OuterMargin, las vistas del snapshot son las mismas que
            // sheet.DrawingViews con caja legible, y en un plano de pieza la única tabla es la banda
            // de información (== TryGetPartInfoTableObstacle). Sin cotas (PERF-3): este cálculo
            // solo usa vistas/borde/tablas — las cajas de texto salen del conjunto de trabajo.
            var snapshot = SnapshotReader.Read(sheet, includeCurves: false, includeDimensions: false);
            if (snapshot.Sheet.Border is not LayoutBox border) return 0;
            var sheetInner = border.Inflate(-DrawingLayoutHelpers.OuterMarginCm);

            var annotations = new List<LayoutBox>(dims.Count);
            foreach (var dim in dims)
                if (CachedTextBox(dim) is LayoutBox box)
                    annotations.Add(box);

            var occupied = new List<LayoutBox>();
            foreach (var v in snapshot.Views)
                occupied.Add(v.Bounds);
            occupied.AddRange(snapshot.Sheet.TableBoxes);

            if (!EnableEnrichedDensity)
                return AnnotationDensity.Compute(annotations, sheetInner, occupied);

            // Longitudes ancla→texto de las cotas con leader (radios/⌀): definición compartida con
            // las métricas de presentación del QA (DrawingLayoutHelpers.ReadLeaderLengths → misma
            // LeaderShape) — una sola forma de medir un leader.
            var leaderLengths = DrawingLayoutHelpers.ReadLeaderLengths(dims);

            // Cruces: el optimizador los conoce, pero contarlos aquí exigiría reejecutar el
            // análisis por parejas; el corredor de los leaders ya es la señal dominante que
            // faltaba, así que se pasa 0 (documentado — ampliable si una corrida lo justifica).
            return AnnotationDensity.ComputeDetailed(
                annotations, sheetInner, occupied, leaderLengths, crossingCount: 0).EffectiveDensity;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>Pico de PRESIÓN LOCAL de la hoja (plan_evolucion2 F5, 55ª): mapa de calor sobre
    /// las cajas de texto vigentes + vistas (snapshot ligero, sin curvas — mismo criterio que
    /// las métricas presion_* del vector). 0 si algo falla — nunca dispara por error.</summary>
    private double ComputeLocalPeakPressure(Sheet sheet, List<GeneralDimension> dims)
    {
        try
        {
            // Sin cotas (PERF-3): solo se usan vistas/borde — las cajas salen del conjunto de trabajo.
            var snapshot = SnapshotReader.Read(sheet, includeCurves: false, includeDimensions: false);
            if (snapshot.Sheet.Border is not LayoutBox border) return 0;
            var sheetInner = border.Inflate(-DrawingLayoutHelpers.OuterMarginCm);

            var annotations = new List<LayoutBox>(dims.Count);
            foreach (var dim in dims)
                if (CachedTextBox(dim) is LayoutBox box)
                    annotations.Add(box);

            var heat = SheetHeatMap.Build(
                sheetInner, cellSizeCm: 5.0,
                snapshot.Views.Select(v => v.Bounds).ToList(),
                annotations, Array.Empty<LayoutSegment>());
            return heat.PeakPressure;
        }
        catch
        {
            return 0;
        }
    }

    // Wrapper fino: la geometría real vive en InventorViews (compartida con el migrador).
    private static (double X, double Y) NormalizeDir(double dx, double dy) =>
        InventorViews.NormalizeDir(dx, dy);

    /// <summary>Hueco libre para la vista de detalle: se prueban esquinas/franjas candidatas y
    /// gana la primera cuya caja no pisa ninguna vista existente ni la tabla de información.
    /// PÚBLICO dentro del ensamblado: el reajuste final sobre la tabla
    /// (<see cref="PartDrawingBuilder"/>) recoloca con el MISMO buscador los detalles que
    /// acabaran pisándola.</summary>
    public Point2d? FindFreeSpotForDetailView(Sheet sheet, double halfSizeCm) =>
        FindFreeSpotForDetailView(sheet, halfSizeCm, sourceX: null, sourceY: null);

    /// <summary>Con origen (P1, PLAN_DETALLE_DELINEANTE y flag ON): entre las candidatas LIBRES
    /// gana la más cercana/alineada al origen del detalle (Core decide, aquí solo se filtra) —
    /// preferencia con vía de escape: sin origen, con flag OFF o sin candidatas libres, el
    /// comportamiento es EXACTAMENTE el histórico (primera libre del orden fijo).</summary>
    public Point2d? FindFreeSpotForDetailView(Sheet sheet, double halfSizeCm, double? sourceX, double? sourceY)
    {
        try
        {
            var usable = InventorSheet.UsableRect(sheet);
            var left   = usable.MinX;
            var right  = usable.MaxX;
            var bottom = usable.MinY;
            var top    = usable.MaxY;

            // Obstáculos ETIQUETADOS (investigación P1.b, 98ª): saber QUÉ mata cada candidata es
            // el dato que separa «hoja llena» (composición) de «candidatas mal generadas» (P1.b).
            var boxes = new List<(string Label, double MinX, double MaxX, double MinY, double MaxY)>();
            try
            {
                foreach (DrawingView v in sheet.DrawingViews)
                {
                    try { boxes.Add((ViewName(v), v.Left, v.Left + v.Width, v.Top - v.Height, v.Top)); } catch { }
                }
            }
            catch { }
            if (_context.PartInfoTable != null)
            {
                try
                {
                    var t = _context.PartInfoTable.RangeBox;
                    boxes.Add(("tabla", t.MinPoint.X, t.MaxPoint.X, t.MinPoint.Y, t.MaxPoint.Y));
                }
                catch { }
            }

            // El CAJETÍN también es obstáculo (petición 2026-07-10): con la tabla ya en la
            // esquina inferior izquierda, su caja dejaba de proteger indirectamente la esquina
            // inferior derecha y un detalle podía caer sobre el cajetín.
            try
            {
                var tb = sheet.TitleBlock.RangeBox;
                boxes.Add(("cajetín", tb.MinPoint.X, tb.MaxPoint.X, tb.MinPoint.Y, tb.MaxPoint.Y));
            }
            catch { }

            // Preferencia por la DERECHA (petición 2026-07-09: "a la derecha se dibuja la parte
            // con conflictos"); las candidatas de la izquierda son el último recurso.
            var candidates = new List<(double X, double Y)>
            {
                (right - halfSizeCm, (bottom + top) / 2.0),          // franja derecha, media altura
                (right - halfSizeCm, top - halfSizeCm),              // esquina superior derecha (la iso filtra)
                (right - halfSizeCm, bottom + halfSizeCm),           // esquina inferior derecha (el cajetín filtra)
                ((left + right) / 2.0, bottom + halfSizeCm),         // franja inferior central
                (left + halfSizeCm, bottom + halfSizeCm),            // esquina inferior izquierda (la tabla filtra)
                (left + halfSizeCm, top - halfSizeCm),               // esquina superior izquierda
            };

            // ── P1.b (99.7): GENERADOR de candidatas alrededor del ORIGEN ──────────────────────
            // La investigación (caso C) midió que las 6 posiciones fijas no muestrean el espacio
            // cercano a la valla: cuando algo se libera, la única libre es la esquina LEJANA. Con
            // el flag ON se AÑADE un anillo de posiciones alrededor del origen (8 direcciones ×
            // 2 radios) — el mismo predicado de libre decide su validez, el mismo PickBest elige,
            // el mismo [DetalleHueco] las diagnostica. No es «buscar más huecos»: es proponer las
            // posiciones que un delineante consideraría razonables (cerca de lo que amplían).
            // Las AllowedPlacementZones llegarán con el SheetPlan; hoy los obstáculos SON las
            // zonas de facto. Flag OFF = las 6 históricas EXACTAS.
            if (DrawingLayoutHelpers.EnableDetailPlacementPlanner && sourceX is double sx && sourceY is double sy)
            {
                foreach (var radio in new[] { halfSizeCm + 2.0, halfSizeCm * 2.0 + 4.0 })
                {
                    for (var k = 0; k < 8; k++)
                    {
                        var ang = k * Math.PI / 4.0;
                        var cxCand = sx + radio * Math.Cos(ang);
                        var cyCand = sy + radio * Math.Sin(ang);
                        // Solo dentro del borde útil; el resto de filtros los pone el predicado.
                        if (cxCand - halfSizeCm < left || cxCand + halfSizeCm > right ||
                            cyCand - halfSizeCm < bottom || cyCand + halfSizeCm > top)
                            continue;
                        candidates.Add((cxCand, cyCand));
                    }
                }
            }

            var libres = new List<(double X, double Y)>();
            var diagnostico = new List<string>();
            foreach (var (x, y) in candidates)
            {
                if (x - halfSizeCm < left || x + halfSizeCm > right ||
                    y - halfSizeCm < bottom || y + halfSizeCm > top)
                {
                    diagnostico.Add("borde");
                    continue;
                }

                bool Bloquea((string Label, double MinX, double MaxX, double MinY, double MaxY) b) =>
                    !(x + halfSizeCm < b.MinX - DrawingLayoutHelpers.GapCm ||
                      x - halfSizeCm > b.MaxX + DrawingLayoutHelpers.GapCm ||
                      y + halfSizeCm < b.MinY - DrawingLayoutHelpers.GapCm ||
                      y - halfSizeCm > b.MaxY + DrawingLayoutHelpers.GapCm);

                var bloqueadores = boxes.Where(Bloquea).Select(b => b.Label).Distinct().ToList();
                if (bloqueadores.Count > 0)
                {
                    diagnostico.Add(string.Join("+", bloqueadores));
                    continue;
                }
                diagnostico.Add("LIBRE");
                libres.Add((x, y));
            }

            // Investigación P1.b (98ª): el diagnóstico de las 6 candidatas viaja SIEMPRE al log —
            // separa «hoja llena» (composición) de «candidatas mal generadas» (P1.b). Una línea
            // por búsqueda; se filtra con [DetalleHueco].
            _log($"[DetalleHueco] r={halfSizeCm:F1}: {libres.Count} libre(s) de {candidates.Count} — " +
                 string.Join(" · ", diagnostico));

            if (libres.Count > 0)
            {
                // Comportamiento histórico (flag OFF o sin origen): la PRIMERA libre gana.
                if (!DrawingLayoutHelpers.EnableDetailPlacementPlanner || sourceX is null || sourceY is null)
                    return _inventorApp.TransientGeometry.CreatePoint2d(libres[0].X, libres[0].Y);

                // P1 (flag ON): entre las libres, la más cercana/alineada al origen (Core puro).
                var mejor = DetailPlacementPlanner.PickBest(libres, sourceX.Value, sourceY.Value);
                _log($"[DetallePlan] Colocación por origen: candidata {mejor + 1}/{libres.Count} " +
                     $"(distancia {DetailPlacementPlanner.Cost(libres[mejor].X, libres[mejor].Y, sourceX.Value, sourceY.Value):F1}).");
                return _inventorApp.TransientGeometry.CreatePoint2d(libres[mejor].X, libres[mejor].Y);
            }
        }
        catch { }

        return null;
    }

    // Agrupa candidatos concéntricos (con geometría): misma vista y centros a menos de la tolerancia.
    // Clustering O(n²) sobre pocos candidatos por pieza.
    private static List<List<RadialCandidate>> GroupConcentric(List<RadialCandidate> candidates)
    {
        var groups = new List<List<RadialCandidate>>();

        foreach (var c in candidates)
        {
            var cc = c.Center!.Value;
            var group = groups.FirstOrDefault(g =>
                ReferenceEquals(g[0].View, c.View) &&
                Math.Abs(g[0].Center!.Value.X - cc.X) <= ConcentricCenterToleranceCm &&
                Math.Abs(g[0].Center!.Value.Y - cc.Y) <= ConcentricCenterToleranceCm);

            if (group == null)
            {
                group = new List<RadialCandidate>();
                groups.Add(group);
            }
            group.Add(c);
        }

        return groups;
    }

    // Direcciones de salida de cada radio del grupo. Con un solo miembro, su rayo radial natural
    // (centro→punto de la curva). Con varios concéntricos, el abanico del RadialFanPlanner
    // (Core, 24ª tanda): reparto histórico + agrupación por FAMILIAS de tamaño, un único
    // criterio compartido entre radios añadidos, recuperados y migrados a detalle. Todos los
    // miembros tienen Center y OnCurve (el llamador solo pasa los "fannable").
    private static (double X, double Y)[] FanDirections(List<RadialCandidate> group)
    {
        var angles = new double[group.Count];
        var radii  = new double[group.Count];
        for (var i = 0; i < group.Count; i++)
        {
            var dx = group[i].OnCurve!.Value.X - group[i].Center!.Value.X;
            var dy = group[i].OnCurve!.Value.Y - group[i].Center!.Value.Y;
            angles[i] = Math.Atan2(dy, dx);
            radii[i]  = group[i].RadiusCm;
        }

        return RadialFanPlanner.PlanDirections(angles, radii);
    }

    // Wrapper fino: la geometría real vive en InventorViews (compartida con el migrador).
    private static double RadialExitDistance(
        double px, double py, double dx, double dy, DrawingView view, Box2d? sheetBorder, double nearOffsetCm) =>
        InventorViews.RadialExitDistance(px, py, dx, dy, view, sheetBorder, nearOffsetCm);

    // ─────────────────────────────────────────────────────────────────────────
    //  Validación contra geometría: Retrieve Dimensions sigue siendo el origen — es lo que
    //  identifica QUÉ acotar (qué arista/cara, qué tipo de cota) sin reimplementar reconocimiento
    //  de features — pero el VALOR mostrado deja de asumirse fiable por defecto. Un modelo con
    //  cotas paramétricas históricas o de construcción puede tener una Model Dimension que ya no
    //  coincide con la geometría final del sólido (el objetivo del plano de fabricación es la
    //  pieza real, no la intención de diseño original). Aquí se mide la geometría real a la que
    //  cada cota está anclada (vía la propia API de medición de Inventor, no heurísticas propias)
    //  y, si diverge de la Model Dimension más allá de una tolerancia de redondeo, se corrige
    //  usando el mecanismo NATIVO de Inventor para valores de cota forzados
    //  (GeneralDimension.OverrideModelValue/.ModelValueOverridden — el mismo que usa un delineador
    //  al escribir manualmente un valor de cota distinto del calculado), en vez de tocar el texto
    //  a mano. Solo se corrigen los tipos con geometría inequívoca (lineal, radio, diámetro); las
    //  angulares y cualquier geometría no resoluble se dejan tal cual devuelve Inventor.
    // ─────────────────────────────────────────────────────────────────────────

    private void ValidateAgainstGeometry(List<GeneralDimension> dims)
    {
        var corrected = 0;

        foreach (var dim in dims)
        {
            try
            {
                double? measured = dim switch
                {
                    LinearGeneralDimension linear     => DrawingLayoutHelpers.MeasureLinearDistance(_inventorApp, linear),
                    RadiusGeneralDimension radius      => DrawingLayoutHelpers.MeasureRadius(radius.Intent),
                    DiameterGeneralDimension diameter => DrawingLayoutHelpers.MeasureRadius(diameter.Intent) is double r ? r * 2.0 : null,
                    _ => null,
                };

                if (measured == null) continue;

                var nominal = dim.ModelValue;
                if (Math.Abs(measured.Value - nominal) <= GeometryMismatchToleranceCm) continue;

                dim.OverrideModelValue = measured.Value;
                dim.ModelValueOverridden = true;
                corrected++;

                _log($"[PartDimensionPipeline] Cota corregida por geometría: Model Dimension " +
                     $"{nominal * 10:F2} mm → geometría real {measured.Value * 10:F2} mm.");
            }
            catch (Exception ex)
            {
                _log($"[PartDimensionPipeline] No se pudo validar la geometría de una cota: {ex.Message}");
            }
        }

        if (corrected > 0)
            _log($"[PartDimensionPipeline] {corrected} cota(s) corregida(s): la Model Dimension no coincidía con la geometría final del sólido.");
    }
}
