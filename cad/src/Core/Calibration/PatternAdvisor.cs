using System.Text;

namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Un patrón descubierto en la biblioteca de referencias: «cuando <c>Driver</c> supera
/// <c>Threshold</c>, la referencia presenta <c>Outcome</c>» — la forma cuantificada de reglas de
/// oficio como "más de 20 agujeros → siempre hay detalle". <paramref name="Confidence"/> es la
/// fracción de referencias que cumplen el patrón; <paramref name="Support"/>, cuántas hay a cada
/// lado del umbral (un patrón sin ejemplos en ambos lados no dice nada).</summary>
public sealed record DiscoveredPattern(
    string Driver,
    double Threshold,
    string Outcome,
    bool OutcomeWhenAbove,
    double Confidence,
    int SupportBelow,
    int SupportAbove)
{
    public override string ToString() => FormattableString.Invariant(
        $"{Driver} {(OutcomeWhenAbove ? ">" : "≤")} {Threshold:0.##} → {Outcome} (confianza {Confidence:P0}, soporte {SupportBelow}+{SupportAbove})");
}

/// <summary>Umbrales del descubridor — configuración, no números mágicos. Con pocas referencias
/// el soporte mínimo evita "patrones" de dos planos; el tope por resultado replica la disciplina
/// de las reglas PRO (máximo N avisos por categoría).</summary>
public sealed record PatternDiscoverySettings(
    double MinConfidence = 0.9,
    int MinSupportPerSide = 3,
    int MaxPatternsPerOutcome = 3)
{
    public static readonly PatternDiscoverySettings Default = new();
}

/// <summary>
/// Descubre patrones umbral en una BIBLIOTECA de vectores de referencia (plan de calibración,
/// Fase 8): cuando existan suficientes planos de delineante, las reglas dejarán de escribirse a
/// mano y aparecerán en los datos. SOLO informa — como el asesor de calibración, nunca aplica
/// nada: cada patrón descubierto es un candidato a regla/umbral que el usuario decide adoptar.
///
/// v1: resultados BINARIOS derivados de métricas de presencia (valor 0 frente a &gt;0 — «tiene
/// detalle», «tiene leaders largos»…) explicados por cualquier métrica continua mediante el
/// umbral de corte que mejor separa ambas clases. Determinista y puro.
/// </summary>
public static class PatternAdvisor
{
    /// <summary>Métricas cuya presencia (>0) constituye una DECISIÓN de plano que vale la pena
    /// explicar. Ampliar esta lista es ampliar qué decisiones se aprenden.</summary>
    private static readonly (string Metric, string Outcome)[] OutcomeCandidates =
    {
        ("vistas_detalle", "se crea vista de detalle"),
        ("cotas_en_detalle", "se migran cotas a detalle"),
        ("leader_larga_pct", "hay leaders largos"),
        ("cotas_angulares", "se acotan ángulos"),
    };

    public static IReadOnlyList<DiscoveredPattern> Discover(
        IReadOnlyList<FeatureVector> references, PatternDiscoverySettings? settings = null)
    {
        var s = settings ?? PatternDiscoverySettings.Default;
        var patterns = new List<DiscoveredPattern>();
        if (references.Count < 2 * s.MinSupportPerSide) return patterns;

        // Métricas continuas candidatas a "driver": todas las comunes a la biblioteca entera.
        var drivers = references[0].Names
            .Where(name => references.All(r => r.TryGet(name, out _)))
            .ToList();

        foreach (var (outcomeMetric, outcomeText) in OutcomeCandidates)
        {
            if (!references.All(r => r.TryGet(outcomeMetric, out _))) continue;

            var outcomes = references.Select(r => r[outcomeMetric] > 0).ToList();
            var positives = outcomes.Count(o => o);
            // Sin ambas clases no hay nada que separar (todas las referencias hacen lo mismo).
            if (positives < s.MinSupportPerSide || references.Count - positives < s.MinSupportPerSide) continue;

            var found = new List<DiscoveredPattern>();
            foreach (var driver in drivers)
            {
                if (driver == outcomeMetric) continue;
                if (BestThreshold(references, driver, outcomes, s) is DiscoveredPattern p)
                    found.Add(p with { Outcome = outcomeText });
            }

            patterns.AddRange(found
                .OrderByDescending(p => p.Confidence)
                .ThenByDescending(p => Math.Min(p.SupportBelow, p.SupportAbove))
                .ThenBy(p => p.Driver, StringComparer.Ordinal)
                .Take(s.MaxPatternsPerOutcome));
        }

        return patterns;
    }

    /// <summary>Informe legible de la biblioteca, para consola/log.</summary>
    public static string ToText(IReadOnlyList<DiscoveredPattern> patterns, int referenceCount)
    {
        if (patterns.Count == 0)
            return $"Sin patrones con soporte suficiente en {referenceCount} referencia(s).";

        var sb = new StringBuilder();
        sb.AppendLine($"Patrones descubiertos en {referenceCount} referencia(s) — informativos, nada se aplica:");
        foreach (var p in patterns)
            sb.AppendLine($"- {p}");
        return sb.ToString();
    }

    // Mejor umbral de corte del driver para separar los resultados: prueba los puntos medios
    // entre valores consecutivos ordenados y se queda con el de mayor acierto. Empates: el
    // primer umbral (más bajo) — determinista.
    private static DiscoveredPattern? BestThreshold(
        IReadOnlyList<FeatureVector> references, string driver,
        IReadOnlyList<bool> outcomes, PatternDiscoverySettings s)
    {
        var values = references.Select(r => r[driver]).ToList();
        var sorted = values.Distinct().OrderBy(v => v).ToList();
        if (sorted.Count < 2) return null; // driver constante: no separa nada

        DiscoveredPattern? best = null;
        for (var i = 0; i < sorted.Count - 1; i++)
        {
            var threshold = (sorted[i] + sorted[i + 1]) / 2.0;
            var above = 0; var below = 0; var positiveAbove = 0; var positiveBelow = 0;
            for (var j = 0; j < values.Count; j++)
            {
                if (values[j] > threshold) { above++; if (outcomes[j]) positiveAbove++; }
                else { below++; if (outcomes[j]) positiveBelow++; }
            }
            if (above < s.MinSupportPerSide || below < s.MinSupportPerSide) continue;

            // Dos hipótesis: el resultado ocurre POR ENCIMA del umbral, o por debajo.
            var accuracyAbove = (positiveAbove + (below - positiveBelow)) / (double)values.Count;
            var accuracyBelow = ((above - positiveAbove) + positiveBelow) / (double)values.Count;
            var (accuracy, outcomeWhenAbove) = accuracyAbove >= accuracyBelow
                ? (accuracyAbove, true) : (accuracyBelow, false);

            if (accuracy < s.MinConfidence) continue;
            if (best == null || accuracy > best.Confidence)
                best = new DiscoveredPattern(driver, threshold, "", outcomeWhenAbove, accuracy, below, above);
        }
        return best;
    }
}
