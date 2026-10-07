using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Inventor;
using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Drafting;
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
                object h = doc.Sheets.Count == 1
                    ? new { plano, extractor, fecha, documento, acotacion, metricas }
                    : new { plano, extractor, fecha, documento, acotacion, metricas, hojas_adicionales = HojasAdicionales(doc) };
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
            });
        }
        return hojas;
    }
}
