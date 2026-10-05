using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas del CompositionPlan (100.5.1-100.5.2, 16ª entrega): el modelo de la
/// composición decidida ANTES del layout. Los casos que definen la frontera: la complementación
/// se permite y se registra; la mutación de un Required produce conflicto declarado — jamás
/// silencio; la dominancia (P100) se expresa sin coordenadas; el modelo es inmutable.</summary>
internal static class CompositionPlanTests
{
    public static void Run()
    {
        // ── Caso 1 (100.5.2) — alimentación desde el árbitro, con EL caso real de Soportación:
        // Receta recorta a Frontal+Lateral, taladros exigen Superior, Resolve la conserva
        // añadiendo. El plan resultante lleva la decisión, la traza y CERO conflicto (la
        // resolución explícita ES la alternativa legítima al conflicto).
        var planned = new[] { "Frontal", "Lateral", "Superior", "Trasera" };
        var receta = new[] { "Frontal", "Lateral" };
        var views = ViewPlanner.Plan(new[] { "Frontal", "Lateral" }, "Superior", "taladros redondos en Superior");
        var resolution = ViewPlanner.Resolve(planned, receta, "Superior");
        var plan = CompositionPlan.FromResolution(views, resolution);
        if (plan.SecondaryViews.Count != 3 || !plan.SecondaryViews.Contains("Superior") ||
            plan.AuthorityConflict || plan.AuthorityTrace.Count == 0)
            throw new System.Exception($"FromResolution debe llevar la decisión del árbitro sin conflicto: {plan.Summary()}");

        // ── Caso 2 — COMPLEMENTACIÓN permitida: la Receta añade un Preferred que nadie decidió.
        var conAnadida = plan.WithAdded("Receta", "Trasera", ViewRequirementLevel.Preferred, "estadística del delineante");
        if (conAnadida.AuthorityConflict || !conAnadida.SecondaryViews.Contains("Trasera") ||
            !conAnadida.AuthorityTrace.Any(t => t.Contains("complementación")))
            throw new System.Exception("Añadir un Preferred es complementación: permitida y registrada, sin conflicto.");

        // ── Caso 3 — LA FRONTERA: suprimir un Required produce AuthorityConflict=true y la
        // contradicción queda en la traza. El caso C de la 100.2 como contrato de tipo.
        var mutado = plan.WithSuppressed("Receta", "Superior", "recorte estadístico");
        if (!mutado.AuthorityConflict || !mutado.SuppressedViews.Contains("Superior") ||
            mutado.SecondaryViews.Contains("Superior") ||
            !mutado.AuthorityTrace.Any(t => t.Contains("CONTRADICE")))
            throw new System.Exception($"Suprimir un Required DEBE declarar el conflicto: {mutado.Summary()}");

        // ── Caso 4 — suprimir una NO-required se representa sin conflicto (la poda de una vista
        // muda es legítima mientras nadie la haya exigido).
        var podada = plan.WithSuppressed("PodaTardia", "Frontal", "0 cotas");
        if (podada.AuthorityConflict || !podada.SuppressedViews.Contains("Frontal"))
            throw new System.Exception("Suprimir una vista no exigida no es conflicto de autoridad.");

        // ── Caso 5 — P100: la dominancia es COMPOSICIÓN, no coordenadas. Primary=Superior
        // (la vista redonda), las demás subordinadas, la iso auxiliar. Sin una sola posición.
        // Y con PROPÓSITO (17ª entrega): cada vista dice PARA QUÉ está — el paso de
        // «Top, Front, Right…» a «esta vista existe porque necesito representar X».
        var p100 = plan
            .WithPrimary("Superior", "la vista redonda manda (revisión humana de P100)")
            .WithAuxiliary("Isometrica", "ayuda de lectura")
            .WithPurpose("Superior", CompositionPurposes.DefineHoles)
            .WithPurpose("Frontal", CompositionPurposes.DefineForm)
            .WithPurpose("Lateral", CompositionPurposes.DefineThickness)
            .WithPurpose("Isometrica", CompositionPurposes.VisualReference);
        if (p100.PrimaryView != "Superior" || p100.SecondaryViews.Contains("Superior") ||
            !p100.AuxiliaryViews.Contains("Isometrica") || p100.AuthorityConflict)
            throw new System.Exception($"La dominancia de P100 debe expresarse sin contaminar layout: {p100.Summary()}");
        if (p100.Purposes.Count != 4 ||
            !p100.Purposes.Any(x => x.View == "Superior" && x.Purpose == "define_holes") ||
            !p100.Summary().Contains("define_holes"))
            throw new System.Exception($"Cada vista debe poder declarar su propósito: {p100.Summary()}");

        // ── Caso 5-ter — un propósito sobre vista NO compuesta es un dogma: se declara, no se añade.
        var dogma = plan.WithPurpose("Auxiliar45", CompositionPurposes.DefineForm);
        if (dogma.Purposes.Count != 0 || !dogma.AuthorityTrace.Any(t => t.Contains("NO compuesta")))
            throw new System.Exception("Un propósito sin vista se declara en la traza, jamás se añade.");

        // ── Caso 5-bis — promover una vista NO compuesta se declara, no se inventa.
        var inventada = plan.WithPrimary("Auxiliar45", "no existe");
        if (!inventada.AuthorityConflict || inventada.PrimaryView != null)
            throw new System.Exception("Primary fuera de la composición se declara como conflicto.");

        // ── Caso 6 — INMUTABILIDAD (semilla del 100.5.4): ninguna operación toca el plan origen.
        if (plan.SecondaryViews.Count != 3 || plan.SuppressedViews.Count != 0 ||
            plan.PrimaryView != null || plan.AuthorityConflict)
            throw new System.Exception("El plan original debe quedar intacto tras cualquier With*.");

        // ── Caso 7 — sin señales no se afirma nada.
        if (CompositionPlan.Empty.Summary().Contains("YES"))
            throw new System.Exception("El plan vacío no declara conflicto.");

        // ── Caso 8 — el Required insatisfacible del árbitro se DECLARA en la traza del plan.
        var oblicuo = CompositionPlan.FromResolution(views, ViewPlanner.Resolve(planned, receta, "Auxiliar45"));
        if (!oblicuo.AuthorityTrace.Any(t => t.Contains("UNSATISFIABLE")))
            throw new System.Exception("Un Required insatisfacible se declara en la traza.");

        System.Console.WriteLine("Pruebas del CompositionPlan (modelo 100.5.1 + alimentación 100.5.2): OK");
    }
}
