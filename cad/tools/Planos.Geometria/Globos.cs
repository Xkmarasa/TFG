namespace Planos.Geometria;

/// <summary>
/// Reparto de los globos de un plano de conjunto alrededor de una vista (E-114), sin Inventor. Cada globo va sobre un
/// anillo rectangular alrededor de la vista, en el punto donde lo corta el rayo que sale del centro de la vista hacia su
/// anclaje. Los globos se ordenan por ese punto y se separan lo justo para no solaparse, así que conservan el orden angular
/// de sus anclajes y sus directrices no se cruzan entre sí. Lo que caiga fuera de la hoja o sobre algo ocupado se desplaza
/// por el anillo.
/// </summary>
public static class Globos
{
    /// <summary>Posición (centro) de cada globo, en el mismo orden que <paramref name="anclas"/>.</summary>
    /// <param name="vista">caja de la vista.</param>
    /// <param name="margen">distancia del anillo a la vista.</param>
    /// <param name="anclas">punto de anclaje de cada globo (dentro de la vista).</param>
    /// <param name="diametro">diámetro de un globo.</param>
    /// <param name="libre">si una caja de globo cabe (dentro de la hoja y sin pisar nada); null: siempre.</param>
    public static List<(double X, double Y)> Repartir(Caja vista, double margen, IReadOnlyList<(double X, double Y)> anclas,
        double diametro, Func<Caja, bool>? libre = null)
    {
        var anillo = vista.Ampliar(margen);
        double w = anillo.X1 - anillo.X0, h = anillo.Y1 - anillo.Y0, per = 2 * (w + h);
        var paso = diametro * 1.2;
        var orden = Enumerable.Range(0, anclas.Count).Select(i => (I: i, T: Parametro(vista, anillo, anclas[i].X, anclas[i].Y))).OrderBy(x => x.T).ToList();
        var res = new (double X, double Y)[anclas.Count];
        var puestas = new List<Caja>();
        double ultimo = double.NegativeInfinity;
        foreach (var (i, t0) in orden)
        {
            var t = Math.Max(t0, ultimo + paso);
            for (var intento = 0; intento < 400; intento++, t += diametro * 0.25)
            {
                var (px, py) = Punto(anillo, t);
                var caja = new Caja(px - diametro / 2, px + diametro / 2, py - diametro / 2, py + diametro / 2);
                if ((libre == null || libre(caja)) && !puestas.Any(p => caja.Toca(p, diametro * 0.1))) break;
            }
            ultimo = t;
            res[i] = Punto(anillo, t);
            puestas.Add(new Caja(res[i].X - diametro / 2, res[i].X + diametro / 2, res[i].Y - diametro / 2, res[i].Y + diametro / 2));
        }
        // El orden angular no basta si los anclajes están a distinta distancia del centro: dos directrices aún pueden
        // cruzarse. Se intercambian las posiciones de los dos globos cuando así dejan de cruzarse (las posiciones son las
        // mismas, así que no aparecen solapes nuevos).
        Segmento Dir(int g, (double X, double Y) p) => new(p.X, p.Y, anclas[g].X, anclas[g].Y);
        for (int vuelta = 0, cambio = 1; cambio > 0 && vuelta < anclas.Count * anclas.Count; vuelta++)
        {
            cambio = 0;
            for (var i = 0; i < res.Length; i++)
                for (var j = i + 1; j < res.Length; j++)
                    if (SeCruzan(Dir(i, res[i]), Dir(j, res[j])) && !SeCruzan(Dir(i, res[j]), Dir(j, res[i])))
                    { (res[i], res[j]) = (res[j], res[i]); cambio++; }
        }
        return res.ToList();
    }

    /// <summary>Parámetro sobre el perímetro del anillo (desde la esquina superior izquierda, en sentido horario) del punto
    /// donde lo corta el rayo que sale del centro de la vista hacia (x, y).</summary>
    public static double Parametro(Caja vista, Caja anillo, double x, double y)
    {
        double ux = x - vista.Cx, uy = y - vista.Cy;
        if (Math.Abs(ux) < 1e-9 && Math.Abs(uy) < 1e-9) uy = 1;
        double hw = (anillo.X1 - anillo.X0) / 2, hh = (anillo.Y1 - anillo.Y0) / 2;
        var f = 1 / Math.Max(Math.Abs(ux) / hw, Math.Abs(uy) / hh);
        double px = vista.Cx + ux * f, py = vista.Cy + uy * f;
        if (Math.Abs(py - anillo.Y1) < 1e-6) return px - anillo.X0;
        if (Math.Abs(px - anillo.X1) < 1e-6) return 2 * hw + (anillo.Y1 - py);
        if (Math.Abs(py - anillo.Y0) < 1e-6) return 2 * hw + 2 * hh + (anillo.X1 - px);
        return 4 * hw + 2 * hh + (py - anillo.Y0);
    }

    /// <summary>Punto del anillo con parámetro <paramref name="t"/> (da la vuelta si se pasa del perímetro).</summary>
    public static (double X, double Y) Punto(Caja anillo, double t)
    {
        double w = anillo.X1 - anillo.X0, h = anillo.Y1 - anillo.Y0, per = 2 * (w + h);
        t = ((t % per) + per) % per;
        if (t < w) return (anillo.X0 + t, anillo.Y1);
        if (t < w + h) return (anillo.X1, anillo.Y1 - (t - w));
        if (t < 2 * w + h) return (anillo.X1 - (t - w - h), anillo.Y0);
        return (anillo.X0, anillo.Y0 + (t - 2 * w - h));
    }

    /// <summary>¿Se cruzan los dos segmentos (sin contar que se toquen en un extremo)?</summary>
    public static bool SeCruzan(Segmento a, Segmento b)
    {
        static double Lado(double ax, double ay, double bx, double by, double px, double py) => (bx - ax) * (py - ay) - (by - ay) * (px - ax);
        var d1 = Lado(a.X1, a.Y1, a.X2, a.Y2, b.X1, b.Y1); var d2 = Lado(a.X1, a.Y1, a.X2, a.Y2, b.X2, b.Y2);
        var d3 = Lado(b.X1, b.Y1, b.X2, b.Y2, a.X1, a.Y1); var d4 = Lado(b.X1, b.Y1, b.X2, b.Y2, a.X2, a.Y2);
        return d1 * d2 < -1e-12 && d3 * d4 < -1e-12;
    }
}
