namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>Una decisión FUSIONADA entre corpus (ampliación PLAN_PIPELINE 2026-07-27, Knowledge
/// Fusion Engine): la decisión ganadora para un antecedente, con la confianza combinada, el soporte
/// total, las FUENTES que la respaldan, el grado de consenso y las alternativas descartadas.</summary>
public sealed record FusedDecision(
    PolicyDomain Domain,
    string Conditions,
    string Context,
    string Decision,
    double Confidence,      // media ponderada por soporte de las políticas ganadoras
    int TotalSupport,       // ocurrencias sumadas de la decisión ganadora en todas las fuentes
    IReadOnlyList<string> Sources,
    string Consensus,       // "Alto" | "Medio" | "ÚnicaFuente" | "Contradicción"
    IReadOnlyList<string> Alternatives)   // "decisión (fuente, p=..)" de las perdedoras
{
    public string Summary() =>
        $"[{Domain}/{Context}] {Conditions} → {Decision} " +
        $"(confianza {Confidence:P0}, {TotalSupport} caso(s), {Sources.Count} fuente(s), consenso {Consensus})" +
        (Alternatives.Count > 0 ? $" · alternativas: {string.Join("; ", Alternatives)}" : "");
}

/// <summary>
/// KNOWLEDGE FUSION ENGINE (ampliación PLAN_PIPELINE 2026-07-27): «en lugar de elegir una única
/// fuente, aprender de varias y calcular el grado de consenso». Fusiona N repositorios de políticas
/// (cada uno con su <c>Source</c>): agrupa por antecedente (dominio+condición+contexto), la decisión
/// con MÁS SOPORTE total gana, la confianza se pondera por soporte, y el consenso se etiqueta:
/// todas las fuentes de acuerdo (≥2) = Alto; acuerdo ≥70 % del soporte = Medio; una sola fuente =
/// ÚnicaFuente; fuentes en desacuerdo fuerte = Contradicción. También responde «qué hay en B que
/// no está en A» (<see cref="OnlyIn"/>). Puro y determinista; NO decide la adopción — describe.
/// </summary>
public static class KnowledgeFusionEngine
{
    public static IReadOnlyList<FusedDecision> Fuse(IReadOnlyList<PolicyRepository> repos)
    {
        var all = repos.SelectMany(r => r.Policies).ToList();
        var fused = new List<FusedDecision>();

        foreach (var g in all
                     .GroupBy(p => (p.Domain, p.Conditions, p.Context))
                     .OrderBy(g => g.Key.Domain).ThenBy(g => g.Key.Conditions, StringComparer.Ordinal)
                     .ThenBy(g => g.Key.Context, StringComparer.Ordinal))
        {
            var byDecision = g.GroupBy(p => p.Decision)
                .Select(d => (Decision: d.Key,
                              Support: d.Sum(p => p.Occurrences),
                              Confidence: d.Sum(p => p.Confidence * p.Occurrences) / Math.Max(1, d.Sum(p => p.Occurrences)),
                              Sources: d.Select(p => p.Source).Distinct(StringComparer.OrdinalIgnoreCase)
                                  .OrderBy(s => s, StringComparer.Ordinal).ToList(),
                              Policies: d.ToList()))
                .OrderByDescending(d => d.Support).ThenBy(d => d.Decision, StringComparer.Ordinal)
                .ToList();

            var winner = byDecision[0];
            var totalSupport = byDecision.Sum(d => d.Support);
            var allSources = g.Select(p => p.Source).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            var agreement = totalSupport == 0 ? 1.0 : (double)winner.Support / totalSupport;

            var consensus =
                byDecision.Count == 1 && allSources >= 2 ? "Alto" :
                allSources == 1 ? "ÚnicaFuente" :
                agreement >= 0.7 ? "Medio" : "Contradicción";

            fused.Add(new FusedDecision(
                g.Key.Domain, g.Key.Conditions, g.Key.Context,
                winner.Decision, winner.Confidence, winner.Support, winner.Sources, consensus,
                byDecision.Skip(1)
                    .Select(d => FormattableString.Invariant(
                        $"{d.Decision} ({string.Join(",", d.Sources)}, p={d.Confidence:P0}, {d.Support} caso(s))"))
                    .ToList()));
        }
        return fused;
    }

    /// <summary>Antecedentes presentes en <paramref name="a"/> que NO existen en <paramref name="b"/>
    /// — «qué aparece en EngineeringDL pero no en mi empresa» (y al revés).</summary>
    public static IReadOnlyList<Policy> OnlyIn(PolicyRepository a, PolicyRepository b)
    {
        var known = b.Policies.Select(p => (p.Domain, p.Conditions, p.Context)).ToHashSet();
        return a.Policies.Where(p => !known.Contains((p.Domain, p.Conditions, p.Context))).ToList();
    }

    public static string ToText(IReadOnlyList<FusedDecision> fused, int top = 20)
    {
        var counts = fused.GroupBy(f => f.Consensus).ToDictionary(g => g.Key, g => g.Count());
        int Of(string c) => counts.TryGetValue(c, out var n) ? n : 0;
        return $"Fusión de conocimiento: {fused.Count} decisión(es) — consenso Alto {Of("Alto")}, " +
               $"Medio {Of("Medio")}, ÚnicaFuente {Of("ÚnicaFuente")}, Contradicción {Of("Contradicción")}.\n" +
               string.Join("\n", fused
                   .OrderBy(f => f.Consensus == "Contradicción" ? 0 : 1)   // las contradicciones primero
                   .ThenByDescending(f => f.TotalSupport).Take(top)
                   .Select(f => "- " + f.Summary()));
    }
}
