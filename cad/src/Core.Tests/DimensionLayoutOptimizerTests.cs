using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

internal static class DimensionLayoutOptimizerTests
{
    public static void Run()
    {
        RunNeedsMoreSpaceCase();
        RunLinearShapeCase();
        RunAngularShapeCase();
        RunSegmentBoxIntersectionCase();
        RunViewObstaclesCase();
        RunLineCrossingCase();
        RunEmptyViewSpaceCase();
        RunComfortDepthCase();
        RunResultVisibleMetricsCase();
        RunLocalPressureCases();
        RunGeometryInsideSheetCases();
    }

    // 93ª (petición del usuario: «las cotas y radios que queden todos dentro del margen de la
    // hoja»). Hasta ahora «fuera de hoja» miraba SOLO la caja del TEXTO: el leader de un radio
    // podía cruzar el borde con el texto dentro y no costaba nada. Con el coste de geometría
    // activo es violación DURA; con 0 (default) el comportamiento es el previo EXACTO.
    private static void RunGeometryInsideSheetCases()
    {
        // Primitiva pura: extremos dentro/fuera y cuánto se desborda.
        var hoja = new LayoutBox(0, 20, 0, 20);
        var dentro = new[] { new LayoutSegment(2, 2, 18, 18) };
        var fuera = new[] { new LayoutSegment(18, 18, 23.5, 18) };
        if (!SheetGeometry.SegmentsInside(dentro, hoja))
            throw new Exception("Un segmento con ambos extremos dentro está dentro (hoja convexa).");
        if (SheetGeometry.SegmentsInside(fuera, hoja))
            throw new Exception("Un segmento que sale del borde NO está dentro.");
        if (Math.Abs(SheetGeometry.OutsideOvershootCm(fuera, hoja) - 3.5) > 1e-9)
            throw new Exception("El desbordamiento debía ser 3,5 cm (el punto más salido).");
        if (SheetGeometry.OutsideOvershootCm(dentro, hoja) != 0)
            throw new Exception("Lo que cabe entero no desborda nada.");

        // Un RADIO cuyo texto cabe pero cuyo leader se sale por la derecha: el texto está en
        // 17,5-19,5 (dentro de la hoja de 20) y el leader apunta al ancla en x=25 (fuera).
        var radio = new DimensionLayoutOptimizer.Item(
            new LayoutBox(17.5, 19.5, 9.5, 10.5), HorizontalText: true,
            Shape: new LeaderShape(AnchorX: 25, AnchorY: 10, TextX: 18.5, TextY: 10));

        DimensionLayoutOptimizer.Settings Settings(double geomCost) =>
            new(hoja, Array.Empty<ViewObstacles>(),
                ViewGap: 1.0, DimensionGap: 1.0, StepCm: 0.8, MaxStepsPerDirection: 6,
                GeometryOutOfSheetCost: geomCost);

        // OFF (default): nadie mira la geometría → la cota no se mueve, como hasta hoy.
        var apagado = DimensionLayoutOptimizer.Arrange(new[] { radio }, Settings(0));
        if (Math.Abs(apagado.Placements[0].Dx) > 1e-9 || Math.Abs(apagado.Placements[0].Dy) > 1e-9)
            throw new Exception("Con el coste de geometría a 0 el comportamiento debe ser el previo EXACTO.");
        if (apagado.UnresolvedConflicts != 0)
            throw new Exception("Con el coste a 0, salirse de la hoja con la geometría no es conflicto.");

        // ON: el ancla está fuera de la hoja y ninguna posición del texto lo arregla — lo que
        // importa es que quede DECLARADO como violación dura (es la señal que dispara la
        // escalada de hoja), no que el optimizador haga magia con una cota imposible.
        var encendido = DimensionLayoutOptimizer.Arrange(new[] { radio }, Settings(10000));
        if (encendido.UnresolvedConflicts == 0)
            throw new Exception("Con el coste activo, la geometría fuera de hoja debe contar como conflicto duro.");
    }

    // Presión LOCAL (plan "planificación visual" 2026-07-20): dos textos SIN solape (separados
    // más que DimensionGap) pero dentro del radio de vecindad se reparten hacia el papel libre
    // cuando la presión está activa; con el coste a 0 (default) no se mueven — comportamiento
    // previo exacto. La presión nunca crea violaciones duras (es coste blando).
    private static void RunLocalPressureCases()
    {
        // Dos textos a 2 cm de separación (DimensionGap 1 → sin solape) en una hoja holgada;
        // radio de vecindad 6 cm → pagan presión salvo que se alejen.
        var a = new DimensionLayoutOptimizer.Item(new LayoutBox(8, 10, 9.7, 10.3), HorizontalText: true);
        var b = new DimensionLayoutOptimizer.Item(new LayoutBox(12, 14, 9.7, 10.3), HorizontalText: true);

        DimensionLayoutOptimizer.Settings Settings(double pressureCost) =>
            new(new LayoutBox(0, 40, 0, 40), Array.Empty<ViewObstacles>(),
                ViewGap: 1.0, DimensionGap: 1.0, StepCm: 0.8, MaxStepsPerDirection: 6,
                LocalPressureRadiusCm: 6.0, LocalPressureCost: pressureCost);

        var apagada = DimensionLayoutOptimizer.Arrange(new[] { a, b }, Settings(0));
        if (Math.Abs(apagada.Placements[0].Dx) > 1e-9 || Math.Abs(apagada.Placements[0].Dy) > 1e-9 ||
            Math.Abs(apagada.Placements[1].Dx) > 1e-9 || Math.Abs(apagada.Placements[1].Dy) > 1e-9)
            throw new Exception("Con la presión a 0, dos textos sin conflicto no debían moverse.");

        // Presión 200 frente a desplazamiento 12/cm: alejarse sale a cuenta hasta salir del
        // radio (o hasta que el desplazamiento acumulado iguale el alivio).
        var activa = DimensionLayoutOptimizer.Arrange(new[] { a, b }, Settings(200));

        static double Gap(LayoutBox x, LayoutBox y)
        {
            var gx = Math.Max(0.0, Math.Max(y.MinX - x.MaxX, x.MinX - y.MaxX));
            var gy = Math.Max(0.0, Math.Max(y.MinY - x.MaxY, x.MinY - y.MaxY));
            return Math.Sqrt(gx * gx + gy * gy);
        }

        var gapInicial = Gap(a.Box, b.Box);
        var gapFinal = Gap(
            a.Box.Translate(activa.Placements[0].Dx, activa.Placements[0].Dy),
            b.Box.Translate(activa.Placements[1].Dx, activa.Placements[1].Dy));
        if (gapFinal <= gapInicial + 1e-9)
            throw new Exception($"Con presión 200, los textos debían repartirse (gap {gapInicial:F1} → {gapFinal:F1}).");

        if (activa.UnresolvedConflicts != 0)
            throw new Exception("La presión es coste blando: no debía generar violaciones duras.");
        if (activa.FinalScore > activa.InitialScore + 1e-9)
            throw new Exception("El descenso con presión debía ser monótono (coste final ≤ inicial).");
    }

    // Profundidad de CONFORT (delineante pro §2.2): una lineal SIN conflictos cuya línea vive
    // lejos de sus anclajes se acerca a la pieza cuando el coste de confort supera al de
    // desplazamiento; con el coste a 0 (default) no se mueve — comportamiento previo exacto.
    private static void RunComfortDepthCase()
    {
        // Anclajes en y=10, línea de cota en y=16 (profundidad +6, umbral 3): la caja del texto
        // acompaña a la línea. Hoja holgada, sin obstáculos ni otras cotas.
        var item = new DimensionLayoutOptimizer.Item(
            new LayoutBox(3, 5, 15.7, 16.3), HorizontalText: true,
            Shape: new LinearShape(2, 10, 6, 10, 0, 0, 4, 16.0));

        DimensionLayoutOptimizer.Settings Settings(double comfortCost) =>
            new(new LayoutBox(0, 20, 0, 20), Array.Empty<ViewObstacles>(),
                ViewGap: 1.0, DimensionGap: 1.0, StepCm: 0.8, MaxStepsPerDirection: 5,
                ComfortDepthCm: 3.0, ComfortDepthCostPerCm: comfortCost);

        var sinConfort = DimensionLayoutOptimizer.Arrange(new[] { item }, Settings(0));
        if (Math.Abs(sinConfort.Placements[0].Dy) > 1e-9)
            throw new Exception("Con el confort a 0, una cota sin conflictos no debía moverse.");

        // Coste de confort > desplazamiento (30 > 12/cm): acercarse a la pieza sale a cuenta.
        var conConfort = DimensionLayoutOptimizer.Arrange(new[] { item }, Settings(30));
        if (conConfort.Placements[0].Dy >= -1.0)
            throw new Exception($"Con confort 30/cm, la línea a +6 debía acercarse a la pieza (dy {conConfort.Placements[0].Dy:F1}).");
    }

    // Métricas QA-visibles del Result (delineante pro §2.4): cruces de línea y leaders largos
    // de la disposición FINAL — lo que consumen las guardias del peldaño de redistribución.
    private static void RunResultVisibleMetricsCase()
    {
        // Dos leaders que se cruzan en (5,5); MaxStepsPerDirection=0 → solo la posición
        // original, el cruce no puede deshacerse. El leader A mide ~14 cm (>10, "kilométrico");
        // el B ~14 cm también → 2 leaders largos, 1 cruce.
        var a = new DimensionLayoutOptimizer.Item(
            new LayoutBox(9, 11, 9, 11), HorizontalText: true, Shape: new LeaderShape(0, 0, 10, 10));
        var b = new DimensionLayoutOptimizer.Item(
            new LayoutBox(-1, 1, 9, 11), HorizontalText: true, Shape: new LeaderShape(10, 0, 0, 10));

        var settings = new DimensionLayoutOptimizer.Settings(
            new LayoutBox(-2, 20, -2, 20), Array.Empty<ViewObstacles>(),
            ViewGap: 1.0, DimensionGap: 1.0, StepCm: 0.8, MaxStepsPerDirection: 0,
            LeaderLengthLowCost: 0, LeaderLengthMediumCost: 0, LeaderLengthHighCost: 0);

        var result = DimensionLayoutOptimizer.Arrange(new[] { a, b }, settings);

        if (result.LineCrossings != 1)
            throw new Exception($"Se esperaba 1 cruce visible, hay {result.LineCrossings}.");
        if (result.LongLeaders != 2)
            throw new Exception($"Se esperaban 2 leaders largos (>10 cm), hay {result.LongLeaders}.");
        if (result.SpacePressure != result.UnresolvedConflicts + result.ExhaustedCandidates)
            throw new Exception("SpacePressure debía ser duras + agotadas.");
    }

    // Dos textos idénticos en una hoja minúscula: imposible separarlos — la señal de escalada
    // de hoja debe dispararse.
    private static void RunNeedsMoreSpaceCase()
    {
        var settings = new DimensionLayoutOptimizer.Settings(
            new LayoutBox(0, 10, 0, 10),
            Array.Empty<ViewObstacles>(),
            ViewGap: 1.0,
            DimensionGap: 2.0,
            StepCm: 0.8,
            MaxStepsPerDirection: 4);

        var items = new List<DimensionLayoutOptimizer.Item>
        {
            new(new LayoutBox(0, 5, 0, 5), HorizontalText: true),
            new(new LayoutBox(0, 5, 0, 5), HorizontalText: true),
        };

        var result = DimensionLayoutOptimizer.Arrange(items, settings);

        if (!result.NeedsMoreSpace)
            throw new Exception("Se esperaba que la disposición exigiera más espacio.");
    }

    // La forma de una cota lineal en reposo reproduce la línea de cota real y, al mover el
    // texto perpendicular a ella, la línea la sigue (cambia de fila) con las auxiliares
    // extendidas desde los anclajes fijos.
    private static void RunLinearShapeCase()
    {
        // Anclajes en y=10, línea de cota real en y=15 (dirección horizontal).
        var shape = new LinearShape(5, 10, 20, 10, 1, 0, 12.5, 15);

        var atRest = shape.SegmentsAt(0, 0);
        if (atRest.Length != 3)
            throw new Exception($"La forma lineal debía tener 3 segmentos (2 auxiliares + línea), tiene {atRest.Length}.");
        if (!atRest.Any(s => Near(s.Ay, 15) && Near(s.By, 15) && Near(Math.Abs(s.Bx - s.Ax), 15)))
            throw new Exception("En reposo la línea de cota debía ir de x=5 a x=20 en y=15.");
        if (!atRest.Any(s => Near(s.Ax, 5) && Near(s.Bx, 5)))
            throw new Exception("Falta la línea auxiliar del anclaje (5,10).");

        var moved = shape.SegmentsAt(0, 3);
        if (!moved.Any(s => Near(s.Ay, 18) && Near(s.By, 18)))
            throw new Exception("Al subir el texto 3 cm la línea de cota debía quedar en y=18.");
        if (!moved.Any(s => Near(s.Ax, 5) && Near(s.Ay, 10) && Near(s.By, 18)))
            throw new Exception("La auxiliar debía seguir saliendo del anclaje fijo (5,10) hasta la línea nueva.");

        // Mover a lo largo de la línea no la cambia.
        var slid = shape.SegmentsAt(4, 0);
        if (!slid.Any(s => Near(s.Ay, 15) && Near(s.By, 15) && Near(Math.Abs(s.Bx - s.Ax), 15)))
            throw new Exception("Deslizar el texto a lo largo de la línea no debía cambiarla.");
    }

    // El arco de una angular crece al alejar el texto del vértice y su polilínea queda al radio
    // exacto texto↔vértice.
    private static void RunAngularShapeCase()
    {
        var shape = new AngularShape(CenterX: 0, CenterY: 0, StartAngle: 0, SweepAngle: Math.PI / 2, TextX: 3, TextY: 0);

        var atRest = shape.SegmentsAt(0, 0);
        if (atRest.Length == 0) throw new Exception("El arco angular no generó segmentos.");
        if (!Near(Math.Sqrt(atRest[0].Ax * atRest[0].Ax + atRest[0].Ay * atRest[0].Ay), 3))
            throw new Exception("En reposo el arco debía tener radio 3 (distancia texto-vértice).");

        var moved = shape.SegmentsAt(2, 0); // texto a (5,0) → radio 5
        if (!Near(Math.Sqrt(moved[0].Ax * moved[0].Ax + moved[0].Ay * moved[0].Ay), 5))
            throw new Exception("Al alejar el texto el arco debía crecer a radio 5.");
    }

    private static void RunSegmentBoxIntersectionCase()
    {
        var box = new LayoutBox(0, 10, 0, 10);

        if (!SheetGeometry.SegmentIntersectsBox(new LayoutSegment(-5, 5, 15, 5), box))
            throw new Exception("Un segmento que atraviesa la caja debía intersectar.");
        if (!SheetGeometry.SegmentIntersectsBox(new LayoutSegment(2, 2, 4, 4), box))
            throw new Exception("Un segmento interior debía intersectar.");
        if (SheetGeometry.SegmentIntersectsBox(new LayoutSegment(-5, 12, 15, 12), box))
            throw new Exception("Un segmento por encima de la caja no debía intersectar.");
        if (SheetGeometry.SegmentIntersectsBox(new LayoutSegment(11, 0, 11, 10), box))
            throw new Exception("Un segmento a la derecha de la caja no debía intersectar.");
    }

    private static void RunViewObstaclesCase()
    {
        // Vista 0..20 × 0..20 cuya única geometría es una diagonal en el cuadrante inferior.
        var view = new ViewObstacles(
            new LayoutBox(0, 20, 0, 20),
            new[] { new LayoutSegment(1, 1, 9, 9) });

        if (view.Invades(new LayoutBox(12, 18, 12, 18), gap: 0))
            throw new Exception("Un texto en la esquina VACÍA de la vista no debía contar como invasión.");
        if (!view.Invades(new LayoutBox(4, 6, 4, 6), gap: 0))
            throw new Exception("Un texto sobre la diagonal dibujada debía contar como invasión.");

        var opaque = new ViewObstacles(new LayoutBox(0, 20, 0, 20), Array.Empty<LayoutSegment>());
        if (!opaque.Invades(new LayoutBox(12, 18, 12, 18), gap: 0))
            throw new Exception("Sin curvas legibles, el bbox entero debía seguir contando (fallback).");
    }

    // Un leader radial cruza la línea de cota REAL de una lineal (no su cuerda de anclajes):
    // el optimizador debe deshacer el cruce moviendo alguna de las dos.
    private static void RunLineCrossingCase()
    {
        var settings = new DimensionLayoutOptimizer.Settings(
            new LayoutBox(0, 40, 0, 40),
            Array.Empty<ViewObstacles>(),
            ViewGap: 1.0,
            DimensionGap: 2.0,
            StepCm: 0.8,
            MaxStepsPerDirection: 12);

        var leaderShape = new LeaderShape(AnchorX: 12, AnchorY: 10, TextX: 12, TextY: 21);
        var linearShape = new LinearShape(5, 10, 20, 10, 1, 0, 12.5, 15); // línea de cota en y=15

        var items = new List<DimensionLayoutOptimizer.Item>
        {
            // Leader vertical: anclaje (12,10) → texto (12,21). Cruza la línea de cota en y=15.
            new(new LayoutBox(10, 14, 20, 22), HorizontalText: true, Shape: leaderShape),
            // Cota lineal cuyo texto está sobre su línea, lejos del leader (sin solape de cajas).
            new(new LayoutBox(16.5, 19.5, 14.2, 15.8), HorizontalText: true, DirX: 0, DirY: 1, Shape: linearShape),
        };

        var result = DimensionLayoutOptimizer.Arrange(items, settings);

        if (result.FinalScore >= result.InitialScore)
            throw new Exception("El coste de cruce de líneas no mejoró: el optimizador no movió ninguna cota.");

        var finalLeader = leaderShape.SegmentsAt(result.Placements[0].Dx, result.Placements[0].Dy);
        var finalLinear = linearShape.SegmentsAt(result.Placements[1].Dx, result.Placements[1].Dy);
        foreach (var a in finalLeader)
        foreach (var b in finalLinear)
        {
            if (SheetGeometry.SegmentsCross(a, b))
                throw new Exception("Tras optimizar, el leader y la cota lineal seguían cruzándose.");
        }
    }

    // Un texto dentro del bbox de una vista pero sobre espacio VACÍO no debe pagar coste de
    // invasión ni moverse — es delineación válida (la mejora de los obstáculos por curvas).
    private static void RunEmptyViewSpaceCase()
    {
        var view = new ViewObstacles(
            new LayoutBox(0, 20, 0, 20),
            new[] { new LayoutSegment(1, 1, 9, 1), new LayoutSegment(9, 1, 9, 9), new LayoutSegment(9, 9, 1, 9), new LayoutSegment(1, 9, 1, 1) });

        var settings = new DimensionLayoutOptimizer.Settings(
            new LayoutBox(0, 40, 0, 40),
            new[] { view },
            ViewGap: 1.0,
            DimensionGap: 2.0,
            StepCm: 0.8,
            MaxStepsPerDirection: 8);

        var items = new List<DimensionLayoutOptimizer.Item>
        {
            // Texto en la zona vacía de la vista (fuera del cuadrado dibujado 1..9).
            new(new LayoutBox(13, 17, 13, 17), HorizontalText: true),
        };

        var result = DimensionLayoutOptimizer.Arrange(items, settings);

        if (result.Placements[0].Dx != 0 || result.Placements[0].Dy != 0)
            throw new Exception("Un texto sobre espacio vacío de la vista no debía moverse.");
        if (result.UnresolvedConflicts != 0)
            throw new Exception("Un texto sobre espacio vacío de la vista no debía contar como conflicto.");
    }

    private static bool Near(double a, double b) => Math.Abs(a - b) < 1e-6;
}
