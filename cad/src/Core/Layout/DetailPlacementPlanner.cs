namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// P1 del plan de detalles (PLAN_DETALLE_DELINEANTE, 98ª): el DÓNDE de la vista de detalle.
/// Hasta ahora el buscador de hueco devolvía la PRIMERA candidata libre de una lista de orden
/// FIJO (franja derecha primero), ignorando dónde está la zona que el detalle amplía — la causa
/// de las «diagonales kilométricas» del Detalle E de P010: clúster abajo-izquierda, detalle en
/// la franja derecha, línea de referencia cruzando la hoja entera.
///
/// Este planner ORDENA las candidatas LIBRES por preferencia respecto al ORIGEN: distancia corta
/// (línea de referencia corta) con bonificación por alineación horizontal/vertical aproximada
/// (la referencia sale recta, como la dibujaría un delineante).
///
/// ⚠️ Doctrina (lección RowContract, medida tres veces en la 98ª): es una PREFERENCIA con vía de
/// escape, jamás una restricción — solo REORDENA candidatas que ya están libres; si ninguna lo
/// está, el llamador conserva sus reintentos y renuncias de siempre. Puro y determinista
/// (desempate por el orden histórico de entrada).
/// </summary>
public static class DetailPlacementPlanner
{
    /// <summary>Bonificación (cm equivalentes de distancia) por candidata casi alineada H o V
    /// con el origen — favorece referencias rectas frente a diagonales de longitud similar.</summary>
    public const double AlignmentBonusCm = 6.0;

    /// <summary>Desalineación máxima (cm entre el centro candidato y el eje H/V del origen)
    /// que aún cuenta como «alineada».</summary>
    public const double AlignmentToleranceCm = 3.0;

    /// <summary>Coste de preferencia de una candidata respecto al origen del detalle.</summary>
    public static double Cost(double candX, double candY, double sourceX, double sourceY)
    {
        var dx = candX - sourceX;
        var dy = candY - sourceY;
        var dist = System.Math.Sqrt(dx * dx + dy * dy);
        var aligned = System.Math.Abs(dx) <= AlignmentToleranceCm ||
                      System.Math.Abs(dy) <= AlignmentToleranceCm;
        return aligned ? dist - AlignmentBonusCm : dist;
    }

    /// <summary>Índice de la candidata preferida entre las LIBRES, respecto al origen. Empate ⇒
    /// gana la de menor índice (el orden histórico del llamador). Lista vacía ⇒ −1.</summary>
    public static int PickBest(
        System.Collections.Generic.IReadOnlyList<(double X, double Y)> clearCandidates,
        double sourceX, double sourceY)
    {
        var best = -1;
        var bestCost = double.MaxValue;
        for (var i = 0; i < clearCandidates.Count; i++)
        {
            var c = Cost(clearCandidates[i].X, clearCandidates[i].Y, sourceX, sourceY);
            if (c < bestCost - 1e-9)
            {
                bestCost = c;
                best = i;
            }
        }
        return best;
    }
}
