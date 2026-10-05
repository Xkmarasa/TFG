using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Features;
using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas del DimensionPlanner (20ª-21ª): la matriz se convierte en cotas
/// PLANIFICADAS con vista y motivo, los déficits se declaran, y el criterio-contrato es
/// EJECUTABLE con vistas-permitidas-POR-EJE — el caso que lo valida todo: tras caer la
/// Frontal, la Lateral queda PROTEGIDA POR DATO (espesor de placa) y la composición mínima
/// derivada es Lateral+Superior, la del delineante humano de Fijacion 80.</summary>
internal static class DimensionPlannerTests
{
    public static void Run()
    {
        // El escenario Fijacion-80 en miniatura: PLACA no-chapa (80×50×5 → proporción 10:1),
        // taladros redondos en Superior, envolventes por eje. El Ø está (parcial), el espesor
        // y X/Z emparejan, la envolvente Y no.
        var taladro = new HoleFeature(1.2, 2.0, HoleKind.Through, Vec3.Zero, new Vec3(0, 0, 1));
        var matriz = InformationCoverageEngine.Build(
            new[] { taladro, taladro }, "Superior",
            envelopeCm: (8.0, 5.0, 0.5), thicknessMm: null,
            keptDimensionValuesCm: new[] { 1.2, 8.0, 0.5 });

        // ── Caso 0 (21ª) — la placa EXISTE como característica con sus vistas por eje.
        var placa = matriz.Rows.FirstOrDefault(r => r.Feature.StartsWith("espesor de placa"));
        if (placa == null || placa.Status != CoverageStatus.Covered ||
            placa.AllowedViews == null || !placa.AllowedViews.Contains("Lateral") ||
            placa.AllowedViews.Contains("Superior"))
            throw new System.Exception($"La placa exige vistas de su eje (Z → Frontal/Trasera/Lateral): {placa}");

        // ── Caso 1 — el plan: lo que falta se planifica (agujero-posición + envolvente Y);
        // lo cubierto queda en traza.
        var plan = DimensionPlanner.Plan(matriz, new[] { "Frontal", "Lateral", "Superior" });
        if (plan.Dimensions.Count != 2 ||
            !plan.Dimensions.Any(d => d.Information.Contains("agujero") && d.TargetView == "Superior") ||
            !plan.Dimensions.Any(d => d.Information.StartsWith("envolvente Y")))
            throw new System.Exception($"El plan genera lo que falta, donde toca: {plan.Summary()}");
        if (plan.DeficitsDeclared.Count != 0)
            throw new System.Exception("Con anfitrionas compuestas no hay déficit.");

        // ── Caso 2 — déficit de COMPOSICIÓN declarado: los taladros exigen Superior.
        var sinSuperior = DimensionPlanner.Plan(matriz, new[] { "Frontal", "Lateral" });
        if (sinSuperior.DeficitsDeclared.Count == 0 ||
            !sinSuperior.DeficitsDeclared[0].Contains("Superior"))
            throw new System.Exception("La vista exigida ausente se DECLARA como déficit.");

        // ── Caso 3 — LA FRONTAL CAE: nada queda huérfano (X va a Superior, Z/espesor a
        // Lateral), cada destino con motivo.
        var frontal = DimensionPlanner.TrySuppressView(matriz, "Frontal", new[] { "Lateral", "Superior" });
        if (!frontal.CanSuppress || frontal.Blockers.Count != 0 || frontal.Reassignments.Count == 0 ||
            !frontal.Reassignments.All(r => r.Reason.Contains("alojable")))
            throw new System.Exception($"La Frontal debe ser suprimible POR INFORMACIÓN: {frontal.Reason}");

        // ── ⭐ Caso 3-bis (21ª) — LA SECUENCIA HUMANA: caída la Frontal, la Lateral es la
        // ÚLTIMA vista que muestra el eje del espesor ⇒ PROTEGIDA POR DATO. La composición
        // mínima derivada = Lateral+Superior — Right+Top, la del delineante de Fijacion 80.
        var lateralTrasFrontal = DimensionPlanner.TrySuppressView(matriz, "Lateral", new[] { "Superior" });
        if (lateralTrasFrontal.CanSuppress ||
            !lateralTrasFrontal.Blockers.Any(b => b.Contains("espesor de placa")))
            throw new System.Exception($"Tras caer la Frontal, el espesor protege la Lateral: {lateralTrasFrontal.Reason}");

        // ── Caso 3-ter — con la Frontal AÚN compuesta, la Lateral sí es suprimible (la
        // Frontal también muestra el eje del espesor): el modelo permite ambos pares; el
        // humano eligió L+S — esa preferencia es del §7, no del dato.
        var lateralConFrontal = DimensionPlanner.TrySuppressView(matriz, "Lateral", new[] { "Frontal", "Superior" });
        if (!lateralConFrontal.CanSuppress)
            throw new System.Exception($"Con la Frontal viva, la Lateral tiene relevo: {lateralConFrontal.Reason}");

        // ── Caso 4 — la Superior NO cae nunca aquí: los taladros solo se ven redondos en ella.
        var superior = DimensionPlanner.TrySuppressView(matriz, "Superior", new[] { "Frontal", "Lateral" });
        if (superior.CanSuppress || !superior.Blockers.Any(b => b.Contains("agujero")))
            throw new System.Exception($"La vista que una característica EXIGE no se suprime: {superior.Reason}");

        // ── Caso 5 — sin supervivientes no se suprime nada.
        if (DimensionPlanner.TrySuppressView(matriz, "Frontal", System.Array.Empty<string>()).CanSuppress)
            throw new System.Exception("Sin vistas restantes, nada es suprimible.");

        // ── Caso 5-bis (21ª-bis) — REASIGNACIÓN COTA-A-COTA: las cotas de la Frontal
        // [8.0=envolvente X · 0.5=espesor · 3.3=nada] heredan destino por valor; la sin
        // asociación se DECLARA con F5 delante.
        var propuestas = DimensionPlanner.ProposeReassignments(
            matriz, "Frontal", new[] { "Lateral", "Superior" }, new[] { 8.0, 0.5, 3.3 });
        if (propuestas.Count != 3 ||
            propuestas[0].ToView != "Superior" || !propuestas[0].Feature!.StartsWith("envolvente X") ||
            propuestas[1].ToView != "Lateral" || !propuestas[1].Feature!.Contains("espesor") ||
            propuestas[2].Feature != null || !propuestas[2].Reason.Contains("F5"))
            throw new System.Exception("Cada cota hereda el destino de su característica; la huérfana declara F5: " +
                string.Join(" | ", propuestas.Select(p => p.Reason)));

        // ── Caso 5-ter (22ª) — EL SEGUNDO ESCALÓN: la cota huérfana por valor (3,3) cuyo ANCLA
        // cae sobre el círculo de un taladro es la POSICIÓN de ese taladro (N-geom) y hereda su
        // destino; la que ni valor ni ancla explican sigue declarando F5.
        var obs = new[]
        {
            new DimensionPlanner.DimObservation(3.3, new[] { new InventorDrawingAutomation.Core.Snapshot.Point2D(2.0, 2.0) }),
            new DimensionPlanner.DimObservation(7.7, new[] { new InventorDrawingAutomation.Core.Snapshot.Point2D(9.0, 9.0) }),
        };
        var circulos = new[]
        {
            new DimensionPlanner.HoleCircle(new InventorDrawingAutomation.Core.Snapshot.Point2D(2.0, 2.2), 0.6),
        };
        var geo = DimensionPlanner.ProposeReassignments(
            matriz, "Frontal", new[] { "Lateral", "Superior" }, obs, circulos);
        if (geo[0].Feature == null || geo[0].ToView != "Superior" || !geo[0].Reason.Contains("N-geom"))
            throw new System.Exception($"El ancla sobre el taladro asocia la posición: {geo[0].Reason}");
        if (geo[1].Feature != null || !geo[1].Reason.Contains("F5"))
            throw new System.Exception("Lo que ni valor ni ancla explican sigue siendo F5.");

        // ── Caso 5-quater (22ª-bis) — ARISTA COMPARTIDA: la huérfana (7,7) ancla sobre una
        // recta con EdgeKey=42 de la Frontal, y la MISMA clave se ve en la Superior ⇒ destino.
        var curvas = new Dictionary<string, System.Collections.Generic.IReadOnlyList<InventorDrawingAutomation.Core.Snapshot.CurveInfo>>(System.StringComparer.OrdinalIgnoreCase)
        {
            ["Frontal"] = new[]
            {
                new InventorDrawingAutomation.Core.Snapshot.CurveInfo(
                    InventorDrawingAutomation.Core.Snapshot.CurveKind.Line,
                    new InventorDrawingAutomation.Core.Snapshot.Point2D(8.0, 9.0),
                    new InventorDrawingAutomation.Core.Snapshot.Point2D(10.0, 9.0),
                    null, null, null, false, 42),
            },
            ["Superior"] = new[]
            {
                new InventorDrawingAutomation.Core.Snapshot.CurveInfo(
                    InventorDrawingAutomation.Core.Snapshot.CurveKind.Line,
                    new InventorDrawingAutomation.Core.Snapshot.Point2D(1.0, 1.0),
                    new InventorDrawingAutomation.Core.Snapshot.Point2D(3.0, 1.0),
                    null, null, null, false, 42),
            },
        };
        var geoArista = DimensionPlanner.ProposeReassignments(
            matriz, "Frontal", new[] { "Lateral", "Superior" },
            new[] { new DimensionPlanner.DimObservation(7.7, new[] { new InventorDrawingAutomation.Core.Snapshot.Point2D(9.0, 9.0) }) },
            null, curvas);
        if (geoArista[0].ToView != "Superior" || !geoArista[0].Reason.Contains("N-geom-arista"))
            throw new System.Exception($"La arista compartida da destino a la huérfana: {geoArista[0].Reason}");

        // ── Caso 6 — D7: filas NoSignal ni planifican ni bloquean.
        var sinCotas = InformationCoverageEngine.Build(new[] { taladro }, "Superior", null, null, null);
        var planVacio = DimensionPlanner.Plan(sinCotas, new[] { "Superior" });
        if (planVacio.Dimensions.Count != 0 || !planVacio.Trace.Any(t => t.Contains("D7")))
            throw new System.Exception("Sin señal no se planifica nada y se dice por qué.");

        System.Console.WriteLine("Pruebas del DimensionPlanner (paso 10 + placa por eje, 20ª-21ª): OK");
    }
}
