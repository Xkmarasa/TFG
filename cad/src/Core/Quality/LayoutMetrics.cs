using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Quality;

/// <summary>
/// Calculadoras PURAS de las métricas de PRESENTACIÓN de un plano (punto nº12 del plan de
/// evolución): observaciones legibles que enriquecen el informe de calidad para comparar versiones
/// del algoritmo — <b>nunca penalizaciones</b>. No forman parte del score: son estadísticas, no
/// incidencias (la <c>densidad</c> ya la volcaba <c>AnnotationDensity</c>; aquí se cubren los
/// huecos: longitud de leaders y alineación tipográfica). La capa Inventor extrae la geometría real
/// ya dibujada (longitudes ancla→texto de las <c>LeaderShape</c>, cajas de texto finales) y llama
/// aquí; toda la aritmética vive en Core con tests, sin ninguna dependencia COM.
/// </summary>
public static class LayoutMetrics
{
    /// <summary>Recuento y longitud (media y máxima, en cm) de los leaders del plano — la longitud
    /// de un leader es la distancia ancla→texto de cada radio/⌀ con leader. Las longitudes ≤0 (sin
    /// leader real) se ignoran. Con lista vacía → (0, 0, 0).</summary>
    public readonly record struct LeaderStats(int Count, double AverageLengthCm, double MaxLengthCm);

    /// <param name="leaderLengthsCm">Longitudes ancla→texto (cm) de las cotas con leader.</param>
    public static LeaderStats Leaders(IReadOnlyList<double> leaderLengthsCm)
    {
        var count = 0;
        var total = 0.0;
        var max = 0.0;
        foreach (var len in leaderLengthsCm)
        {
            if (len <= 0) continue;
            count++;
            total += len;
            if (len > max) max = len;
        }
        return new LeaderStats(count, count > 0 ? total / count : 0.0, max);
    }

    /// <summary>
    /// Fracción [0,1] de textos ALINEADOS: los que comparten fila (centro Y) o columna (centro X)
    /// con al menos otro texto dentro de <paramref name="toleranceCm"/> — la misma noción de "casi
    /// a la misma altura/vertical" que optimiza <see cref="DimensionTextAligner"/>. Mide la calidad
    /// tipográfica del resultado: cuantos más textos formen líneas visuales (filas/columnas), más
    /// ordenado se lee el plano. Con menos de 2 textos → 1 (nada que desalinear); con tolerancia ≤0
    /// → 0.
    /// </summary>
    public static double AlignedFraction(IReadOnlyList<LayoutBox> boxes, double toleranceCm)
    {
        var n = boxes.Count;
        if (n < 2) return 1.0;
        if (toleranceCm <= 0) return 0.0;

        var aligned = new bool[n];
        for (var i = 0; i < n; i++)
        {
            var cxI = (boxes[i].MinX + boxes[i].MaxX) / 2.0;
            var cyI = (boxes[i].MinY + boxes[i].MaxY) / 2.0;
            for (var j = i + 1; j < n; j++)
            {
                if (aligned[i] && aligned[j]) continue;
                var cxJ = (boxes[j].MinX + boxes[j].MaxX) / 2.0;
                var cyJ = (boxes[j].MinY + boxes[j].MaxY) / 2.0;
                if (Math.Abs(cyI - cyJ) <= toleranceCm || Math.Abs(cxI - cxJ) <= toleranceCm)
                {
                    aligned[i] = true;
                    aligned[j] = true;
                }
            }
        }

        var count = 0;
        foreach (var a in aligned)
            if (a) count++;
        return (double)count / n;
    }
}
