using Inventor;

namespace SyntheticGen;

/// <summary>
/// Lectura de un casquillo o tubo que el generador no ha modelado (E-052), como <see cref="LectorEje"/> para los ejes:
///  · agujero: un único cilindro interior coaxial pasante (Di);
///  · exterior: el tubo (De) y, si existe, una valona (Dv × Tv) en un extremo;
///  · chaflanes: conos coaxiales en los extremos (el generador usa el mismo valor en todos);
///  · taladro radial de engrase: un cilindro perpendicular al eje que llega al agujero.
/// Devuelve también en qué extremo está la valona y hacia dónde apunta el engrase, para que la copia se gire como espera el
/// builder (valona en x = 0 y engrase hacia +Y). Lo que no encaja se informa; nunca se inventa un parámetro.
/// </summary>
public static class LectorCasquillo
{
    /// <param name="ValonaAlFinal">la valona está en el extremo de mayor coordenada (hay que dar la vuelta a la pieza).</param>
    /// <param name="HaciaEngrase">dirección del eje hacia la boca del taladro de engrase (perpendicular al eje).</param>
    /// <param name="Origen">un punto del eje (cm) y <paramref name="T0"/> la coordenada del extremo inicial a lo largo del eje: el
    /// builder del casquillo trabaja en coordenadas absolutas (eje sobre X y valona en x = 0), así que la copia se traslada.</param>
    public sealed record Lectura(CasquilloParams? Params, string Eje, IReadOnlyList<string> NoReconocido, IReadOnlyList<string> Avisos,
        bool ValonaAlFinal = false, double[]? HaciaEngrase = null, double[]? Origen = null, double T0 = 0);

    const double Tol = 2e-3;
    static double Mm(double cm) => Math.Round(cm * 10, 2);

    public static Lectura Leer(PartDocument part)
    {
        var cd = part.ComponentDefinition;
        var no = new List<string>(); var av = new List<string>();
        if (cd.SurfaceBodies.Count != 1) return new(null, "?", new[] { $"{cd.SurfaceBodies.Count} sólidos (se espera uno)" }, av);
        var body = cd.SurfaceBodies[1];
        var cils = new List<(Face F, Cylinder C)>();
        foreach (Face f in body.Faces) if (f.Geometry is Cylinder c) cils.Add((f, c));
        if (cils.Count == 0) return new(null, "?", new[] { "sin superficies cilíndricas" }, av);
        var mayor = cils.MaxBy(c => c.F.Evaluator.Area);
        var ax = V(mayor.C.AxisVector);
        var k = Enumerable.Range(0, 3).MaxBy(i => Math.Abs(ax[i]));
        if (Math.Abs(ax[k]) < 0.9999) return new(null, "?", new[] { "el eje no es paralelo a X, Y ni Z" }, av);
        var eje = "XYZ"[k].ToString();
        var o = P(mayor.C.BasePoint);
        double Dist(double[] p) => Math.Sqrt(Enumerable.Range(0, 3).Where(j => j != k).Sum(j => (p[j] - o[j]) * (p[j] - o[j])));
        bool Paralelo(double[] d) => Math.Abs(Math.Abs(d[k]) - 1) < 1e-4;
        bool Perpendicular(double[] d) => Math.Abs(d[k]) < 1e-4;
        (double A, double B) Rango(Face f) { var rb = f.Evaluator.RangeBox; return (P(rb.MinPoint)[k], P(rb.MaxPoint)[k]); }
        var rbody = body.RangeBox; var t0 = P(rbody.MinPoint)[k]; var tN = P(rbody.MaxPoint)[k];

        var coax = new List<(double R, double A, double B)>();
        var radiales = new List<(double R, double T, double[] Hacia)>();
        var conos = new List<(double A, double B)>();
        foreach (Face f in body.Faces)
        {
            var (a, b) = Rango(f);
            switch (f.Geometry)
            {
                case Cylinder c when Paralelo(V(c.AxisVector)) && Dist(P(c.BasePoint)) < Tol: coax.Add((c.Radius, a, b)); break;
                case Cylinder c when Perpendicular(V(c.AxisVector)):
                {
                    // dirección hacia la boca: la del eje del taladro, con el sentido del centro de la cara respecto al eje
                    var d = V(c.AxisVector); var rb = f.Evaluator.RangeBox; var cen = P(rb.MinPoint).Zip(P(rb.MaxPoint), (x, y) => (x + y) / 2).ToArray();
                    var s = Enumerable.Range(0, 3).Sum(j => (cen[j] - o[j]) * d[j]);
                    radiales.Add((c.Radius, P(c.BasePoint)[k], d.Select(x => s < 0 ? -x : x).ToArray())); break;
                }
                case Cone cn when Paralelo(V(cn.AxisVector)) && Dist(P(cn.BasePoint)) < Tol: conos.Add((a, b)); break;
                case Plane pl when Paralelo(V(pl.Normal)): break;                    // caras de los extremos y del escalón de la valona
                default: no.Add($"{Tipo(f.Geometry)} en {Mm(a - t0)}–{Mm(b - t0)} mm"); break;
            }
        }
        // Interior: cilindros que se solapan a lo largo del eje con otro mayor.
        var interiores = coax.Where(c => coax.Any(d => d.R > c.R + Tol && Math.Min(c.B, d.B) - Math.Max(c.A, d.A) > Tol)).ToList();
        var exteriores = coax.Except(interiores).ToList();
        var radiosInt = interiores.Select(c => Math.Round(c.R, 4)).Distinct().ToList();
        var radiosExt = exteriores.Select(c => Math.Round(c.R, 4)).Distinct().OrderBy(r => r).ToList();
        if (radiosInt.Count != 1) return new(null, eje, no.Append(radiosInt.Count == 0 ? "sin agujero interior (no es un casquillo)" : $"{radiosInt.Count} diámetros interiores (el casquillo tiene uno)").ToList(), av);
        if (radiosExt.Count is 0 or > 2) return new(null, eje, no.Append($"{radiosExt.Count} diámetros exteriores (tubo y, como mucho, valona)").ToList(), av);
        var ri = radiosInt[0]; var ro = radiosExt[0];
        double? dv = null, tv = null; var valonaAlFinal = false;
        if (radiosExt.Count == 2)
        {
            var val = exteriores.Where(c => Math.Abs(c.R - radiosExt[1]) < Tol).ToList();
            var a = val.Min(c => c.A); var b = val.Max(c => c.B);
            var enInicio = Math.Abs(a - t0) < 0.2; var enFinal = Math.Abs(b - tN) < 0.2;   // con chaflán, a 2 mm como mucho
            if (!enInicio && !enFinal) return new(null, eje, no.Append("el diámetro mayor no está en un extremo (no es una valona)").ToList(), av);
            valonaAlFinal = !enInicio;
            dv = Mm(2 * radiosExt[1]);
            tv = Mm(enInicio ? b - t0 : tN - a);
        }
        var chaflanes = conos.Select(c => Mm(c.B - c.A)).Distinct().ToList();
        if (chaflanes.Count > 1) av.Add("chaflanes de tamaños distintos: se toma el mayor");
        var chaflan = chaflanes.Count > 0 ? chaflanes.Max() : 0;

        double? de = null, xe = null; double[]? hacia = null;
        if (radiales.Count > 0)
        {
            var r0 = radiales[0];
            if (radiales.Select(r => Math.Round(r.T, 3)).Distinct().Count() > 1) no.Add($"{radiales.Count} taladros radiales (el casquillo admite uno)");
            de = Mm(2 * r0.R); xe = Mm(r0.T - t0); hacia = r0.Hacia;
        }
        av.Add("el ajuste del agujero (H7) no está en la geometría: se indica al revisar el plano");
        var p = new CasquilloParams(Mm(2 * ro), Mm(2 * ri), Mm(tN - t0), dv, tv, chaflan, de, xe);
        return new(p, eje, no, av, valonaAlFinal, hacia, o, t0);
    }

    static string Tipo(object g) => g switch
    {
        Cylinder => "cilindro no coaxial", Cone => "cono no coaxial", Plane => "plano no perpendicular al eje",
        Torus => "toro", Sphere => "esfera", _ => "superficie libre",
    };
    static double[] V(UnitVector u) => new[] { u.X, u.Y, u.Z };
    static double[] P(Point p) => new[] { p.X, p.Y, p.Z };
}
