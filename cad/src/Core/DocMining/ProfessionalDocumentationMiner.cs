using InventorDrawingAutomation.Core.Knowledge;

namespace InventorDrawingAutomation.Core.DocMining;

/// <summary>Veredicto del Professional Project Detector (PDME FASE 2).</summary>
public enum DocumentationProjectVerdict { Aceptar, Revisar, Descartar }

/// <summary>UN proyecto documental candidato (PDME FASE 1): lo que el crawler/descarga aporta —
/// metadatos + inventario de ficheros. El texto de la memoria llega aparte (cuando exista el
/// extractor de PDF o un volcado .txt).</summary>
public sealed record DocumentationProjectInfo(
    string Name,
    string Organization,     // universidad / empresa / repositorio
    string Family,           // categoría (misma convención que el resto del pipeline)
    IReadOnlyList<string> Files);

/// <summary>Lo que la MEMORIA técnica revela (PDME FASES 4/6, Documentation Semantic Engine):
/// normativa citada, señales de fabricación/montaje, materiales y naturaleza del proyecto.
/// Todo extraído del TEXTO — sin señal, listas vacías (no se inventa).</summary>
public sealed record TechnicalMemoryInfo(
    IReadOnlyList<string> Standards,
    IReadOnlyList<string> ManufacturingSignals,
    IReadOnlyList<string> AssemblySignals,
    IReadOnlyList<string> Materials,
    bool MentionsCompany,
    bool LooksAcademicExercise)
{
    public static readonly TechnicalMemoryInfo Empty = new(
        Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(),
        Array.Empty<string>(), false, false);
}

/// <summary>
/// DOCUMENTATION SEMANTIC ENGINE v1 (PDME FASES 4/6): lee el TEXTO de una memoria técnica y
/// extrae la señal objetiva — normativa (ISO/UNE/DIN/EN/ASME + GD&amp;T), procesos de fabricación y
/// montaje mencionados, materiales, empresa colaboradora y si parece ejercicio docente. Método
/// honesto: vocabulario cerrado + regex de normas; nada semántico-profundo se finge. El TEXTO
/// llega de fuera (volcado .txt hoy; PdfVectorExtractor cuando exista — PENDIENTES §F9-pdf).
/// </summary>
public static class MemorySemanticEngine
{
    private static readonly (string Keyword, string Signal)[] Manufacturing =
    {
        ("soldadura", "soldadura"), ("soldado", "soldadura"), ("plegado", "plegado"),
        ("corte láser", "corte láser"), ("corte laser", "corte láser"), ("mecanizado", "mecanizado"),
        ("torneado", "torneado"), ("fresado", "fresado"), ("oxicorte", "oxicorte"),
    };

    private static readonly (string Keyword, string Signal)[] Assembly =
    {
        ("secuencia de montaje", "secuencia de montaje"), ("montaje", "montaje"),
        ("atornillado", "atornillado"), ("ensamblaje", "ensamblaje"),
    };

    private static readonly string[] MaterialKeywords =
    {
        "s235", "s275", "s355", "aisi 304", "aisi 316", "acero inoxidable", "aluminio", "galvanizado",
    };

    public static TechnicalMemoryInfo Analyze(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return TechnicalMemoryInfo.Empty;
        var lower = text.ToLowerInvariant();

        var standards = System.Text.RegularExpressions.Regex
            .Matches(text, @"\b(ISO|UNE|DIN|ASME|EN)[\s-]?(\d[\d.\-]*)")
            .Select(m => $"{m.Groups[1].Value.ToUpperInvariant()} {m.Groups[2].Value}")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.Ordinal).ToList();
        if (lower.Contains("gd&t") || lower.Contains("tolerancias geométricas"))
            standards = standards.Append("GD&T").ToList();

        List<string> Found((string Keyword, string Signal)[] table) => table
            .Where(t => lower.Contains(t.Keyword, StringComparison.Ordinal))
            .Select(t => t.Signal).Distinct().OrderBy(s => s, StringComparer.Ordinal).ToList();

        return new TechnicalMemoryInfo(
            Standards: standards,
            ManufacturingSignals: Found(Manufacturing),
            AssemblySignals: Found(Assembly),
            Materials: MaterialKeywords.Where(m => lower.Contains(m, StringComparison.Ordinal))
                .OrderBy(m => m, StringComparer.Ordinal).ToList(),
            MentionsCompany: lower.Contains("empresa colaboradora") || lower.Contains("prácticas en empresa") ||
                             lower.Contains("convenio con la empresa"),
            LooksAcademicExercise: lower.Contains("ejercicio de la asignatura") || lower.Contains("tutorial") ||
                                   lower.Contains("práctica de laboratorio"));
    }
}

/// <summary>El Professional Score de un proyecto documental (PDME FASE 2), con sus razones.</summary>
public sealed record ProfessionalScore(
    int Score, DocumentationProjectVerdict Verdict, IReadOnlyList<string> Reasons)
{
    public string Summary() => $"score {Score} ({Verdict}): {string.Join(", ", Reasons)}";
}

/// <summary>
/// PROFESSIONAL PROJECT DETECTOR (PDME FASE 2): «no todos los TFG son útiles». Puntúa con los
/// pesos del plan — empresa colaboradora +40 · planos +20 · memoria +15 · BOM/materiales +10 ·
/// normativa +20 — y penaliza el perfil docente (−30). Sin planos, el proyecto se DESCARTA
/// directamente (sin planos no hay criterio documental que aprender). ≥60 Aceptar · ≥30 Revisar.
/// </summary>
public static class ProfessionalProjectScorer
{
    /// <summary>Con <paramref name="drawing"/> y <paramref name="memoryTextLength"/> (F17), los
    /// planos y la memoria también se detectan POR CONTENIDO — el caso real de los TFG: un único
    /// PDF combinado (memoria+planos) sin nombres descriptivos.</summary>
    public static ProfessionalScore Score(
        DocumentationProjectInfo p, TechnicalMemoryInfo memory,
        PdfDrawingInfo? drawing = null, int memoryTextLength = 0)
    {
        bool HasFile(params string[] keys) => p.Files.Any(f =>
            keys.Any(k => Path.GetFileNameWithoutExtension(f).Contains(k, StringComparison.OrdinalIgnoreCase)) ||
            keys.Any(k => Path.GetExtension(f).Equals(k, StringComparison.OrdinalIgnoreCase)));

        var reasons = new List<string>();
        var score = 0;
        // Señal de plano por contenido: cajetín/vistas (vectorial) O escalas+secciones (texto —
        // robusto cuando los paths del PDF no son legibles pero el texto sí, caso TFG reales).
        var drawingsByContent = drawing != null &&
            (drawing.HasTitleBlock || drawing.ViewClusterCount > 0 ||
             drawing.Scales.Count >= 2 || drawing.SectionLabels.Count >= 1);
        var hasDrawings = HasFile("plano", "drawing", ".dwg", ".dxf", ".idw") || drawingsByContent;
        if (memory.MentionsCompany) { score += 40; reasons.Add("empresa colaboradora +40"); }
        if (hasDrawings) { score += 20; reasons.Add(drawingsByContent ? "planos (por contenido vectorial) +20" : "planos +20"); }
        if (HasFile("memoria", "report") || memoryTextLength >= 2000)
        { score += 15; reasons.Add(memoryTextLength >= 2000 ? "memoria (por contenido) +15" : "memoria +15"); }
        if (HasFile("material", "bom", "presupuesto")) { score += 10; reasons.Add("materiales/BOM +10"); }
        if (memory.Standards.Count > 0) { score += 20; reasons.Add($"normativa ({memory.Standards.Count}) +20"); }
        if (memory.LooksAcademicExercise) { score -= 30; reasons.Add("perfil docente −30"); }

        var verdict = !hasDrawings ? DocumentationProjectVerdict.Descartar
            : score >= 60 ? DocumentationProjectVerdict.Aceptar
            : score >= 30 ? DocumentationProjectVerdict.Revisar
            : DocumentationProjectVerdict.Descartar;
        if (!hasDrawings) reasons.Add("SIN PLANOS → descartado");
        return new ProfessionalScore(score, verdict, reasons);
    }
}

/// <summary>
/// DOCUMENTATION DECISION SNAPSHOT (PDME FASE 7, v1): el criterio documental reconstruible de un
/// proyecto SIN su CAD — hoy, lo que memoria+inventario permiten afirmar (normativa, procesos,
/// materiales, score). La reconstrucción PLENA (por qué esas vistas/escalas/secciones) exige leer
/// los planos PDF → gated al PdfVectorExtractor (PENDIENTES §F9-pdf).
/// </summary>
public sealed record DocumentationDecisionSnapshot(
    DocumentationProjectInfo Project,
    TechnicalMemoryInfo Memory,
    ProfessionalScore Score);

/// <summary>
/// DOCUMENTATION KNOWLEDGE MINER v1 (PDME FASES 8-9): generaliza los snapshots ACEPTADOS en
/// políticas de dominio Manufacturing con PROCEDENCIA (la organización o el corpus), listas para el
/// <see cref="KnowledgeFusionEngine"/> — la fusión con el conocimiento Inventor ya existe. Mina lo
/// que la señal de texto sostiene: normativa típica y proceso de fabricación dominante por familia.
/// </summary>
public static class DocumentationKnowledgeMiner
{
    public static PolicyRepository Mine(IReadOnlyList<DocumentationDecisionSnapshot> snapshots, string source)
    {
        var accepted = snapshots.Where(s => s.Score.Verdict == DocumentationProjectVerdict.Aceptar).ToList();
        var policies = new List<Policy>();

        foreach (var familyGroup in accepted
                     .GroupBy(s => s.Project.Family, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var total = familyGroup.Count();
            void MinePattern(string conditions, Func<DocumentationDecisionSnapshot, IEnumerable<string>> select)
            {
                var top = familyGroup.SelectMany(s => select(s).Select(v => (s.Project.Name, Value: v)))
                    .GroupBy(x => x.Value, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                    .FirstOrDefault();
                if (top == null) return;
                var confidence = (double)top.Count() / total;
                if (confidence < PolicyEngine.MinConfidence) return;   // sin mayoría clara, no hay política
                policies.Add(new Policy(
                    Id: $"Doc:{source}:{familyGroup.Key}:{conditions}",
                    Domain: PolicyDomain.Manufacturing,
                    Description: $"[{familyGroup.Key}] {conditions} típica: {top.Key} ({top.Count()}/{total} proyecto(s))",
                    Context: $"Familia={familyGroup.Key}",
                    Conditions: conditions,
                    Decision: top.Key,
                    Probability: confidence, Confidence: confidence,
                    Priority: (int)Math.Round(confidence * Math.Min(top.Count(), 20) / 20.0 * 100),
                    Origin: "doc-mining",
                    Evidence: top.Select(x => x.Name).Distinct().ToList(),
                    Occurrences: top.Count(), Version: "1",
                    State: top.Count() >= DecisionMining.DraftingPatternMiner.MinSupport
                        ? PolicyState.Active : PolicyState.Provisional,
                    Source: source));
            }

            MinePattern("normativa", s => s.Memory.Standards);
            MinePattern("proceso-fabricacion", s => s.Memory.ManufacturingSignals);
            MinePattern("material", s => s.Memory.Materials);
        }
        return new PolicyRepository(policies);
    }
}
