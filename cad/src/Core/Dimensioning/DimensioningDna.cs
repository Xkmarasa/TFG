using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>
/// ADN de acotación de UNA hoja (siguientes.txt: «eso crea una especie de ADN del delineante»):
/// las magnitudes que capturan el CRITERIO de acotación — cuántas cotas, cómo se reparten, cómo
/// se organizan (cadenas/baseline) y en qué direcciones — separadas de las métricas de
/// PRESENTACIÓN que ya extrae <c>FeatureExtractor</c> (leaders, solapes, equilibrio…). Se calcula
/// idéntico para un plano generado y para uno del delineante.
/// </summary>
public sealed record DimensioningDna(
    int TotalDimensions,
    int LinearCount,
    int DiameterCount,
    int RadiusCount,
    int AngularCount,
    double DimensionsPerViewMean,
    int ChainCount,
    double ChainedLinearPct,
    int BaselineGroupCount,
    double HorizontalPct,
    double VerticalPct,
    // ── ADN ESPACIAL (F1e-5, 86ª-sexies; plan de métricas §5.8) — defaults 0 = extractor
    // antiguo (compatibilidad). Posición del TEXTO respecto al centro de su vista propietaria.
    double BelowViewPct = 0,
    double AboveViewPct = 0,
    double LeftOfViewPct = 0,
    double RightOfViewPct = 0,
    double RadialsRightPct = 0)
{
    public string Summary() =>
        $"{TotalDimensions} cotas ({LinearCount} lineales, {DiameterCount} ⌀, {RadiusCount} R, " +
        $"{AngularCount} ang; {DimensionsPerViewMean:0.#}/vista); {ChainCount} cadena(s) " +
        $"({ChainedLinearPct:0}% de lineales encadenadas), {BaselineGroupCount} grupo(s) desde " +
        $"referencia común; direcciones {HorizontalPct:0}% H / {VerticalPct:0}% V";
}

/// <summary>Desviación de una magnitud del ADN: referencia (delineante), obtenido y penalización
/// (diferencia relativa) — el «delineante 34 cotas / sistema 58 → penalización» del plan.</summary>
public sealed record DnaDeviation(string Metric, double Reference, double Actual, double Penalty);

/// <summary>Comparación completa generado vs referencia: penalización total + desglose.</summary>
public sealed record DnaComparison(double TotalPenalty, IReadOnlyList<DnaDeviation> Deviations)
{
    public string ToText(int top = 6) =>
        $"penalización {TotalPenalty:0.##}" + (Deviations.Count == 0 ? "" : " — " +
            string.Join("; ", Deviations.Where(d => d.Penalty > 0).Take(top)
                .Select(d => $"{d.Metric}: delineante {d.Reference:0.#}, sistema {d.Actual:0.#}")));
}

/// <summary>
/// Extrae y compara el ADN de acotación (siguientes.txt, hoja de ruta pasos 1 y 4). Extracción:
/// desde el <see cref="SheetSnapshot"/> (cadenas/baseline vía
/// <see cref="SnapshotDimensionChains"/>; dirección de una lineal por el vector entre sus
/// anclajes). Comparación: diferencia RELATIVA por magnitud, todas con peso 1 — PRIMAR unas
/// sobre otras es un número que solo la medida contra el delineante fija (doctrina D7:
/// inventarlo degrada). Las magnitudes viajan además como métricas <c>adn_*</c> del
/// <c>FeatureVector</c> (peso 0 en <c>SimilarityWeights</c>: no puntúan en el coste vigente
/// hasta que el usuario decida activarlas), de modo que al regenerar la biblioteca (A2) los 227
/// planos del delineante ganan su ADN sin código nuevo.
/// </summary>
public static class DimensioningDnaExtractor
{
    /// <summary>|tan| máximo respecto al eje para contar una lineal como H o V (~15°).</summary>
    public const double AxisAlignmentRatio = 0.27;

    public static DimensioningDna Extract(SheetSnapshot snapshot)
    {
        var dims = snapshot.Dimensions;
        var linear = dims.Where(d => d.Kind == DimensionKind.Linear).ToList();
        var analysis = SnapshotDimensionChains.Analyze(snapshot);

        var horizontal = 0;
        var vertical = 0;
        var directed = 0;
        foreach (var d in linear)
        {
            if (d.Anchors.Count < 2) continue;
            var dx = Math.Abs(d.Anchors[1].X - d.Anchors[0].X);
            var dy = Math.Abs(d.Anchors[1].Y - d.Anchors[0].Y);
            if (dx < 1e-9 && dy < 1e-9) continue;
            directed++;
            if (dy <= dx * AxisAlignmentRatio) horizontal++;
            else if (dx <= dy * AxisAlignmentRatio) vertical++;
        }

        var chained = analysis.Chains.Sum(c => c.Count);
        var viewsWithDims = snapshot.Views.Count;

        // ── ADN espacial: dónde coloca los textos respecto al centro de su vista ──
        var byIndex = snapshot.Views.ToDictionary(v => v.Index);
        int below = 0, above = 0, left = 0, right = 0, placed = 0, radials = 0, radialsRight = 0;
        foreach (var d in dims)
        {
            if (d.OwnerViewIndex < 0 || !byIndex.TryGetValue(d.OwnerViewIndex, out var v)) continue;
            var cx = (v.Bounds.MinX + v.Bounds.MaxX) / 2;
            var cy = (v.Bounds.MinY + v.Bounds.MaxY) / 2;
            placed++;
            if (d.TextOrigin.Y < v.Bounds.MinY) below++;
            else if (d.TextOrigin.Y > v.Bounds.MaxY) above++;
            if (d.TextOrigin.X < v.Bounds.MinX) left++;
            else if (d.TextOrigin.X > v.Bounds.MaxX) right++;
            if (d.Kind is DimensionKind.Radius or DimensionKind.Diameter)
            {
                radials++;
                if (d.TextOrigin.X > cx) radialsRight++;
            }
        }

        return new DimensioningDna(
            TotalDimensions: dims.Count,
            LinearCount: linear.Count,
            DiameterCount: dims.Count(d => d.Kind == DimensionKind.Diameter),
            RadiusCount: dims.Count(d => d.Kind == DimensionKind.Radius),
            AngularCount: dims.Count(d => d.Kind == DimensionKind.Angular),
            DimensionsPerViewMean: viewsWithDims > 0 ? (double)dims.Count / viewsWithDims : 0,
            ChainCount: analysis.Chains.Count,
            ChainedLinearPct: linear.Count > 0 ? 100.0 * chained / linear.Count : 0,
            BaselineGroupCount: analysis.BaselineGroups.Count,
            HorizontalPct: directed > 0 ? 100.0 * horizontal / directed : 0,
            VerticalPct: directed > 0 ? 100.0 * vertical / directed : 0,
            BelowViewPct: placed > 0 ? 100.0 * below / placed : 0,
            AboveViewPct: placed > 0 ? 100.0 * above / placed : 0,
            LeftOfViewPct: placed > 0 ? 100.0 * left / placed : 0,
            RightOfViewPct: placed > 0 ? 100.0 * right / placed : 0,
            RadialsRightPct: radials > 0 ? 100.0 * radialsRight / radials : 0);
    }

    public static DnaComparison Compare(DimensioningDna reference, DimensioningDna actual)
    {
        var deviations = new List<DnaDeviation>();
        void Add(string metric, double r, double a) =>
            deviations.Add(new DnaDeviation(metric, r, a, Math.Abs(a - r) / Math.Max(Math.Abs(r), 1.0)));

        Add("cotas_total", reference.TotalDimensions, actual.TotalDimensions);
        Add("cotas_por_vista", reference.DimensionsPerViewMean, actual.DimensionsPerViewMean);
        Add("cadenas", reference.ChainCount, actual.ChainCount);
        Add("lineales_encadenadas_pct", reference.ChainedLinearPct, actual.ChainedLinearPct);
        Add("grupos_referencia", reference.BaselineGroupCount, actual.BaselineGroupCount);
        Add("direccion_horizontal_pct", reference.HorizontalPct, actual.HorizontalPct);
        Add("direccion_vertical_pct", reference.VerticalPct, actual.VerticalPct);

        return new DnaComparison(
            deviations.Sum(d => d.Penalty),
            deviations.OrderByDescending(d => d.Penalty).ThenBy(d => d.Metric, StringComparer.Ordinal).ToList());
    }
}
