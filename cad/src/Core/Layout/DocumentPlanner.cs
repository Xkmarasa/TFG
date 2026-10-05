using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Layout;

/// <summary>
/// PLAN DOCUMENTAL de un plano (plan_evolucion2, FASE 1 — v1): la fotografía consolidada de
/// las decisiones de composición que hoy viven repartidas entre el perfil, el builder y la
/// escalada — qué vistas, si hay isométrica, secciones y su presupuesto, detalles y el suyo,
/// y qué zonas de la hoja quedan reservadas (banda de información, BOM). En la v1 el plan se
/// CONSOLIDA y se registra (una línea "[Plan documental]" por plano — también semilla de la
/// explicabilidad de v3/v4); los ejecutores siguen leyendo el perfil directamente. El siguiente
/// peldaño es que lo consuman DE AQUÍ, y que las reservas de notas/BOM se decidan en el plan
/// (F6) antes de tocar el layout.
/// </summary>
public sealed record DocumentPlan(
    PlaneDocumentKind Kind,
    string ProfileName,
    bool IncludeIsometric,
    IReadOnlyList<string>? AllowedViewNames,
    bool AllowDetailViews,
    bool EnableSections,
    int MaxSections,
    bool SectionsRequireOcclusion,
    bool MigrateDenseClusters,
    int MaxDetailViews,
    bool AggressiveMigration,
    bool ReserveInfoTable,
    bool ReserveBom,
    string Reason,
    IReadOnlyList<DocumentationRecommendation>? Recommendations = null,
    ProfileDetailConfig? DetailConfig = null)
{
    /// <summary>Vacía si el llamador todavía no clasificó cotas cuando se construyó el plan (el
    /// caso de <see cref="Plan"/>: la composición se decide ANTES de que existan las cotas — ver
    /// <see cref="WithRecommendations"/>) — nunca null (skill coding-standards).</summary>
    public IReadOnlyList<DocumentationRecommendation> Recommendations { get; init; } = Recommendations ?? Array.Empty<DocumentationRecommendation>();

    /// <summary>Política COMPLETA de detalles del plano (pla_sematica.md v3 Fase 5, 64ª): el
    /// objeto de configuración que el generador de detalles debe OBEDECER — umbrales de densidad,
    /// mínimo de cotas por clúster, tope de vistas, migración agresiva. Antes de la Fase 5 la
    /// capa de layout leía esto directamente de <c>IPlaneProfile.Details</c> (el Layout DECIDÍA);
    /// ahora el plan lo TRANSPORTA y el layout lo ejecuta. Se rellena desde el perfil en
    /// <see cref="DocumentPlanner.Plan"/> — por construcción, mismos valores que antes.</summary>
    public ProfileDetailConfig DetailConfig { get; init; } = DetailConfig ?? ProfileDetailConfig.Default;

    /// <summary>Segunda pasada del plan (pla_sematica.md v3 Fase 4, 63ª): enriquece un
    /// <see cref="DocumentPlan"/> YA CONSTRUIDO con las recomendaciones documentales que solo se
    /// conocen una vez clasificadas las cotas del plano (<c>DocumentationSemanticEngine</c>). No
    /// reordena cuándo se decide la COMPOSICIÓN (vistas/secciones/detalles siguen viniendo del
    /// perfil, antes de clasificar) — solo AÑADE información al mismo objeto plan, sin tocar
    /// ningún campo que un ejecutor ya lea. Dos pasadas, no una reescritura del pipeline.</summary>
    public DocumentPlan WithRecommendations(IReadOnlyList<DocumentationRecommendation> recommendations) =>
        this with { Recommendations = recommendations };

    /// <summary>Estrategia PROFESIONAL de acotación del plano (F1a, 86ª-ter): datums + esquema
    /// baseline/cadena (siguientes.txt). El plan la TRANSPORTA (mismo patrón que
    /// <see cref="DetailConfig"/>) para que ejecutores y auditor la lean de un solo sitio; null =
    /// aún no compuesta (se adjunta con <see cref="WithStrategy"/> cuando la señal 3D y la
    /// intención ya existen).</summary>
    public Dimensioning.DimensioningStrategy? Strategy { get; init; }

    public DocumentPlan WithStrategy(Dimensioning.DimensioningStrategy strategy) =>
        this with { Strategy = strategy };
}

public static class DocumentPlanner
{
    /// <summary>Consolida el plan documental desde el perfil elegido. Puro: mismo perfil y
    /// contexto → mismo plan.</summary>
    public static DocumentPlan Plan(PlaneDocumentKind kind, IPlaneProfile profile, bool reserveInfoTable)
    {
        return new DocumentPlan(
            kind, profile.Name,
            profile.Views.IncludeIsometric, profile.Views.AllowedViewNames, profile.Views.AllowDetailViews,
            profile.Sections.EnableSections, profile.Sections.MaxSections, profile.Sections.RequireOcclusionSignal,
            profile.Details.MigrateDenseClusters, profile.Details.MaxDetailViews, profile.Details.AggressiveMigration,
            reserveInfoTable,
            profile.Balloons.Balloons || profile.Balloons.PartsList,
            $"perfil {profile.Name} seleccionado para {kind}",
            Recommendations: null,
            DetailConfig: profile.Details);
    }

    /// <summary>Línea legible del plan para el log de la corrida (no coincide con ningún patrón
    /// clave del comparador de corridas — añadirla no rompe la equivalencia IDENTICAS).</summary>
    public static string Describe(DocumentPlan p)
    {
        var vistas = p.AllowedViewNames == null ? "estándar" : string.Join("/", p.AllowedViewNames);
        var secciones = p.EnableSections
            ? FormattableString.Invariant($"≤{p.MaxSections}{(p.SectionsRequireOcclusion ? " (con señal de oclusión)" : "")}")
            : "no";
        var detalles = p.MigrateDenseClusters
            ? FormattableString.Invariant($"≤{p.MaxDetailViews}{(p.AggressiveMigration ? " agresivos" : "")}")
            : "no";
        var reservas = (p.ReserveInfoTable, p.ReserveBom) switch
        {
            (true, true) => "banda+BOM",
            (true, false) => "banda",
            (false, true) => "BOM",
            _ => "ninguna",
        };
        var recomendaciones = p.Recommendations.Count == 0
            ? ""
            : $" · recomendaciones {p.Recommendations.Count} ({string.Join(", ", p.Recommendations.Select(r => r.Action).Distinct())})";
        return $"[Plan documental] {p.Kind} · perfil {p.ProfileName} · vistas {vistas}" +
               $"{(p.IncludeIsometric ? "+iso" : "")} · secciones {secciones} · detalles {detalles} · reservas {reservas}" +
               $"{recomendaciones}.";
    }
}
