using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.DecisionMining;

/// <summary>
/// UNA estrategia de acotación minada (PLAN v3 «Delineante Virtual» FASE 6: «no aprender cotas —
/// aprender planes»): la SECUENCIA típica de categorías con la que una familia se acota (ej. Placa:
/// Manufacturing → Assembly → Inspection ≈ «exterior → agujeros → tolerancias»), con su confianza
/// (cuánto la respetan los planos observados) y su evidencia. Es una observación, no una regla.
/// </summary>
public sealed record DimensionStrategy(
    string Family,
    IReadOnlyList<DimensionClassification> Sequence,
    double Confidence,     // 0-1: acuerdo medio de los planos con la secuencia minada
    int Support,           // nº de planos observados de la familia
    IReadOnlyList<string> Evidence)
{
    public string Summary() =>
        $"[{Family}] {string.Join(" → ", Sequence)} " +
        $"(confianza {Confidence:P0}, {Support} plano(s))";
}

/// <summary>
/// DIMENSION STRATEGY MINER (PLAN v3 FASE 6): detecta automáticamente la secuencia de acotación de
/// cada familia desde el dataset de decisiones. El orden de una categoría en un plano = el MENOR
/// <c>DimensionOrder</c> con que aparece (la primera vez que el delineante la «lee»); la secuencia
/// de la familia = categorías ordenadas por su rango medio; la confianza = fracción media de pares
/// de categorías que cada plano mantiene en el mismo orden relativo que la secuencia minada. Puro,
/// determinista, y honesto: familias con un solo plano salen con soporte 1 (el consumidor decide
/// el umbral — mismo criterio MinSupport del <see cref="DraftingPatternMiner"/>).
/// </summary>
public static class DimensionStrategyMiner
{
    public static IReadOnlyList<DimensionStrategy> Mine(IReadOnlyList<FamilyDecisionSet> dataset)
    {
        var strategies = new List<DimensionStrategy>();
        foreach (var familyGroup in dataset
                     .GroupBy(f => f.Family, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            // Secuencia observada por plano: categorías ordenadas por su primer DimensionOrder.
            var perPlan = new List<IReadOnlyList<DimensionClassification>>();
            foreach (var f in familyGroup)
            {
                var seq = f.Decisions.Decisions
                    .GroupBy(d => d.SemanticCategory)
                    .Select(g => (Category: g.Key, First: g.Min(d => d.DimensionOrder)))
                    .OrderBy(x => x.First).ThenBy(x => (int)x.Category)
                    .Select(x => x.Category)
                    .ToList();
                if (seq.Count > 0) perPlan.Add(seq);
            }
            if (perPlan.Count == 0) continue;

            // Rango medio de cada categoría sobre los planos donde aparece → secuencia de familia.
            var mined = perPlan
                .SelectMany(seq => seq.Select((cat, idx) => (cat, idx)))
                .GroupBy(x => x.cat)
                .Select(g => (Category: g.Key, MeanRank: g.Average(x => (double)x.idx), Count: g.Count()))
                .OrderBy(x => x.MeanRank).ThenBy(x => (int)x.Category)
                .Select(x => x.Category)
                .ToList();

            // Confianza: acuerdo de pares ordenados (Kendall sin empates) plano ↔ secuencia minada.
            var agreements = new List<double>();
            foreach (var seq in perPlan)
            {
                var present = mined.Where(seq.Contains).ToList();
                if (present.Count < 2) { agreements.Add(1.0); continue; }
                var pairs = 0; var inOrder = 0;
                for (var a = 0; a < present.Count; a++)
                    for (var b = a + 1; b < present.Count; b++)
                    {
                        pairs++;
                        if (seq.ToList().IndexOf(present[a]) < seq.ToList().IndexOf(present[b])) inOrder++;
                    }
                agreements.Add(pairs == 0 ? 1.0 : (double)inOrder / pairs);
            }

            strategies.Add(new DimensionStrategy(
                Family: familyGroup.Key,
                Sequence: mined,
                Confidence: agreements.Average(),
                Support: perPlan.Count,
                Evidence: familyGroup.Select(f => f.Name).Where(n => n.Length > 0).ToList()));
        }
        return strategies;
    }
}
