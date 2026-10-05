using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using File = System.IO.File;
using Path = System.IO.Path;

namespace SyntheticGen;

/// <summary>
/// Completa las intenciones de los pieza.json YA generados con los campos del DrawingIntent formal (representación,
/// importancia, prioridad de colocación, coste de movimiento, vistas candidatas, estrategia y nivel de cada decisión),
/// re-derivándolas de los parámetros. NO necesita Inventor ni cambia planos: solo añade metadatos de decisión.
/// Uso: SyntheticGen --intenciones &lt;carpeta&gt;
/// </summary>
public static class IntencionesJson
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static readonly JsonSerializerOptions Lectura = new() { PropertyNameCaseInsensitive = true };

    static List<DimensionIntent>? Derivar(string carpeta, JsonNode p) => carpeta switch
    {
        "placas" => IntencionesPlaca.Derivar(p.Deserialize<PlacaParams>(Lectura)!),
        "ejes" => IntencionesFamilias.Eje(p.Deserialize<EjeParams>(Lectura)!),
        "bridas" => IntencionesFamilias.Brida(p.Deserialize<BridaParams>(Lectura)!),
        "casquillos" => IntencionesFamilias.Casquillo(p.Deserialize<CasquilloParams>(Lectura)!),
        "escuadras" => IntencionesFamilias.Escuadra(p.Deserialize<EscuadraParams>(Lectura)!),
        _ => null,
    };

    public static void Run(string root, Action<string> log)
    {
        int n = 0, sin = 0;
        foreach (var meta in Directory.GetFiles(root, "pieza.json", SearchOption.AllDirectories).Where(f => !f.Contains("OldVersions")).OrderBy(f => f))
        {
            var node = JsonNode.Parse(File.ReadAllText(meta))!.AsObject();
            var carpeta = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(meta)))!;
            if (node["intenciones"] is not JsonArray arr || Derivar(carpeta, node["parametros"]!) is not { } intents) { sin++; continue; }
            foreach (var o in arr.OfType<JsonObject>())
            {
                var it = intents.FirstOrDefault(i => i.Id == (string?)o["Id"]);
                if (it == null) continue;
                o["Representacion"] = (string?)o["TipoFinal"] switch { "Nota" => "nota", "Rugosidad" => "simbolo", "LineaCentros" => "linea_centros", _ => "cota" };
                o["Importancia"] = it.Importancia.ToString();
                o["PrioridadColocacion"] = it.PrioridadColocacion;
                o["CosteMovimiento"] = it.CosteMovimiento;
                o["VistasCandidatas"] = JsonSerializer.SerializeToNode(it.VistasCandidatas, Json);
                o["EstrategiaColocacion"] = it.EstrategiaColocacion;
                o["NivelesDecision"] = JsonSerializer.SerializeToNode(it.NivelesDecision.ToDictionary(kv => kv.Key, kv => kv.Value.ToString()), Json);
            }
            File.WriteAllText(meta, node.ToJsonString(Json), new UTF8Encoding(false));
            n++;
        }
        log($"Intenciones actualizadas en {n} piezas ({sin} sin bloque de intenciones)");
    }
}
