using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>
/// CONTEXTO DE DECISIÓN (EVOLUCION_IDES_REMANENTE.md §5): la salida del Policy Engine — el conjunto
/// de decisiones que el conocimiento aprendido RECOMIENDA para un componente/familia, cada una con
/// la política que la respalda (explicable, Principio 1). NO es una orden: la generación decide si
/// la consume (gated). Puro.
/// </summary>
public sealed record DecisionContext(
    string Family,
    ComponentFunction Function,
    IReadOnlyList<PolicyDecision> Decisions)
{
    public string Summary() =>
        Decisions.Count == 0
            ? $"[{Family}/{Function}] sin decisiones respaldadas por política"
            : $"[{Family}/{Function}] {Decisions.Count} decisión(es): " +
              string.Join("; ", Decisions.Select(d => $"{d.Aspect}={d.Value} ({d.Confidence:P0})"));
}

/// <summary>Una decisión recomendada + la política que la respalda.</summary>
public sealed record PolicyDecision(string Aspect, string Value, double Confidence, string PolicyId);

/// <summary>
/// POLICY ENGINE (EVOLUCION_IDES_REMANENTE.md §5): fusiona el conocimiento (el
/// <see cref="PolicyRepository"/>) en un <see cref="DecisionContext"/> para un componente —
/// «Knowledge → Policy Engine → Decision Engine → Generación». v1 resuelve las políticas de
/// DOCUMENTO y ACOTADO aplicables al contexto (familia + función) por prioridad/confianza; la
/// FUSIÓN con Engineering Intent + Semantic/Behaviour QA y, sobre todo, que la GENERACIÓN CONSUMA
/// el DecisionContext (cambia la salida del generador calibrado) queda GATED a corrida de
/// validación (PENDIENTES §I2/V5). Puro y determinista; explicable (cada decisión cita su política).
/// </summary>
public static class PolicyEngine
{
    /// <summary>Confianza mínima para incluir una política en el contexto (Principio 1: no
    /// «porque sí»).</summary>
    public const double MinConfidence = 0.6;

    public static DecisionContext Resolve(PolicyRepository repo, string family, ComponentFunction function)
    {
        var famContext = $"Familia={family}";
        var decisions = new List<PolicyDecision>();

        // Documento: una política por antecedente de documento aplicable a la familia (o global).
        foreach (var domain in new[] { PolicyDomain.Document, PolicyDomain.Drafting })
        {
            foreach (var byAntecedent in repo.OfDomain(domain)
                         .Where(p => p.Confidence >= MinConfidence &&
                                     (p.Context == "Global" || p.Context == famContext))
                         .GroupBy(p => p.Conditions))
            {
                // La de mayor prioridad gana para ese antecedente; la de familia sobre la global.
                var best = byAntecedent
                    .OrderByDescending(p => p.Context == famContext)   // familia primero
                    .ThenByDescending(p => p.Priority).ThenByDescending(p => p.Confidence)
                    .First();
                decisions.Add(new PolicyDecision(
                    Aspect: $"{best.Domain}:{best.Conditions}", Value: best.Decision,
                    Confidence: best.Confidence, PolicyId: best.Id));
            }
        }

        return new DecisionContext(family, function,
            decisions.OrderBy(d => d.Aspect, StringComparer.Ordinal).ToList());
    }
}
