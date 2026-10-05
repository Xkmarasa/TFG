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
/// Uso: SyntheticGen --huella &lt;carpeta&gt; (recursivo; excluye OldVersions y _corregido).
/// </summary>
public static class Huella
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static void Run(Application app, string root, Action<string> log)
    {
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
                var h = new
                {
                    plano = Path.GetFileNameWithoutExtension(idw),
                    extractor = "SnapshotReader + FeatureExtractor/DimensioningDna/DocumentFingerprint (3DDescomposer)",
                    fecha = DateTime.Now.ToString("s"),
                    documento = DocumentFingerprintExtractor.Extract(snap),
                    acotacion = DimensioningDnaExtractor.Extract(snap),
                    metricas = fv.Names.ToDictionary(k => k, k => Math.Round(fv[k], 4)),
                };
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(idw)!, "huella.json"), JsonSerializer.Serialize(h, Json), new UTF8Encoding(false));
                if (++n % 20 == 0) log($"  {n}/{idws.Count}");
            }
            catch (Exception ex) { log($"  ✗ {Path.GetFileName(idw)}: {ex.Message}"); }
            finally { try { doc?.Close(true); } catch { } }
        }
        log($"Huella: {n}/{idws.Count} planos");
    }
}
