namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Geometría que una cota DIBUJA además de su texto (línea de cota, líneas auxiliares, leader,
/// arco), parametrizada por el desplazamiento del texto: <see cref="AppendSegments"/> devuelve
/// los segmentos que la anotación ocuparía si el texto se moviera (dx, dy) desde su posición
/// original. Con (0,0) reproduce la geometría realmente dibujada — la misma que analiza el QA —
/// y con otros desplazamientos aproxima cómo Inventor la redibujaría, que es lo que necesita el
/// optimizador para evaluar candidatas en memoria sin tocar COM.
///
/// Las formas se construyen en la capa Inventor a partir de la geometría REAL que expone la API
/// (LinearGeneralDimension.DimensionLine/ExtensionLineOne/Two son LineSegment2d dibujados;
/// AngularGeneralDimension.DimensionLine es el Arc2d real — verificado en vivo contra .idw
/// generados, miniproyecto DimsLineDiag 2026-07-08), no reconstruyendo desde suposiciones. Antes
/// de esto, la "línea" de una cota lineal se aproximaba con la cuerda anclaje→anclaje, que cae
/// DENTRO de la pieza y no es lo que se dibuja — generaba cruces fantasma incorregibles y no veía
/// los cruces reales (ver CONTEXTO_PROYECTO.md 2026-07-08).
/// </summary>
public abstract record DimensionShape
{
    public abstract void AppendSegments(double dx, double dy, List<LayoutSegment> into);

    public LayoutSegment[] SegmentsAt(double dx, double dy)
    {
        var list = new List<LayoutSegment>(6);
        AppendSegments(dx, dy, list);
        return list.ToArray();
    }
}

/// <summary>
/// Leader de una cota de radio/diámetro: segmento anclaje→texto que sigue al texto allá donde se
/// mueva. <paramref name="FixedSegment"/> es el tramo adicional que un diámetro dibuja sobre el
/// propio círculo (su DimensionLine real) — no depende del texto.
/// </summary>
public sealed record LeaderShape(
    double AnchorX, double AnchorY, double TextX, double TextY,
    LayoutSegment? FixedSegment = null) : DimensionShape
{
    public override void AppendSegments(double dx, double dy, List<LayoutSegment> into)
    {
        into.Add(new LayoutSegment(AnchorX, AnchorY, TextX + dx, TextY + dy));
        if (FixedSegment is LayoutSegment fixedSegment)
            into.Add(fixedSegment);
    }
}

/// <summary>
/// Cota lineal: línea de cota con dirección fija (<paramref name="DirX"/>, <paramref name="DirY"/>,
/// unitaria — la de la línea realmente dibujada) que pasa por (<paramref name="LineX"/>,
/// <paramref name="LineY"/>) + desplazamiento del texto, y dos líneas auxiliares desde los
/// anclajes hasta su proyección sobre ella. Mover el texto perpendicular a la línea cambia la
/// "fila" de la cota (la línea la sigue, como hace Inventor); moverlo a lo largo no la cambia.
/// </summary>
public sealed record LinearShape(
    double Anchor1X, double Anchor1Y, double Anchor2X, double Anchor2Y,
    double DirX, double DirY,
    double LineX, double LineY) : DimensionShape
{
    private const double MinSegmentLength = 1e-6;

    public override void AppendSegments(double dx, double dy, List<LayoutSegment> into)
    {
        var qx = LineX + dx;
        var qy = LineY + dy;

        var (p1X, p1Y) = ProjectOntoLine(Anchor1X, Anchor1Y, qx, qy);
        var (p2X, p2Y) = ProjectOntoLine(Anchor2X, Anchor2Y, qx, qy);

        AddIfNotDegenerate(into, Anchor1X, Anchor1Y, p1X, p1Y);
        AddIfNotDegenerate(into, Anchor2X, Anchor2Y, p2X, p2Y);
        AddIfNotDegenerate(into, p1X, p1Y, p2X, p2Y);
    }

    private (double X, double Y) ProjectOntoLine(double px, double py, double qx, double qy)
    {
        var t = (px - qx) * DirX + (py - qy) * DirY;
        return (qx + t * DirX, qy + t * DirY);
    }

    private static void AddIfNotDegenerate(List<LayoutSegment> into, double ax, double ay, double bx, double by)
    {
        if (Math.Abs(ax - bx) > MinSegmentLength || Math.Abs(ay - by) > MinSegmentLength)
            into.Add(new LayoutSegment(ax, ay, bx, by));
    }
}

/// <summary>
/// Cota angular: arco centrado en el vértice del ángulo con el barrido realmente dibujado
/// (StartAngle/SweepAngle del Arc2d) y radio ligado al texto — alejarse del vértice agranda el
/// arco, igual que hace Inventor. Las líneas auxiliares (si se pudieron leer) se tratan como
/// fijas: unen la geometría acotada con el arco y apenas cambian al mover el texto.
/// </summary>
public sealed record AngularShape(
    double CenterX, double CenterY, double StartAngle, double SweepAngle,
    double TextX, double TextY,
    LayoutSegment? ExtensionOne = null, LayoutSegment? ExtensionTwo = null) : DimensionShape
{
    public override void AppendSegments(double dx, double dy, List<LayoutSegment> into)
    {
        var tx = TextX + dx;
        var ty = TextY + dy;
        var radius = Math.Sqrt((tx - CenterX) * (tx - CenterX) + (ty - CenterY) * (ty - CenterY));

        SheetGeometry.AppendArcPolyline(CenterX, CenterY, radius, StartAngle, SweepAngle, into);

        if (ExtensionOne is LayoutSegment one) into.Add(one);
        if (ExtensionTwo is LayoutSegment two) into.Add(two);
    }
}

/// <summary>
/// Lo que una vista OCUPA de verdad en la hoja: su rectángulo envolvente más las curvas
/// realmente dibujadas (discretizadas en segmentos). "Invadir la vista" pasa a significar
/// "el texto pisa geometría dibujada", no "el texto entra en el rectángulo" — un delineador
/// coloca cotas en el espacio vacío interior de una vista constantemente (ángulos de plegado,
/// diámetros dentro de un círculo grande) y eso no es un defecto. Si las curvas no se pudieron
/// leer (<see cref="Segments"/> vacío), se recae en el rectángulo completo, el criterio anterior.
/// </summary>
/// <param name="BlocksDimensionLines">Obstáculo SÓLIDO (petición 2026-07-14: la tabla de
/// información de pieza): además del texto, NINGUNA geometría dibujada de una cota (línea de
/// cota, auxiliares, leader) puede atravesarlo. Las vistas NO lo activan — las líneas de
/// extensión cruzan el espacio de una vista con toda legitimidad.</param>
public sealed record ViewObstacles(
    LayoutBox Bounds, IReadOnlyList<LayoutSegment> Segments, bool BlocksDimensionLines = false)
{
    public bool Invades(in LayoutBox textBox, double gap)
    {
        if (!textBox.IntersectsInflated(Bounds, gap)) return false;
        if (Segments.Count == 0) return true;

        var box = textBox.Inflate(gap);
        foreach (var s in Segments)
        {
            // Poda barata por bbox del segmento antes del recorte exacto.
            if (Math.Min(s.Ax, s.Bx) > box.MaxX || Math.Max(s.Ax, s.Bx) < box.MinX ||
                Math.Min(s.Ay, s.By) > box.MaxY || Math.Max(s.Ay, s.By) < box.MinY)
                continue;

            if (SheetGeometry.SegmentIntersectsBox(s, box))
                return true;
        }

        return false;
    }
}
