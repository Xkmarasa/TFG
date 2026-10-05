using InventorDrawingAutomation.Core.Documentation;

namespace InventorDrawingAutomation.Core.Optimization;

/// <summary>Política EJECUTABLE derivada de la estrategia documental ganadora del DSO (F1a):
/// lo que el generador puede obedecer HOY con los ejecutores existentes. <c>MaxDetailViews</c>
/// null = el perfil manda (sin override).</summary>
public sealed record DocumentationExecutionPolicy(int? MaxDetailViews, string Reason)
{
    public static readonly DocumentationExecutionPolicy ProfileDefault =
        new(null, "estrategia completa: el presupuesto de detalles del perfil manda");

    public bool OverridesDetails => MaxDetailViews.HasValue;

    public string Summary() => OverridesDetails
        ? $"detalles ≤{MaxDetailViews} ({Reason})"
        : Reason;
}

/// <summary>
/// MAPPER estrategia ganadora → ejecución (F1a, 86ª-ter): traduce la variante que ganó en el
/// <see cref="DocumentationStrategyOptimizer"/> a la política que los ejecutores REALES pueden
/// obedecer hoy. Ejecutable: el PRESUPUESTO DE DETALLES de los planos de pieza del conjunto
/// (las piezas se generan DESPUÉS del despiece donde se decide la estrategia — el plan
/// documental de cada pieza lo recorta). Una estrategia sin vistas de detalle (Plan B compacto /
/// Plan C mínimo — la dirección que el mining midió en el delineante: detalles solo en el
/// 5-18 % de sus planos) → detalles a 0 en las piezas. NO ejecutable aún (gated, con motivo):
/// las SECCIONES del conjunto (el acotado del conjunto se dibuja ANTES que el despiece que
/// decide — reordenar la generación es tanda propia) y las vistas del propio despiece (A0 fija
/// de globos, sin ejecutor de vistas). Puro y determinista.
/// </summary>
public static class StrategyExecutionMapper
{
    public static DocumentationExecutionPolicy ToPolicy(OptimizationResult dso)
    {
        // Solo hay DECISIÓN de recorte si alguna candidata llevaba detalles y la ganadora los
        // descartó — un plan base sin detalles no autoriza a recortar el presupuesto del perfil.
        var someCandidateHadDetails = dso.Ranking
            .Any(r => r.Candidate.Plan.Views.Any(v => v.Kind == PlannedViewKind.Detail));
        var winnerDetails = dso.Best.Plan.Views.Count(v => v.Kind == PlannedViewKind.Detail);
        if (someCandidateHadDetails && winnerDetails == 0)
            return new DocumentationExecutionPolicy(0,
                $"la estrategia ganadora '{dso.Best.Name}' documenta sin vistas de detalle " +
                "(estilo minado del delineante) — las piezas del conjunto no migran a detalles");

        return DocumentationExecutionPolicy.ProfileDefault;
    }
}
