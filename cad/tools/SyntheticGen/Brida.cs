using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

public static class Brida
{
    // Agujeros de paso serie media UNE-EN 20273 (ISO 273) para M6, M8, M10, M12, M16.
    static readonly double[] Taladros = { 6.6, 9, 11, 13.5, 17.5 };

    public static BridaParams Sample(Random rnd)
    {
        var D = 10.0 * rnd.Next(8, 21);                      // 80..200
        var e = 2.0 * rnd.Next(4, 11);                       // 8..20
        var d = 5.0 * rnd.Next(4, Math.Max(5, (int)(D / 15)));   // 20..~65
        double? dh = null, hh = null;
        if (rnd.NextDouble() < 0.5)                          // con cubo (brida de cubo) o disco plano
        {
            dh = Math.Min(D - 30, 5.0 * Math.Ceiling((d + 20) / 5.0) + 5 * rnd.Next(0, 3));
            hh = 5.0 * rnd.Next(2, 5);
            if (dh <= d + 10) { dh = null; hh = null; }
        }
        var n = new[] { 3, 4, 4, 6, 6, 8 }[rnd.Next(6)];
        var ta = Taladros[Math.Min(Taladros.Length - 1, (int)(D / 50))];
        var interior = (dh ?? d) / 2 + ta / 2 + 5;
        var exterior = D / 2 - ta / 2 - 5;
        if (exterior - interior < 2) return Sample(rnd);
        var rp = 2.5 * Math.Round((interior + rnd.NextDouble() * (exterior - interior)) / 2.5);
        rp = Math.Clamp(rp, interior, exterior);
        var ang = n % 2 == 0 && rnd.NextDouble() < 0.5 ? 180.0 / n : 0.0;   // agujeros "en eje" o "entre ejes"
        // Cajeado para tornillo ISO 4762 (DIN 974-1) en la cara plana z=0, si el espesor lo permite y N es par
        // (el corte A-A vertical pasa entonces por dos taladros opuestos y muestra el cajeado).
        double? dcb = null, pcb = null;
        var cajeados = new Dictionary<double, (double d, double p)> { [6.6] = (11, 6.4), [9] = (15, 8.6), [11] = (18, 10.6), [13.5] = (20, 12.6), [17.5] = (26, 16.6) };
        if (n % 2 == 0 && rnd.NextDouble() < 0.4 && cajeados.TryGetValue(ta, out var cb) && cb.p <= e - 4
            && 2 * rp / 2 - cb.d / 2 > (dh ?? d) / 2 + 3 && 2 * rp / 2 + cb.d / 2 < D / 2 - 3)
        {
            dcb = cb.d; pcb = cb.p; ang = 90;
        }
        return new BridaParams(D, e, d, dh, hh, n, ta, 2 * rp, ang, 1.0, dcb, pcb);
    }

    public static PartDocument BuildPart(Application app, BridaParams p, string path, Action<string> log)
    {
        var doc = (PartDocument)app.Documents.Add(DocumentTypeEnum.kPartDocumentObject, Plantilla(app, DocumentTypeEnum.kPartDocumentObject), false);
        try
        {
        var cd = doc.ComponentDefinition; var tg = app.TransientGeometry;

        // Disco: corona D/d extruida e a lo largo de +Z (plano XY).
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        sk.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), Cm(p.D / 2));
        sk.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), Cm(p.DAgujero / 2));
        var disco = cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), $"{p.E} mm",
            PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation);
        disco.Name = "Disco";

        // Cubo sobre la cara superior (z = e).
        if (p.DCubo is double dh && p.HCubo is double hh)
        {
            var wp = cd.WorkPlanes.AddByPlaneAndOffset(cd.WorkPlanes[3], $"{p.E} mm"); wp.Visible = false;
            var sc = cd.Sketches.Add(wp);
            sc.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), Cm(dh / 2));
            sc.SketchCircles.AddByCenterRadius(tg.CreatePoint2d(0, 0), Cm(p.DAgujero / 2));
            var cubo = cd.Features.ExtrudeFeatures.AddByDistanceExtent(sc.Profiles.AddForSolid(), $"{hh} mm",
                PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kJoinOperation);
            cubo.Name = "Cubo";
        }

        // Taladros en la circunferencia primitiva desde la cara plana z=0 (HoleFeature pasante o cajeado nativo).
        Face? cara0 = null;
        foreach (Face f in cd.SurfaceBodies[1].Faces)
            if (f.Geometry is Plane pl && Math.Abs(pl.RootPoint.Z) < 1e-6 && Math.Abs(Math.Abs(pl.Normal.Z) - 1) < 1e-6) cara0 = f;
        if (cara0 == null) throw new InvalidOperationException("Cara z=0 no encontrada");
        var modelos = Enumerable.Range(0, p.N).Select(i =>
        {
            var a = (p.AnguloInicial + 360.0 * i / p.N) * Math.PI / 180;
            return tg.CreatePoint(Cm(p.DPrimitivo / 2 * Math.Cos(a)), Cm(p.DPrimitivo / 2 * Math.Sin(a)), 0);
        }).ToList();
        if (p.DCajeado is double dcb && p.ProfCajeado is double pcb)
            Holes.Crear(app, cd, cara0, modelos, p.DTaladro, $"Taladros cajeados {p.N}xØ{p.DTaladro}", log, Holes.Tipo.Cajeado, null, dcb, pcb);
        else
            Holes.Crear(app, cd, cara0, modelos, p.DTaladro, $"Taladros {p.N}xØ{p.DTaladro}", log);

        // Chaflán en la arista exterior de la cara z=0.
        var edges = app.TransientObjects.CreateEdgeCollection();
        foreach (Edge ed in cd.SurfaceBodies[1].Edges)
            if (ed.Geometry is Circle c && Eje.Near(c.Radius, Cm(p.D / 2)) && Eje.Near(c.Center.Z, 0)) edges.Add(ed);
        if (edges.Count > 0) cd.Features.ChamferFeatures.AddUsingDistance(edges, $"{p.Chaflan} mm");

        doc.Update();
        doc.SaveAs(path, false);
        return doc;
        }
        catch { try { doc.Close(true); } catch { } throw; } // no dejar documentos huérfanos abiertos
    }
}
