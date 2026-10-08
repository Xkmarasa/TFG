using Inventor;

namespace SyntheticGen;

/// <summary>
/// Lectura de una escuadra en L que el generador no ha modelado (V4, E-062), como los demás lectores:
///  · eje de extrusión: el único eje con exactamente dos caras planas perpendiculares, en los extremos de la pieza (las
///    dos caras en L);
///  · en cada eje del perfil, tres niveles de caras planas: la cara exterior de un ala, su cara interior y el extremo de
///    la otra ala. El nivel intermedio da el espesor y de qué lado está la esquina exterior;
///  · radio interior: cilindro cóncavo paralelo al eje de extrusión;
///  · taladros pasantes de un mismo Ø en las dos alas, en las mismas posiciones a lo largo de la anchura (Zs).
/// Devuelve también la orientación para que la copia quede como espera el builder: extrusión en Z, esquina exterior en
/// el origen, ala horizontal a lo largo de X y ala vertical a lo largo de Y. Lo que no encaja se informa.
/// </summary>
public static class LectorEscuadra
{
    /// <param name="EsquinaEnMaxA">la esquina exterior está en el extremo mayor del primer eje del perfil.</param>
    /// <param name="EsquinaEnMaxB">ídem en el segundo eje del perfil.</param>
    public sealed record Lectura(EscuadraParams? Params, string Eje, IReadOnlyList<string> NoReconocido, IReadOnlyList<string> Avisos,
        bool EsquinaEnMaxA = false, bool EsquinaEnMaxB = false, double[]? Minimo = null);

    const double Tol = 2e-3;   // cm
    static double Mm(double cm) => Math.Round(cm * 10, 2);

    public static Lectura Leer(PartDocument part)
    {
        var cd = part.ComponentDefinition;
        var no = new List<string>(); var av = new List<string>();
        if (cd.SurfaceBodies.Count != 1) return new(null, "?", new[] { $"{cd.SurfaceBodies.Count} sólidos (se espera uno)" }, av);
        var body = cd.SurfaceBodies[1];
        var rb = body.RangeBox; var mn = P(rb.MinPoint); var mx = P(rb.MaxPoint);

        var planos = new List<(int Eje, double Nivel, double Area)>();
        foreach (Face f in body.Faces)
            if (f.Geometry is Plane pl)
            {
                var n = V(pl.Normal); var e = Enumerable.Range(0, 3).MaxBy(i => Math.Abs(n[i]));
                if (Math.Abs(Math.Abs(n[e]) - 1) < 1e-4) planos.Add((e, P(pl.RootPoint)[e], f.Evaluator.Area));
            }
        // Eje de extrusión: dos caras perpendiculares, en los extremos y de igual área.
        int k = -1;
        for (var e = 0; e < 3; e++)
        {
            var pe = planos.Where(q => q.Eje == e).ToList();
            if (pe.Count == 2 && pe.Any(q => Math.Abs(q.Nivel - mn[e]) < Tol) && pe.Any(q => Math.Abs(q.Nivel - mx[e]) < Tol)
                && Math.Abs(pe[0].Area - pe[1].Area) < 1e-3 * Math.Max(pe[0].Area, 1)) { k = e; break; }
        }
        if (k < 0) return new(null, "?", new[] { "no es un perfil extruido (no hay un eje con solo dos caras planas en los extremos)" }, av);
        var eje = "XYZ"[k].ToString();
        int a = k == 0 ? 1 : 0, b = k == 2 ? 1 : 2;

        // Niveles en cada eje del perfil: exterior, interior (espesor) y extremo del ala.
        (bool EnMax, double T)? Ala(int e)
        {
            var niveles = Distintos(planos.Where(q => q.Eje == e).Select(q => q.Nivel));
            var medio = niveles.Where(x => x - mn[e] > Tol && mx[e] - x > Tol).ToList();
            if (niveles.Count != 3 || medio.Count != 1) return null;
            var enMin = medio[0] - mn[e] < mx[e] - medio[0];
            return (!enMin, enMin ? medio[0] - mn[e] : mx[e] - medio[0]);
        }
        var alaA = Ala(a); var alaB = Ala(b);
        if (alaA == null || alaB == null) return new(null, eje, no.Append("el perfil no es una L (se esperan tres niveles de caras en cada eje)").ToList(), av);
        if (Math.Abs(alaA.Value.T - alaB.Value.T) > Tol) return new(null, eje, no.Append($"alas de espesores distintos ({Mm(alaA.Value.T)} y {Mm(alaB.Value.T)} mm)").ToList(), av);
        var T = alaA.Value.T;
        // Coordenadas desde la esquina exterior.
        double U(double[] p) => alaA.Value.EnMax ? mx[a] - p[a] : p[a] - mn[a];
        double W(double[] p) => alaB.Value.EnMax ? mx[b] - p[b] : p[b] - mn[b];

        double ri = 0;
        var horiz = new List<(double R, double X, double Z)>();   // taladros del ala a lo largo de a (eje del taladro: b)
        var vert = new List<(double R, double Y, double Z)>();    // taladros del ala a lo largo de b (eje del taladro: a)
        foreach (Face f in body.Faces)
        {
            switch (f.Geometry)
            {
                case Plane pl when Math.Abs(V(pl.Normal).Max(Math.Abs) - 1) < 1e-4: break;
                case Plane: no.Add("plano inclinado (chaflán o corte)"); break;
                case Cylinder c:
                {
                    var d = V(c.AxisVector); var bp = P(c.BasePoint);
                    var fr = f.Evaluator.RangeBox; var fa = P(fr.MinPoint); var fb = P(fr.MaxPoint);
                    if (Math.Abs(Math.Abs(d[k]) - 1) < 1e-4)
                    {
                        // Radio interior: cóncavo y en el rincón de las dos alas.
                        if (Math.Abs(U(bp) - T - c.Radius) < 2 * Tol && Math.Abs(W(bp) - T - c.Radius) < 2 * Tol) ri = c.Radius;
                        else no.Add($"cilindro de R{Mm(c.Radius)} a lo largo de la anchura");
                    }
                    else if (Math.Abs(Math.Abs(d[b]) - 1) < 1e-4 && Math.Abs(fb[b] - fa[b] - T) < Tol) horiz.Add((c.Radius, U(bp), bp[k] - mn[k]));
                    else if (Math.Abs(Math.Abs(d[a]) - 1) < 1e-4 && Math.Abs(fb[a] - fa[a] - T) < Tol) vert.Add((c.Radius, W(bp), bp[k] - mn[k]));
                    else no.Add($"cilindro de Ø{Mm(2 * c.Radius)} que no atraviesa un ala");
                    break;
                }
                default:
                    no.Add($"{Tipo(f.Geometry)}"); break;
            }
        }
        if (horiz.Count == 0 || vert.Count == 0)
            return new(null, eje, no.Append("la familia escuadra lleva taladros en las dos alas").ToList(), av);
        var radios = Distintos(horiz.Select(h => h.R).Concat(vert.Select(v => v.R)));
        if (radios.Count != 1) return new(null, eje, no.Append($"taladros de {radios.Count} diámetros (la escuadra tiene uno)").ToList(), av);
        var xs = Distintos(horiz.Select(h => h.X)); var ys = Distintos(vert.Select(v => v.Y));
        var zsH = Distintos(horiz.Select(h => h.Z)); var zsV = Distintos(vert.Select(v => v.Z));
        if (zsH.Count != zsV.Count || zsH.Zip(zsV).Any(z => Math.Abs(z.First - z.Second) > Tol))
            return new(null, eje, no.Append("los taladros de las dos alas no están en las mismas posiciones a lo largo de la anchura").ToList(), av);
        if (horiz.Count != xs.Count * zsH.Count || vert.Count != ys.Count * zsV.Count)
            return new(null, eje, no.Append("rejilla de taladros incompleta en alguna ala").ToList(), av);

        var p = new EscuadraParams(Mm(mx[a] - mn[a]), Mm(mx[b] - mn[b]), Mm(T), Mm(mx[k] - mn[k]), Mm(ri), Mm(2 * radios[0]),
            xs.Select(Mm).ToArray(), ys.Select(Mm).ToArray(), zsH.Select(Mm).ToArray());
        return new(p, eje, no, av, alaA.Value.EnMax, alaB.Value.EnMax, mn);
    }

    static List<double> Distintos(IEnumerable<double> xs)
    {
        var l = new List<double>();
        foreach (var x in xs.OrderBy(x => x)) if (l.Count == 0 || x - l[^1] > Tol) l.Add(x);
        return l;
    }

    static string Tipo(object g) => g switch
    {
        Cone => "cono (chaflán)", Torus => "toro", Sphere => "esfera", _ => "superficie libre",
    };
    static double[] V(UnitVector u) => new[] { u.X, u.Y, u.Z };
    static double[] P(Point p) => new[] { p.X, p.Y, p.Z };
}
