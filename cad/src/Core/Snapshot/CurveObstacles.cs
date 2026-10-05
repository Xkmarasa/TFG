using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Snapshot;

/// <summary>
/// Construcción PURA de los segmentos que una curva OCUPA en la hoja (para el optimizador y el QA:
/// "invadir la vista" = pisar geometría dibujada, no entrar en el rectángulo). Extraída en la Fase
/// B a partir de la antigua <c>DrawingLayoutHelpers.AppendCurveObstacle</c>, que leía COM: ahora
/// opera sobre <see cref="CurveInfo"/> del dominio, así el criterio de obstáculos se puede probar
/// sin Inventor (objetivo de la fase). Mismo tratamiento por tipo: recta → un segmento; círculo →
/// polilínea de 0 a 2π; arco → polilínea con el barrido con signo real; elipse/spline (Other) →
/// aproximación gruesa por los puntos que la curva expone. El radio es EN PAPEL (distancia
/// centro→punto de la curva), no el de modelo.
/// </summary>
public static class CurveObstacles
{
    public static void Append(CurveInfo curve, List<LayoutSegment> into)
    {
        var start = curve.Start;
        var end   = curve.End;
        var mid   = curve.Mid;
        var center = curve.Center;

        switch (curve.Kind)
        {
            case CurveKind.Line:
                if (start is Point2D ls && end is Point2D le)
                    into.Add(new LayoutSegment(ls.X, ls.Y, le.X, le.Y));
                break;

            case CurveKind.Circle:
            {
                var on = mid ?? start;
                if (center is not Point2D cc || on is not Point2D co) break;
                var radius = Distance(cc, co);
                SheetGeometry.AppendArcPolyline(cc.X, cc.Y, radius, 0, Math.Tau, into);
                break;
            }

            case CurveKind.Arc:
            {
                var on = mid ?? start ?? end;
                if (center is not Point2D ac || on is not Point2D ao) break;
                var radius = Distance(ac, ao);

                if (start is not Point2D s || end is not Point2D e || mid is not Point2D m)
                {
                    // Sin extremos legibles: círculo completo, aproximación conservadora.
                    SheetGeometry.AppendArcPolyline(ac.X, ac.Y, radius, 0, Math.Tau, into);
                    break;
                }

                // Barrido con signo: de inicio a fin pasando por el punto medio.
                var a1 = Math.Atan2(s.Y - ac.Y, s.X - ac.X);
                var a2 = Math.Atan2(e.Y - ac.Y, e.X - ac.X);
                var am = Math.Atan2(m.Y - ac.Y, m.X - ac.X);
                var ccwSweep = NormalizeAngle(a2 - a1);
                var sweep = NormalizeAngle(am - a1) <= ccwSweep ? ccwSweep : ccwSweep - Math.Tau;
                SheetGeometry.AppendArcPolyline(ac.X, ac.Y, radius, a1, sweep, into);
                break;
            }

            default:
                // Elipses (círculos en isométrica), splines...: aproximación gruesa por los puntos
                // que la curva sí expone — mejor que ignorar la curva o usar el bbox entero.
                if (start is Point2D ds && mid is Point2D dm)
                    into.Add(new LayoutSegment(ds.X, ds.Y, dm.X, dm.Y));
                if (mid is Point2D dm2 && end is Point2D de2)
                    into.Add(new LayoutSegment(dm2.X, dm2.Y, de2.X, de2.Y));
                else if (start is Point2D ds2 && end is Point2D de3 && mid is null)
                    into.Add(new LayoutSegment(ds2.X, ds2.Y, de3.X, de3.Y));
                break;
        }
    }

    private static double Distance(Point2D a, Point2D b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    // A [0, 2π).
    private static double NormalizeAngle(double angle)
    {
        var a = angle % Math.Tau;
        return a < 0 ? a + Math.Tau : a;
    }
}
