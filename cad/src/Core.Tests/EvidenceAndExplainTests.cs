using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.VirtualDrafter;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del EVIDENCE REPOSITORY (ROADMAP SEMANA 3) y de la EXPLICABILIDAD (ROADMAP SEMANA 4):
/// que la evidencia observada sea consultable por decisión/familia/plano y que el informe_decisiones
/// junte decisión + política + evidencia + diagnóstico. Puro y determinista.
/// </summary>
internal static class EvidenceAndExplainTests
{
    public static void Run()
    {
        EvidenciaDesdeKb();
        ExplicabilidadCompleta();
        Console.WriteLine("Pruebas de Evidence Repository + Explainability (ROADMAP SEMANA 3/4): OK");
    }

    // KB con evidencia por plano → repositorio consultable por decisión, familia y plano.
    private static void EvidenciaDesdeKb()
    {
        var kb = new DraftingKnowledgeBase(new[]
        {
            new DraftingPattern(DraftingPatternType.View, PatternScope.Family, "uso-isometrica", "iso=si",
                1.0, 10, 10, new[] { "Placa" }, new[] { "placa-01", "placa-02" }),
            new DraftingPattern(DraftingPatternType.Selection, PatternScope.Family, "Placa|Diameter",
                "categoria=Manufacturing", 0.9, 9, 10, new[] { "Placa" }, new[] { "placa-01", "placa-03" }),
        });
        var ev = EvidenceExtractor.FromKnowledgeBase(kb);

        if (ev.PlanCount != 3) throw new Exception($"3 planos distintos esperados: {ev.PlanCount}");
        var plans = ev.PlansFor(PolicyDomain.Document, "uso-isometrica", "iso=si");
        if (plans.Count != 2 || !plans.Contains("placa-01") || !plans.Contains("placa-02"))
            throw new Exception($"La iso debía tener 2 planos de evidencia: {string.Join(",", plans)}");
        // Evidencia INVERSA: placa-01 aportó a las dos decisiones.
        if (ev.ByPlan("placa-01").Count != 2)
            throw new Exception("placa-01 debía aportar a dos decisiones.");
        if (ev.OfFamily("Placa").Count != 4)
            throw new Exception($"La familia Placa debía tener 4 observaciones: {ev.OfFamily("Placa").Count}");
    }

    // Explicabilidad: decisiones + política + evidencia + diagnóstico del producto.
    private static void ExplicabilidadCompleta()
    {
        var kb = new DraftingKnowledgeBase(new[]
        {
            new DraftingPattern(DraftingPatternType.View, PatternScope.Family, "uso-isometrica", "iso=si",
                1.0, 10, 10, new[] { "Placa" }, new[] { "placa-01", "placa-02" }),
        });
        var policies = PolicyExtractor.FromKnowledgeBase(kb);
        var evidence = EvidenceExtractor.FromKnowledgeBase(kb);

        // Diagnóstico: contexto de ingeniería mínimo de una placa.
        var graph = new ProductGraph(
            new[] { new ProductNode(1, "Placa", ComponentType.SheetMetal, ComponentFunction.InterfazMontaje) },
            Array.Empty<ProductEdge>());
        var ctx = EngineeringContextEngine.Build(graph, EngineeringReasoningEngine.Understand(graph), family: "Placa");

        var exp = DrafterExplainer.Explain(policies, evidence, "Placa", ComponentFunction.InterfazMontaje, ctx);
        if (exp.IsEmpty) throw new Exception("Debía haber al menos una decisión explicada (iso).");
        var iso = exp.Decisions.FirstOrDefault(d => d.Aspect.Contains("uso-isometrica"));
        if (iso == null) throw new Exception("La decisión de iso debía aparecer.");
        if (!iso.EvidencePlans.Contains("placa-01") || !iso.EvidencePlans.Contains("placa-02"))
            throw new Exception($"La iso debía citar sus 2 planos: {string.Join(",", iso.EvidencePlans)}");
        if (string.IsNullOrEmpty(iso.PolicyId)) throw new Exception("La decisión debía citar su política.");

        var report = exp.ToReport();
        if (!report.Contains("placa-01") || !report.Contains("Diagnóstico") || !report.Contains("iso=si"))
            throw new Exception($"El informe debía incluir diagnóstico + decisión + evidencia:\n{report}");
    }
}
