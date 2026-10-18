using Inventor;
using static SyntheticGen.Inv;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Piezas genéricas para el reconocimiento de elementos (V9, E-055): <c>--piezas-genericas &lt;n&gt; &lt;carpeta&gt; [semilla]</c>.
/// A diferencia de E-054, la geometría de partida NO es el modelo de ninguna familia: es un prisma (con escalón o resalte
/// opcionales), un perfil extruido en L, U o T, o un cuerpo de revolución con 1–4 escalones, macizo o hueco, con medidas
/// al azar. Sobre ella se añaden entre 1 y 4 elementos de mecanizado en caras elegidas al azar (taladros pasantes, ciegos
/// o cajeados, patrones de taladros, colisos, cajeras, ranuras rectas o circulares, chaveteros exteriores e interiores,
/// taladros radiales) y, al final, chaflanes y redondeos en aristas al azar. Así ninguna clase depende de un tipo de pieza.
/// Las caras se etiquetan con el nombre de la función que las crea (<see cref="Caras"/>); solo se guardan los .ipt.
/// </summary>
public static class PiezasGenericas
{
    /// <summary>Cuerpo de partida. En los de revolución el eje es X, de 0 a L, y los tramos van en mm.</summary>
    sealed record Base(string Tipo, List<(double X0, double X1, double R)> Tramos, double Ri, double L);

    /// <param name="soloChapas">E-064: solo chapas finas con contorno poligonal (entallas, pestañas y esquinas cortadas),
    /// que faltaban en el lote de E-055 y son donde más fallaba el clasificador en piezas reales (E-063).</param>
    public static void Run(Application app, int n, string outDir, int semilla, Action<string> log, bool soloChapas = false)
    {
        Directory.CreateDirectory(outDir);
        var rnd = new Random(semilla);
        var hechos = new SortedDictionary<string, int>(); var fallos = new SortedDictionary<string, int>();
        int ok = 0;
        for (var i = 1; i <= n; i++)
        {
            var tipo = soloChapas ? 3 : rnd.Next(3);
            var id = $"GEN-{"PLRC"[tipo]}-{i:0000}";
            var path = Path.Combine(outDir, id + ".ipt");
            var r = new Random(rnd.Next());
            PartDocument? doc = null;
            try
            {
                doc = (PartDocument)app.Documents.Add(DocumentTypeEnum.kPartDocumentObject, Plantilla(app, DocumentTypeEnum.kPartDocumentObject), false);
                var b = tipo switch { 0 => Prisma(doc, r), 1 => Perfil(doc, r), 2 => Revolucion(doc, r), _ => Chapa(doc, r, hechos, fallos) };
                var menu = b.Tipo == "chapa"
                    ? new List<(string Nombre, double Peso, Action<PartDocument, Random, Base> F)>
                    {
                        ("Taladro", 3, Taladro), ("Patrón de taladros", 1.5, PatronTaladros), ("Coliso", 1.5, Coliso),
                    }
                    : new List<(string Nombre, double Peso, Action<PartDocument, Random, Base> F)>
                    {
                        ("Taladro", 3, Taladro), ("Taladro cajeado", 1, TaladroCajeado), ("Patrón de taladros", 1, PatronTaladros),
                        ("Coliso", 1.2, Coliso), ("Cajera", 1.5, Cajera), ("Ranura recta", 1.2, RanuraRecta), ("Plano", 0.6, Rebaje),
                    };
                if (b.Tipo == "revolucion")
                {
                    menu.AddRange(new (string, double, Action<PartDocument, Random, Base>)[]
                        { ("Chavetero", 2, Chavetero), ("Ranura circular", 2, RanuraCircular), ("Taladro radial", 1.5, TaladroRadial) });
                    if (b.Ri > 0) menu.AddRange(new (string, double, Action<PartDocument, Random, Base>)[]
                        { ("Chavetero interior", 1.5, ChaveteroInterior), ("Ranura interior", 1.2, RanuraInterior) });
                }
                var k = 1 + r.Next(4);
                for (var j = 0; j < k; j++)
                {
                    var (nombre, _, f) = Elegir(menu, r);
                    Probar(doc, nombre, () => f(doc, r, b), hechos, fallos);
                }
                if (b.Tipo == "chapa")
                {
                    // En chapa, redondeos en las esquinas del contorno (aristas a lo largo del espesor); sin chaflanes.
                    if (r.NextDouble() < 0.5) Probar(doc, "Redondeo de esquinas", () => RedondeoEsquinas(doc, r), hechos, fallos);
                }
                else
                {
                    if (r.NextDouble() < 0.6) Probar(doc, "Chaflán", () => Chaflan(doc, r), hechos, fallos);
                    if (r.NextDouble() < 0.5) Probar(doc, "Redondeo", () => Redondeo(doc, r), hechos, fallos);
                }
                foreach (PlanarSketch sk in doc.ComponentDefinition.Sketches) sk.Visible = false;
                doc.Update();
                doc.SaveAs(path, false);
                ok++;
                if (i % 25 == 0) log($"  {i}/{n}");
            }
            catch (Exception ex) { log($"  ✗ {id}: {ex.Message}"); }
            finally { try { doc?.Close(true); } catch { } Inv.Liberar(app); }
        }
        log($"Piezas genéricas: {ok}/{n} guardadas");
        log("  elementos añadidos: " + string.Join(", ", hechos.Select(kv => $"{kv.Key} {kv.Value}")));
        log("  intentos fallidos:  " + string.Join(", ", fallos.Select(kv => $"{kv.Key} {kv.Value}")));
        foreach (var (k, m) in Motivos) log($"    · {k}: {m}");
    }

    static (string, double, Action<PartDocument, Random, Base>) Elegir(List<(string Nombre, double Peso, Action<PartDocument, Random, Base> F)> menu, Random rnd)
    {
        var t = rnd.NextDouble() * menu.Sum(m => m.Peso);
        foreach (var m in menu) { t -= m.Peso; if (t <= 0) return m; }
        return menu[^1];
    }

    static readonly Dictionary<string, string> Motivos = new();

    /// <summary>Un elemento se da por añadido solo si la función queda sana; si no, se borra y cuenta como fallo.</summary>
    static void Probar(PartDocument doc, string nombre, Action f, IDictionary<string, int> hechos, IDictionary<string, int> fallos)
    {
        var cd = doc.ComponentDefinition; var n0 = cd.Features.Count;
        try
        {
            f(); doc.Update();
            for (var i = cd.Features.Count; i > n0; i--)
                if (((PartFeature)cd.Features[i]).HealthStatus != HealthStatusEnum.kUpToDateHealth)
                    throw new InvalidOperationException("función con errores");
            hechos[nombre] = hechos.TryGetValue(nombre, out var h) ? h + 1 : 1;
        }
        catch (Exception ex)
        {
            if (!Motivos.ContainsKey(nombre)) Motivos[nombre] = ex.Message;
            for (var i = cd.Features.Count; i > n0; i--) try { ((PartFeature)cd.Features[i]).Delete(false, false, false); } catch { }
            try { doc.Update(); } catch { }
            fallos[nombre] = fallos.TryGetValue(nombre, out var v) ? v + 1 : 1;
        }
    }

    /// <summary>
    /// <c>--imagenes-piezas &lt;carpeta_ipt&gt; &lt;carpeta_png&gt;</c>: vista isométrica de cada pieza con las caras coloreadas
    /// según su etiqueta, para revisar a ojo lo generado.
    /// </summary>
    public static void Imagenes(Application app, string dir, string outDir, Action<string> log)
    {
        Directory.CreateDirectory(outDir);
        var colores = new Dictionary<string, (byte R, byte G, byte B)>
        {
            ["base"] = (205, 205, 205), ["chaflan"] = (230, 159, 0), ["redondeo"] = (86, 180, 233), ["taladro"] = (0, 158, 115),
            ["chavetero"] = (213, 94, 0), ["ranura"] = (204, 121, 167), ["cajera"] = (0, 90, 181),
        };
        foreach (var f in Directory.GetFiles(dir, "*.ipt").OrderBy(x => x))
        {
            PartDocument? doc = null;
            try
            {
                doc = (PartDocument)app.Documents.Open(f, true);
                var estilos = new Dictionary<string, RenderStyle>();
                foreach (var (k, c) in colores)
                {
                    RenderStyle st;
                    try { st = doc.RenderStyles[$"V9 {k}"]; } catch { st = doc.RenderStyles.Add($"V9 {k}"); }
                    st.SetDiffuseColor(c.R, c.G, c.B); st.SetAmbientColor(c.R, c.G, c.B);
                    estilos[k] = st;
                }
                foreach (Face fc in Cuerpo(doc).Faces) fc.SetRenderStyle(StyleSourceTypeEnum.kOverrideRenderStyle, estilos[Caras.Etiqueta(fc)]);
                var v = app.ActiveView; var cam = v.Camera;
                cam.ViewOrientationType = ViewOrientationTypeEnum.kIsoTopRightViewOrientation; cam.Fit(); cam.Apply();
                v.SaveAsBitmap(Path.Combine(outDir, Path.GetFileNameWithoutExtension(f) + ".png"), 700, 520);
            }
            catch (Exception ex) { log($"  ✗ {Path.GetFileName(f)}: {ex.Message}"); }
            finally { try { doc?.Close(true); } catch { } Inv.Liberar(app); }
        }
    }

    static double U(Random r, double a, double b) => a + (b - a) * r.NextDouble();
    static TransientGeometry Tg(PartDocument d) => ((Application)d.Parent).TransientGeometry;
    static SurfaceBody Cuerpo(PartDocument d) => d.ComponentDefinition.SurfaceBodies[1];

    // ── Cuerpos de partida ────────────────────────────────────────────────────────────────────────────────────────

    static Base Prisma(PartDocument d, Random r)
    {
        var cd = d.ComponentDefinition; var tg = Tg(d);
        double L = Math.Round(U(r, 30, 160)), W = Math.Round(U(r, 20, L)), H = Math.Round(U(r, 4, Math.Min(60, W)));
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        sk.SketchLines.AddAsTwoPointRectangle(tg.CreatePoint2d(0, 0), tg.CreatePoint2d(Cm(L), Cm(W)));
        cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), $"{H} mm",
            PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation).Name = "Prisma";
        var x = r.NextDouble();
        if (x < 0.35 && H >= 8)
        {
            // Escalón: se rebaja una franja a lo largo de un borde superior.
            var e = Math.Round(U(r, 0.2, 0.45) * L); var h = Math.Round(U(r, 0.3, 0.6) * H, 1);
            var s2 = cd.Sketches.Add(cd.WorkPlanes[2]);      // XZ
            Poligono(s2, new[] { P3(tg, L - e, 0, H - h), P3(tg, L + 1, 0, H - h), P3(tg, L + 1, 0, H + 1), P3(tg, L - e, 0, H + 1) });
            PiezasAleatorias.Cortar(cd, s2.Profiles.AddForSolid(), $"{2 * W + 2} mm", "Escalón", simetrico: true);
        }
        else if (x < 0.6)
        {
            // Resalte cilíndrico o rectangular sobre la cara superior.
            var sup = CaraMasExtrema(d, 2, true);
            var s2 = cd.Sketches.Add(sup);
            var hr = Math.Round(U(r, 3, 25));
            if (r.NextDouble() < 0.5)
                s2.SketchCircles.AddByCenterRadius(s2.ModelToSketchSpace(P3(tg, L * U(r, 0.35, 0.65), W * U(r, 0.35, 0.65), H)), Cm(Math.Min(L, W) * U(r, 0.12, 0.3)));
            else
            {
                double a = L * U(r, 0.2, 0.5), c = W * U(r, 0.2, 0.5), x0 = (L - a) * r.NextDouble(), y0 = (W - c) * r.NextDouble();
                Poligono(s2, new[] { P3(tg, x0, y0, H), P3(tg, x0 + a, y0, H), P3(tg, x0 + a, y0 + c, H), P3(tg, x0, y0 + c, H) });
            }
            var ex = cd.Features.ExtrudeFeatures.CreateExtrudeDefinition(s2.Profiles.AddForSolid(), PartFeatureOperationEnum.kJoinOperation);
            ex.SetDistanceExtent($"{hr} mm", PartFeatureExtentDirectionEnum.kPositiveExtentDirection);
            try { cd.Features.ExtrudeFeatures.Add(ex).Name = "Resalte"; }
            catch { ex.SetDistanceExtent($"{hr} mm", PartFeatureExtentDirectionEnum.kNegativeExtentDirection); cd.Features.ExtrudeFeatures.Add(ex).Name = "Resalte"; }
        }
        return new Base("prisma", new(), 0, L);
    }

    static Base Perfil(PartDocument d, Random r)
    {
        var cd = d.ComponentDefinition; var tg = Tg(d);
        double a = Math.Round(U(r, 20, 120)), b = Math.Round(U(r, 15, 100)), t = Math.Round(U(r, 3, Math.Min(a, b) / 3), 1);
        double D = Math.Round(U(r, 10, 140));
        var forma = r.Next(3);
        (double, double)[] p = forma switch
        {
            0 => new[] { (0.0, 0.0), (a, 0), (a, t), (t, t), (t, b), (0, b) },                                       // L
            1 => new[] { (0.0, 0.0), (a, 0), (a, b), (a - t, b), (a - t, t), (t, t), (t, b), (0, b) },               // U
            _ => new[] { (0.0, 0.0), (a, 0), (a, t), (a / 2 + t / 2, t), (a / 2 + t / 2, b), (a / 2 - t / 2, b), (a / 2 - t / 2, t), (0, t) }, // T
        };
        if (forma == 1 && a < 3 * t) return Perfil(d, r);
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        Poligono(sk, p.Select(q => P3(tg, q.Item1, q.Item2, 0)).ToArray());
        cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), $"{D} mm",
            PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation).Name = "Perfil";
        return new Base("perfil", new(), 0, a);
    }

    /// <summary>
    /// Chapa (E-064): rectángulo de 1 a 4 mm de espesor con un contorno poligonal: entallas rectangulares hacia dentro,
    /// pestañas hacia fuera y esquinas cortadas a 45°. Todo forma parte del contorno: etiqueta «base», como en la lectura de
    /// placas (las caras del canto son base).
    /// </summary>
    static Base Chapa(PartDocument d, Random r, IDictionary<string, int> hechos, IDictionary<string, int> fallos)
    {
        var cd = d.ComponentDefinition; var tg = Tg(d);
        double L = Math.Round(U(r, 60, 400)), W = Math.Round(U(r, 40, Math.Min(300, L))), T = new[] { 1.0, 1.5, 2, 3, 4 }[r.Next(5)];
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        sk.SketchLines.AddAsTwoPointRectangle(tg.CreatePoint2d(0, 0), tg.CreatePoint2d(Cm(L), Cm(W)));
        cd.Features.ExtrudeFeatures.AddByDistanceExtent(sk.Profiles.AddForSolid(), $"{T} mm",
            PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kNewBodyOperation).Name = "Chapa";
        // Rectángulo (mm) en el plano XY, cortado o añadido a todo el espesor.
        void Rect(string nombre, double x0, double y0, double x1, double y1, bool cortar) => Probar(d, nombre, () =>
        {
            var s2 = cd.Sketches.Add(cd.WorkPlanes[3]);
            s2.SketchLines.AddAsTwoPointRectangle(tg.CreatePoint2d(Cm(x0), Cm(y0)), tg.CreatePoint2d(Cm(x1), Cm(y1)));
            if (cortar) PiezasAleatorias.Cortar(cd, s2.Profiles.AddForSolid(), $"{2 * T + 2} mm", nombre, simetrico: true);
            else cd.Features.ExtrudeFeatures.AddByDistanceExtent(s2.Profiles.AddForSolid(), $"{T} mm",
                PartFeatureExtentDirectionEnum.kPositiveExtentDirection, PartFeatureOperationEnum.kJoinOperation).Name = nombre;
        }, hechos, fallos);
        // Entallas y pestañas en lados al azar.
        for (var i = 0; i < r.Next(0, 6); i++)
        {
            var lado = r.Next(4); var largoLado = lado % 2 == 0 ? L : W;
            var w = Math.Round(U(r, 5, Math.Min(40, largoLado / 4))); var p0 = Math.Round(U(r, 0.15, 0.85) * (largoLado - w));
            var prof = Math.Round(U(r, 3, Math.Min(25, (lado % 2 == 0 ? W : L) / 4)));
            var pestaña = r.NextDouble() < 0.35;
            var (a, bb) = (pestaña ? -prof : -1, pestaña ? 0 : prof);       // hacia fuera (pestaña) o hacia dentro (entalla)
            switch (lado)
            {
                case 0: Rect(pestaña ? "Pestaña" : "Entalla", p0, a, p0 + w, bb, !pestaña); break;                       // abajo
                case 1: Rect(pestaña ? "Pestaña" : "Entalla", L - bb, p0, L - a, p0 + w, !pestaña); break;               // derecha
                case 2: Rect(pestaña ? "Pestaña" : "Entalla", p0, W - bb, p0 + w, W - a, !pestaña); break;               // arriba
                default: Rect(pestaña ? "Pestaña" : "Entalla", a, p0, bb, p0 + w, !pestaña); break;                      // izquierda
            }
        }
        // Esquinas cortadas a 45°.
        foreach (var (cx, cy, sx, sy) in new[] { (0.0, 0.0, 1, 1), (L, 0.0, -1, 1), (L, W, -1, -1), (0.0, W, 1, -1) })
        {
            if (r.NextDouble() > 0.3) continue;
            var c = Math.Round(U(r, 3, Math.Min(15, Math.Min(L, W) / 6)));
            Probar(d, "Esquina cortada", () =>
            {
                var s3 = cd.Sketches.Add(cd.WorkPlanes[3]);
                var p1 = tg.CreatePoint2d(Cm(cx - sx), Cm(cy - sy)); var p2 = tg.CreatePoint2d(Cm(cx + sx * c), Cm(cy - sy)); var p3 = tg.CreatePoint2d(Cm(cx - sx), Cm(cy + sy * c));
                var l1 = s3.SketchLines.AddByTwoPoints(p1, p2); var l2 = s3.SketchLines.AddByTwoPoints(l1.EndSketchPoint, p3);
                s3.SketchLines.AddByTwoPoints(l2.EndSketchPoint, l1.StartSketchPoint);
                PiezasAleatorias.Cortar(cd, s3.Profiles.AddForSolid(), $"{2 * T + 2} mm", "Esquina cortada", simetrico: true);
            }, hechos, fallos);
        }
        return new Base("chapa", new(), 0, L);
    }

    /// <summary>Redondeos en esquinas del contorno de una chapa: aristas rectas a lo largo del espesor (Z).</summary>
    static void RedondeoEsquinas(PartDocument d, Random r)
    {
        var cd = d.ComponentDefinition; var to = ((Application)d.Parent).TransientObjects;
        var verticales = new List<Edge>();
        foreach (Edge e in Cuerpo(d).Edges)
            if (e.Geometry is LineSegment ls && Math.Abs(ls.StartPoint.X - ls.EndPoint.X) < 1e-6 && Math.Abs(ls.StartPoint.Y - ls.EndPoint.Y) < 1e-6) verticales.Add(e);
        for (var intento = 0; intento < 5; intento++)
        {
            var ed = to.CreateEdgeCollection();
            foreach (var e in verticales.OrderBy(_ => r.Next()).Take(1 + r.Next(intento < 2 ? 4 : 1))) ed.Add(e);
            try { cd.Features.FilletFeatures.AddSimple(ed, $"{U(r, 1, 6) / (1 + intento):0.##} mm").Name = "Redondeo"; return; }
            catch { }
        }
        throw new InvalidOperationException("redondeo imposible");
    }

    static Base Revolucion(PartDocument d, Random r)
    {
        var cd = d.ComponentDefinition; var tg = Tg(d);
        var n = 1 + r.Next(4);
        var disco = r.NextDouble() < 0.35;
        var tramos = new List<(double X0, double X1, double R)>();
        double x = 0, rMin = double.MaxValue;
        for (var i = 0; i < n; i++)
        {
            double R;
            do R = Math.Round(U(r, 5, 60)); while (tramos.Count > 0 && Math.Abs(R - tramos[^1].R) < 2);
            var l = Math.Round(disco ? U(r, 4, 25) : U(r, 8, 70));
            tramos.Add((x, x + l, R)); x += l; rMin = Math.Min(rMin, R);
        }
        var ri = r.NextDouble() < 0.45 && rMin >= 7 ? Math.Round(U(r, 2, rMin - 4), 1) : 0;
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);         // XY, eje X
        var pts = new List<Point> { P3(tg, 0, ri, 0) };
        foreach (var (x0, x1, R) in tramos) { pts.Add(P3(tg, x0, R, 0)); pts.Add(P3(tg, x1, R, 0)); }
        pts.Add(P3(tg, x, ri, 0));
        Poligono(sk, pts.ToArray());
        cd.Features.RevolveFeatures.AddFull(sk.Profiles.AddForSolid(), cd.WorkAxes[1], PartFeatureOperationEnum.kNewBodyOperation).Name = "Revolución";
        return new Base("revolucion", tramos, ri, x);
    }

    // ── Utilidades geométricas ────────────────────────────────────────────────────────────────────────────────────

    static Point P3(TransientGeometry tg, double xmm, double ymm, double zmm) => tg.CreatePoint(Cm(xmm), Cm(ymm), Cm(zmm));

    /// <summary>Polígono cerrado a partir de puntos del modelo (cm), proyectados al boceto.</summary>
    static void Poligono(PlanarSketch sk, Point[] pts)
    {
        SketchLine? primera = null, prev = null;
        for (var i = 0; i < pts.Length; i++)
        {
            object a = prev != null ? prev.EndSketchPoint : sk.ModelToSketchSpace(pts[i]);
            object b = i == pts.Length - 1 ? primera!.StartSketchPoint : sk.ModelToSketchSpace(pts[i + 1]);
            var l = sk.SketchLines.AddByTwoPoints(a, b);
            primera ??= l; prev = l;
        }
    }

    static Face CaraMasExtrema(PartDocument d, int eje, bool max)
    {
        var rb = Cuerpo(d).RangeBox;
        var v = eje switch { 0 => max ? rb.MaxPoint.X : rb.MinPoint.X, 1 => max ? rb.MaxPoint.Y : rb.MinPoint.Y, _ => max ? rb.MaxPoint.Z : rb.MinPoint.Z };
        foreach (Face f in Cuerpo(d).Faces)
            if (f.Geometry is Plane pl)
            {
                var nn = eje switch { 0 => pl.Normal.X, 1 => pl.Normal.Y, _ => pl.Normal.Z };
                var c = eje switch { 0 => pl.RootPoint.X, 1 => pl.RootPoint.Y, _ => pl.RootPoint.Z };
                if (Math.Abs(Math.Abs(nn) - 1) < 1e-6 && Math.Abs(c - v) < 1e-6) return f;
            }
        throw new InvalidOperationException("sin cara extrema");
    }

    /// <summary>Cara plana al azar (pesada por la raíz del área) y una base ortonormal (u, v) en su plano.</summary>
    static (Face Cara, double[] N, double[] Uu, double[] Vv) CaraPlana(PartDocument d, Random r, double areaMinCm2)
    {
        var caras = new List<(Face, double)>();
        foreach (Face f in Cuerpo(d).Faces)
            if (f.Geometry is Plane && f.Evaluator.Area >= areaMinCm2) caras.Add((f, Math.Sqrt(f.Evaluator.Area)));
        if (caras.Count == 0) throw new InvalidOperationException("sin caras planas");
        var t = r.NextDouble() * caras.Sum(c => c.Item2);
        var cara = caras[^1].Item1;
        foreach (var (f, w) in caras) { t -= w; if (t <= 0) { cara = f; break; } }
        var pl = (Plane)cara.Geometry;
        double[] n = { pl.Normal.X, pl.Normal.Y, pl.Normal.Z };
        double[] a = Math.Abs(n[0]) < 0.9 ? new[] { 1.0, 0, 0 } : new[] { 0.0, 1, 0 };
        var dot = a[0] * n[0] + a[1] * n[1] + a[2] * n[2];
        double[] u = { a[0] - dot * n[0], a[1] - dot * n[1], a[2] - dot * n[2] };
        var nu = Math.Sqrt(u.Sum(c => c * c)); u = u.Select(c => c / nu).ToArray();
        double[] v = { n[1] * u[2] - n[2] * u[1], n[2] * u[0] - n[0] * u[2], n[0] * u[1] - n[1] * u[0] };
        return (cara, n, u, v);
    }

    /// <summary>Punto al azar del plano de la cara, dentro de su caja (cm).</summary>
    static double[] PuntoEnPlano(Face cara, double[] n, Random r)
    {
        var fr = cara.Evaluator.RangeBox; var pl = (Plane)cara.Geometry;
        double[] p = { U(r, fr.MinPoint.X, fr.MaxPoint.X), U(r, fr.MinPoint.Y, fr.MaxPoint.Y), U(r, fr.MinPoint.Z, fr.MaxPoint.Z) };
        var s = (p[0] - pl.RootPoint.X) * n[0] + (p[1] - pl.RootPoint.Y) * n[1] + (p[2] - pl.RootPoint.Z) * n[2];
        return new[] { p[0] - s * n[0], p[1] - s * n[1], p[2] - s * n[2] };
    }

    static Point Pt(TransientGeometry tg, double[] c, double[] u, double[] v, double a, double b)
        => tg.CreatePoint(c[0] + a * u[0] + b * v[0], c[1] + a * u[1] + b * v[1], c[2] + a * u[2] + b * v[2]);

    static bool EnCara(Face f, Point p)
    {
        try { return f.GetClosestPointTo(p).DistanceTo(p) < 1e-5; } catch { return false; }
    }

    /// <summary>¿Cabe en la cara un contorno (muestreado) alrededor del centro c? Coordenadas locales (a, b) en cm.</summary>
    static bool Cabe(Face f, TransientGeometry tg, double[] c, double[] u, double[] v, IEnumerable<(double A, double B)> contorno)
        => EnCara(f, Pt(tg, c, u, v, 0, 0)) && contorno.All(q => EnCara(f, Pt(tg, c, u, v, q.A, q.B)));

    static IEnumerable<(double, double)> Circulo(double r, int k = 16)
        => Enumerable.Range(0, k).Select(i => (r * Math.Cos(2 * Math.PI * i / k), r * Math.Sin(2 * Math.PI * i / k)));

    static IEnumerable<(double, double)> Rectangulo(double a, double b, int k = 5)
        => Enumerable.Range(0, k + 1).SelectMany(i => new[] { (-a / 2 + a * i / k, -b / 2), (-a / 2 + a * i / k, b / 2), (-a / 2, -b / 2 + b * i / k), (a / 2, -b / 2 + b * i / k) });

    /// <summary>Extensión del cuerpo a lo largo de una dirección (cm).</summary>
    static double Espesor(PartDocument d, double[] n)
    {
        var rb = Cuerpo(d).RangeBox;
        return Math.Abs(n[0]) * (rb.MaxPoint.X - rb.MinPoint.X) + Math.Abs(n[1]) * (rb.MaxPoint.Y - rb.MinPoint.Y) + Math.Abs(n[2]) * (rb.MaxPoint.Z - rb.MinPoint.Z);
    }

    /// <summary>Profundidad que atraviesa la pieza (más fiable que «a través de todo» desde caras interiores).</summary>
    static string Pasante(PartDocument d, double[] n) => $"{Espesor(d, n) * 10 + 2:0.##} mm";

    /// <summary>Busca en una cara plana un sitio donde quepa el contorno; devuelve la cara, su base y el centro.</summary>
    static (Face Cara, double[] N, double[] Uu, double[] Vv, double[] C) Sitio(PartDocument d, Random r, Func<double, double, IEnumerable<(double, double)>?> contorno, double areaMin = 0.5)
    {
        var tg = Tg(d);
        for (var intento = 0; intento < 6; intento++)
        {
            var (cara, n, u, v) = CaraPlana(d, r, areaMin);
            var fr = cara.Evaluator.RangeBox;
            var dims = new[] { fr.MaxPoint.X - fr.MinPoint.X, fr.MaxPoint.Y - fr.MinPoint.Y, fr.MaxPoint.Z - fr.MinPoint.Z }.OrderByDescending(x => x).ToArray();
            var cont = contorno(dims[0], dims[1]);
            if (cont == null) continue;
            var lista = cont.ToList();
            for (var k = 0; k < 15; k++)
            {
                var c = PuntoEnPlano(cara, n, r);
                if (Cabe(cara, tg, c, u, v, lista)) return (cara, n, u, v, c);
            }
        }
        throw new InvalidOperationException("no hay sitio");
    }

    // ── Elementos ─────────────────────────────────────────────────────────────────────────────────────────────────

    static void Taladro(PartDocument d, Random r, Base b)
    {
        double rad = 0;
        var (cara, n, u, v, c) = Sitio(d, r, (l1, l2) => { rad = Math.Max(0.1, l2 * U(r, 0.08, 0.3)); return Circulo(rad + 0.1); });
        var sk = d.ComponentDefinition.Sketches.Add(cara);
        sk.SketchCircles.AddByCenterRadius(sk.ModelToSketchSpace(Pt(Tg(d), c, u, v, 0, 0)), rad);
        var pasante = b.Tipo == "chapa" || r.NextDouble() < 0.55;
        PiezasAleatorias.Cortar(d.ComponentDefinition, sk.Profiles.AddForSolid(), pasante ? Pasante(d, n) : $"{Espesor(d, n) * 10 * U(r, 0.15, 0.6):0.##} mm", pasante ? "Taladro pasante" : "Taladro ciego");
    }

    static void TaladroCajeado(PartDocument d, Random r, Base b)
    {
        double rad = 0;
        var (cara, n, u, v, c) = Sitio(d, r, (l1, l2) => { rad = Math.Max(0.15, l2 * U(r, 0.06, 0.18)); return Circulo(rad * 1.8 + 0.1); });
        var cd = d.ComponentDefinition; var tg = Tg(d); var esp = Espesor(d, n) * 10;
        var s1 = cd.Sketches.Add(cara);
        s1.SketchCircles.AddByCenterRadius(s1.ModelToSketchSpace(Pt(tg, c, u, v, 0, 0)), rad * U(r, 1.5, 1.8));
        PiezasAleatorias.Cortar(cd, s1.Profiles.AddForSolid(), $"{Math.Min(esp * 0.4, rad * 10 * U(r, 0.8, 1.5)):0.##} mm", "Taladro cajeado (alojamiento)");
        var s2 = cd.Sketches.Add(cara);
        s2.SketchCircles.AddByCenterRadius(s2.ModelToSketchSpace(Pt(tg, c, u, v, 0, 0)), rad);
        PiezasAleatorias.Cortar(cd, s2.Profiles.AddForSolid(), Pasante(d, n), "Taladro cajeado");
    }

    static void PatronTaladros(PartDocument d, Random r, Base b)
    {
        // n taladros iguales en fila o en círculo, en un mismo boceto y un solo corte.
        double rad = 0, paso = 0; var nk = 2 + r.Next(5); var circ = r.NextDouble() < 0.5;
        var (cara, n, u, v, c) = Sitio(d, r, (l1, l2) =>
        {
            rad = Math.Max(0.1, l2 * U(r, 0.04, 0.1));
            paso = circ ? l2 * U(r, 0.2, 0.38) : Math.Min(l1 * 0.8 / (nk - 1), rad * U(r, 3, 6));
            var centros = Centros(nk, paso, circ).ToList();
            return centros.SelectMany(q => Circulo(rad + 0.08, 8).Select(p => (q.Item1 + p.Item1, q.Item2 + p.Item2)));
        });
        var sk = d.ComponentDefinition.Sketches.Add(cara);
        foreach (var (a, bb) in Centros(nk, paso, circ)) sk.SketchCircles.AddByCenterRadius(sk.ModelToSketchSpace(Pt(Tg(d), c, u, v, a, bb)), rad);
        PiezasAleatorias.Cortar(d.ComponentDefinition, sk.Profiles.AddForSolid(), b.Tipo == "chapa" || r.NextDouble() < 0.6 ? Pasante(d, n) : $"{Espesor(d, n) * 10 * U(r, 0.15, 0.5):0.##} mm", "Taladros en patrón");
    }

    static IEnumerable<(double, double)> Centros(int n, double paso, bool circ)
        => circ ? Enumerable.Range(0, n).Select(i => (paso * Math.Cos(2 * Math.PI * i / n), paso * Math.Sin(2 * Math.PI * i / n)))
                : Enumerable.Range(0, n).Select(i => (paso * (i - (n - 1) / 2.0), 0.0));

    static void Coliso(PartDocument d, Random r, Base b)
    {
        double l = 0, w = 0;
        var (cara, n, u, v, c) = Sitio(d, r, (l1, l2) =>
        {
            w = Math.Max(0.2, l2 * U(r, 0.08, 0.2)); l = w * U(r, 1.5, 4);
            return Rectangulo(l + w + 0.2, w + 0.2);
        });
        var sk = d.ComponentDefinition.Sketches.Add(cara); var tg = Tg(d);
        Point2d P(double a, double bb) => sk.ModelToSketchSpace(Pt(tg, c, u, v, a, bb));
        var l1 = sk.SketchLines.AddByTwoPoints(P(-l / 2, -w / 2), P(l / 2, -w / 2));
        var l2 = sk.SketchLines.AddByTwoPoints(P(-l / 2, w / 2), P(l / 2, w / 2));
        // Arcos de extremo por tres puntos: el punto medio, hacia fuera, fija el sentido sea cual sea la orientación del boceto.
        sk.SketchArcs.AddByThreePoints(l1.StartSketchPoint, P(-l / 2 - w / 2, 0), l2.StartSketchPoint);
        sk.SketchArcs.AddByThreePoints(l1.EndSketchPoint, P(l / 2 + w / 2, 0), l2.EndSketchPoint);
        PiezasAleatorias.Cortar(d.ComponentDefinition, sk.Profiles.AddForSolid(), b.Tipo == "chapa" || r.NextDouble() < 0.5 ? Pasante(d, n) : $"{Espesor(d, n) * 10 * U(r, 0.15, 0.5):0.##} mm", "Chavetero coliso");
    }

    static void Cajera(PartDocument d, Random r, Base b)
    {
        double a = 0, bb = 0;
        var (cara, n, u, v, c) = Sitio(d, r, (l1, l2) => { a = l1 * U(r, 0.15, 0.5); bb = l2 * U(r, 0.2, 0.55); return Rectangulo(a + 0.3, bb + 0.3); }, 2);
        var cd = d.ComponentDefinition; var tg = Tg(d);
        var sk = cd.Sketches.Add(cara);
        Poligono(sk, new[] { Pt(tg, c, u, v, -a / 2, -bb / 2), Pt(tg, c, u, v, a / 2, -bb / 2), Pt(tg, c, u, v, a / 2, bb / 2), Pt(tg, c, u, v, -a / 2, bb / 2) });
        PiezasAleatorias.Cortar(cd, sk.Profiles.AddForSolid(), $"{Espesor(d, n) * 10 * U(r, 0.15, 0.45):0.##} mm", "Cajera");
        if (r.NextDouble() < 0.6)
        {
            // Radios en las cuatro aristas de rincón (paralelas a la normal de la cara).
            var feat = (PartFeature)cd.Features[cd.Features.Count];
            var ed = ((Application)d.Parent).TransientObjects.CreateEdgeCollection();
            var vistas = new HashSet<string>();
            foreach (Face f in feat.Faces)
                foreach (Edge e in f.Edges)
                    if (e.Geometry is LineSegment ls)
                    {
                        double[] dir = { ls.EndPoint.X - ls.StartPoint.X, ls.EndPoint.Y - ls.StartPoint.Y, ls.EndPoint.Z - ls.StartPoint.Z };
                        var len = Math.Sqrt(dir.Sum(x => x * x));
                        var par = Math.Abs(Math.Abs((dir[0] * n[0] + dir[1] * n[1] + dir[2] * n[2]) / len) - 1) < 1e-6;
                        var clave = $"{ls.StartPoint.X:F5}{ls.StartPoint.Y:F5}{ls.StartPoint.Z:F5}{ls.EndPoint.X:F5}{ls.EndPoint.Y:F5}{ls.EndPoint.Z:F5}";
                        if (par && vistas.Add(clave)) ed.Add(e);
                    }
            if (ed.Count == 4)
            {
                var rr = Math.Min(a, bb) * 10 * U(r, 0.08, 0.3);
                try { cd.Features.FilletFeatures.AddSimple(ed, $"{rr:0.##} mm").Name = "Radios cajera"; } catch { }
            }
        }
    }

    static void RanuraRecta(PartDocument d, Random r, Base b)
    {
        // Ranura que cruza la cara de lado a lado (el rectángulo sobresale de la cara).
        var cd = d.ComponentDefinition; var tg = Tg(d);
        Face cara = null!; double[] n = null!, u = null!, v = null!, c = null!; var hay = false;
        for (var k = 0; k < 20 && !hay; k++)
        {
            (cara, n, u, v) = CaraPlana(d, r, 1);
            c = PuntoEnPlano(cara, n, r);
            hay = EnCara(cara, Pt(tg, c, u, v, 0, 0));
        }
        if (!hay) throw new InvalidOperationException("centro fuera de la cara");
        var fr = cara.Evaluator.RangeBox;
        var diag = Math.Sqrt(Math.Pow(fr.MaxPoint.X - fr.MinPoint.X, 2) + Math.Pow(fr.MaxPoint.Y - fr.MinPoint.Y, 2) + Math.Pow(fr.MaxPoint.Z - fr.MinPoint.Z, 2));
        var w = Math.Max(0.1, diag * U(r, 0.04, 0.12));
        var largo = diag + 2;
        var (ua, va) = r.Next(2) == 0 ? (u, v) : (v, u);
        var sk = cd.Sketches.Add(cara);
        Poligono(sk, new[] { Pt(tg, c, ua, va, -largo, -w / 2), Pt(tg, c, ua, va, largo, -w / 2), Pt(tg, c, ua, va, largo, w / 2), Pt(tg, c, ua, va, -largo, w / 2) });
        PiezasAleatorias.Cortar(cd, sk.Profiles.AddForSolid(), $"{Math.Min(Espesor(d, n) * 0.35, w * U(r, 0.4, 1.2)) * 10:0.##} mm", "Ranura recta");
    }

    static void Rebaje(PartDocument d, Random r, Base b)
    {
        // Plano o rebaje (forma de la pieza, etiqueta «base»): se corta una franja paralela a una cara plana.
        var cd = d.ComponentDefinition; var tg = Tg(d);
        if (b.Tipo == "revolucion")
        {
            var (x0, x1, R) = b.Tramos[r.Next(b.Tramos.Count)];
            var h = R * U(r, 0.08, 0.2);
            var wp = cd.WorkPlanes.AddByPlaneAndOffset(cd.WorkPlanes[3], $"{R - h} mm"); wp.Visible = false;
            var sk = cd.Sketches.Add(wp);
            var xa = x0 + (x1 - x0) * U(r, 0, 0.3); var xb = x1 - (x1 - x0) * U(r, 0, 0.3);
            Poligono(sk, new[] { P3(tg, xa, -R - 1, R - h), P3(tg, xb, -R - 1, R - h), P3(tg, xb, R + 1, R - h), P3(tg, xa, R + 1, R - h) });
            PiezasAleatorias.Cortar(cd, sk.Profiles.AddForSolid(), $"{h + 2} mm", "Plano");
            return;
        }
        var (cara, n, u, v) = CaraPlana(d, r, 1);
        var fr = cara.Evaluator.RangeBox;
        var diag = Math.Sqrt(Math.Pow(fr.MaxPoint.X - fr.MinPoint.X, 2) + Math.Pow(fr.MaxPoint.Y - fr.MinPoint.Y, 2) + Math.Pow(fr.MaxPoint.Z - fr.MinPoint.Z, 2));
        var c = PuntoEnPlano(cara, n, r);
        var sk2 = cd.Sketches.Add(cara);
        // Medio plano: desde el centro elegido hasta más allá del borde.
        Poligono(sk2, new[] { Pt(tg, c, u, v, 0, -diag - 1), Pt(tg, c, u, v, diag + 1, -diag - 1), Pt(tg, c, u, v, diag + 1, diag + 1), Pt(tg, c, u, v, 0, diag + 1) });
        PiezasAleatorias.Cortar(cd, sk2.Profiles.AddForSolid(), $"{Espesor(d, n) * 10 * U(r, 0.15, 0.4):0.##} mm", "Rebaje");
    }

    static (double X0, double X1, double R) Tramo(Base b, Random r, double lMin)
    {
        var c = b.Tramos.Where(t => t.X1 - t.X0 >= lMin).ToList();
        if (c.Count == 0) throw new InvalidOperationException("sin tramo suficiente");
        return c[r.Next(c.Count)];
    }

    static void Chavetero(PartDocument d, Random r, Base b)
    {
        // Chavetero de extremos redondos sobre un tramo, cortado desde un plano tangente al cilindro (+Z).
        var (x0, x1, R) = Tramo(b, r, 8);
        if (R - b.Ri < 3) throw new InvalidOperationException("pared delgada");
        var cd = d.ComponentDefinition; var tg = Tg(d);
        var w = Math.Round(R * U(r, 0.35, 0.6), 1); var t = Math.Min(R * U(r, 0.15, 0.3), (R - b.Ri) * 0.5);
        var l = Math.Max(w * 1.2, (x1 - x0) * U(r, 0.4, 0.85) - w); var xc = (x0 + x1) / 2 + ((x1 - x0) - l - w) / 2 * U(r, -0.8, 0.8);
        var wp = cd.WorkPlanes.AddByPlaneAndOffset(cd.WorkPlanes[3], $"{R} mm"); wp.Visible = false;
        var sk = cd.Sketches.Add(wp);
        Point2d P(double x, double y) => sk.ModelToSketchSpace(P3(tg, x, y, R));
        var l1 = sk.SketchLines.AddByTwoPoints(P(xc - l / 2, -w / 2), P(xc + l / 2, -w / 2));
        var l2 = sk.SketchLines.AddByTwoPoints(P(xc - l / 2, w / 2), P(xc + l / 2, w / 2));
        sk.SketchArcs.AddByThreePoints(l1.StartSketchPoint, P(xc - l / 2 - w / 2, 0), l2.StartSketchPoint);
        sk.SketchArcs.AddByThreePoints(l1.EndSketchPoint, P(xc + l / 2 + w / 2, 0), l2.EndSketchPoint);
        PiezasAleatorias.Cortar(cd, sk.Profiles.AddForSolid(), $"{t:0.##} mm", "Chavetero");
    }

    static void RanuraCircular(PartDocument d, Random r, Base b)
    {
        var (x0, x1, R) = Tramo(b, r, 4);
        var m = Math.Min(Math.Round(U(r, 1, 4), 1), (x1 - x0) * 0.4); var prof = Math.Min(Math.Round(U(r, 0.5, 3), 1), (R - b.Ri) * 0.4);
        if (prof < 0.3) throw new InvalidOperationException("pared delgada");
        var xa = x0 + (x1 - x0 - m) * U(r, 0.15, 0.85);
        var cd = d.ComponentDefinition; var tg = Tg(d);
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        Poligono(sk, new[] { P3(tg, xa, R - prof, 0), P3(tg, xa + m, R - prof, 0), P3(tg, xa + m, R + 2, 0), P3(tg, xa, R + 2, 0) });
        cd.Features.RevolveFeatures.AddFull(sk.Profiles.AddForSolid(), cd.WorkAxes[1], PartFeatureOperationEnum.kCutOperation).Name = "Ranura circular";
    }

    static void RanuraInterior(PartDocument d, Random r, Base b)
    {
        var (x0, x1, R) = Tramo(b, r, 5);
        var m = Math.Min(Math.Round(U(r, 1, 3), 1), (x1 - x0) * 0.4); var prof = Math.Min(Math.Round(U(r, 0.4, 2), 1), (R - b.Ri) * 0.35);
        if (prof < 0.3) throw new InvalidOperationException("pared delgada");
        var xa = x0 + (x1 - x0 - m) * U(r, 0.15, 0.85);
        var cd = d.ComponentDefinition; var tg = Tg(d);
        var sk = cd.Sketches.Add(cd.WorkPlanes[3]);
        Poligono(sk, new[] { P3(tg, xa, b.Ri - 0.5, 0), P3(tg, xa + m, b.Ri - 0.5, 0), P3(tg, xa + m, b.Ri + prof, 0), P3(tg, xa, b.Ri + prof, 0) });
        cd.Features.RevolveFeatures.AddFull(sk.Profiles.AddForSolid(), cd.WorkAxes[1], PartFeatureOperationEnum.kCutOperation).Name = "Ranura interior";
    }

    static void ChaveteroInterior(PartDocument d, Random r, Base b)
    {
        var rMin = b.Tramos.Min(t => t.R);
        var w = Math.Round(b.Ri * U(r, 0.4, 0.8), 1); var t2 = Math.Min(b.Ri * U(r, 0.15, 0.35), (rMin - b.Ri) * 0.45);
        if (t2 < 0.4) throw new InvalidOperationException("pared delgada");
        var cd = d.ComponentDefinition; var tg = Tg(d);
        // Boceto en un plano a media longitud y corte simétrico de longitud mayor que la pieza: atraviesa siempre.
        var wp = cd.WorkPlanes.AddByPlaneAndOffset(cd.WorkPlanes[1], $"{b.L / 2} mm"); wp.Visible = false;
        var sk = cd.Sketches.Add(wp);
        var x = b.L / 2;
        Poligono(sk, new[] { P3(tg, x, b.Ri - 0.5, -w / 2), P3(tg, x, b.Ri + t2, -w / 2), P3(tg, x, b.Ri + t2, w / 2), P3(tg, x, b.Ri - 0.5, w / 2) });
        PiezasAleatorias.Cortar(cd, sk.Profiles.AddForSolid(), $"{b.L + 2} mm", "Chavetero interior", simetrico: true);
    }

    static void TaladroRadial(PartDocument d, Random r, Base b)
    {
        var (x0, x1, R) = Tramo(b, r, 5);
        var rad = Math.Min((x1 - x0) * U(r, 0.15, 0.3), R * U(r, 0.15, 0.35));
        var cd = d.ComponentDefinition; var tg = Tg(d);
        var wp = cd.WorkPlanes.AddByPlaneAndOffset(cd.WorkPlanes[3], $"{R + 1} mm"); wp.Visible = false;
        var sk = cd.Sketches.Add(wp);
        sk.SketchCircles.AddByCenterRadius(sk.ModelToSketchSpace(P3(tg, x0 + (x1 - x0) * U(r, 0.35, 0.65), 0, R + 1)), Cm(rad));
        var pasante = r.NextDouble() < 0.5;
        PiezasAleatorias.Cortar(cd, sk.Profiles.AddForSolid(), pasante ? $"{2 * R + 4} mm" : $"{1 + R * U(r, 0.4, 0.9):0.##} mm", "Taladro radial");
    }

    static List<Edge> Aristas(PartDocument d)
    {
        var l = new List<Edge>();
        foreach (Edge e in Cuerpo(d).Edges) if (e.Geometry is LineSegment or Circle or Arc3d) l.Add(e);
        return l;
    }

    static void Chaflan(PartDocument d, Random r)
    {
        var cd = d.ComponentDefinition; var to = ((Application)d.Parent).TransientObjects;
        var todas = Aristas(d);
        for (var intento = 0; intento < 5; intento++)
        {
            var ed = to.CreateEdgeCollection();
            foreach (var e in todas.OrderBy(_ => r.Next()).Take(1 + r.Next(intento < 2 ? 6 : 2))) ed.Add(e);
            try { cd.Features.ChamferFeatures.AddUsingDistance(ed, $"{U(r, 0.5, 2.5) / (1 + intento):0.##} mm").Name = "Chaflán"; return; }
            catch { }
        }
        throw new InvalidOperationException("chaflán imposible");
    }

    static void Redondeo(PartDocument d, Random r)
    {
        var cd = d.ComponentDefinition; var to = ((Application)d.Parent).TransientObjects;
        var todas = Aristas(d);
        for (var intento = 0; intento < 5; intento++)
        {
            var ed = to.CreateEdgeCollection();
            foreach (var e in todas.OrderBy(_ => r.Next()).Take(1 + r.Next(intento < 2 ? 6 : 2))) ed.Add(e);
            try { cd.Features.FilletFeatures.AddSimple(ed, $"{U(r, 0.5, 4) / (1 + intento):0.##} mm").Name = "Redondeo"; return; }
            catch { }
        }
        throw new InvalidOperationException("redondeo imposible");
    }
}
