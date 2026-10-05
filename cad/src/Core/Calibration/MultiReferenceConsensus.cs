namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>
/// Medida de CONSENSO de un plano generado frente a VARIOS delineantes de referencia
/// (plan_evolucion3.md Fase 9, "Calidad basada en expertos"): en vez de un único coste de
/// similitud contra una biblioteca, agrega el coste contra N bibliotecas (una por delineante) y
/// resume el acuerdo entre ellas. <see cref="Spread"/> pequeño = los expertos coinciden en cómo
/// de bueno es el plano; grande = estilos dispares. <see cref="ReferenceCount"/> = cuántos
/// expertos tenían una referencia estructuralmente comparable (los que no, no puntúan).
/// </summary>
public sealed record ExpertConsensus(
    double AverageCost, double BestCost, double WorstCost, double Spread, int ReferenceCount)
{
    /// <summary>Consenso vacío — ningún experto tenía una referencia comparable.</summary>
    public static readonly ExpertConsensus None = new(0, 0, 0, 0, 0);

    public bool HasConsensus => ReferenceCount > 0;
}

/// <summary>
/// Motor de consenso multi-experto (Fase 9). PURO: compone
/// <see cref="ReferenceLibrary.FindNearest"/> (emparejar por contexto) y
/// <see cref="SimilarityEngine"/> (coste) sobre cada biblioteca — no reimplementa nada.
///
/// ⚠️ HOY solo existe UNA biblioteca del delineante (`calibracion-referencias.csv`), así que el
/// consenso se reduce a su coste (spread 0). El motor queda LISTO para cuando haya una SEGUNDA
/// fuente (otro delineante) — que es la parte GATED de la Fase 9 (requiere una sesión humana con
/// otro profesional, no código). La estructura (<c>CalibratedProfile.Reference</c>, bibliotecas
/// separadas) ya lo soportaba; esto cierra la pieza de código.
/// </summary>
public static class MultiReferenceConsensus
{
    public static ExpertConsensus Evaluate(
        FeatureVector generated,
        IReadOnlyList<ReferenceLibrary> experts,
        SimilarityWeights? weights = null,
        double maxContextDistance = 0.75)
    {
        var costs = new List<double>();
        foreach (var expert in experts)
        {
            var nearest = expert.FindNearest(generated, maxContextDistance);
            if (nearest == null) continue; // este experto no tiene un plano comparable
            costs.Add(SimilarityEngine.Compare(nearest.Value.Entry.Vector, generated, weights).TotalCost);
        }

        if (costs.Count == 0) return ExpertConsensus.None;

        var best = costs.Min();
        var worst = costs.Max();
        return new ExpertConsensus(
            AverageCost: costs.Average(),
            BestCost: best,
            WorstCost: worst,
            Spread: worst - best,
            ReferenceCount: costs.Count);
    }
}
