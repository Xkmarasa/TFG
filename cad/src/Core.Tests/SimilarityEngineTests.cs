using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.Tests;

internal static class SimilarityEngineTests
{
    public static void Run()
    {
        RunIdenticalVectorsCase();
        RunWeightedDifferenceCase();
        RunUnconfiguredMetricCase();
        RunZeroWeightExcludesCase();
        RunMissingMetricsCase();
        RunWeightsCsvRoundTrip();
        RunWeightsInvalidThrow();
    }

    private static FeatureVector Vector(params (string Name, double Value)[] metrics) =>
        new(metrics.Select(m => new KeyValuePair<string, double>(m.Name, m.Value)));

    // Un plano idéntico a la referencia debe costar exactamente 0.
    private static void RunIdenticalVectorsCase()
    {
        var v = Vector(("cruces_leader_aprox", 2), ("leader_media_mm", 18));
        var result = SimilarityEngine.Compare(v, Vector(("cruces_leader_aprox", 2), ("leader_media_mm", 18)));
        if (result.TotalCost != 0)
            throw new Exception($"Vectores idénticos debían costar 0, obtuve {result.TotalCost}.");
    }

    // Peso 5 y escala 1: pasar de 0 a 2 cruces debe costar 5 × 2/1 = 10; el desglose lo lista.
    private static void RunWeightedDifferenceCase()
    {
        var weights = new SimilarityWeights(new[] { new MetricWeight("cruces_leader_aprox", 5, 1) });
        var result = SimilarityEngine.Compare(
            Vector(("cruces_leader_aprox", 0)), Vector(("cruces_leader_aprox", 2)), weights);

        if (Math.Abs(result.TotalCost - 10.0) > 1e-9)
            throw new Exception($"Coste esperado 10 (5 × 2 cruces), obtuve {result.TotalCost}.");
        var top = result.Contributions[0];
        if (top.Metric != "cruces_leader_aprox" || top.Reference != 0 || top.Actual != 2)
            throw new Exception("El desglose debía encabezarlo cruces_leader_aprox con 0→2.");
    }

    // Métrica sin configurar: peso por defecto (1) y normalización relativa a la referencia.
    private static void RunUnconfiguredMetricCase()
    {
        var weights = new SimilarityWeights(Array.Empty<MetricWeight>());
        var result = SimilarityEngine.Compare(
            Vector(("metrica_nueva", 100)), Vector(("metrica_nueva", 150)), weights);
        // |150−100| / max(|100|,1) = 0,5 con peso 1.
        if (Math.Abs(result.TotalCost - 0.5) > 1e-9)
            throw new Exception($"Coste relativo esperado 0,5, obtuve {result.TotalCost}.");
    }

    // Peso 0 = métrica excluida a propósito (contexto puro, como area_util_cm2).
    private static void RunZeroWeightExcludesCase()
    {
        var weights = new SimilarityWeights(new[] { new MetricWeight("area_util_cm2", 0, 1) });
        var result = SimilarityEngine.Compare(
            Vector(("area_util_cm2", 5000)), Vector(("area_util_cm2", 9000)), weights);
        if (result.TotalCost != 0)
            throw new Exception("Una métrica con peso 0 no debía aportar coste.");
    }

    // Métricas presentes en un solo lado: se listan y NO puntúan (un extractor más nuevo en un
    // lado no debe fabricar coste).
    private static void RunMissingMetricsCase()
    {
        var result = SimilarityEngine.Compare(
            Vector(("comun", 1), ("solo_ref", 7)),
            Vector(("comun", 1), ("solo_actual", 3)));

        if (result.TotalCost != 0)
            throw new Exception($"Solo la métrica común (idéntica) puntuaba; esperaba coste 0, obtuve {result.TotalCost}.");
        if (result.OnlyInReference.Count != 1 || result.OnlyInReference[0] != "solo_ref")
            throw new Exception("Faltaba listar la métrica exclusiva de la referencia.");
        if (result.OnlyInActual.Count != 1 || result.OnlyInActual[0] != "solo_actual")
            throw new Exception("Faltaba listar la métrica exclusiva del resultado.");
    }

    private static void RunWeightsCsvRoundTrip()
    {
        var original = SimilarityWeights.Default;
        var parsed = SimilarityWeights.ParseCsv(original.ToCsv());

        if (!parsed.TryGet("cruces_leader_aprox", out var w) || w.Weight != 5.0 || w.ScaleUnit != 1.0)
            throw new Exception("El round-trip de pesos perdió cruces_leader_aprox (5, 1).");
        if (!parsed.TryGet("alineacion_pct", out var a) || a.Weight != 2.0 || a.ScaleUnit != 10.0)
            throw new Exception("El round-trip de pesos perdió alineacion_pct (2, 10).");
    }

    private static void RunWeightsInvalidThrow()
    {
        try
        {
            SimilarityWeights.ParseCsv("Metrica;Peso;EscalaUnidad\ncruces;alto;1\n");
            throw new Exception("Un peso no numérico debía lanzar FormatException.");
        }
        catch (FormatException) { /* esperado */ }

        try
        {
            _ = new SimilarityWeights(new[] { new MetricWeight("m", 1, 0) });
            throw new Exception("Una escala 0 debía lanzar ArgumentException (dividiría por cero).");
        }
        catch (ArgumentException) { /* esperado */ }
    }
}
