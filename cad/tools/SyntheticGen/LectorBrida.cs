using Inventor;

namespace SyntheticGen;

/// <summary>
/// Lectura de una brida que el generador no ha modelado (V4, E-059), como <see cref="LectorCasquillo"/>:
///  · eje: el del cilindro de mayor radio (el exterior del disco);
///  · disco (D × E) y, si existe, cubo (Dc × Hc) en la cara opuesta a la cara plana de apoyo;
///  · agujero central: un único cilindro interior coaxial;
///  · N taladros iguales y equidistantes en una circunferencia primitiva, pasantes y, opcionalmente, cajeados desde la
///    cara plana (Ø y profundidad del cajeado);
///  · chaflán exterior: cono coaxial en el borde del disco;
///  · chaflán de la boca del agujero (E-102): cono coaxial a 45° que arranca en el radio del agujero, en un extremo.
/// Devuelve también la orientación para que la copia quede como espera el builder: eje en Z, cara plana en z = 0, cubo
/// hacia +Z y, con cajeado y N par, un taladro a 90° (así el corte A-A pasa por dos taladros y muestra el cajeado).
/// Lo que no encaja en la familia se informa; nunca se inventa un parámetro.
/// </summary>
public static class LectorBrida
{
    /// <param name="Voltear">la cara plana de apoyo está en el lado positivo del eje (cubo hacia el negativo o, sin cubo,
    /// cajeados o chaflán en la cara de mayor coordenada): hay que dar la vuelta a la pieza.</param>
    /// <param name="GiroGrados">giro alrededor del eje que deja un taladro a 90° (solo con cajeado y N par).</param>
    /// <param name="Origen">un punto del eje (cm) y <paramref name="Z0"/> la coordenada de la cara plana a lo largo del eje.</param>
    public sealed record Lectura(BridaParams? Params, string Eje, IReadOnlyList<string> NoReconocido, IReadOnlyList<string> Avisos,
        bool Voltear = false, double GiroGrados = 0, double[]? Origen = null, double Z0 = 0);

    const double Tol = 2e-3;   // cm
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
        var exterior = cils.MaxBy(c => c.C.Radius);
        var ax = V(exterior.C.AxisVector);
        var k = Enumerable.Range(0, 3).MaxBy(i => Math.Abs(ax[i]));
        if (Math.Abs(ax[k]) < 0.9999) return new(null, "?", new[] { "el eje no es paralelo a X, Y ni Z" }, av);
        var eje = "XYZ"[k].ToString();
        int a1 = k == 0 ? 1 : 0, a2 = k == 2 ? 1 : 2;
        var o = P(exterior.C.BasePoint);
        double Dist(double[] p) => Math.Sqrt(Enumerable.Range(0, 3).Where(j => j != k).Sum(j => (p[j] - o[j]) * (p[j] - o[j])));
        bool Paralelo(double[] d) => Math.Abs(Math.Abs(d[k]) - 1) < 1e-4;
        (double A, double B) Rango(Face f) { var rb = f.Evaluator.RangeBox; return (P(rb.MinPoint)[k], P(rb.MaxPoint)[k]); }
        var rbody = body.RangeBox; var zMin = P(rbody.MinPoint)[k]; var zMax = P(rbody.MaxPoint)[k];

        var ext = new List<(double R, double A, double B)>();
        var inte = new List<(double R, double A, double B)>();
        var huecos = new List<(double R, double U, double V, double A, double B)>();
        var conos = new List<(double A, double B, double RMax, double RMin, double Semi)>();
        foreach (Face f in body.Faces)
        {
            var (a, b) = Rango(f);
            switch (f.Geometry)
            {
                case Cylinder c when Paralelo(V(c.AxisVector)) && Dist(P(c.BasePoint)) < Tol:
                    if (Convexidad(f, P(c.BasePoint), V(c.AxisVector)) > 0) ext.Add((c.Radius, a, b)); else inte.Add((c.Radius, a, b));
                    break;
                case Cylinder c when Paralelo(V(c.AxisVector)):
                {
                    var bp = P(c.BasePoint);
                    huecos.Add((c.Radius, bp[a1] - o[a1], bp[a2] - o[a2], a, b)); break;
                }
                case Cone cn when Paralelo(V(cn.AxisVector)) && Dist(P(cn.BasePoint)) < Tol:
                {
                    // Radio máximo: el mayor alejamiento del eje a lo largo de cada eje del plano (las esquinas de la caja
                    // de un anillo completo están a R·√2).
                    var fr = f.Evaluator.RangeBox; var pa = P(fr.MinPoint); var pb = P(fr.MaxPoint);
                    var rmax = Enumerable.Range(0, 3).Where(j => j != k).Select(j => Math.Max(Math.Abs(pa[j] - o[j]), Math.Abs(pb[j] - o[j]))).Max();
                    // Radio menor: el mayor menos lo que se cierra el cono a lo largo de su longitud.
                    var semi = cn.HalfAngle * 180 / Math.PI;
                    conos.Add((a, b, rmax, rmax - (b - a) * Math.Tan(cn.HalfAngle), semi)); break;
                }
                case Plane pl when Paralelo(V(pl.Normal)): break;      // caras del disco, del cubo y fondos de los cajeados
                default:
                    no.Add($"{Tipo(f.Geometry)} en {Mm(a - zMin)}–{Mm(b - zMin)} mm"); break;
            }
        }
        var radiosExt = Distintos(ext.Select(c => c.R));
        var radiosInt = Distintos(inte.Select(c => c.R));
        if (radiosInt.Count != 1)
        {
            // Qué diámetros y dónde (E-102): la brida tiene un solo agujero; uno escalonado se informa tramo a tramo.
            string Tramos() => string.Join(", ", radiosInt.Select(r => $"Ø{Mm(2 * r)} en {string.Join(" y ", inte.Where(c => Math.Abs(c.R - r) < Tol).Select(c => $"{Mm(c.A - zMin)}–{Mm(c.B - zMin)} mm"))}"));
            return new(null, eje, no.Append(radiosInt.Count == 0 ? "sin agujero central" : $"{radiosInt.Count} diámetros interiores ({Tramos()}; la brida tiene uno)").ToList(), av);
        }
        if (radiosExt.Count is 0 or > 2) return new(null, eje, no.Append($"{radiosExt.Count} diámetros exteriores (disco y, como mucho, cubo)").ToList(), av);
        var rD = radiosExt[^1];

        // Cubo: el exterior menor. Su cara libre está en un extremo; la cara plana de apoyo, en el otro.
        double? dCubo = null, hCubo = null; bool? cuboHaciaMenos = null; double e = zMax - zMin;
        if (radiosExt.Count == 2)
        {
            var cubo = ext.Where(c => Math.Abs(c.R - radiosExt[0]) < Tol).ToList();
            var ca = cubo.Min(c => c.A); var cb = cubo.Max(c => c.B);
            if (Math.Abs(cb - zMax) < Tol) cuboHaciaMenos = false;
            else if (Math.Abs(ca - zMin) < Tol) cuboHaciaMenos = true;
            else return new(null, eje, no.Append("el diámetro menor no está en un extremo (no es un cubo)").ToList(), av);
            dCubo = Mm(2 * radiosExt[0]); hCubo = Mm(cb - ca);
            e = zMax - zMin - (cb - ca);
        }

        // Taladros: agrupados por centro; en cada centro, el pasante y, si lo hay, el cajeado desde la cara plana.
        var centros = new List<(double U, double V, List<(double R, double A, double B)> Cs)>();
        foreach (var h in huecos)
        {
            var c = centros.FirstOrDefault(x => Math.Abs(x.U - h.U) < Tol && Math.Abs(x.V - h.V) < Tol);
            if (c.Cs == null) centros.Add((h.U, h.V, new() { (h.R, h.A, h.B) })); else c.Cs.Add((h.R, h.A, h.B));
        }
        if (centros.Count == 0) return new(null, eje, no.Append("sin taladros en una circunferencia (la familia brida los necesita)").ToList(), av);
        // Cara plana de apoyo: la opuesta al cubo; sin cubo, la de los cajeados o, si no hay, la del chaflán exterior.
        var voltear = cuboHaciaMenos ?? (centros.FirstOrDefault(c => c.Cs.Count > 1).Cs is { } cj
            ? Math.Abs(cj.MaxBy(x => x.R).B - zMax) < Tol
            : conos.Any(c => Math.Abs(c.RMax - rD) < 0.02 && Math.Abs(c.B - zMax) < Tol) && !conos.Any(c => Math.Abs(c.RMax - rD) < 0.02 && Math.Abs(c.A - zMin) < Tol));
        var z0 = voltear ? zMax : zMin;
        var pasante = centros.Select(c => c.Cs.MinBy(x => x.R)).ToList();
        var rt = Distintos(pasante.Select(x => x.R));
        var rp = Distintos(centros.Select(c => Math.Sqrt(c.U * c.U + c.V * c.V)));
        if (rt.Count != 1 || rp.Count != 1)
            return new(null, eje, no.Append($"{centros.Count} taladros con {rt.Count} diámetros y {rp.Count} circunferencias (la brida tiene una de taladros iguales)").ToList(), av);
        var n = centros.Count; var paso = 360.0 / n;
        // Ángulos en el plano (a1, a2), con el sentido que dejará la copia girada: eje en +Z y cubo hacia +Z.
        var signo = voltear ? -1 : 1;
        var angs = centros.Select(c => (Math.Atan2(signo * c.V, c.U) * 180 / Math.PI + 360) % 360).OrderBy(x => x).ToList();
        if (angs.Zip(angs.Skip(1), (x, y) => y - x).Append(angs[0] + 360 - angs[^1]).Any(d => Math.Abs(d - paso) > 0.05))
            return new(null, eje, no.Append($"{n} taladros no equidistantes").ToList(), av);
        var a0 = Math.Round(angs[0] % paso, 4);
        double? dCaj = null, pCaj = null;
        var cajeados = centros.Where(c => c.Cs.Count > 1).ToList();
        if (cajeados.Count == n)
        {
            var cajs = cajeados.Select(c => c.Cs.MaxBy(x => x.R)).ToList();
            var rc = Distintos(cajs.Select(x => x.R)); var pc = Distintos(cajs.Select(x => x.B - x.A));
            var desdePlana = cajs.All(x => Math.Abs((voltear ? x.B : x.A) - z0) < Tol);
            if (rc.Count == 1 && pc.Count == 1 && desdePlana) { dCaj = Mm(2 * rc[0]); pCaj = Mm(pc[0]); }
            else no.Add("taladros cajeados con medidas distintas o desde la cara del cubo");
        }
        else if (cajeados.Count > 0) no.Add($"{cajeados.Count} de {n} taladros cajeados");
        // Con cajeado y N par, el builder quiere un taladro a 90° (el corte A-A pasa por dos opuestos).
        double angIni = a0, giro = 0;
        if (dCaj != null && n % 2 == 0)
        {
            var cerca = angs.MinBy(x => Math.Abs(x - 90));
            giro = Math.Round(90 - cerca, 4); angIni = 90;
        }

        // Chaflán exterior: cono que llega al radio exterior.
        var chafl = conos.Where(c => Math.Abs(c.RMax - rD) < 0.02).Select(c => Mm(c.B - c.A)).Distinct().ToList();
        // Chaflán de la boca del agujero (E-102): a 45°, desde el radio del agujero y en un extremo de la pieza.
        bool BocaAgujero((double A, double B, double RMax, double RMin, double Semi) c) =>
            Math.Abs(c.RMin - radiosInt[0]) < 0.02 && Math.Abs(c.Semi - 45) < 1 && (Math.Abs(c.A - zMin) < Tol || Math.Abs(c.B - zMax) < Tol);
        var chaflInt = conos.Where(c => Math.Abs(c.RMax - rD) >= 0.02 && BocaAgujero(c)).Select(c => Mm(c.B - c.A)).Distinct().ToList();
        foreach (var c in conos.Where(c => Math.Abs(c.RMax - rD) >= 0.02 && !BocaAgujero(c)))
            no.Add($"cono en {Mm(c.A - zMin)}–{Mm(c.B - zMin)} mm, de Ø{Mm(2 * c.RMin)} a Ø{Mm(2 * c.RMax)} y {Math.Round(c.Semi, 1)}° (no es ningún chaflán reconocido)");
        if (chaflInt.Count > 1) av.Add("chaflanes del agujero de tamaños distintos: se toma el mayor");
        if (chafl.Count > 1) av.Add("chaflanes exteriores de tamaños distintos: se toma el mayor");
        av.Add("el ajuste del agujero central (H7) no está en la geometría: se indica al revisar el plano");
        var p = new BridaParams(Mm(2 * rD), Mm(e), Mm(2 * radiosInt[0]), dCubo, hCubo, n, Mm(2 * rt[0]), Mm(2 * rp[0]),
            Math.Round(angIni, 2), chafl.Count > 0 ? chafl.Max() : 0, dCaj, pCaj, chaflInt.Count > 0 ? chaflInt.Max() : 0);
        return new(p, eje, no, av, voltear, giro, o, z0);
    }

    static int Convexidad(Face f, double[] bp, double[] dir)
    {
        try
        {
            var pr = f.Evaluator.ParamRangeRect;
            double[] prm = { (pr.MinPoint.X + pr.MaxPoint.X) / 2, (pr.MinPoint.Y + pr.MaxPoint.Y) / 2 };
            double[] pt = new double[3], nr = new double[3];
            f.Evaluator.GetPointAtParam(ref prm, ref pt);
            f.Evaluator.GetNormal(ref prm, ref nr);
            var v = Enumerable.Range(0, 3).Select(i => pt[i] - bp[i]).ToArray();
            var t = Enumerable.Range(0, 3).Sum(i => v[i] * dir[i]);
            return Math.Sign(Enumerable.Range(0, 3).Sum(i => (v[i] - t * dir[i]) * nr[i]));
        }
        catch { return 0; }
    }

    static List<double> Distintos(IEnumerable<double> xs)
    {
        var l = new List<double>();
        foreach (var x in xs.OrderBy(x => x)) if (l.Count == 0 || x - l[^1] > Tol) l.Add(x);
        return l;
    }

    static string Tipo(object g) => g switch
    {
        Cylinder => "cilindro no paralelo al eje", Cone => "cono no coaxial", Plane => "plano no perpendicular al eje",
        Torus => "toro", Sphere => "esfera", _ => "superficie libre",
    };
    static double[] V(UnitVector u) => new[] { u.X, u.Y, u.Z };
    static double[] P(Point p) => new[] { p.X, p.Y, p.Z };
}
