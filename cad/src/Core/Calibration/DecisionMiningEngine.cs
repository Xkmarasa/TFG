namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Decisiones TÍPICAS del delineante en una familia, minadas de su biblioteca.</summary>
public sealed record MinedDecisionProfile(
    string Family,
    int PlanCount,
    double DetailUsageRate,        // fracción de planos con ≥1 vista de detalle
    double MedianDetailViews,      // nº típico de detalles cuando los usa
    double ModalMainScale,         // escala principal más frecuente
    double MedianDetailDimensionPct, // % típico de cotas migradas a detalle
    double MedianDensityPct,       // densidad de anotaciones típica
    // MINEROS-ESTRATO (93ª-septies): grupo homogéneo más fino que la familia. Null = perfil de
    // familia = lo de siempre (el Critic del ADP lo busca por familia y sigue encontrándolo).
    string? Stratum = null)
{
    public bool EsFino => Stratum != null;

    public string Summary() =>
        $"{Stratum ?? Family} ({PlanCount} planos): detalles en {DetailUsageRate:P0} de los planos " +
        $"({MedianDetailViews:0.#} típicos), escala {ModalMainScale:0.###}, " +
        $"{MedianDetailDimensionPct:0.#} % de cotas en detalle, densidad {MedianDensityPct:0.#} %";
}

/// <summary>
/// DECISION MINING v1 (delineante.md Fase 6 / grammar.md — hasta hoy GATED "faltan los .idw
/// manuales"): mina las DECISIONES del delineante desde su biblioteca de referencia
/// (`calibracion-referencias.csv`), que ES la medición de sus .idw reales — los mismos que
/// alimentan el banco/estilo (227 planos leídos con `--referencias-crear`). No hay que reabrir los
/// .idw por COM: cada vector ya registra las decisiones tomadas (vistas de detalle, escala,
/// % de cotas en detalle, densidad). Por FAMILIA (carpeta raíz de la biblioteca, la misma
/// convención que `--patrones`) responde: ¿usa detalles y cuántos? ¿a qué escala dibuja? ¿cuánta
/// información concentra?
///
/// Puro, determinista, solo INFORMA (soporte mínimo <see cref="MinSupport"/> — grupos pequeños no
/// especulan, mismo espíritu que `PatternAdvisor`). El mining de decisiones FINAS (qué cota puso
/// dónde y por qué) sí exigiría releer los .idw con más señal — sigue en PENDIENTES §F.3a.
/// </summary>
public static class DecisionMiningEngine
{
    public const int MinSupport = 8;

    /// <param name="stratumOf">MINEROS-ESTRATO (93ª-septies): clave del estrato de cada entrada. Null,
    /// o que devuelva null, deja el minero EXACTAMENTE como estaba (solo perfiles de familia).</param>
    public static IReadOnlyList<MinedDecisionProfile> Mine(
        IReadOnlyList<(string Family, FeatureVector Vector)> entries, int minSupport = MinSupport,
        Func<(string Family, FeatureVector Vector), string?>? stratumOf = null)
    {
        var profiles = new List<MinedDecisionProfile>();

        MinedDecisionProfile Perfil(string family, string? stratum, IReadOnlyList<FeatureVector> vectors)
        {
            var detailCounts = Values(vectors, "vistas_detalle");
            var withDetails = detailCounts.Where(v => v >= 1).ToList();
            var scales = Values(vectors, "escala_principal");

            return new MinedDecisionProfile(
                Family: family,
                PlanCount: vectors.Count,
                DetailUsageRate: detailCounts.Count == 0 ? 0 : (double)withDetails.Count / detailCounts.Count,
                MedianDetailViews: Median(withDetails),
                ModalMainScale: Mode(scales),
                MedianDetailDimensionPct: Median(Values(vectors, "cotas_en_detalle_pct")),
                MedianDensityPct: Median(Values(vectors, "densidad_anotaciones_pct")),
                Stratum: stratum);
        }

        foreach (var group in entries.GroupBy(e => e.Family).Where(g => g.Count() >= minSupport)
                     .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
            profiles.Add(Perfil(group.Key, null, group.Select(g => g.Vector).ToList()));

        if (stratumOf != null)
            foreach (var group in entries
                         .Select(e => (Entry: e, Key: stratumOf(e)))
                         .Where(x => !string.IsNullOrEmpty(x.Key))
                         .GroupBy(x => x.Key!, StringComparer.Ordinal)
                         .Where(g => g.Count() >= minSupport)
                         .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
                profiles.Add(Perfil(group.First().Entry.Family, group.Key,
                    group.Select(x => x.Entry.Vector).ToList()));

        return profiles;
    }

    public static string ToText(IReadOnlyList<MinedDecisionProfile> profiles) =>
        profiles.Count == 0
            ? "Decision mining: sin familias con soporte suficiente."
            : "Decision mining (decisiones típicas del delineante por familia):\n" +
              string.Join("\n", profiles.Select(p => $"- {p.Summary()}"));

    private static List<double> Values(IReadOnlyList<FeatureVector> vectors, string key)
    {
        var result = new List<double>();
        foreach (var v in vectors)
            if (v.TryGet(key, out var value))
                result.Add(value);
        return result;
    }

    private static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0) return 0;
        var sorted = values.OrderBy(v => v).ToList();
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2.0;
    }

    private static double Mode(IReadOnlyList<double> values) =>
        values.Count == 0
            ? 0
            : values.GroupBy(v => Math.Round(v, 3))
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
                .First().Key;
}
