using InventorDrawingAutomation.Core.DecisionMining;
using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;
using InventorDrawingAutomation.Core.VirtualDrafter;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la capa de INFERENCIA del pipeline (PLAN_PIPELINE fases 6-7/10-11): reglas
/// inferidas y excepciones (condición → cambio de estrategia), validación del conocimiento y
/// recomendación razonada por caso. Puro y determinista.
/// </summary>
internal static class KnowledgeInferenceTests
{
    public static void Run()
    {
        ReglasYExcepciones();
        ValidacionDeConocimiento();
        RecomendacionRazonada();
        Console.WriteLine("Pruebas de inferencia de conocimiento (PIPELINE F6/F7/F10/F11): OK");
    }

    // Placas: sin condición → datum cara-derecha; con TOLERADAS → cara-izquierda = EXCEPCIÓN.
    private static List<FamilyDecisionSet> PlacasDataset()
    {
        var dataset = new List<FamilyDecisionSet>();
        for (var i = 0; i < 3; i++)
            dataset.Add(new FamilyDecisionSet("Placa", DraftingDecisionExtractor.Extract(
                Hoja(Lin(80, 6, 9, -2, "80"))), $"placa-normal-{i}"));
        for (var i = 0; i < 3; i++)
            dataset.Add(new FamilyDecisionSet("Placa", DraftingDecisionExtractor.Extract(
                Hoja(Lin(120, 0, 4, -2, "120"), Dia(18, 3, 3, 0, "⌀18 ±0,05"))), $"placa-tol-{i}"));
        return dataset;
    }

    private static void ReglasYExcepciones()
    {
        // Condiciones observables: la tolerada dispara «tiene-toleradas».
        var conTol = DraftingDecisionExtractor.Extract(Hoja(Dia(18, 3, 3, 0, "⌀18 ±0,05")));
        if (!KnowledgeInferenceEngine.ConditionsOf(conTol).Contains("tiene-toleradas"))
            throw new Exception("La cota con ± debía dar la condición tiene-toleradas.");

        var (rules, exceptions) = KnowledgeInferenceEngine.Infer(PlacasDataset());

        // EXCEPCIÓN (F7): normalmente cara-derecha, pero con toleradas → cara-izquierda.
        var exc = exceptions.FirstOrDefault(e =>
            e.Family == "Placa" && e.Condition == "tiene-toleradas" && e.Aspect == "datum-preferido");
        if (exc == null)
            throw new Exception("Debía inferirse la excepción de datum bajo tiene-toleradas: " +
                string.Join(" | ", exceptions.Select(e => e.Summary())));
        if (exc.ExceptionDecision != "cara-izquierda" || exc.DefaultDecision != "cara-derecha")
            throw new Exception($"Excepción mal orientada: {exc.Summary()}");
        if (exc.Confidence < 0.99 || exc.Support != 3 || exc.Evidence.Count != 3)
            throw new Exception($"Confianza/soporte/evidencia de la excepción: {exc.Summary()}");

        // REGLA INFERIDA (F6): en Ejes, la ROSCA refuerza el datum cara-izquierda (base mixta).
        var ejes = new List<FamilyDecisionSet>();
        for (var i = 0; i < 3; i++)
            ejes.Add(new FamilyDecisionSet("Eje", DraftingDecisionExtractor.Extract(
                Hoja(Lin(120, 0, 4, -2, "120"), Dia(12, 3, 3, 0, "M12"))), $"eje-rosca-{i}"));
        for (var i = 0; i < 2; i++)
            ejes.Add(new FamilyDecisionSet("Eje", DraftingDecisionExtractor.Extract(
                Hoja(Lin(80, 6, 9, -2, "80"))), $"eje-normal-{i}"));
        var (ejeRules, _) = KnowledgeInferenceEngine.Infer(ejes);
        var rule = ejeRules.FirstOrDefault(r =>
            r.Family == "Eje" && r.Condition == "tiene-roscas" && r.Aspect == "datum-preferido");
        if (rule == null)
            throw new Exception("Debía inferirse la regla rosca→datum: " +
                string.Join(" | ", ejeRules.Select(r => r.Summary())));
        if (rule.Decision != "cara-izquierda" || rule.Confidence < 0.99 ||
            rule.BaselineConfidence > 0.7 || rule.Support != 3)
            throw new Exception($"Regla inferida incorrecta: {rule.Summary()}");
    }

    private static void ValidacionDeConocimiento()
    {
        Policy Mk(string id, string cond, string dec, double conf, int occ) => new(
            id, PolicyDomain.Document, "d", "Familia=Placa", cond, dec,
            conf, conf, 50, "mining", new[] { "p1" }, occ, "1", PolicyState.Active);

        var repo = new PolicyRepository(new[]
        {
            Mk("buena", "uso-isometrica", "iso=no", 0.95, 20),
            Mk("floja", "numero-vistas", "vistas=4", 0.5, 20),        // < MinConfidence → Rechazada
            Mk("excepcion", "escala", "1:2", 0.9, 2),                  // escasa + alta → Provisional
            Mk("contra-a", "orden", "baseline", 0.9, 20),
            Mk("contra-b", "orden", "chain", 0.85, 20),                // contradice a contra-a
        });
        var vals = KnowledgeValidator.Validate(repo);

        PolicyValidation Of(string id) => vals.Single(v => v.PolicyId == id);
        if (Of("buena").Verdict != PolicyVerdict.Aceptada)
            throw new Exception($"La política sana debía aceptarse: {Of("buena").Summary()}");
        if (Of("floja").Verdict != PolicyVerdict.Rechazada)
            throw new Exception($"Confianza 50% debía rechazarse: {Of("floja").Summary()}");
        var exc = Of("excepcion");
        if (exc.Verdict != PolicyVerdict.Provisional ||
            !exc.Checks.Any(c => c.Contains("EXCEPCIÓN")))
            throw new Exception($"Baja frecuencia + alta confianza = provisional/excepción: {exc.Summary()}");
        if (Of("contra-a").Verdict != PolicyVerdict.Provisional ||
            !Of("contra-a").Checks.Any(c => c.Contains("CONTRADICE")))
            throw new Exception($"La contradicción debía detectarse: {Of("contra-a").Summary()}");
    }

    private static void RecomendacionRazonada()
    {
        var dataset = PlacasDataset();
        var policies = new PolicyRepository(new[]
        {
            new Policy("doc-iso-placa", PolicyDomain.Document, "iso", "Familia=Placa",
                "uso-isometrica", "iso=no", 0.95, 0.95, 90, "mining",
                new[] { "placa-normal-0" }, 6, "1", PolicyState.Active),
        });
        var library = ProfessionalStrategyLibrary.Build(policies, dataset);
        var (rules, exceptions) = KnowledgeInferenceEngine.Infer(dataset);

        // CASO CON toleradas: la excepción manda sobre el datum de la familia.
        var conTol = ProfessionalRecommendationEngine.Recommend(
            policies, library, rules, exceptions, "Placa", ComponentFunction.InterfazMontaje,
            new[] { "tiene-toleradas" });
        var datum = conTol.Recommendations.Single(r => r.Aspect == "datum-preferido");
        if (datum.Value != "cara-izquierda" || datum.Source != "excepción")
            throw new Exception($"Con toleradas debía mandar la excepción: {conTol.ToReport()}");
        if (!datum.Motive.Contains("normalmente"))
            throw new Exception($"El motivo debía explicar el cambio: {datum.Motive}");

        // CASO SIN condiciones: manda el criterio de familia (política/estrategia).
        var normal = ProfessionalRecommendationEngine.Recommend(
            policies, library, rules, exceptions, "Placa", ComponentFunction.InterfazMontaje,
            Array.Empty<string>());
        var iso = normal.Recommendations.Single(r => r.Aspect == "uso-isometrica");
        if (iso.Value != "iso=no" || iso.Source != "política")
            throw new Exception($"Sin condiciones manda la familia: {normal.ToReport()}");
        // Familia desconocida → honesto.
        var vacio = ProfessionalRecommendationEngine.Recommend(
            PolicyRepository.Empty, ProfessionalStrategyLibrary.Empty,
            Array.Empty<InferredRule>(), Array.Empty<StrategyException>(),
            "Desconocida", ComponentFunction.Unknown, Array.Empty<string>());
        if (vacio.Recommendations.Count != 0)
            throw new Exception("Sin conocimiento no debía recomendar nada.");
    }

    // ── Helpers (mismo patrón que ProfessionalPlanTests) ──
    private static DimensionInfo Lin(double value, double x1, double x2, double textY, string? text = null) =>
        new(DimensionKind.Linear, value,
            new LayoutBox((x1 + x2) / 2 - 0.5, (x1 + x2) / 2 + 0.5, textY - 0.2, textY + 0.2),
            new Point2D((x1 + x2) / 2, textY),
            new[] { new Point2D(x1, 0), new Point2D(x2, 0) }, 0, text);

    private static DimensionInfo Dia(double value, double x, double y, int ownerView, string? text = null) =>
        new(DimensionKind.Diameter, value,
            new LayoutBox(x - 0.5, x + 0.5, y - 0.2, y + 0.2),
            new Point2D(x, y), new[] { new Point2D(x, y) }, ownerView, text);

    private static SheetSnapshot Hoja(params DimensionInfo[] dims) => new(
        new SheetInfo(new LayoutBox(0, 29.7, 0, 21), null, Array.Empty<LayoutBox>()),
        new List<ViewInfo>
        {
            new(0, "Frontal", ViewKind.Ortho, new LayoutBox(0, 10, 0, 10), 1.0, Array.Empty<CurveInfo>()),
        },
        dims);
}
