using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.VirtualDrafter;

/// <summary>Una recomendación RAZONADA (PLAN_PIPELINE FASE 11: «ya no devuelve reglas — devuelve
/// razonamiento»): aspecto, valor, confianza, el MOTIVO en lenguaje del delineante («93 % de las
/// placas similares — 215 evidencias») y la fuente (política | regla-inferida | excepción).</summary>
public sealed record ReasonedRecommendation(
    string Aspect,
    string Value,
    double Confidence,
    string Motive,
    string Source);

/// <summary>La respuesta completa a «¿qué habría hecho un delineante en ESTE caso?».</summary>
public sealed record ProfessionalRecommendation(
    string Family,
    ComponentFunction Function,
    IReadOnlyList<string> CaseConditions,
    IReadOnlyList<ReasonedRecommendation> Recommendations)
{
    public string ToReport()
    {
        var lines = new List<string>
        {
            $"=== ¿Qué habría hecho el delineante? — [{Family}/{Function}]" +
            (CaseConditions.Count > 0 ? $" con {string.Join(", ", CaseConditions)}" : "") + " ===",
        };
        if (Recommendations.Count == 0)
        {
            lines.Add("Sin conocimiento aplicable a este caso (no se inventa).");
            return string.Join(Environment.NewLine, lines);
        }
        foreach (var r in Recommendations)
            lines.Add(FormattableString.Invariant(
                $"- {r.Aspect} = {r.Value} ({r.Confidence:P0}) — {r.Motive} [{r.Source}]"));
        return string.Join(Environment.NewLine, lines);
    }
}

/// <summary>
/// PROFESSIONAL RECOMMENDATION ENGINE (PLAN_PIPELINE FASE 11): responde para un CASO CONCRETO
/// (familia + función + condiciones observadas en la pieza), no en abstracto. Compone el
/// conocimiento por capas de especificidad creciente — (1) el Plan Profesional de la familia
/// (políticas + estrategia), (2) las REGLAS INFERIDAS cuya condición se cumple en el caso
/// (refuerzan el motivo), y (3) las EXCEPCIONES cuya condición se cumple (CAMBIAN la decisión:
/// la capa más específica gana, como en el PolicyEngine familia>global). Puro y determinista;
/// recomendación explicable, consumo en generación gated (I2/E2) como siempre.
/// </summary>
public static class ProfessionalRecommendationEngine
{
    public static ProfessionalRecommendation Recommend(
        PolicyRepository policies,
        ProfessionalStrategyLibrary library,
        IReadOnlyList<InferredRule> rules,
        IReadOnlyList<StrategyException> exceptions,
        string family,
        ComponentFunction function,
        IReadOnlyList<string> caseConditions,
        EngineeringContext? context = null)
    {
        var recs = new Dictionary<string, ReasonedRecommendation>(StringComparer.Ordinal);

        // Capa 1 — el plan de familia (políticas + estrategia minada), con motivo de evidencia.
        var plan = ProfessionalPlanningEngine.Plan(policies, library, family, function, context);
        var strategy = library.OfFamily(family);
        var support = strategy?.Support ?? 0;
        if (plan.IncludeIsometric is { } iso)
            recs["uso-isometrica"] = new ReasonedRecommendation("uso-isometrica", iso ? "iso=si" : "iso=no",
                strategy?.UsesIsometric != null ? 0.95 : 0.8,
                $"criterio de la familia sobre {support} plano(s) observado(s)", "política");
        if (plan.RecommendedViewCount is { } v)
            recs["numero-vistas"] = new ReasonedRecommendation("numero-vistas", $"vistas={v}", 0.9,
                $"nº de vistas típico de la familia ({support} plano(s))", "política");
        if (plan.PreferredDatum is { } datum)
            recs["datum-preferido"] = new ReasonedRecommendation("datum-preferido", datum, 0.8,
                $"datum mayoritario observado en la familia ({support} plano(s))", "política");
        if (plan.DimensionOrder.Count > 0)
            recs["orden-acotacion"] = new ReasonedRecommendation("orden-acotacion",
                string.Join(" → ", plan.DimensionOrder), plan.OrderConfidence,
                $"secuencia minada de la familia ({support} plano(s))", "política");

        // Capa 2 — reglas inferidas aplicables al caso: refuerzan (o aportan) con motivo condicional.
        foreach (var r in rules.Where(r =>
                     string.Equals(r.Family, family, StringComparison.OrdinalIgnoreCase) &&
                     caseConditions.Contains(r.Condition)))
            recs[r.Aspect] = new ReasonedRecommendation(r.Aspect, r.Decision, r.Confidence,
                $"si {r.Condition}: {r.Confidence:P0} de los casos ({r.Support} plano(s), " +
                $"base de familia {r.BaselineConfidence:P0})", "regla-inferida");

        // Capa 3 — excepciones aplicables: la condición CAMBIA la estrategia (la más específica gana).
        foreach (var e in exceptions.Where(e =>
                     string.Equals(e.Family, family, StringComparison.OrdinalIgnoreCase) &&
                     caseConditions.Contains(e.Condition)))
            recs[e.Aspect] = new ReasonedRecommendation(e.Aspect, e.ExceptionDecision, e.Confidence,
                $"normalmente {e.DefaultDecision}, pero con {e.Condition} el delineante cambia a " +
                $"{e.ExceptionDecision} ({e.Support} plano(s))", "excepción");

        return new ProfessionalRecommendation(family, function, caseConditions,
            recs.Values.OrderBy(r => r.Aspect, StringComparer.Ordinal).ToList());
    }
}
