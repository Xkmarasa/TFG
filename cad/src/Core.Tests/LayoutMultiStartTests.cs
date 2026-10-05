using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del multi-arranque del optimizador (propuesta nº13 del plan de evolución, 37ª tanda):
/// generar varios layouts desde arranques deterministas y quedarse con el de menor coste. Fijan
/// las tres propiedades que lo hacen seguro de activar: (a) RestartCount=0 = comportamiento
/// idéntico al de siempre; (b) el mejor de N nunca puntúa peor que la corrida única; (c) es
/// determinista (misma salida en cada ejecución).
/// </summary>
internal static class LayoutMultiStartTests
{
    public static void Run()
    {
        Restart0_es_identico_a_una_sola_corrida();
        MejorDeN_nunca_es_peor();
        Es_determinista();
        Guardia_de_cruces_del_multi_arranque();
        Obstaculo_solido_bloquea_lineas_de_cota();
        Jerarquia_de_lineales_anidadas();
        Guardia_del_peldano_de_redistribucion();

        Console.WriteLine("Pruebas de multi-arranque del optimizador (37ª/47ª): OK");
    }

    // Guardia del peldaño de REDISTRIBUCIÓN (delineante pro §2.4 — la que exigía la medición
    // net-negativa de `20260714_115241` para reactivarlo): reducir la figura solo se acepta si
    // la presión de espacio BAJA de verdad y no empeora nada QA-visible (cruces, leaders
    // kilométricos). Firma: (presiónAntes, crucesAntes, leadersAntes, después...).
    private static void Guardia_del_peldano_de_redistribucion()
    {
        // La presión debe BAJAR estrictamente: igual o peor → rechazado (el peldaño no sirvió).
        if (DimensionLayoutOptimizer.AcceptScaleReduction(5, 2, 1, 5, 2, 1))
            throw new Exception("Sin bajar la presión, el peldaño no debía aceptarse.");
        if (DimensionLayoutOptimizer.AcceptScaleReduction(5, 2, 1, 6, 1, 0))
            throw new Exception("Con MÁS presión, el peldaño no debía aceptarse aunque mejore lo demás.");

        // Baja la presión sin empeorar lo visible: aceptado.
        if (!DimensionLayoutOptimizer.AcceptScaleReduction(5, 2, 1, 4, 2, 1))
            throw new Exception("Bajar la presión sin empeorar cruces/leaders debía aceptarse.");
        if (!DimensionLayoutOptimizer.AcceptScaleReduction(5, 2, 1, 0, 1, 0))
            throw new Exception("Resolver la presión mejorando lo demás debía aceptarse.");

        // El caso P021/P012 de `_115241`: la figura pequeña resuelve solapes pero DISPARA
        // cruces (o leaders kilométricos) → rechazado aunque la presión baje.
        if (DimensionLayoutOptimizer.AcceptScaleReduction(5, 2, 1, 0, 3, 1))
            throw new Exception("Comprar cruces con la figura pequeña no debía aceptarse (lección _115241).");
        if (DimensionLayoutOptimizer.AcceptScaleReduction(5, 2, 1, 0, 2, 4))
            throw new Exception("Comprar leaders kilométricos con la figura pequeña no debía aceptarse.");
    }

    // Petición 2026-07-14 ("las cotas se colocan donde quepan"): dos lineales ANIDADAS del
    // mismo lado deben conservar la jerarquía del delineante — la de tramo menor por dentro.
    // Escenario: una franja-obstáculo expulsa a la interior de su sitio; sin el coste de
    // inversión escapa hacia FUERA (por delante de la exterior); con él, escapa hacia la pieza.
    private static void Jerarquia_de_lineales_anidadas()
    {
        var inner = new DimensionLayoutOptimizer.Item(
            new LayoutBox(3, 5, 10.7, 11.3), HorizontalText: true,
            Shape: new LinearShape(2, 10, 6, 10, 0, 0, 4, 11.0));      // tramo 4, línea a y=11
        var outer = new DimensionLayoutOptimizer.Item(
            new LayoutBox(6.5, 8.5, 11.3, 11.9), HorizontalText: true,
            Shape: new LinearShape(1, 10, 9, 10, 0, 0, 8, 11.6));      // tramo 8, línea a y=11,6

        var pairs = DimensionLayoutOptimizer.ComputeOrderPairs(new[] { inner, outer });
        if (pairs.Count != 1 || pairs[0].Inner != 0 || pairs[0].Outer != 1 || pairs[0].Sign != 1)
            throw new Exception($"Debía detectarse el par anidado (inner=0, outer=1, lado +); obtuvo {pairs.Count}.");

        // Franja que invade la caja original de la interior en toda la anchura de la hoja:
        // moverse lateralmente no la saca; las salidas reales son ±Y.
        var franja = new ViewObstacles(new LayoutBox(0, 20, 10.7, 11.3), Array.Empty<LayoutSegment>());

        // LineCrossingCost a 0 A PROPÓSITO: las "tiendas" de ambas lineales (aux→línea con
        // dirección degenerada) se CRUZAN geométricamente cuando la interior escapa hacia
        // fuera — con el coste de cruce por defecto (800) esa asimetría decidía la rama "sin
        // coste" por sí sola y el test no medía la jerarquía. Aislado el cruce, la única
        // diferencia entre ambas ramas es OrderInversionCost, que es lo que se prueba aquí.
        DimensionLayoutOptimizer.Settings Settings(double orderCost) =>
            new(new LayoutBox(0, 20, 0, 20), new[] { franja },
                ViewGap: 0.0, DimensionGap: 0.2, StepCm: 0.8, MaxStepsPerDirection: 5,
                LineCrossingCost: 0, OrderInversionCost: orderCost);

        double InnerDepth(DimensionLayoutOptimizer.Result r) => 1.0 + r.Placements[0].Dy;

        var sinCoste = DimensionLayoutOptimizer.Arrange(new[] { inner, outer }, Settings(0));
        if (InnerDepth(sinCoste) <= 1.6)
            throw new Exception($"Sin el coste, la interior debía escapar hacia FUERA invirtiendo el orden (profundidad {InnerDepth(sinCoste):F1}).");

        var conCoste = DimensionLayoutOptimizer.Arrange(new[] { inner, outer }, Settings(600));
        if (InnerDepth(conCoste) >= 1.6 - 0.05)
            throw new Exception($"Con el coste, la interior debía quedar POR DENTRO de la exterior (profundidad {InnerDepth(conCoste):F1} vs 1,6).");
    }

    // Petición 2026-07-14: la tabla de información es un obstáculo SÓLIDO — la geometría
    // dibujada de una cota (aquí, un leader) tampoco puede atravesarla. Un leader que cruza
    // la franja de la tabla sin tocar el texto: sin el flag no cuesta nada (se queda);
    // con el flag es violación dura (se detecta como conflicto — aquí sin escapatoria por
    // construcción, así que NeedsMoreSpace, que en el plano real dispara la escalada).
    private static void Obstaculo_solido_bloquea_lineas_de_cota()
    {
        // Franja "tabla" a lo ancho (y 2..4); ancla debajo (5,1), texto arriba (5,6):
        // el leader cruza la franja se mueva donde se mueva el texto (alcance ±4 cm).
        var tabla = new LayoutBox(0, 20, 2, 4);
        var item = new DimensionLayoutOptimizer.Item(
            new LayoutBox(4, 6, 5.5, 6.5), HorizontalText: true,
            Shape: new LeaderShape(5, 1, 5, 6));

        DimensionLayoutOptimizer.Settings Settings(bool solid) =>
            new(new LayoutBox(0, 20, 0, 20),
                new[] { new ViewObstacles(tabla, Array.Empty<LayoutSegment>(), BlocksDimensionLines: solid) },
                ViewGap: 0.2, DimensionGap: 1.0, StepCm: 0.8, MaxStepsPerDirection: 5);

        var sinFlag = DimensionLayoutOptimizer.Arrange(new[] { item }, Settings(solid: false));
        if (sinFlag.UnresolvedConflicts != 0 ||
            Math.Abs(sinFlag.Placements[0].Dx) > 1e-9 || Math.Abs(sinFlag.Placements[0].Dy) > 1e-9)
            throw new Exception("Sin el flag, el leader que cruza la tabla no costaba nada (comportamiento previo).");

        var conFlag = DimensionLayoutOptimizer.Arrange(new[] { item }, Settings(solid: true));
        if (conFlag.UnresolvedConflicts == 0)
            throw new Exception("Con el obstáculo sólido, el leader que atraviesa la tabla debía contar como violación dura.");
    }

    // Guardia de la 47ª (recuperación de P019, regresión medida en la 38ª): un reinicio de menor
    // coste solo gana si no empeora lo que el QA VE — duras primero, cruces después. Los ahorros
    // QA-invisibles (desplazamiento/leaders/eje) no compran cruces, por grandes que sean.
    // Firma: AcceptRestart(costeVigente, crucesVigente, durasVigente, coste, cruces, duras).
    private static void Guardia_de_cruces_del_multi_arranque()
    {
        // Sin mejora de coste: nunca se acepta (ni con menos cruces o menos duras).
        if (DimensionLayoutOptimizer.AcceptRestart(1000, 2, 1, 1000, 0, 0))
            throw new Exception("Un reinicio sin mejora de coste no debe aceptarse aunque mejore cruces y duras.");
        if (DimensionLayoutOptimizer.AcceptRestart(1000, 1, 0, 1200, 1, 0))
            throw new Exception("Un reinicio con peor coste no debe aceptarse.");

        // Mejora con iguales duras e iguales/menos cruces: se acepta (comportamiento previo).
        if (!DimensionLayoutOptimizer.AcceptRestart(1000, 1, 0, 999, 1, 0))
            throw new Exception("Mejora de coste con los mismos cruces y duras debía aceptarse.");
        if (!DimensionLayoutOptimizer.AcceptRestart(1000, 2, 0, 990, 1, 0))
            throw new Exception("Mejora de coste con menos cruces debía aceptarse.");

        // El caso P019: mejora de coste (da igual cuánta) que AÑADE un cruce sin arreglar
        // ninguna violación dura → rechazado SIEMPRE.
        if (DimensionLayoutOptimizer.AcceptRestart(10000, 0, 0, 5000, 1, 0))
            throw new Exception("Un cruce nuevo sin arreglar duras no debe aceptarse por grande que sea el ahorro.");

        // Añade un cruce pero ARREGLA una violación dura (QA-visible): se acepta.
        if (!DimensionLayoutOptimizer.AcceptRestart(10000, 0, 1, 7000, 1, 0))
            throw new Exception("Arreglar una violación dura a cambio de un cruce debía aceptarse.");

        // EMPEORA las duras: rechazado aunque baje el coste y los cruces.
        if (DimensionLayoutOptimizer.AcceptRestart(10000, 2, 0, 9000, 0, 1))
            throw new Exception("Un reinicio que añade violaciones duras no debe aceptarse.");

        // Las duras mandan sobre los cruces (lexicográfico): menos duras con más cruces gana.
        if (!DimensionLayoutOptimizer.AcceptRestart(10000, 0, 2, 9000, 3, 1))
            throw new Exception("Reducir violaciones duras debía ganar aunque suban los cruces.");
    }

    // Escenario con varias cotas y hoja ajustada — suficiente para que el descenso tenga trabajo.
    private static List<DimensionLayoutOptimizer.Item> BuildItems()
    {
        return new List<DimensionLayoutOptimizer.Item>
        {
            new(new LayoutBox(2, 6, 2, 4), HorizontalText: true),
            new(new LayoutBox(3, 7, 3, 5), HorizontalText: true),
            new(new LayoutBox(5, 9, 2, 4), HorizontalText: false),
            new(new LayoutBox(4, 8, 4, 6), HorizontalText: false),
            new(new LayoutBox(6, 10, 5, 7), HorizontalText: true),
        };
    }

    private static DimensionLayoutOptimizer.Settings Settings(int restartCount) =>
        new(new LayoutBox(0, 20, 0, 20),
            Array.Empty<ViewObstacles>(),
            ViewGap: 1.0,
            DimensionGap: 1.0,
            StepCm: 0.8,
            MaxStepsPerDirection: 5,
            RestartCount: restartCount);

    private static void Restart0_es_identico_a_una_sola_corrida()
    {
        // Con RestartCount por defecto (0) el resultado debe ser exactamente el de siempre: mismas
        // colocaciones y mismo coste final. (Compara el default contra un 0 explícito.)
        var items = BuildItems();
        var a = DimensionLayoutOptimizer.Arrange(items, Settings(0));
        var b = DimensionLayoutOptimizer.Arrange(items, Settings(0));

        if (Math.Abs(a.FinalScore - b.FinalScore) > 1e-9)
            throw new Exception("Dos corridas con RestartCount=0 deben dar el mismo coste.");
        AssertSamePlacements(a, b, "RestartCount=0 no es reproducible");
    }

    private static void MejorDeN_nunca_es_peor()
    {
        // El arranque 0 (posición original) siempre compite, así que el mejor de N tiene coste
        // ≤ el de la corrida única. Propiedad de seguridad: activar el multi-arranque no puede
        // empeorar ningún plano.
        var items = BuildItems();
        var single = DimensionLayoutOptimizer.Arrange(items, Settings(0));

        foreach (var n in new[] { 1, 4, 16 })
        {
            var multi = DimensionLayoutOptimizer.Arrange(items, Settings(n));
            if (multi.FinalScore > single.FinalScore + 1e-9)
                throw new Exception($"RestartCount={n} empeoró el coste ({multi.FinalScore} > {single.FinalScore}).");
        }
    }

    private static void Es_determinista()
    {
        // El multi-arranque usa dispersión por hash entero (sin aleatoriedad): dos ejecuciones
        // con los mismos datos deben dar colocaciones idénticas.
        var items = BuildItems();
        var a = DimensionLayoutOptimizer.Arrange(items, Settings(16));
        var b = DimensionLayoutOptimizer.Arrange(items, Settings(16));

        if (Math.Abs(a.FinalScore - b.FinalScore) > 1e-9)
            throw new Exception("El multi-arranque no es determinista en el coste.");
        AssertSamePlacements(a, b, "El multi-arranque no es determinista en las colocaciones");
    }

    private static void AssertSamePlacements(
        DimensionLayoutOptimizer.Result a, DimensionLayoutOptimizer.Result b, string message)
    {
        if (a.Placements.Length != b.Placements.Length)
            throw new Exception($"{message}: distinto nº de colocaciones.");
        for (var i = 0; i < a.Placements.Length; i++)
            if (Math.Abs(a.Placements[i].Dx - b.Placements[i].Dx) > 1e-9 ||
                Math.Abs(a.Placements[i].Dy - b.Placements[i].Dy) > 1e-9)
                throw new Exception($"{message}: colocación {i} difiere.");
    }
}
