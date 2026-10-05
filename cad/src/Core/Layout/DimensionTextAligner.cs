namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Segunda pasada de PRESENTACIÓN tras el optimizador (mejora nº4 de la 24ª tanda, 2026-07-09):
/// el ojo lee mucho mejor una acotación cuando los textos forman líneas visuales. Recibe las
/// cajas FINALES (posición original + desplazamiento decidido por el optimizador) y devuelve un
/// ajuste fino (dx, dy) por caja que:
///
///   · alinea a una Y común los textos cuyos centros ya están CASI a la misma altura (filas),
///   · alinea a una X común los que ya están casi en la misma vertical (columnas),
///
/// sin crear solapes nuevos ni sacar ninguna caja del borde útil — cualquier miembro cuyo ajuste
/// violaría eso se queda quieto. Los ajustes son siempre menores que la tolerancia de snap
/// (fracción de la altura del texto), así que no pueden deshacer el trabajo del optimizador ni
/// el escalonado/abanicado previos. Aritmética pura sin COM; el llamador COMPONE estos ajustes
/// con los desplazamientos del optimizador y aplica todo con UNA única escritura nativa por cota
/// (restricción crítica de ráfagas, CONTEXTO_PROYECTO.md §5).
/// </summary>
public static class DimensionTextAligner
{
    /// <param name="boxes">Cajas de texto en su posición FINAL (tras el optimizador).</param>
    /// <param name="sheetInner">Borde útil de la hoja: ninguna caja ajustada puede salirse.</param>
    /// <param name="snapTolerance">Distancia máxima entre centros para considerarlos "casi
    /// alineados" (y, por tanto, ajuste máximo aplicable). Debe ser menor que el paso entre
    /// filas del escalonado para no fusionar filas distintas.</param>
    /// <param name="gap">Separación mínima entre cajas: un ajuste que acerque dos cajas por
    /// debajo de esto (sin que ya lo estuvieran) se descarta.</param>
    /// <returns>Ajuste (dx, dy) por caja, en el mismo orden de entrada. (0,0) = no tocar.</returns>
    public static (double Dx, double Dy)[] Align(
        IReadOnlyList<LayoutBox> boxes, LayoutBox sheetInner, double snapTolerance, double gap)
    {
        var n = boxes.Count;
        var adjust = new (double Dx, double Dy)[n];
        if (n < 2 || snapTolerance <= 0) return adjust;

        // Estado actual de cada caja (se actualiza al aceptar cada ajuste — las comprobaciones
        // de solape siempre son contra la disposición vigente, no contra la de partida).
        var current = new LayoutBox[n];
        for (var i = 0; i < n; i++) current[i] = boxes[i];

        // Solapes preexistentes: si dos cajas ya se tocaban al llegar aquí (conflicto que el
        // optimizador no pudo resolver), volver a tocarse no es un solape NUEVO.
        var preOverlap = new bool[n, n];
        for (var i = 0; i < n; i++)
        for (var j = i + 1; j < n; j++)
            preOverlap[i, j] = preOverlap[j, i] = current[i].IntersectsInflated(current[j], gap);

        SnapAxis(current, adjust, preOverlap, sheetInner, snapTolerance, gap, vertical: true);
        SnapAxis(current, adjust, preOverlap, sheetInner, snapTolerance, gap, vertical: false);

        return adjust;
    }

    /// <summary>Número de cajas con ajuste no nulo — para el log del llamador.</summary>
    public static int CountAdjusted((double Dx, double Dy)[] adjustments) =>
        adjustments.Count(a => Math.Abs(a.Dx) > 1e-9 || Math.Abs(a.Dy) > 1e-9);

    // Agrupa por proximidad del centro en el eje elegido (greedy determinista sobre los índices
    // ordenados por esa coordenada) y ajusta cada grupo a su media. vertical=true alinea alturas
    // (filas); vertical=false alinea verticales (columnas).
    private static void SnapAxis(
        LayoutBox[] current, (double Dx, double Dy)[] adjust, bool[,] preOverlap,
        LayoutBox sheetInner, double snapTolerance, double gap, bool vertical)
    {
        var n = current.Length;
        double CenterOf(in LayoutBox b) => vertical ? (b.MinY + b.MaxY) / 2.0 : (b.MinX + b.MaxX) / 2.0;

        var order = Enumerable.Range(0, n).OrderBy(i => CenterOf(current[i])).ToList();

        var g = 0;
        while (g < order.Count)
        {
            // Grupo: índices consecutivos (en el orden del eje) cuyos centros caben todos en una
            // banda de ±snapTolerance alrededor de la media acumulada del grupo.
            var group = new List<int> { order[g] };
            var sum = CenterOf(current[order[g]]);
            var h = g + 1;
            while (h < order.Count)
            {
                var mean = sum / group.Count;
                var c = CenterOf(current[order[h]]);
                if (Math.Abs(c - mean) > snapTolerance) break;
                group.Add(order[h]);
                sum += c;
                h++;
            }
            g = h;

            if (group.Count < 2) continue;

            var target = sum / group.Count;
            foreach (var i in group)
            {
                var delta = target - CenterOf(current[i]);
                if (Math.Abs(delta) < 1e-6 || Math.Abs(delta) > snapTolerance) continue;

                var moved = vertical ? current[i].Translate(0, delta) : current[i].Translate(delta, 0);

                if (!moved.ContainedIn(sheetInner)) continue;

                // El ajuste no puede crear un solape que no existiera ya.
                var createsOverlap = false;
                for (var j = 0; j < n && !createsOverlap; j++)
                {
                    if (j == i || preOverlap[i, j]) continue;
                    createsOverlap = moved.IntersectsInflated(current[j], gap);
                }
                if (createsOverlap) continue;

                current[i] = moved;
                adjust[i] = vertical
                    ? (adjust[i].Dx, adjust[i].Dy + delta)
                    : (adjust[i].Dx + delta, adjust[i].Dy);
            }
        }
    }
}
