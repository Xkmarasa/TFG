using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Reglas de QA SEMÁNTICO (pla_sematica.md §12, Fase 7): "el QA deja de medir únicamente
/// geometría, también valida intención documental". Puro (Core, sin COM) y GATED — a propósito
/// NO está cableado en <c>DrawingQualityAnalyzer</c> todavía: añadir/quitar incidencias de un
/// plano REAL cambia el score, y el score es lo que compara el banco contra la referencia
/// (`--banco`, contrato IDENTICAS). Activarlo exige la misma disciplina que cualquier otro knob
/// de este proyecto: corrida de calibración, no una decisión de una IA sin poder ejecutar
/// Inventor. Hoy solo implementa la regla que se puede verificar con 100% de certeza sobre la
/// señal ya disponible (<see cref="DimensionSemanticInfo"/>): ninguna cota con
/// <see cref="SemanticRole.FunctionalInterface"/> debe quedar omitida. El resto de ejemplos del
/// plan ("envolvente correctamente posicionada", "patrones correctamente agrupados") exigen el
/// LAYOUT final (posiciones reales) y no se implementan aquí — pertenecen a QA en
/// <c>Inventor.Quality</c>, no a esta capa de dominio puro.
/// </summary>
public static class SemanticQualityRules
{
    public const string FunctionalHiddenCategory = "SemanticFunctionalHidden";

    /// <summary>
    /// Por CONSTRUCCIÓN del clasificador actual (<see cref="DimensionSemanticClassifier"/>) esta
    /// incidencia nunca se produce hoy: toda rama que asigna <see cref="SemanticRole.FunctionalInterface"/>
    /// deja <c>ShouldBeOmitted = false</c>. La regla queda como RED DE SEGURIDAD (si el
    /// clasificador cambia en el futuro y rompe esa garantía, esto lo detecta) y como primer
    /// ejemplo mínimo, honesto, de regla de QA semántico.
    /// </summary>
    public static IEnumerable<QualityIssue> Validate(
        IReadOnlyList<(DimensionMetadata Dimension, DimensionSemanticInfo Semantics)> dimensions)
    {
        foreach (var (dimension, semantics) in dimensions)
        {
            if (semantics.Role == SemanticRole.FunctionalInterface && semantics.ShouldBeOmitted)
                yield return new QualityIssue(QualitySeverity.Error, FunctionalHiddenCategory,
                    $"La cota '{dimension.Name}' es una interfaz funcional y no debería omitirse.");
        }
    }
}
