using InventorDrawingAutomation.Core.DecisionMining;
using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Knowledge;

/// <summary>
/// UNA regla INFERIDA (PLAN_PIPELINE FASE 6, Knowledge Inference: «ya no es una observación — es
/// conocimiento aprendido»): SI familia + condición ENTONCES decisión, con su confianza, la
/// confianza BASE de la familia sin la condición (para ver el salto que aporta la condición) y los
/// planos de evidencia. Ejemplo del plan: «Si Placa ∧ tiene patrón de taladros → datum = cara
/// mecanizada (97 %, 215 planos)».
/// </summary>
public sealed record InferredRule(
    string Family,
    string Condition,       // "tiene-patron" | "tiene-roscas" | "tiene-toleradas"
    string Aspect,          // "datum-preferido" | "uso-isometrica"
    string Decision,
    double Confidence,      // P(decisión | familia ∧ condición)
    double BaselineConfidence, // P(decisión | familia) — sin la condición
    int Support,            // nº de planos que cumplen familia ∧ condición
    IReadOnlyList<string> Evidence)
{
    public string Summary() =>
        $"SI [{Family}] ∧ {Condition} ENTONCES {Aspect}={Decision} " +
        $"({Confidence:P0} vs base {BaselineConfidence:P0}, {Support} plano(s))";
}

/// <summary>Una EXCEPCIÓN aprendida (PLAN_PIPELINE FASE 7, Exception Miner: «condición → cambio de
/// estrategia»): la familia normalmente decide X, pero bajo la condición C decide Y.</summary>
public sealed record StrategyException(
    string Family,
    string Condition,
    string Aspect,
    string DefaultDecision,
    string ExceptionDecision,
    double Confidence,
    int Support,
    IReadOnlyList<string> Evidence)
{
    public string Summary() =>
        $"[{Family}] normalmente {Aspect}={DefaultDecision}, PERO si {Condition} → " +
        $"{ExceptionDecision} ({Confidence:P0}, {Support} plano(s))";
}

/// <summary>
/// KNOWLEDGE INFERENCE ENGINE + EXCEPTION MINER (PLAN_PIPELINE FASES 6-7): transforma los HECHOS
/// del dataset en CONOCIMIENTO condicional. Método honesto y determinista: (1) condiciones =
/// SOLO señal observable en el propio decision set (tiene-patron = grupos; tiene-roscas = tag;
/// tiene-toleradas = categoría Inspection); (2) aspectos = decisiones a nivel de plano
/// (datum mayoritario, uso de iso); (3) una regla se INFIERE cuando la condición SUBE la
/// confianza respecto a la base de la familia (lift mínimo) con soporte suficiente; (4) una
/// EXCEPCIÓN cuando bajo la condición la decisión mayoritaria CAMBIA respecto a la de la familia.
/// Nada se inventa: sin soporte o sin salto, no hay regla.
/// </summary>
public static class KnowledgeInferenceEngine
{
    /// <summary>Umbral de confianza mínima de una regla/excepción y salto mínimo sobre la base.</summary>
    public const double MinConfidence = 0.7;
    public const double MinLift = 0.15;
    public const int MinSupport = 3;

    /// <summary>Condiciones OBSERVABLES de un plano (vocabulario cerrado v1 — ampliar cuando
    /// nueva señal viaje en el set, p. ej. «pieza-alargada» exige el bbox del modelo).</summary>
    public static IReadOnlyList<string> ConditionsOf(DraftingDecisionSet set)
    {
        var c = new List<string>();
        if (set.Decisions.Any(d => d.GroupId != null)) c.Add("tiene-patron");
        if (set.Decisions.Any(d => d.Tags.Contains("rosca"))) c.Add("tiene-roscas");
        if (set.Decisions.Any(d => d.SemanticCategory == DimensionClassification.Inspection))
            c.Add("tiene-toleradas");
        return c;
    }

    /// <summary>Decisiones a NIVEL DE PLANO sobre las que se infiere (aspecto → valor).</summary>
    private static IReadOnlyList<(string Aspect, string Decision)> AspectsOf(DraftingDecisionSet set)
    {
        var aspects = new List<(string, string)>();
        var datum = set.Decisions
            .Where(d => d.ReferenceGeometry != null)
            .GroupBy(d => d.ReferenceGeometry!)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
            .FirstOrDefault();
        if (datum != null) aspects.Add(("datum-preferido", datum.Key));
        if (set.Document is { } doc) aspects.Add(("uso-isometrica", doc.HasIsometric ? "iso=si" : "iso=no"));
        return aspects;
    }

    public static (IReadOnlyList<InferredRule> Rules, IReadOnlyList<StrategyException> Exceptions) Infer(
        IReadOnlyList<FamilyDecisionSet> dataset, int minSupport = MinSupport)
    {
        var rules = new List<InferredRule>();
        var exceptions = new List<StrategyException>();

        foreach (var familyGroup in dataset
                     .GroupBy(f => f.Family, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            // Observaciones por plano: (condiciones, aspecto→decisión, nombre).
            var obs = familyGroup
                .Select(f => (Conds: ConditionsOf(f.Decisions), Aspects: AspectsOf(f.Decisions), f.Name))
                .ToList();
            var allConditions = obs.SelectMany(o => o.Conds).Distinct().OrderBy(c => c, StringComparer.Ordinal);

            foreach (var aspect in obs.SelectMany(o => o.Aspects.Select(a => a.Aspect)).Distinct()
                         .OrderBy(a => a, StringComparer.Ordinal))
            {
                // Base de la familia: decisión mayoritaria del aspecto y su confianza.
                var withAspect = obs.Where(o => o.Aspects.Any(a => a.Aspect == aspect)).ToList();
                if (withAspect.Count == 0) continue;
                string DecisionOf((IReadOnlyList<string> Conds, IReadOnlyList<(string Aspect, string Decision)> Aspects, string Name) o) =>
                    o.Aspects.First(a => a.Aspect == aspect).Decision;
                var baseMajority = withAspect.GroupBy(DecisionOf)
                    .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).First();
                var baseConf = (double)baseMajority.Count() / withAspect.Count;

                foreach (var cond in allConditions)
                {
                    var underCond = withAspect.Where(o => o.Conds.Contains(cond)).ToList();
                    if (underCond.Count < minSupport) continue;
                    var condMajority = underCond.GroupBy(DecisionOf)
                        .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).First();
                    var condConf = (double)condMajority.Count() / underCond.Count;
                    if (condConf < MinConfidence) continue;
                    var evidence = condMajority.Select(o => o.Name).Where(n => n.Length > 0).ToList();

                    if (condMajority.Key == baseMajority.Key)
                    {
                        // Misma decisión pero la condición la REFUERZA → regla inferida (si hay salto).
                        if (condConf - baseConf >= MinLift)
                            rules.Add(new InferredRule(familyGroup.Key, cond, aspect, condMajority.Key,
                                condConf, baseConf, underCond.Count, evidence));
                    }
                    else
                    {
                        // La condición CAMBIA la decisión → excepción (FASE 7).
                        exceptions.Add(new StrategyException(familyGroup.Key, cond, aspect,
                            baseMajority.Key, condMajority.Key, condConf, underCond.Count, evidence));
                    }
                }
            }
        }
        return (rules, exceptions);
    }
}
