using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

public static class Casquillo
{
    public static CasquilloParams Sample(Random rnd)
    {
        var di = new[] { 10.0, 12, 15, 16, 20, 25, 30, 35, 40 }[rnd.Next(9)];
        var pared = di < 20 ? rnd.Next(2, 5) : rnd.Next(3, 7);
        var de = di + 2 * pared;
        var L = 5.0 * rnd.Next((int)Math.Max(3, di / 5), 13);
        double? dv = null, tv = null;
        if (rnd.NextDouble() < 0.6) { dv = de + 2 * rnd.Next(3, 7); tv = rnd.Next(2, 6); }
        var ch = pared >= 4 ? 1.0 : 0.5;
        double? de_ = null, xe = null;
        var libre = L - (tv ?? 0);
        if (rnd.NextDouble() < 0.4 && libre >= 12)
        {
            de_ = new[] { 3.0, 4, 5 }[rnd.Next(3)];
            xe = (tv ?? 0) + 5 * Math.Round(libre / 2 / 5);
            if (xe <= (tv ?? 0) + de_ || xe >= L - de_) xe = (tv ?? 0) + libre / 2;
        }
        return new CasquilloParams(de, di, L, dv, tv, ch, de_, xe);
    }

    public static PartDocument BuildPart(Application app, CasquilloParams p, string path, Action<string> log)
    {
        var doc = (PartDocument)app.Documents.Add(DocumentTypeEnum.kPartDocumentObject, Plantilla(app, DocumentTypeEnum.kPartDocumentObject), false);
        try
        {
            var cd = doc.ComponentDefinition; var tg = app.TransientGeometry;
            var sk = cd.Sketches.Add(cd.WorkPlanes[3]); // XY; revolución alrededor de X
            var ri = p.Di / 2; var ro = p.De / 2;
            var pts = new List<(double x, double y)> { (0, ri) };
            if (p.Dv is double dv && p.Tv is double tv) { pts.Add((0, dv / 2)); pts.Add((tv, dv / 2)); pts.Add((tv, ro)); }
            else pts.Add((0, ro));
            pts.Add((p.L, ro)); pts.Add((p.L, ri));
            SketchLine? first = null, prev = null;
            for (var i = 0; i < pts.Count; i++)
            {
                object a = prev != null ? prev.EndSketchPoint : tg.CreatePoint2d(Cm(pts[i].x), Cm(pts[i].y));
                object b = i == pts.Count - 1 ? first!.StartSketchPoint : tg.CreatePoint2d(Cm(pts[i + 1].x), Cm(pts[i + 1].y));
                var l = sk.SketchLines.AddByTwoPoints(a, b);
                first ??= l; prev = l;
            }
            cd.Features.RevolveFeatures.AddFull(sk.Profiles.AddForSolid(), cd.WorkAxes[1], PartFeatureOperationEnum.kNewBodyOperation).Name = "Casquillo";

            // Chaflanes: arista exterior del extremo x=L y aristas interiores de ambos extremos.
            var ed = app.TransientObjects.CreateEdgeCollection();
            foreach (Edge e in cd.SurfaceBodies[1].Edges)
                if (e.Geometry is Circle c && ((Eje.Near(c.Center.X, Cm(p.L)) && (Eje.Near(c.Radius, Cm(ro)) || Eje.Near(c.Radius, Cm(ri))))
                                             || (Eje.Near(c.Center.X, 0) && Eje.Near(c.Radius, Cm(ri)))))
                    ed.Add(e);
            if (ed.Count > 0) cd.Features.ChamferFeatures.AddUsingDistance(ed, $"{p.Chaflan} mm").Name = "Chaflanes";

            // Taladro radial de engrase (a lo largo de Y, desde arriba hasta el agujero).
            if (p.DEngrase is double dE && p.XEngrase is double xE)
            {
                var wp = cd.WorkPlanes.AddByPlaneAndOffset(cd.WorkPlanes[2], $"{ro} mm");
                if (((Plane)wp.Plane).RootPoint.Y < 0) wp.SetByPlaneAndOffset(cd.WorkPlanes[2], $"{-ro} mm");
                wp.Visible = false;
                var se = cd.Sketches.Add(wp);
                se.SketchCircles.AddByCenterRadius(se.ModelToSketchSpace(tg.CreatePoint(Cm(xE), Cm(ro), 0)), Cm(dE / 2));
                var prof = se.Profiles.AddForSolid();
                var v0 = cd.MassProperties.Volume; var ok = false;
                foreach (var dir in new[] { PartFeatureExtentDirectionEnum.kNegativeExtentDirection, PartFeatureExtentDirectionEnum.kPositiveExtentDirection })
                {
                    try
                    {
                        var def = cd.Features.ExtrudeFeatures.CreateExtrudeDefinition(prof, PartFeatureOperationEnum.kCutOperation);
                        def.SetDistanceExtent($"{ro - ri + 0.5} mm", dir);
                        var ex = cd.Features.ExtrudeFeatures.Add(def);
                        if (cd.MassProperties.Volume < v0 - 1e-6) { ex.Name = $"Engrase Ø{dE}"; ok = true; break; }
                        ex.Delete();
                    }
                    catch { }
                }
                if (!ok) throw new InvalidOperationException("No se pudo crear el taladro de engrase");
            }
            doc.Update();
            doc.SaveAs(path, false);
            return doc;
        }
        catch { try { doc.Close(true); } catch { } throw; }
    }
}
