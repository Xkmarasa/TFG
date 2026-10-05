namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Plan de VALLA de una vista de detalle — el "qué" decidido sin COM (Fase C.1 del
/// PLAN_REFACTOR, 34ª tanda): centro y radio base calculados del clúster, radio expandido por
/// densidad (para llevarse las cotas vecinas) y zooms candidatos para ambos radios. El ejecutor
/// (PartDrawingBuilder) solo busca hueco, crea la vista y migra — no decide geometría.
/// </summary>
public sealed record DetailFencePlan(
    double CenterX, double CenterY,
    double BaseRadiusCm, double RadiusCm,
    double TargetDiameterCm,
    IReadOnlyList<double> ZoomCandidates,
    IReadOnlyList<double> FallbackZoomCandidates,
    int AbsorbedNeighbors)
{
    /// <summary>True si la expansión por densidad agrandó la valla respecto a la mínima del
    /// clúster (el ejecutor puede recaer en la mínima si la ampliada no encuentra hueco).</summary>
    public bool Expanded => RadiusCm > BaseRadiusCm;
}

/// <summary>
/// Matemática PURA del dimensionado de la valla de detalle — extraída de
/// PartDrawingBuilder/DetailClusterPlanner en la Fase C.1 para que los números que deciden un
/// detalle (radio, expansión, zooms estándar ISO 5455) sean testeables en Core.Tests sin
/// Inventor. Misma aritmética que la implementación anterior, verificada por tests de valores
/// conocidos.
/// </summary>
public static class DetailFencePlanner
{
    // Holgura sumada al radio mínimo que contiene el clúster (para los propios arcos y anclajes).
    public const double FenceSlackCm = 0.5;

    // Objetivo y límites de la ampliación del detalle (25ª/26ª tanda, criterio ISO del
    // delineante): diámetro objetivo en papel, zoom mínimo legible y tope histórico.
    public const double ViewTargetCm  = 9.0;
    public const double MinZoomFactor = 1.8;
    public const double MaxZoomFactor = 6.0;

    // Tope de la valla expandida por densidad como fracción del lado mayor de la vista: por
    // encima ya no es un "detalle" de una zona, es media vista.
    public const double MaxExpandedFenceViewFraction = 0.35;
    // Holgura añadida al radio que contiene por completo cada cota vecina absorbida.
    public const double ExpandMarginCm = 0.3;

    /// <summary>Escalas ESTÁNDAR (ISO 5455) que puede llevar un detalle, de mayor a menor
    /// preferencia. El 1:1 entra como último estándar (26ª tanda): con la vista a 1:5 un detalle
    /// 1:1 ya es ×5 y su etiqueta sigue siendo normativa.</summary>
    // Desde la 59ª las escalas viven en el MOTOR DE NORMAS (plan_evolucion4 F9 v1) — mismos
    // valores vigentes {5,3,2,1}; cambiar de norma por proyecto las sustituye aquí sin tocar
    // este planner.
    public static IReadOnlyList<double> StandardScales =>
        InventorDrawingAutomation.Core.Rules.DraftingStandards.Current.DetailScales;

    /// <summary>
    /// Centro y radio BASE de la valla a partir de los puntos del clúster: el centro es el
    /// promedio de todos los puntos; el radio, la mayor distancia al centro más el extra en
    /// papel de cada punto (radio del arco para radiales; 0 para vértices y anclajes), más la
    /// holgura <see cref="FenceSlackCm"/>. Cada elemento del clúster aporta sus puntos:
    /// radial → (centro, r×escala); angular → (vértice, 0); lineal → sus DOS anclajes con 0.
    /// </summary>
    public static (double CenterX, double CenterY, double BaseRadiusCm) ComputeFence(
        IReadOnlyList<(double X, double Y, double ExtraCm)> clusterItems)
    {
        if (clusterItems.Count == 0) return (0, 0, FenceSlackCm);

        var cx = clusterItems.Average(p => p.X);
        var cy = clusterItems.Average(p => p.Y);

        var radius = 0.0;
        foreach (var (x, y, extra) in clusterItems)
        {
            var dist = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) + extra;
            if (dist > radius) radius = dist;
        }

        return (cx, cy, radius + FenceSlackCm);
    }

    /// <summary>
    /// Expansión de la valla guiada por DENSIDAD (petición 2026-07-10): cada cota vecina
    /// disponible aporta el radio bruto que la contendría por completo
    /// (<paramref name="neighborContainRadii"/> = distancia al centro + extra en papel; el
    /// margen <see cref="ExpandMarginCm"/> se suma aquí); la valla crece hasta la candidata más
    /// lejana que (a) siga admitiendo una ampliación legible dentro del objetivo de ~¼ de hoja
    /// y (b) no supere <see cref="MaxExpandedFenceViewFraction"/> del lado mayor de la vista.
    /// Contornos y grandes curvaturas exigen radios enormes y quedan fuera solos. Devuelve el
    /// radio final (el de entrada si nada cabe) y cuántas vecinas absorbe.
    /// </summary>
    public static (double RadiusCm, int Absorbed) ExpandForDensity(
        double fenceRadiusCm, double viewScale, double targetDiameterCm, double viewExtentCm,
        IReadOnlyList<double> neighborContainRadii)
    {
        // Ampliación mínima disponible: la estándar más baja que sigue siendo legible; sin
        // ninguna estándar legible, la fórmula histórica al zoom mínimo.
        var minZoom = double.MaxValue;
        foreach (var std in StandardScales)
        {
            var z = std / viewScale;
            if (z >= MinZoomFactor) minZoom = Math.Min(minZoom, z);
        }
        var maxByZoom = minZoom == double.MaxValue
            ? ViewTargetCm / (2.0 * MinZoomFactor)
            : targetDiameterCm / (2.0 * minZoom);

        var maxFence = viewExtentCm > 0
            ? Math.Min(maxByZoom, viewExtentCm * MaxExpandedFenceViewFraction)
            : maxByZoom;
        if (maxFence <= fenceRadiusCm) return (fenceRadiusCm, 0);

        var containRadii = neighborContainRadii
            .Select(r => r + ExpandMarginCm)
            .Where(r => r > fenceRadiusCm && r <= maxFence)
            .OrderBy(r => r)
            .ToList();

        if (containRadii.Count == 0) return (fenceRadiusCm, 0);
        return (containRadii[^1], containRadii.Count);
    }

    /// <summary>Zooms candidatos del detalle para una valla dada: ampliaciones ESTÁNDAR legibles
    /// (de mayor a menor) que respetan el objetivo de ~¼ de hoja, más la fórmula histórica como
    /// reserva (objetivo <see cref="ViewTargetCm"/>, tope <see cref="MaxZoomFactor"/>).</summary>
    public static List<double> ZoomCandidates(double viewScale, double fenceRadiusCm, double targetDiameterCm)
    {
        var zoomCandidates = new List<double>();
        foreach (var std in StandardScales) // de mayor a menor ampliación
        {
            var z = std / viewScale;
            if (z < MinZoomFactor) continue;                       // no aporta ampliación real
            if (2 * fenceRadiusCm * z > targetDiameterCm) continue; // excede el ¼ de hoja objetivo
            zoomCandidates.Add(z);
        }
        var fallbackZoom = ViewTargetCm / Math.Max(0.5, 2 * fenceRadiusCm);
        if (fallbackZoom >= MinZoomFactor)
            zoomCandidates.Add(Math.Min(fallbackZoom, MaxZoomFactor));
        return zoomCandidates;
    }
}
