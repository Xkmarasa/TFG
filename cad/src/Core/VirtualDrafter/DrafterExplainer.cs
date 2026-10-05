using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.VirtualDrafter;

/// <summary>Una decisión del Delineante Virtual explicada AL COMPLETO (ROADMAP SEMANA 4,
/// «Explainability»): el aspecto documental/de acotado, su valor, la confianza, la POLÍTICA que la
/// respalda y los PLANOS de evidencia donde se observó. Es la unidad del informe_decisiones.</summary>
public sealed record ExplainedDecision(
    string Aspect,
    string Value,
    double Confidence,
    string PolicyId,
    IReadOnlyList<string> EvidencePlans);

/// <summary>
/// La EXPLICACIÓN completa de lo que el Delineante Virtual recomienda para un componente (ROADMAP
/// SEMANA 4, deliverable «Explainability»): junta el <b>diagnóstico</b> del producto
/// (<see cref="EngineeringContext"/>), las <b>decisiones</b> recomendadas, las <b>políticas
/// utilizadas</b> y las <b>evidencias utilizadas</b> (planos). <c>ToReport()</c> emite el
/// informe_decisiones legible que pide el roadmap (Principio 1: toda decisión, explicable).
/// </summary>
public sealed record DrafterExplanation(
    EngineeringContext? Context,
    string Family,
    ComponentFunction Function,
    IReadOnlyList<ExplainedDecision> Decisions)
{
    public bool IsEmpty => Decisions.Count == 0;

    /// <summary>El informe_decisiones + diagnóstico en texto (para log/consola/fichero).</summary>
    public string ToReport()
    {
        var lines = new List<string>
        {
            $"=== Informe de decisiones del Delineante Virtual — [{Family}/{Function}] ===",
        };
        // Diagnóstico del producto (si hay contexto de ingeniería).
        if (Context is { } c)
        {
            lines.Add($"Diagnóstico: {c.Summary()}");
            foreach (var n in c.Notes) lines.Add($"  · {n}");
        }
        if (IsEmpty)
        {
            lines.Add("Sin decisiones respaldadas por política (conocimiento insuficiente — Principio 1: no decide «porque sí»).");
            return string.Join(Environment.NewLine, lines);
        }
        lines.Add($"Decisiones ({Decisions.Count}) — cada una con su política y evidencia:");
        foreach (var d in Decisions)
        {
            var ev = d.EvidencePlans.Count == 0
                ? "sin planos enhebrados"
                : $"{d.EvidencePlans.Count} plano(s): {string.Join(", ", d.EvidencePlans.Take(6))}" +
                  (d.EvidencePlans.Count > 6 ? "…" : "");
            lines.Add(FormattableString.Invariant(
                $"- {d.Aspect} = {d.Value} (confianza {d.Confidence:P0}) · política {d.PolicyId} · evidencia: {ev}"));
        }
        return string.Join(Environment.NewLine, lines);
    }
}

/// <summary>
/// DRAFTER EXPLAINER (ROADMAP SEMANA 4, «Explainability»): genera el informe_decisiones de un
/// componente componiendo el <see cref="PolicyEngine"/> (qué decide), el
/// <see cref="EvidenceRepository"/> (con qué evidencia) y, opcional, el
/// <see cref="EngineeringContext"/> (el diagnóstico del producto). Puro y determinista; NO cambia
/// la generación — es la capa que JUSTIFICA lo que el Delineante Virtual recomienda.
/// </summary>
public static class DrafterExplainer
{
    public static DrafterExplanation Explain(
        PolicyRepository policies,
        EvidenceRepository evidence,
        string family,
        ComponentFunction function,
        EngineeringContext? context = null)
    {
        var decisionContext = PolicyEngine.Resolve(policies, family, function);
        var explained = new List<ExplainedDecision>();
        foreach (var d in decisionContext.Decisions)
        {
            // El Aspect es "Dominio:antecedente" (lo compone el PolicyEngine) — separarlo para
            // consultar la evidencia por (dominio, antecedente, valor).
            var (domain, conditions) = SplitAspect(d.Aspect);
            var plans = domain is { } dm
                ? evidence.PlansFor(dm, conditions, d.Value)
                : Array.Empty<string>();
            explained.Add(new ExplainedDecision(d.Aspect, d.Value, d.Confidence, d.PolicyId, plans));
        }
        return new DrafterExplanation(context, family, function, explained);
    }

    private static (PolicyDomain? Domain, string Conditions) SplitAspect(string aspect)
    {
        var i = aspect.IndexOf(':');
        if (i < 0) return (null, aspect);
        return Enum.TryParse<PolicyDomain>(aspect[..i], out var dm)
            ? (dm, aspect[(i + 1)..])
            : (null, aspect[(i + 1)..]);
    }
}
