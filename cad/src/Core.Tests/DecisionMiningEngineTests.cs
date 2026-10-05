using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Documentation;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del DECISION MINING v1 (delineante.md F6, 85ª): mina las decisiones típicas del
/// delineante por familia desde su biblioteca (los .idw reales medidos que alimentan el banco) y
/// el Critic del ADP las consume para contrastar el plan. Puro y determinista.
/// </summary>
internal static class DecisionMiningEngineTests
{
    private static FeatureVector V(double detalles, double escala, double enDetallePct, double densidad) =>
        new(new Dictionary<string, double>
        {
            ["vistas_detalle"] = detalles,
            ["escala_principal"] = escala,
            ["cotas_en_detalle_pct"] = enDetallePct,
            ["densidad_anotaciones_pct"] = densidad,
        });

    public static void Run()
    {
        // 10 planos de "Estructuras": 8 con 1 detalle (80 %), escala modal 0,05.
        var entries = new List<(string Family, FeatureVector Vector)>();
        for (var i = 0; i < 8; i++)
            entries.Add(("Estructuras", V(1, 0.05, 20, 30)));
        entries.Add(("Estructuras", V(0, 0.05, 0, 25)));
        entries.Add(("Estructuras", V(0, 0.10, 0, 25)));
        // Familia pequeña (soporte < 8): no debe especular.
        for (var i = 0; i < 3; i++)
            entries.Add(("Tolvas", V(2, 0.02, 40, 50)));

        var profiles = DecisionMiningEngine.Mine(entries);
        if (profiles.Count != 1 || profiles[0].Family != "Estructuras")
            throw new Exception("Solo la familia con soporte ≥8 debía minarse (Tolvas no especula).");
        var p = profiles[0];
        if (Math.Abs(p.DetailUsageRate - 0.8) > 1e-9 || Math.Abs(p.MedianDetailViews - 1.0) > 1e-9)
            throw new Exception($"Estructuras debía usar detalles en el 80 % con 1 típico (fue {p.DetailUsageRate}/{p.MedianDetailViews}).");
        if (Math.Abs(p.ModalMainScale - 0.05) > 1e-9)
            throw new Exception("La escala modal debía ser 0,05.");
        if (!DecisionMiningEngine.ToText(profiles).Contains("Estructuras"))
            throw new Exception("El texto debía citar la familia.");

        // Integración con el Critic del ADP: plan sin detalles vs delineante que casi siempre los usa.
        var goal = new DocumentationGoal("g1", DocumentationGoalKind.OverallDimensions,
            "Dimensiones exteriores", DocumentationPriority.MuyAlta, false);
        var planSinDetalles = new AssemblyDocumentPlan("Montaje", new[] { goal },
            new[] { new PlannedViewSpec("Frontal", PlannedViewKind.Exterior, new[] { "g1" }, Array.Empty<string>()) },
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());

        var findings = DocumentationPlanCritic.Critique(planSinDetalles, p);
        if (!findings.Any(f => f.Contains("no lleva detalles") && f.Contains("Estructuras")))
            throw new Exception("El Critic debía avisar: el delineante usa detalles en el 80 % y el plan no lleva.");
        if (DocumentationPlanCritic.Critique(planSinDetalles).Count != 0)
            throw new Exception("Sin referencia minada, el mismo plan no debía tener hallazgos.");

        Console.WriteLine("Pruebas del Decision Mining v1 (delineante.md F6): OK");
    }
}
