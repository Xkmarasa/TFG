using Inventor;
using static SyntheticGen.Inv;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Piezas sintéticas variadas para entrenar el reconocimiento de elementos (V9, E-054): <c>--piezas-aleatorias &lt;n&gt;
/// &lt;carpeta&gt; [semilla]</c>. Cada pieza parte del modelo de una familia con parámetros al azar y le añade entre uno y tres
/// elementos de otras familias: chaveteros interiores en bridas y casquillos, ranuras exteriores en tubos y discos, taladros
/// transversales y axiales en ejes, colisos, taladros laterales y chaflanes de canto en placas y escuadras. Así cada clase
/// aparece en varias familias y el modelo no puede aprender «chavetero = eje».
/// Solo se guardan los .ipt (no hacen falta planos): las caras se etiquetan con el nombre de la función que las crea.
/// </summary>
public static class PiezasAleatorias
{
    public static void Run(Application app, int n, string outDir, int semilla, Action<string> log)
    {
        Directory.CreateDirectory(outDir);
        var rnd = new Random(semilla);
        int ok = 0, extras = 0;
        for (var i = 1; i <= n; i++)
        {
            var fam = rnd.Next(5);
            var id = $"ALE-{"EBPCS"[fam]}-{i:0000}";
            var path = Path.Combine(outDir, id + ".ipt");
            PartDocument? doc = null;
            try
            {
                var r2 = new Random(rnd.Next());
                doc = fam switch
                {
                    0 => Eje.BuildPart(app, Eje.Sample(r2), path, log),
                    1 => Brida.BuildPart(app, Brida.Sample(r2), path, log),
                    2 => Placa.BuildPart(app, Placa.Sample(r2), path, log),
                    3 => Casquillo.BuildPart(app, Casquillo.Sample(r2), path, log),
                    _ => Escuadra.BuildPart(app, Escuadra.Sample(r2), path, log),
                };
                var cd = doc.ComponentDefinition;
                var menu = fam switch
                {
                    0 => new Action<PartDocument, Random>[] { TaladroTransversal, TaladroAxial, ChaflanCantos },
                    1 => new Action<PartDocument, Random>[] { ChaveteroInteriorZ, RanuraExteriorZ, TaladroRadialZ },
                    2 => new Action<PartDocument, Random>[] { ColisoSuperior, TaladroLateral, ChaflanCantos },
                    3 => new Action<PartDocument, Random>[] { ChaveteroInteriorX, RanuraExteriorX, ChaflanCantos },
                    _ => new Action<PartDocument, Random>[] { ChaflanCantos, TaladroLateral, ColisoSuperior },
                };
                var k = 1 + rnd.Next(3);
                foreach (var f in menu.OrderBy(_ => rnd.Next()).Take(k))
                {
                    var v0 = cd.MassProperties.Volume;
                    try { f(doc, rnd); doc.Update(); if (cd.MassProperties.Volume < v0 - 1e-9) extras++; }
                    catch (Exception ex) { log($"    · {id} {f.Method.Name}: {ex.Message}"); }
                }
                doc.Save();
                ok++;
                if (i % 20 == 0) log($"  {i}/{n}");
            }
            catch (Exception ex) { log($"  ✗ {id}: {ex.Message}"); }
            finally { try { doc?.Close(true); } catch { } Inv.Liberar(app); }
        }
        log($"Piezas aleatorias: {ok}/{n} guardadas, {extras} elementos añadidos");
    }

    static (double[] Min, double[] Max) Caja(PartDocument d)
    {
        var rb = d.ComponentDefinition.SurfaceBodies[1].RangeBox;
        return (new[] { rb.MinPoint.X, rb.MinPoint.Y, rb.MinPoint.Z }, new[] { rb.MaxPoint.X, rb.MaxPoint.Y, rb.MaxPoint.Z });
    }

    static TransientGeometry Tg(PartDocument d) => ((Application)d.Parent).TransientGeometry;

    static readonly bool Depurar = System.Environment.GetEnvironmentVariable("SYNTHGEN_DEPURAR") == "1";

    /// <summary>
    /// Corte de un perfil probando las dos direcciones; falla si no quita material. Al borrar un intento fallido se conserva
    /// el boceto (si no, Inventor lo borra con la función y la otra dirección ya no puede probarse) y el perfil se vuelve a
    /// crear en cada intento, porque un intento fallido lo deja inservible.
    /// </summary>
    internal static void Cortar(PartComponentDefinition cd, Profile prof, string? prof_mm, string nombre, bool simetrico = false)
    {
        var v0 = cd.MassProperties.Volume;
        var sk = prof.Parent as PlanarSketch;
        var dirs = simetrico ? new[] { PartFeatureExtentDirectionEnum.kSymmetricExtentDirection }
            : new[] { PartFeatureExtentDirectionEnum.kNegativeExtentDirection, PartFeatureExtentDirectionEnum.kPositiveExtentDirection };
        var primero = true;
        // Si la profundidad dada falla en las dos direcciones, se prueba «a través de todo» (Inventor rechaza a veces un
        // corte por distancia que sí acepta pasante).
        var intentos = dirs.Select(x => (Dir: x, Mm: prof_mm)).Concat(prof_mm == null ? Array.Empty<(PartFeatureExtentDirectionEnum, string?)>() : dirs.Select(x => (x, (string?)null)));
        foreach (var (dir, mm) in intentos)
        {
            var n0 = cd.Features.Count;
            try
            {
                if (!primero && sk != null) prof = sk.Profiles.AddForSolid();
                primero = false;
                var def = cd.Features.ExtrudeFeatures.CreateExtrudeDefinition(prof, PartFeatureOperationEnum.kCutOperation);
                if (mm == null) def.SetThroughAllExtent(dir); else def.SetDistanceExtent(mm, dir);
                var ex = cd.Features.ExtrudeFeatures.Add(def);
                ((PartDocument)cd.Document).Update();       // tras un intento fallido el volumen puede quedar desfasado
                if (cd.MassProperties.Volume < v0 - 1e-9) { ex.Name = nombre; return; }
                ex.Delete(true);
                if (Depurar) Console.Error.WriteLine($"      [{nombre} {dir} {mm ?? "pasante"}] no quita material");
            }
            catch (Exception e)
            {
                // Un Add fallido puede dejar la función, con errores, en el árbol: se quita para no bloquear el siguiente intento.
                if (Depurar) Console.Error.WriteLine($"      [{nombre} {dir} {mm ?? "pasante"}] {e.Message} (funciones: {n0} → {cd.Features.Count})");
                for (var i = cd.Features.Count; i > n0; i--) try { ((PartFeature)cd.Features[i]).Delete(true, false, false); } catch { }
                try { ((PartDocument)cd.Document).Update(); } catch { }
            }
        }
        throw new InvalidOperationException($"no se pudo cortar «{nombre}»");
    }

    // ── Ejes (eje X) ──────────────────────────────────────────────────────────────────────────────────────────────
    static void TaladroTransversal(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition; var (mn, mx) = Caja(d);
        var x = mn[0] + (mx[0] - mn[0]) * (0.15 + 0.7 * rnd.NextDouble());
        var r = Math.Min(mx[1] - mn[1], mx[2] - mn[2]) / 2;
        var sk = cd.Sketches.Add(cd.WorkPlanes[2]);     // XZ: el taladro atraviesa en Y
        sk.SketchCircles.AddByCenterRadius(sk.ModelToSketchSpace(Tg(d).CreatePoint(x, 0, 0)), Math.Max(0.15, r * (0.2 + 0.2 * rnd.NextDouble())));
        Cortar(cd, sk.Profiles.AddForSolid(), null, "Taladro transversal", simetrico: true);
    }

    static void TaladroAxial(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition; var (mn, mx) = Caja(d);
        var r = Math.Min(mx[1] - mn[1], mx[2] - mn[2]) / 2;
        var wp = cd.WorkPlanes.AddByPlaneAndOffset(cd.WorkPlanes[1], $"{mx[0] * 10} mm"); wp.Visible = false;
        var sk = cd.Sketches.Add(wp);
        sk.SketchCircles.AddByCenterRadius(sk.ModelToSketchSpace(Tg(d).CreatePoint(mx[0], 0, 0)), r * (0.15 + 0.2 * rnd.NextDouble()));
        Cortar(cd, sk.Profiles.AddForSolid(), $"{(mx[0] - mn[0]) * 10 * (0.1 + 0.15 * rnd.NextDouble()):0.##} mm", "Taladro axial");
    }

    // ── Casquillos (eje X) ────────────────────────────────────────────────────────────────────────────────────────
    static double RadioInteriorX(PartDocument d)
    {
        double ri = double.MaxValue;
        foreach (Face f in d.ComponentDefinition.SurfaceBodies[1].Faces)
            if (f.Geometry is Cylinder c && Math.Abs(Math.Abs(c.AxisVector.X) - 1) < 1e-6 && Math.Abs(c.BasePoint.Y) < 1e-6 && Math.Abs(c.BasePoint.Z) < 1e-6)
                ri = Math.Min(ri, c.Radius);
        return ri;
    }

    static void ChaveteroInteriorX(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition; var ri = RadioInteriorX(d);
        var b = ri * (0.4 + 0.2 * rnd.NextDouble()); var t2 = ri * (0.15 + 0.15 * rnd.NextDouble());
        var sk = cd.Sketches.Add(cd.WorkPlanes[1]);     // YZ
        var tg = Tg(d);
        sk.SketchLines.AddAsTwoPointRectangle(sk.ModelToSketchSpace(tg.CreatePoint(0, ri - 0.05, -b / 2)), sk.ModelToSketchSpace(tg.CreatePoint(0, ri + t2, b / 2)));
        Cortar(cd, sk.Profiles.AddForSolid(), null, "Chavetero interior");
    }

    static void RanuraExteriorX(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition; var (mn, mx) = Caja(d);
        var ro = (mx[1] - mn[1]) / 2; var x0 = mn[0] + (mx[0] - mn[0]) * (0.3 + 0.4 * rnd.NextDouble());
        var m = 0.1 + 0.15 * rnd.NextDouble(); var prof = Math.Min(0.1 + 0.1 * rnd.NextDouble(), (ro - RadioInteriorX(d)) * 0.4);
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);     // XY
        sk.SketchLines.AddAsTwoPointRectangle(Tg(d).CreatePoint2d(x0, ro - prof), Tg(d).CreatePoint2d(x0 + m, ro + 0.3));
        cd.Features.RevolveFeatures.AddFull(sk.Profiles.AddForSolid(), cd.WorkAxes[1], PartFeatureOperationEnum.kCutOperation).Name = "Ranura exterior";
    }

    // ── Bridas (eje Z) ────────────────────────────────────────────────────────────────────────────────────────────
    static double RadioInteriorZ(PartDocument d)
    {
        double ri = double.MaxValue;
        foreach (Face f in d.ComponentDefinition.SurfaceBodies[1].Faces)
            if (f.Geometry is Cylinder c && Math.Abs(Math.Abs(c.AxisVector.Z) - 1) < 1e-6 && Math.Abs(c.BasePoint.X) < 1e-6 && Math.Abs(c.BasePoint.Y) < 1e-6)
                ri = Math.Min(ri, c.Radius);
        return ri;
    }

    static void ChaveteroInteriorZ(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition; var ri = RadioInteriorZ(d);
        var b = ri * (0.4 + 0.2 * rnd.NextDouble()); var t2 = ri * (0.15 + 0.15 * rnd.NextDouble());
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);     // XY
        sk.SketchLines.AddAsTwoPointRectangle(Tg(d).CreatePoint2d(-b / 2, ri - 0.05), Tg(d).CreatePoint2d(b / 2, ri + t2));
        Cortar(cd, sk.Profiles.AddForSolid(), null, "Chavetero interior");
    }

    static void RanuraExteriorZ(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition; var (mn, mx) = Caja(d);
        var R = (mx[0] - mn[0]) / 2; var z0 = mn[2] + (mx[2] - mn[2]) * (0.25 + 0.3 * rnd.NextDouble());
        var m = Math.Min(0.1 + 0.1 * rnd.NextDouble(), (mx[2] - mn[2]) * 0.3); var prof = 0.1 + 0.1 * rnd.NextDouble();
        var sk = cd.Sketches.Add(cd.WorkPlanes[2]);     // XZ
        var tg = Tg(d);
        sk.SketchLines.AddAsTwoPointRectangle(sk.ModelToSketchSpace(tg.CreatePoint(R - prof, 0, z0)), sk.ModelToSketchSpace(tg.CreatePoint(R + 0.3, 0, z0 + m)));
        cd.Features.RevolveFeatures.AddFull(sk.Profiles.AddForSolid(), cd.WorkAxes[3], PartFeatureOperationEnum.kCutOperation).Name = "Ranura exterior";
    }

    static void TaladroRadialZ(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition; var (mn, mx) = Caja(d);
        var zc = mn[2] + (mx[2] - mn[2]) * 0.5; var R = (mx[0] - mn[0]) / 2;
        var e = Math.Min(mx[2] - mn[2], R) * (0.2 + 0.15 * rnd.NextDouble());
        var sk = cd.Sketches.Add(cd.WorkPlanes[1]);     // YZ: el taladro va en X
        sk.SketchCircles.AddByCenterRadius(sk.ModelToSketchSpace(Tg(d).CreatePoint(0, 0, zc)), e / 2);
        Cortar(cd, sk.Profiles.AddForSolid(), null, "Taladro radial", simetrico: true);
    }

    // ── Placas y escuadras ────────────────────────────────────────────────────────────────────────────────────────
    static Face CaraSuperior(PartDocument d)
    {
        var (_, mx) = Caja(d);
        Face? mejor = null; double a = 0;
        foreach (Face f in d.ComponentDefinition.SurfaceBodies[1].Faces)
            if (f.Geometry is Plane pl && Math.Abs(pl.Normal.Z) > 0.999 && Math.Abs(pl.RootPoint.Z - mx[2]) < 1e-4 && f.Evaluator.Area > a) { mejor = f; a = f.Evaluator.Area; }
        return mejor ?? throw new InvalidOperationException("sin cara superior");
    }

    static void ColisoSuperior(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition; var (mn, mx) = Caja(d);
        var cara = CaraSuperior(d);
        var fr = cara.Evaluator.RangeBox;
        var lx = fr.MaxPoint.X - fr.MinPoint.X; var ly = fr.MaxPoint.Y - fr.MinPoint.Y;
        var b = Math.Min(lx, ly) * (0.08 + 0.08 * rnd.NextDouble()); var l = Math.Min(lx, ly) * (0.2 + 0.2 * rnd.NextDouble());
        var cx = fr.MinPoint.X + lx * (0.3 + 0.4 * rnd.NextDouble()); var cy = fr.MinPoint.Y + ly * (0.3 + 0.4 * rnd.NextDouble());
        var sk = cd.Sketches.Add(cara); var tg = Tg(d);
        Point2d P(double x, double y) => sk.ModelToSketchSpace(tg.CreatePoint(x, y, mx[2]));
        var half = l / 2; var rb = b / 2;
        var l1 = sk.SketchLines.AddByTwoPoints(P(cx - half, cy - rb), P(cx + half, cy - rb));
        var l2 = sk.SketchLines.AddByTwoPoints(P(cx - half, cy + rb), P(cx + half, cy + rb));
        sk.SketchArcs.AddByCenterStartEndPoint(P(cx - half, cy), l1.StartSketchPoint, l2.StartSketchPoint, true);
        sk.SketchArcs.AddByCenterStartEndPoint(P(cx + half, cy), l1.EndSketchPoint, l2.EndSketchPoint, false);
        var prof = sk.Profiles.AddForSolid();
        var esp = mx[2] - mn[2];
        Cortar(cd, prof, rnd.NextDouble() < 0.5 ? null : $"{esp * 10 * (0.3 + 0.3 * rnd.NextDouble()):0.##} mm", "Chavetero coliso");
    }

    static void TaladroLateral(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition; var (mn, mx) = Caja(d);
        Face? cara = null; double a = 0;
        foreach (Face f in cd.SurfaceBodies[1].Faces)
            if (f.Geometry is Plane pl && Math.Abs(pl.Normal.X) > 0.999 && Math.Abs(pl.RootPoint.X - mx[0]) < 1e-4 && f.Evaluator.Area > a) { cara = f; a = f.Evaluator.Area; }
        if (cara == null) throw new InvalidOperationException("sin cara lateral");
        var fr = cara.Evaluator.RangeBox;
        var hy = fr.MaxPoint.Y - fr.MinPoint.Y; var hz = fr.MaxPoint.Z - fr.MinPoint.Z;
        var dmt = Math.Min(hy, hz) * (0.25 + 0.2 * rnd.NextDouble());
        var sk = cd.Sketches.Add(cara);
        sk.SketchCircles.AddByCenterRadius(sk.ModelToSketchSpace(Tg(d).CreatePoint(mx[0], (fr.MinPoint.Y + fr.MaxPoint.Y) / 2, (fr.MinPoint.Z + fr.MaxPoint.Z) / 2)), dmt / 2);
        Cortar(cd, sk.Profiles.AddForSolid(), $"{(mx[0] - mn[0]) * 10 * (0.1 + 0.2 * rnd.NextDouble()):0.##} mm", "Taladro lateral");
    }

    static void ChaflanCantos(PartDocument d, Random rnd)
    {
        var cd = d.ComponentDefinition;
        var ed = ((Application)d.Parent).TransientObjects.CreateEdgeCollection();
        var (mn, mx) = Caja(d);
        // aristas rectas o circulares del contorno exterior en una de las caras extremas de la caja
        var eje = rnd.Next(3); var lado = rnd.Next(2) == 0 ? mn[eje] : mx[eje];
        foreach (Edge e in cd.SurfaceBodies[1].Edges)
        {
            double[] p0, p1;
            try { var a = e.StartVertex.Point; var b = e.StopVertex.Point; p0 = new[] { a.X, a.Y, a.Z }; p1 = new[] { b.X, b.Y, b.Z }; }
            catch { continue; }
            if (Math.Abs(p0[eje] - lado) < 1e-4 && Math.Abs(p1[eje] - lado) < 1e-4) ed.Add(e);
            if (ed.Count >= 8) break;
        }
        if (ed.Count == 0) throw new InvalidOperationException("sin aristas en el extremo elegido");
        var c = Math.Min(0.05 + 0.1 * rnd.NextDouble(), Enumerable.Range(0, 3).Min(i => mx[i] - mn[i]) * 0.15);
        cd.Features.ChamferFeatures.AddUsingDistance(ed, $"{c * 10:0.##} mm").Name = "Chaflanes de canto";
    }
}
