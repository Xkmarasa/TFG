using InventorDrawingAutomation.Core.Dimensioning;
using InventorDrawingAutomation.Core.Documentation;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Optimization;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la CORRIDA DE CONSUMO (F1a/F1d, 86ª-ter): los motores dejan de informar y DECIDEN —
/// poda de redundantes (qué eslabón sobra), esquema baseline ejecutado en las posiciones de
/// estructura, BOM ordenada vía numeración, estrategia ganadora del DSO → política ejecutable, y
/// el auditor post-dibujo que verifica el plano REAL contra el plan. Todo puro y determinista.
/// </summary>
internal static class ExecutionConsumptionTests
{
    public static void Run()
    {
        PodaDeCadenaCerrada();
        EsquemaBaselineEnEstructuras();
        BomOrdenadaEnLaNumeracion();
        EstrategiaGanadoraAPolitica();
        AuditorPostDibujo();

        Console.WriteLine("Pruebas de la corrida de consumo (F1a/F1d): OK");
    }

    private static LinearShape Lin(double a1, double a2, double rowY) =>
        new(a1, 0, a2, 0, 1, 0, (a1 + a2) / 2, rowY);

    // ── Poda: en 5+4 cerrados por 9, sobra el eslabón MENOR; críticas y envolvente intactas ──
    private static void PodaDeCadenaCerrada()
    {
        var dims = new List<PrunableLinear>
        {
            new(Lin(0, 5, 1.0), 5.0, IsCritical: false),
            new(Lin(5, 9, 1.0), 4.0, IsCritical: false),
            new(Lin(0, 9, 3.0), 9.0, IsCritical: false), // envolvente (otra fila)
        };
        var removals = RedundancyResolutionPlanner.PlanRemovals(dims);
        if (removals.Count != 1 || removals[0].Index != 1)
            throw new Exception($"Debía podarse SOLO el eslabón menor (índice 1, 4 cm): {string.Join(";", removals.Select(r => r.Index))}");
        if (!removals[0].Reason.Contains("ISO 129"))
            throw new Exception("La razón debía citar la regla (ISO 129).");

        // El eslabón menor CRÍTICO no se toca → cae el siguiente no crítico.
        var conCritica = new List<PrunableLinear>
        {
            new(Lin(0, 5, 1.0), 5.0, IsCritical: false),
            new(Lin(5, 9, 1.0), 4.0, IsCritical: true),
            new(Lin(0, 9, 3.0), 9.0, IsCritical: false),
        };
        var r2 = RedundancyResolutionPlanner.PlanRemovals(conCritica);
        if (r2.Count != 1 || r2[0].Index != 0)
            throw new Exception("Con el menor crítico debía podarse el otro eslabón (índice 0).");

        // Cadena SIN envolvente que la cierre → nada que podar.
        var abierta = new List<PrunableLinear>
        {
            new(Lin(0, 5, 1.0), 5.0, IsCritical: false),
            new(Lin(5, 9, 1.0), 4.0, IsCritical: false),
            new(Lin(0, 12, 3.0), 12.0, IsCritical: false),
        };
        if (RedundancyResolutionPlanner.PlanRemovals(abierta).Count != 0)
            throw new Exception("Sin cadena cerrada no debía podarse nada.");
    }

    // ── Esquema ejecutado: baseline = todo desde el datum del eje; cadena = consecutivos ──
    private static void EsquemaBaselineEnEstructuras()
    {
        var boundaries = new[] { 0.0, 5.0, 9.0 };

        var cadena = StructurePositionPlanner.BuildChainTargets(boundaries, 0, 9);
        if (cadena.Count != 3 || cadena[0].Pos1 != 0 || cadena[0].Pos2 != 5 || cadena[1].Pos1 != 5)
            throw new Exception("El esquema CADENA (default) debía dar tramos consecutivos + envolvente (salida previa).");

        var baseline = StructurePositionPlanner.BuildChainTargets(boundaries, 0, 9, DimensionScheme.Baseline);
        if (baseline.Count != 2)
            throw new Exception($"BASELINE debía dar datum→5 + envolvente 0→9 (el datum→9 duplica la envolvente): {baseline.Count} tramos.");
        if (baseline[0].Pos1 != 0 || baseline[0].Pos2 != 5)
            throw new Exception("El primer tramo baseline debía salir del datum (0→5).");

        // Con la envolvente global distinta de los límites (más allá de MergeTolCm — a ≤ tol
        // son "la misma posición" y el tramo se fusiona), el datum→último SÍ se acota.
        var conMargen = StructurePositionPlanner.BuildChainTargets(boundaries, -2, 11, DimensionScheme.Baseline);
        if (conMargen.Count != 3 || conMargen[1].Pos1 != 0 || conMargen[1].Pos2 != 9)
            throw new Exception("Con envolvente distinta, baseline debía acotar también datum→último límite.");
    }

    // ── BOM ejecutada: fabricación numera primero, comerciales al final ─────────
    private static void BomOrdenadaEnLaNumeracion()
    {
        InventorComponentInfo Make(string name, ComponentType type, string material) => new()
        {
            FileName = name, FullPath = name, Type = type, Material = material,
            LengthMm = 100, WidthMm = 50, HeightMm = 10, Quantity = 1,
        };

        // La arandela (comercial) va alfabéticamente PRIMERA: así el orden BOM (al final) se
        // distingue del orden del agrupador (PartGroupingEngine ordena alfabético por fichero).
        var arandela = Make("Arandela.ipt", ComponentType.Commercial, "8.8");
        var placa = Make("Placa.ipt", ComponentType.MachinedPart, "Acero S275JR");
        var perfil = Make("Perfil.ipt", ComponentType.MachinedPart, "Aluminio 6063");
        var components = new List<InventorComponentInfo> { arandela, placa, perfil };

        PartNumberer.AssignReferenceNumbers(components);
        if (perfil.ReferenceNumber != 1 || placa.ReferenceNumber != 2 || arandela.ReferenceNumber != 3)
            throw new Exception(
                $"La numeración debía ejecutar el orden BOM (fabricación 1-2 en el orden del agrupador, comercial al final): " +
                $"perfil={perfil.ReferenceNumber}, placa={placa.ReferenceNumber}, arandela={arandela.ReferenceNumber}.");

        // REVERT: apagado, vuelve el orden del agrupador sin enviar comerciales al final.
        PartNumberer.EnableBomOrder = false;
        try
        {
            PartNumberer.AssignReferenceNumbers(components);
            if (arandela.ReferenceNumber != 1)
                throw new Exception("Con EnableBomOrder=false debía volver el orden del agrupador (Arandela primera).");
        }
        finally { PartNumberer.EnableBomOrder = true; }
    }

    // ── DSO → política: ganadora sin detalles (habiéndolos) recorta; sin decisión, no ──
    private static void EstrategiaGanadoraAPolitica()
    {
        var goal = new DocumentationGoal("g1", DocumentationGoalKind.OverallDimensions,
            "Dimensiones exteriores", DocumentationPriority.MuyAlta, false);
        AssemblyDocumentPlan Plan(params PlannedViewSpec[] views) => new(
            "Montaje", new[] { goal }, views,
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());

        var exterior = new PlannedViewSpec("Frontal", PlannedViewKind.Exterior, new[] { "g1" }, Array.Empty<string>());
        var detalle = new PlannedViewSpec("Detalle A", PlannedViewKind.Detail, new[] { "g1" }, Array.Empty<string>());

        var completo = new CandidatePlan("Plan A (completo)", Plan(exterior, detalle), "tal cual");
        var compacto = new CandidatePlan("Plan B (compacto)", Plan(exterior), "sin detalles");
        StrategyScore Score(string name, double total) => new(name, total, 0, 0, Array.Empty<string>());

        var ganaCompacto = new OptimizationResult(compacto, new[]
        {
            (compacto, Score("Plan B (compacto)", 90.0)),
            (completo, Score("Plan A (completo)", 80.0)),
        });
        var policy = StrategyExecutionMapper.ToPolicy(ganaCompacto);
        if (!policy.OverridesDetails || policy.MaxDetailViews != 0)
            throw new Exception("La ganadora compacta debía recortar los detalles de las piezas a 0.");

        // Si ninguna candidata llevaba detalles, no hay decisión de recorte → el perfil manda.
        var sinDetalles = new OptimizationResult(compacto, new[] { (compacto, Score("Plan B", 90.0)) });
        if (StrategyExecutionMapper.ToPolicy(sinDetalles).OverridesDetails)
            throw new Exception("Sin candidatas con detalles no debía recortarse el presupuesto del perfil.");
    }

    // ── Auditor F1d: el plano dibujado contra el plan ────────────────────────────
    private static void AuditorPostDibujo()
    {
        DocumentPlan Plan(bool migrate, int maxDetails) => new(
            PlaneDocumentKind.Part, "Fabricación", false, null, true,
            false, 0, false, migrate, maxDetails, false, true, false, "test");

        DimensionInfo Dim(DimensionKind kind, double value, double x1, double y1, double x2, double y2, double ty)
        {
            var text = new Point2D((x1 + x2) / 2, ty);
            return new DimensionInfo(kind, value,
                new LayoutBox(text.X - 0.5, text.X + 0.5, text.Y - 0.2, text.Y + 0.2),
                text, new[] { new Point2D(x1, y1), new Point2D(x2, y2) }, 0);
        }

        SheetSnapshot Hoja(int detailViews, params DimensionInfo[] dims)
        {
            var views = new List<ViewInfo>
            {
                new(0, "Frontal", ViewKind.Ortho, new LayoutBox(0, 10, 0, 10), 1.0, Array.Empty<CurveInfo>()),
            };
            for (var i = 0; i < detailViews; i++)
                views.Add(new(i + 1, $"Detalle {i + 1}", ViewKind.Detail,
                    new LayoutBox(12, 18, 0, 6), 2.0, Array.Empty<CurveInfo>()));
            return new SheetSnapshot(
                new SheetInfo(new LayoutBox(0, 29.7, 0, 21), null, Array.Empty<LayoutBox>()), views, dims);
        }

        // Presupuesto violado: el plan no migra (0 detalles) pero el plano lleva 1.
        var excedido = DrawnPlanAuditor.Audit(Plan(migrate: false, maxDetails: 3), Hoja(1));
        if (excedido.Compliant || !excedido.Findings.Any(f => f.StartsWith("detalles")))
            throw new Exception("Un detalle dibujado sin presupuesto debía ser una desviación.");

        // Redundancia residual: cadena 5+4 cerrada por 9 en el plano final.
        var conCierre = DrawnPlanAuditor.Audit(Plan(true, 3), Hoja(0,
            Dim(DimensionKind.Linear, 5, 0, 0, 5, 0, 1.2),
            Dim(DimensionKind.Linear, 4, 5, 0, 9, 0, 1.2),
            Dim(DimensionKind.Linear, 9, 0, 0, 9, 0, 3.0)));
        if (!conCierre.Findings.Any(f => f.StartsWith("redundancia")))
            throw new Exception("Una cadena cerrada residual debía ser una desviación del auditor.");

        // Plano limpio → CUMPLE.
        var limpio = DrawnPlanAuditor.Audit(Plan(true, 3), Hoja(0,
            Dim(DimensionKind.Linear, 5, 0, 0, 5, 0, 1.2)), prunedCount: 1);
        if (!limpio.Compliant || !limpio.Summary.Contains("CUMPLE"))
            throw new Exception($"El plano limpio debía cumplir el plan: {limpio.Summary}");
    }
}
