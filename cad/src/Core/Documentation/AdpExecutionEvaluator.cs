using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Documentation;

/// <summary>Medición del plan ADP contra el plano DIBUJADO (plan de métricas §5.4, F1d):
/// fidelidad ponderada, cobertura de objetivos críticos y desviaciones clasificadas.</summary>
public sealed record AdpExecutionReport(
    double ExecutionFidelity,
    double CriticalGoalCoverage,
    double PlannedViewExecutionPct,
    int MissingPlannedViewCount,
    int UnplannedViewCount,
    IReadOnlyList<string> Deviations)
{
    public string Summary() => FormattableString.Invariant(
        $"fidelidad {ExecutionFidelity:0.##}; críticos {CriticalGoalCoverage:P0}; vistas planificadas ejecutadas {PlannedViewExecutionPct:0}% (faltan {MissingPlannedViewCount}, no planificadas {UnplannedViewCount})");
}

/// <summary>
/// EVALUADOR DE EJECUCIÓN DEL ADP (F1d): compara el <see cref="AssemblyDocumentPlan"/> con el
/// snapshot POSTERIOR al dibujo. v1 HONESTA: el snapshot no conserva qué vista ejecuta qué
/// PlannedViewSpec, así que el emparejado es por TIPO con asignación voraz (Exterior↔Ortho/Flat,
/// Detail↔Detail y, desde C2/E7, Section↔Section — el lector ya tipifica secciones). Una vista
/// extra no es automáticamente mala: se cuenta, no se penaliza (UnplannedUseful/Redundant exige
/// asociación de información por vista — pendiente). Puro y determinista.
/// </summary>
public static class AdpExecutionEvaluator
{
    public static AdpExecutionReport Evaluate(AssemblyDocumentPlan plan, SheetSnapshot drawn)
    {
        var orthoAvailable = drawn.Views.Count(v => v.Kind is ViewKind.Ortho or ViewKind.Flat);
        var detailAvailable = drawn.Views.Count(v => v.Kind == ViewKind.Detail);
        var sectionAvailable = drawn.Views.Count(v => v.Kind == ViewKind.Section);

        var deviations = new List<string>();
        var evaluable = plan.Views.ToList();

        double plannedWeight = 0, executedWeight = 0;
        var executedCount = 0;
        foreach (var view in evaluable.OrderByDescending(v => v.CoveredGoalIds.Count))
        {
            var weight = 1.0 + view.CoveredGoalIds.Count;
            plannedWeight += weight;
            var executed = view.Kind switch
            {
                PlannedViewKind.Detail => detailAvailable-- > 0,
                PlannedViewKind.Section => sectionAvailable-- > 0,
                _ => orthoAvailable-- > 0,
            };
            if (executed) { executedWeight += weight; executedCount++; }
            else deviations.Add($"PlannedMissing: {view.Name} ({view.Kind})");
        }

        var unplanned = Math.Max(0, orthoAvailable) + Math.Max(0, detailAvailable) + Math.Max(0, sectionAvailable);

        // Objetivos CRÍTICOS (MuyAlta) cubiertos por alguna vista EJECUTADA: v1 por tipo —
        // un objetivo cuenta si TODAS sus vistas no fueron descartadas... criterio conservador:
        // cubierto si alguna vista ejecutada lo lleva en CoveredGoalIds.
        var executedIds = new HashSet<string>();
        var ortho2 = drawn.Views.Count(v => v.Kind is ViewKind.Ortho or ViewKind.Flat);
        var detail2 = drawn.Views.Count(v => v.Kind == ViewKind.Detail);
        var section2 = drawn.Views.Count(v => v.Kind == ViewKind.Section);
        foreach (var view in evaluable.OrderByDescending(v => v.CoveredGoalIds.Count))
        {
            var executed = view.Kind switch
            {
                PlannedViewKind.Detail => detail2-- > 0,
                PlannedViewKind.Section => section2-- > 0,
                _ => ortho2-- > 0,
            };
            if (executed) foreach (var id in view.CoveredGoalIds) executedIds.Add(id);
        }
        var critical = plan.Goals.Where(g => g.Priority == DocumentationPriority.MuyAlta).ToList();
        var criticalCovered = critical.Count == 0
            ? 1.0
            : (double)critical.Count(g => executedIds.Contains(g.Id)) / critical.Count;

        return new AdpExecutionReport(
            ExecutionFidelity: plannedWeight > 0 ? executedWeight / plannedWeight : 1.0,
            CriticalGoalCoverage: criticalCovered,
            PlannedViewExecutionPct: evaluable.Count > 0 ? 100.0 * executedCount / evaluable.Count : 100.0,
            MissingPlannedViewCount: evaluable.Count - executedCount,
            UnplannedViewCount: unplanned,
            Deviations: deviations);
    }
}
