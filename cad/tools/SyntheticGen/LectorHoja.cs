using Inventor;
using Planos.Geometria;

namespace SyntheticGen;

/// <summary>
/// Lectura de la hoja de Inventor a la geometría propia (<see cref="Planos.Geometria"/>): cajas de texto, borde útil,
/// curvas de las vistas como obstáculos y líneas que dibuja cada cota (E-069). Sustituye en el producto a los lectores
/// reutilizados de 3DDescomposer.
/// </summary>
public static class LectorHoja
{
    /// <summary>Margen del borde útil: 10 mm dentro del marco por cada lado (el mismo que mide el QA).</summary>
    public const double MargenBordeCm = 1.0;
    /// <summary>Máximo de curvas que se leen de una vista (una vista con más es excepcional y su lectura muy lenta).</summary>
    public const int MaxCurvasVista = 4000;

    public static Caja Caja(Box2d r) => new(r.MinPoint.X, r.MaxPoint.X, r.MinPoint.Y, r.MaxPoint.Y);

    /// <summary>Zona de la hoja en la que pueden ir las cotas: el marco encogido <see cref="MargenBordeCm"/>.</summary>
    public static Caja BordeUtil(Sheet hoja) => Caja(hoja.Border.RangeBox).Ampliar(-MargenBordeCm);

    /// <summary>Caja del texto de una cota, o null si Inventor no la da.</summary>
    public static Caja? Texto(GeneralDimension d)
    {
        try { return Caja(d.Text.RangeBox); } catch { return null; }
    }

    /// <summary>Rectángulo de una vista en la hoja.</summary>
    public static Caja CajaVista(DrawingView v) => new(v.Left, v.Left + v.Width, v.Top - v.Height, v.Top);

    /// <summary>Una vista como obstáculo: su rectángulo y sus curvas convertidas en tramos. Null si no se puede leer.</summary>
    public static Obstaculo? Vista(DrawingView v)
    {
        Caja limites;
        try { limites = CajaVista(v); } catch { return null; }
        var tramos = new List<Segmento>();
        var leidas = 0;
        try
        {
            foreach (DrawingCurve c in v.DrawingCurves)
            {
                if (leidas++ >= MaxCurvasVista) break;
                // Por sus segmentos visibles (E-072): en una circunferencia, el punto medio y el de inicio de la curva no
                // están definidos y la lectura por puntos la perdía entera, así que un texto sobre un taladro no se veía.
                var antes = tramos.Count;
                try { foreach (DrawingCurveSegment sg in c.Segments) try { SegmentoDeCurva(sg, tramos); } catch { } } catch { }
                if (tramos.Count == antes)
                    try { Curva(c).Tramos(tramos); } catch { }   // sin segmentos legibles: por los puntos de la curva
            }
        }
        catch { }
        // Alguna curva (p. ej., en la pieza Arm_Rest de las muestras de Autodesk) da puntos no definidos: esos tramos no se
        // pueden medir ni guardar en JSON, así que se descartan (E-078).
        tramos.RemoveAll(s => !double.IsFinite(s.X1) || !double.IsFinite(s.Y1) || !double.IsFinite(s.X2) || !double.IsFinite(s.Y2));
        return new Obstaculo(limites, tramos);
    }

    /// <summary>Tramos de un segmento visible de una curva: la recta tal cual; circunferencias y arcos como polilíneas con su
    /// centro, radio y ángulos; el resto (elipses, splines), muestreado en 8 tramos o, si no se puede, de extremo a extremo.</summary>
    static void SegmentoDeCurva(DrawingCurveSegment sg, List<Segmento> destino)
    {
        dynamic g = sg.Geometry;
        switch (sg.GeometryType)
        {
            case Curve2dTypeEnum.kLineSegmentCurve2d:
                destino.Add(new Segmento((double)g.StartPoint.X, (double)g.StartPoint.Y, (double)g.EndPoint.X, (double)g.EndPoint.Y));
                break;
            case Curve2dTypeEnum.kCircleCurve2d:
                Geometria.Arco((double)g.Center.X, (double)g.Center.Y, (double)g.Radius, 0, 2 * Math.PI, destino);
                break;
            case Curve2dTypeEnum.kCircularArcCurve2d:
                Geometria.Arco((double)g.Center.X, (double)g.Center.Y, (double)g.Radius, (double)g.StartAngle, (double)g.SweepAngle, destino);
                break;
            default:
                var n0 = destino.Count;
                try
                {
                    var ev = g.Evaluator; double p0 = 0, p1 = 0;
                    ev.GetParamExtents(ref p0, ref p1);
                    (double X, double Y)? previo = null;
                    for (var i = 0; i <= 8; i++)
                    {
                        double[] prm = { p0 + (p1 - p0) * i / 8 }; double[] pt = new double[2];
                        ev.GetPointAtParam(ref prm, ref pt);
                        if (previo is var (px, py)) destino.Add(new Segmento(px, py, pt[0], pt[1]));
                        previo = (pt[0], pt[1]);
                    }
                }
                catch { destino.RemoveRange(n0, destino.Count - n0); }
                if (destino.Count == n0)
                {
                    var a = sg.StartPoint; var b = sg.EndPoint;
                    destino.Add(new Segmento(a.X, a.Y, b.X, b.Y));
                }
                break;
        }
    }

    static CurvaVista Curva(DrawingCurve c)
    {
        var tipo = c.ProjectedCurveType switch
        {
            Curve2dTypeEnum.kLineSegmentCurve2d => TipoCurva.Recta,
            Curve2dTypeEnum.kCircleCurve2d => TipoCurva.Circunferencia,
            Curve2dTypeEnum.kCircularArcCurve2d => TipoCurva.Arco,
            _ => TipoCurva.Otra,
        };
        return new CurvaVista(tipo, Punto(() => c.StartPoint), Punto(() => c.EndPoint), Punto(() => c.MidPoint), Punto(() => c.CenterPoint));
    }

    static (double X, double Y)? Punto(Func<Point2d> leer)
    {
        try { var p = leer(); return p == null ? null : (p.X, p.Y); } catch { return null; }
    }

    static Segmento? Segmento(Func<object> leer)
    {
        try { return leer() is LineSegment2d s ? new Segmento(s.StartPoint.X, s.StartPoint.Y, s.EndPoint.X, s.EndPoint.Y) : null; } catch { return null; }
    }

    /// <summary>
    /// Anclajes de una cota lineal en la geometría: de las auxiliares que Inventor dibuja (E-068) y, si no se pueden leer,
    /// del punto de su intención (PointOnSheet), que falla en las cotas a una arista sin punto, como las de una vista en
    /// corte. Sin ninguno de los dos, null. Los usan las líneas de la cota y el extractor de estilo (E-100).
    /// </summary>
    public static ((double X, double Y)? A1, (double X, double Y)? A2) Anclajes(LinearGeneralDimension lin, Segmento linea) =>
        ((Segmento(() => lin.ExtensionLineOne) is Segmento e1 ? FormaCota.AnclajeDeAuxiliar(e1, linea) : null) ?? Punto(() => lin.IntentOne.PointOnSheet),
         (Segmento(() => lin.ExtensionLineTwo) is Segmento e2 ? FormaCota.AnclajeDeAuxiliar(e2, linea) : null) ?? Punto(() => lin.IntentTwo.PointOnSheet));

    /// <summary>
    /// Líneas que dibuja la cota (línea de cota, auxiliares y directriz), leídas de la geometría que Inventor dibuja de
    /// verdad. En las lineales, los anclajes salen de las auxiliares dibujadas: el punto de la intención de la cota
    /// (PointOnSheet) no es fiable, porque falla en las cotas a una arista sin punto y da un punto equivocado con
    /// kCircularBottom/TopPointIntent (E-068). Si una cota no se puede leer, no tiene líneas.
    /// </summary>
    public static Segmento[] Lineas(GeneralDimension d) => LineasDe(d).Cortas;

    /// <summary>
    /// Las líneas de la cota de dos formas (E-094): las «cortas», como siempre (auxiliares hasta la línea de cota y línea
    /// entre las auxiliares), y las «largas», como las dibuja Inventor (auxiliares 0,30 cm más allá de la línea de cota y, si
    /// el texto queda fuera, la línea de cota hasta él). Las largas solo se usan contra las anotaciones (etiquetas, símbolos,
    /// notas): entre cotas, la caja del texto con los márgenes de la fuente las hacía tocar textos que no tocan (14 de 15
    /// falsas alarmas en la referencia).
    /// </summary>
    public static (Segmento[] Cortas, Segmento[] Largas) LineasDe(GeneralDimension d)
    {
        var nada = Array.Empty<Segmento>();
        try
        {
            switch (d)
            {
                case LinearGeneralDimension lin:
                {
                    if (Segmento(() => lin.DimensionLine) is not Segmento linea || linea.Largo < 1e-9) return (nada, nada);
                    var (p1, p2) = Anclajes(lin, linea);
                    var a1 = p1 ?? (linea.X1, linea.Y1);
                    var a2 = p2 ?? (linea.X2, linea.Y2);
                    return (FormaCota.Lineal(a1, a2, linea), FormaCota.Lineal(a1, a2, linea, Texto(d), FormaCota.ProlongacionAuxiliarCm));
                }
                case RadiusGeneralDimension rad:
                {
                    var t = rad.Text.Origin;
                    var anclaje = Punto(() => rad.Intent.PointOnSheet)
                                  ?? (Segmento(() => rad.DimensionLine) is Segmento l ? FormaCota.ExtremoLejano(l, t.X, t.Y) : null);
                    var r = anclaje is { } a ? FormaCota.Directriz(a, (t.X, t.Y)) : nada;
                    return (r, r);
                }
                case DiameterGeneralDimension dia:
                {
                    var t = dia.Text.Origin;
                    var r = Punto(() => dia.Intent.PointOnSheet) is { } a
                        ? FormaCota.Directriz(a, (t.X, t.Y), Segmento(() => dia.DimensionLine))
                        : nada;
                    return (r, r);
                }
                case AngularGeneralDimension ang:
                {
                    if (ang.DimensionLine is not Arc2d arco) return (nada, nada);
                    var t = ang.Text.Origin;
                    var r = FormaCota.Angular((arco.Center.X, arco.Center.Y), arco.StartAngle, arco.SweepAngle, (t.X, t.Y),
                        Segmento(() => ang.ExtensionLineOne), Segmento(() => ang.ExtensionLineTwo));
                    return (r, r);
                }
            }
        }
        catch { }
        return (nada, nada);
    }
}
