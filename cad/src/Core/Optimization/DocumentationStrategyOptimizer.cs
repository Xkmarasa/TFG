using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Documentation;

namespace InventorDrawingAutomation.Core.Optimization;

/// <summary>Una estrategia documental candidata: el plan variante + por qué existe.</summary>
public sealed record CandidatePlan(string Name, AssemblyDocumentPlan Plan, string Rationale);

/// <summary>Puntuación de una estrategia (optimizador.md "Strategy Score"): cobertura + eficiencia
/// + similitud ESTRATÉGICA con el delineante − hallazgos del Critic. Los PESOS son v1 declarados
/// (calibrarlos = Fase 4, gated a medida).</summary>
public sealed record StrategyScore(
    string Name,
    double CoveragePct,
    double Efficiency,
    double StrategicSimilarity,
    IReadOnlyList<string> CriticFindings)
{
    public const double EfficiencyWeight = 10.0;
    public const double CriticFindingPenalty = 5.0;

    public double Total =>
        CoveragePct + EfficiencyWeight * Efficiency + StrategicSimilarity
        - CriticFindingPenalty * CriticFindings.Count;

    public string Summary() =>
        $"{Name}: total {Total:0.#} (cobertura {CoveragePct:0.#}, eficiencia {Efficiency:0.##}, " +
        $"similitud estratégica {StrategicSimilarity:0.#}, {CriticFindings.Count} hallazgo(s) del Critic)";
}

/// <summary>Resultado: el mejor plan + el ranking completo (explicable).</summary>
public sealed record OptimizationResult(
    CandidatePlan Best, IReadOnlyList<(CandidatePlan Candidate, StrategyScore Score)> Ranking)
{
    public string Summary() =>
        $"mejor estrategia '{Best.Name}' de {Ranking.Count} candidatas — " +
        string.Join(" | ", Ranking.Select(r => r.Score.Summary()));
}

/// <summary>
/// DOCUMENTATION STRATEGY OPTIMIZER (optimizador.md): el sistema deja de aceptar el primer plan —
/// genera VARIANTES deterministas del plan del ADP, las "simula" (calcula sus métricas SIN
/// dibujar: cobertura, eficiencia, redundancia vía Critic, similitud ESTRATÉGICA contra las
/// decisiones minadas del delineante) y elige la de mayor puntuación. Puro: no dibuja, no toca
/// Inventor; que la GENERACIÓN ejecute el plan ganador sigue gated (misma corrida que ADP Fase 4).
///
/// Variantes v1 (mutaciones con sentido de oficio, deterministas):
/// A) COMPLETO — el plan del ADP tal cual.
/// B) COMPACTO — sin vistas de detalle: sus objetivos pasan a la primera vista exterior (misma
///    cobertura, menos vistas — la dirección que el mining midió en el delineante: detalles solo
///    en el 5-18 % de los planos).
/// C) MÍNIMO — además sin secciones, SIN reasignar sus objetivos (la información oculta no puede
///    verse desde fuera): la cobertura CAE — candidato honesto que enseña el coste de recortar.
/// La "simulación" con claridad/QA REALES del plano dibujado y el registro Caso→Estrategia→
/// Resultado (Experience Repository) son Fase 2 plena/Fase 4 — gated a corrida y volumen.
/// </summary>
public static class DocumentationStrategyOptimizer
{
    /// <summary>Similitud estratégica neutra cuando no hay perfil minado del delineante.</summary>
    public const double NeutralSimilarity = 50.0;

    /// <summary>Penalización de similitud por cada detalle de desviación frente al típico minado.</summary>
    public const double SimilarityPenaltyPerDetail = 30.0;

    public static IReadOnlyList<CandidatePlan> GenerateCandidates(AssemblyDocumentPlan basePlan)
    {
        var candidates = new List<CandidatePlan>
        {
            new("Plan A (completo)", basePlan, "el plan del ADP tal cual — máxima información explícita."),
        };

        var details = basePlan.Views.Where(v => v.Kind == PlannedViewKind.Detail).ToList();
        if (details.Count > 0)
        {
            var folded = basePlan.Views.Where(v => v.Kind != PlannedViewKind.Detail).ToList();
            var detailGoals = details.SelectMany(d => d.CoveredGoalIds).ToList();
            var exterior = folded.FindIndex(v => v.Kind == PlannedViewKind.Exterior);
            if (exterior >= 0)
                folded[exterior] = folded[exterior] with
                {
                    CoveredGoalIds = folded[exterior].CoveredGoalIds.Concat(detailGoals).Distinct().ToList(),
                };
            candidates.Add(new("Plan B (compacto)", basePlan with { Views = folded },
                "sin detalles: sus objetivos se acotan en la vista exterior (menos vistas, misma cobertura)."));
        }

        if (basePlan.Views.Any(v => v.Kind == PlannedViewKind.Section))
        {
            var exteriorOnly = basePlan.Views.Where(v => v.Kind == PlannedViewKind.Exterior).ToList();
            candidates.Add(new("Plan C (mínimo exterior)", basePlan with { Views = exteriorOnly },
                "solo vistas exteriores: lo oculto queda SIN cubrir — enseña el coste de recortar."));
        }

        return candidates;
    }

    public static StrategyScore Score(CandidatePlan candidate, MinedDecisionProfile? minedReference)
    {
        var similarity = NeutralSimilarity;
        if (minedReference != null)
        {
            // Similitud ESTRATÉGICA v1 (optimizador.md "Integración con ProfessionalReferenceBank"):
            // desviación del nº de detalles frente al TÍPICO del delineante en la familia
            // (si casi nunca los usa, su típico efectivo es 0).
            var typicalDetails = minedReference.DetailUsageRate >= 0.5 ? minedReference.MedianDetailViews : 0.0;
            var planDetails = candidate.Plan.Views.Count(v => v.Kind == PlannedViewKind.Detail);
            similarity = Math.Max(0, 100.0 - SimilarityPenaltyPerDetail * Math.Abs(planDetails - typicalDetails));
        }

        return new StrategyScore(
            candidate.Name,
            candidate.Plan.CoverageScorePct,
            candidate.Plan.InformationEfficiency,
            similarity,
            DocumentationPlanCritic.Critique(candidate.Plan, minedReference));
    }

    /// <summary>Genera, puntúa y elige (determinista: mayor total; empate → primera).</summary>
    public static OptimizationResult Optimize(
        AssemblyDocumentPlan basePlan, MinedDecisionProfile? minedReference = null)
    {
        var ranking = GenerateCandidates(basePlan)
            .Select(c => (Candidate: c, Score: Score(c, minedReference)))
            .OrderByDescending(r => r.Score.Total)
            .ToList();
        return new OptimizationResult(ranking[0].Candidate, ranking);
    }
}
