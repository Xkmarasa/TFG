namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Recuento enriquecido de la densidad de un plano (plan de evolución, punto nº11): además de la
/// densidad de ÁREA histórica (<see cref="AreaDensity"/>), lleva la información real que hace que
/// una zona esté "saturada" aunque sus cajas de texto no sumen mucha área — nº de textos, nº de
/// leaders y su longitud media, nº de cruces — y una <see cref="EffectiveDensity"/> que la combina.
/// Un plano con pocos textos pero muchos leaders largos y cruces está visualmente lleno; la
/// densidad de área sola no lo veía.
/// </summary>
public readonly record struct DensityReport(
    double AreaDensity,
    int TextCount,
    int LeaderCount,
    double AvgLeaderLengthCm,
    int CrossingCount,
    double EffectiveDensity);

/// <summary>
/// Densidad de información de un plano (mejora nº8 de la 24ª tanda, enriquecida en la 37ª — punto
/// nº11 del plan de evolución):
///
///   densidad de área = área ocupada por anotaciones / área disponible alrededor de las vistas
///
/// donde "disponible" es el borde útil de la hoja menos lo que ocupan las vistas (y la tabla).
/// A diferencia del recuento de conflictos — que solo se dispara cuando dos cosas ya chocan —
/// la densidad mide cuánta información REAL hay que colocar: por encima del umbral
/// (<see cref="DenseThreshold"/>) conviene crear vistas de detalle, ampliar hoja o repartir
/// entre vistas ANTES de recolocar indefinidamente.
///
/// <see cref="Compute"/> devuelve SOLO la densidad de área (comportamiento histórico intacto);
/// <see cref="ComputeDetailed"/> añade la señal enriquecida del punto nº11 (leaders + cruces).
/// </summary>
public static class AnnotationDensity
{
    /// <summary>Umbral a partir del cual la hoja se considera saturada de anotaciones
    /// (criterio del delineante: ≈35–40 %).</summary>
    public const double DenseThreshold = 0.35;

    /// <summary>Ancho del "corredor" que un leader barre en la hoja (cm): un leader de longitud L
    /// ocupa visualmente ≈ L × este ancho, aunque su caja de texto no lo refleje.</summary>
    public const double LeaderCorridorWidthCm = 0.4;

    /// <summary>Área equivalente de "zona revuelta" que añade cada cruce de líneas de cota (cm²):
    /// un cruce no ocupa área de texto pero ensucia su vecindario.</summary>
    public const double CrossingPenaltyAreaCm2 = 4.0;

    /// <param name="annotations">Cajas de texto de las anotaciones (posición actual).</param>
    /// <param name="sheetInner">Borde útil de la hoja.</param>
    /// <param name="occupied">Rectángulos ya ocupados por vistas y tabla de información.</param>
    /// <returns>Densidad de área en [0, 1]. 0 si la hoja no tiene área útil legible.</returns>
    public static double Compute(
        IReadOnlyList<LayoutBox> annotations, LayoutBox sheetInner, IReadOnlyList<LayoutBox> occupied) =>
        ComputeDetailed(annotations, sheetInner, occupied, Array.Empty<double>(), 0).AreaDensity;

    /// <summary>
    /// Densidad enriquecida (punto nº11): la de área MÁS el corredor barrido por cada leader y una
    /// penalización por cruce. <paramref name="leaderLengthsCm"/> son las longitudes ancla→texto
    /// de las cotas con leader (radios/diámetros); <paramref name="crossingCount"/>, los cruces de
    /// líneas de cota ya contados por el llamador (0 si no se conocen). Con listas vacías y 0
    /// cruces, <see cref="DensityReport.EffectiveDensity"/> == <see cref="DensityReport.AreaDensity"/>
    /// == el valor histórico de <see cref="Compute"/>.
    /// </summary>
    public static DensityReport ComputeDetailed(
        IReadOnlyList<LayoutBox> annotations, LayoutBox sheetInner, IReadOnlyList<LayoutBox> occupied,
        IReadOnlyList<double> leaderLengthsCm, int crossingCount)
    {
        var textCount = annotations.Count;

        var leaderCount = 0;
        var leaderTotal = 0.0;
        var leaderArea = 0.0;
        foreach (var len in leaderLengthsCm)
        {
            if (len <= 0) continue;
            leaderCount++;
            leaderTotal += len;
            leaderArea += len * LeaderCorridorWidthCm;
        }
        var avgLeader = leaderCount > 0 ? leaderTotal / leaderCount : 0.0;

        var sheetArea = Area(sheetInner);
        if (sheetArea <= 0)
            return new DensityReport(0, textCount, leaderCount, avgLeader, crossingCount, 0);

        var occupiedArea = 0.0;
        foreach (var box in occupied)
            occupiedArea += ClippedArea(box, sheetInner);

        var available = sheetArea - occupiedArea;
        if (available <= 1e-9) // las vistas llenan la hoja: no hay sitio para nada
            return new DensityReport(1.0, textCount, leaderCount, avgLeader, crossingCount, 1.0);

        var annotationArea = 0.0;
        foreach (var box in annotations)
            annotationArea += ClippedArea(box, sheetInner);

        var areaDensity = Math.Min(annotationArea / available, 1.0);

        var crossingArea = crossingCount * CrossingPenaltyAreaCm2;
        var effective = Math.Min((annotationArea + leaderArea + crossingArea) / available, 1.0);

        return new DensityReport(areaDensity, textCount, leaderCount, avgLeader, crossingCount, effective);
    }

    private static double Area(in LayoutBox b) =>
        Math.Max(0, b.Width) * Math.Max(0, b.Height);

    // Área de la intersección caja∩hoja: lo que sobresale del borde útil no cuenta.
    private static double ClippedArea(in LayoutBox box, in LayoutBox outer)
    {
        var w = Math.Min(box.MaxX, outer.MaxX) - Math.Max(box.MinX, outer.MinX);
        var h = Math.Min(box.MaxY, outer.MaxY) - Math.Max(box.MinY, outer.MinY);
        return w > 0 && h > 0 ? w * h : 0;
    }
}
