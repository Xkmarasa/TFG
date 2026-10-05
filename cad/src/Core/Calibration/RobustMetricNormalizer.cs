namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Escala robusta de una métrica en un segmento familia×propósito (plan de métricas
/// §7.1): mediana + IQR + MAD — inmunes a extremos que deforman la desviación estándar.</summary>
public sealed record RobustScale(double Median, double Iqr, double Mad, int Count)
{
    /// <summary>Escala efectiva: IQR si es informativo; si no, MAD×1,4826 (consistencia normal);
    /// suelo 1e-9 (una métrica constante no fabrica distancias infinitas).</summary>
    public double Effective => Math.Max(Iqr > 1e-9 ? Iqr : Mad * 1.4826, 1e-9);

    public bool IsConstant => Iqr <= 1e-9 && Mad <= 1e-9;
}

/// <summary>
/// NORMALIZADOR ROBUSTO (F1e-6, 86ª-sexies; plan §7.1): d(x, ref) = min(|x−mediana|/escala,
/// maxDistance) con escala IQR/MAD POR SEGMENTO — la pieza que la Fase 6 necesita para analizar
/// la biblioteca regenerada (métricas constantes/inestables) y re-medir el umbral profesional.
/// Puro y determinista; los valores llegan del llamador (nunca inventa muestras).
/// </summary>
public static class RobustMetricNormalizer
{
    public const double DefaultMaxDistance = 6.0;

    public static RobustScale Fit(IReadOnlyList<double> values)
    {
        if (values.Count == 0) return new RobustScale(0, 0, 0, 0);
        var sorted = values.OrderBy(v => v).ToList();
        var median = Percentile(sorted, 0.5);
        var iqr = Percentile(sorted, 0.75) - Percentile(sorted, 0.25);
        var mad = Percentile(sorted.Select(v => Math.Abs(v - median)).OrderBy(v => v).ToList(), 0.5);
        return new RobustScale(median, iqr, mad, sorted.Count);
    }

    public static double Distance(double value, RobustScale scale, double maxDistance = DefaultMaxDistance) =>
        Math.Min(Math.Abs(value - scale.Median) / scale.Effective, maxDistance);

    private static double Percentile(IReadOnlyList<double> sortedAscending, double p)
    {
        var index = (int)Math.Ceiling(p * sortedAscending.Count) - 1;
        return sortedAscending[Math.Clamp(index, 0, sortedAscending.Count - 1)];
    }
}
