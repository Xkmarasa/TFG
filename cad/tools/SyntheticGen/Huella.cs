using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Inventor;
using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Snapshot;
using InventorDrawingAutomation.Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Huella de plano (validación en tres niveles, fase V0; docs/VALIDACION_TRES_NIVELES.md §3–4): el MISMO extractor para
/// planos generados y de referencia. Por cada .idw escribe huella.json a su lado con:
///  · documento: DocumentFingerprint (vistas, cortes, escala, ocupación, balance) — reutilizado de 3DDescomposer;
///  · acotación: DimensioningDna (tipos de cota, cadenas, baseline, direcciones, lado respecto a la vista);
///  · métricas: FeatureVector (las de --qa: solapes, separaciones, leaders…).
/// Uso: SyntheticGen --huella &lt;carpeta&gt; [&lt;salida&gt;] (recursivo; excluye OldVersions y _corregido).
/// Con &lt;salida&gt;, escribe &lt;plano&gt;.huella.json en esa carpeta en lugar de junto a cada .idw (planos de terceros
/// que no se deben tocar, o carpetas con varios planos, donde huella.json se pisaría).
/// Las hojas 2 y siguientes van en hojas_adicionales (solo si el plano tiene más de una hoja).
/// colocacion (TFG, E-043): vista y lado de cada cota. La vista se atribuye por los ANCLAJES de la cota (están sobre la
/// geometría) y no por el origen del texto, como hace SnapshotReader: con el texto fuera de la vista, OwnerViewIndex
/// queda en −1 y el ADN espacial (BelowViewPct…) no cuenta esa cota.
/// </summary>
public static class Huella
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static void Run(Application app, string root, Action<string> log, string? outDir = null)
    {
        if (outDir != null) Directory.CreateDirectory(outDir);
        var idws = Directory.GetFiles(root, "*.idw", SearchOption.AllDirectories)
            .Where(f => !f.Contains("OldVersions") && !f.Contains("_corregido")).OrderBy(f => f).ToList();
        var n = 0;
        foreach (var idw in idws)
        {
            DrawingDocument? doc = null;
            try
            {
                doc = (DrawingDocument)app.Documents.Open(idw, false);
                var snap = SnapshotReader.Read(doc.Sheets[1], includeCurves: true);
                var fv = FeatureExtractor.Extract(snap);
                var plano = Path.GetFileNameWithoutExtension(idw);
                const string extractor = "SnapshotReader + FeatureExtractor/DimensioningDna/DocumentFingerprint (3DDescomposer)";
                var fecha = DateTime.Now.ToString("s");
                var documento = DocumentFingerprintExtractor.Extract(snap);
                var acotacion = DimensioningDnaExtractor.Extract(snap);
                var metricas = fv.Names.ToDictionary(k => k, k => Math.Round(fv[k], 4));
                // Planos de varias hojas (TFG, E-038): la hoja 1 sigue arriba, como siempre, y las demás van en
                // hojas_adicionales. Con una sola hoja (todos los sintéticos) el JSON no cambia.
                var colocacion = Colocacion(snap);
                var estilo = Estilo(doc, doc.Sheets[1], snap);
                object h = doc.Sheets.Count == 1
                    ? new { plano, extractor, fecha, documento, acotacion, metricas, colocacion, estilo }
                    : new { plano, extractor, fecha, documento, acotacion, metricas, colocacion, estilo, hojas_adicionales = HojasAdicionales(doc) };
                var destino = outDir == null
                    ? Path.Combine(Path.GetDirectoryName(idw)!, "huella.json")
                    : Path.Combine(outDir, plano + ".huella.json");
                File.WriteAllText(destino, JsonSerializer.Serialize(h, Json), new UTF8Encoding(false));
                if (++n % 20 == 0) log($"  {n}/{idws.Count}");
            }
            catch (Exception ex) { log($"  ✗ {Path.GetFileName(idw)}: {ex.Message}"); }
            finally { try { doc?.Close(true); } catch { } }
        }
        log($"Huella: {n}/{idws.Count} planos");
    }

    /// <summary>Evidencias para aprender el perfil de estilo de quien hizo el plano (V6, E-050):
    ///  · de cada cota lineal, la orientación de su línea de cota, su vista (por los anclajes), el lado y la distancia de la
    ///    LÍNEA de cota al rectángulo de la vista (cm), y qué lados de esa vista tienen otra vista al lado;
    ///  · la orientación del texto de Ø y radios del estilo del documento;
    ///  · el texto de las notas generales y las rugosidades (con la general marcada).</summary>
    static object Estilo(DrawingDocument doc, Sheet sheet, SheetSnapshot snap)
    {
        const double holgura = 0.1;
        var vistas = snap.Views;
        bool Dentro(ViewInfo v, Point2D p) => p.X >= v.Bounds.MinX - holgura && p.X <= v.Bounds.MaxX + holgura &&
                                              p.Y >= v.Bounds.MinY - holgura && p.Y <= v.Bounds.MaxY + holgura;
        // Lados de cada vista con otra vista al lado (la que solapa en la otra dirección y está más cerca que 1/2 hoja).
        IEnumerable<string> Vecinas(ViewInfo v)
        {
            foreach (var o in vistas.Where(o => o.Index != v.Index && o.Kind != ViewKind.Iso))
            {
                var solX = Math.Min(v.Bounds.MaxX, o.Bounds.MaxX) - Math.Max(v.Bounds.MinX, o.Bounds.MinX) > 0;
                var solY = Math.Min(v.Bounds.MaxY, o.Bounds.MaxY) - Math.Max(v.Bounds.MinY, o.Bounds.MinY) > 0;
                if (solX && o.Bounds.MaxY <= v.Bounds.MinY) yield return "abajo";
                if (solX && o.Bounds.MinY >= v.Bounds.MaxY) yield return "arriba";
                if (solY && o.Bounds.MaxX <= v.Bounds.MinX) yield return "izquierda";
                if (solY && o.Bounds.MinX >= v.Bounds.MaxX) yield return "derecha";
            }
        }
        var lineales = new List<object>();
        foreach (GeneralDimension g in sheet.DrawingDimensions.GeneralDimensions)
        {
            if (g is not LinearGeneralDimension lin || vistas.Count == 0) continue;
            try
            {
                dynamic dl = lin.DimensionLine;
                double x1 = dl.StartPoint.X, y1 = dl.StartPoint.Y, x2 = dl.EndPoint.X, y2 = dl.EndPoint.Y;
                var hor = Math.Abs(y2 - y1) <= Math.Abs(x2 - x1) * 0.27;
                var ver = Math.Abs(x2 - x1) <= Math.Abs(y2 - y1) * 0.27;
                if (!hor && !ver) continue;
                var pts = new List<Point2D>();
                foreach (var gi in new[] { lin.IntentOne, lin.IntentTwo })
                    try { var q = gi.PointOnSheet; pts.Add(new Point2D(q.X, q.Y)); } catch { }
                if (pts.Count == 0) continue;
                var cx = pts.Average(p => p.X); var cy = pts.Average(p => p.Y);
                double Dist(ViewInfo v) => Math.Max(Math.Max(v.Bounds.MinX - cx, cx - v.Bounds.MaxX), 0) +
                                           Math.Max(Math.Max(v.Bounds.MinY - cy, cy - v.Bounds.MaxY), 0);
                var vista = vistas.OrderByDescending(v => pts.Count(p => Dentro(v, p))).ThenBy(Dist).First();
                var b = vista.Bounds;
                string lado; double off;
                if (hor)
                {
                    var y = (y1 + y2) / 2;
                    (lado, off) = y > b.MaxY ? ("arriba", y - b.MaxY) : y < b.MinY ? ("abajo", b.MinY - y) : ("dentro", 0);
                }
                else
                {
                    var x = (x1 + x2) / 2;
                    (lado, off) = x > b.MaxX ? ("derecha", x - b.MaxX) : x < b.MinX ? ("izquierda", b.MinX - x) : ("dentro", 0);
                }
                lineales.Add(new
                {
                    orientacion = hor ? "H" : "V",
                    vista = vista.Index,
                    tipo_vista = vista.Kind.ToString(),
                    lado,
                    distancia_cm = Math.Round(off, 3),
                    valor_mm = Math.Round(lin.ModelValue * 10, 3),
                    vecinas = Vecinas(vista).Distinct().ToArray(),
                });
            }
            catch { }
        }
        string? radial = null;
        try { radial = doc.StylesManager.ActiveStandardStyle.ActiveObjectDefaults.DiameterDimensionStyle.DiameterExternalTextOrientation.ToString(); } catch { }
        var notas = new List<string>();
        foreach (GeneralNote nt in sheet.DrawingNotes.GeneralNotes)
            try { notas.Add(nt.Text); } catch { }
        var rugosidades = new List<object>();
        foreach (SurfaceTextureSymbol st in sheet.SurfaceTextureSymbols)
            try { rugosidades.Add(new { general = st.Majority, ra = st.MaximumRoughness }); } catch { }
        return new { lineales, texto_radial = radial, notas, rugosidades };
    }

    /// <summary>Vista y lado de cada cota de la hoja. Vista: la que contiene más anclajes (con 1 mm de holgura); si
    /// ninguna, la más cercana al centro de los anclajes. Lado: dónde queda el centro del texto respecto al rectángulo de
    /// esa vista (dentro, arriba, abajo, izquierda o derecha, el de mayor exceso) y a qué distancia (mm).</summary>
    static object Colocacion(SheetSnapshot snap)
    {
        const double holgura = 0.1;   // cm
        var vistas = snap.Views;
        var detalle = new List<object>();
        foreach (var d in snap.Dimensions)
        {
            if (vistas.Count == 0) break;
            var pts = d.Anchors.Count > 0 ? d.Anchors : new List<Point2D> { d.TextOrigin };
            bool Dentro(ViewInfo v, Point2D p) => p.X >= v.Bounds.MinX - holgura && p.X <= v.Bounds.MaxX + holgura &&
                                                  p.Y >= v.Bounds.MinY - holgura && p.Y <= v.Bounds.MaxY + holgura;
            var cx = pts.Average(p => p.X); var cy = pts.Average(p => p.Y);
            double Dist(ViewInfo v) => Math.Max(Math.Max(v.Bounds.MinX - cx, cx - v.Bounds.MaxX), 0) +
                                       Math.Max(Math.Max(v.Bounds.MinY - cy, cy - v.Bounds.MaxY), 0);
            var vista = vistas.OrderByDescending(v => pts.Count(p => Dentro(v, p))).ThenBy(Dist).First();
            var t = d.TextBox is LayoutBox tb ? new Point2D((tb.MinX + tb.MaxX) / 2, (tb.MinY + tb.MaxY) / 2) : d.TextOrigin;
            var b = vista.Bounds;
            var excesos = new (string lado, double e)[]
            {
                ("izquierda", b.MinX - t.X), ("derecha", t.X - b.MaxX), ("abajo", b.MinY - t.Y), ("arriba", t.Y - b.MaxY),
            };
            var max = excesos.OrderByDescending(x => x.e).First();
            detalle.Add(new
            {
                tipo = d.Kind.ToString(),
                valor = d.Kind == DimensionKind.Angular ? Math.Round(d.Value * 180 / Math.PI, 3) : Math.Round(d.Value * 10, 3),
                vista = vista.Kind.ToString(),
                orientacion = vista.Orientation,
                lado = max.e > 0 ? max.lado : "dentro",
                distancia_mm = Math.Round(Math.Max(max.e, 0) * 10, 2),
            });
        }
        var lados = new[] { "dentro", "arriba", "abajo", "izquierda", "derecha" };
        var n = detalle.Count;
        string Lado(object o) => (string)o.GetType().GetProperty("lado")!.GetValue(o)!;
        return new
        {
            cotas = n,
            por_lado_pct = lados.ToDictionary(l => l, l => n > 0 ? Math.Round(100.0 * detalle.Count(o => Lado(o) == l) / n, 1) : 0),
            detalle,
        };
    }

    static List<object> HojasAdicionales(DrawingDocument doc)
    {
        var hojas = new List<object>();
        for (var i = 2; i <= doc.Sheets.Count; i++)
        {
            var sheet = doc.Sheets[i];
            var snap = SnapshotReader.Read(sheet, includeCurves: true);
            var fv = FeatureExtractor.Extract(snap);
            string nombre;
            try { nombre = sheet.Name; } catch { nombre = $"Hoja {i}"; }
            hojas.Add(new
            {
                hoja = nombre,
                documento = DocumentFingerprintExtractor.Extract(snap),
                acotacion = DimensioningDnaExtractor.Extract(snap),
                metricas = fv.Names.ToDictionary(k => k, k => Math.Round(fv[k], 4)),
                colocacion = Colocacion(snap),
            });
        }
        return hojas;
    }
}
