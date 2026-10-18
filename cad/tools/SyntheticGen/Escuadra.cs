using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

public static class Escuadra
{
    static readonly double[] Taladros = { 6.6, 9, 11, 13.5 };

    public static EscuadraParams Sample(Random rnd)
    {
        var t = new[] { 6.0, 8, 10, 12, 15 }[rnd.Next(5)];
        var B = 10.0 * rnd.Next(4, 13);                                    // 40..120
        var lh = 10.0 * rnd.Next(6, 21);                                   // 60..200
        var lv = 10.0 * rnd.Next(5, 16);                                   // 50..150
        var ri = new[] { 0.0, t / 2, t, 5, 8 }[rnd.Next(5)];
        var ta = Taladros[Math.Min(Taladros.Length - 1, rnd.Next(0, 1 + (int)(B / 30)))];
        // Columnas en Z: una centrada o dos simétricas.
        double[] zs = B >= 60 && rnd.NextDouble() < 0.6 ? new[] { 5 * Math.Round(B / 4 / 5), B - 5 * Math.Round(B / 4 / 5) } : new[] { B / 2 };
        if (zs.Length == 2 && (zs[0] < ta / 2 + 5 || zs[1] - zs[0] < ta + 5)) zs = new[] { B / 2 };
        // Taladros del ala horizontal: 1–3 a lo largo de X, fuera del radio interior.
        var x0 = t + ri + ta / 2 + 5;
        var xsH = Espaciados(rnd, x0, lh - ta / 2 - 8, rnd.Next(1, 4));
        var y0 = t + ri + ta / 2 + 5;
        var ysV = Espaciados(rnd, y0, lv - ta / 2 - 8, rnd.Next(1, 3));
        if (xsH.Length == 0 || ysV.Length == 0) return Sample(rnd);
        return new EscuadraParams(lh, lv, t, B, ri, ta, xsH, ysV, zs);
    }

    /// <summary>n posiciones redondeadas a 5 mm entre a y b (separación ≥ 15 mm); menos si no caben.</summary>
    static double[] Espaciados(Random rnd, double a, double b, int n)
    {
        a = 5 * Math.Ceiling(a / 5); b = 5 * Math.Floor(b / 5);
        if (b < a) return Array.Empty<double>();
        if (n == 1) return new[] { 5 * Math.Round((a + (b - a) * (0.3 + 0.4 * rnd.NextDouble())) / 5) };
        var paso = 5 * Math.Floor((b - a) / (n - 1) / 5);
        if (paso < 15) return Espaciados(rnd, a, b, n - 1);
        return Enumerable.Range(0, n).Select(i => a + i * paso).ToArray();
    }

    public static PartDocument BuildPart(Application app, EscuadraParams p, string path, Action<string> log)
    {
        var doc = (PartDocument)app.Documents.Add(DocumentTypeEnum.kPartDocumentObject, Plantilla(app, DocumentTypeEnum.kPartDocumentObject), false);
        try
        {
            var cd = doc.ComponentDefinition; var tg = app.TransientGeometry;
            var sk = cd.Sketches.Add(cd.WorkPlanes[3]); // XY
            var pts = new[] { (0.0, 0.0), (p.Lh, 0), (p.Lh, p.T), (p.T, p.T), (p.T, p.Lv), (0, p.Lv) };
            SketchLine? first = null, prev = null;
            for (var i = 0; i < pts.Length; i++)
            {
                object a = prev != null ? prev.EndSketchPoint : tg.CreatePoint2d(Cm(pts[i].Item1), Cm(pts[i].Item2));
                object b = i == pts.Length - 1 ? first!.StartSketchPoint : tg.CreatePoint2d(Cm(pts[i + 1].Item1), Cm(pts[i + 1].Item2));
                var l = sk.SketchLines.AddByTwoPoints(a, b);
                first ??= l; prev = l;
            }
            cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), $"{p.B} mm",
                PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation).Name = "Perfil L";

            if (p.Ri > 0)
            {
                var ed = app.TransientObjects.CreateEdgeCollection();
                foreach (Edge e in cd.SurfaceBodies[1].Edges)
                    if (e.Geometry is LineSegment ls && Eje.Near(ls.StartPoint.X, Cm(p.T)) && Eje.Near(ls.EndPoint.X, Cm(p.T))
                        && Eje.Near(ls.StartPoint.Y, Cm(p.T)) && Eje.Near(ls.EndPoint.Y, Cm(p.T))) ed.Add(e);
                if (ed.Count == 1) cd.Features.FilletFeatures.AddSimple(ed, $"{p.Ri} mm").Name = "Radio interior";
            }

            Face CaraPlana(Func<Plane, bool> pred)
            {
                foreach (Face f in cd.SurfaceBodies[1].Faces) if (f.Geometry is Plane pl && pred(pl)) return f;
                throw new InvalidOperationException("Cara no encontrada");
            }
            // Ala horizontal: cara superior y = T (normal +Y) → taladros en dirección Y.
            var fH = CaraPlana(pl => Eje.Near(pl.RootPoint.Y, Cm(p.T)) && Math.Abs(pl.Normal.Y) > 0.99 && pl.RootPoint.X > Cm(p.T) - 1e-6);
            Holes.Crear(app, cd, fH, p.XsHorizontal.SelectMany(x => p.Zs.Select(z => tg.CreatePoint(Cm(x), Cm(p.T), Cm(z)))).ToList(),
                p.DTaladro, "Taladros ala horizontal", log);
            // Ala vertical: cara exterior x = 0 (normal −X) → taladros en dirección X.
            var fV = CaraPlana(pl => Eje.Near(pl.RootPoint.X, 0) && Math.Abs(pl.Normal.X) > 0.99);
            Holes.Crear(app, cd, fV, p.YsVertical.SelectMany(y => p.Zs.Select(z => tg.CreatePoint(0, Cm(y), Cm(z)))).ToList(),
                p.DTaladro, "Taladros ala vertical", log);

            doc.Update();
            doc.SaveAs(path, false);
            return doc;
        }
        catch { try { doc.Close(true); } catch { } throw; }
    }

    static void Cut(PartComponentDefinition cd, Profile prof, string name)
    {
        var v0 = cd.MassProperties.Volume;
        foreach (var dir in new[] { PartFeatureExtentDirectionEnum.kNegativeExtentDirection, PartFeatureExtentDirectionEnum.kPositiveExtentDirection })
        {
            try
            {
                var def = cd.Features.ExtrudeFeatures.CreateExtrudeDefinition(prof, PartFeatureOperationEnum.kCutOperation);
                def.SetThroughAllExtent(dir);
                var ex = cd.Features.ExtrudeFeatures.Add(def);
                if (cd.MassProperties.Volume < v0 - 1e-6) { ex.Name = name; return; }
                ex.Delete();
            }
            catch { }
        }
        throw new InvalidOperationException($"No se pudo cortar: {name}");
    }
}
