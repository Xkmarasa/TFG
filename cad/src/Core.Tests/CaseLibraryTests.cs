using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Draftsman;
using InventorDrawingAutomation.Core.Learning;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// PLS-4a / Profesor P1-P2 (90ª): el caso formal (clase → plan), el reconstructor del plan de
/// acotación desde las decisiones y la votación de expertos (P6, mecanismo puro).
/// </summary>
internal static class CaseLibraryTests
{
    public static void Run()
    {
        ReconstruccionDelPlan();
        RecuperacionYVotacion();
        FronteraDeExtension();
        MineriaDePatrones();
        Console.WriteLine("Pruebas de la Case Library (PLS-4a / Profesor P1-P2-P4-P6): OK");
    }

    // ── P4: los patrones se DESCUBREN con % y soporte, nadie los escribe ─────────
    private static void MineriaDePatrones()
    {
        var cases = new List<DrawingCase>();
        for (var i = 0; i < 9; i++)
            cases.Add(Case($"soporte-{i}", "Soporte", datum: "cara-inferior", dims: 20));
        cases.Add(Case("soporte-raro", "Soporte", datum: "cara-derecha", dims: 20));
        for (var i = 0; i < 5; i++) // familia por debajo del soporte mínimo (8): no generaliza
            cases.Add(Case($"eje-{i}", "Eje", datum: "cara-izquierda", dims: 8));

        var patterns = PlanPatternMiner.Mine(cases);
        var datum = patterns.Single(p => p.Family == "Soporte" && p.Aspect == "referencia-principal");
        if (datum.Value != "cara-inferior" || Math.Abs(datum.Pct - 90) > 0.01 || datum.Support != 10)
            throw new Exception($"El patrón debía descubrirse al 90% de 10: {datum.Summary()}");
        if (patterns.Any(p => p.Family == "Eje"))
            throw new Exception("Una familia con soporte < 8 no debía generalizar (doctrina MinSupport).");

        var exceptions = PlanPatternMiner.Exceptions(cases, datum);
        if (exceptions.Count != 1 || exceptions[0].Id != "soporte-raro")
            throw new Exception("La excepción al patrón debía aislarse (antesala del ExceptionMiner P5).");
    }

    // ── P2: de las decisiones al plan mental ─────────────────────────────────────
    private static void ReconstruccionDelPlan()
    {
        var set = Set(
            fingerprint: new DocumentFingerprint(
                ViewCount: 3, OrthoCount: 1, DetailCount: 1, IsoCount: 0, SectionCount: 1,
                HasIsometric: false, MainViewAreaPct: 70, SheetOccupationPct: 40,
                HorizontalBalancePct: 50, VerticalBalancePct: 50, ScaleModal: 1.0),
            signature: Sig(chainedPct: 60, baselineGroups: 0, detailPct: 25),
            Dec(1, "Frontal", ViewKind.Ortho, "cara-inferior"),
            Dec(2, "Frontal", ViewKind.Ortho, "cara-inferior"),
            Dec(3, "Frontal", ViewKind.Ortho, "cara-izquierda"),
            Dec(4, "Detalle A", ViewKind.Detail, null));

        var plan = AcotationPlanReconstructor.Reconstruct(set);

        if (plan.MainViewName != "Frontal")
            throw new Exception($"La vista principal debía ser la que concentra decisiones: {plan.MainViewName}");
        if (plan.PrimaryDatum != "cara-inferior" || plan.SecondaryDatum != "cara-izquierda")
            throw new Exception($"Datums por moda incorrectos: {plan.PrimaryDatum}/{plan.SecondaryDatum}");
        if (plan.Scheme != AcotationScheme.Chain)
            throw new Exception($"Con cadenas y sin baseline el esquema debía ser Chain: {plan.Scheme}");
        if (!plan.UsesSection || !plan.UsesDetail || plan.UsesIso)
            throw new Exception("Composición: debía usar sección y detalle, no iso.");
        if (!plan.UnusedStandardViews.Contains("Superior") || !plan.UnusedStandardViews.Contains("Lateral"))
            throw new Exception("Las vistas estándar no usadas debían registrarse como señal negativa.");
        if (plan.UnusedStandardViews.Contains("Frontal"))
            throw new Exception("Una vista usada no puede aparecer como no-usada.");

        // Sin fingerprint (JSON antiguo): respaldo por los ViewKind de las decisiones.
        var viejo = Set(fingerprint: null, signature: Sig(0, 2, 10),
            Dec(1, "Frontal", ViewKind.Ortho, null),
            Dec(2, "Sección A-A", ViewKind.Section, null));
        var planViejo = AcotationPlanReconstructor.Reconstruct(viejo);
        if (!planViejo.UsesSection || planViejo.Scheme != AcotationScheme.Baseline)
            throw new Exception("El respaldo sin fingerprint debía ver la sección y el baseline.");

        // P1: la clase sale del mismo set.
        var clase = AcotationPlanReconstructor.DescribeClass("Soporte", set);
        if (clase.Family != "Soporte" || clase.DimensionCount != 4 || clase.SectionCount != 1)
            throw new Exception($"Ficha de clase incorrecta: {clase}");
    }

    // ── P6: recuperar los parecidos y hacerles votar ─────────────────────────────
    private static void RecuperacionYVotacion()
    {
        var cases = new List<DrawingCase>();
        for (var i = 0; i < 4; i++)
            cases.Add(Case($"soporte-{i}", "Soporte", datum: "cara-inferior", dims: 20 + i));
        cases.Add(Case("soporte-x", "Soporte", datum: "cara-derecha", dims: 22));
        cases.Add(Case("chapa-1", "Chapa", datum: "cara-superior", dims: 21));

        var library = new CaseLibrary(cases);
        var query = new PieceClass("Soporte", ".ipt", 21, 2, 0, 0, 0);
        var similar = library.FindSimilar(query, 5);

        if (similar.Count != 5 || similar.Any(c => c.Class.Family == "Chapa"))
            throw new Exception("La familia distinta debía quedar detrás de los 5 soportes.");

        var votes = CaseLibrary.Vote(similar);
        var datumVote = votes.Single(v => v.Aspect == "referencia-principal");
        if (datumVote.Winner != "cara-inferior" || Math.Abs(datumVote.Pct - 80) > 0.01 || datumVote.Support != 5)
            throw new Exception($"La votación debía dar cara-inferior al 80% de 5: {datumVote}");

        // Los casos sin señal de datum NO votan (jamás cuentan como «no»).
        var sinDatum = new[] { Case("a", "Eje", datum: null, dims: 5), Case("b", "Eje", "cara-izquierda", 5) };
        var voto2 = CaseLibrary.Vote(sinDatum).Single(v => v.Aspect == "referencia-principal");
        if (voto2.Support != 1 || voto2.Winner != "cara-izquierda")
            throw new Exception("El caso sin datum no debía participar en ese aspecto.");
    }

    // ── Frontera de extensión (mismo contrato que proposito_montaje) ─────────────
    private static void FronteraDeExtension()
    {
        var library = new CaseLibrary(new[]
        {
            Case("pieza", "Soporte", "cara-inferior", 20, extension: ".ipt"),
            Case("conjunto", "Soporte", "cara-inferior", 20, extension: ".iam"),
            Case("sin-señal", "Soporte", "cara-inferior", 20, extension: null),
        });
        var similar = library.FindSimilar(new PieceClass("Soporte", ".ipt", 20, 2, 0, 0, 0), 10);
        if (similar.Any(c => c.Id == "conjunto"))
            throw new Exception("Extensiones declaradas y distintas jamás casan (frontera dura).");
        if (similar.Count != 2)
            throw new Exception("La extensión ausente debía seguir siendo compatible.");
    }

    // ── Constructores compactos ──────────────────────────────────────────────────
    private static DraftingDecision Dec(int id, string view, ViewKind kind, string? datum) => new(
        DecisionId: id, DimensionId: id, ViewIndex: 0, ViewName: view, ViewKind: kind,
        Geometry: DimensionKind.Linear, Value: 10 + id,
        SemanticCategory: DimensionClassification.Manufacturing,
        ManufacturingIntent: true, AssemblyIntent: false,
        ReferenceGeometry: datum, DimensionOrder: id, GroupId: null,
        Importance: DecisionImportance.Normal, Reason: "test", Confidence: 1.0,
        Tags: Array.Empty<string>());

    private static DecisionSignature Sig(double chainedPct, int baselineGroups, double detailPct) => new(
        TotalDimensions: 4, LinearPct: 100, DiameterPct: 0, RadiusPct: 0, AngularPct: 0,
        ChainedLinearPct: chainedPct, BaselineGroupCount: baselineGroups,
        RepeatedValuePct: 0, RepeatedValueGroups: 0, EnvelopeOutsidePct: 50,
        DetailDimensionPct: detailPct, RadialsInDetailPct: 0);

    private static DraftingDecisionSet Set(
        DocumentFingerprint? fingerprint, DecisionSignature signature, params DraftingDecision[] decisions) =>
        new(decisions, signature, fingerprint);

    private static DrawingCase Case(string id, string family, string? datum, int dims, string? extension = ".ipt") =>
        new(id,
            new PieceClass(family, extension, dims, 2, 0, 0, 0),
            new AcotationPlan("Frontal", new[] { "Frontal" }, Array.Empty<string>(),
                UsesIso: false, UsesSection: false, UsesDetail: false,
                PrimaryDatum: datum, SecondaryDatum: null,
                Scheme: AcotationScheme.Chain, DetailDimensionPct: 0));
}
