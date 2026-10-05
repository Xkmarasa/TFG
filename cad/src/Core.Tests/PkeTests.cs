using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.DecisionMining;
using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Draftsman;
using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Pke;
using InventorDrawingAutomation.Core.Snapshot;
using InventorDrawingAutomation.Core.VirtualDrafter;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>PKE (PLAN_PROFESSIONAL_KNOWLEDGE_EXTRACTOR, 91ª): el contrato de hechos con
/// salvaguardas y la minería con umbral duro.</summary>
internal static class PkeTests
{
    public static void Run()
    {
        SalvaguardasDelHecho();
        MineriaConUmbralDuro();
        BundleInventario();
        CatalogoV2();
        ConsensoEntreModelos();
        NivelesDeConocimiento();
        ContextoYKnobs();
        HipotesisYObjetivo();
        GrafoDeConocimiento();
        NivelesDePlanoYRecetaDeVistas();
        ConocimientoDeTablas();
        ValidacionDeHechos();
        SaludDelCorpus();
        SenalDeGlobos();
        IdentidadDelCorpus();
        FamiliaDeCalibracion();
        RecetaDeVistasEnLaGeneracion();
        Console.WriteLine("Pruebas del ProfessionalKnowledgeExtractor (PKE K1/K2/K4 + v2 + v3 + v4): OK");
    }

    private static LlmFact F(string plano, string family, string q, string answer,
        double conf = 0.9, string[]? evidence = null, string? tipo = null) =>
        new(plano, family, q, answer, "razón", conf, evidence ?? new[] { "cotas 3×⌀18 alineadas" },
            PlanoType: tipo);

    private static void SalvaguardasDelHecho()
    {
        if (!F("p1", "Placa", "estrategia-acotacion", "baseline").IsValid)
            throw new Exception("Un hecho con confianza y evidencia debía ser válido.");
        if (F("p1", "Placa", "estrategia-acotacion", "baseline", evidence: Array.Empty<string>()).IsValid)
            throw new Exception("SIN evidencia citada el hecho debía rechazarse (salvaguarda del plan).");
        if (F("p1", "Placa", "estrategia-acotacion", "baseline", conf: 0).IsValid ||
            F("p1", "Placa", "estrategia-acotacion", "baseline", conf: 1.2).IsValid)
            throw new Exception("Confianza fuera de (0,1] debía rechazarse.");
        if (AnalysisQuestionSet.V1.Count != 6)
            throw new Exception("El catálogo v1 debía llevar las 6 preguntas del plan.");
    }

    private static void MineriaConUmbralDuro()
    {
        var facts = new List<LlmFact>();
        // 24 placas: 20 baseline + 4 chain → mayoría 83% con soporte 24 → patrón.
        for (var i = 0; i < 20; i++) facts.Add(F($"placa-{i}", "Placa", "estrategia-acotacion", "baseline"));
        for (var i = 0; i < 4; i++) facts.Add(F($"placa-x{i}", "Placa", "estrategia-acotacion", "chain"));
        // 10 soportes (por debajo de 20): JAMÁS generalizan aunque sean 100% consistentes.
        for (var i = 0; i < 10; i++) facts.Add(F($"soporte-{i}", "Soporte", "estrategia-acotacion", "baseline"));
        // Hechos inválidos: no cuentan ni para el soporte.
        for (var i = 0; i < 30; i++)
            facts.Add(F($"eje-{i}", "Eje", "estrategia-acotacion", "chain", evidence: Array.Empty<string>()));

        var patterns = FactMiner.Mine(facts);
        var placa = patterns.SingleOrDefault(p => p.Family == "Placa");
        if (placa == null || placa.Answer != "baseline" || placa.Support != 24 || Math.Abs(placa.Pct - 83.3) > 0.5)
            throw new Exception($"Placa debía dar baseline 83% de 24: {placa?.Summary() ?? "null"}");
        if (patterns.Any(p => p.Family == "Soporte"))
            throw new Exception("Soporte con 10 casos no debía generalizar (umbral decenas).");
        if (patterns.Any(p => p.Family == "Eje"))
            throw new Exception("30 hechos SIN evidencia no debían contar (salvaguarda antes de minar).");
        if (FactMiner.Rejected(facts).Count != 30)
            throw new Exception("Los 30 inválidos debían quedar auditados como rechazados.");

        // Ámbito FAMILIA×TIPO (91ª-ter): el criterio de fabricación no se diluye con el de
        // conjunto — 25 tolvas fabricación «chain» + 20 conjunto «baseline» → DOS patrones de
        // tipo (y el de familia entera no llega al 75% de consistencia: 25/45=56%).
        var porTipo = new List<LlmFact>();
        for (var i = 0; i < 25; i++) porTipo.Add(F($"tf{i}", "Tolvas", "estrategia-acotacion", "chain", tipo: "fabricacion"));
        for (var i = 0; i < 20; i++) porTipo.Add(F($"tc{i}", "Tolvas", "estrategia-acotacion", "baseline", tipo: "conjunto-montaje"));
        var patronesTipo = FactMiner.Mine(porTipo);
        if (patronesTipo.Any(p => p.PlanoType == null))
            throw new Exception("La familia entera (56% de consistencia) no debía generalizar.");
        if (patronesTipo.Count(p => p.PlanoType != null) != 2 ||
            patronesTipo.Single(p => p.PlanoType == "fabricacion").Answer != "chain" ||
            patronesTipo.Single(p => p.PlanoType == "conjunto-montaje").Answer != "baseline")
            throw new Exception("La partición por tipo debía dar los dos criterios separados.");

        // 92ª — distribuciones informativas: el 18/18 al 100% (soporte < 20) NO promueve pero
        // tampoco puede quedar escondido tras un «0 promovibles».
        var casi = new List<LlmFact>();
        for (var i = 0; i < 18; i++) casi.Add(F($"e{i}", "Estructuras", "cotas-eliminables", "repetidas-espejo"));
        if (FactMiner.Mine(casi).Count != 0)
            throw new Exception("18 casos jamás promueven (umbral de decenas).");
        var dist = FactMiner.Distributions(casi).Single();
        if (dist.Support != 18 || Math.Abs(dist.TopPct - 100) > 1e-9 || !dist.NearMiss)
            throw new Exception($"La distribución debía enseñar el 18/18 al 100% como candidato: {dist.Summary()}");
        var mayoria = FactMiner.Distributions(facts).Single(d => d.Family == "Placa" && d.PlanoType == null);
        if (mayoria.NearMiss)
            throw new Exception("Un patrón que YA promueve no es near-miss.");
        if (mayoria.RunnerUp == null || !mayoria.RunnerUp.StartsWith("chain"))
            throw new Exception($"El segundo en votos debía quedar citado: {mayoria.RunnerUp}");
    }

    private static void CatalogoV2()
    {
        if (AnalysisQuestionSetV2.Groups.Count != 15)
            throw new Exception("El catálogo debía llevar los 15 grupos A-O (v3: +L objetivo, +M oficio, +N vistas, +O tablas).");
        if (AnalysisQuestionSetV2.V2.Count != 75)
            throw new Exception($"El catálogo debía llevar 75 preguntas (5×15): {AnalysisQuestionSetV2.V2.Count}.");
        if (AnalysisQuestionSetV2.V2.Select(q => q.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 75)
            throw new Exception("Los ids del catálogo debían ser únicos.");
        foreach (var g in AnalysisQuestionSetV2.Groups)
            if (AnalysisQuestionSetV2.ByGroup(g.Key).Count != 5)
                throw new Exception($"El grupo {g.Key} debía tener 5 preguntas.");
        if (AnalysisQuestionSetV2.ByGroup("k").Any(q => !q.Id.StartsWith("k")))
            throw new Exception("ByGroup debía filtrar por prefijo de grupo.");
        if (AnalysisPass.Todas.Count != 6)
            throw new Exception("Las 6 pasadas del análisis (C3) debían estar catalogadas.");

        // v4/E5 (93ª) — el catálogo se PREGUNTA en orden causal. De los 541 hechos del K3, 0
        // llevaban cadena causal: el catálogo empezaba por las preguntas de etiqueta. No se
        // reordena el catálogo (sus ids los citan los hechos ya minados): se ordena el ORDEN.
        var causal = AnalysisQuestionSetV2.ByCausalPriority();
        if (causal.Count != AnalysisQuestionSetV2.V2.Count)
            throw new Exception("Reordenar no puede perder ni duplicar preguntas.");
        if (causal.Select(q => q.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != causal.Count)
            throw new Exception("El orden causal no puede repetir preguntas.");
        if (!causal[0].Id.StartsWith("l5-", StringComparison.OrdinalIgnoreCase))
            throw new Exception($"La primera debe ser el OBJETIVO dominante, no una etiqueta: {causal[0].Id}");
        var cabeza = causal.Take(AnalysisQuestionSetV2.CausalFirstIds.Count).Select(q => q.Id).ToList();
        if (!cabeza.Contains("n3-vista-principal-por-que") || !cabeza.Contains("a3-referencia-funcional"))
            throw new Exception("El porqué de la vista principal y de la referencia van en cabeza.");
        if (cabeza.Any(id => id.StartsWith("a1-", StringComparison.OrdinalIgnoreCase)))
            throw new Exception("«¿Qué referencia usa?» es índice, no contenido: no va en cabeza.");
    }

    private static void ConsensoEntreModelos()
    {
        var claude = new ModelOpinion("claude-fable-5", "cara-izquierda", 0.9, "superficie funcional");
        var gpt = new ModelOpinion("gpt-5", "Cara-Izquierda", 0.7, "todas las cotas parten de ella");
        var gptNo = new ModelOpinion("gpt-5", "cara-derecha", 0.8, "veo el datum a la derecha");

        if (!Consensus.TryAgree(new[] { claude, gpt }, out var acuerdo) || acuerdo != "cara-izquierda")
            throw new Exception("Dos modelos con la misma respuesta canónica debían dar consenso.");
        if (Consensus.TryAgree(new[] { claude, gptNo }, out _))
            throw new Exception("Respuestas distintas jamás son consenso.");
        if (Consensus.TryAgree(new[] { claude }, out _))
            throw new Exception("Una sola opinión jamás es consenso (doctrina del plan).");
        if (Consensus.TryAgree(new[] { claude, claude with { Confidence = 0.5 } }, out _))
            throw new Exception("Dos opiniones del MISMO modelo no son consenso (hace falta debate real).");

        var hecho = Consensus.ToConsensusFact("p1", "Placa", "a1-referencia-primaria",
            new[] { claude, gpt }, new[] { "datums izq4/der1" }, planoType: "fabricacion");
        if (hecho == null || !hecho.IsValid)
            throw new Exception("El hecho de consenso debía ser válido.");
        if (hecho.Source != "consenso:claude-fable-5+gpt-5")
            throw new Exception($"La fuente debía ser compuesta y ordenada: {hecho.Source}");
        if (Math.Abs(hecho.Confidence - 0.7) > 1e-9)
            throw new Exception("La confianza del consenso debía ser la MÍNIMA de las opiniones.");
        if (Consensus.ToConsensusFact("p1", "Placa", "a1", new[] { claude, gptNo }, new[] { "x" }) != null)
            throw new Exception("Sin acuerdo no se fabrica hecho.");
    }

    private static void NivelesDeConocimiento()
    {
        // Compatibilidad v1: los 541 hechos existentes deserializan sin campos v2 → Inference.
        if (F("p1", "Placa", "b1", "directa").Level != KnowledgeLevel.Inference)
            throw new Exception("El nivel por defecto debía ser Inference (compatibilidad v1).");
        var obs = F("p1", "Placa", "j1-duplicadas", "si") with { Level = KnowledgeLevel.Observation };
        if (!obs.IsValid)
            throw new Exception("Una Observation con evidencia debía ser válida.");
        var validado = F("p1", "Placa", "a1", "cara-izquierda") with { Level = KnowledgeLevel.Validated };
        if (validado.IsValid)
            throw new Exception("El conocimiento VALIDADO jamás entra como hecho (v4/E1: nace de la minería).");

        var conPorque = F("p1", "Placa", "a3-referencia-funcional", "si") with
        { WhyChain = new[] { "superficie mecanizada", "es la funcional", "las demás cotas dependen de ella" } };
        if (!conPorque.IsValid || conPorque.WhyChain!.Count != 3)
            throw new Exception("La WhyChain (C6) debía viajar con el hecho.");

        // v4/E1: el enunciado del conocimiento validado sale del PATRÓN minado — el antiguo
        // record `Principle` era ese mismo patrón con otra ropa (un nivel de más).
        var patron = new FactPattern("Placa", "a1-referencia-primaria", "cara-izquierda", 94.0, 50,
            0.9, new[] { "datums" }, "fabricacion");
        if (patron.Support != 50 || !patron.Statement().Contains("94%") || !patron.Statement().Contains("fabricacion"))
            throw new Exception($"El enunciado debía citar % y soporte del patrón: {patron.Statement()}");
    }

    private static void ContextoYKnobs()
    {
        const string csv = "Familia;Coste;Evaluaciones;Actualizado;Parametros;Referencia\n" +
            "Chapa;127.1;270;2026-07-20;layout.enable_comfort_depth=1|layout.pro_leader_high_cost=800;ref.csv\n" +
            "Eje;96.9;130;2026-07-27;pipeline.detail_target_sheet_fraction=0.5;ref.csv\n";
        var knobs = ContextBuilder.ParseKnobs(csv, "chapa");
        if (knobs == null || knobs.Count != 2 || knobs["layout.pro_leader_high_cost"] != "800")
            throw new Exception("Los knobs de la familia debían parsearse del CSV de calibración.");
        if (ContextBuilder.ParseKnobs(csv, "Tolvas") != null)
            throw new Exception("Familia sin perfil → null (el hueco se inventaría, no se inventa).");

        var bundle = new CaseBundle("p1", "Chapa", "a.idw", null, null, "a.idw.decisions.json", null);
        var ctx = new CaseContext(bundle, null, null, null, null, null, null, knobs, null);
        if (!ctx.DataReady || !ctx.DeltaReady)
            throw new Exception("Con decisions + knobs el contexto debía estar listo para el grupo K.");
        var faltas = ctx.MissingPieces();
        if (!faltas.Contains("qa") || !faltas.Contains("plano-generado") || faltas.Contains("knobs"))
            throw new Exception($"El inventario de huecos del contexto fallaba: {string.Join(",", faltas)}");
        if (new CaseContext(bundle, null, null, null, null, null, null, null, null).DeltaReady)
            throw new Exception("Sin knobs no hay delta sistema-vs-humano con sustancia.");
    }

    private static void HipotesisYObjetivo()
    {
        // D2 (v4/E1: ya no es un nivel, es el flag Speculative): 25 especulaciones idénticas
        // serían patrón si contaran — NO cuentan (ni Mine ni Distributions), pero son válidas,
        // se almacenan y quedan auditables.
        var hipotesis = new List<LlmFact>();
        for (var i = 0; i < 25; i++)
            hipotesis.Add(F($"h{i}", "Placa", "l1-objetivo-referencia", "minimizar-tolerancias")
                with { Speculative = true });
        if (!hipotesis[0].IsValid)
            throw new Exception("Una especulación con evidencia es un hecho VÁLIDO (solo que no minable).");
        if (hipotesis[0].Level != KnowledgeLevel.Inference)
            throw new Exception("v4/E1: la especulación es una Inference marcada, no un nivel aparte.");
        if (FactMiner.Mine(hipotesis).Count != 0)
            throw new Exception("25 especulaciones jamás promueven (especulación no es patrón).");
        if (FactMiner.Distributions(hipotesis).Count != 0)
            throw new Exception("Lo especulativo tampoco cuenta para las distribuciones.");
        if (FactMiner.Speculative(hipotesis).Count != 25)
            throw new Exception("Las 25 debían quedar auditables como especulativas.");

        // D1: el objetivo viaja con el hecho y tiene vocabulario canónico.
        var conObjetivo = F("p1", "Placa", "a1-referencia-primaria", "cara-izquierda")
            with { Objective = "minimizar-tolerancias" };
        if (!conObjetivo.IsValid || conObjetivo.Objective != "minimizar-tolerancias")
            throw new Exception("El Objective (v3/D1) debía viajar con el hecho.");
        if (ObjectiveVocabulary.Canonical.Count != 8 ||
            !ObjectiveVocabulary.Canonical.Contains("minimizar-tolerancias") ||
            !ObjectiveVocabulary.Canonical.Contains("economia-de-cotas"))
            throw new Exception("El vocabulario de objetivos debía estar catalogado.");
    }

    private static void GrafoDeConocimiento()
    {
        var hechos = new List<LlmFact>
        {
            F("pieza-1", "Estructuras", "a1-referencia-primaria", "cara-izquierda", tipo: "fabricacion")
                with { WhyChain = new[] { "superficie mecanizada", "las demás cotas dependen de ella" },
                       Objective = "minimizar-tolerancias" },
            F("pieza-2", "Estructuras", "a1-referencia-primaria", "cara-izquierda", tipo: "fabricacion"),
            F("pieza-1", "Estructuras", "b1-estrategia-acotacion", "directa"),
        };
        var grafo = KnowledgeGraph.FromFacts(hechos);

        // La decisión compartida CONVERGE: un solo nodo decision para las dos piezas.
        var decisionRef = grafo.Nodes.Single(n => n.Kind == "decision" &&
            n.Label == "a1-referencia-primaria=cara-izquierda");
        if (grafo.Edges.Count(e => e.To == decisionRef.Id && e.Relation == KnowledgeRelations.UsaReferencia) != 2)
            throw new Exception("Las dos piezas debían converger en el MISMO nodo de decisión.");
        if (!grafo.Edges.Any(e => e.From == grafo.Nodes.Single(n => n.Kind == "plano" &&
                n.Label == "pieza-1").Id && e.Relation == KnowledgeRelations.TieneEstrategia))
            throw new Exception("b1 debía mapear a tiene-estrategia.");

        // La cadena de porqués es una RUTA: decision → porque → motivo1 → porque → motivo2.
        var motivo1 = grafo.Nodes.Single(n => n.Kind == "motivo" && n.Label == "superficie mecanizada");
        var motivo2 = grafo.Nodes.Single(n => n.Kind == "motivo" && n.Label == "las demás cotas dependen de ella");
        if (!grafo.Edges.Any(e => e.From == decisionRef.Id && e.Relation == KnowledgeRelations.Porque && e.To == motivo1.Id) ||
            !grafo.Edges.Any(e => e.From == motivo1.Id && e.Relation == KnowledgeRelations.Porque && e.To == motivo2.Id))
            throw new Exception("La WhyChain debía encadenarse como ruta porque→porque.");
        if (!grafo.Edges.Any(e => e.From == decisionRef.Id && e.Relation == KnowledgeRelations.Objetivo))
            throw new Exception("El objetivo debía colgar de la decisión.");
        if (!grafo.Edges.Any(e => e.Relation == KnowledgeRelations.PerteneceA) ||
            !grafo.Edges.Any(e => e.Relation == KnowledgeRelations.EsTipo))
            throw new Exception("Plano→familia y plano→tipo debían estar en el grafo.");

        var top = KnowledgeGraph.FromFacts(hechos).TopDecisionPaths(3);
        if (top.Count == 0 || !top[0].Contains("×2") || !top[0].Contains("minimizar-tolerancias"))
            throw new Exception($"El camino más compartido debía citar ×2 y su objetivo: {top[0]}");
    }

    private static DocumentFingerprint Doc(
        int views, int ortho, int iso, int section, int detail,
        double scale = 0.1, double mainPct = 40, double occupation = 50,
        int tableCount = 0, string[]? tableSignatures = null, string[]? tableColumns = null) =>
        new(views, ortho, detail, iso, section, iso > 0, mainPct, occupation, 50, 50, scale,
            tableCount, tableSignatures, tableColumns, false);

    private static DraftingDecisionSet Set(DocumentFingerprint doc, int totalDims, string? ext = null) =>
        new(Array.Empty<DraftingDecision>(),
            new DecisionSignature(totalDims, 100, 0, 0, 0, 0, 0, 0, 0, 50, 0, 0),
            doc, null, ext);

    private static void NivelesDePlanoYRecetaDeVistas()
    {
        // D6 — los TRES niveles, cada uno por su señal (y jamás adivinando).
        var pieza = PlanoLevelClassifier.Classify("11543-10-507 Pletina", ".ipt", 9, null);
        if (pieza.Level != PlanoLevel.Fabricacion || pieza.Signal != "modelo:.ipt")
            throw new Exception("Un .ipt es plano de FABRICACIÓN por señal de modelo.");
        var conjunto = PlanoLevelClassifier.Classify("12659-20-300 Deposito", ".iam", 46, null);
        if (conjunto.Level != PlanoLevel.Conjunto)
            throw new Exception("Un .iam CON cotas es plano de conjunto (acotado).");
        var montaje = PlanoLevelClassifier.Classify("12659-20-300 Deposito", ".iam", 0, null);
        if (montaje.Level != PlanoLevel.Montaje || montaje.Confidence >= conjunto.Confidence)
            throw new Exception("Un .iam SIN cotas es montaje, con MENOS confianza (falta la señal de globos).");
        if (PlanoLevelClassifier.Classify("X_Despiece", ".iam", 30, null).Level != PlanoLevel.Montaje)
            throw new Exception("El sufijo _Despiece manda sobre las cotas (señal más fuerte).");
        if (PlanoLevelClassifier.Classify("X_Acotado", ".iam", 0, null).Level != PlanoLevel.Conjunto)
            throw new Exception("El sufijo _Acotado manda: es conjunto aunque no se lean cotas.");
        if (PlanoLevelClassifier.Classify("plano suelto", null, 12, null).Level != PlanoLevel.SinSenal)
            throw new Exception("Sin extensión de modelo NO se adivina el nivel.");
        if (PlanoLevel.ToLegacyType(PlanoLevel.Montaje) != "conjunto-montaje" ||
            PlanoLevel.ToLegacyType(PlanoLevel.Conjunto) != "conjunto-montaje")
            throw new Exception("La compatibilidad con la partición F25 v1 debía mantenerse.");

        // La FORMA canónica del documento (lo minable) y la fórmula (lo replicable).
        var recetaSecciones = ViewRecipe.From("p", "Depositos", PlanoLevel.Conjunto,
            Set(Doc(12, 6, 3, 2, 1, 0.05), 46))!;
        if (recetaSecciones.Shape != "multiseccion" || recetaSecciones.Formula != "o6+i3+s2+d1")
            throw new Exception($"Receta de vistas mal formada: {recetaSecciones.Shape} / {recetaSecciones.Formula}");
        if (ViewRecipe.From("p", "F", PlanoLevel.Fabricacion, Set(Doc(1, 1, 0, 0, 0), 0))!.Shape != "vista-unica")
            throw new Exception("Una sola vista es «vista-unica».");
        if (ViewRecipe.From("p", "F", PlanoLevel.Montaje, Set(Doc(4, 0, 4, 0, 0), 0))!.Shape != "solo-isometricas")
            throw new Exception("Cuatro isos sin ortogonales es «solo-isometricas» (lo que hace el motor).");
        if (ViewRecipe.From("p", "F", PlanoLevel.Fabricacion, Set(Doc(7, 7, 0, 0, 0), 23))!.Shape != "multivista-ortogonal")
            throw new Exception("Siete ortogonales es «multivista-ortogonal» (las chapas soporte).");

        // La minería: (familia × nivel) con soporte suficiente → prescripción replicable.
        var recetas = new List<ViewRecipe>();
        for (var i = 0; i < 9; i++)
            recetas.Add(ViewRecipe.From($"dep{i}", "Depositos", PlanoLevel.Conjunto,
                Set(Doc(12, 6, 3, 2, 1, 0.05), 46))!);
        for (var i = 0; i < 5; i++) // por debajo del soporte: no generaliza
            recetas.Add(ViewRecipe.From($"tol{i}", "Tolvas", PlanoLevel.Fabricacion,
                Set(Doc(4, 3, 1, 0, 0), 5))!);
        recetas.Add(ViewRecipe.From("x", "Otros", PlanoLevel.SinSenal, Set(Doc(3, 2, 1, 0, 0), 4))!);

        var patrones = ViewRecipeMiner.Mine(recetas);

        // CRIT-E (93ª-sexies): el minado emite la receta de CADA estrato con soporte — la fina y
        // la general —, porque el consumidor coge la más específica que aplique y DEGRADA sola.
        // La histórica (familia × nivel, ambos ejes finos a null) tiene que seguir estando.
        var dep = patrones.SingleOrDefault(p => p.Family == "Depositos" && !p.EsFina);
        if (dep == null || dep.Level != PlanoLevel.Conjunto || dep.ModalShape != "multiseccion" ||
            dep.Support != 9 || dep.MedianOrtho != 6 || dep.MedianSection != 2)
            throw new Exception($"La receta HISTÓRICA de Depósitos×conjunto no salió: {dep?.Prescription ?? "null"}");

        // Y la FINA por complejidad también: 46 cotas es banda «alta», y ese estrato tiene los
        // mismos 9 casos. Es la que el consumidor preferirá cuando la pieza traiga su ficha.
        var depFina = patrones.FirstOrDefault(p => p.Family == "Depositos" && p.EsFina);
        if (depFina == null || depFina.Complejidad != "alta" || depFina.Support != 9)
            throw new Exception($"Debía existir también la receta por ESTRATO: {depFina?.StratumKey ?? "null"}");
        if (Math.Abs(dep.PctConSeccion - 100) > 1e-9 || Math.Abs(dep.MedianDimensions - 46) > 1e-9)
            throw new Exception("La prescripción debía llevar % con sección y cotas medianas.");
        if (patrones.Any(p => p.Family == "Tolvas"))
            throw new Exception("5 casos no llegan al soporte mínimo (8).");
        if (patrones.Any(p => p.Level == PlanoLevel.SinSenal))
            throw new Exception("Los planos sin señal de nivel JAMÁS entran a la receta.");

        // El DELTA de receta humano↔motor (D4): el conocimiento accionable.
        var humano = ViewRecipe.From("dep", "Depositos", PlanoLevel.Conjunto, Set(Doc(12, 6, 3, 2, 1, 0.05), 46))!;
        var motor = ViewRecipe.From("dep", "Depositos", PlanoLevel.Conjunto, Set(Doc(4, 0, 4, 0, 0, 0.087), 0))!;
        var delta = ViewRecipeMiner.Delta(humano, motor);
        if (!delta[0].StartsWith("forma:") || !delta.Any(d => d.StartsWith("secciones:")) ||
            !delta.Any(d => d.StartsWith("cotas:")))
            throw new Exception($"El delta debía abrir por la FORMA y citar secciones y cotas: {string.Join(" | ", delta)}");
    }

    private static void ConocimientoDeTablas()
    {
        // D7 — la rejilla 3×3 sobre el borde de hoja.
        // LayoutBox = (MinX, MaxX, MinY, MaxY). Hoja A-algo 90×60, cajetín abajo a la derecha.
        var borde = new LayoutBox(0, 90, 0, 60);
        var bom = new TableInfo(TableKind.PartsList, new LayoutBox(70, 88, 5, 25),
            new[] { "ELEMENTO", "CTDAD", "Nº DE PIEZA", "DESCRIPCIÓN" }, 12, "LISTA DE PIEZAS");
        var cajetin = new LayoutBox(60, 90, 0, 8);
        var vistas = new[] { new LayoutBox(5, 55, 10, 50) };

        var colocacion = TablePlacementClassifier.Classify(bom, borde, cajetin, vistas);
        if (colocacion.Zone != TableZone.InfDer || colocacion.Signature != "partslist@inf-der")
            throw new Exception($"La BOM debía quedar en inf-der: {colocacion.Signature}");
        if (colocacion.OverlapsViews)
            throw new Exception("Esa BOM no pisa las vistas (el delineante las respeta).");
        if (!colocacion.AboveTitleBlock)
            throw new Exception("La BOM sobre el cajetín debía detectarse (el patrón clásico).");
        if (TablePlacementClassifier.Zone(bom.Box, null) != TableZone.SinBorde)
            throw new Exception("Sin borde no hay zona: se declara, no se inventa.");
        var pisando = TablePlacementClassifier.Classify(
            bom with { Box = new LayoutBox(10, 40, 15, 30) }, borde, cajetin, vistas);
        if (!pisando.OverlapsViews)
            throw new Exception("Una tabla encima de una vista debía marcarse como que la pisa.");

        // La receta del plano: forma canónica + columnas (la INFORMACIÓN).
        var receta = TableRecipe.From("p1", "Depositos", PlanoLevel.Montaje,
            new[] { bom }, borde, cajetin, vistas);
        if (receta.Shape != "partslist@inf-der" || receta.TableCount != 1 ||
            !receta.Columns.Contains("DESCRIPCIÓN"))
            throw new Exception($"La receta de tablas no capturó forma+columnas: {receta.Shape}");
        if (TableRecipe.From("p2", "F", PlanoLevel.Fabricacion, Array.Empty<TableInfo>(), borde, null,
                Array.Empty<LayoutBox>()).Shape != "sin-tablas")
            throw new Exception("Un plano sin tablas debía decirlo explícitamente.");

        // La minería por (familia × nivel).
        var recetas = new List<TableRecipe>();
        for (var i = 0; i < 8; i++)
            recetas.Add(TableRecipe.From($"m{i}", "Depositos", PlanoLevel.Montaje,
                new[] { bom }, borde, cajetin, vistas));
        var patron = TableRecipeMiner.Mine(recetas).Single();
        if (patron.ModalShape != "partslist@inf-der" || Math.Abs(patron.PctConTabla - 100) > 1e-9)
            throw new Exception($"El patrón de tablas no salió: {patron.Prescription}");
        if (!patron.ColumnasFrecuentes.Any(c => c.StartsWith("Nº DE PIEZA")) ||
            !patron.ZonasFrecuentes.Any(z => z.StartsWith("partslist@inf-der")))
            throw new Exception($"La prescripción debía citar columnas y zonas: {patron.Prescription}");

        // Sin señal de tablas (JSON anteriores a D7): 0%, jamás un invento.
        var sinTablas = TableRecipeMiner.Mine(Enumerable.Range(0, 8)
            .Select(i => TableRecipe.From($"s{i}", "Tolvas", PlanoLevel.Fabricacion,
                Array.Empty<TableInfo>(), borde, null, vistas)).ToList()).Single();
        if (sinTablas.PctConTabla != 0 || sinTablas.ColumnasFrecuentes.Count != 0)
            throw new Exception("Sin tablas leídas, la receta debe quedar vacía y declararlo.");
    }

    private static void BundleInventario()
    {
        var completo = new CaseBundle("p1", "Placa", "a.idw", "a.pdf", "a.ipt", "a.decisions.json", "a.features.csv");
        if (completo.MissingPieces().Count != 0 || !completo.DataReady)
            throw new Exception("Bundle completo: nada ausente y listo para análisis.");

        var soloDatos = new CaseBundle("p2", "Placa", "b.idw", null, null, "b.decisions.json", null);
        if (!soloDatos.DataReady || !soloDatos.MissingPieces().Contains("pdf"))
            throw new Exception("Sin PDF sigue siendo analizable en modo solo-datos, con el hueco inventariado.");
        if (new CaseBundle("p3", "Placa", "c.idw", null, null, null, null).DataReady)
            throw new Exception("Sin decisions.json no hay análisis posible.");
    }

    private static Dictionary<string, IReadOnlyList<FactDigest>> Uno(string id, FactDigest d) =>
        new() { [id] = new[] { d } };

    /// <summary>D7b (92ª-nonies) — el GLOBO como señal de nivel. La tabla no discrimina (está en
    /// el 93-100% de TODOS los planos, medido); el globo sí.</summary>
    private static void SenalDeGlobos()
    {
        DocumentFingerprint Doc(int? globos, int tablas = 1) =>
            new(4, 3, 0, 1, 0, true, 50, 20, 50, 50, 0.1, TableCount: tablas, BalloonCount: globos);

        // .iam CON globos → montaje, aunque también tenga cotas (identifica componentes).
        var conGlobos = PlanoLevelClassifier.Classify("X", ".iam", 12, Doc(9));
        if (conGlobos.Level != PlanoLevel.Montaje || conGlobos.Signal != "modelo:.iam+globos")
            throw new Exception($"Con globos, un .iam es un despiece/montaje: {conGlobos.Signal}");
        if (conGlobos.Confidence < 0.9)
            throw new Exception("La señal de globos es fuerte: confianza ≥0,9.");

        // .iam SIN globos y con cotas → conjunto acotado, ahora con las dos señales de acuerdo.
        var acotado = PlanoLevelClassifier.Classify("X", ".iam", 12, Doc(0));
        if (acotado.Level != PlanoLevel.Conjunto || acotado.Signal != "modelo:.iam+cotas+sin-globos")
            throw new Exception($"Sin globos y con cotas es conjunto acotado: {acotado.Signal}");

        // Ni globos ni cotas: no identifica ni posiciona → se DECLARA sin señal (el caso AIRPUSH,
        // que antes caía en «montaje» por descarte e inflaba un nivel vacío).
        var ninguno = PlanoLevelClassifier.Classify("X", ".iam", 0, Doc(0));
        if (ninguno.Level != PlanoLevel.SinSenal)
            throw new Exception($"Sin globos ni cotas no se decide por descarte: {ninguno.Level}");

        // COMPATIBILIDAD: los decisions.json anteriores a D7b no traen globos (null) → regla vieja.
        var viejo = PlanoLevelClassifier.Classify("X", ".iam", 0, Doc(null));
        if (viejo.Level != PlanoLevel.Montaje || viejo.Signal != "modelo:.iam+sin-cotas")
            throw new Exception($"Sin señal de globos manda la regla histórica: {viejo.Signal}");
        var viejoConCotas = PlanoLevelClassifier.Classify("X", ".iam", 5, Doc(null));
        if (viejoConCotas.Level != PlanoLevel.Conjunto || viejoConCotas.Confidence != 0.75)
            throw new Exception("Sin globos leídos, el conjunto mantiene su confianza histórica.");

        // El nombre explícito sigue mandando por encima de todo.
        if (PlanoLevelClassifier.Classify("A_Acotado", ".iam", 0, Doc(20)).Level != PlanoLevel.Conjunto)
            throw new Exception("El sufijo del nombre es la señal más fuerte: la declara el autor.");
    }

    /// <summary>93ª — el puente pedido por el usuario: la receta de vistas de los planos de
    /// FABRICACIÓN llega a la generación. Con los números REALES medidos sobre los 176.</summary>
    private static void RecetaDeVistasEnLaGeneracion()
    {
        ViewRecipePattern R(string fam, string nivel, int vistas, double pctIso, double pctSeccion = 0) =>
            new(fam, nivel, "forma", 50, 39, vistas, 2, 1, 0, 0, 0.2, 50, 15, pctSeccion, 0, pctIso, 9);

        // Estructuras×fabricación: iso al 49 % — ni sí ni no. El conocimiento NO manda y el
        // perfil decide; forzarlo en cualquier dirección sería inventar (es el caso real).
        var ambiguo = ViewRecipeStrategy.ToDecision(R("Estructuras", PlanoLevel.Fabricacion, 3, 49));
        if (ambiguo.IncludeIsometric != null)
            throw new Exception("Un 49 % de isométricas no es criterio: debe devolver null.");
        if (ambiguo.RecommendedViewCount != 3)
            throw new Exception("El nº de vistas sale de la MEDIANA de la receta.");

        // Tolvas×fabricación: iso al 88 % → el delineante SIEMPRE la pone.
        if (ViewRecipeStrategy.ToDecision(R("Tolvas", PlanoLevel.Fabricacion, 4, 88)).IncludeIsometric != true)
            throw new Exception("Con un 88 % de isométricas la decisión es sí.");
        // Y una familia que casi nunca la usa → no.
        if (ViewRecipeStrategy.ToDecision(R("X", PlanoLevel.Fabricacion, 3, 10)).IncludeIsometric != false)
            throw new Exception("Con un 10 % la decisión es no.");

        // Sección: SOLO dirección positiva (misma regla que la 90ª) — un porcentaje bajo jamás
        // apaga nada sin su propia medida.
        if (ViewRecipeStrategy.ToDecision(R("Tolvas", PlanoLevel.Conjunto, 6, 88, pctSeccion: 88)).IncludeSection != true)
            throw new Exception("Un 88 % de secciones habilita el planner.");
        if (ViewRecipeStrategy.ToDecision(R("Tolvas", PlanoLevel.Fabricacion, 4, 88, pctSeccion: 17)).IncludeSection != null)
            throw new Exception("Un porcentaje bajo de secciones NO apaga nada (null, no false).");

        // El NIVEL manda: la misma familia da recetas distintas y no se mezclan.
        var recetas = new[] { R("Estructuras", PlanoLevel.Fabricacion, 3, 49), R("Estructuras", PlanoLevel.Conjunto, 4, 82) };
        if (ViewRecipeStrategy.Decide(recetas, "Estructuras", PlanoLevel.Conjunto)?.IncludeIsometric != true)
            throw new Exception("El conjunto de Estructuras SÍ lleva iso (82 %) — el nivel manda sobre la familia.");
        if (ViewRecipeStrategy.Decide(recetas, "Estructuras", PlanoLevel.Montaje) != null)
            throw new Exception("Sin receta para ese nivel no se decide nada (cae al escalón siguiente).");
        if (ViewRecipeStrategy.Decide(recetas, "Desconocida", PlanoLevel.Fabricacion) != null)
            throw new Exception("Sin receta para esa familia tampoco se inventa.");
    }

    /// <summary>PKE-P3 (92ª-nonies) — familia de PLANO (proyecto) y familia de CALIBRACIÓN
    /// (geometría) son ejes distintos: se resuelve lo que tiene señal y se declara lo que falta.</summary>
    private static void FamiliaDeCalibracion()
    {
        // .iam: soldado y atornillado se ven IGUAL en el plano, y la diferencia importa
        // (Estructura tiene perfil calibrado; Conjunto no).
        var iam = CalibrationFamilyResolver.FromDrawing(".iam");
        if (iam.Resolved || iam.MissingSignal?.Contains("SOLDADURA") != true)
            throw new Exception($"Un .iam sin señal de soldadura no se resuelve, se declara: {iam.MissingSignal}");
        if (CalibrationFamilyResolver.FromDrawing(".iam", isWeldment: true).Family != PartFamily.Estructura ||
            CalibrationFamilyResolver.FromDrawing(".iam", isWeldment: false).Family != PartFamily.Conjunto)
            throw new Exception("Con la señal de soldadura, el .iam sí se resuelve.");

        // .ipt: Placa/Eje/Brida/Soporte salen de PROPORCIONES, y la caja no viaja en el .idw.
        var ipt = CalibrationFamilyResolver.FromDrawing(".ipt");
        if (ipt.Resolved || ipt.MissingSignal?.Contains("caja envolvente") != true)
            throw new Exception($"Un .ipt sin caja no se resuelve: {ipt.MissingSignal}");
        if (CalibrationFamilyResolver.FromDrawing(".ipt", isSheetMetal: true).Family != PartFamily.Chapa)
            throw new Exception("La chapa sí se resuelve sin geometría (es tipo de documento).");

        if (CalibrationFamilyResolver.FromDrawing(null).MissingSignal?.Contains("modelo emparejado") != true)
            throw new Exception("Sin modelo, lo que falta es el emparejado (F25).");

        // Los perfiles vigentes NO cubren Conjunto: un plano de conjunto no tiene knobs con los
        // que compararse aunque su familia se resuelva. Es el otro medio bloqueo del grupo K.
        var perfiles = new[] { "Chapa", "Eje", "Estructura", "Placa", "Soporte" };
        if (!CalibrationFamilyResolver.HasProfile(PartFamily.Estructura, perfiles) ||
            CalibrationFamilyResolver.HasProfile(PartFamily.Conjunto, perfiles))
            throw new Exception("HasProfile debe reflejar los perfiles REALES, no el vocabulario entero.");

        // ── P3b (93ª-sexies): con la FICHA DEL MODELO leída, lo que antes se declaraba faltante
        //    se RESUELVE — y por las mismas reglas que usa el generador (PartFamilyClassifier).
        var placa = new ModelCard("P010", ".ipt", 800, 600, 8, IsSheetMetal: false);
        if (CalibrationFamilyResolver.FromModelCard(placa).Family != PartFamily.Placa)
            throw new Exception("Una pieza plana (800×600×8) debía resolverse como Placa con su ficha.");

        var eje = new ModelCard("E01", ".ipt", 1200, 40, 40, IsSheetMetal: false);
        if (CalibrationFamilyResolver.FromModelCard(eje).Family != PartFamily.Eje)
            throw new Exception("Una pieza esbelta de sección compacta debía resolverse como Eje.");

        var soldado = new ModelCard("S01", ".iam", 2000, 1000, 500, IsWeldment: true);
        if (CalibrationFamilyResolver.FromModelCard(soldado).Family != PartFamily.Estructura)
            throw new Exception("Un .iam SOLDADO debía resolverse como Estructura con su ficha.");
        var atornillado = soldado with { Name = "C01", IsWeldment = false };
        if (CalibrationFamilyResolver.FromModelCard(atornillado).Family != PartFamily.Conjunto)
            throw new Exception("Un .iam NO soldado debía resolverse como Conjunto.");

        // La ficha INCOMPLETA no inventa: sigue declarando la señal que falta.
        var sinCaja = new ModelCard("X", ".ipt", IsSheetMetal: false);
        if (sinCaja.HasBox || CalibrationFamilyResolver.FromModelCard(sinCaja).Resolved)
            throw new Exception("Una ficha sin caja no puede resolver la familia por geometría.");
        var sinSoldadura = new ModelCard("Y", ".iam");
        if (CalibrationFamilyResolver.FromModelCard(sinSoldadura).MissingSignal?.Contains("SOLDADURA") != true)
            throw new Exception("Un .iam con ficha pero sin señal de soldadura debe seguir declarándola.");
        // Sin ficha en absoluto: comportamiento PREVIO exacto (cae a FromDrawing).
        if (CalibrationFamilyResolver.FromModelCard(null, ".ipt").MissingSignal?.Contains("caja envolvente") != true)
            throw new Exception("Sin ficha, el resolutor debe comportarse como antes.");

        // El índice empareja por NOMBRE (la clave del corpus) y ante duplicados gana la MÁS COMPLETA.
        var indice = new ModelCardIndex(new[] { new ModelCard("P010", ".ipt"), placa });
        if (indice.Find("P010.idw")?.HasBox != true)
            throw new Exception("El índice debía quedarse con la ficha más completa y emparejar por nombre.");
    }

    /// <summary>D7c (92ª-nonies) — el nombre de plano no es clave única: 36 de los 227 repiten
    /// denominación. Las COPIAS exactas no son casos nuevos; los homónimos distintos sí.</summary>
    private static void IdentidadDelCorpus()
    {
        DocumentFingerprint Doc(int vistas, int cotas) =>
            new(vistas, vistas - 1, 0, 1, 0, true, 50, 20, 50, 50, 0.1, BalloonCount: cotas);

        var a = CorpusIdentity.ContentSignature("11543-10-150 Pilar", Doc(4, 0), 11);
        var copia = CorpusIdentity.ContentSignature("11543-10-150 PILAR", Doc(4, 0), 11);
        var gemelo = CorpusIdentity.ContentSignature("11543-10-150 Pilar", Doc(5, 0), 15);
        if (a != copia) throw new Exception("La misma copia (aunque cambie mayúsculas) es el MISMO plano.");
        if (a == gemelo) throw new Exception("Dos homónimos con contenido distinto son planos DISTINTOS.");

        var items = new[] { "p1", "p1", "p2", "p1", "p3" };
        var limpio = CorpusIdentity.WithoutExactCopies(items, s => s, out var quitadas);
        if (limpio.Count != 3 || quitadas != 2 || limpio[0] != "p1" || limpio[2] != "p3")
            throw new Exception("Quitar copias conserva el ORDEN y la primera aparición (determinismo).");

        // Sin firma de documento tampoco se inventa: el nº de cotas sigue distinguiendo.
        if (CorpusIdentity.ContentSignature("x", null, 5) == CorpusIdentity.ContentSignature("x", null, 6))
            throw new Exception("Sin documento, el nº de cotas debe seguir separando planos.");
    }

    /// <summary>v4/E3 — el validador de HECHOS: la salvaguarda deja de ser formal («¿trae
    /// evidencia?») y pasa a ser material («¿la evidencia es CIERTA?»).</summary>
    private static void ValidacionDeHechos()
    {
        var digest = new FactDigest("p1", "Estructuras", "fabricacion",
            DimensionCount: 68,
            Views: new[] { 8, 4, 3, 0, 1 },
            DimensionTokens: new[] { "L366,7:g0", "L24:C", "L140:g1", "R12" },
            Datums: new Dictionary<string, int> { ["cara-inferior"] = 5, ["cara-izquierda"] = 3 },
            Metrics: new Dictionary<string, double> { ["cad"] = 24, ["rep"] = 32 },
            TableCount: 2, TableSignatures: new[] { "partslist@inf-der" });
        var digests = Uno("p1", digest);

        // Evidencia CIERTA (la cota existe aunque el analista trunque el decimal) → Aceptado.
        var bueno = F("p1", "Estructuras", "b1-estrategia", "directa", evidence: new[] { "L366:g0", "n68", "cad24%" });
        var v1 = KnowledgeValidator.ValidateFacts(new[] { bueno }, digests).Single();
        if (v1.Verdict != PolicyVerdict.Aceptada || v1.VerifiedEvidence != 3)
            throw new Exception($"Evidencia verdadera debía aceptarse con 3 comprobaciones: {v1.Summary()}");

        // Cota INVENTADA → rechazado (y el digest no está truncado, así que la ausencia prueba).
        var inventado = F("p1", "Estructuras", "c1-cotas-funcionales", "envolvente", evidence: new[] { "L999" });
        if (KnowledgeValidator.ValidateFacts(new[] { inventado }, digests).Single().Verdict != PolicyVerdict.Rechazada)
            throw new Exception("Una cota que no existe en el plano debía RECHAZAR el hecho.");

        // Cota real citada como CRÍTICA sin serlo → rechazado (la comprobación fina del plan).
        var falsaCritica = F("p1", "Estructuras", "c5-cota-critica", "L140", evidence: new[] { "L140:C" });
        if (KnowledgeValidator.ValidateFacts(new[] { falsaCritica }, digests).Single().Verdict != PolicyVerdict.Rechazada)
            throw new Exception("Citar como crítica una cota que no lo es debía rechazarse.");

        // Nº de cotas o métrica falsos → rechazado.
        var cuentaFalsa = F("p1", "Estructuras", "m2-densidad", "adecuada", evidence: new[] { "n40" });
        if (KnowledgeValidator.ValidateFacts(new[] { cuentaFalsa }, digests).Single().Verdict != PolicyVerdict.Rechazada)
            throw new Exception("Un recuento de cotas falso debía rechazarse.");

        // Contradicción SEMÁNTICA: invocar detalles donde el plano no tiene ninguno.
        var sinDetalles = digest with { Views = new[] { 4, 3, 0, 1, 0 } };
        var conDetalle = F("p1", "Estructuras", "h1-cuando-detalle", "zona-densa-en-detalle", evidence: new[] { "n68" });
        var v2 = KnowledgeValidator.ValidateFacts(new[] { conDetalle }, Uno("p1", sinDetalles)).Single();
        if (v2.Verdict != PolicyVerdict.Rechazada)
            throw new Exception($"Invocar detalles inexistentes debía rechazarse: {v2.Summary()}");

        // Digest TRUNCADO («+28mas»): la ausencia ya no prueba nada → no verificable, no falso.
        var truncado = digest with { DimensionTokens = new[] { "L366,7:g0", "+28mas" } };
        var v3 = KnowledgeValidator.ValidateFacts(new[] { F("p1", "Estructuras", "c1", "envolvente", evidence: new[] { "L999" }) },
            Uno("p1", truncado)).Single();
        if (v3.Verdict != PolicyVerdict.Aceptada)
            throw new Exception("Con el digest recortado, la ausencia de una cota NO puede rechazar (honestidad).");

        // HOMÓNIMOS (92ª-octies, falso positivo MEDIDO en la primera ejecución real): 36 de los
        // 227 planos comparten nombre con otro de carpeta distinta. Un hecho cierto para UNO de
        // ellos no puede rechazarse por no encajar en el otro.
        var gemelo = digest with { Views = new[] { 4, 3, 0, 1, 0 }, DimensionCount = 17, DimensionTokens = new[] { "L1" } };
        var deOtroGemelo = F("p1", "Estructuras", "b3-secuencia", "multivista-por-caras",
            evidence: new[] { "v[8,4,3,0,1]", "n68" });
        var homonimos = new Dictionary<string, IReadOnlyList<FactDigest>> { ["p1"] = new[] { gemelo, digest } };
        var v5 = KnowledgeValidator.ValidateFacts(new[] { deOtroGemelo }, homonimos).Single();
        if (v5.Verdict != PolicyVerdict.Aceptada || !v5.Checks.Any(c => c.StartsWith("homónimos")))
            throw new Exception($"Con homónimos manda la MEJOR coincidencia, y debe declararse: {v5.Summary()}");

        // Sin digest: no evaluable, jamás optimista ni pesimista → se acepta y se declara.
        var v4 = KnowledgeValidator.ValidateFacts(new[] { bueno }).Single();
        if (v4.Verdict != PolicyVerdict.Aceptada || !v4.Checks.Any(c => c.Contains("no evaluable")))
            throw new Exception("Sin digest el hecho pasa, pero la validación debe DECLARAR que no evaluó.");

        // Coherencia: dos respuestas distintas a la misma pregunta del mismo plano → provisional.
        var a = F("p1", "Estructuras", "a1-referencia", "cara-izquierda", evidence: new[] { "datums izq3" });
        var b = F("p1", "Estructuras", "a1-referencia", "cara-inferior", evidence: new[] { "datums inf5" });
        var vs = KnowledgeValidator.ValidateFacts(new[] { a, b }, digests);
        if (vs.Any(v => v.Verdict != PolicyVerdict.Provisional))
            throw new Exception("Dos respuestas distintas a la misma pregunta no pueden ser ambas ciertas.");

        // Objetivo fuera del vocabulario canónico → provisional (normativa).
        var raro = F("p1", "Estructuras", "l5-objetivo", "cara-izquierda", evidence: new[] { "n68" })
            with { Objective = "hacerlo-bonito" };
        if (KnowledgeValidator.ValidateFacts(new[] { raro }, digests).Single().Verdict != PolicyVerdict.Provisional)
            throw new Exception("Un objetivo fuera del vocabulario canónico debía quedar provisional.");

        // Solo los ACEPTADOS entran a minar.
        var aceptados = KnowledgeValidator.Accepted(
            new[] { bueno, inventado }, KnowledgeValidator.ValidateFacts(new[] { bueno, inventado }, digests));
        if (aceptados.Count != 1 || aceptados[0].Answer != "directa")
            throw new Exception("Accepted debía dejar fuera el hecho con evidencia falsa.");
    }

    /// <summary>v4/E5 — la métrica de salud: «se ha clasificado mucho y explicado poco» tenía
    /// razón y ahora se mide en cada minado.</summary>
    private static void SaludDelCorpus()
    {
        var facts = new List<LlmFact>();
        for (var i = 0; i < 8; i++) facts.Add(F($"p{i}", "Placa", "a1", "cara-izquierda"));
        facts.Add(F("p8", "Placa", "a1", "cara-izquierda") with
        { WhyChain = new[] { "es la cara mecanizada", "reduce acumulación" }, Objective = "minimizar-tolerancias" });
        facts.Add(F("p9", "Placa", "a1", "cara-izquierda", evidence: Array.Empty<string>())); // inválido

        var salud = FactMiner.Health(facts);
        if (salud.Valid != 9 || salud.WithWhy != 1 || salud.WithObjective != 1)
            throw new Exception($"La salud debía contar 9 válidos con 1 causal y 1 con objetivo: {salud.Summary()}");
        if (Math.Abs(salud.WhyPct - 100.0 / 9) > 0.01)
            throw new Exception("El % causal se deriva del denominador, nunca se guarda suelto.");
        if (CorpusHealth.TargetPct != 60)
            throw new Exception("El listón del próximo análisis (v4/E5) es el 60%.");
    }
}
