namespace InventorDrawingAutomation.Core.Quality;

/// <summary>
/// Recuento por eje (0=X, 1=Y, 2=Z) de los tramos de unión de un plano de estructura: cuántos se
/// esperaban y qué pasó con cada uno — la señal honesta de si el plano de montaje lleva las
/// medidas necesarias entre sus piezas. Vive en Core porque son contadores puros (sin COM): el
/// generador (StructureDrawingBuilder) los rellena y <see cref="ApplyTo"/> los convierte en
/// incidencias del informe de calidad. Antes esta señal solo existía en el log ("colocados vs
/// sin_arista") y un plano de estructura con 0 cotas de posición puntuaba 100 (caso E03, deuda
/// de QA anotada el 2026-07-06).
/// </summary>
public sealed class UnionCoverage
{
    /// <summary>Categoría de las incidencias que genera — registrada con su peso en
    /// <c>DrawingQualityAnalyzer.CategoryPenalties</c> (mismo peso que la cobertura de pieza).</summary>
    public const string Category = "cobertura-union";

    public readonly int[] Expected = new int[3];
    public readonly int[] Placed   = new int[3];
    public readonly int[] Dedup    = new int[3]; // ya cubierto por otra vista/clave — cuenta como cubierto
    public readonly int[] NoAnchor = new int[3]; // sin arista/centro ancla en NINGUNA vista candidata
    public readonly int[] NoView   = new int[3]; // ninguna vista proyecta el eje con anclas
    public readonly int[] TooShort = new int[3]; // tramo menor que el mínimo acotable — se omite adrede
    public readonly int[] Failed   = new int[3]; // la creación de la cota falló (error COM) — no existe
    // Tramo SACRIFICADO por cruces (41ª tanda, pata 3): todos sus pares de anclas cruzaban cotas
    // ya colocadas — mejor un hueco honesto (pesa ~penalización/esperados con el QA proporcional)
    // que una cota que ensucia el plano (cada cruce pesa 2 y no hay garantía de deshacerlo).
    public readonly int[] CrossingSkipped = new int[3];

    /// <summary>Tramos de este eje que faltan de verdad: ni colocados, ni cubiertos por
    /// deduplicación, ni omitidos adrede por cortos. Los sacrificados por cruce TAMBIÉN faltan
    /// (la medida no está en el plano) — solo cambia el porqué.</summary>
    public int MissingCount(int axis) => NoAnchor[axis] + NoView[axis] + Failed[axis] + CrossingSkipped[axis];

    /// <summary>Resumen legible de un eje, compartido entre el log y las estadísticas del
    /// informe — una única redacción para la misma señal.</summary>
    public string DescribeAxis(int axis) =>
        $"{Placed[axis]}/{Expected[axis]} colocadas " +
        $"(dedup:{Dedup[axis]} sin_ancla:{NoAnchor[axis]} corto:{TooShort[axis]} " +
        $"sin_vista:{NoView[axis]} error:{Failed[axis]} cruce:{CrossingSkipped[axis]})";

    /// <summary>
    /// Vuelca el recuento al informe: una incidencia POR EJE con huecos (accionable, misma
    /// agrupación que la cobertura por radio de pieza — no un aviso por tramo) y la estadística
    /// de cada eje. La incidencia lleva PESO PROPORCIONAL (QA proporcional, 40ª tanda) = fracción
    /// de tramos faltantes sobre los esperados: un eje totalmente sin acotar sigue pesando la
    /// penalización completa (el techo histórico), pero cubrir la mitad ya solo pesa la mitad —
    /// antes cubrir 5 de 6 puntuaba IGUAL que cubrir 0 de 6 y el progreso parcial era invisible
    /// (lección de la 39ª: eso convertía en net-negativa cualquier mejora que no completara ejes).
    /// No recalcula el score: la puntuación es autoridad única del analizador — el llamador debe
    /// invocar <c>DrawingQualityAnalyzer.Rescore</c> después.
    /// </summary>
    public void ApplyTo(QualityReport report)
    {
        for (var axis = 0; axis < 3; axis++)
        {
            var name = "XYZ"[axis];
            report.Statistics[$"union_eje_{char.ToLowerInvariant(name)}"] = DescribeAxis(axis);

            var missing = MissingCount(axis);
            if (missing == 0) continue;

            var weight = Expected[axis] > 0
                ? Math.Clamp((double)missing / Expected[axis], 0.0, 1.0)
                : 1.0;

            report.AddError(Category,
                $"Eje {name}: {missing} de {Expected[axis]} tramo(s) de unión sin cota " +
                $"(sin_ancla:{NoAnchor[axis]}, sin_vista:{NoView[axis]}, error:{Failed[axis]}, " +
                $"cruce:{CrossingSkipped[axis]}) — faltan medidas de montaje entre piezas.",
                weight);
        }
    }
}
