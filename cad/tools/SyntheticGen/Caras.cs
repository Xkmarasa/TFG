using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Descriptores de cada cara de la B-rep para el reconocimiento de elementos aprendido (V9, E-053):
/// <c>--caras &lt;carpeta|pieza&gt; &lt;salida.jsonl&gt;</c>, una línea por cara.
///  · descriptores invariantes a la posición: tipo de superficie, área relativa, radio (absoluto y relativo), orientación
///    del eje o de la normal respecto a los ejes de la caja de la pieza ordenados por extensión, convexidad, número de
///    aristas, bucles y vecinas (por tipo), posición relativa en la caja y si es coaxial con el cilindro mayor; y si queda
///    entre dos caras planas opuestas en la dirección más corta de la pieza (E-106: pasante o ciego) y el barrido de sus
///    aristas en arco (E-107: 90° la esquina de una cajera, 180° el extremo de un chavetero, 360° un taladro); y cuántas vecinas
///    cilíndricas son convexas y cuántas cóncavas (E-109: el resalte de un eje frente al fondo de un taladro);
///  · etiqueta (solo en las piezas del generador): el elemento que creó la cara, según la función de Inventor que la
///    generó (chaflán, redondeo, taladro, chavetero, ranura, cajera o base). En un STEP no hay funciones: sin etiqueta.
/// </summary>
public static class Caras
{
    static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static void Run(Application app, string ruta, string salida, Action<string> log)
    {
        var piezas = File.Exists(ruta) ? new[] { ruta }
            : Directory.GetFiles(ruta, "*.*", SearchOption.AllDirectories)
                .Where(f => !f.Contains("OldVersions") && new[] { ".ipt", ".stp", ".step" }.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => f).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(salida)!);
        using var w = new StreamWriter(salida, false, new UTF8Encoding(false));
        int n = 0, caras = 0;
        foreach (var f in piezas)
        {
            PartDocument? part = null;
            try
            {
                part = (PartDocument)app.Documents.Open(f, false);
                var pieza = Path.GetFileNameWithoutExtension(f);
                var familia = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(f)) ?? "");
                foreach (var d in Describir(part))
                {
                    d["pieza"] = pieza; d["familia"] = familia;
                    w.WriteLine(JsonSerializer.Serialize(d, Json));
                    caras++;
                }
                n++;
            }
            catch (Exception ex) { log($"  ✗ {Path.GetFileName(f)}: {ex.Message}"); }
            finally { try { part?.Close(true); } catch { } Inv.Liberar(app); }
        }
        log($"Caras: {caras} de {n} piezas → {salida}");
    }

    internal static string Etiqueta(Face f)
    {
        object? feat = null;
        try { feat = f.CreatedByFeature; } catch { }
        if (feat == null) return "base";
        string nombre = "";
        try { nombre = ((PartFeature)feat).Name.ToLowerInvariant(); } catch { }
        if (nombre.Contains("chavetero")) return "chavetero";
        if (nombre.Contains("ranura")) return "ranura";
        if (nombre.Contains("cajera")) return "cajera";
        if (feat is HoleFeature || nombre.Contains("taladro") || nombre.Contains("agujero") || nombre.Contains("engrase")) return "taladro";
        if (feat is ChamferFeature || nombre.Contains("chafl")) return "chaflan";
        if (feat is FilletFeature || nombre.Contains("redondeo") || nombre.Contains("radio")) return "redondeo";
        return "base";
    }

    static string Tipo(object g) => g switch
    {
        Plane => "plano", Cylinder => "cilindro", Cone => "cono", Torus => "toro", Sphere => "esfera", _ => "libre",
    };

    /// <summary>¿Es convexo el cilindro de la cara (la normal hacia fuera se aleja del eje)?</summary>
    static bool Convexa(Face f, Cylinder c)
    {
        try
        {
            var pr = f.Evaluator.ParamRangeRect;
            double[] prm = { (pr.MinPoint.X + pr.MaxPoint.X) / 2, (pr.MinPoint.Y + pr.MaxPoint.Y) / 2 };
            double[] pt = new double[3], nr = new double[3];
            f.Evaluator.GetPointAtParam(ref prm, ref pt);
            f.Evaluator.GetNormal(ref prm, ref nr);
            double[] bp = { c.BasePoint.X, c.BasePoint.Y, c.BasePoint.Z }, ax = { c.AxisVector.X, c.AxisVector.Y, c.AxisVector.Z };
            var v = Enumerable.Range(0, 3).Select(i => pt[i] - bp[i]).ToArray();
            var t = Enumerable.Range(0, 3).Sum(i => v[i] * ax[i]);
            return Enumerable.Range(0, 3).Sum(i => (v[i] - t * ax[i]) * nr[i]) > 0;
        }
        catch { return false; }
    }

    /// <summary>Normal hacia fuera del sólido en el centro paramétrico de la cara (null si no se puede evaluar).</summary>
    static double[]? NormalFuera(Face f)
    {
        try
        {
            var pr = f.Evaluator.ParamRangeRect;
            double[] prm = { (pr.MinPoint.X + pr.MaxPoint.X) / 2, (pr.MinPoint.Y + pr.MaxPoint.Y) / 2 };
            double[] nr = new double[3];
            f.Evaluator.GetNormal(ref prm, ref nr);
            return nr;
        }
        catch { return null; }
    }

    public static List<Dictionary<string, object?>> Describir(PartDocument part)
    {
        var cd = part.ComponentDefinition;
        var body = cd.SurfaceBodies[1];
        var rb = body.RangeBox;
        double[] min = { rb.MinPoint.X, rb.MinPoint.Y, rb.MinPoint.Z }, max = { rb.MaxPoint.X, rb.MaxPoint.Y, rb.MaxPoint.Z };
        var ext = Enumerable.Range(0, 3).Select(i => max[i] - min[i]).ToArray();
        var orden = Enumerable.Range(0, 3).OrderByDescending(i => ext[i]).ToArray();      // larga, media, corta
        var diag = Math.Sqrt(ext.Sum(e => e * e));
        double areaTotal = 0;
        foreach (Face f in body.Faces) areaTotal += f.Evaluator.Area;
        // Cilindro mayor CONVEXO: la superficie exterior de una pieza torneada, cuyo eje es el de revolución (E-108). Sin
        // exigir que sea convexo, en una chapa el cilindro mayor era un taladro, y «coaxial» marcaba sus caras como el
        // agujero de un casquillo.
        Cylinder? mayor = null; double aMayor = -1;
        foreach (Face f in body.Faces)
            if (f.Geometry is Cylinder c && f.Evaluator.Area > aMayor && Convexa(f, c)) { mayor = c; aMayor = f.Evaluator.Area; }

        var res = new List<Dictionary<string, object?>>();
        var indice = new Dictionary<Face, int>();
        var i0 = 0;
        foreach (Face f in body.Faces) indice[f] = i0++;
        foreach (Face f in body.Faces)
        {
            var g = f.Geometry;
            double[]? dir = null; double radio = 0, radio2 = 0; double[]? puntoEje = null;
            switch (g)
            {
                case Plane pl: dir = new[] { pl.Normal.X, pl.Normal.Y, pl.Normal.Z }; break;
                case Cylinder c: dir = new[] { c.AxisVector.X, c.AxisVector.Y, c.AxisVector.Z }; radio = c.Radius; puntoEje = new[] { c.BasePoint.X, c.BasePoint.Y, c.BasePoint.Z }; break;
                case Cone cn: dir = new[] { cn.AxisVector.X, cn.AxisVector.Y, cn.AxisVector.Z }; radio = cn.Radius; puntoEje = new[] { cn.BasePoint.X, cn.BasePoint.Y, cn.BasePoint.Z }; break;
                case Torus t: dir = new[] { t.AxisVector.X, t.AxisVector.Y, t.AxisVector.Z }; radio = Math.Abs(t.MinorRadius); radio2 = t.MajorRadius; puntoEje = new[] { t.CenterPoint.X, t.CenterPoint.Y, t.CenterPoint.Z }; break;
                case Sphere s: radio = s.Radius; break;
            }
            var fr = f.Evaluator.RangeBox;
            double[] cmin = { fr.MinPoint.X, fr.MinPoint.Y, fr.MinPoint.Z }, cmax = { fr.MaxPoint.X, fr.MaxPoint.Y, fr.MaxPoint.Z };
            var centro = Enumerable.Range(0, 3).Select(i => (cmin[i] + cmax[i]) / 2).ToArray();
            // Convexidad de las superficies curvas: la normal en el centro paramétrico, ¿apunta hacia fuera del eje?
            double convexidad = 0;
            if (puntoEje != null && dir != null)
            {
                try
                {
                    var pr = f.Evaluator.ParamRangeRect;
                    double[] prm = { (pr.MinPoint.X + pr.MaxPoint.X) / 2, (pr.MinPoint.Y + pr.MaxPoint.Y) / 2 };
                    double[] pt = new double[3], nr = new double[3];
                    f.Evaluator.GetPointAtParam(ref prm, ref pt);
                    f.Evaluator.GetNormal(ref prm, ref nr);
                    var v = Enumerable.Range(0, 3).Select(i => pt[i] - puntoEje[i]).ToArray();
                    var t = Enumerable.Range(0, 3).Sum(i => v[i] * dir[i]);
                    var radial = Enumerable.Range(0, 3).Select(i => v[i] - t * dir[i]).ToArray();
                    convexidad = Math.Sign(Enumerable.Range(0, 3).Sum(i => radial[i] * nr[i]));
                }
                catch { }
            }
            var coaxial = false;
            if (mayor != null && dir != null && puntoEje != null && g is not Plane)
            {
                double[] ad = { mayor.AxisVector.X, mayor.AxisVector.Y, mayor.AxisVector.Z }, ap = { mayor.BasePoint.X, mayor.BasePoint.Y, mayor.BasePoint.Z };
                var par = Math.Abs(Math.Abs(Enumerable.Range(0, 3).Sum(i => ad[i] * dir[i])) - 1) < 1e-4;
                var v = Enumerable.Range(0, 3).Select(i => puntoEje[i] - ap[i]).ToArray();
                var t = Enumerable.Range(0, 3).Sum(i => v[i] * ad[i]);
                var dist = Math.Sqrt(Enumerable.Range(0, 3).Sum(i => Math.Pow(v[i] - t * ad[i], 2)));
                coaxial = par && dist < 2e-3;
            }
            var vecinas = new Dictionary<string, int> { ["plano"] = 0, ["cilindro"] = 0, ["cono"] = 0, ["toro"] = 0, ["esfera"] = 0, ["libre"] = 0 };
            var vistas = new HashSet<int>();
            int aristas = 0, cilConvexos = 0, cilConcavos = 0;
            foreach (Edge e in f.Edges)
            {
                aristas++;
                foreach (Face o in e.Faces)
                    if (o != f && indice.TryGetValue(o, out var io) && vistas.Add(io))
                    {
                        vecinas[Tipo(o.Geometry)]++;
                        // E-109: el resalte de un eje está entre cilindros convexos; el fondo o el escalón de un taladro, junto a uno cóncavo.
                        if (o.Geometry is Cylinder co) { if (Convexa(o, co)) cilConvexos++; else cilConcavos++; }
                    }
            }
            int bucles = 0;
            try { bucles = f.EdgeLoops.Count; } catch { }
            // ¿Queda entre dos caras planas vecinas con las normales hacia fuera opuestas en la dirección más corta de la pieza
            // (E-106)? Es lo que separa un elemento pasante (taladro, coliso de una chapa) de uno ciego (cajera, taladro ciego),
            // cuyo fondo mira hacia el mismo lado que la cara por la que se entra.
            var normalesVecinas = new List<double[]>();
            foreach (Edge e in f.Edges)
                foreach (Face o in e.Faces)
                    if (o != f && o.Geometry is Plane && NormalFuera(o) is { } nv) normalesVecinas.Add(nv);
            // Barrido mayor de las aristas en arco de la cara, en grados (E-107): una circunferencia completa son 360°.
            double barrido = 0;
            foreach (Edge e in f.Edges)
                try
                {
                    var ge = e.Geometry;
                    if (ge is Arc3d arco) barrido = Math.Max(barrido, arco.SweepAngle * 180 / Math.PI);
                    else if (ge is Circle) barrido = 360;
                }
                catch { }
            var corta = orden[2];
            var entreOpuestas = normalesVecinas.Any(a => Math.Abs(a[corta]) > 0.99 && normalesVecinas.Any(b => Math.Abs(b[corta]) > 0.99 && a[corta] * b[corta] < 0));
            var d = new Dictionary<string, object?>
            {
                ["cara"] = indice[f],
                ["tipo"] = Tipo(g),
                ["area_rel"] = Math.Round(f.Evaluator.Area / areaTotal, 6),
                ["area_mm2"] = Math.Round(f.Evaluator.Area * 100, 3),
                ["radio_mm"] = Math.Round(radio * 10, 3),
                ["radio2_mm"] = Math.Round(radio2 * 10, 3),
                ["radio_rel"] = Math.Round(radio / diag, 6),
                ["dir_larga"] = dir == null ? 0 : Math.Round(Math.Abs(dir[orden[0]]), 4),
                ["dir_media"] = dir == null ? 0 : Math.Round(Math.Abs(dir[orden[1]]), 4),
                ["dir_corta"] = dir == null ? 0 : Math.Round(Math.Abs(dir[orden[2]]), 4),
                ["convexidad"] = convexidad,
                ["coaxial"] = coaxial ? 1 : 0,
                ["aristas"] = aristas,
                ["bucles"] = bucles,
                ["vecinas"] = vistas.Count,
                ["vec_plano"] = vecinas["plano"], ["vec_cilindro"] = vecinas["cilindro"], ["vec_cono"] = vecinas["cono"],
                ["vec_toro"] = vecinas["toro"], ["vec_otras"] = vecinas["esfera"] + vecinas["libre"],
                ["pos_larga"] = ext[orden[0]] > 0 ? Math.Round((centro[orden[0]] - min[orden[0]]) / ext[orden[0]], 4) : 0.5,
                ["pos_media"] = ext[orden[1]] > 0 ? Math.Round((centro[orden[1]] - min[orden[1]]) / ext[orden[1]], 4) : 0.5,
                ["pos_corta"] = ext[orden[2]] > 0 ? Math.Round((centro[orden[2]] - min[orden[2]]) / ext[orden[2]], 4) : 0.5,
                ["extension_rel"] = Math.Round(Enumerable.Range(0, 3).Max(i => cmax[i] - cmin[i]) / diag, 5),
                ["entre_opuestas"] = entreOpuestas ? 1 : 0,
                ["barrido_deg"] = Math.Round(barrido, 2),
                ["vec_cil_convexo"] = cilConvexos, ["vec_cil_concavo"] = cilConcavos,
                ["etiqueta"] = Etiqueta(f),
            };
            res.Add(d);
        }
        return res;
    }
}
