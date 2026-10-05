namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>
/// UNA evidencia OBSERVADA (ROADMAP_EVOLUCION_DELINEANTE_VIRTUAL.md, SEMANA 3 — «Evidence
/// Repository: almacena todas las evidencias observadas»): un hecho concreto visto en UN plano del
/// delineante — «en el plano P (familia F) el aspecto A tomó el valor V». Es el ladrillo con el que
/// se construyen los patrones y las políticas; conservarlo por separado permite EXPLICAR cada
/// decisión citando los planos exactos que la respaldan (Principio 1 del roadmap: explicable).
/// </summary>
public sealed record ObservedEvidence(
    string Plan,
    string Family,
    PolicyDomain Domain,
    string Aspect,   // el antecedente observado (la Key del patrón: "uso-isometrica", "Placa|Diameter"…)
    string Value);   // el valor observado (la decisión: "iso=si", "categoria=Manufacturing"…)

/// <summary>
/// EVIDENCE REPOSITORY (ROADMAP SEMANA 3): almacena y sirve todas las evidencias observadas. Es el
/// sustrato de la EXPLICABILIDAD — dado un aspecto/decisión, devuelve los planos que la sostienen;
/// dado un plano, qué aportó. Complementa a <see cref="Policy"/>.<c>Evidence</c> (que ya lleva la
/// lista por política) haciéndola CONSULTABLE por familia, por plano y de forma inversa. Inmutable
/// y puro; NO decide nada.
/// </summary>
public sealed record EvidenceRepository(IReadOnlyList<ObservedEvidence> Items)
{
    public static readonly EvidenceRepository Empty = new(Array.Empty<ObservedEvidence>());

    /// <summary>Nº de planos distintos que han aportado alguna evidencia.</summary>
    public int PlanCount => Items.Select(e => e.Plan).Distinct(StringComparer.OrdinalIgnoreCase).Count();

    /// <summary>Evidencias que respaldan una decisión (antecedente + valor opcional).</summary>
    public IReadOnlyList<ObservedEvidence> Supporting(PolicyDomain domain, string aspect, string? value = null) =>
        Items.Where(e => e.Domain == domain && e.Aspect == aspect &&
                         (value == null || e.Value == value)).ToList();

    /// <summary>Los PLANOS concretos que respaldan una decisión — «lo observé en estos N planos».</summary>
    public IReadOnlyList<string> PlansFor(PolicyDomain domain, string aspect, string value) =>
        Supporting(domain, aspect, value).Select(e => e.Plan)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.Ordinal).ToList();

    /// <summary>Evidencia INVERSA: qué observó un plano concreto.</summary>
    public IReadOnlyList<ObservedEvidence> ByPlan(string plan) =>
        Items.Where(e => string.Equals(e.Plan, plan, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>Evidencias de una familia.</summary>
    public IReadOnlyList<ObservedEvidence> OfFamily(string family) =>
        Items.Where(e => string.Equals(e.Family, family, StringComparison.OrdinalIgnoreCase)).ToList();

    public string ToText(int top = 20) =>
        Items.Count == 0
            ? "Repositorio de evidencias vacío (sin dataset minado)."
            : $"Repositorio de evidencias: {Items.Count} observación(es) de {PlanCount} plano(s).\n" +
              string.Join("\n", Items
                  .GroupBy(e => (e.Domain, e.Aspect, e.Value))
                  .OrderByDescending(g => g.Count()).Take(top)
                  .Select(g => $"- [{g.Key.Domain}] {g.Key.Aspect} → {g.Key.Value}: " +
                               $"{g.Select(e => e.Plan).Distinct(StringComparer.OrdinalIgnoreCase).Count()} plano(s)"));
}

/// <summary>
/// Construye el <see cref="EvidenceRepository"/> desde la <see cref="DraftingKnowledgeBase"/> minada
/// (ROADMAP SEMANA 3, «Evidence Repository» se alimenta del Document/Decision/Pattern Mining). Cada
/// patrón aporta una observación por plano de su evidencia (I3), con el mismo mapeo de dominio que
/// <see cref="PolicyExtractor"/> (View→Document, resto→Drafting) para que las evidencias casen con
/// las políticas. Puro y determinista.
/// </summary>
public static class EvidenceExtractor
{
    /// <summary>Reconstruye el repositorio desde un <see cref="PolicyRepository"/> ya persistido
    /// (politicas.json): cada política aporta una observación por plano de su evidencia. Permite a
    /// `--explicar` citar planos sin re-minar el dataset. Mismo espacio (dominio/antecedente/valor)
    /// que <see cref="FromKnowledgeBase"/>.</summary>
    public static EvidenceRepository FromPolicies(PolicyRepository repo)
    {
        var items = new List<ObservedEvidence>();
        foreach (var p in repo.Policies)
        {
            var family = p.Context.StartsWith("Familia=", StringComparison.Ordinal)
                ? p.Context["Familia=".Length..] : "Global";
            foreach (var plan in p.Evidence)
                items.Add(new ObservedEvidence(plan, family, p.Domain, p.Conditions, p.Decision));
        }
        return new EvidenceRepository(items);
    }

    public static EvidenceRepository FromKnowledgeBase(DraftingKnowledgeBase kb)
    {
        var items = new List<ObservedEvidence>();
        foreach (var p in kb.Patterns)
        {
            var domain = p.Type == DraftingPatternType.View ? PolicyDomain.Document : PolicyDomain.Drafting;
            var family = p.Families.Count > 0 ? p.Families[0] : "Global";
            foreach (var plan in p.EvidencePlans)
                items.Add(new ObservedEvidence(plan, family, domain, p.Key, p.Value));
        }
        return new EvidenceRepository(items);
    }
}
