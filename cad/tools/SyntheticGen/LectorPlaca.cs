using Inventor;

namespace SyntheticGen;

/// <summary>
/// Lectura de una placa que el generador no ha modelado (V4, E-056), como <see cref="LectorEje"/> y <see cref="LectorCasquillo"/>:
///  · espesor: la dirección normal a las caras planas mayores;
///  · rejilla de taladros pasantes de 2 filas × N columnas, simétrica (márgenes iguales a los dos lados y paso constante) o,
///    si los taladros no la forman, cada taladro pasante por sus coordenadas (placa general, E-060);
///  · agujero central pasante en el centro de la placa;
///  · cajera rectangular centrada, con su profundidad y el radio de sus rincones;
///  · radio de las cuatro esquinas;
///  · rosca de los taladros, si el modelo la trae (función de taladro roscado o rosca cosmética; un STEP no la trae).
/// Devuelve también la orientación (eje del espesor, lado de la cajera y eje de las filas) para que la copia se gire como
/// espera el builder: espesor en Z con la cajera hacia +Z, filas a lo largo de X y la esquina mínima en el origen.
/// Lo que no encaja en la familia se informa; nunca se inventa un parámetro.
/// </summary>
public static class LectorPlaca
{
    /// <param name="Eje">eje del espesor.</param>
    /// <param name="CajeraHaciaMenos">la cajera se abre hacia el lado negativo del eje del espesor.</param>
    /// <param name="FilasEn">eje a lo largo del cual van las filas de la rejilla (el builder las quiere a lo largo de X).</param>
    /// <param name="Minimo">esquina mínima de la caja de la pieza (cm).</param>
    public sealed record Lectura(PlacaParams? Params, string Eje, IReadOnlyList<string> NoReconocido, IReadOnlyList<string> Avisos,
        bool CajeraHaciaMenos = false, string FilasEn = "X", double[]? Minimo = null);

    const double Tol = 2e-3;   // cm
    static double Mm(double cm) => Math.Round(cm * 10, 2);

    public static Lectura Leer(PartDocument part)
    {
        var cd = part.ComponentDefinition;
        var no = new List<string>(); var av = new List<string>();
        if (cd.SurfaceBodies.Count != 1) return new(null, "?", new[] { $"{cd.SurfaceBodies.Count} sólidos (se espera uno)" }, av);
        var body = cd.SurfaceBodies[1];
        var rb = body.RangeBox; var mn = P(rb.MinPoint); var mx = P(rb.MaxPoint);

        // Espesor: normal de la cara plana de mayor área.
        Face? mayor = null; double aMayor = 0;
        foreach (Face f in body.Faces) if (f.Geometry is Plane && f.Evaluator.Area > aMayor) { mayor = f; aMayor = f.Evaluator.Area; }
        if (mayor == null) return new(null, "?", new[] { "sin caras planas" }, av);
        var nm = V(((Plane)mayor.Geometry).Normal);
        var k = Enumerable.Range(0, 3).MaxBy(i => Math.Abs(nm[i]));
        if (Math.Abs(nm[k]) < 0.9999) return new(null, "?", new[] { "la cara mayor no es perpendicular a X, Y ni Z" }, av);
        var eje = "XYZ"[k].ToString();
        int a1 = k == 0 ? 1 : 0, a2 = k == 2 ? 1 : 2;     // los dos ejes del plano de la placa, en orden
        var T = mx[k] - mn[k];
        bool Paralelo(double[] d) => Math.Abs(Math.Abs(d[k]) - 1) < 1e-4;
        bool Alineado(double[] d) => d.Count(x => Math.Abs(Math.Abs(x) - 1) < 1e-4) == 1;

        var taladros = new List<(double R, double U, double V, Face F)>();       // pasantes
        var ciegos = new List<(double R, double U, double V, double A, double B)>(); // cilindros cóncavos que no atraviesan
        var esquinas = new List<(double R, double U, double V)>();
        var suelos = new List<(Face F, double Z)>();
        // Paredes planas laterales que no están en el contorno exterior: de la cajera, o de un hueco no circular o una
        // entalla (chapa de corte láser, E-111). Caja en el plano de la placa y extensión a lo largo del espesor (cm).
        var paredes = new List<(double U0, double U1, double V0, double V1, double Z0, double Z1)>();
        var entallas = new List<(double R, double U, double V)>();   // cilindros pasantes con un solo bucle (no son taladros)
        foreach (Face f in body.Faces)
        {
            var fr = f.Evaluator.RangeBox; var fa = P(fr.MinPoint); var fb = P(fr.MaxPoint);
            switch (f.Geometry)
            {
                case Plane pl when Paralelo(V(pl.Normal)):
                    var z = P(pl.RootPoint)[k];
                    if (Math.Abs(z - mn[k]) > Tol && Math.Abs(z - mx[k]) > Tol) suelos.Add((f, z));
                    break;
                case Plane pl when Alineado(V(pl.Normal)):
                {
                    // Un canto está en el contorno exterior. Lo demás es una pared interior: de la cajera, o de un hueco no
                    // circular o una entalla, que la familia no tiene (antes se daban todas por cantos y no se informaban).
                    var nv = V(pl.Normal); var ax = Enumerable.Range(0, 3).First(i => Math.Abs(Math.Abs(nv[i]) - 1) < 1e-4);
                    var pos = P(pl.RootPoint)[ax];
                    if (Math.Abs(pos - mn[ax]) > Tol && Math.Abs(pos - mx[ax]) > Tol) paredes.Add((fa[a1], fb[a1], fa[a2], fb[a2], fa[k], fb[k]));
                    break;
                }
                case Cylinder c when Paralelo(V(c.AxisVector)):
                {
                    var bp = P(c.BasePoint);
                    var conv = Convexidad(f, bp, V(c.AxisVector));
                    if (conv > 0) esquinas.Add((c.Radius, bp[a1], bp[a2]));
                    else if (fa[k] - mn[k] < Tol && mx[k] - fb[k] < Tol)
                    {
                        // Un taladro completo tiene dos bucles de aristas (entrada y salida); una entalla semicircular en
                        // el canto, uno solo (E-061): no es un taladro y no cabe en la tabla.
                        int bucles = 2; try { bucles = f.EdgeLoops.Count; } catch { }
                        if (bucles >= 2) taladros.Add((c.Radius, bp[a1], bp[a2], f));
                        else entallas.Add((c.Radius, bp[a1], bp[a2]));
                    }
                    else ciegos.Add((c.Radius, bp[a1], bp[a2], fa[k], fb[k]));
                    break;
                }
                default:
                    no.Add($"{Tipo(f.Geometry)} en ({Mm(fa[a1] - mn[a1])}–{Mm(fb[a1] - mn[a1])}, {Mm(fa[a2] - mn[a2])}–{Mm(fb[a2] - mn[a2])}) mm");
                    break;
            }
        }
        double L1 = mx[a1] - mn[a1], L2 = mx[a2] - mn[a2];
        double c1 = (mn[a1] + mx[a1]) / 2, c2 = (mn[a2] + mx[a2]) / 2;

        // Taladros pasantes: el central (en el centro de la placa) y la rejilla (el grupo de radio con más taladros).
        double? dc = null;
        var central = taladros.Where(t => Math.Abs(t.U - c1) < Tol && Math.Abs(t.V - c2) < Tol).ToList();
        if (central.Count == 1) dc = Mm(2 * central[0].R);
        var resto = taladros.Except(central).ToList();
        // Rosca de cada cara: función de taladro roscado (con su broca: Inventor modela el diámetro menor de la rosca) o
        // rosca cosmética.
        var roscaCara = new Dictionary<Face, (string Rosca, double? Broca)>();
        try
        {
            foreach (HoleFeature h in cd.Features.HoleFeatures)
                if (h.Tapped)
                {
                    var ti = (HoleTapInfo)h.TapInfo;
                    double? bd = ti.TapDrillDiameter is double b0 && b0 > 0 ? Math.Round(b0, 2) : null;
                    foreach (Face f in h.Faces) roscaCara[f] = (Designacion(ti.ThreadDesignation), bd);
                }
            foreach (ThreadFeature th in cd.Features.ThreadFeatures)
                foreach (Face f in th.Faces)
                    if (!roscaCara.ContainsKey(f)) roscaCara[f] = (Designacion(((ThreadInfo)th.ThreadInfo).ThreadDesignation), null);
        }
        catch { av.Add("no se pudo consultar la rosca de los taladros"); }

        // Rejilla de 2 filas × N simétrica, si los taladros la forman. Si no, placa general (E-060): cada taladro por sus
        // coordenadas desde la esquina mínima.
        string? noRejilla = null;
        var rej = new List<(double R, double U, double V, Face F)>();
        string filasEn = "XYZ"[a1].ToString(); var cols = new List<double>(); var filas = new List<double>();
        double largo = L1, ancho = L2, lo1 = mn[a1], lo2 = mn[a2], mX = 0, mY = 0;
        var pasos = new List<double>();
        var grupos = resto.GroupBy(t => Math.Round(t.R, 4)).ToList();
        if (resto.Count == 0) noRejilla = "sin taladros fuera del centro";
        else if (grupos.Count > 1) noRejilla = $"taladros de {grupos.Count} diámetros distintos";
        else
        {
            rej = grupos[0].ToList();
            var us = Distintos(rej.Select(t => t.U)); var vs = Distintos(rej.Select(t => t.V));
            // Filas: el eje con dos coordenadas distintas. Con 2 × 2 se deja la orientación como está (filas a lo largo de a1).
            if (vs.Count == 2 && us.Count >= 2) { cols = us; filas = vs; }
            else if (us.Count == 2 && vs.Count >= 2) { filasEn = "XYZ"[a2].ToString(); cols = vs; filas = us; largo = L2; ancho = L1; lo1 = mn[a2]; lo2 = mn[a1]; }
            else noRejilla = $"los {rej.Count} taladros no forman una rejilla de 2 filas";
            if (noRejilla == null && rej.Count != cols.Count * 2) noRejilla = $"rejilla incompleta ({rej.Count} taladros para {cols.Count} × 2 posiciones)";
            if (noRejilla == null)
            {
                pasos = cols.Zip(cols.Skip(1), (x, y) => y - x).ToList();
                if (pasos.Any(q => Math.Abs(q - pasos[0]) > Tol)) noRejilla = "columnas con pasos distintos";
            }
            if (noRejilla == null)
            {
                mX = cols[0] - lo1; mY = filas[0] - lo2;
                double mXd = lo1 + largo - cols[^1], mYd = lo2 + ancho - filas[1];
                if (Math.Abs(mX - mXd) > Tol || Math.Abs(mY - mYd) > Tol) noRejilla = $"rejilla no centrada (márgenes {Mm(mX)}/{Mm(mXd)} y {Mm(mY)}/{Mm(mYd)} mm)";
            }
        }
        string? rosca = null; double? broca = null; List<TaladroXY>? general = null;
        if (noRejilla == null)
            foreach (var t in rej)
                if (roscaCara.TryGetValue(t.F, out var rc)) { rosca = rc.Rosca; broca = rc.Broca ?? broca; }
        if (noRejilla != null)
        {
            av.Add($"{noRejilla}: se describe cada taladro por sus coordenadas (placa general)");
            filasEn = L2 > L1 + Tol ? "XYZ"[a2].ToString() : "XYZ"[a1].ToString();   // el lado largo, a lo largo de X
            largo = L1; ancho = L2;
            general = resto.Select(t => roscaCara.TryGetValue(t.F, out var rc)
                    ? new TaladroXY(Mm(t.U - mn[a1]), Mm(t.V - mn[a2]), rc.Broca ?? Mm(2 * t.R), rc.Rosca)
                    : new TaladroXY(Mm(t.U - mn[a1]), Mm(t.V - mn[a2]), Mm(2 * t.R)))
                .OrderBy(h => h.X).ThenBy(h => h.Y).ToList();
        }

        // Cajera: un único suelo intermedio, centrado; su caja da largo y ancho, la profundidad se mide desde la cara de entrada.
        double? cl = null, cw = null, cp = null, cr = null; var haciaMenos = false;
        if (suelos.Count > 1) no.Add($"{suelos.Count} suelos intermedios (la familia admite una cajera)");
        if (suelos.Count >= 1)
        {
            var (fs, zs) = suelos[0];
            var sr = fs.Evaluator.RangeBox; var sa = P(sr.MinPoint); var sb = P(sr.MaxPoint);
            var n = Normal(fs);
            haciaMenos = n[k] < 0;
            var dCentro = Math.Abs((sa[a1] + sb[a1]) / 2 - c1) + Math.Abs((sa[a2] + sb[a2]) / 2 - c2);
            if (dCentro > Tol) no.Add("cajera no centrada en la placa");
            else
            {
                var lc1 = sb[a1] - sa[a1]; var lc2 = sb[a2] - sa[a2];
                (cl, cw) = filasEn == "XYZ"[a1].ToString() ? (Mm(lc1), Mm(lc2)) : (Mm(lc2), Mm(lc1));
                cp = Mm(haciaMenos ? zs - mn[k] : mx[k] - zs);
                var rincones = ciegos.Where(c => Math.Abs(c.A - Math.Min(zs, haciaMenos ? mn[k] : mx[k])) < Tol || Math.Abs(c.B - Math.Max(zs, haciaMenos ? mn[k] : mx[k])) < Tol).ToList();
                var radios = Distintos(rincones.Select(c => c.R));
                if (radios.Count == 1 && rincones.Count == 4) cr = Mm(radios[0]);
                else if (rincones.Count > 0) no.Add($"{rincones.Count} rincones de cajera con {radios.Count} radios (se esperan 4 iguales)");
                ciegos = ciegos.Except(rincones).ToList();
            }
        }
        foreach (var c in ciegos) no.Add($"taladro ciego Ø{Mm(2 * c.R)} en ({Mm(c.U - mn[a1])}, {Mm(c.V - mn[a2])}) mm");

        // Paredes interiores (E-111). Las de una cajera no atraviesan la placa y caen dentro de la caja de su suelo (la cajera
        // ya se ha leído o informado). Las demás se agrupan por contacto: cada grupo es un hueco no circular o, si llega al
        // contorno, una entalla o pestaña del canto. Antes se tomaban todas por cantos y la placa salía «reconocida por
        // completo» sin acotar sus ventanas ni sus entallas (12 de 58 placas reales, E-111).
        var cajas = suelos.Select(s => { var r = s.F.Evaluator.RangeBox; return (A: P(r.MinPoint), B: P(r.MaxPoint)); }).ToList();
        bool Pasante(double z0, double z1) => z0 - mn[k] < Tol && mx[k] - z1 < Tol;
        var sueltas = paredes.Where(w => Pasante(w.Z0, w.Z1) || !cajas.Any(cj =>
            w.U0 > cj.A[a1] - Tol && w.U1 < cj.B[a1] + Tol && w.V0 > cj.A[a2] - Tol && w.V1 < cj.B[a2] + Tol)).ToList();
        // Cada grupo junta sus paredes y los arcos de sus esquinas o extremos (cilindros pasantes de un solo bucle), que
        // separan las paredes de una ventana con radios (E-121: sin ellos, una ventana redondeada salía en cuatro trozos).
        var grupos2 = sueltas.Select(w => (w.U0, w.U1, w.V0, w.V1, w.Z0, w.Z1, Paredes: new List<int> { sueltas.IndexOf(w) }, Arcos: new List<int>())).ToList();
        for (var i = 0; i < entallas.Count; i++)
        {
            var e = entallas[i];
            grupos2.Add((e.U - e.R, e.U + e.R, e.V - e.R, e.V + e.R, mn[k], mx[k], new List<int>(), new List<int> { i }));
        }
        for (var unido = true; unido;)          // une cajas que se tocan hasta que no quede ninguna por unir
        {
            unido = false;
            for (var i = 0; i < grupos2.Count && !unido; i++)
                for (var j = i + 1; j < grupos2.Count && !unido; j++)
                {
                    var (g, h) = (grupos2[i], grupos2[j]);
                    if (g.U0 <= h.U1 + Tol && h.U0 <= g.U1 + Tol && g.V0 <= h.V1 + Tol && h.V0 <= g.V1 + Tol)
                    {
                        grupos2[i] = (Math.Min(g.U0, h.U0), Math.Max(g.U1, h.U1), Math.Min(g.V0, h.V0), Math.Max(g.V1, h.V1), Math.Min(g.Z0, h.Z0), Math.Max(g.Z1, h.Z1),
                                      g.Paredes.Concat(h.Paredes).ToList(), g.Arcos.Concat(h.Arcos).ToList());
                        grupos2.RemoveAt(j); unido = true;
                    }
                }
        }
        // Ventanas, colisos y entallas rectangulares (E-121): se reconocen y van a la tabla de taladros. Lo demás se informa.
        var ventanas = new List<VentanaPlaca>(); var entallasCanto = new List<EntallaPlaca>();
        var placa = (mn[a1], mx[a1], mn[a2], mx[a2]);
        foreach (var g in grupos2)
        {
            if (g.Paredes.Count == 0)
            {
                // Un arco suelto es una entalla circular en el canto (E-061).
                foreach (var i in g.Arcos) no.Add($"entalla circular Ø{Mm(2 * entallas[i].R)} en el canto ({Mm(entallas[i].U - mn[a1])}, {Mm(entallas[i].V - mn[a2])}) mm");
                continue;
            }
            var pg = g.Paredes.Select(i => new Planos.Geometria.Recortes.Pared(sueltas[i].U0, sueltas[i].U1, sueltas[i].V0, sueltas[i].V1)).ToList();
            var ag = g.Arcos.Select(i => (entallas[i].U, entallas[i].V, entallas[i].R)).ToList();
            var hueco = Pasante(g.Z0, g.Z1) ? Planos.Geometria.Recortes.Clasificar(pg, ag, placa, Tol) : null;
            // Esquina escalonada (E-122): el hueco entre una pestaña y el primer diente de una chapa de unión por dientes son
            // varias esquinas recortadas anidadas en la misma esquina de la placa.
            if (hueco == null && Pasante(g.Z0, g.Z1) && Planos.Geometria.Recortes.Escalera(pg, ag, placa, Tol) is { } escalera)
            {
                foreach (var h in escalera)
                    entallasCanto.Add(new EntallaPlaca(h.Canto!, Mm(h.X - mn[a1]), Mm(h.Y - mn[a2]), Mm(h.W), Mm(h.H), Mm(h.R)));
                continue;
            }
            switch (hueco)
            {
                case { Tipo: "ventana" or "coliso" } h:
                    ventanas.Add(new VentanaPlaca(h.Tipo, Mm(h.X - mn[a1]), Mm(h.Y - mn[a2]), Mm(h.W), Mm(h.H), Mm(h.R)));
                    break;
                case { Tipo: "entalla" or "esquina" } h:
                    entallasCanto.Add(new EntallaPlaca(h.Canto!, Mm(h.X - mn[a1]), Mm(h.Y - mn[a2]), Mm(h.W), Mm(h.H), Mm(h.R)));
                    break;
                default:
                    var enCanto = g.U0 - mn[a1] < Tol || mx[a1] - g.U1 < Tol || g.V0 - mn[a2] < Tol || mx[a2] - g.V1 < Tol;
                    no.Add($"{(enCanto ? "entalla o pestaña en el canto" : "hueco no circular")} en ({Mm(g.U0 - mn[a1])}–{Mm(g.U1 - mn[a1])}, "
                           + $"{Mm(g.V0 - mn[a2])}–{Mm(g.V1 - mn[a2])}) mm" + (Pasante(g.Z0, g.Z1) ? "" : $", de {Mm(g.Z1 - g.Z0)} mm de profundidad"));
                    break;
            }
        }
        // Con huecos, la placa lleva tabla: si sus taladros formaban una rejilla, se describen por coordenadas (placa general).
        if ((ventanas.Count > 0 || entallasCanto.Count > 0) && general == null)
        {
            filasEn = L2 > L1 + Tol ? "XYZ"[a2].ToString() : "XYZ"[a1].ToString();
            largo = L1; ancho = L2;
            general = resto.Select(t => roscaCara.TryGetValue(t.F, out var rc)
                    ? new TaladroXY(Mm(t.U - mn[a1]), Mm(t.V - mn[a2]), rc.Broca ?? Mm(2 * t.R), rc.Rosca)
                    : new TaladroXY(Mm(t.U - mn[a1]), Mm(t.V - mn[a2]), Mm(2 * t.R)))
                .OrderBy(h => h.X).ThenBy(h => h.Y).ToList();
            rosca = null;
        }

        // Radio de esquina: cuatro cilindros convexos iguales, cada uno tangente a dos cantos.
        double? re = null;
        if (esquinas.Count > 0)
        {
            var radios = Distintos(esquinas.Select(e => e.R));
            var enEsquina = esquinas.All(e => (Math.Abs(e.U - mn[a1] - e.R) < Tol || Math.Abs(mx[a1] - e.U - e.R) < Tol)
                                           && (Math.Abs(e.V - mn[a2] - e.R) < Tol || Math.Abs(mx[a2] - e.V - e.R) < Tol));
            if (esquinas.Count == 4 && radios.Count == 1 && enEsquina) re = Mm(radios[0]);
            else no.Add($"{esquinas.Count} redondeos exteriores con {radios.Count} radios (se esperan 4 esquinas iguales)");
        }

        if (rosca == null && (general == null || general.All(h => h.Rosca == null))
            && System.IO.Path.GetExtension(part.FullFileName).ToLowerInvariant() is ".stp" or ".step")
            av.Add("un STEP no trae las roscas: comprobar si algún taladro es roscado");
        var p = general == null
            ? new PlacaParams(Mm(largo), Mm(ancho), Mm(T), cols.Count, Mm(mX), Mm(pasos.Count > 0 ? pasos[0] : 0), Mm(mY),
                broca ?? Mm(2 * rej[0].R), dc, cl, cw, cp, re, cr, rosca)
            : new PlacaParams(Mm(largo), Mm(ancho), Mm(T), 0, 0, 0, 0,
                general.GroupBy(h => h.D).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault(), dc, cl, cw, cp, re, cr, null, general,
                ventanas.Count > 0 ? ventanas : null, entallasCanto.Count > 0 ? entallasCanto : null);
        return new(p, eje, no, av, haciaMenos, filasEn, mn);
    }

    /// <summary>«M8x1.25» → «M8» (el generador guarda la métrica; el paso grueso sale de ella).</summary>
    static string Designacion(string d)
    {
        var x = d.IndexOfAny(new[] { 'x', 'X', '×' });
        return (x > 0 ? d[..x] : d).Trim();
    }

    /// <summary>+1 si la cara cilíndrica es convexa (la normal apunta hacia fuera del eje), −1 si es cóncava.</summary>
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

    static double[] Normal(Face f)
    {
        var pr = f.Evaluator.ParamRangeRect;
        double[] prm = { (pr.MinPoint.X + pr.MaxPoint.X) / 2, (pr.MinPoint.Y + pr.MaxPoint.Y) / 2 }, nr = new double[3];
        f.Evaluator.GetNormal(ref prm, ref nr);
        return nr;
    }

    static List<double> Distintos(IEnumerable<double> xs)
    {
        var l = new List<double>();
        foreach (var x in xs.OrderBy(x => x)) if (l.Count == 0 || x - l[^1] > Tol) l.Add(x);
        return l;
    }

    static string Tipo(object g) => g switch
    {
        Cylinder => "cilindro no perpendicular a la placa", Cone => "cono", Plane => "plano inclinado",
        Torus => "toro", Sphere => "esfera", _ => "superficie libre",
    };
    static double[] V(UnitVector u) => new[] { u.X, u.Y, u.Z };
    static double[] P(Point p) => new[] { p.X, p.Y, p.Z };
}
