using System.Text.Json;
using InventorDrawingAutomation.Core.Pke;

namespace InventorDrawingAutomation.App;

/// <summary>
/// v4/E3 (92ª-octies) — lee `digests-pke.jsonl` (una línea JSONL por plano, la que produce
/// `--pke-digest`) y la tipa como <see cref="FactDigest"/> para que el
/// `KnowledgeValidator` pueda comprobar si la evidencia citada por el analista es CIERTA.
/// E/S pura de App: el formato del digest lo define el PKE y aquí solo se transcribe. Una
/// línea ilegible se omite con aviso — jamás tumba el minado.
/// <para><b>El nombre de plano NO es único</b>: 36 de los 227 aparecen en varias carpetas
/// (versiones y homónimos) con contenido distinto. Por eso cada id guarda la LISTA entera —
/// quedarse con la última hacía que un hecho correcto se comparase contra el gemelo equivocado
/// (6 falsos rechazos en la primera ejecución real, 92ª-octies).</para>
/// </summary>
public static class PkeDigestReader
{
    public static IReadOnlyDictionary<string, IReadOnlyList<FactDigest>> Read(string? jsonlPath)
    {
        var acumulado = new Dictionary<string, List<FactDigest>>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(jsonlPath) || !File.Exists(jsonlPath))
            return new Dictionary<string, IReadOnlyList<FactDigest>>();

        foreach (var line in File.ReadLines(jsonlPath))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                var id = Str(root, "id");
                if (id == null) continue;

                var metrics = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                if (root.TryGetProperty("pct", out var pct) && pct.ValueKind == JsonValueKind.Object)
                    foreach (var clave in new[] { "lin", "cad", "rep" })
                        if (Num(pct, clave) is double v) metrics[clave] = v;
                foreach (var clave in new[] { "det", "tol", "main" })
                    if (Num(root, clave) is double v) metrics[clave] = v;

                if (!acumulado.TryGetValue(id, out var homonimos))
                    acumulado[id] = homonimos = new List<FactDigest>();
                homonimos.Add(new FactDigest(
                    id,
                    Family: Str(root, "fam"),
                    Level: Str(root, "nivel"),
                    DimensionCount: Num(root, "n") is double n ? (int)n : null,
                    Views: Ints(root, "v"),
                    DimensionTokens: Strings(root, "dims"),
                    Datums: Counts(root, "datums"),
                    Metrics: metrics.Count > 0 ? metrics : null,
                    TableCount: root.TryGetProperty("tab", out var tab) && tab.ValueKind == JsonValueKind.Object
                        ? (Num(tab, "n") is double tn ? (int)tn : null)
                        : 0,      // «tab» ausente = el plano no lleva tablas (lo dice el lector, no el silencio)
                    TableSignatures: root.TryGetProperty("tab", out var tab2) && tab2.ValueKind == JsonValueKind.Object
                        ? Strings(tab2, "donde")
                        : null));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Aviso: línea de digest ilegible ({ex.Message}); se omite.");
            }
        }

        var ambiguos = acumulado.Count(kv => kv.Value.Count > 1);
        if (ambiguos > 0)
            Console.WriteLine($"Digests: {acumulado.Sum(kv => kv.Value.Count)} línea(s) → {acumulado.Count} " +
                $"nombre(s) de plano, {ambiguos} con HOMÓNIMOS (misma denominación en varias carpetas): " +
                "la evidencia se juzga contra el que encaja, nunca contra el último leído.");
        return acumulado.ToDictionary(
            kv => kv.Key, kv => (IReadOnlyList<FactDigest>)kv.Value, StringComparer.OrdinalIgnoreCase);
    }

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static double? Num(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

    private static IReadOnlyList<int>? Ints(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Array) return null;
        var list = new List<int>();
        foreach (var item in v.EnumerateArray())
            if (item.ValueKind == JsonValueKind.Number) list.Add(item.GetInt32());
        return list.Count > 0 ? list : null;
    }

    private static IReadOnlyList<string>? Strings(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Array) return null;
        var list = new List<string>();
        foreach (var item in v.EnumerateArray())
            if (item.ValueKind == JsonValueKind.String && item.GetString() is string s) list.Add(s);
        return list.Count > 0 ? list : null;
    }

    private static IReadOnlyDictionary<string, int>? Counts(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Object) return null;
        var dict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in v.EnumerateObject())
            if (prop.Value.ValueKind == JsonValueKind.Number) dict[prop.Name] = prop.Value.GetInt32();
        return dict.Count > 0 ? dict : null;
    }
}
