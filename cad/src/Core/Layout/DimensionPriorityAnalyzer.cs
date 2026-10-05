namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// Prioridad FUNCIONAL de cada cota (27ª tanda, propuesta nº1): decide qué cotas son críticas y
/// devuelve el peso de desplazamiento que consume el optimizador
/// (<c>Item.DisplacementWeight</c>). El optimizador no sabe "por qué" una cota pesa — este
/// analizador es la única fuente del criterio (SRP):
///  · GENERALES — lineales del orden de la envolvente (banda ≥0,7 del mayor valor lineal del
///    plano, el mismo criterio de banda que <c>IsOverallDimensioned</c>): definen la pieza;
///  · miembros de CADENA (<see cref="DimensionChainDetector"/>): mover uno rompe la continuidad;
///  · resto: peso 1 — el "material de ajuste" del delineante.
/// Pesos multiplicativos, no prohibiciones duras: una funcional puede seguir moviéndose si es
/// la única salida de un solape — solo cuesta proporcionalmente más.
/// </summary>
public static class DimensionPriorityAnalyzer
{
    public const double GeneralWeight = 3.0;
    public const double ChainWeight   = 2.0;
    public const double DefaultWeight = 1.0;

    /// <summary>Banda de "dimensión general": fracción del mayor valor lineal del plano
    /// (coherente con la banda de envolvente del generador/QA).</summary>
    public const double GeneralBandFraction = 0.7;

    /// <param name="linearValuesCm">Valor de modelo de cada cota lineal (≤0 = no lineal o sin
    /// valor legible), alineado con la lista de cotas del plano.</param>
    /// <param name="chains">Cadenas detectadas (índices sobre la misma lista).</param>
    /// <param name="semanticFloors">Suelo de peso SEMÁNTICO por cota (plan de acotado §7,
    /// alineado con la misma lista): una crítica —tolerada, funcional, envolvente— nunca pesa
    /// menos que su suelo, decida lo que decida la banda/cadena. Null = sin semántica
    /// (comportamiento previo).</param>
    public static double[] ComputeWeights(
        IReadOnlyList<double> linearValuesCm, IReadOnlyList<IReadOnlyList<int>> chains,
        IReadOnlyList<double>? semanticFloors = null)
    {
        var n = linearValuesCm.Count;
        var weights = new double[n];
        for (var i = 0; i < n; i++)
            weights[i] = Math.Max(DefaultWeight, semanticFloors is { } floors && i < floors.Count ? floors[i] : DefaultWeight);

        foreach (var chain in chains)
        {
            foreach (var idx in chain)
            {
                if (idx >= 0 && idx < n)
                    weights[idx] = Math.Max(weights[idx], ChainWeight);
            }
        }

        var maxLinear = 0.0;
        for (var i = 0; i < n; i++) maxLinear = Math.Max(maxLinear, linearValuesCm[i]);
        if (maxLinear <= 0) return weights;

        for (var i = 0; i < n; i++)
        {
            if (linearValuesCm[i] >= GeneralBandFraction * maxLinear)
                weights[i] = Math.Max(weights[i], GeneralWeight);
        }

        return weights;
    }
}
