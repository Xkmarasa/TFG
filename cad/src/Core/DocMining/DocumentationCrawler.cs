using System.Text.Json;

namespace InventorDrawingAutomation.Core.DocMining;

/// <summary>Un proyecto DESCUBIERTO en un repositorio universitario (PDME F1, antes de descargar):
/// metadatos + pre-score. La descarga es del verbo aparte (decisión sobre candidatos).</summary>
public sealed record DiscoveredProject(
    string Title,
    string Organization,
    string? Year,
    string ItemUrl,
    int PreScore,
    string Verdict,           // Candidato | Revisar | Descartar
    IReadOnlyList<string> Reasons);

/// <summary>
/// DOCUMENTATION CRAWLER (PDME F1/F2, parte PURA): parsea la respuesta JSON de la API REST de
/// DSpace 7 (RIUNET/UPCommons usan DSpace) y PRE-PUNTÚA cada ítem por sus metadatos (título +
/// abstract) ANTES de descargar nada — «no descargará cualquier documento». El HTTP vive en App
/// (I/O); esto es determinista y testeable. Vocabulario del plan: industrial/empresa/diseño
/// puntúan; docente/tutorial penalizan.
/// </summary>
public static class DocumentationCrawler
{
    public static (int Score, string Verdict, IReadOnlyList<string> Reasons) PreScore(
        string title, string? abstractText)
    {
        var text = (title + " " + (abstractText ?? "")).ToLowerInvariant();
        var score = 0;
        var reasons = new List<string>();
        void If(bool cond, int pts, string why)
        { if (cond) { score += pts; reasons.Add($"{why} {(pts >= 0 ? "+" : "")}{pts}"); } }

        If(text.Contains("empresa") || text.Contains("industrial") || text.Contains("industry"), 40, "industrial/empresa");
        If(text.Contains("diseño") || text.Contains("diseno") || text.Contains("design"), 20, "diseño");
        If(text.Contains("máquina") || text.Contains("maquina") || text.Contains("estructura") ||
           text.Contains("bancada") || text.Contains("utillaje") || text.Contains("machine") ||
           text.Contains("mechanism") || text.Contains("structure") || text.Contains("assembly"), 20, "máquina/estructura");
        If(text.Contains("plano") || text.Contains("drawing"), 15, "menciona planos");
        If(text.Contains("fabricación") || text.Contains("fabricacion") || text.Contains("manufactur"), 10, "fabricación");
        If(text.Contains("tutorial") || text.Contains("ejercicio") || text.Contains("docente") ||
           text.Contains("revisión bibliográfica") || text.Contains("estado del arte"), -30, "perfil docente/teórico");

        var verdict = score >= 40 ? "Candidato" : score >= 20 ? "Revisar" : "Descartar";
        return (score, verdict, reasons);
    }

    /// <summary>Parsea la respuesta de la API pública de NASA NTRS (`/api/citations/search`):
    /// resultados en `results[]` con id/title/abstract/publications. Tolerante.</summary>
    public static IReadOnlyList<DiscoveredProject> ParseNtrsSearch(string json)
    {
        var results = new List<DiscoveredProject>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var items)) return results;
        foreach (var item in items.EnumerateArray())
        {
            var title = item.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
            var id = item.TryGetProperty("id", out var i) ? i.GetRawText().Trim('"') : "";
            if (title.Length == 0 || id.Length == 0) continue;
            var abstractText = item.TryGetProperty("abstract", out var a) ? a.GetString() : null;
            string? year = null;
            if (item.TryGetProperty("distributionDate", out var d)) year = d.GetString()?[..4];
            var (score, verdict, reasons) = PreScore(title, abstractText);
            results.Add(new DiscoveredProject(title, "NASA-NTRS", year,
                $"https://ntrs.nasa.gov/citations/{id}", score, verdict, reasons));
        }
        return results;
    }

    /// <summary>Parsea `/server/api/discover/search/objects` de DSpace 7 (tolerante: los campos
    /// que falten se omiten, jamás rompen).</summary>
    public static IReadOnlyList<DiscoveredProject> ParseDSpaceSearch(
        string json, string organization, string baseUrl)
    {
        var results = new List<DiscoveredProject>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("_embedded", out var emb) ||
            !emb.TryGetProperty("searchResult", out var sr) ||
            !sr.TryGetProperty("_embedded", out var srEmb) ||
            !srEmb.TryGetProperty("objects", out var objects)) return results;

        foreach (var o in objects.EnumerateArray())
        {
            if (!o.TryGetProperty("_embedded", out var oEmb) ||
                !oEmb.TryGetProperty("indexableObject", out var item)) continue;
            var title = item.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            var uuid = item.TryGetProperty("uuid", out var u) ? u.GetString() ?? "" : "";
            if (title.Length == 0 || uuid.Length == 0) continue;

            string? Meta(string key) =>
                item.TryGetProperty("metadata", out var md) && md.TryGetProperty(key, out var arr) &&
                arr.GetArrayLength() > 0 && arr[0].TryGetProperty("value", out var v)
                    ? v.GetString() : null;

            var (score, verdict, reasons) = PreScore(title, Meta("dc.description.abstract"));
            results.Add(new DiscoveredProject(
                title, organization, Meta("dc.date.issued"),
                $"{baseUrl}/items/{uuid}", score, verdict, reasons));
        }
        return results;
    }
}
