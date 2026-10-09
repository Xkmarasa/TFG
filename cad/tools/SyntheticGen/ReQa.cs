using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Inventor;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Re-medición de planos YA generados con el QA vigente (mismo código que Investigacion.Validar), sin regenerarlos. Abre cada
/// .idw, analiza todas las cotas de la hoja y actualiza «qa_3ddescomposer» en su pieza.json. Sirve para que la referencia
/// de un A/B (p. ej. v0.9) y la versión nueva se midan con exactamente las mismas reglas cuando el QA cambia, y para
/// medir planos de referencia humanos. Uso: SyntheticGen --reqa &lt;carpeta&gt;
/// </summary>
public static class ReQa
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <param name="control">Con true (--control, E-069) se mide con el control propio del producto y se guarda en «control».</param>
    public static void Run(Application app, string root, Action<string> log, bool control = false)
    {
        var metas = Directory.GetFiles(root, "pieza.json", SearchOption.AllDirectories).Where(f => !f.Contains("OldVersions")).OrderBy(f => f).ToList();
        var n = 0;
        foreach (var meta in metas)
        {
            var node = JsonNode.Parse(File.ReadAllText(meta))!.AsObject();
            var id = (string)node["id"]!;
            var idw = Path.Combine(Path.GetDirectoryName(meta)!, id + ".idw");
            if (!File.Exists(idw)) continue;
            DrawingDocument? doc = null;
            try
            {
                doc = (DrawingDocument)app.Documents.Open(idw, false);
                var sheet = doc.Sheets[1];
                var dims = sheet.DrawingDimensions.GeneralDimensions.Cast<GeneralDimension>().ToList();
                var records = (node["cotas"] as JsonArray ?? new JsonArray()).Select(c => new DimRecord(
                    (string)c!["Id"]!, (string)c["Tipo"]!, (string)c["Vista"]!, (double)c["ValorEsperadoMm"]!, null,
                    (string?)c["Texto"] ?? "", (string)c["Feature"]!, (string)c["Regla"]!, (string)c["Norma"]!, (bool)c["Ok"]!)).ToList();
                if (control)
                {
                    var sinColocar = (node["intenciones"] as JsonArray ?? new JsonArray())
                        .Where(i => (string?)i!["Estado"] == "Aceptada").Select(i => ((string)i!["Id"]!, (string?)i["Feature"] ?? ""));
                    node["control"] = JsonSerializer.SerializeToNode(Control.Analizar(sheet, dims, records, sinColocar, id, _ => { }), Json);
                }
#if !PRODUCTO
                else
                    node["qa_3ddescomposer"] = JsonSerializer.SerializeToNode(Investigacion.Analizar(sheet, dims, records, id, _ => { }), Json);
#endif
                File.WriteAllText(meta, node.ToJsonString(Json), new UTF8Encoding(false));
                if (++n % 20 == 0) log($"  {n}/{metas.Count}");
            }
            catch (Exception ex) { log($"  ✗ {id}: {ex.Message}"); }
            finally { try { doc?.Close(true); } catch { } }
        }
        log($"{(control ? "Control propio" : "Re-QA")}: {n}/{metas.Count} planos");
    }
}
