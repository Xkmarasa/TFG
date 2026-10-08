using Inventor;

namespace SyntheticGen;

/// <summary>
/// Lectura de un eje que el generador no ha modelado (V4/V9, E-051): a partir de la B-rep de la pieza en Inventor (un
/// .ipt o un STEP importado) obtiene los <see cref="EjeParams"/> de la familia, para que el plano se haga con el mismo
/// pipeline que los sintéticos. Reconoce:
///  · tramos: cilindros coaxiales exteriores, limitados por los planos de los hombros y los extremos;
///  · chaflanes de los extremos (conos coaxiales a 45°) y redondeos de los rincones (toros coaxiales);
///  · ranura DIN 471: cilindro coaxial estrecho (≤ 3 mm) entre dos mitades del mismo tramo;
///  · chavetero: fondo plano paralelo al eje y dos cilindros de extremo perpendiculares al eje;
///  · rosca exterior en el extremo derecho, si la pieza tiene la función de rosca de Inventor (un STEP no la trae).
/// Lo que no reconoce lo devuelve en <see cref="Lectura.NoReconocido"/>: nunca inventa un parámetro. Los ajustes (h6) no
/// están en la geometría, así que el tramo de ajuste queda sin fijar (−1) y se indica al revisar el plano.
/// </summary>
public static class LectorEje
{
    /// <param name="HaciaChavetero">dirección (unitaria, perpendicular al eje) del eje hacia el fondo del chavetero; null si
    /// no hay chavetero. El builder lo espera hacia +Y.</param>
    public sealed record Lectura(EjeParams? Params, string Eje, IReadOnlyList<string> NoReconocido, IReadOnlyList<string> Avisos,
        double[]? HaciaChavetero = null);

    const double Tol = 2e-3;      // cm (0,02 mm)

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
        if (eje != "X") av.Add($"eje de revolución en {eje}: el plano necesita una vista con ese eje en horizontal");
        var o = P(mayor.C.BasePoint);
        double Dist(double[] p) => Math.Sqrt(Enumerable.Range(0, 3).Where(j => j != k).Sum(j => (p[j] - o[j]) * (p[j] - o[j])));
        bool Paralelo(double[] d) => Math.Abs(Math.Abs(d[k]) - 1) < 1e-4;
        bool Perpendicular(double[] d) => Math.Abs(d[k]) < 1e-4;
        (double A, double B) Rango(Face f) { var rb = f.Evaluator.RangeBox; return (P(rb.MinPoint)[k], P(rb.MaxPoint)[k]); }
        double RadioMax(Face f) => RadioMaxCaja(f, k, o);
        var rbody = body.RangeBox; var t0 = P(rbody.MinPoint)[k]; var tN = P(rbody.MaxPoint)[k];

        var coax = new List<(double R, double A, double B)>();
        var perpCil = new List<(double R, double T, double[] Dir)>();
        var planosPerp = new List<double>();
        var planosPar = new List<(double H, double[] N, double A, double B)>();
        var conos = new List<(double A, double B, double Ang, double RMax)>();
        var toros = new List<double>();
        foreach (Face f in body.Faces)
        {
            var (a, b) = Rango(f);
            switch (f.Geometry)
            {
                case Cylinder c when Paralelo(V(c.AxisVector)) && Dist(P(c.BasePoint)) < Tol:
                    coax.Add((c.Radius, a, b)); break;
                case Cylinder c when Perpendicular(V(c.AxisVector)):
                    perpCil.Add((c.Radius, P(c.BasePoint)[k], V(c.AxisVector))); break;
                case Plane pl when Paralelo(V(pl.Normal)):
                    planosPerp.Add(P(pl.RootPoint)[k]); break;
                case Plane pl when Perpendicular(V(pl.Normal)):
                {
                    var n = V(pl.Normal); var r0 = P(pl.RootPoint);
                    var sd = Enumerable.Range(0, 3).Sum(j => (r0[j] - o[j]) * n[j]);
                    var haciaFuera = n.Select(x => sd < 0 ? -x : x).ToArray();   // del eje hacia el plano
                    planosPar.Add((Math.Abs(sd), haciaFuera, a, b)); break;
                }
                case Cone cn when Paralelo(V(cn.AxisVector)) && Dist(P(cn.BasePoint)) < Tol:
                    conos.Add((a, b, cn.HalfAngle * 180 / Math.PI, RadioMax(f))); break;
                case Torus tr when Paralelo(V(tr.AxisVector)) && Dist(P(tr.CenterPoint)) < Tol:
                    toros.Add(Math.Abs(tr.MinorRadius)); break;   // negativo en los toros cóncavos (redondeos)
                default:
                    no.Add($"{TipoSuperficie(f.Geometry)} en {Mm(a - t0)}–{Mm(b - t0)} mm"); break;
            }
        }

        // Agujeros interiores: un cilindro coaxial que se solapa a lo largo del eje con otro mayor está dentro de él (tubo,
        // casquillo). La familia eje no los tiene: se informan y no cuentan como tramos.
        foreach (var c in coax.ToList())
            if (coax.Any(d => d.R > c.R + Tol && Math.Min(c.B, d.B) - Math.Max(c.A, d.A) > Tol))
            {
                no.Add($"agujero interior Ø{Mm(2 * c.R)} en {Mm(c.A - t0)}–{Mm(c.B - t0)} mm (fuera de la familia eje)");
                coax.Remove(c);
            }
        // Ranura DIN 471: cilindro estrecho entre dos mitades del mismo radio, que acaban y empiezan en sus flancos.
        coax.Sort((x, y) => x.A.CompareTo(y.A));
        var ranuras = new List<(double R, double A, double B, double RTramo)>();
        foreach (var g in coax.ToList())
        {
            if (g.B - g.A > 0.3) continue;
            var izq = coax.FirstOrDefault(c => Math.Abs(c.B - g.A) < Tol && c.R > g.R + Tol);
            var der = coax.FirstOrDefault(c => Math.Abs(c.A - g.B) < Tol && Math.Abs(c.R - izq.R) < Tol);
            if (izq == default || der == default) continue;
            ranuras.Add((g.R, g.A, g.B, izq.R));
            coax.Remove(g);
        }
        // Tramos: cilindros coaxiales seguidos del mismo radio (separados por una ranura) son un solo tramo.
        var tramosR = new List<(double R, double A, double B)>();
        foreach (var c in coax.OrderBy(c => c.A))
        {
            if (tramosR.Count > 0 && Math.Abs(tramosR[^1].R - c.R) < Tol && c.A - tramosR[^1].B < 0.31)
                tramosR[^1] = (c.R, tramosR[^1].A, Math.Max(tramosR[^1].B, c.B));
            else tramosR.Add(c);
        }
        if (tramosR.Count < 1) return new(null, eje, no.Append("sin tramos cilíndricos exteriores").ToList(), av);   // una barra es un eje de un tramo

        // Límites de cada tramo: los extremos de la pieza y el plano del hombro entre dos tramos (con redondeo, el cilindro
        // menor acaba antes del hombro; el plano marca el escalón).
        var limites = new List<double> { t0 };
        for (var i = 0; i < tramosR.Count - 1; i++)
        {
            var lo = Math.Min(tramosR[i].B, tramosR[i + 1].A) - Tol; var hi = Math.Max(tramosR[i].B, tramosR[i + 1].A) + Tol;
            var hombro = planosPerp.Where(t => t >= lo && t <= hi).DefaultIfEmpty(double.NaN).First();
            if (double.IsNaN(hombro))
            {
                hombro = (tramosR[i].B + tramosR[i + 1].A) / 2;
                av.Add($"sin plano de hombro entre los tramos {i + 1} y {i + 2} (¿transición cónica?): se toma el punto medio");
            }
            limites.Add(hombro);
        }
        limites.Add(tN);
        var tramos = tramosR.Select((t, i) => new Tramo(Mm(2 * t.R), Mm(limites[i + 1] - limites[i]))).ToList();
        int TramoEn(double t) => Enumerable.Range(0, tramos.Count).FirstOrDefault(i => t >= limites[i] - Tol && t <= limites[i + 1] + Tol);

        // Chaflanes: conos a 45° que tocan un extremo.
        // Un chaflán exterior llega al radio del tramo extremo; el de la boca de un agujero interior, no.
        var chafIzq = conos.FirstOrDefault(c => Math.Abs(c.A - t0) < Tol && Math.Abs(c.RMax - tramosR[0].R) < Tol);
        var chafDer = conos.FirstOrDefault(c => Math.Abs(c.B - tN) < Tol && Math.Abs(c.RMax - tramosR[^1].R) < Tol);
        double chaflan = 0;
        foreach (var c in new[] { chafIzq, chafDer }.Where(c => c != default))
        {
            if (Math.Abs(c.Ang - 45) > 0.5) av.Add($"chaflán de {c.Ang:0.#}° (el generador acota c×45°)");
            chaflan = Math.Max(chaflan, Mm(c.B - c.A));
        }
        if ((chafIzq == default) != (chafDer == default)) av.Add("chaflán solo en un extremo");
        foreach (var c in conos.Where(c => c != chafIzq && c != chafDer)) no.Add($"cono interior en {Mm(c.A - t0)}–{Mm(c.B - t0)} mm");

        var redondeo = toros.Count > 0 ? Mm(toros.GroupBy(r => Math.Round(r, 4)).MaxBy(g => g.Count())!.Key) : 0;
        if (toros.Select(r => Math.Round(r, 4)).Distinct().Count() > 1) av.Add("redondeos de radios distintos: se toma el más frecuente");

        // Chavetero: fondo paralelo al eje + cilindros de extremo perpendiculares al eje, con el eje en la dirección del fondo.
        Chavetero? ch = null; double[]? haciaChavetero = null;
        var usadosPar = new HashSet<int>();
        foreach (var (fondo, idx) in planosPar.Select((p, i) => (p, i)))
        {
            var extremos = perpCil.Where(c => Math.Abs(Math.Abs(Enumerable.Range(0, 3).Sum(j => c.Dir[j] * fondo.N[j])) - 1) < 1e-4).ToList();
            if (extremos.Count < 2 || ch != null) continue;
            var rb = extremos.Max(c => c.R);
            var ta = extremos.Min(c => c.T); var tb = extremos.Max(c => c.T);
            var tc = (ta + tb) / 2; var tr = TramoEn(tc);
            // Un chavetero de extremos redondos: el fondo va justo de un extremo al otro y queda por debajo de la superficie
            // del tramo. Si no (caras de un hexágono, planos de apoyo…), no es un chavetero.
            if (tramosR[tr].R - fondo.H <= Tol || Math.Abs(fondo.A - (ta - rb)) > 0.05 || Math.Abs(fondo.B - (tb + rb)) > 0.05) continue;
            var largo = Mm(tb - ta + 2 * rb);
            ch = new Chavetero(tr, Mm(2 * rb), Mm(tramosR[tr].R - fondo.H), largo, Mm(ta - rb - t0));
            haciaChavetero = fondo.N;
            usadosPar.Add(idx);
            // las paredes laterales del chavetero son planos paralelos al eje dentro de su tramo axial
            foreach (var (pp, j) in planosPar.Select((p, i) => (p, i)))
                if (pp.A >= ta - rb - Tol && pp.B <= tb + rb + Tol) usadosPar.Add(j);
            var tabla = Eje.Chaveta(tramos[tr].D);
            if (tabla is not { } t || Math.Abs(t.b - ch.B) > 0.01 || Math.Abs(t.t1 - ch.T1) > 0.01)
                av.Add($"chavetero {ch.B}×{ch.T1} fuera de la tabla DIN 6885-1 para Ø{tramos[tr].D}");
            if (eje == "X" && fondo.N[1] < 0.9999) av.Add("chavetero no orientado hacia +Y: en el alzado no se ve en la silueta");
        }
        foreach (var (pp, j) in planosPar.Select((p, i) => (p, i)))
            if (!usadosPar.Contains(j)) no.Add($"plano paralelo al eje a {Mm(pp.H)} mm del eje (¿entrecaras o plano?) en {Mm(pp.A - t0)}–{Mm(pp.B - t0)} mm");
        if (ch == null)
            foreach (var c in perpCil) no.Add($"cilindro perpendicular al eje (Ø{Mm(2 * c.R)}, ¿taladro transversal?) en {Mm(c.T - t0)} mm");

        Ranura? ranura = null;
        foreach (var g in ranuras)
        {
            var tr = TramoEn((g.A + g.B) / 2);
            if (ranura != null) { no.Add($"segunda ranura en {Mm(g.A - t0)} mm"); continue; }
            ranura = new Ranura(tr, Mm(g.A - t0), Mm(2 * g.R), Mm(g.B - g.A));
        }

        // Rosca: función de rosca de Inventor en el último tramo.
        string? rosca = null;
        try
        {
            foreach (ThreadFeature tf in cd.Features.ThreadFeatures)
            {
                var desig = tf.ThreadInfo.ThreadDesignation;
                var cara = tf.Faces.Count > 0 ? tf.Faces[1] : null;
                var tc = cara != null ? (Rango(cara).A + Rango(cara).B) / 2 : double.NaN;
                if (!double.IsNaN(tc) && TramoEn(tc) == tramos.Count - 1) rosca = desig;
                else av.Add($"rosca {desig} fuera del extremo derecho: se acota como Ø");
            }
        }
        catch { }

        if (planosPerp.Count(t => Math.Abs(t - t0) < Tol) == 0 && chafIzq == default) av.Add("extremo izquierdo sin cara plana");
        av.Add("los ajustes no están en la geometría: el tramo de ajuste (h6) se indica al revisar el plano");
        var p = new EjeParams(tramos, chaflan, redondeo, ch, -1, ranura, rosca,
            SinChaflanIzq: chaflan > 0 && chafIzq == default, SinChaflanDer: chaflan > 0 && chafDer == default);
        return new(p, eje, no, av, haciaChavetero);
    }

    /// <summary>Distancia máxima de la cara al eje, desde su caja: en las dos direcciones perpendiculares al eje.</summary>
    static double RadioMaxCaja(Face f, int k, double[] o)
    {
        var rb = f.Evaluator.RangeBox; var a = P(rb.MinPoint); var b = P(rb.MaxPoint);
        return Enumerable.Range(0, 3).Where(j => j != k).Select(j => Math.Max(Math.Abs(a[j] - o[j]), Math.Abs(b[j] - o[j]))).Max();
    }

    static string TipoSuperficie(object g) => g switch
    {
        Cylinder => "cilindro no coaxial",
        Cone => "cono no coaxial",
        Plane => "plano inclinado",
        Torus => "toro no coaxial",
        Sphere => "esfera",
        _ => "superficie libre",
    };

    static double[] V(UnitVector u) => new[] { u.X, u.Y, u.Z };
    static double[] P(Point p) => new[] { p.X, p.Y, p.Z };
}
