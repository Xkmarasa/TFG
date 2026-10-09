namespace Planos.Geometria;

/// <summary>
/// Algo dibujado en la hoja que un texto de cota no debe pisar. Una vista se describe por sus curvas como tramos: un texto
/// puede ir en un hueco interior de la vista (dentro de un agujero grande, en una esquina libre) siempre que no toque
/// ninguna línea. Una nota, un símbolo o el cajetín no tienen tramos y cuentan como caja maciza.
/// </summary>
public sealed record Obstaculo(Caja Limites, IReadOnlyList<Segmento> Tramos)
{
    public static Obstaculo Macizo(Caja c) => new(c, Array.Empty<Segmento>());

    /// <summary>¿Pisa la caja de texto (crecida <paramref name="holgura"/>) este obstáculo?</summary>
    public bool Pisa(in Caja texto, double holgura = 0)
    {
        if (!texto.Toca(Limites, holgura)) return false;
        return Tramos.Count == 0 || Geometria.Toca(Tramos, texto.Ampliar(holgura));
    }
}

/// <summary>Tipo de una curva leída de una vista.</summary>
public enum TipoCurva { Recta, Circunferencia, Arco, Otra }

/// <summary>Curva de una vista tal como se lee de Inventor; los puntos que no se pudieron leer quedan a null.</summary>
public sealed record CurvaVista(TipoCurva Tipo, (double X, double Y)? Inicio, (double X, double Y)? Fin, (double X, double Y)? Medio, (double X, double Y)? Centro)
{
    /// <summary>
    /// Tramos con los que se representa la curva: la recta tal cual; las circunferencias y los arcos como polilíneas; el
    /// resto (elipses, splines) por su punto medio.
    /// </summary>
    public void Tramos(List<Segmento> destino)
    {
        switch (Tipo)
        {
            case TipoCurva.Recta:
                if (Inicio is var (x1, y1) && Fin is var (x2, y2)) destino.Add(new Segmento(x1, y1, x2, y2));
                break;
            case TipoCurva.Circunferencia:
                if (Centro is var (cx, cy) && (Medio ?? Inicio) is var (px, py))
                    Geometria.Arco(cx, cy, Dist(cx, cy, px, py), 0, 2 * Math.PI, destino);
                break;
            case TipoCurva.Arco:
                if (Centro is not var (ax, ay) || (Medio ?? Inicio ?? Fin) is not var (qx, qy)) break;
                var r = Dist(ax, ay, qx, qy);
                if (Inicio is { } s && Fin is { } e && Medio is { } m)
                    Geometria.Arco(ax, ay, r, Math.Atan2(s.Y - ay, s.X - ax), Geometria.Barrido(ax, ay, s, e, m), destino);
                else
                    Geometria.Arco(ax, ay, r, 0, 2 * Math.PI, destino);   // sin extremos legibles: la circunferencia entera
                break;
            default:
                if (Medio is var (mx, my))
                {
                    if (Inicio is var (sx, sy)) destino.Add(new Segmento(sx, sy, mx, my));
                    if (Fin is var (ex, ey)) destino.Add(new Segmento(mx, my, ex, ey));
                }
                else if (Inicio is var (sx2, sy2) && Fin is var (ex2, ey2))
                    destino.Add(new Segmento(sx2, sy2, ex2, ey2));
                break;
        }
    }

    static double Dist(double ax, double ay, double bx, double by) => Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
}
