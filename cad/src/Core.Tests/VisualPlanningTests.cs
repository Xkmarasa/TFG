using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>plan_calidad.md (54ª): mapa de calor de presión visual (F2), asignación global
/// cota→vista (F1/P1) y asesor de acciones del QA (F7 v1).</summary>
internal static class VisualPlanningTests
{
    public static void Run()
    {
        RunHeatMapKnownNumbersCase();
        RunHeatMapCoolPointsCase();
        RunHeatMapSegmentsCase();
        RunViewAssignmentCases();
        RunActionAdvisorCases();
        RunPerceptualMetricsCases();
        RunAdvisorV2Cases();
        RunPositionMetricsCases();
        RunSaturationRetryGuardCases();
        RunDocumentPlannerCases();
        Console.WriteLine("Pruebas de planificación visual (plan_calidad + plan_evolucion2 F1/F8/F9): OK");
    }

    // F9 v1 (57ª): la guardia del reintento por saturación — el pico debe BAJAR de verdad y
    // nada QA-visible puede empeorar.
    private static void RunSaturationRetryGuardCases()
    {
        if (!DimensionLayoutOptimizer.AcceptSaturationRetry(2.0, 1, 1, 0, 1.2, 1, 1, 0))
            throw new Exception("Pico 2,0→1,2 sin empeorar nada debía ACEPTARSE.");
        if (DimensionLayoutOptimizer.AcceptSaturationRetry(2.0, 1, 1, 0, 2.0, 1, 1, 0))
            throw new Exception("Un pico que no baja no justifica el reintento.");
        if (DimensionLayoutOptimizer.AcceptSaturationRetry(2.0, 1, 1, 0, 1.2, 2, 1, 0))
            throw new Exception("Bajar el pico comprando un cruce debía RECHAZARSE.");
        if (DimensionLayoutOptimizer.AcceptSaturationRetry(2.0, 1, 1, 0, 1.2, 1, 2, 0))
            throw new Exception("Bajar el pico comprando un leader kilométrico debía RECHAZARSE.");
        if (DimensionLayoutOptimizer.AcceptSaturationRetry(2.0, 1, 1, 0, 1.2, 1, 1, 1))
            throw new Exception("Bajar el pico comprando una violación dura debía RECHAZARSE.");
    }

    // F1 v1 (57ª): el plan documental consolida fielmente las decisiones del perfil.
    private static void RunDocumentPlannerCases()
    {
        var manufacturing = InventorDrawingAutomation.Core.Rules.PlaneProfileSelector.Select(
            InventorDrawingAutomation.Core.Rules.PlaneDocumentKind.Part);
        var plan = DocumentPlanner.Plan(
            InventorDrawingAutomation.Core.Rules.PlaneDocumentKind.Part, manufacturing, reserveInfoTable: true);

        if (plan.ProfileName != manufacturing.Name)
            throw new Exception("El plan debía llevar el nombre del perfil seleccionado.");
        if (!plan.MigrateDenseClusters || plan.MaxDetailViews != manufacturing.Details.MaxDetailViews)
            throw new Exception("El plan debía consolidar el presupuesto de detalles del perfil.");
        if (plan.EnableSections != manufacturing.Sections.EnableSections)
            throw new Exception("El plan debía consolidar la política de secciones del perfil.");
        if (!plan.ReserveInfoTable)
            throw new Exception("El plan de una pieza debía reservar la banda de información.");

        var texto = DocumentPlanner.Describe(plan);
        if (!texto.Contains("[Plan documental]") || !texto.Contains(manufacturing.Name))
            throw new Exception($"La descripción debía identificar plan y perfil: '{texto}'.");

        var assembly = InventorDrawingAutomation.Core.Rules.PlaneProfileSelector.Select(
            InventorDrawingAutomation.Core.Rules.PlaneDocumentKind.Assembly);
        var planConjunto = DocumentPlanner.Plan(
            InventorDrawingAutomation.Core.Rules.PlaneDocumentKind.Assembly, assembly, reserveInfoTable: false);
        if (!planConjunto.ReserveBom)
            throw new Exception("El plan del conjunto profesional debía reservar la BOM (globos/PartsList).");

        RunDocumentPlanRecommendationsCase(plan);
        RunDocumentPlanDetailPolicyCase();
    }

    // pla_sematica.md v3 Fase 4 (63ª): segunda pasada — WithRecommendations enriquece un plan YA
    // construido sin tocar su composición (vistas/secciones/detalles quedan intactas).
    private static void RunDocumentPlanRecommendationsCase(DocumentPlan plan)
    {
        if (plan.Recommendations.Count != 0)
            throw new Exception("Un plan recién construido (Plan) debía tener Recommendations vacío.");

        var dims = new[]
        {
            new InventorDrawingAutomation.Core.Rules.DimensionMetadata("⌀9,00", InventorDrawingAutomation.Core.Rules.DimensionClassification.Manufacturing),
            new InventorDrawingAutomation.Core.Rules.DimensionMetadata("⌀9,00", InventorDrawingAutomation.Core.Rules.DimensionClassification.Manufacturing),
        };
        var recommendations = InventorDrawingAutomation.Core.Rules.DocumentationSemanticEngine.Recommend(
            Array.Empty<InventorDrawingAutomation.Core.Models.InventorComponentInfo>(), dims);
        var enriched = plan.WithRecommendations(recommendations);

        if (enriched.Recommendations.Count != 1)
            throw new Exception("El plan enriquecido debía llevar la recomendación de patrón repetido.");
        if (enriched.ProfileName != plan.ProfileName || enriched.MaxDetailViews != plan.MaxDetailViews)
            throw new Exception("WithRecommendations no debía tocar ningún campo de composición.");
        if (plan.Recommendations.Count != 0)
            throw new Exception("El plan ORIGINAL debía seguir vacío (record inmutable, WithRecommendations no muta in-place).");

        var texto = DocumentPlanner.Describe(enriched);
        if (!texto.Contains("recomendaciones 1"))
            throw new Exception($"La descripción del plan enriquecido debía mencionar la recomendación: '{texto}'.");
    }

    // pla_sematica.md v3 Fase 5 (64ª): el plan TRANSPORTA la política de detalles del perfil sin
    // alterarla — la garantía "idéntico por construcción" que hace seguro que el layout la
    // ejecute en vez de leer el perfil.
    private static void RunDocumentPlanDetailPolicyCase()
    {
        foreach (var kind in new[]
        {
            InventorDrawingAutomation.Core.Rules.PlaneDocumentKind.Part,
            InventorDrawingAutomation.Core.Rules.PlaneDocumentKind.Structure,
            InventorDrawingAutomation.Core.Rules.PlaneDocumentKind.Assembly,
        })
        {
            var profile = InventorDrawingAutomation.Core.Rules.PlaneProfileSelector.Select(kind);
            var plan = DocumentPlanner.Plan(kind, profile, reserveInfoTable: true);

            if (!ReferenceEquals(plan.DetailConfig, profile.Details))
                throw new Exception($"El plan de {kind} debía transportar EXACTAMENTE la política de detalles del perfil.");
            if (plan.DetailConfig.MigrateDenseClusters != profile.Details.MigrateDenseClusters ||
                plan.DetailConfig.MaxDetailViews != profile.Details.MaxDetailViews ||
                plan.DetailConfig.MinDimsPerCluster != profile.Details.MinDimsPerCluster)
                throw new Exception($"La política de detalles del plan de {kind} difería de la del perfil.");
        }
    }

    // F7 (plan_evolucion2, 56ª): métricas de POSICIÓN con un snapshot sintético — el material
    // de los patrones de distribución por familia.
    private static void RunPositionMetricsCases()
    {
        var ortho = new ViewInfo(0, "Frontal", ViewKind.Ortho,
            new LayoutBox(10, 40, 10, 40), 1.0, Array.Empty<CurveInfo>());
        var detail = new ViewInfo(1, "DETALLE A", ViewKind.Detail,
            new LayoutBox(70, 80, 70, 80), 2.0, Array.Empty<CurveInfo>());

        // Radial con el texto a la DERECHA del centro de su vista (centro 25, texto 30) y por
        // DEBAJO del ecuador; lineal con el texto por encima.
        var radial = new DimensionInfo(DimensionKind.Radius, 5.0,
            new LayoutBox(28, 32, 28, 32), new Point2D(30, 30),
            new[] { new Point2D(20, 20) }, OwnerViewIndex: 0);
        var lineal = new DimensionInfo(DimensionKind.Linear, 100.0,
            new LayoutBox(18, 22, 68, 72), new Point2D(20, 70),
            new[] { new Point2D(15, 65), new Point2D(25, 65) }, OwnerViewIndex: 0);

        var snapshot = new SheetSnapshot(
            new SheetInfo(new LayoutBox(0, 100, 0, 100), null, Array.Empty<LayoutBox>()),
            new[] { ortho, detail }, new[] { radial, lineal });

        var vector = FeatureExtractor.Extract(snapshot);

        if (Math.Abs(vector["detalle_x_pct"] - 75) > 1e-6 || Math.Abs(vector["detalle_y_pct"] - 75) > 1e-6)
            throw new Exception($"El detalle en (75,75) debía medir 75/75, midió {vector["detalle_x_pct"]:0.#}/{vector["detalle_y_pct"]:0.#}.");
        if (Math.Abs(vector["radiales_derecha_pct"] - 100) > 1e-6)
            throw new Exception($"El único radio con texto a la derecha debía dar 100 %, dio {vector["radiales_derecha_pct"]:0.#}.");
        if (Math.Abs(vector["cotas_inferiores_pct"] - 50) > 1e-6)
            throw new Exception($"1 de 2 textos bajo el ecuador debía dar 50 %, dio {vector["cotas_inferiores_pct"]:0.#}.");

        // Sin detalles ni radiales: métricas NEUTRAS (50), nunca sesgo hacia una esquina.
        var soloLineal = new SheetSnapshot(
            new SheetInfo(new LayoutBox(0, 100, 0, 100), null, Array.Empty<LayoutBox>()),
            new[] { ortho }, new[] { lineal });
        var neutro = FeatureExtractor.Extract(soloLineal);
        if (Math.Abs(neutro["detalle_x_pct"] - 50) > 1e-6 || Math.Abs(neutro["radiales_derecha_pct"] - 50) > 1e-6)
            throw new Exception("Sin detalles/radiales las métricas de posición debían quedar neutras (50).");
    }

    // F8 (plan_evolucion2, 55ª): entropía espacial y contraste entre zonas con números a mano.
    private static void RunPerceptualMetricsCases()
    {
        var canvas = new LayoutBox(0, 20, 0, 20); // 4 celdas de 10×10

        // Toda la tinta en UNA celda: entropía 0 (máxima concentración), contraste alto
        // (pico = v, media = v/4 → contraste 0,75).
        var concentrado = SheetHeatMap.Build(canvas, 10.0, Array.Empty<LayoutBox>(),
            new[] { new LayoutBox(0, 10, 0, 10) }, Array.Empty<LayoutSegment>());
        if (Math.Abs(concentrado.SpatialEntropy()) > 1e-9)
            throw new Exception($"Toda la tinta en una celda debía dar entropía 0, dio {concentrado.SpatialEntropy():0.###}.");
        if (Math.Abs(concentrado.ZoneContrast() - 0.75) > 1e-9)
            throw new Exception($"Una celda cargada de 4 debía dar contraste 0,75, dio {concentrado.ZoneContrast():0.###}.");

        // Carga idéntica en las 4 celdas: entropía 1 (uniforme), contraste 0 (campo plano).
        var uniforme = SheetHeatMap.Build(canvas, 10.0, Array.Empty<LayoutBox>(),
            new[]
            {
                new LayoutBox(0, 10, 0, 10), new LayoutBox(10, 20, 0, 10),
                new LayoutBox(0, 10, 10, 20), new LayoutBox(10, 20, 10, 20),
            }, Array.Empty<LayoutSegment>());
        if (Math.Abs(uniforme.SpatialEntropy() - 1.0) > 1e-9)
            throw new Exception($"Carga uniforme debía dar entropía 1, dio {uniforme.SpatialEntropy():0.###}.");
        if (Math.Abs(uniforme.ZoneContrast()) > 1e-9)
            throw new Exception($"Campo plano debía dar contraste 0, dio {uniforme.ZoneContrast():0.###}.");

        // Hoja vacía: entropía 1 (nada que concentrar), contraste 0.
        var vacia = SheetHeatMap.Build(canvas, 10.0, Array.Empty<LayoutBox>(),
            Array.Empty<LayoutBox>(), Array.Empty<LayoutSegment>());
        if (vacia.SpatialEntropy() != 1.0 || vacia.ZoneContrast() != 0.0)
            throw new Exception("La hoja vacía debía dar entropía 1 y contraste 0.");
    }

    // F4 v2 (plan_evolucion2, 55ª): detalle pequeño → aumentar escala; vista sobrecargada →
    // migrar. Un plano con detalle bien ampliado y vistas cómodas no dispara nada.
    private static void RunAdvisorV2Cases()
    {
        FeatureVector Vector(params (string Name, double Value)[] metrics) =>
            new(metrics.Select(m => new KeyValuePair<string, double>(m.Name, m.Value)));

        var pequeno = QualityActionAdvisor.Advise(Vector(
            ("vistas_detalle", 1), ("escala_principal", 0.5), ("escala_detalle_media", 0.75)));
        if (pequeno.Count != 1 || !pequeno[0].Contains("detalle pequeño"))
            throw new Exception($"Ampliación ×1,5 debía proponer aumentar la escala del detalle ({string.Join(" | ", pequeno)}).");

        var sobrecargada = QualityActionAdvisor.Advise(Vector(("cotas_por_vista_max", 15)));
        if (sobrecargada.Count != 1 || !sobrecargada[0].Contains("sobrecargada"))
            throw new Exception("15 cotas en una vista debían proponer migrar dimensiones.");

        var sano = QualityActionAdvisor.Advise(Vector(
            ("vistas_detalle", 1), ("escala_principal", 0.2), ("escala_detalle_media", 1.0),
            ("cotas_por_vista_max", 8)));
        if (sano.Count != 0)
            throw new Exception($"Detalle ×5 y vistas cómodas no debían disparar acciones ({string.Join(" | ", sano)}).");
    }

    // Una caja de texto que llena exactamente una celda produce presión 1 en ella (área de texto
    // = área de celda × TextWeight) y 0 en el resto; media y fracción caliente con números a mano.
    private static void RunHeatMapKnownNumbersCase()
    {
        var canvas = new LayoutBox(0, 20, 0, 20); // 4 celdas de 10×10
        var text = new LayoutBox(0, 10, 0, 10);   // llena la celda inferior-izquierda

        var heat = SheetHeatMap.Build(canvas, 10.0,
            Array.Empty<LayoutBox>(), new[] { text }, Array.Empty<LayoutSegment>());

        if (Math.Abs(heat.PeakPressure - SheetHeatMap.TextWeight) > 1e-9)
            throw new Exception($"La celda llena de texto debía tener presión {SheetHeatMap.TextWeight}, tiene {heat.PeakPressure}.");
        if (Math.Abs(heat.MeanPressure - SheetHeatMap.TextWeight / 4.0) > 1e-9)
            throw new Exception($"Media esperada {SheetHeatMap.TextWeight / 4.0}, obtuve {heat.MeanPressure}.");
        if (Math.Abs(heat.HotCellFraction(0.5) - 0.25) > 1e-9)
            throw new Exception("Solo 1 de 4 celdas debía superar el umbral 0,5.");
        if (heat.PressureAt(5, 5) <= 0 || heat.PressureAt(15, 15) != 0)
            throw new Exception("PressureAt debía ver la celda cargada y la vacía.");
        if (heat.PressureAt(-1, 5) != 0)
            throw new Exception("Fuera del lienzo la presión es 0.");
    }

    // Los puntos fríos evitan la zona cargada, respetan el radio de supresión y, en modo noble,
    // prefieren arriba-derecha a igual presión.
    private static void RunHeatMapCoolPointsCase()
    {
        var canvas = new LayoutBox(0, 40, 0, 40);
        var text = new LayoutBox(0, 12, 0, 12); // esquina inferior-izquierda cargada

        var heat = SheetHeatMap.Build(canvas, 10.0,
            Array.Empty<LayoutBox>(), new[] { text }, Array.Empty<LayoutSegment>());

        var points = heat.FindCoolPoints(maxPoints: 3, suppressionRadiusCm: 12.0, preferNobleZones: true);
        if (points.Count != 3)
            throw new Exception($"Se pidieron 3 puntos fríos y llegaron {points.Count}.");
        if (points.Any(p => p.X < 12 && p.Y < 12))
            throw new Exception("Ningún punto frío debía caer en la esquina cargada.");
        if (points[0].X < 20 || points[0].Y < 20)
            throw new Exception($"En modo noble el primer punto debía ir arriba-derecha, fue ({points[0].X},{points[0].Y}).");
        for (var i = 0; i < points.Count; i++)
            for (var j = i + 1; j < points.Count; j++)
            {
                var d = Math.Sqrt(Math.Pow(points[i].X - points[j].X, 2) + Math.Pow(points[i].Y - points[j].Y, 2));
                if (d < 12.0)
                    throw new Exception("Dos puntos fríos violaron el radio de supresión.");
            }

        var again = heat.FindCoolPoints(3, 12.0, preferNobleZones: true);
        if (!points.SequenceEqual(again))
            throw new Exception("FindCoolPoints debía ser determinista.");
    }

    // Un segmento deposita su longitud×corredor en las celdas que recorre: la celda atravesada
    // gana presión; una lejana, no.
    private static void RunHeatMapSegmentsCase()
    {
        var canvas = new LayoutBox(0, 20, 0, 20);
        var seg = new LayoutSegment(1, 5, 9, 5); // 8 cm dentro de la celda inferior-izquierda

        var heat = SheetHeatMap.Build(canvas, 10.0,
            Array.Empty<LayoutBox>(), Array.Empty<LayoutBox>(), new[] { seg });

        var expected = 8.0 * SheetHeatMap.SegmentWeight * SheetHeatMap.SegmentCorridorCm / 100.0;
        if (Math.Abs(heat.PressureAt(5, 5) - expected) > 1e-6)
            throw new Exception($"El segmento debía depositar {expected:0.####} y depositó {heat.PressureAt(5, 5):0.####}.");
        if (heat.PressureAt(15, 15) != 0)
            throw new Exception("Una celda que el segmento no toca debía quedar a 0.");
    }

    // Asignación cota→vista: la carga manda (reparto), la escala desempata a favor de la vista
    // más legible, y la presión local penaliza zonas calientes.
    private static void RunViewAssignmentCases()
    {
        // Igual escala: gana la menos cargada (comportamiento histórico conservado en espíritu).
        var porCarga = DimensionViewAssignmentPlanner.PickBest(new[]
        {
            new ViewAssignmentCandidate("Frontal", 1.0, ExistingDimensions: 6, PriorityIndex: 0),
            new ViewAssignmentCandidate("Trasera", 1.0, ExistingDimensions: 1, PriorityIndex: 3),
        });
        if (porCarga != 1)
            throw new Exception("Con la Frontal saturada, la cota debía ir a la Trasera casi vacía.");

        // Igual carga: gana la vista de MAYOR escala (más legible) aunque tenga peor prioridad.
        var porEscala = DimensionViewAssignmentPlanner.PickBest(new[]
        {
            new ViewAssignmentCandidate("Frontal", 0.2, ExistingDimensions: 3, PriorityIndex: 0),
            new ViewAssignmentCandidate("Lateral", 1.0, ExistingDimensions: 3, PriorityIndex: 1),
        });
        if (porEscala != 1)
            throw new Exception("A igual carga, la vista a mayor escala debía quedarse la cota.");

        // Todo igual: decide la prioridad de oficio (Frontal antes que Trasera).
        var porPrioridad = DimensionViewAssignmentPlanner.PickBest(new[]
        {
            new ViewAssignmentCandidate("Trasera", 1.0, 2, PriorityIndex: 3),
            new ViewAssignmentCandidate("Frontal", 1.0, 2, PriorityIndex: 0),
        });
        if (porPrioridad != 1)
            throw new Exception("En empate total debía ganar la vista de mayor prioridad (Frontal).");

        // La presión local alta espanta a la cota aunque la vista esté poco cargada.
        var porPresion = DimensionViewAssignmentPlanner.PickBest(new[]
        {
            new ViewAssignmentCandidate("Frontal", 1.0, 2, 0, LocalPressure: 3.0),
            new ViewAssignmentCandidate("Lateral", 1.0, 3, 1, LocalPressure: 0.1),
        });
        if (porPresion != 1)
            throw new Exception("La zona caliente debía perder la cota pese a su menor carga.");
    }

    // El asesor propone la acción del delineante para cada síntoma, y calla en un plano sano.
    private static void RunActionAdvisorCases()
    {
        FeatureVector Vector(params (string Name, double Value)[] metrics) =>
            new(metrics.Select(m => new KeyValuePair<string, double>(m.Name, m.Value)));

        var sano = QualityActionAdvisor.Advise(Vector(
            ("presion_max", 0.4), ("leader_max_mm", 60), ("cruces_leader_aprox", 0),
            ("equilibrio_horizontal_pct", 90), ("equilibrio_vertical_pct", 88)));
        if (sano.Count != 0)
            throw new Exception($"Un plano sano no debía recibir acciones ({string.Join(" | ", sano)}).");

        var saturado = QualityActionAdvisor.Advise(Vector(("presion_max", 3.2)));
        if (saturado.Count != 1 || !saturado[0].Contains("detalle"))
            throw new Exception("La zona saturada debía proponer crear detalle/migrar.");

        var enfermo = QualityActionAdvisor.Advise(Vector(
            ("presion_max", 3.0), ("leader_max_mm", 140), ("cruces_leader_aprox", 5),
            ("equilibrio_horizontal_pct", 40)));
        if (enfermo.Count != 4)
            throw new Exception($"Cuatro síntomas debían dar 4 acciones, dieron {enfermo.Count}.");
    }
}
