using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas de la SEMILLA del ViewPlan (99ª, paso 3): las necesidades se DECLARAN con
/// motivo, el déficit se registra (nunca se «arregla» aquí) y sin señal no se afirma nada.</summary>
internal static class ViewPlannerTests
{
    public static void Run()
    {
        // ── Caso 1: taladros → Required con motivo; composición → Preferred sin duplicar.
        var plan = ViewPlanner.Plan(new[] { "Front", "Top" }, "Top", "8/16 redondos en Top");
        if (plan.Count != 2 ||
            plan[0].Level != ViewRequirementLevel.Required || plan[0].Orientation != "Top" ||
            plan[1].Level != ViewRequirementLevel.Preferred || plan[1].Orientation != "Front")
            throw new System.Exception("Taladros=Required, composición=Preferred, sin duplicados.");

        // ── Caso 2: el DÉFICIT se declara — Required no compuesta aparece en Unmet.
        var unmet = ViewPlanner.Unmet(plan, new[] { "Front", "Right" });
        if (unmet.Count != 1 || unmet[0].Orientation != "Top")
            throw new System.Exception("Un Required sin componer debe declararse como déficit.");
        if (ViewPlanner.Unmet(plan, new[] { "Front", "Top" }).Count != 0)
            throw new System.Exception("Con el Required compuesto no hay déficit.");

        // ── Caso 3: sin señal alguna, lista vacía — no se inventa ninguna necesidad.
        if (ViewPlanner.Plan(System.Array.Empty<string>(), null, null).Count != 0)
            throw new System.Exception("Sin señales no se declara nada.");

        // ── 100.3 (ÁRBITRO) Caso 4 — EL de las 5 piezas de Soportación: la Receta recorta la
        // vista Required ⇒ el árbitro la CONSERVA AÑADIENDO (no sustituye) y la Receta sigue
        // influyendo (Trasera sigue fuera). required_preserved=YES · preferred_applied=YES.
        var planned = new[] { "Frontal", "Lateral", "Superior", "Trasera" };
        var receta = new[] { "Frontal", "Lateral" };
        var r = ViewPlanner.Resolve(planned, receta, "Superior");
        if (!r.RequiredPreserved || !r.PreferredApplied || r.ConflictsResolved != 1 ||
            r.Decision.Count != 3 || !r.Decision.Contains("Superior") || r.Decision.Contains("Trasera"))
            throw new System.Exception($"El árbitro debe conservar Required AÑADIENDO y respetar la Receta: {r.Summary()}");

        // ── Caso 5: sin conflicto (Required ya en la Preferred) — decisión = receta exacta, 0 conflictos.
        var sin = ViewPlanner.Resolve(planned, receta, "Frontal");
        if (sin.ConflictsResolved != 0 || sin.Decision.Count != 2)
            throw new System.Exception("Sin conflicto la decisión es la Preferred exacta.");

        // ── Caso 6: Required insatisfacible (eje oblicuo) — se DECLARA, jamás se inventa vista.
        var obl = ViewPlanner.Resolve(planned, receta, "Auxiliar45");
        if (obl.RequiredPreserved || obl.Decision.Count != 2)
            throw new System.Exception("Un Required sin vista estándar se declara insatisfacible.");

        // ── Caso 7: sin receta — decisión = default íntegro, preferred_applied=NO.
        var def = ViewPlanner.Resolve(planned, System.Array.Empty<string>(), null);
        if (def.Decision.Count != 4 || def.PreferredApplied)
            throw new System.Exception("Sin receta manda el default y preferred_applied=NO.");

        System.Console.WriteLine("Pruebas del ViewPlanner (semilla + árbitro 100.3): OK");
    }
}
