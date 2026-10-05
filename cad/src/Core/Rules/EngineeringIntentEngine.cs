using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Intención documental de una pieza (plan_ev.md Fase 2, "Engineering Intent Engine"): "¿qué
/// necesita comprender el operario?". NO es un motor nuevo de conocimiento — es un AGREGADOR
/// puro que compone la señal ya disponible (<see cref="ProductSemanticEngine"/> para el objetivo
/// de fabricación, el clasificador semántico para las cotas críticas / inspección / montaje, y
/// <see cref="SemanticRelationshipEngine"/> para los grupos funcionales). Solo lleva campos con
/// SEÑAL REAL; los del plan sin señal en este sistema quedan FUERA a propósito:
/// <list type="bullet">
/// <item><c>MainFunction</c> (¿unión/soporte/guiado?) — exige reconocimiento de función de la
/// pieza, la misma laguna que <see cref="ProductSemanticEngine"/> recorta (sin feature
/// recognition).</item>
/// <item><c>HiddenInformation</c> (qué ocultar) — es una decisión de perfil/layout, no de
/// intención; gated (plan_ev Fase 6 / pla_sematica Fase 5).</item>
/// </list>
/// </summary>
public sealed record EngineeringIntent(
    ManufacturingMethod ManufacturingGoal,
    int CriticalDimensionCount,
    bool HasInspectionGoal,
    bool HasAssemblyGoal,
    int FunctionalGroupCount,
    IReadOnlyDictionary<SemanticRole, int> PriorityMap,
    // FeatureRecognition.md paso 4 (82ª): features geométricos CRÍTICOS (roscados + caras de
    // montaje) cuando hay señal 3D disponible. 0 = sin lector 3D (comportamiento previo intacto).
    int CriticalFeatureCount = 0)
{
    /// <summary>Una frase de intención documental para el informe/log — lo que el operario debe
    /// comprender, en orden de importancia. Determinista.</summary>
    public string Summary()
    {
        var goals = new List<string>();
        if (ManufacturingGoal != ManufacturingMethod.Unknown)
            goals.Add($"fabricación [{ManufacturingGoal}]");
        if (HasInspectionGoal) goals.Add("inspección (cotas toleradas)");
        if (HasAssemblyGoal) goals.Add("montaje (posición)");
        if (CriticalDimensionCount > 0) goals.Add($"{CriticalDimensionCount} cota(s) crítica(s)");
        if (FunctionalGroupCount > 0) goals.Add($"{FunctionalGroupCount} grupo(s) funcional(es) repetido(s)");
        if (CriticalFeatureCount > 0) goals.Add($"{CriticalFeatureCount} feature(s) crítico(s) (roscas/montaje)");
        return goals.Count == 0 ? "sin intención documental destacable" : string.Join("; ", goals);
    }
}

public static class EngineeringIntentEngine
{
    /// <summary>
    /// Compone la intención documental de una pieza a partir de su tipo y de las cotas que
    /// quedaron en el plano final. Puro y determinista; no conoce Inventor ni geometría de layout.
    /// </summary>
    public static EngineeringIntent Infer(
        ComponentType type,
        IReadOnlyList<DimensionMetadata> dimensions,
        PlaneContext context,
        IDimensionSemanticClassifier? classifier = null,
        // FeatureRecognition.md paso 4 (82ª): señal 3D opcional del FeatureSemanticBridge — null
        // = sin lector 3D (la intención queda exactamente como antes).
        FeatureSignal? features = null)
    {
        var c = classifier ?? DimensionSemanticClassifier.Instance;
        var infos = dimensions.Select(d => c.Classify(d, context)).ToList();

        var priorityMap = infos
            .GroupBy(i => i.Role)
            .ToDictionary(g => g.Key, g => g.Count());

        return new EngineeringIntent(
            ManufacturingGoal: ProductSemanticEngine.Describe(type).ManufacturingMethod,
            CriticalDimensionCount: infos.Count(i => i.IsCritical),
            HasInspectionGoal: infos.Any(i => i.Category == DimensionSemanticCategory.Inspection),
            HasAssemblyGoal: infos.Any(i =>
                i.Category is DimensionSemanticCategory.Assembly or DimensionSemanticCategory.Structure),
            FunctionalGroupCount: SemanticRelationshipEngine.Discover(dimensions).Count,
            PriorityMap: priorityMap,
            CriticalFeatureCount: features?.CriticalFeatureCount ?? 0);
    }
}
