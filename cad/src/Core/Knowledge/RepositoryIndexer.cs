namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>Clase de documento industrial (PLAN_PIPELINE FASE 2, DocumentClassifier): la
/// clasificación por formato de todo fichero de un repositorio CAD.</summary>
public enum IndustrialDocumentKind { Cad3dAssembly, Cad3dPart, Cad3dNeutral, Drawing2d, Pdf, Bom, Other }

/// <summary>Índice de UN proyecto (PLAN_PIPELINE FASE 1/3): nombre, categoría (carpeta raíz bajo
/// el repositorio = la familia, misma convención que `--minar-decisiones`) y recuento por clase.</summary>
public sealed record ProjectIndex(
    string Name,
    string Category,
    string RootPath,
    int FileCount,
    int AssemblyCount,
    int PartCount,
    int DrawingCount,
    int PdfCount,
    IReadOnlyList<string> Files)
{
    /// <summary>QUALITY FILTER (PLAN_PIPELINE ampliación, «no merece la pena procesarlos igual»):
    /// puntuación 0-100 de cuánto puede APRENDER el pipeline de este proyecto. Los planos 2D son
    /// la fuente de decisiones (40); ensamblaje (25) y piezas (20) dan el contexto de ingeniería;
    /// PDF/BOM aportan poco hoy (5+5); modelos COMPLETOS (piezas+ensamblaje) +5. Veredicto:
    /// ≥60 Aceptar · ≥30 Revisar · &lt;30 Descartar (p.ej. solo un STEP).</summary>
    public int QualityScore =>
        (DrawingCount > 0 ? 40 : 0) + (AssemblyCount > 0 ? 25 : 0) + (PartCount > 0 ? 20 : 0) +
        (PdfCount > 0 ? 5 : 0) +
        (Files.Any(f => RepositoryIndexer.Classify(f) == IndustrialDocumentKind.Bom) ? 5 : 0) +
        (AssemblyCount > 0 && PartCount > 0 ? 5 : 0);

    public string QualityVerdict =>
        QualityScore >= 60 ? "Aceptar" : QualityScore >= 30 ? "Revisar" : "Descartar";

    public string Summary() =>
        $"[{Category}] {Name}: {FileCount} fichero(s) — {AssemblyCount} ensamblaje(s), " +
        $"{PartCount} pieza(s), {DrawingCount} plano(s), {PdfCount} pdf(s) · " +
        $"calidad {QualityScore} ({QualityVerdict})";
}

/// <summary>Índice del repositorio completo (FASE 1: «un índice completo de todos los proyectos»).</summary>
public sealed record RepositoryIndex(IReadOnlyList<ProjectIndex> Projects)
{
    public string ToText(int top = 30) =>
        Projects.Count == 0
            ? "Repositorio sin proyectos detectados."
            : $"Repositorio: {Projects.Count} proyecto(s), {Projects.Sum(p => p.FileCount)} fichero(s), " +
              $"{Projects.Sum(p => p.DrawingCount)} plano(s).\n" +
              string.Join("\n", Projects.OrderByDescending(p => p.DrawingCount).Take(top)
                  .Select(p => "- " + p.Summary()));
}

/// <summary>
/// REPOSITORY CRAWLER + DOCUMENT CLASSIFIER + PROJECT INDEXER (PLAN_PIPELINE FASES 1-3): puro —
/// opera sobre una LISTA de rutas (quien llama decide de dónde salen: disco, test, otro índice),
/// clasifica por extensión (Inventor, SolidWorks, neutros, 2D, PDF, BOM) y agrupa en proyectos por
/// su carpeta de primer nivel bajo la raíz (proyecto = subcarpeta; categoría = esa misma carpeta,
/// la convención de familia del dataset). Determinista; no toca disco ni COM.
/// </summary>
public static class RepositoryIndexer
{
    public static IndustrialDocumentKind Classify(string path) =>
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".iam" or ".sldasm" => IndustrialDocumentKind.Cad3dAssembly,
            ".ipt" or ".sldprt" => IndustrialDocumentKind.Cad3dPart,
            ".step" or ".stp" or ".iges" or ".igs" => IndustrialDocumentKind.Cad3dNeutral,
            ".idw" or ".slddrw" or ".dwg" or ".dxf" => IndustrialDocumentKind.Drawing2d,
            ".pdf" => IndustrialDocumentKind.Pdf,
            ".csv" or ".xlsx" when Path.GetFileNameWithoutExtension(path)
                .Contains("bom", StringComparison.OrdinalIgnoreCase) => IndustrialDocumentKind.Bom,
            _ => IndustrialDocumentKind.Other,
        };

    /// <summary>Construye el índice desde rutas RELATIVAS a la raíz del repositorio. El primer
    /// segmento = proyecto/categoría; ficheros en la raíz van al proyecto «(raíz)».</summary>
    public static RepositoryIndex BuildIndex(string root, IReadOnlyList<string> relativePaths)
    {
        var projects = new List<ProjectIndex>();
        foreach (var g in relativePaths
                     .GroupBy(p =>
                     {
                         var parts = p.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
                         return parts.Length > 1 ? parts[0] : "(raíz)";
                     }, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var files = g.OrderBy(f => f, StringComparer.Ordinal).ToList();
            var kinds = files.Select(Classify).ToList();
            projects.Add(new ProjectIndex(
                Name: g.Key,
                Category: g.Key,
                RootPath: Path.Combine(root, g.Key == "(raíz)" ? "" : g.Key),
                FileCount: files.Count,
                AssemblyCount: kinds.Count(k => k == IndustrialDocumentKind.Cad3dAssembly),
                PartCount: kinds.Count(k => k == IndustrialDocumentKind.Cad3dPart),
                DrawingCount: kinds.Count(k => k == IndustrialDocumentKind.Drawing2d),
                PdfCount: kinds.Count(k => k == IndustrialDocumentKind.Pdf),
                Files: files));
        }
        return new RepositoryIndex(projects);
    }
}
