namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Uso real de una vista tras asignar cotas: cuántas se quedaron en ella.</summary>
public sealed record ViewUsage(string Name, bool IsIso, int AssignedDimensionCount);

/// <summary>
/// Decisión de vistas mínimas: qué ortogonales hacen falta DE VERDAD, si el plano cabe en una
/// sola (esa + isométrica) y, si falta información, cuál es la SIGUIENTE vista a añadir.
/// </summary>
public sealed record MinimalViewDecision(
    IReadOnlyList<string> OrthoViewsToKeep,
    bool SingleViewSufficient,
    string? NextViewToGrow,
    string Reason);

/// <summary>
/// PLANNER DE VISTAS MÍNIMAS (petición del usuario, 90ª — PLAN_VISTAS_MINIMAS.md): el plano de
/// FABRICACIÓN debe empezar con menos vistas y CRECER según necesidad, no plantar la rejilla de
/// 4+iso de entrada. Este motor es la DECISIÓN pura (testeable sin Inventor): dado el uso real
/// de cada vista (cotas asignadas tras el pipeline), las cotas que quedaron SIN vista y los ejes
/// de la envolvente sin cubrir, responde qué ortogonales se necesitan, si basta UNA (+iso,
/// que se conserva SIEMPRE como ayuda de lectura) y cuál añadir si falta información.
/// La dirección coincide con el estilo minado del delineante (política nº-vistas; patrones de
/// plan de --casos). El CABLEADO en la escalada (arrancar reducido y crecer) es E9 — gated a su
/// corrida propia; este motor no tiene consumidores en generación todavía.
/// </summary>
public static class MinimalViewPlanner
{
    /// <summary>Orden de crecimiento (la principal primero; el mismo orden de la rejilla).</summary>
    public static readonly IReadOnlyList<string> GrowthOrder =
        new[] { "Frontal", "Lateral", "Superior", "Trasera" };

    /// <param name="views">Vistas presentes con su uso (la iso se ignora para decidir: nunca se
    /// acota en ella y se mantiene siempre).</param>
    /// <param name="dimensionsWithoutView">Cotas del modelo que NINGUNA vista presente pudo
    /// expresar (señal de que falta una orientación).</param>
    /// <param name="uncoveredAxes">Ejes de la envolvente sin cota posible en las vistas
    /// presentes (señal de cobertura del ContourDimensionPlanner); null = sin señal.</param>
    public static MinimalViewDecision Decide(
        IReadOnlyList<ViewUsage> views,
        int dimensionsWithoutView,
        IReadOnlyList<string>? uncoveredAxes = null)
    {
        var orthos = views.Where(v => !v.IsIso).ToList();
        var used = orthos.Where(v => v.AssignedDimensionCount > 0)
                         .OrderByDescending(v => v.AssignedDimensionCount)
                         .ThenBy(v => v.Name, StringComparer.OrdinalIgnoreCase)
                         .Select(v => v.Name)
                         .ToList();

        // Sin ninguna cota asignada aún (o pieza sin cotas): la principal se queda como mínimo —
        // un plano sin vistas no existe.
        if (used.Count == 0 && orthos.Count > 0)
            used.Add(orthos.OrderBy(v => GrowthRank(v.Name)).First().Name);

        var needsMore = dimensionsWithoutView > 0 || (uncoveredAxes?.Count ?? 0) > 0;
        string? next = null;
        if (needsMore)
            next = GrowthOrder.FirstOrDefault(g =>
                !views.Any(v => Matches(v.Name, g)));

        var single = used.Count == 1 && !needsMore;
        var reason = single
            ? $"todas las cotas caben en '{used[0]}' → esa vista + isométrica"
            : needsMore
                ? $"faltan por expresar {dimensionsWithoutView} cota(s)" +
                  ((uncoveredAxes?.Count ?? 0) > 0 ? $" y {uncoveredAxes!.Count} eje(s) de envolvente" : "") +
                  (next != null ? $" → crecer con '{next}'" : " → sin vista estándar restante")
                : $"las cotas se reparten en {used.Count} vista(s): {string.Join(", ", used)}";

        return new MinimalViewDecision(used, single, next, reason);
    }

    private static int GrowthRank(string name)
    {
        for (var i = 0; i < GrowthOrder.Count; i++)
            if (Matches(name, GrowthOrder[i])) return i;
        return GrowthOrder.Count;
    }

    private static bool Matches(string viewName, string standard) =>
        viewName.Contains(standard, StringComparison.OrdinalIgnoreCase);
}
