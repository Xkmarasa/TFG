using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>PLAN_VISTAS_MINIMAS (90ª): la decisión de vistas mínimas para fabricación.</summary>
internal static class MinimalViewPlannerTests
{
    public static void Run()
    {
        UnaSolaVistaBasta();
        CrecerCuandoFaltaInformacion();
        RepartoEnVarias();
        Console.WriteLine("Pruebas del planner de vistas mínimas (E9): OK");
    }

    private static ViewUsage V(string name, int count, bool iso = false) => new(name, iso, count);

    private static void UnaSolaVistaBasta()
    {
        var d = MinimalViewPlanner.Decide(
            new[] { V("Frontal", 12), V("Lateral", 0), V("Superior", 0), V("Trasera", 0), V("ISO", 0, iso: true) },
            dimensionsWithoutView: 0);

        if (!d.SingleViewSufficient || d.OrthoViewsToKeep.Count != 1 || d.OrthoViewsToKeep[0] != "Frontal")
            throw new Exception($"Con todo en la Frontal debía bastar esa vista + iso: {d.Reason}");
        if (d.NextViewToGrow != null)
            throw new Exception("Sin cotas pendientes no hay que crecer.");
        if (d.OrthoViewsToKeep.Any(v => v.Contains("ISO", StringComparison.OrdinalIgnoreCase)))
            throw new Exception("La iso no participa en la decisión (se mantiene siempre aparte).");
    }

    private static void CrecerCuandoFaltaInformacion()
    {
        // Solo existe la Frontal y quedan cotas sin poder expresarse → crecer con la Lateral.
        var d = MinimalViewPlanner.Decide(
            new[] { V("Frontal", 9), V("ISO", 0, iso: true) },
            dimensionsWithoutView: 3);

        if (d.SingleViewSufficient)
            throw new Exception("Con cotas sin vista no puede bastar una sola.");
        if (d.NextViewToGrow != "Lateral")
            throw new Exception($"La siguiente del orden de crecimiento debía ser Lateral: {d.NextViewToGrow}");

        // Ejes de envolvente sin cubrir también disparan crecimiento aunque no haya cotas sueltas.
        var d2 = MinimalViewPlanner.Decide(
            new[] { V("Frontal", 9), V("Lateral", 2), V("ISO", 0, iso: true) },
            dimensionsWithoutView: 0, uncoveredAxes: new[] { "Z" });
        if (d2.NextViewToGrow != "Superior")
            throw new Exception($"Con eje sin cubrir debía crecer con Superior: {d2.NextViewToGrow}");
    }

    private static void RepartoEnVarias()
    {
        var d = MinimalViewPlanner.Decide(
            new[] { V("Frontal", 7), V("Superior", 4), V("Lateral", 0), V("ISO", 0, iso: true) },
            dimensionsWithoutView: 0);

        if (d.SingleViewSufficient)
            throw new Exception("Con cotas en dos vistas no basta una.");
        if (d.OrthoViewsToKeep.Count != 2 || d.OrthoViewsToKeep[0] != "Frontal" || d.OrthoViewsToKeep[1] != "Superior")
            throw new Exception($"Debía quedarse con Frontal y Superior (las usadas): {string.Join(",", d.OrthoViewsToKeep)}");
        if (d.NextViewToGrow != null)
            throw new Exception("Sin necesidad pendiente no se crece aunque haya vistas vacías.");

        // Pieza sin cotas: la principal se queda como mínimo (un plano sin vistas no existe).
        var d3 = MinimalViewPlanner.Decide(
            new[] { V("Lateral", 0), V("Frontal", 0), V("ISO", 0, iso: true) }, 0);
        if (d3.OrthoViewsToKeep.Count != 1 || d3.OrthoViewsToKeep[0] != "Frontal")
            throw new Exception("Sin cotas debía conservarse la principal (orden de crecimiento).");
    }
}
