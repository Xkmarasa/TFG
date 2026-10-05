using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de los planners de estructura (37ª tanda): las decisiones de acotado de posición y de
/// ángulo, extraídas de StructureDrawingBuilder al patrón planner/executor. Valores calculados a
/// mano — verifican que el criterio (fusión de tramos + envolvente, reparto round-robin, filtro
/// de vistas candidatas, fold de ángulo, texto sobre la bisectriz) es exactamente el previo.
/// </summary>
internal static class StructurePlannersTests
{
    public static void Run()
    {
        BuildChainTargets_funde_y_anade_envolvente();
        Distribute_reparte_round_robin_por_punto_medio();
        SelectAxisCandidates_filtra_y_ordena();
        TryPlaneAngle_pliega_y_descarta_ortogonales();
        ComputeAngularTextPoint_usa_vertice_y_bisectriz();
        SelectNonCrossingAnchorPair_elige_y_sacrifica();

        Console.WriteLine("Pruebas de planners de estructura (37ª/41ª): OK");
    }

    // Pata 3 (41ª): el par de anclas más cercano gana si su geometría no cruza nada; si el más
    // cercano cruza una cota ya colocada, se elige la alternativa limpia; si TODOS cruzan → null
    // (el tramo se sacrifica). Pares degenerados (mismo punto) se descartan.
    private static void SelectNonCrossingAnchorPair_elige_y_sacrifica()
    {
        // Cadena horizontal, línea de cota a y=-2. Extremos teóricos x=0 y x=10.
        var a = new[]
        {
            new StructurePositionPlanner.AnchorPoint(0.0, 5.0),   // más cercana al extremo A
            new StructurePositionPlanner.AnchorPoint(0.8, 3.0),   // alternativa
        };
        var b = new[] { new StructurePositionPlanner.AnchorPoint(10.0, 5.0) };

        // 1. Sin nada colocado: gana el par más cercano (índices 0,0) con 3 segmentos.
        var clean = StructurePositionPlanner.SelectNonCrossingAnchorPair(
            a, b, 0.0, 10.0, horizontalChain: true, lineCoord: -2.0, Array.Empty<LayoutSegment>());
        if (clean is not StructurePositionPlanner.AnchorPairPlan p0 || p0.IndexA != 0 || p0.IndexB != 0)
            throw new Exception("Sin obstáculos debía ganar el par más cercano (0,0).");
        if (p0.Segments.Length != 3)
            throw new Exception($"La cota debía dibujar 3 segmentos, dibuja {p0.Segments.Length}.");

        // 2. Un segmento colocado que cruza la auxiliar de la primera ancla (vertical x=0 de
        //    y=5 a y=-2): una horizontal a y=1 entre x=-1 y x=0.5 la cruza; la alternativa
        //    (x=0.8, y=3) NO la cruza (su auxiliar baja de y=3 a y=-2 en x=0.8 > 0.5).
        var blockingFirst = new[] { new LayoutSegment(-1.0, 1.0, 0.5, 1.0) };
        var alt = StructurePositionPlanner.SelectNonCrossingAnchorPair(
            a, b, 0.0, 10.0, true, -2.0, blockingFirst);
        if (alt is not StructurePositionPlanner.AnchorPairPlan p1 || p1.IndexA != 1)
            throw new Exception("Con la auxiliar del par cercano cruzada debía elegir la alternativa (1).");

        // 3. Un segmento que cruza la LÍNEA DE COTA entera (vertical x=5 de y=-3 a y=0): ningún
        //    par lo esquiva → null (tramo sacrificado).
        var blockingAll = new[] { new LayoutSegment(5.0, -3.0, 5.0, 0.0) };
        if (StructurePositionPlanner.SelectNonCrossingAnchorPair(a, b, 0.0, 10.0, true, -2.0, blockingAll) != null)
            throw new Exception("Con la línea de cota cruzada por todos los pares debía devolver null.");

        // 4. Par degenerado (mismo punto en ambos extremos) se descarta: única candidata común →
        //    null aunque no haya obstáculos.
        var same = new[] { new StructurePositionPlanner.AnchorPoint(5.0, 5.0) };
        if (StructurePositionPlanner.SelectNonCrossingAnchorPair(same, same, 5.0, 5.0, true, -2.0, Array.Empty<LayoutSegment>()) != null)
            throw new Exception("Un par degenerado (mismo punto) no debía elegirse.");

        // 5. Cadena VERTICAL: los segmentos se trazan con los ejes intercambiados.
        var va = new[] { new StructurePositionPlanner.AnchorPoint(0.0, 5.0) };  // Pos=Y, Perp=X
        var vb = new[] { new StructurePositionPlanner.AnchorPoint(10.0, 5.0) };
        var vertical = StructurePositionPlanner.SelectNonCrossingAnchorPair(
            va, vb, 0.0, 10.0, horizontalChain: false, lineCoord: -2.0, Array.Empty<LayoutSegment>());
        if (vertical is not StructurePositionPlanner.AnchorPairPlan pv)
            throw new Exception("La cadena vertical debía encontrar par.");
        // La línea de cota vertical corre en x=-2 entre y=0 e y=10.
        if (!pv.Segments.Any(s => Math.Abs(s.Ax - -2.0) < 1e-9 && Math.Abs(s.Bx - -2.0) < 1e-9))
            throw new Exception("La cadena vertical debía dibujar su línea de cota en x=lineCoord.");
    }

    private static void BuildChainTargets_funde_y_anade_envolvente()
    {
        // Piezas en 0–10, 10–30, 30,5–50 (la cara 30 y 30,5 se funden: < 1 cm). Límites que
        // entran: 0, 10, 30, 50 (30,5 se funde con 30). Envolvente 0–50.
        var boundaries = new[] { 0.0, 10.0, 10.0, 30.0, 30.5, 50.0 };
        var targets = StructurePositionPlanner.BuildChainTargets(boundaries, 0.0, 50.0);

        // Tramos encadenados: (0,10),(10,30),(30,50) + envolvente (0,50).
        var expected = new[] { (0.0, 10.0), (10.0, 30.0), (30.0, 50.0), (0.0, 50.0) };
        if (targets.Count != expected.Length)
            throw new Exception($"Se esperaban {expected.Length} tramos, salieron {targets.Count}.");
        for (var i = 0; i < expected.Length; i++)
            if (Math.Abs(targets[i].Pos1 - expected[i].Item1) > 1e-9 || Math.Abs(targets[i].Pos2 - expected[i].Item2) > 1e-9)
                throw new Exception($"Tramo {i}: esperaba {expected[i]}, salió ({targets[i].Pos1},{targets[i].Pos2}).");

        // Una sola posición → sin tramos ni envolvente.
        if (StructurePositionPlanner.BuildChainTargets(new[] { 5.0, 5.2 }, 5.0, 5.2).Count != 0)
            throw new Exception("Una sola posición fundida no debía generar tramos.");
    }

    private static void Distribute_reparte_round_robin_por_punto_medio()
    {
        var targets = new[]
        {
            new StructurePositionPlanner.ChainSpan(30.0, 50.0), // medio 40
            new StructurePositionPlanner.ChainSpan(0.0, 10.0),  // medio 5
            new StructurePositionPlanner.ChainSpan(10.0, 30.0), // medio 20
        };
        var byView = StructurePositionPlanner.Distribute(targets, "Frontal", "Lateral");

        // Ordenados por punto medio (5,20,40) y repartidos alternos: Frontal←5, Lateral←20, Frontal←40.
        if (byView["Frontal"].Count != 2 || byView["Lateral"].Count != 1)
            throw new Exception($"Reparto incorrecto: Frontal={byView["Frontal"].Count}, Lateral={byView["Lateral"].Count}.");
        if (Math.Abs(byView["Frontal"][0].Pos1 - 0.0) > 1e-9 || Math.Abs(byView["Frontal"][1].Pos1 - 30.0) > 1e-9)
            throw new Exception("Frontal debía recibir los tramos de medio 5 y 40.");
        if (Math.Abs(byView["Lateral"][0].Pos1 - 10.0) > 1e-9)
            throw new Exception("Lateral debía recibir el tramo de medio 20.");
    }

    private static void SelectAxisCandidates_filtra_y_ordena()
    {
        // Escala de vista 1. Proyección limpia = unit (1,0) o (0,1); diagonal = (0.7,0.7).
        var clean   = new StructurePositionPlanner.AxisViewProjection("Frontal", 0, 1.0, 0.0, 3, 5, 1.0); // horizontal, pool vertical=3
        var second  = new StructurePositionPlanner.AxisViewProjection("Lateral", 1, 1.0, 0.0, 9, 2, 1.0); // horizontal, pool vertical=9
        var diagonal = new StructurePositionPlanner.AxisViewProjection("Superior", 2, 0.7, 0.7, 8, 8, 1.0); // alineación 0,707 < 0,97
        var camera  = new StructurePositionPlanner.AxisViewProjection("Trasera", 3, 0.01, 0.0, 8, 8, 1.0); // magnitud < 0,5·escala
        var noAnchor = new StructurePositionPlanner.AxisViewProjection("Iso", 4, 1.0, 0.0, 1, 5, 1.0);     // pool vertical=1 < 2

        var chosen = StructurePositionPlanner.SelectAxisCandidates(
            new[] { clean, second, diagonal, camera, noAnchor }, StructurePositionPlanner.AxisAlignmentMinCosine);

        // Solo Frontal y Lateral pasan el filtro; orden por prioridad (Frontal 0 antes que Lateral 1).
        if (chosen.Count != 2) throw new Exception($"Se esperaban 2 candidatas, salieron {chosen.Count}.");
        if (chosen[0].ViewName != "Frontal" || chosen[1].ViewName != "Lateral")
            throw new Exception($"Orden incorrecto: {chosen[0].ViewName}, {chosen[1].ViewName}.");
        if (!chosen[0].HorizontalChain)
            throw new Exception("Con unit (1,0) la cadena debía ser horizontal (anclas verticales).");
        if (chosen[0].PoolCount != 3)
            throw new Exception($"PoolCount de Frontal debía ser 3 (aristas verticales), salió {chosen[0].PoolCount}.");
    }

    private static void TryPlaneAngle_pliega_y_descarta_ortogonales()
    {
        var tol = StructureAnglePlanner.OrthogonalToleranceDeg;

        // 45°: eje a (1,1) → 45°.
        var a45 = StructureAnglePlanner.TryPlaneAngle(1.0, 1.0, tol);
        if (a45 is not double d || Math.Abs(d - 45.0) > 1e-6)
            throw new Exception($"(1,1) debía dar 45°, dio {a45}.");

        // Plegado a [0,90]: componentes negativas dan el mismo ángulo agudo.
        var aNeg = StructureAnglePlanner.TryPlaneAngle(-1.0, 1.0, tol);
        if (aNeg is not double dn || Math.Abs(dn - 45.0) > 1e-6)
            throw new Exception($"(-1,1) debía plegar a 45°, dio {aNeg}.");

        // Ortogonales → null (0° y 90°).
        if (StructureAnglePlanner.TryPlaneAngle(1.0, 0.0, tol) != null) throw new Exception("0° debía descartarse.");
        if (StructureAnglePlanner.TryPlaneAngle(0.0, 1.0, tol) != null) throw new Exception("90° debía descartarse.");

        // Eje que apenas vive en el plano (magnitud < 0,5) → null.
        if (StructureAnglePlanner.TryPlaneAngle(0.2, 0.2, tol) != null)
            throw new Exception("Un eje casi ausente del plano no debía dar ángulo.");
    }

    private static void ComputeAngularTextPoint_usa_vertice_y_bisectriz()
    {
        // Arista horizontal (0,0)->(10,0) y arista inclinada 45° (0,0)->(7,7) comparten vértice (0,0).
        var horizontal = new StructureAnglePlanner.Segment(0, 0, 10, 0, 5, 0);
        var slanted    = new StructureAnglePlanner.Segment(0, 0, 7, 7, 3.5, 3.5);

        var (x, y, info) = StructureAnglePlanner.ComputeAngularTextPoint(slanted, horizontal);

        // Vértice (0,0); bisectriz del sector (hacia los puntos medios) apunta arriba-derecha →
        // texto con x>0, y>0, sobre la línea a 22,5° del eje X (bisectriz de 0° y 45°).
        if (x <= 0 || y <= 0)
            throw new Exception($"El texto debía caer en el sector arriba-derecha; salió ({x:F2},{y:F2}).");
        var angleDeg = Math.Atan2(y, x) * 180.0 / Math.PI;
        if (Math.Abs(angleDeg - 22.5) > 1.0)
            throw new Exception($"El texto debía ir sobre la bisectriz (~22,5°); salió a {angleDeg:F1}°.");
        if (!info.Contains("vértice"))
            throw new Exception($"El info debía describir el vértice; fue '{info}'.");

        // Aristas paralelas → sin vértice, punto medio entre ambas.
        var parallelA = new StructureAnglePlanner.Segment(0, 0, 10, 0, 5, 0);
        var parallelB = new StructureAnglePlanner.Segment(0, 4, 10, 4, 5, 4);
        var (px, py, pInfo) = StructureAnglePlanner.ComputeAngularTextPoint(parallelA, parallelB);
        if (Math.Abs(px - 5.0) > 1e-9 || Math.Abs(py - 2.0) > 1e-9 || !pInfo.Contains("paralelas"))
            throw new Exception($"Aristas paralelas debían dar el punto medio (5,2); salió ({px},{py}).");
    }
}
