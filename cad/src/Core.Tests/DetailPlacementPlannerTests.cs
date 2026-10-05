using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del **DetailPlacementPlanner** (P1 de PLAN_DETALLE_DELINEANTE, 98ª): el DÓNDE del
/// detalle como PREFERENCIA respecto al origen — nunca una restricción. Los casos fijan el
/// contrato: cercanía gana, la alineación H/V bonifica, el desempate conserva el orden
/// histórico del llamador y la lista vacía devuelve −1 (la vía de escape del buscador).
/// </summary>
internal static class DetailPlacementPlannerTests
{
    public static void Run()
    {
        // ── Caso 1: gana la candidata más CERCANA al origen, no la primera de la lista.
        var candidatas = new (double X, double Y)[] { (50.0, 25.0), (12.0, 8.0), (50.0, 3.0) };
        var best = DetailPlacementPlanner.PickBest(candidatas, sourceX: 10.0, sourceY: 6.0);
        if (best != 1)
            throw new System.Exception($"Debe ganar la cercana al origen (índice 1), no {best}.");

        // ── Caso 2: la ALINEACIÓN bonifica — a distancias comparables, gana la alineada H/V
        // con el origen (referencia recta) frente a la diagonal.
        var mix = new (double X, double Y)[] { (18.0, 14.0), (21.0, 10.0) };
        // distancia 0: √(64+16)≈8,9 (diagonal) · 1: 11 (alineada en Y, bonificada 11−6=5).
        var alineada = DetailPlacementPlanner.PickBest(mix, sourceX: 10.0, sourceY: 10.0);
        if (alineada != 1)
            throw new System.Exception("A distancias comparables debe ganar la candidata alineada H/V.");

        // ── Caso 3: EMPATE exacto ⇒ conserva el orden histórico (menor índice) — así el flag ON
        // sin diferencia de coste reproduce la preferencia de siempre.
        var empate = new (double X, double Y)[] { (20.0, 10.0), (20.0, 10.0) };
        if (DetailPlacementPlanner.PickBest(empate, 10.0, 10.0) != 0)
            throw new System.Exception("En empate debe ganar el índice menor (orden histórico).");

        // ── Caso 4: sin candidatas libres ⇒ −1 (la vía de escape: el buscador sigue con sus
        // reintentos/renuncias de siempre; el planner jamás inventa una posición).
        if (DetailPlacementPlanner.PickBest(System.Array.Empty<(double, double)>(), 0, 0) != -1)
            throw new System.Exception("Sin candidatas debe devolver -1, nunca inventar posición.");

        System.Console.WriteLine("Pruebas del DetailPlacementPlanner (P1 detalle, 98ª): OK");
    }
}
