namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Resultado de la búsqueda de UNA familia: su mejor punto propio, el coste medio de sus
/// planos en él y las evaluaciones que gastó su búsqueda.</summary>
public sealed record FamilySearchResult(
    PartFamily Family, ParameterSet BestParameters, double BestCost, int Evaluations);

/// <summary>Resultado global: un mejor punto POR FAMILIA + cuántas generaciones REALES costó
/// (las evaluaciones que cayeron en la memoización no generan).</summary>
public sealed record FamilySearchOutcome(IReadOnlyList<FamilySearchResult> Families, int Generations);

/// <summary>
/// Búsqueda POR FAMILIA (ampliación nº6 del plan de calibración, 68ª): en vez de un único punto
/// compromiso para todas las familias (cuya media dominan las mayoritarias — medido en la 54ª:
/// el óptimo de Placa/Estructura daña a Chapa), cada familia corre SU PROPIA optimización donde
/// el coste es la media de SUS planos. La clave que lo hace asumible: una generación con un
/// punto dado produce los costes de TODAS las familias a la vez, así que las generaciones se
/// MEMOIZAN por punto canónico y se comparten entre las búsquedas — los puntos que dos familias
/// pisan en común (el inicial siempre, y todo solape de trayectoria) se generan UNA vez.
/// Puro dominio: la generación real vive tras <see cref="FamilyCostMeasurement"/>.
/// </summary>
public delegate IReadOnlyDictionary<PartFamily, double> FamilyCostMeasurement(ParameterSet parameters);

public static class FamilyParameterSearch
{
    public static FamilySearchOutcome Optimize(
        OptimizationAlgorithm algorithm,
        IReadOnlyList<ParameterDefinition> definitions,
        ParameterSet initial,
        FamilyCostMeasurement measure,
        OptimizationSettings? settingsPerFamily = null,
        Action<string>? log = null)
    {
        var trace = log ?? (_ => { });
        var memo = new Dictionary<string, IReadOnlyDictionary<PartFamily, double>>(StringComparer.Ordinal);
        var generations = 0;

        IReadOnlyDictionary<PartFamily, double> Measure(ParameterSet point)
        {
            var key = point.CanonicalKey();
            if (memo.TryGetValue(key, out var cached)) return cached;
            generations++;
            var costs = measure(point);
            memo[key] = costs;
            return costs;
        }

        // Las familias del PUNTO INICIAL (los vigentes) definen qué se busca: una familia sin
        // planos que puntúen con los vigentes no tiene señal con la que arrancar su búsqueda.
        var initialCosts = Measure(initial);
        if (initialCosts.Count == 0)
            throw new InvalidOperationException(
                "La medición del punto inicial no devolvió ninguna familia — no hay nada que calibrar.");

        var families = initialCosts.Keys.OrderBy(f => f.ToString(), StringComparer.Ordinal).ToList();
        trace($"[Calibración por familia] {families.Count} familia(s) a optimizar: {string.Join(", ", families)}.");

        var results = new List<FamilySearchResult>();
        foreach (var family in families)
        {
            trace($"[Calibración por familia] ── Búsqueda de {family} ──");
            var result = ParameterOptimizer.Optimize(
                algorithm, definitions, initial,
                point =>
                {
                    var costs = Measure(point);
                    if (costs.TryGetValue(family, out var cost)) return cost;
                    // La familia desapareció en este punto (sus planos dejaron de casar con
                    // referencia): coste pésimo para que la búsqueda se aleje — nunca se adopta.
                    trace($"[Calibración por familia] {family} sin planos que puntúen en ({point}) — coste máximo.");
                    return double.MaxValue;
                },
                settingsPerFamily, trace);

            results.Add(new FamilySearchResult(family, result.BestParameters, result.BestCost, result.Evaluations));
            trace(FormattableString.Invariant(
                $"[Calibración por familia] {family}: mejor coste {result.BestCost:0.###} en {result.Evaluations} evaluación(es) — {result.BestParameters}"));
        }

        trace($"[Calibración por familia] Total: {generations} generación(es) reales para " +
              $"{results.Sum(r => r.Evaluations)} evaluación(es) — la memoización compartió el resto.");
        return new FamilySearchOutcome(results, generations);
    }
}
