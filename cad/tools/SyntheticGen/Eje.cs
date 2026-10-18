using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

/// <summary>
/// Familia EJE ESCALONADO: generación de parámetros (aleatoria reproducible) y modelado 3D.
/// </summary>
public static class Eje
{
    static readonly double[] Diametros = { 12, 15, 17, 20, 25, 30, 35, 40, 45, 50, 55, 60 }; // serie habitual de asientos de rodamiento
    static readonly double[] LongitudesChaveta = { 10, 12, 14, 16, 18, 20, 22, 25, 28, 32, 36, 40, 45, 50, 56, 63, 70 };

    /// <summary>Chaveta paralela según diámetro (tabla DIN 6885-1 / UNE 17102-1): b × t1 en el eje.</summary>
    public static (double b, double t1)? Chaveta(double d) => d switch
    {
        > 10 and <= 12 => (4, 2.5),
        > 12 and <= 17 => (5, 3.0),
        > 17 and <= 22 => (6, 3.5),
        > 22 and <= 30 => (8, 4.0),
        > 30 and <= 38 => (10, 5.0),
        > 38 and <= 44 => (12, 5.0),
        > 44 and <= 50 => (14, 5.5),
        _ => null,
    };

    public static EjeParams Sample(Random rnd)
    {
        // Perfil "de montaña": diámetros crecen hasta un tramo central y luego decrecen (lo habitual en
        // ejes de transmisión: el mayor en el centro y los asientos a los lados). Salto mínimo de Ø 3 mm.
        var n = rnd.Next(3, 6);
        var pico = rnd.Next(1, n - 1);                     // tramo mayor en posición interior
        var ds = new double[n];
        var idx = rnd.Next(0, 4);
        for (var i = 0; i <= pico; i++) { ds[i] = Diametros[Math.Min(idx, Diametros.Length - 1)]; idx = Math.Min(idx + rnd.Next(1, 3), Diametros.Length - 1); }
        idx = Array.IndexOf(Diametros, ds[pico]);
        for (var i = pico + 1; i < n; i++) { idx = Math.Max(0, idx - rnd.Next(1, 3)); ds[i] = Diametros[idx]; }
        for (var i = 1; i < n; i++) if (ds[i] == ds[i - 1]) ds[i] = Diametros[Math.Max(0, Array.IndexOf(Diametros, ds[i]) - 1)];
        var tramos = new List<Tramo>();
        foreach (var d in ds)
        {
            var l = 5.0 * rnd.Next(Math.Max(3, (int)(d / 5)), 17);
            if (tramos.Count > 0 && tramos[^1].D == d) tramos[^1] = tramos[^1] with { L = tramos[^1].L + l }; // tramos iguales contiguos = uno
            else tramos.Add(new Tramo(d, l));
        }
        if (tramos.Count < 2) return Sample(rnd);

        var dMin = ds.Min();
        var chaflan = dMin < 16 ? 0.5 : dMin < 30 ? 1.0 : 1.5;
        var redondeo = dMin < 20 ? 0.5 : 1.0;

        // Chavetero en un tramo con longitud suficiente y Ø dentro de tabla.
        Chavetero? ch = null;
        var candidatos = Enumerable.Range(0, tramos.Count).Where(i => Chaveta(tramos[i].D) != null && tramos[i].L >= 20).ToList();
        if (candidatos.Count > 0 && rnd.NextDouble() < 0.75)
        {
            var k = candidatos[rnd.Next(candidatos.Count)];
            var (b, t1) = Chaveta(tramos[k].D)!.Value;
            var maxL = tramos[k].L - 2 * Math.Max(3, redondeo + 2);
            var ls = LongitudesChaveta.Where(l => l <= maxL && l >= 2 * b).ToArray();
            if (ls.Length > 0) ch = new Chavetero(k, b, t1, ls[rnd.Next(ls.Length)]);
        }
        // Tramo con ajuste (asiento): el del chavetero si existe; si no, uno extremo.
        var ajuste = ch?.Tramo ?? (rnd.NextDouble() < 0.5 ? 0 : tramos.Count - 1);

        // Extremo derecho ROSCADO (métrica gruesa) si su Ø es una métrica normalizada y no lleva chavetero ni ajuste.
        string? rosca = null;
        var last = tramos.Count - 1;
        var pasos = new Dictionary<double, string> { [12] = "1.75", [20] = "2.5", [30] = "3.5" };
        if (pasos.ContainsKey(tramos[last].D) && ch?.Tramo != last && ajuste != last && rnd.NextDouble() < 0.6)
            rosca = $"M{tramos[last].D}x{pasos[tramos[last].D]}";

        // Ranura para anillo elástico DIN 471 en el tramo de ajuste (o en el primero), cerca de su extremo libre.
        Ranura? ranura = null;
        var din471 = new Dictionary<double, (double d2, double m)> { [12] = (11.5, 1.1), [15] = (14.3, 1.1), [17] = (16.2, 1.1), [20] = (19, 1.3),
            [25] = (23.9, 1.3), [30] = (28.6, 1.6), [35] = (33, 1.6), [40] = (37.5, 1.85), [45] = (42.5, 1.85), [50] = (47, 2.15) };
        var tr = ajuste == last && rosca == null ? last : 0;
        if (din471.TryGetValue(tramos[tr].D, out var g) && rnd.NextDouble() < 0.5 && (ch == null || ch.Tramo != tr) && tramos[tr].L >= 20)
        {
            var dx = 3 + chaflan + rnd.Next(0, 3);   // distancia al extremo libre
            var x0 = tr == 0 ? dx : tramos.Take(tr).Sum(t => t.L) + tramos[tr].L - dx - g.m;
            ranura = new Ranura(tr, x0, g.d2, g.m);
        }
        return new EjeParams(tramos, chaflan, redondeo, ch, ajuste, ranura, rosca);
    }

    /// <summary>Modela el eje por revolución del medio perfil sobre el eje X. Devuelve el documento guardado.</summary>
    public static PartDocument BuildPart(Application app, EjeParams p, string path, Action<string> log)
    {
        var doc = (PartDocument)app.Documents.Add(DocumentTypeEnum.kPartDocumentObject, Plantilla(app, DocumentTypeEnum.kPartDocumentObject), false);
        try
        {
        var cd = doc.ComponentDefinition; var tg = app.TransientGeometry;

        // Medio perfil cerrado: eje X como base, escalones hacia arriba (radios).
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]); // XY
        var pts = new List<Point2d> { tg.CreatePoint2d(0, 0) };
        double x = 0;
        foreach (var t in p.Tramos)
        {
            pts.Add(tg.CreatePoint2d(Cm(x), Cm(t.D / 2)));
            x += t.L;
            pts.Add(tg.CreatePoint2d(Cm(x), Cm(t.D / 2)));
        }
        pts.Add(tg.CreatePoint2d(Cm(x), 0));
        SketchLine? first = null, prev = null, axis = null;
        for (var i = 0; i < pts.Count; i++)
        {
            var a = prev?.EndSketchPoint as object ?? pts[i];
            var bPt = i == pts.Count - 1 ? (object)first!.StartSketchPoint : pts[i + 1];
            var line = sk.SketchLines.AddByTwoPoints(a, bPt);
            first ??= line;
            if (i == pts.Count - 1) axis = line; // cierre (x=L,0)->(0,0): la línea del eje
            prev = line;
        }
        var prof = sk.Profiles.AddForSolid();
        cd.Features.RevolveFeatures.AddFull(prof, axis!, PartFeatureOperationEnum.kNewBodyOperation);

        // Chaflanes en los dos extremos (aristas circulares en x=0 y x=L).
        var ends = app.TransientObjects.CreateEdgeCollection();
        foreach (Edge e in cd.SurfaceBodies[1].Edges)
            if (e.Geometry is Circle c && (Near(c.Center.X, 0) && Near(c.Radius, Cm(p.Tramos[0].D / 2)) || Near(c.Center.X, Cm(p.Longitud)) && Near(c.Radius, Cm(p.Tramos[^1].D / 2))))
                ends.Add(e);
        if (ends.Count > 0) cd.Features.ChamferFeatures.AddUsingDistance(ends, $"{p.Chaflan} mm");

        // Redondeos en los rincones cóncavos de cada escalón (lado del Ø menor).
        var rincones = app.TransientObjects.CreateEdgeCollection();
        for (var i = 1; i < p.Tramos.Count; i++)
        {
            var xs = p.X0(i); var rMenor = Math.Min(p.Tramos[i - 1].D, p.Tramos[i].D) / 2;
            foreach (Edge e in cd.SurfaceBodies[1].Edges)
                if (e.Geometry is Circle c && Near(c.Center.X, Cm(xs)) && Near(c.Radius, Cm(rMenor))) rincones.Add(e);
        }
        if (rincones.Count > 0) cd.Features.FilletFeatures.AddSimple(rincones, $"{p.Redondeo} mm");

        if (p.Chavetero is { } ch) BuildChavetero(app, doc, p, ch, log);

        if (p.Ranura is { } rn)
        {
            // Ranura: rectángulo (x..x+m, d2/2..D/2+) revolucionado en corte alrededor del eje X.
            var r = p.Tramos[rn.Tramo].D / 2;
            var sg = cd.Sketches.Add(cd.WorkPlanes[3]);
            sg.SketchLines.AddAsTwoPointRectangle(tg.CreatePoint2d(Cm(rn.X), Cm(rn.D2 / 2)), tg.CreatePoint2d(Cm(rn.X + rn.M), Cm(r + 0.5)));
            var rev = cd.Features.RevolveFeatures.AddFull(sg.Profiles.AddForSolid(), cd.WorkAxes[1], PartFeatureOperationEnum.kCutOperation);
            rev.Name = $"Ranura DIN 471 d2={rn.D2}";
        }
        if (p.Rosca is string rosca)
        {
            // Rosca cosmética exterior en todo el tramo derecho, desde la cara extrema.
            Face? cil = null; Edge? borde = null;
            foreach (Face f in cd.SurfaceBodies[1].Faces)
                if (f.Geometry is Cylinder cy && Near(cy.Radius, Cm(p.Tramos[^1].D / 2))
                    && f.Evaluator.RangeBox.MaxPoint.X > Cm(p.Longitud - p.Tramos[^1].L / 2)) cil = f;
            if (cil != null)
                foreach (Edge e in cil.Edges) if (e.Geometry is Circle c && (borde == null || c.Center.X > ((Circle)borde.Geometry).Center.X)) borde = e;
            if (cil != null && borde != null)
            {
                var info = cd.Features.ThreadFeatures.CreateStandardThreadInfo(false, true, "ISO Metric profile", rosca, "6g");
                cd.Features.ThreadFeatures.Add(cil, borde, (ThreadInfo)info, false, true, Type.Missing, Type.Missing).Name = $"Rosca {rosca}";
            }
            else log("    · rosca: cara o borde no encontrados");
        }

        doc.Update();
        doc.SaveAs(path, false);
        return doc;
        }
        catch { try { doc.Close(true); } catch { } throw; } // no dejar documentos huérfanos abiertos
    }

    static void BuildChavetero(Application app, PartDocument doc, EjeParams p, Chavetero ch, Action<string> log)
    {
        var cd = doc.ComponentDefinition; var tg = app.TransientGeometry;
        var r = p.Tramos[ch.Tramo].D / 2;
        var xc = p.X0(ch.Tramo) + p.Tramos[ch.Tramo].L / 2;
        var wp = cd.WorkPlanes.AddByPlaneAndOffset(cd.WorkPlanes[2], $"{r} mm");
        if (((Plane)wp.Plane).RootPoint.Y < 0) wp.SetByPlaneAndOffset(cd.WorkPlanes[2], $"{-r} mm");
        wp.Name = "Plano chavetero"; wp.Visible = false;

        var half = (ch.Largo - ch.B) / 2; var rb = ch.B / 2;
        var areaTeorica = Cm(2 * half) * Cm(ch.B) + Math.PI * Cm(rb) * Cm(rb);
        foreach (var ccw in new[] { true, false })
        {
            var sk = cd.Sketches.Add(wp); sk.Name = "Boceto chavetero";
            Point2d P(double xx, double zz) => sk.ModelToSketchSpace(tg.CreatePoint(Cm(xx), Cm(r), Cm(zz)));
            var l1 = sk.SketchLines.AddByTwoPoints(P(xc - half, -rb), P(xc + half, -rb));
            var l2 = sk.SketchLines.AddByTwoPoints(P(xc - half, rb), P(xc + half, rb));
            sk.SketchArcs.AddByCenterStartEndPoint(P(xc - half, 0), l1.StartSketchPoint, l2.StartSketchPoint, ccw);
            sk.SketchArcs.AddByCenterStartEndPoint(P(xc + half, 0), l1.EndSketchPoint, l2.EndSketchPoint, !ccw);
            var prof = sk.Profiles.AddForSolid();
            if (Math.Abs(prof.RegionProperties.Area - areaTeorica) > 0.005) { sk.Delete(); continue; }

            var v0 = cd.MassProperties.Volume;
            foreach (var dir in new[] { PartFeatureExtentDirectionEnum.kNegativeExtentDirection, PartFeatureExtentDirectionEnum.kPositiveExtentDirection })
            {
                try
                {
                    var def = cd.Features.ExtrudeFeatures.CreateExtrudeDefinition(prof, PartFeatureOperationEnum.kCutOperation);
                    def.SetDistanceExtent($"{ch.T1} mm", dir);
                    var cut = cd.Features.ExtrudeFeatures.Add(def);
                    if (cd.MassProperties.Volume < v0 - 1e-6) { cut.Name = $"Chavetero {ch.B}x{ch.T1}x{ch.Largo}"; return; }
                    cut.Delete();
                }
                catch { /* dirección sin material: se prueba la otra */ }
            }
            throw new InvalidOperationException("No se pudo cortar el chavetero");
        }
        throw new InvalidOperationException("Perfil de chavetero incorrecto en ambos sentidos");
    }

    public static bool Near(double a, double b, double tol = 1e-4) => Math.Abs(a - b) < tol;
}
