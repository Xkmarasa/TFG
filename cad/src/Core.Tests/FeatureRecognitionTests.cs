using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;
using InventorDrawingAutomation.Core.GeometryRelations;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del subsistema de FEATURE RECOGNITION (FeatureRecognition.md, 82ª): capa pura sobre
/// cuerpos sintéticos — agujeros, relaciones geométricas, patrones, caras funcionales y puente
/// semántico. Todo determinista; nada decide documentación.
/// </summary>
internal static class FeatureRecognitionTests
{
    private static Face3D Plane(Vec3 origin, Vec3 normal, double area) =>
        new(FaceKind.Planar, origin, normal, area);

    private static Face3D Hole(Vec3 axisPoint, Vec3 axis, double radius, double depth,
        bool through = true, string? tag = null) =>
        new(FaceKind.Cylindrical, axisPoint, axis, 2 * Math.PI * radius * depth, radius, depth,
            IsInternal: true, IsThrough: through, Tags: tag is null ? null : new[] { tag });

    public static void Run()
    {
        ReconoceAgujerosConTipo();
        RelacionesParaleloPerpendicularCoaxial();
        PatronLinealYCircularDeTaladros();
        CarasFuncionalesApoyoYMontaje();
        PuenteSemanticoResumeYRecomienda();
        GrafoAceptaAristasGeometricas();
        GrafoDeMontajePorTaladrosCoaxiales();
        ParDeFijacionRoscadoPasante();
        ChaflanesYRedondeos();
        CajerasResaltesYEjes();
        TransmisionEjeEnAlojamiento();
        QaFuncionalRoscaSinCota();

        Console.WriteLine("Pruebas de Feature Recognition (capa pura): OK");
    }

    private static void ReconoceAgujerosConTipo()
    {
        var body = Body3D.FromFaces(
            Hole(new Vec3(0, 0, 0), new Vec3(0, 0, 1), radius: 0.45, depth: 1.0),                    // pasante Ø9
            Hole(new Vec3(5, 0, 0), new Vec3(0, 0, 1), radius: 0.4, depth: 0.8, through: false),     // ciego
            Hole(new Vec3(9, 0, 0), new Vec3(0, 0, 1), radius: 0.4, depth: 1.0, tag: "rosca"),       // roscado
            Plane(Vec3.Zero, new Vec3(0, 0, 1), 100));                                               // no es agujero

        var holes = HoleRecognitionEngine.Recognize(body);
        if (holes.Count != 3)
            throw new Exception($"Debían reconocerse 3 agujeros (hubo {holes.Count}).");
        if (Math.Abs(holes[0].DiameterCm - 0.9) > 1e-9 || holes[0].Kind != HoleKind.Through)
            throw new Exception("El primero debía ser pasante Ø0,9 cm.");
        if (holes[1].Kind != HoleKind.Blind)
            throw new Exception("El segundo debía ser ciego.");
        if (holes[2].Kind != HoleKind.Threaded)
            throw new Exception("El etiquetado 'rosca' debía ser roscado (manda sobre pasante).");
    }

    private static void RelacionesParaleloPerpendicularCoaxial()
    {
        var body = Body3D.FromFaces(
            Plane(new Vec3(0, 0, 0), new Vec3(0, 0, 1), 50),   // 0: suelo
            Plane(new Vec3(0, 0, 5), new Vec3(0, 0, -1), 50),  // 1: techo (paralelo a 0)
            Plane(new Vec3(0, 0, 0), new Vec3(1, 0, 0), 20),   // 2: lateral (perpendicular a 0)
            Hole(new Vec3(2, 2, 0), new Vec3(0, 0, 1), 0.5, 5),   // 3: taladro
            Hole(new Vec3(2, 2, 5), new Vec3(0, 0, 1), 0.9, 1));  // 4: avellanado coaxial con 3

        var relations = GeometricRelationEngine.Discover(body);
        bool Has(int a, int b, GeometricRelationKind kind) =>
            relations.Any(r => r.FaceA == a && r.FaceB == b && r.Kind == kind);

        if (!Has(0, 1, GeometricRelationKind.Parallel))
            throw new Exception("Suelo y techo debían ser paralelos.");
        if (!Has(0, 2, GeometricRelationKind.Perpendicular))
            throw new Exception("Suelo y lateral debían ser perpendiculares.");
        if (!Has(3, 4, GeometricRelationKind.Coaxial))
            throw new Exception("Taladro y avellanado debían ser coaxiales.");
    }

    private static void PatronLinealYCircularDeTaladros()
    {
        // 4 taladros Ø8 en línea con paso 3; 3 taladros Ø6 en círculo de radio 5.
        var faces = new List<Face3D>();
        for (var i = 0; i < 4; i++)
            faces.Add(Hole(new Vec3(i * 3, 0, 0), new Vec3(0, 0, 1), 0.4, 1));
        for (var k = 0; k < 3; k++)
        {
            var ang = 2 * Math.PI * k / 3;
            faces.Add(Hole(new Vec3(20 + 5 * Math.Cos(ang), 5 * Math.Sin(ang), 0), new Vec3(0, 0, 1), 0.3, 1));
        }

        var holes = HoleRecognitionEngine.Recognize(new Body3D(faces, Array.Empty<Edge3D>()));
        var patterns = PatternRecognitionEngine.Recognize(holes);

        if (patterns.Count != 2)
            throw new Exception($"Debían reconocerse 2 patrones (hubo {patterns.Count}).");
        var lineal = patterns.Single(p => p.Kind == PatternKind.Linear);
        if (lineal.Members.Count != 4 || Math.Abs(lineal.PitchCm - 3.0) > 0.05)
            throw new Exception("El patrón lineal debía tener 4 taladros con paso 3 cm.");
        var circular = patterns.Single(p => p.Kind == PatternKind.Circular);
        if (circular.Members.Count != 3 || Math.Abs(circular.PitchCm - 5.0) > 0.05)
            throw new Exception("El patrón circular debía tener 3 taladros a radio 5 cm.");
    }

    private static void CarasFuncionalesApoyoYMontaje()
    {
        var body = Body3D.FromFaces(
            Plane(new Vec3(0, 0, 0), new Vec3(0, 0, 1), 100),   // 0: cara grande CON taladros → montaje
            Plane(new Vec3(0, 0, 5), new Vec3(0, 0, 1), 80),    // 1: cara grande sin taladros → apoyo
            Plane(new Vec3(0, 0, 0), new Vec3(1, 0, 0), 10),    // 2: cara pequeña → nada
            Hole(new Vec3(2, 2, 0), new Vec3(0, 0, 1), 0.4, 1),
            Hole(new Vec3(8, 2, 0), new Vec3(0, 0, 1), 0.4, 1));

        var holes = HoleRecognitionEngine.Recognize(body);
        var surfaces = FunctionalSurfaceRecognitionEngine.Recognize(body, holes);

        if (surfaces.Count != 2)
            throw new Exception($"Debían reconocerse 2 caras funcionales (hubo {surfaces.Count}).");
        if (surfaces.Single(s => s.FaceIndex == 0).Kind != FunctionalSurfaceKind.MountingFace)
            throw new Exception("La cara con 2 taladros perpendiculares debía ser de MONTAJE.");
        if (surfaces.Single(s => s.FaceIndex == 1).Kind != FunctionalSurfaceKind.SupportPlane)
            throw new Exception("La cara grande sin taladros debía ser plano de APOYO.");
    }

    private static void PuenteSemanticoResumeYRecomienda()
    {
        var body = Body3D.FromFaces(
            Plane(new Vec3(0, 0, 0), new Vec3(0, 0, 1), 100),
            Hole(new Vec3(1, 1, 0), new Vec3(0, 0, 1), 0.4, 1, tag: "rosca"),
            Hole(new Vec3(4, 1, 0), new Vec3(0, 0, 1), 0.4, 1),
            Hole(new Vec3(7, 1, 0), new Vec3(0, 0, 1), 0.4, 1));

        var holes = HoleRecognitionEngine.Recognize(body);
        var patterns = PatternRecognitionEngine.Recognize(holes);
        var surfaces = FunctionalSurfaceRecognitionEngine.Recognize(body, holes);
        var signal = FeatureSemanticBridge.Summarize(holes, patterns, surfaces);

        if (signal.HoleCount != 3 || signal.ThreadedHoleCount != 1)
            throw new Exception("La señal debía contar 3 agujeros (1 roscado).");
        if (signal.CriticalFeatureCount < 1)
            throw new Exception("El roscado debía contar como feature crítico.");
        if (!signal.Summary.Contains("agujero"))
            throw new Exception("El resumen debía mencionar los agujeros.");

        var recs = FeatureSemanticBridge.Recommend(patterns);
        if (patterns.Count > 0 && (recs.Count != patterns.Count ||
            recs[0].Action != FeatureSemanticBridge.GroupHolePatternAction))
            throw new Exception("Cada patrón debía producir una recomendación de agrupado.");

        // La señal enriquece la intención documental (paso 4).
        var intent = EngineeringIntentEngine.Infer(
            Models.ComponentType.MachinedPart,
            new[] { new DimensionMetadata("100", DimensionClassification.Manufacturing) },
            new PlaneContext(PlaneDocumentKind.Part),
            features: signal);
        if (intent.CriticalFeatureCount != signal.CriticalFeatureCount ||
            !intent.Summary().Contains("feature"))
            throw new Exception("La intención debía reflejar los features críticos.");
    }

    private static void GrafoAceptaAristasGeometricas()
    {
        var graph = new ProductGraph(
            new[] { new ProductNode(1, "A", Models.ComponentType.Profile, ComponentFunction.Estructura) },
            Array.Empty<ProductEdge>());
        var enriched = graph.WithEdges(new[] { new ProductEdge(1, 1, ProductRelationKind.Geometric) });
        if (enriched.Edges.Count != 1 || graph.Edges.Count != 0)
            throw new Exception("WithEdges debía añadir la arista sin mutar el grafo original.");
    }

    private static void GrafoDeMontajePorTaladrosCoaxiales()
    {
        // FeatureGraphBridge (paso 6): dos componentes con taladros COAXIALES de igual diámetro
        // forman una arista de montaje; otro eje o distinto diámetro, no.
        HoleFeature H(double diameter, Vec3 position) =>
            new(diameter, 1.0, HoleKind.Through, position, new Vec3(0, 0, 1));

        var components = new List<ComponentHoles>
        {
            new(1, new[] { H(1.0, new Vec3(0, 0, 0)) }),
            new(2, new[] { H(1.0, new Vec3(0, 0, 10)) }),  // coaxial con 1, mismo Ø → arista
            new(3, new[] { H(1.0, new Vec3(5, 0, 0)) }),   // otro eje (x=5) → sin arista
            new(4, new[] { H(3.0, new Vec3(0, 0, 20)) }),  // coaxial con 1 pero Ø distinto → sin arista
        };

        var edges = FeatureGraphBridge.DiscoverMountingEdges(components);
        bool Edge(int a, int b) => edges.Any(e => e.Kind == ProductRelationKind.Geometric &&
            ((e.FromReference == a && e.ToReference == b) || (e.FromReference == b && e.ToReference == a)));

        if (!Edge(1, 2))
            throw new Exception("1 y 2 comparten taladro coaxial de igual Ø → debía haber arista de montaje.");
        if (Edge(1, 3) || Edge(2, 3))
            throw new Exception("El componente 3 está en otro eje → no debía unirse a nadie.");
        if (Edge(1, 4))
            throw new Exception("El componente 4 es coaxial pero de Ø distinto → no debía unirse.");
        if (edges.Count != 1)
            throw new Exception($"Debía haber exactamente 1 arista de montaje geométrico (hubo {edges.Count}).");
    }

    private static void ParDeFijacionRoscadoPasante()
    {
        // FeatureGraphBridge (85ª, nº2): pares de FIJACIÓN roscado+pasante — dos coaxiales de Ø
        // DISTINTO también unen si (a) uno lleva señal de ROSCA, o (b) la relación menor/mayor cae
        // en la banda de par tornillo [0,6, 0,98]. Ø muy dispar y sin rosca sigue sin unir.
        HoleFeature H(double diameter, HoleKind kind, double z) =>
            new(diameter, 1.0, kind, new Vec3(0, 0, z), new Vec3(0, 0, 1));

        IReadOnlyList<ProductEdge> Discover(HoleFeature a, HoleFeature b) =>
            FeatureGraphBridge.DiscoverMountingEdges(new[]
            {
                new ComponentHoles(1, new[] { a }),
                new ComponentHoles(2, new[] { b }),
            });

        // (a) roscado Ø0,5 + pasante Ø0,9: ratio 0,56 FUERA de banda y ΔØ > tolerancia —
        // une SOLO por la señal de rosca.
        if (Discover(H(0.5, HoleKind.Threaded, 0), H(0.9, HoleKind.Through, 1)).Count != 1)
            throw new Exception("Roscado+pasante coaxiales debían formar arista de montaje (señal de rosca).");

        // (b) sin rosca: Ø0,68 (taladro previo) + Ø0,9 (paso) → ratio 0,76 EN banda → une.
        if (Discover(H(0.68, HoleKind.Through, 0), H(0.9, HoleKind.Through, 1)).Count != 1)
            throw new Exception("Par tap-drill/paso (ratio 0,76) debía formar arista aun sin señal de rosca.");

        // Ø muy dispar (0,3/0,9 = 0,33) y sin rosca → NO es fijación (eje y alojamiento, p.ej.).
        if (Discover(H(0.3, HoleKind.Through, 0), H(0.9, HoleKind.Through, 1)).Count != 0)
            throw new Exception("Coaxiales de Ø muy distinto sin rosca no debían unirse.");
    }

    private static void ChaflanesYRedondeos()
    {
        // FeatureRecognition.md §3.3 (85ª): redondeo = cilindro EXTERNO de radio pequeño; chaflán =
        // cara plana pequeña OBLICUA a las dominantes. Un eje (cilindro externo grande) y la cara
        // dominante no deben confundirse con transiciones.
        var body = Body3D.FromFaces(
            Plane(Vec3.Zero, new Vec3(0, 0, 1), 100),                                       // 0: dominante
            new Face3D(FaceKind.Cylindrical, new Vec3(0, 5, 0), new Vec3(1, 0, 0),
                AreaCm2: 2, RadiusCm: 0.3, ExtentCm: 10),                                   // 1: redondeo r=0,3
            new Face3D(FaceKind.Cylindrical, new Vec3(0, 10, 0), new Vec3(1, 0, 0),
                AreaCm2: 60, RadiusCm: 5.0, ExtentCm: 12),                                  // 2: eje r=5 (NO fillet)
            Plane(new Vec3(10, 0, 0), new Vec3(1, 0, 1), 2));                               // 3: chaflán (oblicuo, pequeño)

        var transitions = ChamferAndFilletRecognitionEngine.Recognize(body);
        if (transitions.Count != 2)
            throw new Exception($"Debían reconocerse 2 transiciones (hubo {transitions.Count}).");

        var fillet = transitions.Single(t => t.Kind == TransitionKind.Fillet);
        if (fillet.FaceIndex != 1 || Math.Abs(fillet.SizeCm - 0.3) > 1e-9)
            throw new Exception("El redondeo debía ser la cara 1 (cilindro externo r=0,3).");

        var chamfer = transitions.Single(t => t.Kind == TransitionKind.Chamfer);
        if (chamfer.FaceIndex != 3)
            throw new Exception("El chaflán debía ser la cara 3 (plano pequeño oblicuo).");

        // La señal consolidada cuenta las transiciones y las menciona en el resumen.
        var signal = FeatureSemanticBridge.Summarize(
            Array.Empty<HoleFeature>(), Array.Empty<PatternFeature>(),
            Array.Empty<FunctionalSurfaceFeature>(), transitions);
        if (signal.ChamferCount != 1 || signal.FilletCount != 1)
            throw new Exception("La señal debía contar 1 chaflán y 1 redondeo.");
        if (!signal.Summary.Contains("chaflán") || !signal.Summary.Contains("redondeo"))
            throw new Exception("El resumen debía mencionar chaflán y redondeo.");
    }

    private static void CajerasResaltesYEjes()
    {
        // evolucion.md §4/§6 (85ª-bis): cajera = ciego más ancho que hondo; resalte = cilindro
        // externo corto; eje = cilindro externo ESBELTO (ni resalte ni redondeo).
        var body = Body3D.FromFaces(
            Hole(new Vec3(0, 0, 0), new Vec3(0, 0, 1), radius: 1.5, depth: 1.0, through: false),  // 0: cajera Ø3×1
            Hole(new Vec3(5, 0, 0), new Vec3(0, 0, 1), radius: 0.4, depth: 1.2, through: false),  // 1: taladro normal
            new Face3D(FaceKind.Cylindrical, new Vec3(10, 0, 0), new Vec3(0, 0, 1),
                AreaCm2: 25, RadiusCm: 2.0, ExtentCm: 2.0),                                        // 2: resalte Ø4×2
            new Face3D(FaceKind.Cylindrical, new Vec3(20, 0, 0), new Vec3(0, 0, 1),
                AreaCm2: 190, RadiusCm: 2.0, ExtentCm: 15.0));                                     // 3: eje Ø4×15

        var volumes = PocketAndBossRecognitionEngine.Recognize(body);
        if (volumes.Count != 2)
            throw new Exception($"Debían reconocerse 2 features volumétricos (hubo {volumes.Count}).");
        if (volumes.Single(v => v.Kind == VolumeFeatureKind.Pocket).FaceIndex != 0)
            throw new Exception("La cajera debía ser la cara 0 (ciego Ø3 más ancho que hondo).");
        if (volumes.Single(v => v.Kind == VolumeFeatureKind.Boss).FaceIndex != 2)
            throw new Exception("El resalte debía ser la cara 2 (externo corto); el eje largo NO.");

        var shafts = ShaftRecognitionEngine.Recognize(body);
        if (shafts.Count != 1 || Math.Abs(shafts[0].DiameterCm - 4.0) > 1e-9)
            throw new Exception("Debía reconocerse 1 tramo de eje Ø4 (el esbelto); el resalte corto NO.");

        var signal = FeatureSemanticBridge.Summarize(
            Array.Empty<HoleFeature>(), Array.Empty<PatternFeature>(),
            Array.Empty<FunctionalSurfaceFeature>(), transitions: null, volumes: volumes);
        if (signal.PocketCount != 1 || signal.BossCount != 1 ||
            !signal.Summary.Contains("cajera") || !signal.Summary.Contains("resalte"))
            throw new Exception("La señal debía contar y mencionar 1 cajera y 1 resalte.");
    }

    private static void TransmisionEjeEnAlojamiento()
    {
        // evolucion.md §6 (85ª-bis): eje de un componente en alojamiento coaxial de AJUSTE de otro
        // → arista de TRANSMISIÓN; holgado o descentrado, no.
        var shafts = new[] { new ComponentShafts(1, new[]
            { new ShaftFeature(2.0, 15.0, new Vec3(0, 0, 0), new Vec3(0, 0, 1)) }) };

        HoleFeature Bore(double diameter, Vec3 position) =>
            new(diameter, 3.0, HoleKind.Through, position, new Vec3(0, 0, 1));

        var holes = new List<ComponentHoles>
        {
            new(2, new[] { Bore(2.1, new Vec3(0, 0, 5)) }),   // ajuste (2,0/2,1 = 0,95) → arista
            new(3, new[] { Bore(3.5, new Vec3(0, 0, 9)) }),   // holgado (0,57) → no
            new(4, new[] { Bore(2.1, new Vec3(5, 0, 0)) }),   // otro eje → no
        };

        var edges = FeatureGraphBridge.DiscoverTransmissionEdges(shafts, holes);
        if (edges.Count != 1 || edges[0].Kind != ProductRelationKind.Transmission ||
            edges[0].FromReference != 1 || edges[0].ToReference != 2)
            throw new Exception($"Debía haber exactamente 1 arista de transmisión 1→2 (hubo {edges.Count}).");
    }

    private static void QaFuncionalRoscaSinCota()
    {
        // QA funcional v1 (evolucion.md §12, 85ª-bis): roscados 3D sin cota de rosca → 1 aviso
        // `fun-*` (Warning, no-gating); con cota de rosca o sin señal 3D → nada.
        var threaded = new FeatureSignal(2, 1, 0, 0, "1 roscado");
        var noThread = new FeatureSignal(2, 0, 0, 0, "sin roscados");
        var dimPlain = new DimensionMetadata("10", DimensionClassification.Manufacturing);
        var dimThread = new DimensionMetadata("M8", DimensionClassification.Manufacturing, new[] { "rosca" });

        var issues = Quality.FunctionalQualityRules.Validate(threaded, new[] { dimPlain });
        if (issues.Count != 1 || issues[0].Severity != Quality.QualitySeverity.Warning ||
            !issues[0].Category.StartsWith("fun-"))
            throw new Exception("Roscados sin cota de rosca debían producir 1 aviso fun-*.");

        if (Quality.FunctionalQualityRules.Validate(threaded, new[] { dimPlain, dimThread }).Count != 0)
            throw new Exception("Con cota de rosca visible no debía haber aviso.");
        if (Quality.FunctionalQualityRules.Validate(noThread, new[] { dimPlain }).Count != 0)
            throw new Exception("Sin roscados 3D no debía haber aviso.");
        if (Quality.FunctionalQualityRules.Validate(null, new[] { dimPlain }).Count != 0)
            throw new Exception("Sin señal 3D no debía haber aviso.");
    }
}
