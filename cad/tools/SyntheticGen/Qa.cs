using System.Globalization;
using System.Text;
using Inventor;
using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// QA de planos existentes con el extractor de métricas de 3DDescomposer (SnapshotReader → FeatureExtractor):
/// cruces aproximados de líneas de cota, solapes de texto, separaciones, ocupación, densidad...
/// Abre cada .idw sin activarlo en la sesión de Inventor en marcha y lo cierra sin guardar.
/// Salida: CSV (una fila por plano) en la ruta indicada.
/// </summary>
public static class Qa
{
    static readonly string[] Metricas =
    {
        "vistas_total", "cotas_total", "cotas_por_vista_max", "escala_principal", "ocupacion_vistas_pct", "densidad_anotaciones_pct",
        "cruces_leader_aprox", "solapes_texto", "separacion_min_mm", "separacion_vecino_media_mm", "alineacion_pct",
        "texto_a_vista_media_mm", "texto_a_vista_max_mm", "leader_n", "leader_max_mm",
    };

    public static void Run(Application app, string root, string csv, Action<string> log)
    {
        var idws = Directory.GetFiles(root, "*.idw", SearchOption.AllDirectories).Where(f => !f.Contains("_corregido") && !f.Contains("OldVersions")).OrderBy(f => f).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("plano;familia;" + string.Join(";", Metricas));
        var inv = CultureInfo.InvariantCulture; var n = 0;
        var reader = new DrawingFeatureReader(app, _ => { });
        foreach (var idw in idws)
        {
            try
            {
                var v = reader.ReadFeatures(idw);
                var fam = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(idw)))!;
                sb.AppendLine(Path.GetFileNameWithoutExtension(idw) + ";" + fam + ";" +
                    string.Join(";", Metricas.Select(m => v.TryGet(m, out var x) ? x.ToString("0.###", inv) : "")));
                if (++n % 20 == 0) log($"  {n}/{idws.Count}");
            }
            catch (Exception ex) { log($"  ✗ {Path.GetFileName(idw)}: {ex.Message}"); }
        }
        File.WriteAllText(csv, sb.ToString(), new UTF8Encoding(false));
        log($"QA: {n}/{idws.Count} planos → {csv}");
    }
}
