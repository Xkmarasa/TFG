namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Puntúa una disposición candidata de leaders (p.ej. una rotación completa del abanico de un
/// grupo de radios): cuanto menor el coste, más legible. Hoy la dirección de un leader viene
/// dictada solo por la geometría (rayo radial natural / reparto del abanico); este planner
/// permite EVALUAR varias orientaciones candidatas y elegir la que minimice a la vez cruces
/// entre leaders, cruces con las líneas de la pieza, solapes y proximidad entre textos —
/// criterio del delineante (mejora nº3 de la 24ª tanda, 2026-07-09). Aritmética pura sin COM:
/// el llamador (capa Inventor) construye las candidatas y aplica la ganadora.
/// </summary>
public static class LeaderPlanner
{
    /// <summary>Dos leaders de la misma disposición (o contra uno ya colocado) que se cruzan.</summary>
    public const double LeaderCrossesLeaderCost = 400;

    /// <summary>El leader cruza una curva dibujada de la pieza. Barato a propósito: un leader que
    /// nace dentro de la pieza cruza el contorno sí o sí — el coste solo debe desempatar entre
    /// candidatas, no prohibir.</summary>
    public const double LeaderCrossesCurveCost = 120;

    /// <summary>El texto pisa (o queda a menos del gap de) otro texto.</summary>
    public const double TextOverlapCost = 800;

    /// <summary>El texto pisa una curva dibujada de la pieza.</summary>
    public const double TextOverCurveCost = 200;

    /// <param name="leaders">Segmento ancla→texto de cada miembro de la disposición candidata.</param>
    /// <param name="textBoxes">Caja de texto de cada miembro en esa candidata (mismo orden).</param>
    /// <param name="obstacleSegments">Curvas reales dibujadas (vista) que no conviene cruzar.</param>
    /// <param name="placedLeaders">Leaders ya decididos de otros grupos/cotas.</param>
    /// <param name="placedTexts">Cajas de texto del resto de cotas del plano.</param>
    /// <param name="gap">Separación mínima exigida entre textos.</param>
    public static double Score(
        IReadOnlyList<LayoutSegment> leaders,
        IReadOnlyList<LayoutBox> textBoxes,
        IReadOnlyList<LayoutSegment> obstacleSegments,
        IReadOnlyList<LayoutSegment> placedLeaders,
        IReadOnlyList<LayoutBox> placedTexts,
        double gap)
    {
        var score = 0.0;

        for (var i = 0; i < leaders.Count; i++)
        {
            // Cruces internos (cada pareja una vez).
            for (var j = i + 1; j < leaders.Count; j++)
            {
                if (SheetGeometry.SegmentsCross(leaders[i], leaders[j]))
                    score += LeaderCrossesLeaderCost;
            }

            foreach (var placed in placedLeaders)
            {
                if (SheetGeometry.SegmentsCross(leaders[i], placed))
                    score += LeaderCrossesLeaderCost;
            }

            foreach (var curve in obstacleSegments)
            {
                if (SheetGeometry.SegmentsCross(leaders[i], curve))
                    score += LeaderCrossesCurveCost;
            }
        }

        for (var i = 0; i < textBoxes.Count; i++)
        {
            for (var j = i + 1; j < textBoxes.Count; j++)
            {
                if (textBoxes[i].IntersectsInflated(textBoxes[j], gap))
                    score += TextOverlapCost;
            }

            foreach (var placed in placedTexts)
            {
                if (textBoxes[i].IntersectsInflated(placed, gap))
                    score += TextOverlapCost;
            }

            foreach (var curve in obstacleSegments)
            {
                // Poda barata por bbox antes del recorte exacto (mismo patrón que ViewObstacles).
                if (Math.Min(curve.Ax, curve.Bx) > textBoxes[i].MaxX || Math.Max(curve.Ax, curve.Bx) < textBoxes[i].MinX ||
                    Math.Min(curve.Ay, curve.By) > textBoxes[i].MaxY || Math.Max(curve.Ay, curve.By) < textBoxes[i].MinY)
                    continue;
                if (SheetGeometry.SegmentIntersectsBox(curve, textBoxes[i]))
                    score += TextOverCurveCost;
            }
        }

        return score;
    }
}
