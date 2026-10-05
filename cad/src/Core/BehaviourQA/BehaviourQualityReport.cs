using InventorDrawingAutomation.Core.Draftsman;

namespace InventorDrawingAutomation.Core.BehaviourQA;

/// <summary>Resultado de un eje del QA de comportamiento: coincidencia medida vs umbral de éxito.</summary>
public sealed record BehaviourAxisResult(string Axis, double CoincidencePct, double MinPct)
{
    public bool Meets => CoincidencePct >= MinPct;
}

/// <summary>
/// QA DE COMPORTAMIENTO (PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md Fase 8): «hasta ahora medíamos
/// cruces/leaders/espacios; el nuevo QA mide similitud de DECISIONES». Compone el
/// <see cref="DecisionComparator"/> (87ª — ya devuelve coincidencia por eje: selección,
/// referencias, orden, agrupaciones, vistas, semántica) y lo confronta con los INDICADORES DE
/// ÉXITO del propio plan (§10): selección/referencias ≥95 %, orden/agrupaciones ≥90 %, global
/// ≥95 %. No inventa números: los umbrales son los que fija el documento del usuario; las
/// coincidencias son las que mide el comparador. Puro.
/// </summary>
public sealed record BehaviourQualityReport(
    double OverallPct,
    IReadOnlyList<BehaviourAxisResult> Axes,
    double OverallMinPct)
{
    public bool MeetsAll => OverallPct >= OverallMinPct && Axes.All(a => a.Meets);

    /// <summary>Ejes que aún NO llegan a su umbral — «qué parte del criterio no reproduce la IA».</summary>
    public IReadOnlyList<BehaviourAxisResult> Failing => Axes.Where(a => !a.Meets).ToList();

    public string Summary() =>
        $"comportamiento global {OverallPct:0}% (umbral {OverallMinPct:0}%) — " +
        (MeetsAll ? "CUMPLE todos los ejes" :
            "no llega: " + string.Join(", ", Failing.Select(a => $"{a.Axis} {a.CoincidencePct:0}%<{a.MinPct:0}%")));
}

/// <summary>Agregado del QA de comportamiento sobre un DATASET (PLAN v2 §10, Learning Loop): media
/// de coincidencia global y por eje sobre N planos comparados generado-vs-delineante, y cuántos
/// cumplen TODOS los umbrales. Es la medición que da el «95% de decisiones coinciden».</summary>
public sealed record BehaviourAggregate(
    int PlanCount,
    double MeanOverallPct,
    IReadOnlyList<BehaviourAxisResult> MeanAxes,
    int MeetingAll)
{
    public string Summary() =>
        PlanCount == 0
            ? "Sin planos comparados."
            : $"{PlanCount} plano(s): coincidencia global media {MeanOverallPct:0}% — " +
              string.Join(", ", MeanAxes.Select(a => $"{a.Axis} {a.CoincidencePct:0}%{(a.Meets ? "✓" : "✗")}")) +
              $" — cumplen los §10: {MeetingAll}/{PlanCount}";
}

/// <summary>
/// BEHAVIOUR SCORE consolidado (EVOLUCION_IDES_REMANENTE.md §9 / MASTER Fase 11 / PENDIENTES V7):
/// el QA de comportamiento en sus TRES ejes — Document Similarity, Drafting Similarity y Layout
/// Similarity — y su score global. «El QA deja de validar solo geometría, ahora valida
/// comportamiento». Los tres pesan igual (primar exige medida, D7). Layout es opcional: si no hay
/// medida de layout (p.ej. sin vector de features) el score se calcula con los dos ejes presentes.
/// </summary>
public sealed record BehaviourScore(
    double? DocumentPct,
    double? DraftingPct,
    double? LayoutPct)
{
    /// <summary>Media de los ejes DISPONIBLES (un eje ausente no cuenta como 0 — Principio: null ≠ 0).</summary>
    public double OverallPct
    {
        get
        {
            var vals = new[] { DocumentPct, DraftingPct, LayoutPct }.Where(v => v.HasValue).Select(v => v!.Value).ToList();
            return vals.Count == 0 ? 0 : vals.Average();
        }
    }

    public string Summary() =>
        $"Behaviour {OverallPct:0}%" +
        (DocumentPct is double d ? $" · Document {d:0}%" : "") +
        (DraftingPct is double r ? $" · Drafting {r:0}%" : "") +
        (LayoutPct is double l ? $" · Layout {l:0}%" : " · Layout (sin medida)");
}

public static class BehaviourQualityAnalyzer
{
    // Indicadores de éxito del §10 (números del PLAN, no inventados). Ejes sin umbral explícito
    // en el documento heredan el global (95 %).
    public const double DefaultOverallMinPct = 95;
    private static readonly IReadOnlyDictionary<string, double> Thresholds =
        new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["selección"] = 95,
            ["referencias"] = 95,
            ["orden"] = 90,
            ["agrupaciones"] = 90,
            ["vistas"] = 95,
            ["semántica"] = 95,
        };

    /// <summary>Compara la firma GENERADA contra la del delineante y evalúa los indicadores.</summary>
    public static BehaviourQualityReport Evaluate(DecisionSignature reference, DecisionSignature actual)
    {
        var comparison = DecisionComparator.Compare(reference, actual);
        var axes = comparison.Axes.Select(a => new BehaviourAxisResult(
            a.Axis, a.CoincidencePct,
            Thresholds.TryGetValue(a.Axis, out var min) ? min : DefaultOverallMinPct)).ToList();
        return new BehaviourQualityReport(comparison.OverallPct, axes, DefaultOverallMinPct);
    }

    /// <summary>Agrega N informes (un plano cada uno) en la medición §10 del dataset: media global
    /// y por eje (solo los ejes presentes en cada informe cuentan — un eje sin datos no diluye),
    /// y cuántos planos cumplen TODOS sus umbrales. Puro.</summary>
    public static BehaviourAggregate Aggregate(IReadOnlyList<BehaviourQualityReport> reports)
    {
        if (reports.Count == 0)
            return new BehaviourAggregate(0, 0, Array.Empty<BehaviourAxisResult>(), 0);

        var meanAxes = reports
            .SelectMany(r => r.Axes)
            .GroupBy(a => a.Axis, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new BehaviourAxisResult(
                g.Key, g.Average(a => a.CoincidencePct), g.First().MinPct))
            .ToList();

        return new BehaviourAggregate(
            reports.Count,
            reports.Average(r => r.OverallPct),
            meanAxes,
            reports.Count(r => r.MeetsAll));
    }
}
