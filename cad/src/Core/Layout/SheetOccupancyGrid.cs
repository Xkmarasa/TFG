namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Mapa de ocupación de la hoja (plan de evolución, punto nº4): rejilla gruesa sobre el borde
/// útil que mide cuánto ocupa cada celda (vistas, tablas, anotaciones ya colocadas) y devuelve
/// los centros de las regiones MÁS LIBRES capaces de alojar un texto — puntos candidatos a los
/// que el optimizador puede reubicar una cota en conflicto en vez de dejarla peleando por espacio
/// junto a la pieza. Puro (sin COM), determinista: combina el criterio de área de
/// <see cref="AnnotationDensity"/> con la geometría de <see cref="SheetGeometry"/>/
/// <see cref="LayoutBox"/>, como pide el plan.
///
/// Los puntos salen DISPERSOS (supresión espacial): dos celdas contiguas de una misma región
/// libre serían candidatas casi idénticas para el optimizador y no aportan; interesa cubrir
/// regiones libres DISTINTAS de la hoja.
/// </summary>
public static class SheetOccupancyGrid
{
    /// <param name="sheetInner">Borde útil de la hoja (ya reducido por el margen exterior).</param>
    /// <param name="occupied">Rectángulos ocupados: vistas, tablas y cajas de anotación vigentes.</param>
    /// <param name="cellSizeCm">Lado objetivo de cada celda de la rejilla (cm de hoja).</param>
    /// <param name="maxPoints">Máximo de puntos libres a devolver.</param>
    /// <param name="boxWidth">Ancho del texto que debe caber centrado en el punto.</param>
    /// <param name="boxHeight">Alto del texto que debe caber centrado en el punto.</param>
    /// <param name="suppressionRadiusCm">Dos puntos elegidos no pueden estar más cerca que esto
    /// (dispersión): garantiza que cubren regiones libres distintas.</param>
    /// <param name="preferNobleZones">Huecos "de oficio" (plan "delineante pro" §2.5): a IGUAL
    /// ocupación, prioriza las zonas donde un delineante coloca texto — ARRIBA de la hoja
    /// primero y a la DERECHA después (el desempate previo era abajo-izquierda, puro orden de
    /// barrido). Solo cambia el desempate y el orden de los puntos devueltos (que sesga la
    /// supresión espacial y los empates de coste del optimizador); la ocupación sigue mandando.
    /// false (default) = comportamiento previo EXACTO.</param>
    /// <returns>Centros de las regiones más libres, de más a menos abierta; a lo sumo
    /// <paramref name="maxPoints"/>, todos con el texto contenido en la hoja.</returns>
    public static List<(double X, double Y)> FindOpenPoints(
        LayoutBox sheetInner,
        IReadOnlyList<LayoutBox> occupied,
        double cellSizeCm,
        int maxPoints,
        double boxWidth,
        double boxHeight,
        double suppressionRadiusCm,
        bool preferNobleZones = false)
    {
        var result = new List<(double X, double Y)>();
        if (maxPoints <= 0 || cellSizeCm <= 0) return result;

        var width  = sheetInner.Width;
        var height = sheetInner.Height;
        if (width <= 0 || height <= 0) return result;

        var cols = Math.Max(1, (int)Math.Floor(width / cellSizeCm));
        var rows = Math.Max(1, (int)Math.Floor(height / cellSizeCm));
        var cellW = width / cols;
        var cellH = height / rows;

        // Ocupación de cada celda cuyo texto centrado cabe en la hoja: fracción de área de la
        // celda cubierta por los rectángulos ocupados (mismo criterio de área que AnnotationDensity).
        var cells = new List<(double X, double Y, double Occ)>(cols * rows);
        for (var r = 0; r < rows; r++)
        {
            for (var c = 0; c < cols; c++)
            {
                var cell = new LayoutBox(
                    sheetInner.MinX + c * cellW, sheetInner.MinX + (c + 1) * cellW,
                    sheetInner.MinY + r * cellH, sheetInner.MinY + (r + 1) * cellH);

                var cx = (cell.MinX + cell.MaxX) / 2.0;
                var cy = (cell.MinY + cell.MaxY) / 2.0;

                var textBox = new LayoutBox(cx - boxWidth / 2.0, cx + boxWidth / 2.0,
                                            cy - boxHeight / 2.0, cy + boxHeight / 2.0);
                if (!textBox.ContainedIn(sheetInner)) continue;

                var cellArea = cell.Width * cell.Height;
                var occArea = 0.0;
                foreach (var box in occupied)
                    occArea += ClippedArea(box, cell);

                var occ = cellArea > 1e-9 ? Math.Min(occArea / cellArea, 1.0) : 1.0;
                cells.Add((cx, cy, occ));
            }
        }

        // Menos ocupada primero, con supresión espacial para no devolver varias celdas de la
        // misma región libre. Desempate determinista: por defecto el orden de barrido histórico
        // (abajo-izquierda); con zonas nobles, arriba-derecha — donde el delineante pone texto.
        var ordered = (preferNobleZones
                ? cells.OrderBy(c => c.Occ).ThenByDescending(c => c.Y).ThenByDescending(c => c.X)
                : cells.OrderBy(c => c.Occ).ThenBy(c => c.Y).ThenBy(c => c.X))
            .ToList();

        var r2 = suppressionRadiusCm * suppressionRadiusCm;
        foreach (var cell in ordered)
        {
            if (result.Count >= maxPoints) break;

            var tooClose = false;
            foreach (var (px, py) in result)
            {
                var dx = px - cell.X;
                var dy = py - cell.Y;
                if (dx * dx + dy * dy < r2) { tooClose = true; break; }
            }
            if (!tooClose)
                result.Add((cell.X, cell.Y));
        }

        return result;
    }

    // Área de la intersección caja∩celda (lo que sobresale de la celda no cuenta).
    private static double ClippedArea(in LayoutBox box, in LayoutBox cell)
    {
        var w = Math.Min(box.MaxX, cell.MaxX) - Math.Max(box.MinX, cell.MinX);
        var h = Math.Min(box.MaxY, cell.MaxY) - Math.Max(box.MinY, cell.MinY);
        return w > 0 && h > 0 ? w * h : 0;
    }
}
