namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Matemática PURA de la migración de cotas a vistas de detalle — sin ninguna dependencia COM,
/// testeable en Core.Tests (extraída de PartDrawingBuilder en la 32ª tanda, refactor pedido por
/// el usuario tras el bug del mapeo descalibrado: el centro de la caja de la vista de detalle
/// incluye su etiqueta y NO es la imagen del centro de la valla; con esta lógica encerrada aquí,
/// un test con un desplazamiento sintético de etiqueta lo caza en Core.Tests).
///
/// Cubre: calibración del origen del mapeo valla→detalle a partir de pares de puntos
/// correspondientes, mapeo de puntos del padre al detalle, tolerancias de emparejado y búsqueda
/// del candidato más cercano. La correspondencia por IDENTIDAD de arista (TransientKey) vive en
/// la capa Inventor (DetailAnchorResolver) porque necesita COM; cuando esa vía no aplica, la
/// reserva es este mapeo.
/// </summary>
public static class DetailMigrationPlanner
{
    /// <summary>Tolerancia base de emparejado sobre el DETALLE (cm de papel).</summary>
    public const double BaseAnchorToleranceCm = 0.3;

    /// <summary>Crecimiento de la tolerancia con el zoom: el error residual del mapeo se
    /// multiplica por la ampliación — y las features del detalle también quedan ×zoom más
    /// separadas, así que crecer no confunde puntos de features distintas.</summary>
    public const double AnchorTolerancePerZoom = 0.08;

    public static double AnchorTolerance(double zoom) =>
        Math.Max(BaseAnchorToleranceCm, AnchorTolerancePerZoom * zoom);

    /// <summary>
    /// Origen del mapeo (la IMAGEN del centro de la valla en el detalle) calibrado con pares de
    /// puntos correspondientes — p.ej. los centros de los círculos ya emparejados por valor:
    /// origen = punto_detalle − (punto_padre − centro_valla)·zoom, promediado sobre los pares.
    /// Null sin pares (el llamador decide su reserva, típicamente el centro de caja).
    /// </summary>
    public static (double X, double Y)? CalibrateOrigin(
        (double X, double Y) fenceCenter, double zoom,
        IReadOnlyList<((double X, double Y) Parent, (double X, double Y) Detail)> pairs)
    {
        if (pairs.Count == 0) return null;
        return (
            pairs.Average(p => p.Detail.X - (p.Parent.X - fenceCenter.X) * zoom),
            pairs.Average(p => p.Detail.Y - (p.Parent.Y - fenceCenter.Y) * zoom));
    }

    /// <summary>Imagen en el detalle de un punto de la vista padre.</summary>
    public static (double X, double Y) MapPoint(
        (double X, double Y) origin, (double X, double Y) fenceCenter, double zoom,
        (double X, double Y) point)
        => (origin.X + (point.X - fenceCenter.X) * zoom,
            origin.Y + (point.Y - fenceCenter.Y) * zoom);

    /// <summary>Índice del candidato más cercano al objetivo dentro de la tolerancia; −1 si
    /// ninguno queda a menos de <paramref name="maxDistCm"/>.</summary>
    public static int NearestIndex(
        IReadOnlyList<(double X, double Y)> candidates, (double X, double Y) target, double maxDistCm)
    {
        var best = -1;
        var bestDist = maxDistCm;
        for (var i = 0; i < candidates.Count; i++)
        {
            var dx = candidates[i].X - target.X;
            var dy = candidates[i].Y - target.Y;
            var dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = i;
            }
        }

        return best;
    }
}
