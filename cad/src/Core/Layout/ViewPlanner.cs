namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Nivel de necesidad de una vista en el plan (99ª, paso 3 — 4ª/5ª entrega del usuario):
/// el vocabulario Required/Preferred/Optional/Forbidden CON motivo, para que el sistema DECLARE
/// necesidades en vez de ejecutar parches.</summary>
public enum ViewRequirementLevel { Required, Preferred, Optional, Forbidden }

/// <summary>Una necesidad de vista declarada — la unidad del futuro ViewPlan. La orientación usa
/// el vocabulario canónico del lector («Front», «Top», «Right»… o eje «X-»); el motivo es
/// obligatorio: una necesidad sin porqué es un dogma (la tabla fija Frontal&gt;Lateral&gt;Superior
/// sacrificó la vista equivocada en Fijacion 80 — el humano conservaba la Lateral y prescindía de
/// la Frontal).</summary>
public sealed record ViewRequirement(string Orientation, ViewRequirementLevel Level, string Reason);

/// <summary>
/// SEMILLA del ViewPlan (99ª, paso 3): compone las necesidades de vista declaradas a partir de
/// las señales disponibles hoy — la composición vigente (receta/rejilla) como Preferred y la
/// vista donde los taladros se ven redondos como Required. **OBSERVACIONAL**: hoy nadie lo
/// consume para decidir; su salida se REGISTRA (`[ViewPlan]` en el log) para medir cuántas veces
/// la composición final viola una necesidad declarada — el dato que gobernará la re-A/B de
/// taladros como decisión de COMPOSICIÓN (no como parche de reposición, la A/B negativa de la
/// 98ª). ⚠️ Guardia de la 6ª entrega: `MatchesHoleView` NO se convierte en Required automático
/// para siempre — cuando la observación acumule casos donde el humano documenta el taladro en
/// otra vista, este planner aprenderá la excepción; hasta entonces lo declara con su motivo.
/// </summary>
public static class ViewPlanner
{
    /// <summary>Las necesidades declaradas: taladros → Required (si hay señal) · composición
    /// vigente → Preferred. Determinista; sin señal alguna, lista vacía.</summary>
    public static IReadOnlyList<ViewRequirement> Plan(
        IReadOnlyList<string> currentComposition,
        string? holeRoundOrientation,
        string? holeReason)
    {
        var reqs = new List<ViewRequirement>();
        if (!string.IsNullOrEmpty(holeRoundOrientation))
            reqs.Add(new ViewRequirement(holeRoundOrientation!, ViewRequirementLevel.Required,
                holeReason ?? "los taladros se ven redondos"));
        foreach (var v in currentComposition)
        {
            if (string.IsNullOrEmpty(v)) continue;
            if (reqs.Any(r => string.Equals(r.Orientation, v, StringComparison.OrdinalIgnoreCase)))
                continue;
            reqs.Add(new ViewRequirement(v, ViewRequirementLevel.Preferred,
                "composición vigente (receta/rejilla)"));
        }
        return reqs;
    }

    /// <summary>Necesidades Required que la composición final NO satisface — el DÉFICIT que se
    /// declara (nunca se «arregla» aquí: registrar el déficit es la vía de escape del plan).</summary>
    public static IReadOnlyList<ViewRequirement> Unmet(
        IReadOnlyList<ViewRequirement> requirements,
        IReadOnlyList<string> composedViews) =>
        requirements
            .Where(r => r.Level == ViewRequirementLevel.Required &&
                        !composedViews.Any(v => string.Equals(v, r.Orientation, StringComparison.OrdinalIgnoreCase)))
            .ToList();

    /// <summary>Una línea legible para el log `[ViewPlan]`.</summary>
    public static string Summary(IReadOnlyList<ViewRequirement> requirements) =>
        requirements.Count == 0
            ? "sin necesidades declaradas"
            : string.Join(" · ", requirements.Select(r => $"{r.Level}:{r.Orientation} ({r.Reason})"));

    /// <summary>🏛️ 100.3 (14ª entrega): la DECISIÓN de composición, explicable — qué vistas
    /// existen y POR QUÉ cada una. La jerarquía en prueba: REQUIRED > PREFERRED > DEFAULT.</summary>
    public sealed record ViewResolution(
        IReadOnlyList<string> Decision,
        IReadOnlyList<string> Reasons,
        bool RequiredPreserved,
        bool PreferredApplied,
        int ConflictsResolved)
    {
        public string Summary() =>
            $"decision={string.Join("+", Decision)} · " +
            $"reasons=[{string.Join(" · ", Reasons)}] · " +
            $"required_preserved={(RequiredPreserved ? "YES" : "NO")} · " +
            $"preferred_applied={(PreferredApplied ? "YES" : "NO")} · " +
            $"conflicts_resolved={ConflictsResolved}";
    }

    /// <summary>
    /// EL ÁRBITRO (100.3): la Receta ya no muta — INFORMA (Preferred); la geometría de taladros
    /// INFORMA (Required); esta función DECIDE una vez, con motivo. Diseño de la 14ª entrega:
    /// un Required que la Preferred recortaría se CONSERVA AÑADIÉNDOLO (no sustituyendo — la
    /// sustitución fue la A/B negativa de la 98ª: mató la Lateral que el humano usa), y la
    /// Preferred sigue influyendo (sus recortes restantes se respetan — el conocimiento
    /// profesional no se destruye, regla congelada de la 13ª). Determinista, puro, testeado.
    /// </summary>
    public static ViewResolution Resolve(
        IReadOnlyList<string> plannedDefault,
        IReadOnlyList<string> preferredByRecipe,
        string? requiredView)
    {
        var hayReceta = preferredByRecipe.Count > 0;
        var decision = new List<string>(hayReceta ? preferredByRecipe : plannedDefault);
        var reasons = decision
            .Select(v => $"{v}={(hayReceta ? "PREFERRED_RECIPE" : "DEFAULT_GRID")}")
            .ToList();

        var conflictos = 0;
        var requiredOk = true;
        if (!string.IsNullOrEmpty(requiredView))
        {
            var yaEsta = decision.Any(v => string.Equals(v, requiredView, StringComparison.OrdinalIgnoreCase));
            if (!yaEsta)
            {
                var laConociaElDefault = plannedDefault.Any(
                    v => string.Equals(v, requiredView, StringComparison.OrdinalIgnoreCase));
                if (laConociaElDefault)
                {
                    decision.Add(requiredView!);
                    reasons.Add($"{requiredView}=REQUIRED_HOLE_VIEW(conflicto con Preferred, RESUELTO: Required gana)");
                    conflictos = 1;
                }
                else
                {
                    // Required de eje oblicuo: ninguna vista estándar lo cubre — se declara, no se inventa.
                    requiredOk = false;
                    reasons.Add($"{requiredView}=REQUIRED_UNSATISFIABLE(sin vista estándar)");
                }
            }
        }

        // La Preferred SIGUE influyendo si algún recorte suyo permanece (conocimiento intacto).
        var preferredAplica = hayReceta && plannedDefault
            .Except(decision, StringComparer.OrdinalIgnoreCase).Any();

        return new ViewResolution(decision, reasons, requiredOk, preferredAplica, conflictos);
    }
}
