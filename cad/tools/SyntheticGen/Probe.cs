using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>Sonda de desarrollo: qué curvas de dibujo devuelve una vista para caras y aristas de un eje.</summary>
public static class Probe
{
    public static void Run(Application app, string iptPath, string outIdw, Action<string> log)
    {
        var part = (PartDocument)app.Documents.Open(iptPath, false);
        var dd = (DrawingDocument)app.Documents.Add(DocumentTypeEnum.kDrawingDocumentObject, Plantilla(app, DocumentTypeEnum.kDrawingDocumentObject), false);
        var sheet = dd.Sheets[1]; var tg = app.TransientGeometry;
        var view = sheet.DrawingViews.AddBaseView((_Document)part, tg.CreatePoint2d(18, 17), 1.0,
            ViewOrientationTypeEnum.kFrontViewOrientation, DrawingViewStyleEnum.kHiddenLineRemovedDrawingViewStyle);
        log($"Vista: centro=({view.Center.X:F2},{view.Center.Y:F2}) w={view.Width:F2} h={view.Height:F2} escala={view.Scale}");
        var body = part.ComponentDefinition.SurfaceBodies[1];
        foreach (Face f in body.Faces)
        {
            DrawingCurvesEnumerator? cs = null;
            try { cs = view.get_DrawingCurves(f); } catch (Exception ex) { log($"  cara {f.SurfaceType}: error {ex.Message}"); continue; }
            log($"  cara {f.SurfaceType} ({Desc(f)}): {cs.Count} curvas → " + string.Join(" | ", cs.Cast<DrawingCurve>().Select(C)));
        }
        foreach (Edge e in body.Edges)
        {
            if (e.Geometry is not Circle c) continue;
            var cs = view.get_DrawingCurves(e);
            log($"  arista círculo x={Mm(c.Center.X):F1} r={Mm(c.Radius):F2}: {cs.Count} curvas → " + string.Join(" | ", cs.Cast<DrawingCurve>().Select(C)));
        }
        dd.SaveAs(outIdw, false);
        dd.Close(true); part.Close(true);
    }

    static string Desc(Face f) => f.Geometry switch
    {
        Cylinder c => $"cil r={Mm(c.Radius):F2}",
        Plane p => $"plano n=({p.Normal.X:F0},{p.Normal.Y:F0},{p.Normal.Z:F0}) p=({Mm(p.RootPoint.X):F1},{Mm(p.RootPoint.Y):F1})",
        _ => f.SurfaceType.ToString(),
    };

    static string C(DrawingCurve c)
    {
        var s = c.StartPoint; var e = c.EndPoint;
        var head = s is null ? $"{c.CurveType}" : $"{c.CurveType} ({s.X:F2},{s.Y:F2})-({e.X:F2},{e.Y:F2})";
        try
        {
            var segs = string.Join(",", c.Segments.Cast<DrawingCurveSegment>().Select(sg =>
            {
                dynamic g = sg.Geometry;
                try { return $"{sg.GeometryType}[({(double)g.StartPoint.X:F2},{(double)g.StartPoint.Y:F2})-({(double)g.EndPoint.X:F2},{(double)g.EndPoint.Y:F2})]"; }
                catch { return $"{sg.GeometryType}"; }
            }));
            return head + " segs:" + segs;
        }
        catch (Exception ex) { return head + " (sin segmentos: " + ex.Message + ")"; }
    }
}

/// <summary>Sonda: ¿por qué HoleFeature no corta? Prueba variantes en una placa de ensayo (no se guarda).</summary>
public static class ProbeHole
{
    public static void Run(Application app, Action<string> log)
    {
        var doc = (PartDocument)app.Documents.Add(DocumentTypeEnum.kPartDocumentObject, Inv.Plantilla(app, DocumentTypeEnum.kPartDocumentObject), false);
        var cd = doc.ComponentDefinition; var tg = app.TransientGeometry;
        try
        {
            var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
            sk.SketchLines.AddAsTwoPointRectangle(tg.CreatePoint2d(0, 0), tg.CreatePoint2d(10, 6));
            cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), "1 cm", PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation);
            Face? top = null;
            foreach (Face f in cd.SurfaceBodies[1].Faces) if (f.Geometry is Plane pl && Math.Abs(pl.RootPoint.Z - 1) < 1e-6) top = f;
            var sh = cd.Sketches.Add(top!);
            var pts = app.TransientObjects.CreateObjectCollection();
            foreach (var (x, y) in new[] { (2.0, 2.0), (8.0, 2.0) }) pts.Add(sh.SketchPoints.Add(sh.ModelToSketchSpace(tg.CreatePoint(x, y, 1)), true));
            foreach (var diam in new object[] { "9 mm", 0.9 })
                foreach (var dir in new[] { PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureExtentDirectionEnum.kNegativeExtentDirection })
                {
                    try
                    {
                        var place = cd.Features.HoleFeatures.CreateSketchPlacementDefinition(pts);
                        var h = cd.Features.HoleFeatures.AddDrilledByThroughAllExtent(place, diam, dir);
                        doc.Update();
                        log($"diam={diam} dir={dir}: creada, caras={cd.SurfaceBodies[1].Faces.Count}, health={h.HealthStatus}");
                        h.Delete();
                    }
                    catch (Exception ex) { log($"diam={diam} dir={dir}: {ex.Message}"); }
                }
            // Variante: profundidad fija en lugar de pasante
            try
            {
                var place = cd.Features.HoleFeatures.CreateSketchPlacementDefinition(pts);
                var h = cd.Features.HoleFeatures.AddDrilledByDistanceExtent(place, "9 mm", "10 mm", PartFeatureExtentDirectionEnum.kNegativeExtentDirection, true, Type.Missing);
                doc.Update();
                log($"por distancia: creada, caras={cd.SurfaceBodies[1].Faces.Count}, health={h.HealthStatus}");
            }
            catch (Exception ex) { log($"por distancia: {ex.Message}"); }
        }
        finally { doc.Close(true); }
    }
}
