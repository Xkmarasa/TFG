using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Quality;

/// <summary>
/// QA FUNCIONAL v1 (evolucion.md §12, 85ª-bis): comprueba que lo que la GEOMETRÍA declara
/// importante esté DOCUMENTADO en el plano. Primera regla con las dos señales ya disponibles:
/// la pieza tiene agujeros ROSCADOS reconocidos en 3D (<see cref="FeatureSignal"/>) pero ninguna
/// cota con etiqueta de rosca sobrevivió al filtro — la designación de rosca podría faltar.
///
/// Disciplina de los avisos de oficio (71ª): categoría <c>fun-*</c> = Warning VISIBLE en el
/// informe pero NO-GATING (excluido del gating del banco igual que <c>pro-*</c>/<c>sem-*</c>) y
/// SIN penalización de score (su categoría no está en <c>CategoryPenalties</c>). Promoverla a
/// gating o darle peso exige una medida contra el delineante (mismo gate que pla_sematica F6).
/// Puro: nunca modifica nada.
/// </summary>
public static class FunctionalQualityRules
{
    public const string ThreadWithoutDimensionCategory = "fun-rosca-sin-cota";

    /// <summary>Etiqueta de rosca de las cotas (<c>DimensionClassificationEngine</c>).</summary>
    public const string ThreadDimensionTag = "rosca";

    public static IReadOnlyList<QualityIssue> Validate(
        FeatureSignal? features, IReadOnlyList<DimensionMetadata> keptDimensions)
    {
        if (features == null || features.ThreadedHoleCount == 0)
            return Array.Empty<QualityIssue>();

        var hasThreadDimension = keptDimensions.Any(d =>
            d.Tags?.Contains(ThreadDimensionTag) == true);
        if (hasThreadDimension)
            return Array.Empty<QualityIssue>();

        return new[]
        {
            new QualityIssue(QualitySeverity.Warning, ThreadWithoutDimensionCategory,
                $"la geometría 3D tiene {features.ThreadedHoleCount} agujero(s) roscado(s) y ninguna " +
                "cota de rosca quedó en el plano — revisar si falta la designación de rosca (M/G/UNC).")
        };
    }
}
