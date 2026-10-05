using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la regla del TALADRO REDONDO dentro de <see cref="DimensionViewAssignmentPlanner"/>
/// (98ª, plan de separación §8/fase B.4): la regla se movió de la capa Inventor al planner de
/// Core — la candidata donde el taladro se ve redondo GANA a cualquier puntuación, y sin señal
/// de taladro la puntuación decide EXACTAMENTE igual que antes (equivalencia del refactor).
/// </summary>
internal static class ViewAssignmentHoleRuleTests
{
    public static void Run()
    {
        // ── Caso 1: la redonda gana aunque su puntuación sea la peor (más cargada, peor escala).
        var conTaladro = new[]
        {
            new ViewAssignmentCandidate("Frontal", Scale: 1.0, ExistingDimensions: 0, PriorityIndex: 0),
            new ViewAssignmentCandidate("Superior", Scale: 0.5, ExistingDimensions: 9, PriorityIndex: 2,
                MatchesHoleView: true),
        };
        if (DimensionViewAssignmentPlanner.PickBest(conTaladro) != 1)
            throw new System.Exception("La vista donde el taladro se ve redondo debe ganar a la puntuación.");

        // ── Caso 2: con dos redondas gana la PRIMERA (misma semántica que el FirstOrDefault
        // que la regla tenía en la capa Inventor — el refactor no cambia el desempate).
        var dosRedondas = new[]
        {
            new ViewAssignmentCandidate("Frontal", 1.0, 3, 0, MatchesHoleView: true),
            new ViewAssignmentCandidate("Lateral", 1.0, 0, 1, MatchesHoleView: true),
        };
        if (DimensionViewAssignmentPlanner.PickBest(dosRedondas) != 0)
            throw new System.Exception("Con dos vistas redondas debe ganar la primera (equivalencia).");

        // ── Caso 3: sin señal de taladro, la puntuación decide igual que siempre (la menos
        // cargada con todo lo demás igual) — el campo nuevo con default false es inerte.
        var sinTaladro = new[]
        {
            new ViewAssignmentCandidate("Frontal", 1.0, 5, 0),
            new ViewAssignmentCandidate("Lateral", 1.0, 1, 1),
        };
        if (DimensionViewAssignmentPlanner.PickBest(sinTaladro) != 1)
            throw new System.Exception("Sin taladro debe decidir la puntuación (menos cargada).");

        System.Console.WriteLine("Pruebas de la regla del taladro en el planner de asignación (98ª): OK");
    }
}
