using InventorDrawingAutomation.Core.Knowledge;

namespace InventorDrawingAutomation.Core.DocMining;

/// <summary>Tipo de documento de formación (PCTKE FASE 2).</summary>
public enum TrainingDocumentType { Manual, Libro, Curso, Normativa, Tutorial, Apuntes, Desconocido }

/// <summary>
/// CLASIFICADOR de documentos de formación (PCTKE FASE 2): tipo por vocabulario del título/texto.
/// Puro; sin señal → Desconocido.
/// </summary>
public static class TrainingDocumentClassifier
{
    public static TrainingDocumentType Classify(string title, string text)
    {
        var t = (title + " " + text[..Math.Min(text.Length, 2000)]).ToLowerInvariant();
        if (t.Contains("iso ") || t.Contains("asme") || t.Contains("une ") || t.Contains("norma"))
            return TrainingDocumentType.Normativa;
        if (t.Contains("manual")) return TrainingDocumentType.Manual;
        if (t.Contains("curso") || t.Contains("guía docente") || t.Contains("asignatura"))
            return TrainingDocumentType.Curso;
        if (t.Contains("tutorial")) return TrainingDocumentType.Tutorial;
        if (t.Contains("apuntes") || t.Contains("tema ")) return TrainingDocumentType.Apuntes;
        if (t.Contains("libro") || t.Contains("handbook") || t.Contains("dibujo técnico") ||
            t.Contains("engineering drawing")) return TrainingDocumentType.Libro;
        return TrainingDocumentType.Desconocido;
    }
}

/// <summary>UNA regla de FORMACIÓN extraída (PCTKE FASE 4): «no extraer texto — extraer
/// conocimiento». Conocimiento estructurado: categoría, decisión, dominio, fuente, normas citadas
/// cerca y la FRASE original (trazabilidad).</summary>
public sealed record TrainingRule(
    PolicyDomain Domain,
    string Category,       // el antecedente ("prioridad-cotas", "uso-isometrica", "datum-preferido"…)
    string Decision,       // la decisión ("funcional-primero", "iso=si", "superficie-funcional"…)
    string SourceDocument,
    IReadOnlyList<string> Standards,
    string Sentence)
{
    public string Summary() =>
        $"[{Domain}] {Category} → {Decision} (fuente: {SourceDocument}" +
        (Standards.Count > 0 ? $", normas {string.Join(",", Standards)}" : "") + ")";
}

/// <summary>
/// KNOWLEDGE EXTRACTION ENGINE de formación (PCTKE FASE 4): extrae REGLAS del texto docente por
/// PATRONES PRESCRIPTIVOS de vocabulario cerrado (deber/recomendar/nunca/evitar + conceptos del
/// oficio). Honesto: lo que no casa con un patrón NO se extrae (nada de NLP fingido); ampliar el
/// vocabulario es tarea de datos. Las normas citadas en la MISMA frase viajan con la regla.
/// </summary>
public static class TrainingKnowledgeExtractor
{
    // (patrón regex sobre la frase en minúsculas) → (dominio, categoría, decisión)
    private static readonly (string Pattern, PolicyDomain Domain, string Category, string Decision)[] Patterns =
    {
        (@"cotas?\s+funcionales?.{0,40}(primero|primer lugar|prioridad)|primero.{0,40}cotas?\s+funcionales?",
            PolicyDomain.Drafting, "prioridad-cotas", "funcional-primero"),
        (@"(primera\s+(cota|referencia)|referencia\s+principal).{0,60}superficie\s+funcional|superficie\s+funcional.{0,60}(referencia|datum|primera)",
            PolicyDomain.Drafting, "datum-preferido", "superficie-funcional"),
        (@"(vista\s+isométrica|isométrica).{0,60}(montaje|ensamblaje|conjunto)|(montaje|ensamblaje|conjunto).{0,60}(vista\s+)?isométrica",
            PolicyDomain.Document, "uso-isometrica", "iso=si"),
        (@"(no|nunca|evitar).{0,40}acotar.{0,40}(líneas?\s+)?ocultas?|(líneas?\s+)?ocultas?.{0,30}(no|nunca)\s+.{0,20}acotar",
            PolicyDomain.Drafting, "cotas-ocultas", "evitar"),
        (@"(cadena|en\s+serie).{0,80}(acumul|error)|acotación\s+en\s+paralelo|desde\s+una\s+referencia\s+común",
            PolicyDomain.Drafting, "esquema-acotacion", "baseline"),
        (@"(no|nunca)\s+.{0,20}repetir\s+cotas|cotas?\s+duplicadas?.{0,30}(evitar|error)",
            PolicyDomain.Drafting, "cotas-repetidas", "evitar"),
    };

    public static IReadOnlyList<TrainingRule> Extract(string sourceDocument, string text)
    {
        var rules = new List<TrainingRule>();
        if (string.IsNullOrWhiteSpace(text)) return rules;
        // Frase a frase: la regla y sus normas se anclan a la MISMA frase (trazabilidad honesta).
        foreach (var raw in text.Split('.', '\n', ';'))
        {
            var sentence = raw.Trim();
            if (sentence.Length < 15) continue;
            var lower = sentence.ToLowerInvariant();
            foreach (var (pattern, domain, category, decision) in Patterns)
                if (System.Text.RegularExpressions.Regex.IsMatch(lower, pattern))
                    rules.Add(new TrainingRule(domain, category, decision, sourceDocument,
                        MemorySemanticEngine.Analyze(sentence).Standards, sentence));
        }
        return rules;
    }
}

/// <summary>Una regla CONSOLIDADA entre fuentes (PCTKE FASES 5/6): la misma enseñanza repetida
/// sube la confianza; una enseñanza CONTRARIA en la misma categoría marca CONFLICTO (nunca se
/// borra información — se señala).</summary>
public sealed record ConsolidatedTrainingRule(
    PolicyDomain Domain,
    string Category,
    string Decision,
    double Confidence,
    IReadOnlyList<string> Sources,
    IReadOnlyList<string> Standards,
    bool Conflicted)
{
    public string Summary() =>
        $"[{Domain}] {Category} → {Decision} ({Confidence:P0}, {Sources.Count} fuente(s)" +
        (Standards.Count > 0 ? $", normas {string.Join(",", Standards)}" : "") +
        (Conflicted ? ", ⚠CONFLICTO" : "") + ")";
}

/// <summary>
/// PATTERN BUILDER + CONTRADICTION ENGINE (PCTKE FASES 5-7): agrupa reglas iguales entre fuentes
/// (confianza por nº de fuentes: 1→0,75 · 2→0,90 · ≥3→0,98, el ejemplo del plan), detecta
/// categorías con decisiones contrarias (conflicto marcado en AMBAS) y convierte el resultado en
/// políticas (Origin=formacion, Source=corpus) — listas para PolicyEngine/Fusion/Validator (F8/F9
/// ya existentes). Puro y determinista.
/// </summary>
public static class TrainingPatternBuilder
{
    public static IReadOnlyList<ConsolidatedTrainingRule> Consolidate(IReadOnlyList<TrainingRule> rules)
    {
        var groups = rules
            .GroupBy(r => (r.Domain, r.Category, r.Decision))
            .Select(g => new
            {
                g.Key,
                Sources = g.Select(r => r.SourceDocument).Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(s => s, StringComparer.Ordinal).ToList(),
                Standards = g.SelectMany(r => r.Standards).Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(s => s, StringComparer.Ordinal).ToList(),
            })
            .ToList();

        // Contradicción: misma (dominio, categoría) con decisiones distintas.
        var conflicted = groups.GroupBy(g => (g.Key.Domain, g.Key.Category))
            .Where(c => c.Select(x => x.Key.Decision).Distinct().Count() > 1)
            .SelectMany(c => c.Select(x => x.Key)).ToHashSet();

        return groups
            .Select(g => new ConsolidatedTrainingRule(
                g.Key.Domain, g.Key.Category, g.Key.Decision,
                g.Sources.Count >= 3 ? 0.98 : g.Sources.Count == 2 ? 0.90 : 0.75,
                g.Sources, g.Standards, conflicted.Contains(g.Key)))
            .OrderBy(r => r.Category, StringComparer.Ordinal).ThenBy(r => r.Decision, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>FASE 7/9: las reglas consolidadas SIN conflicto se vuelven políticas (las
    /// conflictivas quedan fuera del canon hasta resolución humana — el conflicto se lista aparte).</summary>
    public static PolicyRepository ToPolicies(
        IReadOnlyList<ConsolidatedTrainingRule> consolidated, string source = "FormacionCAD")
    {
        var policies = consolidated
            .Where(r => !r.Conflicted)
            .Select(r => new Policy(
                Id: $"Training:{source}:{r.Category}:{r.Decision}",
                Domain: r.Domain,
                Description: $"Formación: {r.Category} → {r.Decision} ({r.Sources.Count} fuente(s))",
                Context: "Global",                     // la formación enseña criterio general
                Conditions: r.Category,
                Decision: r.Decision,
                Probability: r.Confidence, Confidence: r.Confidence,
                Priority: (int)Math.Round(r.Confidence * Math.Min(r.Sources.Count, 5) / 5.0 * 100),
                Origin: "formacion",
                Evidence: r.Sources,
                Occurrences: r.Sources.Count, Version: "1",
                State: r.Sources.Count >= 2 ? PolicyState.Active : PolicyState.Provisional,
                Source: source))
            .ToList();
        return new PolicyRepository(policies);
    }
}
