using Inventor;
using static SyntheticGen.Inv;

namespace SyntheticGen;

public static class Placa
{
    static readonly double[] Taladros = { 6.6, 9, 11, 13.5 };            // paso ISO 273 serie media M6..M12
    static readonly double[] Espesores = { 6, 8, 10, 12, 15, 20, 25 };
    static readonly double[] Centrales = { 16, 20, 25, 30, 35, 40, 50 };

    public static PlacaParams Sample(Random rnd)
    {
        var nx = rnd.Next(2, 5);                                         // 2..4 columnas × 2 filas
        var ta = Taladros[rnd.Next(Taladros.Length)];
        var mx = 5.0 * rnd.Next(2, 6);                                   // 10..25
        var my = 5.0 * rnd.Next(2, 6);
        var px = 5.0 * rnd.Next(nx == 2 ? 10 : 6, nx == 2 ? 41 : 21);    // paso entre columnas
        var L = 2 * mx + (nx - 1) * px;
        var W = 2 * my + 5.0 * rnd.Next(6, 25);                          // distancia entre filas 30..120
        var t = Espesores[rnd.Next(Espesores.Length)];
        var holes = Enumerable.Range(0, nx).SelectMany(i => new[] { (x: mx + i * px, y: my), (x: mx + i * px, y: W - my) }).ToList();

        double? dc = null, cl = null, cw = null, cp = null, re = null;
        var tipo = rnd.NextDouble();
        if (tipo < 0.4)
        {
            // Agujero central con ajuste: debe dejar 5 mm de pared hasta cualquier taladro.
            var ok = Centrales.Where(d => holes.All(h => Math.Sqrt(Math.Pow(h.x - L / 2, 2) + Math.Pow(h.y - W / 2, 2)) > d / 2 + ta / 2 + 5)
                                          && d < W - 2 * my - ta).ToArray();
            if (ok.Length > 0) dc = ok[rnd.Next(ok.Length)];
        }
        else if (tipo < 0.7 && t >= 8)
        {
            // Cajera centrada que no toque los taladros (holgura 3 mm) ni deje paredes < 5 mm.
            var maxL = Math.Min(L - 2 * mx - ta - 6, L - 10);
            var maxW = W - 2 * my - ta - 6;
            if (nx >= 3) maxL = Math.Min(maxL, px - ta - 6);
            if (maxL >= 20 && maxW >= 15)
            {
                cl = 5 * Math.Floor(maxL * (0.6 + 0.4 * rnd.NextDouble()) / 5);
                cw = 5 * Math.Floor(maxW * (0.6 + 0.4 * rnd.NextDouble()) / 5);
                cp = Math.Min(t - 3, new[] { 2.0, 3, 4, 5, 6, 8 }[rnd.Next(6)]);
                if (cl < 20 || cw < 15) { cl = cw = cp = null; }
            }
        }
        if (rnd.NextDouble() < 0.5)
        {
            var maxR = Math.Min(mx, my) - ta / 2 - 2;
            var r = new[] { 3.0, 5, 8, 10 }.Where(r => r <= maxR).ToArray();
            if (r.Length > 0) re = r[rnd.Next(r.Length)];
        }
        // Radio de las esquinas interiores de la cajera (radio de la fresa): real en fresado, ≤ 1/4 del lado menor.
        double? cr = cl is double cl2 && cw is double cw2 ? new[] { 3.0, 4, 5, 6, 8 }.Where(r => r <= Math.Min(cl2, cw2) / 4).DefaultIfEmpty(0).Max() : null;
        if (cr == 0) cr = null;
        // Variante con taladros ROSCADOS (M6..M12, métrica gruesa): el taladro es el de broca de roscar (ISO 2306).
        string? rosca = null;
        if (rnd.NextDouble() < 0.35)
        {
            var roscas = new[] { ("M6", 5.0), ("M8", 6.8), ("M10", 8.5), ("M12", 10.2) };
            var (m, broca) = roscas[rnd.Next(roscas.Length)];
            rosca = m; ta = broca;
        }
        return new PlacaParams(L, W, t, nx, mx, px, my, ta, dc, cl, cw, cp, re, cr, rosca);
    }

    /// <summary>
    /// Placa general (E-060): de 3 a 10 taladros en 1–3 grupos (Ø de paso ISO 273 o rosca métrica) en posiciones al azar
    /// sobre una rejilla de 5 mm, con 5 mm de pared como mínimo hasta los cantos, el agujero central y entre taladros.
    /// Agujero central y radios de esquina opcionales; sin cajera.
    /// </summary>
    public static PlacaParams SampleGeneral(Random rnd)
    {
        var L = 5.0 * rnd.Next(16, 61); var W = 5.0 * rnd.Next(10, Math.Min(41, (int)(L / 5) + 1));
        var t = Espesores[rnd.Next(Espesores.Length)];
        double? dc = rnd.NextDouble() < 0.3 ? Centrales.Where(d => d < Math.Min(L, W) / 2.5).DefaultIfEmpty(0).Max() : null;
        if (dc == 0) dc = null;
        double? re = rnd.NextDouble() < 0.4 ? new[] { 3.0, 5, 8 }[rnd.Next(3)] : null;
        var roscas = new[] { ("M6", 5.0), ("M8", 6.8), ("M10", 8.5), ("M12", 10.2) };
        var grupos = Enumerable.Range(0, 1 + rnd.Next(3)).Select(_ => rnd.NextDouble() < 0.35
            ? (D: roscas[rnd.Next(roscas.Length)].Item2, Rosca: (string?)null, N: 1 + rnd.Next(4))
            : (D: Taladros[rnd.Next(Taladros.Length)], Rosca: (string?)null, N: 1 + rnd.Next(4))).ToList();
        // La rosca se asigna después para que el Ø de broca y la métrica vayan juntos.
        grupos = grupos.Select(g => roscas.Any(r => r.Item2 == g.D) ? (g.D, (string?)roscas.First(r => r.Item2 == g.D).Item1, g.N) : g)
                       .GroupBy(g => (g.D, g.Item2)).Select(gg => (gg.Key.D, gg.Key.Item2, gg.Sum(x => x.N))).ToList();
        var taladros = new List<TaladroXY>();
        foreach (var (d, rosca, n) in grupos)
            for (var i = 0; i < n; i++)
                for (var intento = 0; intento < 60; intento++)
                {
                    var x = 5.0 * rnd.Next(1, (int)(L / 5)); var y = 5.0 * rnd.Next(1, (int)(W / 5));
                    var pared = d / 2 + 5 + (re is double r0 && (x < r0 + d || x > L - r0 - d) && (y < r0 + d || y > W - r0 - d) ? r0 : 0);
                    if (x < pared || x > L - pared || y < pared || y > W - pared) continue;
                    if (dc is double dcc && Math.Sqrt(Math.Pow(x - L / 2, 2) + Math.Pow(y - W / 2, 2)) < dcc / 2 + d / 2 + 5) continue;
                    if (taladros.Any(h => Math.Sqrt(Math.Pow(h.X - x, 2) + Math.Pow(h.Y - y, 2)) < h.D / 2 + d / 2 + 5)) continue;
                    taladros.Add(new TaladroXY(x, y, d, rosca)); break;
                }
        if (taladros.Count < 2) return SampleGeneral(rnd);
        var principal = taladros.GroupBy(h => h.D).OrderByDescending(g => g.Count()).First().Key;
        return new PlacaParams(L, W, t, 0, 0, 0, 0, principal, dc, null, null, null, re, null, null, taladros);
    }

    public static PartDocument BuildPart(Application app, PlacaParams p, string path, Action<string> log)
    {
        var doc = (PartDocument)app.Documents.Add(DocumentTypeEnum.kPartDocumentObject, Plantilla(app, DocumentTypeEnum.kPartDocumentObject), false);
        try
        {
            var cd = doc.ComponentDefinition; var tg = app.TransientGeometry;
            var sk = cd.Sketches.Add(cd.WorkPlanes[3]); // XY
            sk.SketchLines.AddAsTwoPointRectangle(tg.CreatePoint2d(0, 0), tg.CreatePoint2d(Cm(p.L), Cm(p.W)));
            var placa = cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), $"{p.T} mm",
                PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation);
            placa.Name = "Placa";

            // Radios de esquina (aristas verticales de las 4 esquinas).
            if (p.RadioEsquina is double r)
            {
                var ed = app.TransientObjects.CreateEdgeCollection();
                foreach (Edge e in cd.SurfaceBodies[1].Edges)
                    if (e.Geometry is LineSegment ls && Math.Abs(ls.StartPoint.X - ls.EndPoint.X) < 1e-6 && Math.Abs(ls.StartPoint.Y - ls.EndPoint.Y) < 1e-6)
                        ed.Add(e);
                cd.Features.FilletFeatures.AddSimple(ed, $"{r} mm");
            }

            Face CaraSuperior()
            {
                foreach (Face f in cd.SurfaceBodies[1].Faces)
                    if (f.Geometry is Plane pl && Math.Abs(pl.RootPoint.Z - Cm(p.T)) < 1e-6 && Math.Abs(Math.Abs(pl.Normal.Z) - 1) < 1e-6) return f;
                throw new InvalidOperationException("Cara superior no encontrada");
            }

            // Taladros de la rejilla (HoleFeature pasante o roscado) y agujero central, desde la cara superior.
            Point Mp(double x, double y) => tg.CreatePoint(Cm(x), Cm(y), Cm(p.T));
            var rejilla = p.Xs.SelectMany(x => p.Ys.Select(y => Mp(x, y))).ToList();
            if (p.Taladros != null)
            {
                // Placa general: un HoleFeature por grupo de taladros iguales.
                foreach (var g in p.Taladros.GroupBy(h => (h.D, h.Rosca)))
                {
                    var pts = g.Select(h => Mp(h.X, h.Y)).ToList();
                    if (g.Key.Rosca is string rg)
                    {
                        var paso = rg switch { "M6" => "1", "M8" => "1.25", "M10" => "1.5", _ => "1.75" };
                        Holes.Crear(app, cd, CaraSuperior(), pts, g.Key.D, $"Taladros roscados {rg}", log, Holes.Tipo.Roscado, $"{rg}x{paso}");
                    }
                    else Holes.Crear(app, cd, CaraSuperior(), pts, g.Key.D, $"Taladros Ø{g.Key.D}", log);
                }
            }
            else if (p.Rosca is string rosca)
            {
                var paso = rosca switch { "M6" => "1", "M8" => "1.25", "M10" => "1.5", _ => "1.75" };
                Holes.Crear(app, cd, CaraSuperior(), rejilla, p.DTaladro, $"Taladros roscados {rosca}", log, Holes.Tipo.Roscado, $"{rosca}x{paso}");
            }
            else Holes.Crear(app, cd, CaraSuperior(), rejilla, p.DTaladro, $"Taladros Ø{p.DTaladro}", log);
            if (p.DCentral is double dc) Holes.Crear(app, cd, CaraSuperior(), new[] { Mp(p.L / 2, p.W / 2) }, dc, $"Agujero central Ø{dc}", log);

            // Cajera rectangular centrada.
            if (p.CajeraL is double cl && p.CajeraW is double cw && p.CajeraProf is double cp)
            {
                var sc = cd.Sketches.Add(CaraSuperior());
                Point2d C(double x, double y) => sc.ModelToSketchSpace(tg.CreatePoint(Cm(x), Cm(y), Cm(p.T)));
                sc.SketchLines.AddAsTwoPointRectangle(C(p.L / 2 - cl / 2, p.W / 2 - cw / 2), C(p.L / 2 + cl / 2, p.W / 2 + cw / 2));
                Cut(cd, sc.Profiles.AddForSolid(), $"{cp} mm", "Cajera");
                if (p.CajeraRadio is double cr)
                {
                    // Aristas verticales interiores de la cajera (paralelas a Z, dentro del contorno de la cajera).
                    var ed = app.TransientObjects.CreateEdgeCollection();
                    foreach (Edge e in cd.SurfaceBodies[1].Edges)
                        if (e.Geometry is LineSegment ls && Math.Abs(ls.StartPoint.X - ls.EndPoint.X) < 1e-6 && Math.Abs(ls.StartPoint.Y - ls.EndPoint.Y) < 1e-6
                            && Math.Abs(ls.StartPoint.X - Cm(p.L / 2)) < Cm(cl / 2) + 1e-6 && Math.Abs(ls.StartPoint.Y - Cm(p.W / 2)) < Cm(cw / 2) + 1e-6)
                            ed.Add(e);
                    if (ed.Count == 4) cd.Features.FilletFeatures.AddSimple(ed, $"{cr} mm").Name = "Radios cajera";
                    else log($"    · radios de cajera: {ed.Count} aristas (se esperaban 4), se omiten");
                }
            }

            doc.Update();
            doc.SaveAs(path, false);
            return doc;
        }
        catch { try { doc.Close(true); } catch { } throw; }
    }

    /// <summary>Corte (pasante si depth es null) probando las dos direcciones; valida que retire material.</summary>
    static void Cut(PartComponentDefinition cd, Profile prof, string? depth, string name)
    {
        var v0 = cd.MassProperties.Volume;
        foreach (var dir in new[] { PartFeatureExtentDirectionEnum.kNegativeExtentDirection, PartFeatureExtentDirectionEnum.kPositiveExtentDirection })
        {
            try
            {
                var def = cd.Features.ExtrudeFeatures.CreateExtrudeDefinition(prof, PartFeatureOperationEnum.kCutOperation);
                if (depth == null) def.SetThroughAllExtent(dir); else def.SetDistanceExtent(depth, dir);
                var ex = cd.Features.ExtrudeFeatures.Add(def);
                if (cd.MassProperties.Volume < v0 - 1e-6) { ex.Name = name; return; }
                ex.Delete();
            }
            catch { }
        }
        throw new InvalidOperationException($"No se pudo cortar: {name}");
    }
}
