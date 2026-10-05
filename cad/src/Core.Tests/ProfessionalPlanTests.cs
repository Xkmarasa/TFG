using InventorDrawingAutomation.Core.DecisionMining;
using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;
using InventorDrawingAutomation.Core.VirtualDrafter;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del PLAN v3 «Delineante Virtual» (14 fases): Decision Graph (F2), Dimension Strategy
/// Miner (F6), Professional Strategy Library (F3) y Professional Planning Engine (F12). Todo puro
/// y determinista; nada cambia la generación (recomendaciones, gated como el Virtual Drafter).
/// </summary>
internal static class ProfessionalPlanTests
{
    public static void Run()
    {
        GrafoDeDecisiones();
        MineriaDeSecuencia();
        BibliotecaYPlanProfesional();
        KnowledgeGraphUnificado();
        IndiceDeRepositorio();
        NumeroDeVistasAplicado();
        Console.WriteLine("Pruebas del Plan Profesional (PLAN v3 F2/F3/F6/F11/F12 + PIPELINE F1-F3): OK");
    }

    // ── E2-parcial (89ª-decies): el nº de vistas aprendido llega al perfil vía EffectiveViews ──
    private static void NumeroDeVistasAplicado()
    {
        var policies = new PolicyRepository(new[]
        {
            new Policy("doc-nv", PolicyDomain.Document, "nv", "Familia=Placa", "numero-vistas",
                "vistas=2", 0.95, 0.95, 90, "mining", new[] { "p1" }, 10, "1", PolicyState.Active),
        });
        var gateOn = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableConsumption;
        var prevPol = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Policies;
        var prevFab = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.FabricacionPolicies;
        var prevFam = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Family;
        try
        {
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableConsumption = true;
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Policies = policies;
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.FabricacionPolicies = PolicyRepository.Empty;
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Family = "Placa";
            var vistas = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate
                .EffectiveViews(ProfileViewsConfig.Default);
            if (vistas.MaxViewCount != 2)
                throw new Exception($"Con consumo ON la política vistas=2 debía llegar al perfil: {vistas.MaxViewCount}");
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableConsumption = false;
            var off = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate
                .EffectiveViews(ProfileViewsConfig.Default);
            if (off.MaxViewCount != null)
                throw new Exception("Con consumo OFF el perfil debía quedar TAL CUAL (MaxViewCount null).");
        }
        finally
        {
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableConsumption = gateOn;
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Policies = prevPol;
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.FabricacionPolicies = prevFab;
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Family = prevFam;
        }
    }

    // ── PIPELINE F1-F3: clasificación + índice de proyectos, puro sobre rutas ──
    private static void IndiceDeRepositorio()
    {
        if (RepositoryIndexer.Classify("a/b/pieza.IPT") != IndustrialDocumentKind.Cad3dPart ||
            RepositoryIndexer.Classify("x.sldasm") != IndustrialDocumentKind.Cad3dAssembly ||
            RepositoryIndexer.Classify("p.idw") != IndustrialDocumentKind.Drawing2d ||
            RepositoryIndexer.Classify("doc.pdf") != IndustrialDocumentKind.Pdf ||
            RepositoryIndexer.Classify("BOM_lista.csv") != IndustrialDocumentKind.Bom ||
            RepositoryIndexer.Classify("leeme.txt") != IndustrialDocumentKind.Other)
            throw new Exception("La clasificación por extensión falló.");

        var index = RepositoryIndexer.BuildIndex(@"C:\repo", new[]
        {
            @"Tolvas\12224\ensamblaje.iam", @"Tolvas\12224\pieza1.ipt",
            @"Tolvas\12224\plano.idw", @"Tolvas\12224\plano.pdf",
            @"Estructuras\11543\viga.ipt", "suelto.txt",
        });
        if (index.Projects.Count != 3)
            throw new Exception($"3 proyectos esperados (Tolvas/Estructuras/raíz): {index.ToText()}");
        var tolvas = index.Projects.Single(p => p.Name == "Tolvas");
        if (tolvas.AssemblyCount != 1 || tolvas.PartCount != 1 || tolvas.DrawingCount != 1 || tolvas.PdfCount != 1)
            throw new Exception($"Recuento de Tolvas incorrecto: {tolvas.Summary()}");
    }

    // ── F11: el Knowledge Graph une producto + contexto + documento + políticas ──
    private static void KnowledgeGraphUnificado()
    {
        var product = new ProductGraph(
            new[]
            {
                new ProductNode(1, "Placa base", ComponentType.SheetMetal, ComponentFunction.InterfazMontaje),
                new ProductNode(2, "Tornillo", ComponentType.Commercial, ComponentFunction.Comercial),
            },
            new[] { new ProductEdge(1, 2, ProductRelationKind.Contact) });
        var context = EngineeringContextEngine.Build(
            product, EngineeringReasoningEngine.Understand(product), family: "Placa");
        var doc = DecisionGraphBuilder.Build("placa-01",
            DraftingDecisionExtractor.Extract(Hoja(Lin(120, 0, 12, -2, "120"))));
        var policies = new PolicyRepository(new[]
        {
            new Policy("doc-iso-placa", PolicyDomain.Document, "iso", "Familia=Placa",
                "uso-isometrica", "iso=no", 0.95, 0.95, 90, "mining",
                new[] { "placa-00" }, 3, "1", PolicyState.Active),
        });

        var kg = ProfessionalKnowledgeGraphBuilder.Build("Placa", product, context, doc, policies);
        if (kg.OfKind(KnowledgeNodeKind.Product).Count != 1)
            throw new Exception("Debía haber un único nodo de producto.");
        if (kg.OfKind(KnowledgeNodeKind.Component).Count != 2)
            throw new Exception($"2 componentes esperados: {kg.Summary()}");
        if (kg.OfKind(KnowledgeNodeKind.ContextAxis).Count != 6)
            throw new Exception($"6 ejes de contexto esperados: {kg.Summary()}");
        if (kg.OfKind(KnowledgeNodeKind.Policy).Count != 1)
            throw new Exception($"La política de la familia debía gobernar: {kg.Summary()}");
        if (kg.OfKind(KnowledgeNodeKind.Decision).Count != 1)
            throw new Exception($"La decisión del plano debía estar: {kg.Summary()}");
        // Conectividad desde el producto: contiene / comprende / documenta / gobierna.
        var prod = kg.OfKind(KnowledgeNodeKind.Product)[0];
        if (kg.Out(prod.Id, "contiene").Count != 2 || kg.Out(prod.Id, "comprende").Count != 6 ||
            kg.Out(prod.Id, "documenta").Count != 1 || kg.Out(prod.Id, "gobierna").Count != 1)
            throw new Exception($"El producto debía conectar las 4 capas: {kg.Summary()}");
        // Con fuentes null, el grafo es honesto (solo el producto).
        var solo = ProfessionalKnowledgeGraphBuilder.Build("X");
        if (solo.Nodes.Count != 1 || solo.Edges.Count != 0)
            throw new Exception("Sin fuentes, el grafo debía tener solo el nodo de producto.");
    }

    // ── F2: el plano se proyecta en un grafo Hoja→Vista→Datum→Grupo→Decisión→Motivo ──
    private static void GrafoDeDecisiones()
    {
        var set = DraftingDecisionExtractor.Extract(Hoja(
            Lin(120, 0, 12, -2, "120"),          // envolvente horizontal (datum cara-izquierda)
            Dia(18, 3, 3, 0, "⌀18"),             // dos ⌀18 → grupo por valor repetido
            Dia(18, 7, 3, 0, "⌀18")));

        var graph = DecisionGraphBuilder.Build("placa-01", set);

        if (graph.OfKind(DecisionNodeKind.Sheet).Count != 1)
            throw new Exception("Debía haber exactamente un nodo de hoja.");
        if (graph.OfKind(DecisionNodeKind.Decision).Count != 3)
            throw new Exception($"3 decisiones esperadas: {graph.Summary()}");
        if (graph.OfKind(DecisionNodeKind.Group).Count != 1)
            throw new Exception($"Los dos ⌀18 debían formar UN grupo: {graph.Summary()}");
        // Motivos deduplicados: los dos ⌀18 comparten motivo de clasificación.
        var reasons = graph.OfKind(DecisionNodeKind.Reason);
        if (reasons.Count < 1 || reasons.Count > 2)
            throw new Exception($"Motivos deduplicados esperados (1-2): {reasons.Count}");
        // Consulta: el grupo decide sus dos cotas.
        var grupo = graph.OfKind(DecisionNodeKind.Group)[0];
        if (graph.Out(grupo.Id, "decide").Count != 2)
            throw new Exception("El grupo debía decidir sus 2 cotas.");
        // Toda decisión cita su porqué (FASE 10: intención).
        foreach (var dec in graph.OfKind(DecisionNodeKind.Decision))
            if (graph.Out(dec.Id, "porque").Count == 0)
                throw new Exception($"La decisión '{dec.Label}' debía citar su motivo.");
    }

    // ── F6: la secuencia de acotación de la familia sale de los DimensionOrder ──
    private static void MineriaDeSecuencia()
    {
        // 3 placas coherentes: la envolvente (Manufacturing, orden 1) antes que las toleradas.
        var dataset = new List<FamilyDecisionSet>();
        for (var i = 0; i < 3; i++)
            dataset.Add(new FamilyDecisionSet("Placa", DraftingDecisionExtractor.Extract(Hoja(
                Lin(120, 0, 12, -2, "120"),
                Dia(18, 3, 3, 0, "⌀18 ±0,05"))), $"placa-{i:00}"));

        var strategies = DimensionStrategyMiner.Mine(dataset);
        var placa = strategies.Single(s => s.Family == "Placa");
        if (placa.Support != 3) throw new Exception($"Soporte 3 esperado: {placa.Support}");
        if (placa.Sequence.Count < 2)
            throw new Exception($"La secuencia debía tener ≥2 categorías: {placa.Summary()}");
        // La cota tolerada es Inspection y va DESPUÉS de la envolvente Manufacturing.
        if (placa.Sequence[0] != DimensionClassification.Manufacturing)
            throw new Exception($"La familia empieza por Manufacturing (envolvente): {placa.Summary()}");
        if (!placa.Sequence.Contains(DimensionClassification.Inspection))
            throw new Exception($"La tolerada debía aparecer como Inspection: {placa.Summary()}");
        if (placa.Confidence < 0.99)
            throw new Exception($"3 planos idénticos → confianza ≈100%: {placa.Confidence}");
        if (placa.Evidence.Count != 3)
            throw new Exception("La estrategia debía citar sus 3 planos de evidencia.");
    }

    // ── F3+F12: biblioteca de estrategias y Plan Profesional compuesto ──
    private static void BibliotecaYPlanProfesional()
    {
        var dataset = new List<FamilyDecisionSet>();
        for (var i = 0; i < 3; i++)
            dataset.Add(new FamilyDecisionSet("Placa", DraftingDecisionExtractor.Extract(Hoja(
                Lin(120, 0, 12, -2, "120"),
                Dia(18, 3, 3, 0, "⌀18"))), $"placa-{i:00}"));

        // Política de documento por familia: las placas no llevan iso.
        var policies = new PolicyRepository(new[]
        {
            new Policy("doc-iso-placa", PolicyDomain.Document, "iso", "Familia=Placa",
                "uso-isometrica", "iso=no", 0.95, 0.95, 90, "mining",
                new[] { "placa-00" }, 3, "1", PolicyState.Active),
        });

        var library = ProfessionalStrategyLibrary.Build(policies, dataset);
        var placa = library.OfFamily("Placa");
        if (placa is null) throw new Exception("La biblioteca debía tener la familia Placa.");
        if (placa.UsesIsometric != false)
            throw new Exception($"La política decía iso=no: {placa.Summary()}");
        if (placa.PreferredDatum is null)
            throw new Exception("La envolvente horizontal debía dar un datum preferido (cara-…).");
        if (placa.Sequence.Count == 0)
            throw new Exception("La estrategia debía llevar la secuencia minada.");

        // F12: el Plan Profesional compone documento + estrategia + acotado, explicado.
        var plan = ProfessionalPlanningEngine.Plan(
            policies, library, "Placa", ComponentFunction.InterfazMontaje);
        if (plan.IsEmpty) throw new Exception("Con política y estrategia el plan no podía salir vacío.");
        if (plan.IncludeIsometric != false)
            throw new Exception($"El plan debía recoger iso=no: {plan.ToReport()}");
        if (plan.PreferredDatum != placa.PreferredDatum)
            throw new Exception("El plan debía recoger el datum de la estrategia.");
        var report = plan.ToReport();
        if (!report.Contains("Plan Profesional") || !report.Contains("Orden de acotación"))
            throw new Exception($"El informe debía incluir el orden de acotación:\n{report}");

        // Familia sin conocimiento → plan honesto (vacío), jamás inventado.
        var vacio = ProfessionalPlanningEngine.Plan(
            PolicyRepository.Empty, ProfessionalStrategyLibrary.Empty, "Desconocida", ComponentFunction.Unknown);
        if (!vacio.IsEmpty)
            throw new Exception("Sin conocimiento el plan debía declararse vacío.");
    }

    // ── Helpers (mismo patrón que DraftingModelTests) ──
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
