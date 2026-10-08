using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Etiquetas «de plata» para medir el reconocimiento de elementos (V9) en piezas reales (E-063):
/// <c>--etiquetar-lectura &lt;pieza|carpeta&gt; &lt;salida.jsonl&gt;</c>. Para cada pieza que el lector de su familia reconoce
/// POR COMPLETO (detección automática sin elementos sin reconocer), se etiqueta cada cara con las reglas geométricas de esa
/// familia, con las mismas convenciones que las etiquetas del generador (Caras.Etiqueta): base, chaflán, redondeo, taladro,
/// chavetero, ranura o cajera. Cada fila lleva los descriptores de Caras.Describir (mismo orden de caras), la etiqueta de
/// la lectura y, en piezas del generador, la verdadera, para validar el etiquetador antes de usarlo con piezas reales.
/// </summary>
public static class EtiquetasLectura
{
    static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    const double Tol = 2e-3;

    public static void Run(Application app, string ruta, string salida, Action<string> log)
    {
        var piezas = File.Exists(ruta) ? new[] { ruta }
            : Directory.GetFiles(ruta, "*.*", SearchOption.AllDirectories)
                .Where(f => !f.Contains("OldVersions") && new[] { ".ipt", ".stp", ".step" }.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => f).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(salida)!);
        using var w = new StreamWriter(salida, false, new UTF8Encoding(false));
        int n = 0, caras = 0, omitidas = 0;
        foreach (var f in piezas)
        {
            PartDocument? part = null;
            try
            {
                part = (PartDocument)app.Documents.Open(f, false);
                var (fam, nr, _) = PlanoPieza.Detectar(part);
                if (fam == null || nr != 0) { omitidas++; continue; }
                var etiquetas = Etiquetar(part, fam);
                var desc = Caras.Describir(part);
                if (etiquetas.Count != desc.Count) { log($"  ✗ {Path.GetFileName(f)}: {etiquetas.Count} etiquetas para {desc.Count} caras"); continue; }
                for (var i = 0; i < desc.Count; i++)
                {
                    var d = desc[i];
                    d["pieza"] = Path.GetFileNameWithoutExtension(f); d["familia"] = fam;
                    d["etiqueta_lectura"] = etiquetas[i];
                    if (Path.GetExtension(f).ToLowerInvariant() != ".ipt") d["etiqueta"] = null;   // un STEP no trae funciones
                    w.WriteLine(JsonSerializer.Serialize(d, Json));
                    caras++;
                }
                n++;
            }
            catch (Exception ex) { log($"  ✗ {Path.GetFileName(f)}: {ex.Message}"); }
            finally { try { part?.Close(true); } catch { } Inv.Liberar(app); }
        }
        log($"Etiquetas de la lectura: {caras} caras de {n} piezas reconocidas por completo ({omitidas} omitidas) → {salida}");
    }

    static double[] V(UnitVector u) => new[] { u.X, u.Y, u.Z };
    static double[] P(Point p) => new[] { p.X, p.Y, p.Z };

    /// <summary>Una etiqueta por cara, en el orden de body.Faces (el mismo que Caras.Describir).</summary>
    public static List<string> Etiquetar(PartDocument part, string familia)
    {
        var body = part.ComponentDefinition.SurfaceBodies[1];
        var caras = body.Faces.Cast<Face>().ToList();
        return familia switch
        {
            "placa" => Placa(body, caras),
            "escuadra" => Escuadra(caras),
            "eje" => Revolucion(body, caras, esEje: true),
            _ => Revolucion(body, caras, esEje: false),   // casquillo y brida
        };
    }

    /// <summary>Placa: taladros pasantes; cajera (suelo, paredes y radios); redondeos de esquina; el resto, base.</summary>
    static List<string> Placa(SurfaceBody body, List<Face> caras)
    {
        var rb = body.RangeBox; var mn = P(rb.MinPoint); var mx = P(rb.MaxPoint);
        Face mayor = caras.Where(f => f.Geometry is Plane).MaxBy(f => f.Evaluator.Area)!;
        var nm = V(((Plane)mayor.Geometry).Normal); var k = Enumerable.Range(0, 3).MaxBy(i => Math.Abs(nm[i]));
        return caras.Select(f =>
        {
            var fr = f.Evaluator.RangeBox; var a = P(fr.MinPoint)[k]; var b = P(fr.MaxPoint)[k];
            var completa = a - mn[k] < Tol && mx[k] - b < Tol;
            switch (f.Geometry)
            {
                case Cylinder c when Math.Abs(Math.Abs(V(c.AxisVector)[k]) - 1) < 1e-4:
                    if (Convexa(f, P(c.BasePoint), V(c.AxisVector))) return "redondeo";
                    return completa ? "taladro" : "cajera";
                case Plane pl when Math.Abs(Math.Abs(V(pl.Normal)[k]) - 1) < 1e-4:
                    var z = P(pl.RootPoint)[k];
                    return Math.Abs(z - mn[k]) < Tol || Math.Abs(z - mx[k]) < Tol ? "base" : "cajera";
                case Plane:
                    return completa ? "base" : "cajera";      // canto de la placa o pared de la cajera
                default:
                    return "base";
            }
        }).ToList();
    }

    /// <summary>Escuadra: radio interior (cilindro convexo… cóncavo en el rincón) y taladros; el resto, base.</summary>
    static List<string> Escuadra(List<Face> caras) => caras.Select(f => f.Geometry switch
    {
        Cylinder c => Convexa(f, P(c.BasePoint), V(c.AxisVector)) ? "base" : (EsRadioInterior(f, c) ? "redondeo" : "taladro"),
        _ => "base",
    }).ToList();

    /// <summary>El radio interior de la escuadra es el único cilindro cóncavo paralelo a la extrusión: no atraviesa un ala, la
    /// recorre entera a lo ancho. Se distingue de un taladro porque su arco no es completo (un solo bucle de aristas).</summary>
    static bool EsRadioInterior(Face f, Cylinder c)
    {
        int bucles = 2; try { bucles = f.EdgeLoops.Count; } catch { }
        return bucles < 2;
    }

    /// <summary>
    /// Piezas de revolución (eje, casquillo, brida). Eje: el del cilindro de mayor radio.
    ///  · cono coaxial → chaflán; toro coaxial → redondeo;
    ///  · cilindro no coaxial paralelo al eje → taladro (taladros de la brida) o, perpendicular al eje, taladro en
    ///    casquillos y bridas y chavetero en ejes (extremos redondos del chavetero);
    ///  · plano paralelo al eje → chavetero (fondo y paredes) en ejes;
    ///  · ranura DIN 471: cilindro coaxial estrecho (≤ 3 mm) entre dos tramos mayores, y sus dos paredes;
    ///  · en bridas, planos perpendiculares que rodean un taladro (fondo de un cajeado) → taladro;
    ///  · el resto, base.
    /// </summary>
    static List<string> Revolucion(SurfaceBody body, List<Face> caras, bool esEje)
    {
        var cils = caras.Where(f => f.Geometry is Cylinder).ToList();
        var mayor = (Cylinder)cils.MaxBy(f => ((Cylinder)f.Geometry).Radius)!.Geometry;
        var ax = V(mayor.AxisVector); var k = Enumerable.Range(0, 3).MaxBy(i => Math.Abs(ax[i])); var o = P(mayor.BasePoint);
        double Dist(double[] p) => Math.Sqrt(Enumerable.Range(0, 3).Where(j => j != k).Sum(j => (p[j] - o[j]) * (p[j] - o[j])));
        bool Paralelo(double[] d) => Math.Abs(Math.Abs(d[k]) - 1) < 1e-4;
        bool Perpendicular(double[] d) => Math.Abs(d[k]) < 1e-4;
        (double A, double B) Rango(Face f) { var r = f.Evaluator.RangeBox; return (P(r.MinPoint)[k], P(r.MaxPoint)[k]); }
        // Ranuras: cilindros coaxiales de ancho ≤ 3 mm con cilindros coaxiales mayores a los dos lados.
        var coax = cils.Where(f => { var c = (Cylinder)f.Geometry; return Paralelo(V(c.AxisVector)) && Dist(P(c.BasePoint)) < Tol; })
                       .Select(f => (F: f, R: ((Cylinder)f.Geometry).Radius, Rg: Rango(f))).ToList();
        var ranuras = esEje ? coax.Where(c => c.Rg.B - c.Rg.A <= 0.3 + 1e-6
                                             && coax.Any(d => d.R > c.R + Tol && Math.Abs(d.Rg.B - c.Rg.A) < Tol)
                                             && coax.Any(d => d.R > c.R + Tol && Math.Abs(d.Rg.A - c.Rg.B) < Tol)).ToList()
                              : new();
        var paredesRanura = new HashSet<double>(ranuras.SelectMany(r => new[] { Math.Round(r.Rg.A, 4), Math.Round(r.Rg.B, 4) }));
        // Centros de los taladros paralelos al eje (bridas), para los fondos de los cajeados.
        var centros = cils.Where(f => { var c = (Cylinder)f.Geometry; return Paralelo(V(c.AxisVector)) && Dist(P(c.BasePoint)) >= Tol; })
                          .Select(f => P(((Cylinder)f.Geometry).BasePoint)).ToList();
        return caras.Select(f =>
        {
            switch (f.Geometry)
            {
                case Cone cn when Paralelo(V(cn.AxisVector)) && Dist(P(cn.BasePoint)) < Tol: return "chaflan";
                case Torus tr when Paralelo(V(tr.AxisVector)) && Dist(P(tr.CenterPoint)) < Tol: return "redondeo";
                case Cylinder c when Paralelo(V(c.AxisVector)) && Dist(P(c.BasePoint)) < Tol:
                    return ranuras.Any(r => r.F == f) ? "ranura" : "base";
                case Cylinder c when Paralelo(V(c.AxisVector)): return "taladro";
                case Cylinder c when Perpendicular(V(c.AxisVector)): return esEje ? "chavetero" : "taladro";
                case Plane pl when Perpendicular(V(pl.Normal)): return esEje ? "chavetero" : "base";
                case Plane pl when Paralelo(V(pl.Normal)):
                {
                    var z = Math.Round(P(pl.RootPoint)[k], 4);
                    if (esEje && paredesRanura.Contains(z)) return "ranura";   // paredes de la ranura DIN 471
                    if (!esEje && centros.Count > 0)
                    {
                        // Fondo de un cajeado: corona alrededor del centro de un taladro.
                        var fr = f.Evaluator.RangeBox; var c0 = P(fr.MinPoint).Zip(P(fr.MaxPoint), (x, y) => (x + y) / 2).ToArray();
                        if (centros.Any(cc => Enumerable.Range(0, 3).Where(j => j != k).Sum(j => Math.Pow(cc[j] - c0[j], 2)) < Tol * Tol * 100)) return "taladro";
                    }
                    return "base";
                }
                default: return "base";
            }
        }).ToList();
    }

    static bool Convexa(Face f, double[] bp, double[] dir)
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
            return Enumerable.Range(0, 3).Sum(i => (v[i] - t * dir[i]) * nr[i]) > 0;
        }
        catch { return false; }
    }
}
