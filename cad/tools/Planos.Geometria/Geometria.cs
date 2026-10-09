namespace Planos.Geometria;

/// <summary>Operaciones geométricas de la hoja: cruce de tramos, tramo frente a caja y arcos como polilíneas.</summary>
public static class Geometria
{
    /// <summary>Paso máximo al convertir un arco en tramos: 20°, con un error de cuerda inferior al 1,6 % del radio.</summary>
    public const double PasoArco = Math.PI / 9;
    /// <summary>Máximo de tramos por arco (una circunferencia completa usa 18).</summary>
    public const int MaxTramosArco = 36;

    /// <summary>
    /// ¿Se cruzan de verdad los dos tramos? Cada uno tiene que dejar los extremos del otro a lados opuestos de su recta.
    /// Tocarse en un extremo o ir solapados en la misma recta no cuenta como cruce: dos líneas que salen del mismo punto
    /// (la esquina teórica de una placa) no se cruzan.
    /// </summary>
    public static bool Cruzan(in Segmento a, in Segmento b)
    {
        var l1 = Lado(b, a.X1, a.Y1); var l2 = Lado(b, a.X2, a.Y2);
        var l3 = Lado(a, b.X1, b.Y1); var l4 = Lado(a, b.X2, b.Y2);
        return l1 * l2 < 0 && l3 * l4 < 0;
    }

    /// <summary>Signo del punto (x, y) respecto a la recta orientada del tramo: +1 a la izquierda, −1 a la derecha, 0 encima.</summary>
    static int Lado(in Segmento t, double x, double y) =>
        Math.Sign((t.X2 - t.X1) * (y - t.Y1) - (t.Y2 - t.Y1) * (x - t.X1));

    /// <summary>
    /// ¿Toca el tramo la caja? Cuenta que la atraviese, que entre o que tenga un extremo dentro, bordes incluidos.
    /// Se recorta el tramo, en su forma paramétrica P(t) = P1 + t·(P2 − P1) con t en [0, 1], contra las cuatro franjas
    /// de la caja; si queda un intervalo de t no vacío, la toca.
    /// </summary>
    public static bool Toca(in Segmento t, in Caja c)
    {
        double dx = t.X2 - t.X1, dy = t.Y2 - t.Y1;
        double desde = 0, hasta = 1;
        return Franja(t.X1, dx, c.X0, c.X1, ref desde, ref hasta) && Franja(t.Y1, dy, c.Y0, c.Y1, ref desde, ref hasta);

        // Intervalo de t en el que la coordenada p0 + t·d queda entre lo y hi, cortado con el intervalo actual.
        static bool Franja(double p0, double d, double lo, double hi, ref double desde, ref double hasta)
        {
            if (Math.Abs(d) < 1e-12) return p0 >= lo && p0 <= hi;   // paralelo a la franja: dentro o fuera entero
            var ta = (lo - p0) / d; var tb = (hi - p0) / d;
            if (ta > tb) (ta, tb) = (tb, ta);
            desde = Math.Max(desde, ta); hasta = Math.Min(hasta, tb);
            return desde <= hasta;
        }
    }

    /// <summary>¿Toca alguno de los tramos la caja?</summary>
    public static bool Toca(IEnumerable<Segmento> tramos, in Caja c)
    {
        foreach (var t in tramos)
        {
            // Descarte rápido por la caja del tramo antes del recorte.
            if (Math.Min(t.X1, t.X2) > c.X1 || Math.Max(t.X1, t.X2) < c.X0 || Math.Min(t.Y1, t.Y2) > c.Y1 || Math.Max(t.Y1, t.Y2) < c.Y0) continue;
            if (Toca(t, c)) return true;
        }
        return false;
    }

    /// <summary>¿Se cruza algún tramo de <paramref name="a"/> con alguno de <paramref name="b"/>?</summary>
    public static bool Cruzan(IReadOnlyList<Segmento> a, IReadOnlyList<Segmento> b)
    {
        foreach (var ta in a)
            foreach (var tb in b)
                if (Cruzan(ta, tb)) return true;
        return false;
    }

    /// <summary>
    /// Añade a <paramref name="destino"/> el arco de centro (cx, cy) y radio r que empieza en el ángulo <paramref name="inicio"/>
    /// y recorre <paramref name="barrido"/> radianes (positivo, antihorario), como polilínea de tramos de 20° como mucho.
    /// </summary>
    public static void Arco(double cx, double cy, double r, double inicio, double barrido, List<Segmento> destino)
    {
        if (r <= 0 || Math.Abs(barrido) < 1e-9) return;
        var n = Math.Clamp((int)Math.Ceiling(Math.Abs(barrido) / PasoArco - 1e-9), 1, MaxTramosArco);   // sin el margen, 2π/20° daría 19 por redondeo
        double x0 = cx + r * Math.Cos(inicio), y0 = cy + r * Math.Sin(inicio);
        for (var i = 1; i <= n; i++)
        {
            var a = inicio + barrido * i / n;
            double x = cx + r * Math.Cos(a), y = cy + r * Math.Sin(a);
            destino.Add(new Segmento(x0, y0, x, y));
            (x0, y0) = (x, y);
        }
    }

    /// <summary>
    /// Barrido (radianes, con signo) del arco de centro c que va de a a b pasando por m: el sentido es el que deja m
    /// dentro del recorrido.
    /// </summary>
    public static double Barrido(double cx, double cy, (double X, double Y) a, (double X, double Y) b, (double X, double Y) m)
    {
        double Ang(double x, double y) => Math.Atan2(y - cy, x - cx);
        static double Positivo(double v) { var r = v % (2 * Math.PI); return r < 0 ? r + 2 * Math.PI : r; }
        var ia = Ang(a.X, a.Y);
        var antihorario = Positivo(Ang(b.X, b.Y) - ia);
        return Positivo(Ang(m.X, m.Y) - ia) <= antihorario ? antihorario : antihorario - 2 * Math.PI;
    }
}
