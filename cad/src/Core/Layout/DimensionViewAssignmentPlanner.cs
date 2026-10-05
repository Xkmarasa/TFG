namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Hechos de UNA vista candidata a quedarse con una cota (plan_calidad.md, Fase 1):
/// escala (legibilidad), carga actual (nº de cotas ya asignadas), prioridad de oficio
/// (0 = la más importante; el orden Frontal>Lateral>Superior>Trasera del pipeline) y presión
/// visual local alrededor del anclaje si se conoce (0 = no medida).</summary>
/// <param name="MatchesHoleView">⭐ 98ª (plan de separación §8, fase B.4): la vista donde el
/// TALADRO de esta cota de Ø se ve REDONDO (regla de oficio de la 97ª). Hasta hoy esa regla vivía
/// en la capa Inventor ANTES de llamar a este planner — la decisión documental estaba partida en
/// dos sitios. Ahora es un hecho más de la candidata y la precedencia la fija el planner:
/// una candidata redonda GANA a cualquier puntuación (asignar el Ø donde se ve redondo no es un
/// factor a ponderar, es el requisito). `false` en todas = comportamiento por puntuación exacto.</param>
public sealed record ViewAssignmentCandidate(
    string ViewName, double Scale, int ExistingDimensions, int PriorityIndex,
    double LocalPressure = 0.0, bool MatchesHoleView = false);

/// <summary>
/// Decide QUÉ vista se queda cada cota cuando la misma medida es válida en varias
/// (plan_calidad.md, Fase 1 — "asignación global de información"): cada vista candidata recibe
/// una puntuación con los factores del plan y gana la de mayor score. Los factores disponibles
/// en el punto de decisión actual (deduplicación, antes del layout): VISIBILIDAD (una vista solo
/// es candidata si la cota se recuperó en ella — ya filtrado por el llamador), ESCALA (más
/// grande = más legible), CARGA (menos cotas = más sitio), IMPORTANCIA de la vista y PRESIÓN
/// visual local si el llamador la midió. La SEMÁNTICA de la cota no cambia qué vista gana (una
/// crítica y una auxiliar quieren la misma legibilidad); entra después, en el peso del
/// optimizador.
///
/// Sustituye — tras el interruptor <c>EnableGlobalViewAssignment</c>, **ACTIVO desde la 79ª tanda
/// por orden del usuario** (esta frase decía «apagado por defecto» hasta la 93ª-septies: era
/// documentación obsoleta, y un analista externo la tomó por buena y propuso «activarlo» como primer
/// paso cuando llevaba 14 tandas encendido) — al
/// criterio histórico "menos cargada, luego prioridad". Con pesos {carga, prioridad} y el resto
/// a 0 reproduce exactamente aquel orden; los pesos por defecto añaden la escala como factor.
/// Puro y determinista: empate → menor índice de prioridad → primera candidata.
/// </summary>
public static class DimensionViewAssignmentPlanner
{
    // Pesos de la puntuación (todos sobre factores normalizados a [0,1] entre las candidatas).
    // La carga manda (repartir sigue siendo el objetivo nº1, herencia medida del reparto por
    // carga de 2026-07-08); la escala premia legibilidad; la prioridad desempata con suavidad;
    // la presión local penaliza zonas ya calientes cuando el llamador la aporta.
    public const double LoadWeight = 1.0;
    public const double ScaleWeight = 0.6;
    public const double PriorityWeight = 0.3;
    public const double PressureWeight = 0.8;

    /// <summary>Índice de la candidata ganadora (0-based sobre la lista de entrada).</summary>
    public static int PickBest(IReadOnlyList<ViewAssignmentCandidate> candidates)
    {
        if (candidates.Count == 0)
            throw new ArgumentException("Sin vistas candidatas no hay asignación que decidir.");
        if (candidates.Count == 1) return 0;

        // La regla del taladro REDONDO precede a toda puntuación (98ª: movida aquí desde la capa
        // Inventor — misma semántica que el FirstOrDefault que sustituye: gana la primera).
        for (var i = 0; i < candidates.Count; i++)
            if (candidates[i].MatchesHoleView)
                return i;

        var maxScale = Math.Max(1e-9, candidates.Max(c => c.Scale));
        var maxLoad = Math.Max(1, candidates.Max(c => c.ExistingDimensions));
        var maxPriority = Math.Max(1, candidates.Max(c => c.PriorityIndex == int.MaxValue ? 0 : c.PriorityIndex));
        var maxPressure = Math.Max(1e-9, candidates.Max(c => c.LocalPressure));

        var bestIndex = 0;
        var bestScore = double.MinValue;
        for (var i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            var priority = c.PriorityIndex == int.MaxValue ? maxPriority : c.PriorityIndex;
            var score =
                ScaleWeight * (c.Scale / maxScale)
                - LoadWeight * ((double)c.ExistingDimensions / maxLoad)
                - PriorityWeight * ((double)priority / maxPriority)
                - PressureWeight * (c.LocalPressure / maxPressure);

            // Empate (mismo score): gana la de mayor importancia de oficio; a igual importancia,
            // la primera — determinista y estable con el orden de entrada.
            if (score > bestScore + 1e-9 ||
                (Math.Abs(score - bestScore) <= 1e-9 && priority < PriorityOf(candidates[bestIndex], maxPriority)))
            {
                bestScore = score;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private static int PriorityOf(ViewAssignmentCandidate c, int maxPriority) =>
        c.PriorityIndex == int.MaxValue ? maxPriority : c.PriorityIndex;
}
