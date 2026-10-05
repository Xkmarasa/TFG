using InventorDrawingAutomation.Core.BehaviourQA;
using InventorDrawingAutomation.Core.DecisionMining;
using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Draftsman;
using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del Virtual Drafting Intelligence (PLAN_EVOLUCION_DELINEANTE_VIRTUAL_v2.md, 87ª-bis):
/// extractor de decisiones por cota (Fase 1), miner de patrones + knowledge base (Fase 3/4) y QA
/// de comportamiento con los indicadores de éxito §10 (Fase 8). Todo puro y determinista.
/// </summary>
internal static class DraftingModelTests
{
    public static void Run()
    {
        ExtractorDeDecisiones();
        MinerDePatrones();
        QaDeComportamiento();
        AgregadoDeComportamiento();
        FirmaDeDocumento();
        DocumentSimilarity();
        PoliticasYBehaviourScore();
        LayoutSimilarity();
        EngineeringReasoning();
        PolicyEngineYLearning();
        VirtualDrafterPlan();
        DocumentStrategyYConsumo();

        Console.WriteLine("Pruebas del Virtual Drafting Intelligence (v2 F1/F3/F8 + Document Mining + IDES remanente): OK");
    }

    // ── I2/V5 Policy Engine + I3 evidencia + I4 Learning Loop ────────────────────
    private static void PolicyEngineYLearning()
    {
        List<FamilyDecisionSet> Placas(int n) => Enumerable.Range(0, n).Select(i =>
            new FamilyDecisionSet("Placa",
                DraftingDecisionExtractor.Extract(HojaVistas(
                    View(0, "Frontal", ViewKind.Ortho, 0, 20, 0, 20, 1.0),
                    View(1, "ISO", ViewKind.Iso, 22, 32, 15, 25, 0.5)) with
                { Dimensions = new[] { Dia(18, 5, 5, 0, "⌀18") } }),
                Name: $"Placa-{i:00}")).ToList();

        var dataset = Placas(10);
        var kb = DraftingPatternMiner.Mine(dataset);

        // I3: los patrones llevan evidencia por plano (los 10 nombres).
        if (!kb.Patterns.Any(p => p.EvidencePlans.Count >= 8))
            throw new Exception("Los patrones debían llevar evidencia por plano (I3).");

        // I2/V5: el Policy Engine resuelve un DecisionContext para la familia.
        var repo = PolicyExtractor.FromKnowledgeBase(kb);
        var ctx = PolicyEngine.Resolve(repo, "Placa", ComponentFunction.InterfazMontaje);
        if (ctx.Decisions.Count == 0)
            throw new Exception($"El Policy Engine debía resolver decisiones para Placa: {ctx.Summary()}");
        if (ctx.Decisions.Any(d => string.IsNullOrEmpty(d.PolicyId)))
            throw new Exception("Cada decisión debía citar su política (explicabilidad, Principio 1).");

        // I4: incorporar un plano humano nuevo actualiza el conocimiento sin romper.
        var human = dataset[0].Decisions;
        var (extended, kb2, repo2) = LearningLoop.Incorporate(dataset, "Placa", "Placa-nuevo", human);
        if (extended.Count != dataset.Count + 1 || repo2.Policies.Count == 0)
            throw new Exception("El Learning Loop debía ampliar el dataset y re-minar las políticas.");
        var _ = LearningLoop.DescribeChange(repo, repo2); // no lanza
    }

    // ── Vol III FASE 9: Virtual Drafter — plan recomendado desde el conocimiento ──
    private static void VirtualDrafterPlan()
    {
        var dataset = Enumerable.Range(0, 10).Select(i =>
            new FamilyDecisionSet("Placa",
                DraftingDecisionExtractor.Extract(HojaVistas(
                    View(0, "Frontal", ViewKind.Ortho, 0, 20, 0, 20, 1.0),
                    View(1, "ISO", ViewKind.Iso, 22, 32, 15, 25, 0.5)) with
                { Dimensions = new[] { Dia(18, 5, 5, 0, "⌀18") } }),
                Name: $"Placa-{i:00}")).ToList();

        var repo = PolicyExtractor.FromKnowledgeBase(DraftingPatternMiner.Mine(dataset));
        var plan = InventorDrawingAutomation.Core.VirtualDrafter.VirtualDrafterEngine
            .Plan(repo, "Placa", ComponentFunction.InterfazMontaje);

        if (plan.IsEmpty)
            throw new Exception($"El Virtual Drafter debía recomendar algo para Placa: {plan.Summary()}");
        // Debe haber al menos una recomendación de DOCUMENTO (iso/nº vistas), con política.
        if (plan.Document.Count == 0 || plan.Document.Any(d => string.IsNullOrEmpty(d.PolicyId)))
            throw new Exception($"El plan debía recomendar documento con política de respaldo: {plan.Summary()}");

        // I2: el consumo traduce la recomendación en overrides (iso sí/no) — sin aplicar nada.
        var ov = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumption.FromRecommendation(plan);
        if (ov.Notes.Count == 0)
            throw new Exception("El override debía llevar las notas de la recomendación.");
        if (!InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableConsumption)
            throw new Exception("El consumo debía estar ON por defecto (⭐I2 adoptado 90ª, inocuo ×4; REVERT --sin-delineante).");
    }

    // ── E2/I2: Document Strategy Engine decide iso desde la política + la aplica gated ──
    private static void DocumentStrategyYConsumo()
    {
        var isoNo = new Policy("Doc:Family:Placa:uso-isometrica", PolicyDomain.Document, "iso=no en Placa",
            "Familia=Placa", "uso-isometrica", "iso=no", 1.0, 1.0, 100, "mining",
            new[] { "Placa-01" }, 10, "1", PolicyState.Active);
        var vistas4 = new Policy("Doc:Family:Placa:numero-vistas", PolicyDomain.Document, "4 vistas",
            "Familia=Placa", "numero-vistas", "vistas=4", 1.0, 1.0, 100, "mining",
            new[] { "Placa-01" }, 10, "1", PolicyState.Active);
        var repo = new PolicyRepository(new[] { isoNo, vistas4 });

        var d = InventorDrawingAutomation.Core.VirtualDrafter.DocumentStrategyEngine.Decide(repo, "Placa");
        if (d.IncludeIsometric != false || d.RecommendedViewCount != 4)
            throw new Exception($"El DSE debía decidir iso=no y 4 vistas para Placa: {d.Summary()}");

        // FamilyFromPath deduce la familia de la ruta del .iam.
        var fam = InventorDrawingAutomation.Core.VirtualDrafter.DocumentStrategyEngine
            .FamilyFromPath(@"C:\x\proyectos3d\Tolvas\12224\a.iam");
        if (fam != "Tolvas")
            throw new Exception($"FamilyFromPath debía dar 'Tolvas': {fam}");

        // EffectiveViews: sin FAMILIA (estado por defecto) → perfil tal cual aunque el consumo
        // esté ON por defecto (90ª); con familia + política → aplica iso=no.
        var defViews = new ProfileViewsConfig(IncludeIsometric: true);
        if (InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EffectiveViews(defViews).IncludeIsometric != true)
            throw new Exception("Sin familia fijada, EffectiveViews debía devolver el perfil TAL CUAL.");
        try
        {
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Policies = repo;
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Family = "Placa";
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableConsumption = true;
            if (InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EffectiveViews(defViews).IncludeIsometric != false)
                throw new Exception("Con el consumo ON + política iso=no, EffectiveViews debía poner IncludeIsometric=false.");

            // 90ª (cambio 3): la política uso-seccion=si HABILITA el planner de secciones
            // (solo dirección positiva; la oclusión del perfil se conserva).
            var secSi = new Policy("Doc:Family:Placa:uso-seccion", PolicyDomain.Document, "sección en Placa",
                "Familia=Placa", "uso-seccion", "seccion=si", 1.0, 1.0, 100, "mining",
                new[] { "Placa-01" }, 10, "1", PolicyState.Active);
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Policies =
                new PolicyRepository(new[] { isoNo, vistas4, secSi });
            var secciones = InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate
                .EffectiveSections(new InventorDrawingAutomation.Core.Rules.ProfileSectionConfig());
            if (!secciones.EnableSections || secciones.MaxSections < 1 || !secciones.RequireOcclusionSignal)
                throw new Exception("sección=sí debía habilitar secciones conservando el requisito de oclusión.");

            // sección=no NO toca el perfil (dirección negativa gated a su propia medida).
            var secNo = secSi with { Decision = "seccion=no" };
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Policies =
                new PolicyRepository(new[] { secNo });
            var conjunto = new InventorDrawingAutomation.Core.Rules.ProfileSectionConfig(EnableSections: true, MaxSections: 1);
            if (!InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EffectiveSections(conjunto).EnableSections)
                throw new Exception("sección=no jamás debía APAGAR las secciones de un perfil que las pide.");
        }
        finally
        {
            // RESET del gate estático al ESTADO POR DEFECTO (ON desde la 90ª; familia vacía).
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.EnableConsumption = true;
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Family = "";
            InventorDrawingAutomation.Core.VirtualDrafter.PolicyConsumptionGate.Policies =
                InventorDrawingAutomation.Core.Knowledge.PolicyRepository.Empty;
        }
    }

    // ── V7-I5: Layout Similarity desde el ADN de acotación ───────────────────────
    private static void LayoutSimilarity()
    {
        var set = DraftingDecisionExtractor.Extract(Hoja(
            Lin(1000, 0, 1000, -2, "1000"), Lin(90, 0, 90, -1, "90"),
            Dia(18, 13, 1, 1, "⌀18"), Dia(18, 15, 3, 1, "⌀18")));
        if (set.Layout is null)
            throw new Exception("El DraftingDecisionSet debía llevar el ADN de layout.");

        var identico = InventorDrawingAutomation.Core.Drafting.LayoutComparator.Compare(set.Layout, set.Layout);
        if (Math.Abs(identico.OverallPct - 100) > 0.01)
            throw new Exception($"Layout idéntico debía coincidir al 100%: {identico.ToText()}");

        // Un ADN con más cadenas coincide menos en el aspecto 'cadenas'.
        var otro = set.Layout with { ChainCount = set.Layout.ChainCount + 5 };
        var comp = InventorDrawingAutomation.Core.Drafting.LayoutComparator.Compare(set.Layout, otro);
        if (comp.OverallPct >= 100)
            throw new Exception("Con distinto nº de cadenas la coincidencia no debía ser 100.");
    }

    // ── I1: Engineering Reasoning — principal/secundaria por el grafo ────────────
    private static void EngineeringReasoning()
    {
        // Grafo: nodo 1 muy conectado (principal por grado), nodo 4 aislado comercial (secundaria),
        // nodo 5 aislado pero Estructura (principal por función portante).
        var nodes = new[]
        {
            new ProductNode(1, "Bastidor", ComponentType.MachinedPart, ComponentFunction.InterfazMontaje),
            new ProductNode(2, "Perfil A", ComponentType.MachinedPart, ComponentFunction.Estructura),
            new ProductNode(3, "Perfil B", ComponentType.MachinedPart, ComponentFunction.Estructura),
            new ProductNode(4, "Tornillo", ComponentType.Commercial, ComponentFunction.Comercial),
            new ProductNode(5, "Viga aislada", ComponentType.MachinedPart, ComponentFunction.Estructura),
        };
        var edges = new[]
        {
            new ProductEdge(1, 2, ProductRelationKind.Contact),
            new ProductEdge(1, 3, ProductRelationKind.Contact),
            new ProductEdge(2, 3, ProductRelationKind.Geometric),
        };
        var u = EngineeringReasoningEngine.Understand(new ProductGraph(nodes, edges));

        if (!u.PrincipalReferences.Contains(1))
            throw new Exception("El bastidor (más conectado) debía ser principal.");
        if (!u.PrincipalReferences.Contains(5))
            throw new Exception("La viga aislada pero de Estructura debía ser principal (función portante).");
        if (u.PrincipalReferences.Contains(4))
            throw new Exception("El tornillo comercial aislado debía ser secundaria.");
    }

    // ── EVOLUCION_IDES_REMANENTE §8/§9: Policy Extraction + Behaviour Score ──────
    private static void PoliticasYBehaviourScore()
    {
        // Policy Extraction: 10 placas con ⌀→Manufacturing → política Drafting con evidencia.
        var dataset = new List<FamilyDecisionSet>();
        for (var i = 0; i < 10; i++)
            dataset.Add(new FamilyDecisionSet("Placa",
                DraftingDecisionExtractor.Extract(HojaVistas(
                    View(0, "Frontal", ViewKind.Ortho, 0, 20, 0, 20, 1.0),
                    View(1, "ISO", ViewKind.Iso, 22, 32, 15, 25, 0.5)) with
                { Dimensions = new[] { Dia(18, 5, 5, 0, "⌀18") } })));

        var kb = DraftingPatternMiner.Mine(dataset);
        var repo = PolicyExtractor.FromKnowledgeBase(kb);
        if (repo.Policies.Count == 0)
            throw new Exception("Debía extraerse al menos una política de la knowledge base.");
        // Los patrones de VISTA (iso/nº vistas) → dominio Document.
        if (!repo.OfDomain(PolicyDomain.Document).Any(p => p.Decision.Contains("iso")))
            throw new Exception($"Debía haber una política de documento sobre iso: {repo.ToText()}");
        // Toda política lleva evidencia (familias) y prioridad.
        if (repo.Policies.Any(p => p.Evidence.Count == 0 || p.Priority < 0 || p.Priority > 100))
            throw new Exception("Toda política debía tener evidencia y prioridad 0-100.");
        // Resolve devuelve la de mayor prioridad; null si no aplica.
        if (repo.Resolve(PolicyDomain.Drafting, "no-existe") != null)
            throw new Exception("Resolve de un antecedente inexistente debía ser null.");

        // Behaviour Score: media de ejes presentes; un eje null no cuenta como 0.
        var full = new BehaviourScore(DocumentPct: 90, DraftingPct: 80, LayoutPct: 70);
        if (Math.Abs(full.OverallPct - 80) > 0.01)
            throw new Exception($"Behaviour global debía ser 80 (media de 90/80/70): {full.OverallPct}");
        var sinLayout = new BehaviourScore(DocumentPct: 90, DraftingPct: 80, LayoutPct: null);
        if (Math.Abs(sinLayout.OverallPct - 85) > 0.01)
            throw new Exception($"Sin layout, la media debía ser 85 (no diluir con 0): {sinLayout.OverallPct}");
    }

    private static ViewInfo View(int idx, string name, ViewKind kind, double x1, double x2, double y1, double y2, double scale) =>
        new(idx, name, kind, new LayoutBox(x1, x2, y1, y2), scale, Array.Empty<CurveInfo>());

    private static SheetSnapshot HojaVistas(params ViewInfo[] views) => new(
        new SheetInfo(new LayoutBox(0, 40, 0, 30), null, Array.Empty<LayoutBox>()),
        views, Array.Empty<DimensionInfo>());

    // ── PLAN_ACCION Fase 1/4: la firma de documento sale de las vistas ───────────
    private static void FirmaDeDocumento()
    {
        var doc = DocumentFingerprintExtractor.Extract(HojaVistas(
            View(0, "Frontal", ViewKind.Ortho, 0, 20, 0, 20, 1.0),   // principal (grande)
            View(1, "Superior", ViewKind.Ortho, 22, 32, 0, 10, 1.0),
            View(2, "ISO", ViewKind.Iso, 22, 32, 15, 25, 0.5),
            View(3, "Detalle A", ViewKind.Detail, 0, 6, 22, 28, 2.0)));

        if (doc.ViewCount != 4 || doc.OrthoCount != 2 || doc.DetailCount != 1 || doc.IsoCount != 1)
            throw new Exception($"Reparto de vistas incorrecto: {doc.Summary()}");
        if (!doc.HasIsometric)
            throw new Exception("Debía detectar la isométrica (ViewKind.Iso).");
        // La frontal (400) domina el área frente a superior/iso/detalle (100/100/36).
        if (doc.MainViewAreaPct < 60)
            throw new Exception($"La vista principal debía dominar el área: {doc.MainViewAreaPct}");
        if (Math.Abs(doc.ScaleModal - 1.0) > 0.001)
            throw new Exception($"La escala modal debía ser 1.0: {doc.ScaleModal}");

        // Detección de iso por NOMBRE aunque el tipo sea Ortho (respaldo para snapshots/vectores
        // anteriores a C2/E7; el lector COM ya tipifica la iso por la cámara).
        var porNombre = DocumentFingerprintExtractor.Extract(HojaVistas(
            View(0, "Frontal", ViewKind.Ortho, 0, 20, 0, 20, 1.0),
            View(1, "Vista Isometrica", ViewKind.Ortho, 22, 32, 15, 25, 0.5)));
        if (!porNombre.HasIsometric)
            throw new Exception("Debía detectar la iso por el nombre de la vista.");

        // C2/E7: la sección tipificada cuenta como sección, no como orto.
        var conSeccion = DocumentFingerprintExtractor.Extract(HojaVistas(
            View(0, "Frontal", ViewKind.Ortho, 0, 20, 0, 20, 1.0),
            View(1, "Sección A-A", ViewKind.Section, 22, 32, 0, 10, 1.0)));
        if (conSeccion.SectionCount != 1 || conSeccion.OrthoCount != 1 || conSeccion.ViewCount != 2)
            throw new Exception($"La sección tipificada debía contarse aparte: {conSeccion.Summary()}");
        if (!conSeccion.Summary().Contains("sección"))
            throw new Exception("El resumen debía mencionar la sección.");
    }

    // ── PLAN_ACCION Fase 11: Document Similarity ─────────────────────────────────
    private static void DocumentSimilarity()
    {
        var doc = DocumentFingerprintExtractor.Extract(HojaVistas(
            View(0, "Frontal", ViewKind.Ortho, 0, 20, 0, 20, 1.0),
            View(1, "ISO", ViewKind.Iso, 22, 32, 15, 25, 0.5)));

        var identico = DocumentComparator.Compare(doc, doc);
        if (Math.Abs(identico.OverallPct - 100) > 0.01)
            throw new Exception($"Documentos idénticos debían coincidir al 100%: {identico.ToText()}");

        // Sin isométrica en el generado (el delineante sí la tiene): cae el aspecto 'isométrica' a 0.
        var sinIso = DocumentFingerprintExtractor.Extract(HojaVistas(
            View(0, "Frontal", ViewKind.Ortho, 0, 20, 0, 20, 1.0),
            View(1, "Superior", ViewKind.Ortho, 22, 32, 15, 25, 1.0)));
        var comp = DocumentComparator.Compare(doc, sinIso);
        var isoAspect = comp.Aspects.Single(a => a.Aspect == "isométrica");
        if (isoAspect.CoincidencePct != 0)
            throw new Exception($"Sin iso en un lado, el aspecto isométrica debía ser 0: {comp.ToText()}");
        if (comp.OverallPct >= 100)
            throw new Exception("Con la iso distinta la coincidencia global no debía ser 100.");
    }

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
            new(1, "Detalle A", ViewKind.Detail, new LayoutBox(12, 18, 0, 6), 2.0, Array.Empty<CurveInfo>()),
        },
        dims);

    // ── Fase 1: cada cota se convierte en una decisión con sus campos ────────────
    private static void ExtractorDeDecisiones()
    {
        var set = DraftingDecisionExtractor.Extract(Hoja(
            Lin(1000, 0, 1000, -2, "1000"),          // envolvente: lejos del centro, la mayor
            Lin(90, 0, 90, -1, "90 ±0,1"),           // tolerada → crítica, categoría Inspection
            Dia(18, 13, 1, 1, "⌀18"),                // radial en el detalle
            Dia(18, 15, 3, 1, "⌀18")));              // repetido con la anterior → mismo grupo

        if (set.Decisions.Count != 4)
            throw new Exception($"Debía haber 4 decisiones: {set.Decisions.Count}");

        var envolvente = set.Decisions[0];
        if (envolvente.DimensionOrder != 1 || envolvente.Importance != DecisionImportance.Critical)
            throw new Exception($"La envolvente (1000) debía ser orden 1 y crítica: orden {envolvente.DimensionOrder}, {envolvente.Importance}");

        var tolerada = set.Decisions[1];
        if (tolerada.SemanticCategory != DimensionClassification.Inspection ||
            tolerada.Importance != DecisionImportance.Critical || !tolerada.Tags.Contains("tolerancia"))
            throw new Exception($"La cota ±0,1 debía ser Inspection/crítica/tolerancia: {tolerada.SemanticCategory}, {tolerada.Importance}");

        // Los dos ⌀18 comparten grupo (valor repetido).
        if (set.Decisions[2].GroupId is not int g2 || set.Decisions[3].GroupId != g2)
            throw new Exception("Los dos ⌀18 debían compartir GroupId (valor repetido).");

        // V4 v1: el datum (cara de referencia) se computa por posición del ancla.
        // La envolvente (1000, horizontal, ancla ref en x=0 < centro) mide desde la cara izquierda.
        if (envolvente.ReferenceGeometry != "cara-izquierda")
            throw new Exception($"La envolvente debía medir desde cara-izquierda: {envolvente.ReferenceGeometry}");
    }

    // ── Fase 3/4: el miner generaliza la categoría dominante por geometría ───────
    private static void MinerDePatrones()
    {
        // 10 placas: en todas, los ⌀ son de fabricación → patrón Selection ⌀→Manufacturing.
        var dataset = new List<FamilyDecisionSet>();
        for (var i = 0; i < 10; i++)
            dataset.Add(new FamilyDecisionSet("Placa",
                DraftingDecisionExtractor.Extract(Hoja(
                    Dia(18, 5, 5, 0, "⌀18"), Dia(20, 6, 6, 0, "⌀20")))));

        var kb = DraftingPatternMiner.Mine(dataset);
        var seleccionDiam = kb.OfType(DraftingPatternType.Selection)
            .FirstOrDefault(p => p.Key == "Diameter" && p.Value.Contains("Manufacturing"));
        if (seleccionDiam is null || seleccionDiam.Confidence < 0.99)
            throw new Exception($"Debía minarse ⌀→Manufacturing con confianza alta: {kb.ToText()}");

        // Debe existir el patrón GLOBAL y el de FAMILIA Placa.
        if (!kb.Patterns.Any(p => p.Scope == PatternScope.Global && p.Key == "Diameter") ||
            !kb.Patterns.Any(p => p.Scope == PatternScope.Family && p.Families.Contains("Placa")))
            throw new Exception("Debían existir patrones en ámbito Global Y Familia.");

        // Soporte insuficiente → sin patrones (grupos pequeños no especulan).
        var pocos = new List<FamilyDecisionSet>
        {
            new("Placa", DraftingDecisionExtractor.Extract(Hoja(Dia(18, 5, 5, 0, "⌀18")))),
        };
        if (DraftingPatternMiner.Mine(pocos).Patterns.Count != 0)
            throw new Exception("Con 1 plano no debía minarse ningún patrón (MinSupport).");
    }

    // ── Fase 8: QA de comportamiento contra los umbrales del §10 ─────────────────
    private static void QaDeComportamiento()
    {
        var firma = DecisionSignatureExtractor.Extract(Hoja(
            Lin(1000, 0, 1000, -2, "1000"), Lin(90, 0, 90, -1, "90"),
            Dia(18, 13, 1, 1, "⌀18"), Dia(18, 15, 3, 1, "⌀18")));

        // Idéntica → todos los ejes al 100 % → CUMPLE.
        var perfecto = BehaviourQualityAnalyzer.Evaluate(firma, firma);
        if (!perfecto.MeetsAll || perfecto.OverallPct < 99.99)
            throw new Exception($"Firmas idénticas debían cumplir todos los umbrales: {perfecto.Summary()}");

        // Degradar el orden (envolvente fuera 100→60): el eje "orden" baja de 90 → NO cumple.
        var desviado = firma with { EnvelopeOutsidePct = 60 };
        var reporte = BehaviourQualityAnalyzer.Evaluate(firma, desviado);
        var orden = reporte.Axes.Single(a => a.Axis == "orden");
        if (orden.Meets || reporte.MeetsAll)
            throw new Exception($"Con orden desviado el QA no debía cumplir: {reporte.Summary()}");
        if (!reporte.Failing.Any(a => a.Axis == "orden"))
            throw new Exception("El eje 'orden' debía aparecer entre los que fallan.");
    }

    // ── Fase 9/§10: agregado de coincidencia sobre un dataset ────────────────────
    private static void AgregadoDeComportamiento()
    {
        var firma = DecisionSignatureExtractor.Extract(Hoja(
            Lin(1000, 0, 1000, -2, "1000"), Lin(90, 0, 90, -1, "90"),
            Dia(18, 13, 1, 1, "⌀18"), Dia(18, 15, 3, 1, "⌀18")));

        var perfecto = BehaviourQualityAnalyzer.Evaluate(firma, firma);         // 100 %, cumple
        var flojo = BehaviourQualityAnalyzer.Evaluate(firma, firma with { EnvelopeOutsidePct = 60 }); // orden falla

        var agg = BehaviourQualityAnalyzer.Aggregate(new[] { perfecto, flojo });
        if (agg.PlanCount != 2)
            throw new Exception($"El agregado debía contar 2 planos: {agg.PlanCount}");
        if (agg.MeetingAll != 1)
            throw new Exception($"Solo 1 de los 2 planos cumple todos los §10: {agg.Summary()}");
        // La media del eje 'orden' = (100 + 60) / 2 = 80.
        var orden = agg.MeanAxes.Single(a => a.Axis == "orden");
        if (Math.Abs(orden.CoincidencePct - 80) > 0.01)
            throw new Exception($"La media del eje 'orden' debía ser 80: {orden.CoincidencePct}");
        if (BehaviourQualityAnalyzer.Aggregate(Array.Empty<BehaviourQualityReport>()).PlanCount != 0)
            throw new Exception("Agregar cero informes debía dar PlanCount 0 sin lanzar.");
    }
}
