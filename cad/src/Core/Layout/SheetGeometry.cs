namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Segmento recto en espacio de hoja. Es la pieza básica con la que se aproxima todo lo que una
/// cota dibuja además de su texto (línea de cota, líneas auxiliares, leader, arco discretizado)
/// y también las curvas visibles de cada vista — ver <see cref="DimensionShape"/> y
/// <see cref="ViewObstacles"/>.
/// </summary>
public readonly record struct LayoutSegment(double Ax, double Ay, double Bx, double By);

/// <summary>
/// Primitivas geométricas 2D puras compartidas por el optimizador de layout y (a través de las
/// mismas <see cref="DimensionShape"/>) por el analizador de calidad — un único criterio de
/// "estas dos cosas se tocan/cruzan" para ambos, sin ninguna dependencia COM.
/// </summary>
public static class SheetGeometry
{
    /// <summary>
    /// 93ª — ¿la GEOMETRÍA DIBUJADA de una cota cabe entera en la hoja? Hasta ahora tanto el
    /// optimizador como el QA comprobaban «fuera de hoja» mirando SOLO la caja del TEXTO: un
    /// radio podía llevar su leader —o una lineal su línea de cota— fuera del borde útil sin
    /// coste ni incidencia, que es justo lo que se veía en los planos.
    /// <para>Los segmentos son rectos y la hoja es convexa, así que basta con que los EXTREMOS
    /// estén dentro; los arcos ya llegan poligonizados (<see cref="ArcMaxStepRad"/>).</para>
    /// </summary>
    public static bool SegmentsInside(IReadOnlyList<LayoutSegment> segments, in LayoutBox sheet)
    {
        for (var i = 0; i < segments.Count; i++)
        {
            var s = segments[i];
            if (!PointInside(s.Ax, s.Ay, sheet) || !PointInside(s.Bx, s.By, sheet)) return false;
        }
        return true;
    }

    /// <summary>Cuánto se sale del borde el punto más desbordado (0 = todo dentro). Sirve para
    /// penalizar de forma PROPORCIONAL: salirse 2 mm no es lo mismo que salirse 5 cm.</summary>
    public static double OutsideOvershootCm(IReadOnlyList<LayoutSegment> segments, in LayoutBox sheet)
    {
        double worst = 0;
        for (var i = 0; i < segments.Count; i++)
        {
            var s = segments[i];
            worst = Math.Max(worst, Overshoot(s.Ax, s.Ay, sheet));
            worst = Math.Max(worst, Overshoot(s.Bx, s.By, sheet));
        }
        return worst;
    }

    private static bool PointInside(double x, double y, in LayoutBox b) =>
        x >= b.MinX && x <= b.MaxX && y >= b.MinY && y <= b.MaxY;

    private static double Overshoot(double x, double y, in LayoutBox b) =>
        Math.Max(Math.Max(b.MinX - x, x - b.MaxX), Math.Max(b.MinY - y, y - b.MaxY)) is var d && d > 0 ? d : 0;

    /// <summary>
    /// True si los segmentos se cruzan estrictamente (misma prueba de orientación en ambos
    /// lados). Extremos compartidos o colineales no cuentan como cruce — dos cotas ancladas al
    /// mismo punto no "se cruzan".
    /// </summary>
    public static bool SegmentsCross(in LayoutSegment s1, in LayoutSegment s2)
    {
        static double Orientation(double ax, double ay, double bx, double by, double cx, double cy) =>
            (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);

        var d1 = Orientation(s2.Ax, s2.Ay, s2.Bx, s2.By, s1.Ax, s1.Ay);
        var d2 = Orientation(s2.Ax, s2.Ay, s2.Bx, s2.By, s1.Bx, s1.By);
        var d3 = Orientation(s1.Ax, s1.Ay, s1.Bx, s1.By, s2.Ax, s2.Ay);
        var d4 = Orientation(s1.Ax, s1.Ay, s1.Bx, s1.By, s2.Bx, s2.By);

        return ((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) &&
               ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0));
    }

    /// <summary>
    /// True si el segmento toca la caja (recorte de Liang-Barsky). Un extremo dentro de la caja
    /// también cuenta — sirve tanto para "el texto pisa una curva de la vista" como para "la
    /// línea de una cota pasa por encima de un texto".
    /// </summary>
    public static bool SegmentIntersectsBox(in LayoutSegment s, in LayoutBox box)
    {
        var dx = s.Bx - s.Ax;
        var dy = s.By - s.Ay;
        double t0 = 0, t1 = 1;

        return Clip(-dx, s.Ax - box.MinX, ref t0, ref t1)
            && Clip(dx, box.MaxX - s.Ax, ref t0, ref t1)
            && Clip(-dy, s.Ay - box.MinY, ref t0, ref t1)
            && Clip(dy, box.MaxY - s.Ay, ref t0, ref t1);

        static bool Clip(double p, double q, ref double t0, ref double t1)
        {
            if (Math.Abs(p) < 1e-12) return q >= 0;
            var r = q / p;
            if (p < 0)
            {
                if (r > t1) return false;
                if (r > t0) t0 = r;
            }
            else
            {
                if (r < t0) return false;
                if (r < t1) t1 = r;
            }
            return true;
        }
    }

    // Un paso de ~20° mantiene el error de cuerda por debajo de ~1,5% del radio — suficiente
    // para decidir cruces/invasiones; el tope de tramos acota el coste en arcos muy grandes.
    private const double ArcMaxStepRad = 0.35;
    private const int    ArcMaxSegments = 36;

    /// <summary>
    /// Discretiza un arco (centro, radio, ángulo inicial y barrido con signo, en radianes) en
    /// segmentos consecutivos y los añade a <paramref name="into"/>. Con barrido 2π discretiza
    /// el círculo completo.
    /// </summary>
    public static void AppendArcPolyline(
        double centerX, double centerY, double radius,
        double startAngle, double sweepAngle, List<LayoutSegment> into)
    {
        if (radius <= 0 || Math.Abs(sweepAngle) < 1e-9) return;

        var steps = Math.Clamp((int)Math.Ceiling(Math.Abs(sweepAngle) / ArcMaxStepRad), 1, ArcMaxSegments);
        var prevX = centerX + radius * Math.Cos(startAngle);
        var prevY = centerY + radius * Math.Sin(startAngle);

        for (var i = 1; i <= steps; i++)
        {
            var angle = startAngle + sweepAngle * i / steps;
            var x = centerX + radius * Math.Cos(angle);
            var y = centerY + radius * Math.Sin(angle);
            into.Add(new LayoutSegment(prevX, prevY, x, y));
            prevX = x;
            prevY = y;
        }
    }
}
