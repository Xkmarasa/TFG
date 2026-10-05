using InventorDrawingAutomation.Core.Features;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>Señal semántica consolidada del reconocimiento de features (FeatureRecognition.md §5):
/// lo que el motor documental puede consumir sin conocer geometría.</summary>
public sealed record FeatureSignal(
    int HoleCount,
    int ThreadedHoleCount,
    int PatternCount,
    int MountingFaceCount,
    string Summary,
    // FeatureRecognition.md §3.3 (85ª): caras de transición reconocidas. Defaults 0 = sin
    // reconocedor de transiciones (comportamiento previo intacto).
    int ChamferCount = 0,
    int FilletCount = 0,
    // evolucion.md §4 (85ª-bis): features volumétricos. Defaults 0 = sin reconocedor.
    int PocketCount = 0,
    int BossCount = 0)
{
    /// <summary>Features CRÍTICOS: los que un plano no puede permitirse no documentar —
    /// roscados (fabricación+inspección) y caras de montaje (interfaz).</summary>
    public int CriticalFeatureCount => ThreadedHoleCount + MountingFaceCount;
}

/// <summary>
/// PUENTE SEMÁNTICO del feature recognition (FeatureRecognition.md §5, paso 4 del roadmap):
/// traduce los features geométricos a (a) una <see cref="FeatureSignal"/> consolidada para
/// `EngineeringIntentEngine`/informes, y (b) recomendaciones documentales
/// (<see cref="DocumentationRecommendation"/>, mismo tipo que la semántica existente): un patrón
/// de taladros → "Agrupar patrón de taladros" (la misma intención que el delineante ejecuta con
/// una nota "N×Ø"). NO decide vistas/detalles/secciones — eso es del planner (paso 7, gated).
/// </summary>
public static class FeatureSemanticBridge
{
    public const string GroupHolePatternAction = "Agrupar patrón de taladros";

    public static FeatureSignal Summarize(
        IReadOnlyList<HoleFeature> holes,
        IReadOnlyList<PatternFeature> patterns,
        IReadOnlyList<FunctionalSurfaceFeature> surfaces,
        // FeatureRecognition.md §3.3 (85ª): chaflanes/redondeos opcionales; null = sin reconocedor.
        IReadOnlyList<TransitionFeature>? transitions = null,
        // evolucion.md §4 (85ª-bis): cajeras/resaltes opcionales; null = sin reconocedor.
        IReadOnlyList<VolumeFeature>? volumes = null)
    {
        var threaded = holes.Count(h => h.Kind == HoleKind.Threaded);
        var mounting = surfaces.Count(s => s.Kind == FunctionalSurfaceKind.MountingFace);
        var chamfers = transitions?.Count(t => t.Kind == TransitionKind.Chamfer) ?? 0;
        var fillets = transitions?.Count(t => t.Kind == TransitionKind.Fillet) ?? 0;
        var pockets = volumes?.Count(v => v.Kind == VolumeFeatureKind.Pocket) ?? 0;
        var bosses = volumes?.Count(v => v.Kind == VolumeFeatureKind.Boss) ?? 0;

        var parts = new List<string>();
        if (holes.Count > 0) parts.Add($"{holes.Count} agujero(s) ({threaded} roscado(s))");
        if (patterns.Count > 0) parts.Add($"{patterns.Count} patrón(es) de taladros");
        if (mounting > 0) parts.Add($"{mounting} cara(s) de montaje");
        var support = surfaces.Count - mounting;
        if (support > 0) parts.Add($"{support} plano(s) de apoyo");
        if (chamfers > 0) parts.Add($"{chamfers} chaflán(es)");
        if (fillets > 0) parts.Add($"{fillets} redondeo(s)");
        if (pockets > 0) parts.Add($"{pockets} cajera(s)");
        if (bosses > 0) parts.Add($"{bosses} resalte(s)");

        return new FeatureSignal(holes.Count, threaded, patterns.Count, mounting,
            parts.Count == 0 ? "sin features reconocidos" : string.Join("; ", parts),
            ChamferCount: chamfers, FilletCount: fillets,
            PocketCount: pockets, BossCount: bosses);
    }

    /// <summary>Recomendaciones documentales derivadas de los patrones (determinista, confianza
    /// 1,0 — la detección es geométrica exacta).</summary>
    public static IReadOnlyList<DocumentationRecommendation> Recommend(
        IReadOnlyList<PatternFeature> patterns) =>
        patterns.Select(p => new DocumentationRecommendation(
            GroupHolePatternAction, Confidence: 1.0,
            $"patrón {(p.Kind == PatternKind.Linear ? "lineal" : "circular")} de {p.Members.Count} " +
            $"taladros (paso {p.PitchCm:0.##} cm) — acotar como grupo, no uno a uno."))
            .ToList();
}
