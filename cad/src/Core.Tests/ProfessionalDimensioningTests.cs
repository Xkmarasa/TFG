using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del PROFESSIONAL DIMENSIONING ENGINE (siguientes.txt): selección de referencias
/// (datums), esquema baseline/cadena, cadenas y grupos baseline sobre snapshot, asesor de
/// redundancia (cadena cerrada) y ADN de acotación (extracción + comparación + métricas adn_*
/// del FeatureVector). Todo puro y determinista.
/// </summary>
internal static class ProfessionalDimensioningTests
{
    public static void Run()
    {
        DatumsDesdeGeometria();
        EsquemaSegunIntencion();
        CadenasYGruposBaseline();
        RedundanciaCadenaCerrada();
        AdnExtraccionYComparacion();
        AdnEnFeatureVectorYBridge();

        Console.WriteLine("Pruebas del Professional Dimensioning Engine (siguientes.txt): OK");
    }

    // ── Datum Selection: montaje manda; B perpendicular; C = eje del roscado ────
    private static void DatumsDesdeGeometria()
    {
        var mounting = new Face3D(FaceKind.Planar, Vec3.Zero, new Vec3(0, 0, 1), 100);
        var side = new Face3D(FaceKind.Planar, new Vec3(0, 0, 0), new Vec3(1, 0, 0), 60);
        var threaded = new Face3D(FaceKind.Cylindrical, new Vec3(2, 2, 0), new Vec3(0, 0, 1), 4,
            RadiusCm: 0.4, ExtentCm: 1.0, IsInternal: true, IsThrough: true,
            Tags: new[] { HoleRecognitionEngine.ThreadTag });
        var plain = new Face3D(FaceKind.Cylindrical, new Vec3(8, 2, 0), new Vec3(0, 0, 1), 4,
            RadiusCm: 0.4, ExtentCm: 1.0, IsInternal: true, IsThrough: true);
        var body = Body3D.FromFaces(mounting, side, threaded, plain);

        var holes = HoleRecognitionEngine.Recognize(body);
        var surfaces = FunctionalSurfaceRecognitionEngine.Recognize(body, holes);
        var plan = DatumSelectionEngine.Select(body, holes, surfaces);

        if (plan.Datums.Count != 3)
            throw new Exception($"Debían elegirse 3 datums (fueron {plan.Datums.Count}: {plan.Summary()}).");
        if (plan.Datums[0].Kind != DatumKind.MountingFace)
            throw new Exception("El datum A debía ser la cara de MONTAJE (donde se atornilla manda).");
        if (plan.Datums[1].Kind != DatumKind.LargestPlane ||
            !Vec3.ArePerpendicular(plan.Datums[1].Direction, plan.Datums[0].Direction))
            throw new Exception("El datum B debía ser el plano mayor PERPENDICULAR al A.");
        if (plan.Datums[2].Kind != DatumKind.HoleAxis || !plan.Datums[2].Reason.Contains("roscado"))
            throw new Exception("El datum C debía ser el eje del agujero ROSCADO (interfaz antes que tamaño).");

        // Sin señal 3D no se inventan referencias.
        if (!DatumSelectionEngine.Select(Body3D.FromFaces(), Array.Empty<HoleFeature>(),
                Array.Empty<FunctionalSurfaceFeature>()).IsEmpty)
            throw new Exception("Sin caras ni agujeros el plan de datums debía quedar vacío.");
    }

    // ── Esquema: tolerancias → baseline; chapa sin inspección → cadena ──────────
    private static void EsquemaSegunIntencion()
    {
        var vacio = new Dictionary<SemanticRole, int>();

        var inspeccion = new EngineeringIntent(ManufacturingMethod.Machining, 2, true, false, 0, vacio);
        var s1 = DimensionSchemePlanner.Plan(inspeccion);
        if (s1.Scheme != DimensionScheme.Baseline || !s1.Reason.Contains("tolerancias"))
            throw new Exception("Con cotas toleradas el esquema debía ser BASELINE (no acumular tolerancias).");

        var chapa = new EngineeringIntent(
            ManufacturingMethod.Cutting | ManufacturingMethod.Bending, 0, false, false, 0, vacio);
        var s2 = DimensionSchemePlanner.Plan(chapa);
        if (s2.Scheme != DimensionScheme.Chain)
            throw new Exception("Chapa (corte/plegado) sin inspección debía acotarse en CADENA.");

        var neutro = new EngineeringIntent(ManufacturingMethod.Machining, 0, false, false, 0, vacio);
        if (DimensionSchemePlanner.Plan(neutro).Scheme != DimensionScheme.Baseline)
            throw new Exception("El esquema por defecto debía ser BASELINE (referencia común).");

        // El motor compuesto junta datums + esquema en una línea legible.
        var strategy = ProfessionalDimensioningEngine.Compose(inspeccion, DatumPlan.Empty);
        if (!strategy.Summary().Contains("esquema"))
            throw new Exception("La estrategia compuesta debía describir el esquema.");
    }

    // ── Cadenas (misma fila) y grupos baseline (mismo origen, filas distintas) ──
    private static void CadenasYGruposBaseline()
    {
        // Cadena real: 5+4 en la misma fila; la envolvente 9 vive en OTRA fila y no se fusiona.
        var cadena = Snapshot(
            Lin(5, A(0, 0), A(5, 0), T(2.5, 1.2)),
            Lin(4, A(5, 0), A(9, 0), T(7.0, 1.2)),
            Lin(9, A(0, 0), A(9, 0), T(4.5, 3.0)));
        var analysis = SnapshotDimensionChains.Analyze(cadena);
        if (analysis.Chains.Count != 1 || analysis.Chains[0].Count != 2)
            throw new Exception($"Debía detectarse UNA cadena de 2 eslabones (fueron {analysis.Chains.Count}).");
        if (analysis.Chains[0].Contains(2))
            throw new Exception("La envolvente (otra fila) no debía fusionarse con la cadena.");

        // Grupo baseline: tres lineales salen del MISMO punto en filas distintas.
        var baseline = Snapshot(
            Lin(3, A(0, 0), A(3, 0), T(1.5, 1.2)),
            Lin(6, A(0, 0), A(6, 0), T(3.0, 2.2)),
            Lin(9, A(0, 0), A(9, 0), T(4.5, 3.2)));
        var b = SnapshotDimensionChains.Analyze(baseline);
        if (b.BaselineGroups.Count != 1 || b.BaselineGroups[0].Count != 3)
            throw new Exception("Tres lineales desde el mismo origen debían formar UN grupo baseline.");
        if (b.Chains.Count != 0)
            throw new Exception("Las baseline (filas distintas) no debían contarse como cadena.");
    }

    // ── Redundancia: cadena cerrada por la envolvente (ISO 129) ─────────────────
    private static void RedundanciaCadenaCerrada()
    {
        var cerrada = Snapshot(
            Lin(5, A(0, 0), A(5, 0), T(2.5, 1.2)),
            Lin(4, A(5, 0), A(9, 0), T(7.0, 1.2)),
            Lin(9, A(0, 0), A(9, 0), T(4.5, 3.0)));
        var findings = RedundancyAdvisor.Analyze(cerrada);
        if (!findings.Any(f => f.Rule == "cadena-cerrada"))
            throw new Exception("5+4 cerrados por 9 debía avisar de cadena cerrada.");

        // Sin envolvente no hay cierre; y la envolvente de OTRO valor tampoco cierra.
        var abierta = Snapshot(
            Lin(5, A(0, 0), A(5, 0), T(2.5, 1.2)),
            Lin(4, A(5, 0), A(9, 0), T(7.0, 1.2)),
            Lin(12, A(0, 0), A(12, 0), T(6.0, 3.0)));
        if (RedundancyAdvisor.Analyze(abierta).Any(f => f.Rule == "cadena-cerrada"))
            throw new Exception("Una lineal que NO suma la cadena no debía marcar cierre.");

        // Valor repetido ≥3 veces → candidato a nota de grupo.
        var repetidos = Snapshot(
            Dim(DimensionKind.Diameter, 1.8, T(1, 1), A(0, 0)),
            Dim(DimensionKind.Diameter, 1.8, T(3, 1), A(2, 0)),
            Dim(DimensionKind.Diameter, 1.8, T(5, 1), A(4, 0)));
        if (!RedundancyAdvisor.Analyze(repetidos).Any(f => f.Rule == "valor-repetido"))
            throw new Exception("Tres ⌀ iguales debían avisar de valor repetido (nota N×).");
    }

    // ── ADN: extracción desde snapshot y comparación con penalización ───────────
    private static void AdnExtraccionYComparacion()
    {
        var hoja = Snapshot(
            Lin(5, A(0, 0), A(5, 0), T(2.5, 1.2)),
            Lin(4, A(5, 0), A(9, 0), T(7.0, 1.2)),
            Lin(7, A(0, 0), A(0, 7), T(-1.5, 3.5)),
            Dim(DimensionKind.Diameter, 1.8, T(6, 5), A(6, 4)));
        var dna = DimensioningDnaExtractor.Extract(hoja);
        if (dna.TotalDimensions != 4 || dna.LinearCount != 3 || dna.DiameterCount != 1)
            throw new Exception($"El ADN debía contar 4 cotas (3 lineales, 1 ⌀): {dna.Summary()}");
        if (dna.ChainCount != 1)
            throw new Exception("El ADN debía ver la cadena 5+4.");
        if (Math.Abs(dna.HorizontalPct - 100.0 * 2 / 3) > 0.1 || Math.Abs(dna.VerticalPct - 100.0 / 3) > 0.1)
            throw new Exception($"Direcciones: 2/3 H y 1/3 V esperadas ({dna.HorizontalPct:0.#}/{dna.VerticalPct:0.#}).");

        // «Delineante 34 cotas / sistema 58 → penalización» (siguientes.txt).
        var delineante = new DimensioningDna(34, 30, 2, 1, 1, 5.0, 2, 40, 1, 60, 40);
        var sistema = new DimensioningDna(58, 50, 4, 2, 2, 8.0, 8, 70, 0, 50, 50);
        var comparacion = DimensioningDnaExtractor.Compare(delineante, sistema);
        if (comparacion.TotalPenalty <= 0)
            throw new Exception("Acotar el doble que el delineante debía penalizar.");
        if (!comparacion.ToText().Contains("delineante"))
            throw new Exception("El desglose debía leerse como 'delineante X, sistema Y'.");
        if (DimensioningDnaExtractor.Compare(delineante, delineante).TotalPenalty != 0)
            throw new Exception("El mismo ADN contra sí mismo debía dar penalización 0.");
    }

    // ── Las magnitudes viajan como métricas adn_* del vector y por el bridge ────
    private static void AdnEnFeatureVectorYBridge()
    {
        var hoja = Snapshot(
            Lin(5, A(0, 0), A(5, 0), T(2.5, 1.2)),
            Lin(4, A(5, 0), A(9, 0), T(7.0, 1.2)));
        var vector = FeatureExtractor.Extract(hoja);
        if (!vector.TryGet("adn_cadenas", out var cadenas) || cadenas != 1)
            throw new Exception("El FeatureVector debía llevar adn_cadenas = 1.");
        if (!vector.TryGet("adn_direccion_horizontal_pct", out var h) || Math.Abs(h - 100) > 0.1)
            throw new Exception("adn_direccion_horizontal_pct debía ser 100.");

        // Peso 0 en los defaults: el ADN aún no puntúa en el coste (biblioteca sin regenerar, D7).
        if (!SimilarityWeights.Default.TryGet("adn_cadenas", out var w) || w.Weight != 0)
            throw new Exception("adn_cadenas debía estar en los pesos por defecto con peso 0.");

        // Bridge: Estadísticas aditivas (adn_acotacion + redundancia), sin tocar claves ajenas.
        var report = new QualityReport { DrawingName = "T.idw" };
        report.Statistics["adn_acotacion"] = "ya-estaba";
        DimensioningReportBridge.ApplyTo(report, hoja);
        if (report.Statistics["adn_acotacion"] != "ya-estaba")
            throw new Exception("El bridge no debía pisar una clave existente.");
        if (!report.Statistics.ContainsKey("redundancia_avisos"))
            throw new Exception("El bridge debía volcar el recuento de redundancias.");
    }

    // ── Constructores sintéticos ─────────────────────────────────────────────────
    private static Point2D A(double x, double y) => new(x, y);
    private static Point2D T(double x, double y) => new(x, y);

    private static DimensionInfo Lin(double value, Point2D a1, Point2D a2, Point2D text) =>
        new(DimensionKind.Linear, value,
            new LayoutBox(text.X - 0.5, text.X + 0.5, text.Y - 0.2, text.Y + 0.2),
            text, new[] { a1, a2 }, 0);

    private static DimensionInfo Dim(DimensionKind kind, double value, Point2D text, params Point2D[] anchors) =>
        new(kind, value,
            new LayoutBox(text.X - 0.5, text.X + 0.5, text.Y - 0.2, text.Y + 0.2),
            text, anchors, 0);

    private static SheetSnapshot Snapshot(params DimensionInfo[] dims) =>
        new(new SheetInfo(new LayoutBox(0, 29.7, 0, 21), null, Array.Empty<LayoutBox>()),
            new[]
            {
                new ViewInfo(0, "Frontal", ViewKind.Ortho, new LayoutBox(0, 10, 0, 10), 1.0,
                    Array.Empty<CurveInfo>()),
            },
            dims);
}
