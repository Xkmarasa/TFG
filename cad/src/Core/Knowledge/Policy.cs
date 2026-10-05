namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>Dominio de una política (EVOLUCION_IDES_REMANENTE.md §8): las cuatro capas de
/// conocimiento del delineante.</summary>
public enum PolicyDomain { Document, Drafting, Layout, Manufacturing }

/// <summary>Estado de vida de una política.</summary>
public enum PolicyState { Provisional, Active }

/// <summary>
/// UNA política aprendida (EVOLUCION_IDES_REMANENTE.md §8, Policy Repository): la forma
/// consolidada y consultable del conocimiento — «las decisiones no dependen de una única regla,
/// siempre respaldadas por múltiples evidencias» (§6, Knowledge Fusion). Es la evolución de
/// <see cref="DraftingPattern"/>: un patrón minado se convierte en política con su contexto,
/// probabilidad, confianza, prioridad, evidencia y estado. Las EXCEPCIONES del plan (§2) NO son un
/// módulo aparte: son políticas de baja frecuencia (contexto Cliente/Proyecto, confianza alta pero
/// pocas ocurrencias) que conviven aquí mismo.
/// </summary>
public sealed record Policy(
    string Id,
    PolicyDomain Domain,
    string Description,
    string Context,            // ámbito: "Global" o "Familia=Placa" (Cliente/Proyecto = roadmap)
    string Conditions,         // el antecedente (la clave del patrón)
    string Decision,           // la decisión típica (el valor del patrón)
    double Probability,        // fracción de casos aplicables que toman esta decisión (0-1)
    double Confidence,         // idem — hoy Probability y Confidence coinciden (una sola señal)
    int Priority,              // 0-100: confianza × soporte, para desempatar políticas en conflicto
    string Origin,             // "mining" | "delineante" | "iso" (norma obligatoria)
    IReadOnlyList<string> Evidence,   // planos/familias donde se observó (Knowledge Fusion §6)
    int Occurrences,
    string Version,
    PolicyState State,
    // PROCEDENCIA (Source Manager, ampliación PLAN_PIPELINE 2026-07-27): de qué CORPUS salió esta
    // política («DelineanteEmpresa», «EngineeringDL», «GrabCAD»…). Distinto de Origin (el MÉTODO:
    // mining/delineante/iso). Default = el corpus maestro, compatible con politicas.json previos.
    string Source = "DelineanteEmpresa")
{
    public string Summary() =>
        $"[{Domain}/{Context}] {Conditions} → {Decision} " +
        $"(p={Probability:P0}, prio={Priority}, {Occurrences} ocurrencia(s), {State}, fuente {Source})";
}

/// <summary>
/// REPOSITORIO DE POLÍTICAS (EVOLUCION_IDES_REMANENTE.md §8): almacena todas las políticas
/// aprendidas y las sirve por contexto/dominio, más fiables primero. Es el sustrato que el Policy
/// Engine (§5, gated) consultará para construir el <c>DecisionContext</c>. Inmutable y puro.
/// </summary>
public sealed record PolicyRepository(IReadOnlyList<Policy> Policies)
{
    public static readonly PolicyRepository Empty = new(Array.Empty<Policy>());

    /// <summary>SOURCE MANAGER (ampliación 2026-07-27): políticas de UN corpus concreto —
    /// «muéstrame solo las estrategias aprendidas del delineante» / «solo las de EngineeringDL».</summary>
    public IReadOnlyList<Policy> OfSource(string source) =>
        Policies.Where(p => string.Equals(p.Source, source, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>Los corpus presentes en el repositorio.</summary>
    public IReadOnlyList<string> Sources =>
        Policies.Select(p => p.Source).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.Ordinal).ToList();

    /// <summary>Políticas de un dominio, más prioritarias primero.</summary>
    public IReadOnlyList<Policy> OfDomain(PolicyDomain domain) =>
        Policies.Where(p => p.Domain == domain)
            .OrderByDescending(p => p.Priority).ThenByDescending(p => p.Confidence).ToList();

    /// <summary>Política aplicable a un antecedente en un contexto, la de mayor prioridad. Null si
    /// ninguna aplica (Principio 1: no decide «porque sí»).</summary>
    public Policy? Resolve(PolicyDomain domain, string conditions, string? context = null) =>
        Policies
            .Where(p => p.Domain == domain && p.Conditions == conditions &&
                        (context == null || p.Context == context || p.Context == "Global"))
            .OrderByDescending(p => p.Priority).ThenByDescending(p => p.Confidence)
            .FirstOrDefault();

    /// <summary>
    /// MINEROS-ESTRATO (93ª-septies) — resolución por ESPECIFICIDAD: se prueban los contextos en el
    /// orden dado (del más específico al más general) y **gana el primero que tenga política**, no
    /// el de más prioridad. Esa es justamente la diferencia: un patrón general con mucho soporte NO
    /// debe tapar al fino de su estrato, porque el minado estratificado demostró que el general es
    /// el PROMEDIO de dos criterios distintos.
    /// </summary>
    public Policy? ResolveMasEspecifica(
        PolicyDomain domain, string conditions, IReadOnlyList<string> contextosDeFinoAGeneral)
    {
        foreach (var contexto in contextosDeFinoAGeneral)
            if (Resolve(domain, conditions, contexto) is { } p && p.Context == contexto)
                return p;
        // Ninguno de los contextos declarados: se cae a la resolución de siempre (incluye "Global").
        return Resolve(domain, conditions, contextosDeFinoAGeneral.Count > 0 ? contextosDeFinoAGeneral[^1] : null);
    }

    public string ToText(int top = 20) =>
        Policies.Count == 0
            ? "Repositorio de políticas vacío."
            : $"Repositorio: {Policies.Count} política(s).\n" +
              string.Join("\n", Policies.OrderByDescending(p => p.Priority).Take(top).Select(p => "- " + p.Summary()));
}

/// <summary>
/// POLICY EXTRACTION (EVOLUCION_IDES_REMANENTE.md §5/§6, y la Fase «Policy Extraction» del MASTER
/// Vol II 07): convierte los patrones de una <see cref="DraftingKnowledgeBase"/> en políticas.
/// Puro y determinista. La fusión de MÚLTIPLES fuentes de conocimiento (Document/Drafting/Layout/
/// Manufacturing + Intent + Semantic/Behaviour QA) en un DecisionContext — el Policy ENGINE pleno,
/// §5 — es roadmap (necesita el consumidor en generación, gated a corrida).
/// </summary>
public static class PolicyExtractor
{
    public static PolicyRepository FromKnowledgeBase(DraftingKnowledgeBase kb, string source = "DelineanteEmpresa")
    {
        var policies = kb.Patterns.Select(p => ToPolicy(p) with { Source = source }).ToList();
        return new PolicyRepository(policies);
    }

    private static Policy ToPolicy(DraftingPattern p)
    {
        var domain = p.Type switch
        {
            DraftingPatternType.View => PolicyDomain.Document,      // vistas/iso/nº vistas = documento
            _ => PolicyDomain.Drafting,                            // selección/orden/agrupación/... = acotado
        };
        // Prioridad 0-100: confianza (0-1) × soporte saturado a 20 casos → escala 100.
        var priority = (int)Math.Round(p.Confidence * Math.Min(p.Support, 20) / 20.0 * 100);
        // Política de baja frecuencia (excepción, §2): pocos casos + confianza alta → Provisional.
        var state = p.Support >= DecisionMining.DraftingPatternMiner.MinSupport && p.Confidence >= 0.8
            ? PolicyState.Active : PolicyState.Provisional;

        return new Policy(
            // Id único: incluye la familia (para no colisionar entre familias) y el antecedente.
            Id: $"{p.Type}:{p.Scope}:{p.Stratum ?? (p.Families.Count > 0 ? p.Families[0] : "Global")}:{p.Key}",
            Domain: domain,
            Description: p.Summary(),
            Context: p.Scope switch
            {
                PatternScope.Global => "Global",
                // MINEROS-ESTRATO: contexto propio y DISTINTO del de familia — así las políticas de
                // estrato conviven con las de siempre sin que ningún consumidor existente las vea
                // (el que quiera consumirlas pide `ResolveMasEspecifica` con este contexto primero).
                PatternScope.Stratum => $"Estrato={p.Stratum}",
                _ => $"Familia={(p.Families.Count > 0 ? p.Families[0] : "?")}",
            },
            Conditions: p.Key,
            Decision: p.Value,
            Probability: p.Confidence,
            Confidence: p.Confidence,
            Priority: priority,
            Origin: "mining",
            // Evidencia: planos concretos si el miner los enhebró (I3); si no, las familias.
            Evidence: p.EvidencePlans.Count > 0 ? p.EvidencePlans : p.Families,
            Occurrences: p.Occurrences,
            Version: "1",
            State: state);
    }
}
