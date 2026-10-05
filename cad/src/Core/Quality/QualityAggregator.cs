using System.Globalization;
using System.Text;

namespace InventorDrawingAutomation.Core.Quality;

/// <summary>Severidad de una regresión entre dos mediciones del MISMO plano.</summary>
public enum RegressionSeverity { None, Minor, Major, Critical }

/// <summary>
/// CLASIFICADOR DE REGRESIONES (plan §9, F1e-4): compara el score oficial de un plano entre
/// referencia y corrida nueva. Umbrales de LABORATORIO versionados (WeightSetVersion 0.0.0),
/// INFORMATIVOS hasta calibración — nunca "verdad aprendida": crítica = cae por debajo de 90 o
/// pierde ≥6 puntos; mayor = pierde ≥4; menor = pierde ≥1. Puro y determinista.
/// </summary>
public static class RegressionClassifier
{
    public const double CriticalFloor = 90.0;
    public const double CriticalDrop = 6.0;
    public const double MajorDrop = 4.0;

    public static RegressionSeverity Classify(double referenceScore, double newScore)
    {
        var drop = referenceScore - newScore;
        if (drop <= 0) return RegressionSeverity.None;
        if (newScore < CriticalFloor || drop >= CriticalDrop) return RegressionSeverity.Critical;
        if (drop >= MajorDrop) return RegressionSeverity.Major;
        return RegressionSeverity.Minor;
    }
}

/// <summary>Distribución de una serie de valores por corrida (plan §9).</summary>
public sealed record MetricDistribution(
    string Key, int Count, double Mean, double Median, double Min, double P10, double P90, string WorstDrawing)
{
    public string ToCsvRow() => string.Join(';', Key, Count,
        Inv(Mean), Inv(Median), Inv(Min), Inv(P10), Inv(P90), WorstDrawing);

    private static string Inv(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);
}

/// <summary>
/// AGREGADOR POR CORRIDA (plan §9, F1e-4): distribución (media/mediana/mín/p10/p90/peor plano)
/// por métrica y por segmento familia×propósito, y regresiones clasificadas contra una corrida
/// de referencia. Puro: consume <see cref="DrawingQualityResult"/> ya calculados; la E/S de los
/// `run-*.csv` es del llamador. Las métricas NotAvailable/NotApplicable se EXCLUYEN de la
/// distribución (jamás cuentan como 0).
/// </summary>
public static class QualityAggregator
{
    public const string DistributionCsvHeader = "Clave;N;Media;Mediana;Min;P10;P90;PeorPlano";

    public static IReadOnlyList<MetricDistribution> Distributions(
        IReadOnlyList<DrawingQualityResult> results,
        Func<DrawingQualityResult, string>? segmentOf = null)
    {
        var rows = new List<MetricDistribution>();
        var groups = segmentOf == null
            ? new[] { ("", (IReadOnlyList<DrawingQualityResult>)results) }
            : results.GroupBy(segmentOf).Select(g => (g.Key, (IReadOnlyList<DrawingQualityResult>)g.ToList())).ToArray();

        foreach (var (segment, group) in groups)
        {
            var byMetric = group
                .SelectMany(r => r.Metrics
                    .Where(m => m.Status == MetricStatus.Available && m.RawValue is double)
                    .Select(m => (m.MetricId, Value: m.RawValue!.Value, r.DrawingId)))
                .GroupBy(x => x.MetricId);

            foreach (var g in byMetric.OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var def = QualityMetricCatalog.Get(g.Key);
                var sorted = g.OrderBy(x => x.Value).ToList();
                // "Peor" según la dirección declarada; TargetRange no tiene peor honesto → extremo bajo.
                var worst = def.Direction == MetricDirection.LowerIsBetter ? sorted[^1] : sorted[0];
                var values = sorted.Select(x => x.Value).ToList();
                var key = segment.Length == 0 ? g.Key : $"{segment}:{g.Key}";
                rows.Add(new MetricDistribution(key, values.Count,
                    values.Average(), Percentile(values, 0.5), values[0],
                    Percentile(values, 0.10), Percentile(values, 0.90), worst.DrawingId));
            }
        }
        return rows;
    }

    /// <summary>Regresiones por plano (emparejado por DrawingId) clasificadas por severidad.</summary>
    public static IReadOnlyList<(string DrawingId, double Reference, double New, RegressionSeverity Severity)>
        Regressions(IReadOnlyDictionary<string, double> referenceScores, IReadOnlyList<DrawingQualityResult> results) =>
        results
            .Where(r => referenceScores.ContainsKey(r.DrawingId))
            .Select(r => (r.DrawingId, Reference: referenceScores[r.DrawingId], New: r.TechnicalScore,
                Severity: RegressionClassifier.Classify(referenceScores[r.DrawingId], r.TechnicalScore)))
            .Where(x => x.Severity != RegressionSeverity.None)
            .OrderByDescending(x => x.Severity)
            .ThenBy(x => x.DrawingId, StringComparer.Ordinal)
            .ToList();

    public static string ToCsv(IReadOnlyList<MetricDistribution> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(DistributionCsvHeader);
        foreach (var row in rows) sb.AppendLine(row.ToCsvRow());
        return sb.ToString();
    }

    private static double Percentile(IReadOnlyList<double> sortedAscending, double p)
    {
        var index = (int)Math.Ceiling(p * sortedAscending.Count) - 1;
        return sortedAscending[Math.Clamp(index, 0, sortedAscending.Count - 1)];
    }
}
