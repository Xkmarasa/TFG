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
                try { Curva(c).Tramos(tramos); } catch { }
            }
        }
        catch { }
        return new Obstaculo(limites, tramos);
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
    /// Líneas que dibuja la cota (línea de cota, auxiliares y directriz), leídas de la geometría que Inventor dibuja de
    /// verdad. En las lineales, los anclajes salen de las auxiliares dibujadas: el punto de la intención de la cota
    /// (PointOnSheet) no es fiable, porque falla en las cotas a una arista sin punto y da un punto equivocado con
    /// kCircularBottom/TopPointIntent (E-068). Si una cota no se puede leer, no tiene líneas.
    /// </summary>
    public static Segmento[] Lineas(GeneralDimension d)
    {
        try
        {
            switch (d)
            {
                case LinearGeneralDimension lin:
                {
                    if (Segmento(() => lin.DimensionLine) is not Segmento linea || linea.Largo < 1e-9) return Array.Empty<Segmento>();
                    var a1 = (Segmento(() => lin.ExtensionLineOne) is Segmento e1 ? FormaCota.AnclajeDeAuxiliar(e1, linea) : null)
                             ?? Punto(() => lin.IntentOne.PointOnSheet) ?? (linea.X1, linea.Y1);
                    var a2 = (Segmento(() => lin.ExtensionLineTwo) is Segmento e2 ? FormaCota.AnclajeDeAuxiliar(e2, linea) : null)
                             ?? Punto(() => lin.IntentTwo.PointOnSheet) ?? (linea.X2, linea.Y2);
                    return FormaCota.Lineal(a1, a2, linea);
                }
                case RadiusGeneralDimension rad:
                {
                    var t = rad.Text.Origin;
                    var anclaje = Punto(() => rad.Intent.PointOnSheet)
                                  ?? (Segmento(() => rad.DimensionLine) is Segmento l ? FormaCota.ExtremoLejano(l, t.X, t.Y) : null);
                    return anclaje is { } a ? FormaCota.Directriz(a, (t.X, t.Y)) : Array.Empty<Segmento>();
                }
                case DiameterGeneralDimension dia:
                {
                    var t = dia.Text.Origin;
                    return Punto(() => dia.Intent.PointOnSheet) is { } a
                        ? FormaCota.Directriz(a, (t.X, t.Y), Segmento(() => dia.DimensionLine))
                        : Array.Empty<Segmento>();
                }
                case AngularGeneralDimension ang:
                {
                    if (ang.DimensionLine is not Arc2d arco) return Array.Empty<Segmento>();
                    var t = ang.Text.Origin;
                    return FormaCota.Angular((arco.Center.X, arco.Center.Y), arco.StartAngle, arco.SweepAngle, (t.X, t.Y),
                        Segmento(() => ang.ExtensionLineOne), Segmento(() => ang.ExtensionLineTwo));
                }
            }
        }
        catch { }
        return Array.Empty<Segmento>();
    }
}
