namespace Planos.Geometria;

/// <summary>
/// Líneas que dibuja una cota (línea de cota, auxiliares y directriz), construidas a partir de lo que Inventor dibuja de
/// verdad. Sirven para medir cruces entre cotas y textos que caen sobre líneas.
/// </summary>
public static class FormaCota
{
    const double Minimo = 1e-6;

    /// <summary>
    /// Cota lineal: una auxiliar desde cada anclaje (el extremo de la auxiliar dibujada del lado de la geometría) hasta su
    /// pie en la recta de la línea de cota, y la línea de cota entre los dos pies.
    /// </summary>
    /// <summary>Prolongación de las auxiliares más allá de la línea de cota en los planos de Inventor 2027 (cm, E-094).</summary>
    public const double ProlongacionAuxiliarCm = 0.30;

    /// <param name="texto">Caja del texto: si queda fuera de las auxiliares, Inventor prolonga la línea de cota hasta su
    /// extremo más alejado (E-094; el Ø h6 de los ejes con el texto bajo la pieza).</param>
    /// <param name="prolongacion">Cuánto pasan las auxiliares de la línea de cota (cm). Medido en los PDF de los planos de
    /// referencia: 0,30–0,32 cm (E-094). Sin ella, el control no veía la auxiliar que entra así en una etiqueta.</param>
    public static Segmento[] Lineal((double X, double Y) anclaje1, (double X, double Y) anclaje2, in Segmento lineaCota,
        Caja? texto = null, double prolongacion = 0)
    {
        var largo = lineaCota.Largo;
        if (largo < 1e-9) return Array.Empty<Segmento>();
        double ux = (lineaCota.X2 - lineaCota.X1) / largo, uy = (lineaCota.Y2 - lineaCota.Y1) / largo;
        double mx = (lineaCota.X1 + lineaCota.X2) / 2, my = (lineaCota.Y1 + lineaCota.Y2) / 2;
        double T((double X, double Y) p) => (p.X - mx) * ux + (p.Y - my) * uy;
        (double X, double Y) Punto(double t) => (mx + t * ux, my + t * uy);
        var p1 = Punto(T(anclaje1)); var p2 = Punto(T(anclaje2));
        // La auxiliar va del anclaje a la línea de cota y la pasa «prolongacion».
        (double X, double Y) Pasada((double X, double Y) a, (double X, double Y) pie)
        {
            double dx = pie.X - a.X, dy = pie.Y - a.Y, d = Math.Sqrt(dx * dx + dy * dy);
            return d < 1e-9 || prolongacion <= 0 ? pie : (pie.X + dx / d * prolongacion, pie.Y + dy / d * prolongacion);
        }
        var l = new List<Segmento>(4);
        Añadir(l, anclaje1, Pasada(anclaje1, p1)); Añadir(l, anclaje2, Pasada(anclaje2, p2)); Añadir(l, p1, p2);
        if (texto is Caja c)
        {
            double t1 = Math.Min(T(p1), T(p2)), t2 = Math.Max(T(p1), T(p2));
            var ts = new[] { T((c.X0, c.Y0)), T((c.X1, c.Y0)), T((c.X0, c.Y1)), T((c.X1, c.Y1)) };
            var centro = T((c.Cx, c.Cy));
            if (centro > t2) Añadir(l, Punto(t2), Punto(ts.Max()));
            else if (centro < t1) Añadir(l, Punto(t1), Punto(ts.Min()));
        }
        return l.ToArray();
    }

    /// <summary>
    /// Extremo de una auxiliar del lado de la geometría: el más alejado de la recta de la línea de cota. Null si la
    /// auxiliar no se aparta de esa recta (no hay auxiliar que dibujar).
    /// </summary>
    public static (double X, double Y)? AnclajeDeAuxiliar(in Segmento auxiliar, in Segmento lineaCota)
    {
        var largo = lineaCota.Largo;
        if (largo < 1e-9) return null;
        double ux = (lineaCota.X2 - lineaCota.X1) / largo, uy = (lineaCota.Y2 - lineaCota.Y1) / largo;
        double x0 = lineaCota.X1, y0 = lineaCota.Y1;
        double D(double x, double y) => Math.Abs((x - x0) * uy - (y - y0) * ux);
        double d1 = D(auxiliar.X1, auxiliar.Y1), d2 = D(auxiliar.X2, auxiliar.Y2);
        if (Math.Max(d1, d2) < 1e-6) return null;
        return d1 >= d2 ? (auxiliar.X1, auxiliar.Y1) : (auxiliar.X2, auxiliar.Y2);
    }

    /// <summary>
    /// Cota de radio o de diámetro: directriz del punto de la curva al texto y, en un diámetro, el tramo que la cota dibuja
    /// sobre la propia circunferencia.
    /// </summary>
    public static Segmento[] Directriz((double X, double Y) anclaje, (double X, double Y) texto, Segmento? sobreCurva = null)
    {
        var l = new List<Segmento>(2) { new(anclaje.X, anclaje.Y, texto.X, texto.Y) };
        if (sobreCurva is Segmento t) l.Add(t);
        return l.ToArray();
    }

    /// <summary>
    /// Cota angular: el arco de la línea de cota, con el radio que marca la posición del texto, y sus dos auxiliares.
    /// </summary>
    public static Segmento[] Angular((double X, double Y) centro, double inicio, double barrido, (double X, double Y) texto, Segmento? aux1, Segmento? aux2)
    {
        var l = new List<Segmento>();
        var r = Math.Sqrt((texto.X - centro.X) * (texto.X - centro.X) + (texto.Y - centro.Y) * (texto.Y - centro.Y));
        Geometria.Arco(centro.X, centro.Y, r, inicio, barrido, l);
        if (aux1 is Segmento a) l.Add(a);
        if (aux2 is Segmento b) l.Add(b);
        return l.ToArray();
    }

    /// <summary>Extremo de un tramo más alejado de (x, y).</summary>
    public static (double X, double Y) ExtremoLejano(in Segmento t, double x, double y)
    {
        var d1 = (t.X1 - x) * (t.X1 - x) + (t.Y1 - y) * (t.Y1 - y);
        var d2 = (t.X2 - x) * (t.X2 - x) + (t.Y2 - y) * (t.Y2 - y);
        return d1 >= d2 ? (t.X1, t.Y1) : (t.X2, t.Y2);
    }

    static void Añadir(List<Segmento> l, (double X, double Y) a, (double X, double Y) b)
    {
        if (Math.Abs(a.X - b.X) > Minimo || Math.Abs(a.Y - b.Y) > Minimo) l.Add(new Segmento(a.X, a.Y, b.X, b.Y));
    }
}
