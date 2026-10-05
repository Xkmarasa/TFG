using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.DecisionMining;
using InventorDrawingAutomation.Core.Drafting;
using InventorDrawingAutomation.Core.Draftsman;
using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Pke;
using InventorDrawingAutomation.Core.VirtualDrafter;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// PLAN_CRITERIO_DEL_DELINEANTE fases E y D (93ª-sexies, desbloqueadas por P3b): el estrato como
/// objeto, el minado con degradación EXPLÍCITA, el detector de contradicciones y el delta de
/// criterio con su priorización. Los casos usan los números REALES medidos en el corpus.
/// </summary>
internal static class CriterioDelineanteTests
{
    public static void Run()
    {
        EstratoDeclaraSusCiegos();
        DegradacionEsExplicita();
        MinadoBuscaElMasEspecificoConSoporte();
        ContradiccionesNoSePromedian();
        DeltaDeCriterioPrioriza();
        RecetaPorEstratoDegrada();
        ProductorReproduceLosDeltasMedidos();
        ProductorNoInventaNiComparaCiegos();
        MineroDeDocumentoEmiteEstratoYLoDeclara();
        MinerosRestantesEmitenEstrato();
        PresupuestoDeCotasVieneDeLaReceta();
        Console.WriteLine("Pruebas del CRITERIO del delineante (CRIT-E/CRIT-D + productor + estrato): OK");
    }

    // ── MINEROS-ESTRATO en los otros tres mineros (93ª-septies) ─────────────────────────────
    private static void MinerosRestantesEmitenEstrato()
    {
        // 1. PlanPatternMiner: dos estratos de la misma familia con criterio OPUESTO de iso.
        // 24 simples CON iso + 8 complejas SIN ella: la familia dice «sí» al 75 % (justo el listón)
        // y el estrato de las complejas dice «no» al 100 % — el promedio contra el criterio real.
        var casos = new List<Learning.DrawingCase>();
        for (var i = 0; i < 24; i++)
            casos.Add(Caso($"CH{i}", "Tolvas", ".ipt", cotas: 5, iso: true));
        for (var i = 0; i < 8; i++)
            casos.Add(Caso($"PL{i}", "Tolvas", ".ipt", cotas: 45, iso: false));

        // El estrato se define por la COMPLEJIDAD (bandas medidas: ≤10 simple, ≤40 media, resto alta).
        var planPatterns = Learning.PlanPatternMiner.Mine(casos, stratumOf: c =>
            $"Tolvas×fabricacion×{ComplexityBands.Of(c.Class.DimensionCount)}");
        if (!planPatterns.Any(p => p.EsFino))
            throw new Exception("PlanPatternMiner debe emitir patrones de ESTRATO cuando se le da la clave.");
        if (planPatterns.Any(p => p.EsFino && p.Stratum == null))
            throw new Exception("Un patrón fino sin estrato declarado mentiría sobre su alcance.");
        var contrad = Learning.PlanPatternMiner.Contradicciones(planPatterns);
        if (contrad.Count == 0)
            throw new Exception("Dos estratos con iso opuesta DEBEN salir como contradicción.");

        // Sin la clave, el minero se comporta EXACTAMENTE como antes (solo familia).
        if (Learning.PlanPatternMiner.Mine(casos).Any(p => p.EsFino))
            throw new Exception("Sin `stratumOf`, el minero no puede emitir nada de estrato.");

        // 2. DecisionMiningEngine: perfiles por estrato además de por familia.
        var entradas = new List<(string Family, FeatureVector Vector)>();
        for (var i = 0; i < 9; i++) entradas.Add(("Tolvas", Vector(detalles: 1)));
        for (var i = 0; i < 9; i++) entradas.Add(("Tolvas", Vector(detalles: 0)));
        var perfiles = DecisionMiningEngine.Mine(entradas, stratumOf: e =>
            e.Vector.TryGet("vistas_detalle", out var d) && d >= 1 ? "Tolvas×con-detalle" : "Tolvas×sin-detalle");
        if (!perfiles.Any(p => p.EsFino))
            throw new Exception("DecisionMiningEngine debe emitir perfiles de ESTRATO.");
        if (perfiles.Count(p => !p.EsFino) != 1)
            throw new Exception("El perfil de familia debe seguir emitiéndose una sola vez (compatibilidad).");
        if (DecisionMiningEngine.Mine(entradas).Any(p => p.EsFino))
            throw new Exception("Sin clave de estrato, DecisionMiningEngine se comporta como antes.");
    }

    // ── Presupuesto de cotas POR RECETA del estrato (93ª-septies, Fase 1 del plan de acotado) ──
    private static void PresupuestoDeCotasVieneDeLaReceta()
    {
        var recetas = new List<ViewRecipePattern>
        {
            // Estructuras×Chapa×simple: el delineante pone 2 cotas (mediana MEDIDA del corpus).
            new("Estructuras", PlanoLevel.Fabricacion, "vista-unica", 61, 13,
                1, 1, 0, 0, 0, 0.05, 100, 15, 8, 0, 38, 2, "Chapa", "simple"),
        };

        var previoConsumo = PolicyConsumptionGate.EnableConsumption;
        var previoBudget = PolicyConsumptionGate.EnableRecipeBudget;
        var previasRecetas = PolicyConsumptionGate.ViewRecipes;
        var previaFamilia = PolicyConsumptionGate.Family;
        try
        {
            PolicyConsumptionGate.EnableConsumption = true;
            PolicyConsumptionGate.ViewRecipes = recetas;
            PolicyConsumptionGate.Family = "Estructuras";
            // La ficha del modelo es la que fija los ejes finos: una chapa con 3 rasgos = simple.
            PolicyConsumptionGate.CurrentPartCard =
                new ModelCard("P", ".ipt", 800, 600, 3, IsSheetMetal: true, CircularFeatures: 3, InteriorFeatures: 0);

            // Flag OFF: el techo es el de siempre, aunque la receta diga otra cosa.
            PolicyConsumptionGate.EnableRecipeBudget = false;
            if (PolicyConsumptionGate.EffectiveDimensionBudget(120, PlanoLevel.Fabricacion) != 120)
                throw new Exception("Con el flag OFF el presupuesto NO puede cambiar (idéntico por construcción).");

            // Flag ON: manda la mediana medida del estrato.
            PolicyConsumptionGate.EnableRecipeBudget = true;
            if (PolicyConsumptionGate.EffectiveDimensionBudget(120, PlanoLevel.Fabricacion) != 2)
                throw new Exception("Con el flag ON el presupuesto es la mediana del estrato (2), no el techo general.");

            // Sin receta para ese estrato (otra familia): cae al techo general, nunca a un inventado.
            PolicyConsumptionGate.Family = "Depositos";
            if (PolicyConsumptionGate.EffectiveDimensionBudget(120, PlanoLevel.Fabricacion) != 120)
                throw new Exception("Sin receta del estrato, el presupuesto NO se inventa: cae al techo general.");
        }
        finally
        {
            PolicyConsumptionGate.EnableConsumption = previoConsumo;
            PolicyConsumptionGate.EnableRecipeBudget = previoBudget;
            PolicyConsumptionGate.ViewRecipes = previasRecetas;
            PolicyConsumptionGate.Family = previaFamilia;
            PolicyConsumptionGate.CurrentPartCard = null;
        }
    }

    private static Learning.DrawingCase Caso(string id, string familia, string ext, int cotas, bool iso) =>
        new(id,
            new Learning.PieceClass(familia, ext, cotas, iso ? 4 : 3, 0, 0, iso ? 1 : 0),
            new Learning.AcotationPlan(
                MainViewName: "Frontal",
                UsedViewNames: new[] { "Frontal" },
                UnusedStandardViews: Array.Empty<string>(),
                UsesIso: iso, UsesSection: false, UsesDetail: false,
                PrimaryDatum: "cara-inferior", SecondaryDatum: null,
                Scheme: Learning.AcotationScheme.Baseline, DetailDimensionPct: 0));

    private static FeatureVector Vector(int detalles) =>
        new(new Dictionary<string, double>
        {
            ["vistas_detalle"] = detalles,
            ["escala_principal"] = 0.1,
            ["cotas_en_detalle_pct"] = detalles > 0 ? 20 : 0,
            ["densidad_anotaciones_pct"] = 10,
        });

    // ── MINEROS-ESTRATO (93ª-septies): el minero que alimenta politicas.json, por estrato ────────
    // El caso es el MEDIDO: la misma chapa simple lleva iso en Tolvas y no en Estructuras, así que
    // el patrón de familia es el promedio de dos criterios. Aquí, dentro de UNA familia, el estrato
    // fino contradice a su familia — y esa contradicción es el criterio que la mezcla escondía.
    private static void MineroDeDocumentoEmiteEstratoYLoDeclara()
    {
        FamilyDecisionSet Plano(string nombre, string tipo, string compl, bool iso, int vistas)
        {
            var doc = new DocumentFingerprint(vistas, vistas - (iso ? 1 : 0), 0, iso ? 1 : 0, 0,
                iso, 50, 30, 50, 50, 0.1);
            var estrato = new CorpusStratum("interno", "Tolvas", PlanoLevel.Fabricacion, tipo, null, compl);
            return new FamilyDecisionSet("Tolvas",
                new DraftingDecisionSet(Array.Empty<DraftingDecision>(), Firma(9, 50), doc), nombre, estrato);
        }

        // 12 chapas con iso + 8 placas sin ella: la familia sale «iso=sí» al 60 % (justo el umbral
        // de confianza) y cada estrato al 100 % — el promedio contra el criterio real.
        var dataset = new List<FamilyDecisionSet>();
        for (var i = 0; i < 12; i++) dataset.Add(Plano($"CH{i}", "Chapa", "simple", iso: true, vistas: 4));
        for (var i = 0; i < 8; i++) dataset.Add(Plano($"PL{i}", "Placa", "media", iso: false, vistas: 2));

        var kb = DraftingPatternMiner.Mine(dataset);

        // 1. Los patrones de FAMILIA siguen ahí, exactamente como antes (compatibilidad).
        var familia = kb.Patterns.FirstOrDefault(p =>
            p.Scope == PatternScope.Family && p.Key == "uso-isometrica");
        if (familia == null)
            throw new Exception("El patrón de FAMILIA debe seguir emitiéndose: es el comportamiento previo.");
        if (familia.Stratum != null || familia.EsFino)
            throw new Exception("Un patrón de familia no lleva estrato — si lo llevara, mentiría sobre su alcance.");

        // 2. Y ahora también los de ESTRATO, declarando el suyo.
        var chapa = kb.Patterns.FirstOrDefault(p =>
            p.EsFino && p.Key == "uso-isometrica" && p.Stratum!.Contains("Chapa", StringComparison.Ordinal));
        var placa = kb.Patterns.FirstOrDefault(p =>
            p.EsFino && p.Key == "uso-isometrica" && p.Stratum!.Contains("Placa", StringComparison.Ordinal));
        if (chapa?.Value != "iso=si" || placa?.Value != "iso=no")
            throw new Exception("Cada estrato debe emitir SU respuesta, no el promedio de la familia.");

        // 3. La contradicción se detecta y se reporta: es el criterio de aceptación del paso.
        var contradicciones = DraftingPatternMiner.Contradicciones(kb);
        if (contradicciones.Count == 0)
            throw new Exception("Dos estratos con respuestas opuestas DEBEN salir como contradicción.");

        // 4. Las políticas de estrato viven en un contexto propio: ningún consumidor previo las ve.
        var repo = Knowledge.PolicyExtractor.FromKnowledgeBase(kb);
        var deEstrato = repo.Policies.Where(p => p.Context.StartsWith("Estrato=", StringComparison.Ordinal)).ToList();
        if (deEstrato.Count == 0)
            throw new Exception("Las políticas de estrato deben persistirse con su contexto propio.");
        var comoAntes = repo.Resolve(Knowledge.PolicyDomain.Document, "uso-isometrica", "Familia=Tolvas");
        if (comoAntes == null || comoAntes.Context != "Familia=Tolvas")
            throw new Exception("La resolución de siempre (por familia) NO puede cambiar de resultado.");

        // 5. Con el flag OFF la decisión es la de la FAMILIA aunque se pase el estrato (idéntico por
        //    construcción); con el flag ON gana la del estrato — el A/B es una línea.
        var estratoChapa = new CorpusStratum("interno", "Tolvas", PlanoLevel.Fabricacion, "Chapa", null, "simple");
        var previo = PolicyConsumptionGate.EnableStratumPolicies;
        try
        {
            PolicyConsumptionGate.EnableStratumPolicies = false;
            var conFlagOff = DocumentStrategyEngine.Decide(repo, "Tolvas", estratoChapa);
            var sinEstrato = DocumentStrategyEngine.Decide(repo, "Tolvas");
            if (conFlagOff.IncludeIsometric != sinEstrato.IncludeIsometric ||
                conFlagOff.RecommendedViewCount != sinEstrato.RecommendedViewCount)
                throw new Exception("Con el flag OFF, pasar el estrato NO puede cambiar nada.");

            PolicyConsumptionGate.EnableStratumPolicies = true;
            var placaEstrato = new CorpusStratum("interno", "Tolvas", PlanoLevel.Fabricacion, "Placa", null, "media");
            var decChapa = DocumentStrategyEngine.Decide(repo, "Tolvas", estratoChapa);
            var decPlaca = DocumentStrategyEngine.Decide(repo, "Tolvas", placaEstrato);
            if (decChapa.IncludeIsometric != true || decPlaca.IncludeIsometric != false)
                throw new Exception("Con el flag ON, cada estrato debe recibir SU decisión (chapa sí, placa no).");
            if (decChapa.RecommendedViewCount == decPlaca.RecommendedViewCount)
                throw new Exception("El nº de vistas también debe partirse por estrato (4 vs 2).");
        }
        finally { PolicyConsumptionGate.EnableStratumPolicies = previo; }
    }

    // ── E.2: un eje sin señal va NULL y se DECLARA — jamás se rellena por descarte ──────────
    private static void EstratoDeclaraSusCiegos()
    {
        // Sin ficha del modelo (el estado ANTES de P3b): tipo de pieza ciego.
        var sinFicha = CorpusStratumBuilder.Build("Estructuras", "fabricacion");
        if (sinFicha.TipoPieza != null)
            throw new Exception("Sin ficha del modelo, el tipo de pieza debe quedar CIEGO, no adivinado.");
        if (!sinFicha.EjesCiegos.Contains("tipo-pieza"))
            throw new Exception("El eje ciego debe DECLARARSE, no callarse.");

        // Con ficha (P3b): el mismo estrato resuelve el tipo por la MISMA regla del generador.
        var placa = new ModelCard("P010", ".ipt", 800, 600, 8, IsSheetMetal: false);
        var conFicha = CorpusStratumBuilder.Build("Estructuras", "fabricacion", placa, numeroCotas: 9);
        if (conFicha.TipoPieza != "Placa")
            throw new Exception($"Con ficha, el tipo debía resolverse a Placa (fue {conFicha.TipoPieza}).");
        if (conFicha.Complejidad != "simple")
            throw new Exception("9 cotas es la banda SIMPLE (mediana de fabricación medida: 5,5-9).");
        if (conFicha.Especificidad <= sinFicha.Especificidad)
            throw new Exception("Un estrato con más ejes resueltos debe ser MÁS específico.");
    }

    // ── E.3: la degradación suelta un eje cada vez, del más fino al más grueso ──────────────
    private static void DegradacionEsExplicita()
    {
        var completo = new CorpusStratum("interno", "Tolvas", "fabricacion", "Chapa", "Corte", "media", "ISO");
        var cadena = completo.CadenaDeDegradacion().ToList();

        if (cadena[0] != completo) throw new Exception("La cadena empieza por el estrato de partida.");
        if (cadena[1].Norma != null) throw new Exception("La NORMA es el primer eje que cae.");
        if (cadena[2].Complejidad != null) throw new Exception("Después cae la complejidad.");
        if (cadena[3].Proceso != null) throw new Exception("Después el proceso.");
        if (cadena[4].TipoPieza != null) throw new Exception("Y por último el tipo de pieza.");

        // El SUELO es (fuente × familia × nivel): por debajo se mezclarían niveles, que es
        // exactamente lo que la 92ª-ter demostró que DILUYE el criterio.
        var suelo = cadena[^1];
        if (suelo.Familia != "Tolvas" || suelo.Nivel != "fabricacion" || suelo.Degradar() != null)
            throw new Exception("El suelo de la degradación es (fuente × familia × nivel).");
    }

    // ── E.3: el patrón se emite en el estrato más específico CON soporte, y lo declara ──────
    private static void MinadoBuscaElMasEspecificoConSoporte()
    {
        var obs = new List<StratifiedObservation>();

        // 10 chapas de Tolvas×fabricación que seccionan (soporte suficiente en el estrato FINO).
        for (var i = 0; i < 10; i++)
            obs.Add(new StratifiedObservation($"T{i}",
                new CorpusStratum("interno", "Tolvas", "fabricacion", "Chapa"), "uso-seccion", "si"));

        // 3 placas de la misma familia y nivel: NO alcanzan soporte en su estrato fino.
        for (var i = 0; i < 3; i++)
            obs.Add(new StratifiedObservation($"P{i}",
                new CorpusStratum("interno", "Tolvas", "fabricacion", "Placa"), "uso-seccion", "no"));

        var patrones = StratifiedMiner.Mine(obs);

        var chapa = patrones.FirstOrDefault(p => p.Stratum.TipoPieza == "Chapa" && p.QuestionId == "uso-seccion");
        if (chapa == null || chapa.Answer != "si" || chapa.Support != 10)
            throw new Exception("Las chapas tenían soporte en su estrato FINO: el patrón sale ahí, sin degradar.");
        if (chapa.Degradaciones.Count != 0)
            throw new Exception("Con soporte en el estrato de partida NO debe haber degradación.");

        // Las placas degradan al estrato (familia × nivel), donde sí hay 13 observaciones — y el
        // patrón resultante DECLARA que soltó el eje «tipo-pieza».
        var placa = patrones.FirstOrDefault(p =>
            p.Stratum.TipoPieza == null && p.QuestionId == "uso-seccion");
        if (placa == null)
            throw new Exception("Sin soporte fino, el minero debe degradar y emitir en el estrato general.");
        if (!placa.Degradaciones.Contains("tipo-pieza"))
            throw new Exception("La degradación debe DEJAR CONSTANCIA del eje que soltó.");
        if (!placa.Stratum.EjesCiegos.Contains("tipo-pieza"))
            throw new Exception("El patrón degradado no puede mentir sobre su alcance.");
    }

    // ── E.4: dos estratos que difieren en UN eje y responden distinto = señal, no ruido ─────
    private static void ContradiccionesNoSePromedian()
    {
        var chapa = new CorpusStratum("interno", "Tolvas", "fabricacion", "Chapa");
        var placa = new CorpusStratum("interno", "Tolvas", "fabricacion", "Placa");

        var patrones = new List<StratifiedPattern>
        {
            new(chapa, "uso-seccion", "si", 37, 42, Array.Empty<string>()),
            new(placa, "uso-seccion", "no", 9, 10, Array.Empty<string>()),
        };

        var contradicciones = StratifiedMiner.FindContradictions(patrones);
        if (contradicciones.Count != 1)
            throw new Exception($"Debía detectarse 1 contradicción, hubo {contradicciones.Count}.");
        if (contradicciones[0].EjeQueLasSepara != "tipo-pieza")
            throw new Exception("La contradicción debe señalar el EJE que separa a los dos estratos.");

        // Dos estratos que difieren en VARIOS ejes no señalan a ninguno: no es contradicción útil.
        var otro = new CorpusStratum("interno", "Estructuras", "montaje", "Placa");
        var difusas = StratifiedMiner.FindContradictions(new List<StratifiedPattern>
        {
            new(chapa, "uso-seccion", "si", 37, 42, Array.Empty<string>()),
            new(otro, "uso-seccion", "no", 9, 10, Array.Empty<string>()),
        });
        if (difusas.Count != 0)
            throw new Exception("Difiriendo en varios ejes no se puede culpar a ninguno: no es contradicción.");
    }

    // ── V-recetas v2 POR ESTRATO: la más específica manda y degrada sola ────────────────────
    // El caso REAL medido por `--minar-estratificado`: la misma chapa simple es 1-2 vistas sin
    // sección en Estructuras y 3-4 CON sección en Tolvas. Una receta por familia miente a las dos.
    private static void RecetaPorEstratoDegrada()
    {
        ViewRecipePattern R(string fam, string? tipo, string? compl, int vistas, double pctSeccion) =>
            new(fam, PlanoLevel.Fabricacion, "multivista-ortogonal", 80, 20,
                vistas, vistas, 0, 0, 0, 0.1, 45, 40, pctSeccion, 0, 0, 8, tipo, compl);

        var recetas = new List<ViewRecipePattern>
        {
            R("Estructuras", null, null, 3, 49),               // la histórica: el 49 % ambiguo
            R("Estructuras", "Chapa", "simple", 2, 12),        // el estrato fino: NO secciona
            R("Estructuras", "Chapa", null, 3, 40),
            R("Tolvas", "Chapa", "simple", 4, 88),             // misma pieza, otra familia: SÍ
        };

        // Con los dos ejes: gana la receta FINA de su familia.
        var estr = ViewRecipeStrategy.Find(recetas, "Estructuras", PlanoLevel.Fabricacion, "Chapa", "simple");
        if (estr?.MedianViews != 2 || estr.PctConSeccion > 25)
            throw new Exception("Con tipo y complejidad debía ganar la receta FINA (2 vistas, sin sección).");

        var tol = ViewRecipeStrategy.Find(recetas, "Tolvas", PlanoLevel.Fabricacion, "Chapa", "simple");
        if (tol?.MedianViews != 4 || tol.PctConSeccion < 75)
            throw new Exception("La MISMA pieza en otra familia debía dar la otra receta (4 vistas, con sección).");

        // Sin complejidad: degrada a (familia × nivel × tipo).
        var media = ViewRecipeStrategy.Find(recetas, "Estructuras", PlanoLevel.Fabricacion, "Chapa", null);
        if (media?.MedianViews != 3 || media.Complejidad != null)
            throw new Exception("Sin complejidad debía degradar al estrato de tipo, no saltar a la histórica.");

        // Sin ficha alguna: la HISTÓRICA — comportamiento previo EXACTO, nunca sin receta.
        var hist = ViewRecipeStrategy.Find(recetas, "Estructuras", PlanoLevel.Fabricacion, null, null);
        if (hist == null || hist.EsFina)
            throw new Exception("Sin ejes finos debe caer a la receta histórica (familia × nivel).");

        // Y la decisión resultante distingue de verdad: la fina prescribe sección, la de Estructuras no.
        var dTol = ViewRecipeStrategy.Decide(recetas, "Tolvas", PlanoLevel.Fabricacion, "Chapa", "simple");
        var dEst = ViewRecipeStrategy.Decide(recetas, "Estructuras", PlanoLevel.Fabricacion, "Chapa", "simple");
        if (dTol?.IncludeSection != true)
            throw new Exception("Tolvas×Chapa×simple secciona al 88 %: la decisión debe prescribirlo.");
        if (dEst?.IncludeSection == true)
            throw new Exception("Estructuras×Chapa×simple NO secciona (12 %): jamás debe prescribirse.");
    }

    // ── D: el delta explicado, con «ningún knob lo expresa» como resultado de primera clase ──
    private static void DeltaDeCriterioPrioriza()
    {
        var estrato = new CorpusStratum("interno", "Depositos", "conjunto");

        // El caso REAL que dio origen a D9: motor 0 cotas, humano 46.
        var d9 = new CriterionDelta(
            "12659-20-300", estrato, DeltaAspect.Cotas,
            "o0+i4+s0+d0, 0 cotas", "o6+i3+s2+d1, 46 cotas",
            "el conjunto se acota en la vista general (posiciones de bocas)",
            CriterionDelta.SinMecanismo,
            new[] { "delta medido ×3: Depósito, Tolva, Soportación" },
            CriterionDeltaRanker.Magnitude(0, 46));

        // Uno pequeño y con knob conocido.
        var menor = new CriterionDelta(
            "P018", new CorpusStratum("interno", "14142-9077-301", "fabricacion"), DeltaAspect.Cotas,
            "2 cotas", "8 cotas", "el delineante acota todo lo que se fabrica",
            "pipeline.dimension_budget_limit", Array.Empty<string>(),
            CriterionDeltaRanker.Magnitude(2, 8));

        if (!d9.PideMecanismoNuevo || menor.PideMecanismoNuevo)
            throw new Exception("«ningún knob lo expresa» debe distinguirse de un knob concreto.");

        var ranked = CriterionDeltaRanker.Rank(new[] { menor, d9 });
        if (ranked[0].PlanoId != "12659-20-300")
            throw new Exception("El delta de MAYOR magnitud (0 vs 46) debe encabezar la prioridad.");

        // La magnitud es una RAZÓN: 0-vs-2 separa más que 44-vs-46, aunque la resta sea igual.
        if (CriterionDeltaRanker.Magnitude(0, 2) <= CriterionDeltaRanker.Magnitude(44, 46))
            throw new Exception("La magnitud debe ser relativa, no la diferencia absoluta.");

        // Los candidatos a mecanismo se agrupan por la DECISIÓN, que es lo que abre tanda propia.
        var candidatos = CriterionDeltaRanker.CandidatosAMecanismo(new[] { d9, menor });
        if (candidatos.Count != 1 || candidatos[0].Casos != 1)
            throw new Exception("Solo el delta sin mecanismo es candidato, agrupado por su decisión.");
    }

    // ── CRIT-D PRODUCTOR (93ª-septies): los deltas que se escribían A MANO, ahora emitidos ────
    // Los tres casos son los MEDIDOS en `delta-criterio-nocturna.md`: P008 del 14142 (fabricación),
    // el Depósito 12659 (conjunto, origen de D9) y la Soportación 11543 (montaje con globos).
    private static void ProductorReproduceLosDeltasMedidos()
    {
        // P008: humano 5 vistas (4 orto, 1 sección) y 17 cotas; motor 2 vistas con iso y 4 cotas.
        var p008Humano = Set(cotas: 17, vistas: 5, orto: 4, iso: 0, seccion: 1);
        var p008Motor = Set(cotas: 4, vistas: 2, orto: 1, iso: 1, seccion: 0);
        var fabricacion = CorpusStratumBuilder.Build("14142-9077-301", PlanoLevel.Fabricacion);

        var deltasP008 = CriterionDeltaProducer.Produce("P008", fabricacion, p008Motor, p008Humano);

        // DELTA-1: acota de menos en fabricación, y NINGÚN knob lo expresa (no es de filtro).
        var d1 = deltasP008.FirstOrDefault(d => d.Aspecto == DeltaAspect.Cotas);
        if (d1 == null || !d1.PideMecanismoNuevo)
            throw new Exception("DELTA-1: el déficit de cotas en fabricación no lo expresa ningún knob.");
        if (!d1.DecisionQueLoExplica.Contains("acota TODO", StringComparison.Ordinal))
            throw new Exception("El delta debe llevar la DECISIÓN medida, no solo el número.");
        if (!d1.Evidencia.Any(e => e.Contains("DELTA-1", StringComparison.Ordinal)))
            throw new Exception("La evidencia debe citar la regla del catálogo que lo explicó.");

        // DELTA-2: la iso de más SÍ tiene knob (V-recetas) — no puede salir como «sin mecanismo».
        var d2 = deltasP008.FirstOrDefault(d => d.Aspecto == DeltaAspect.Vistas &&
                                                d.QueHizoElMotor.StartsWith("iso", StringComparison.Ordinal));
        if (d2 == null || d2.PideMecanismoNuevo)
            throw new Exception("DELTA-2: la iso en pieza tiene knob conocido (V-recetas / E9).");

        // DELTA-3: la sección que el humano hace y el motor no.
        if (deltasP008.All(d => d.Aspecto != DeltaAspect.Secciones))
            throw new Exception("DELTA-3: la sección de la pieza con geometría interior debe salir.");

        // DELTA-4 (D9): el conjunto humano concentra 46 cotas; el motor reparte y pone 7.
        var deposito = CriterionDeltaProducer.Produce(
            "12659-20-300",
            CorpusStratumBuilder.Build("Depositos", PlanoLevel.Conjunto),
            Set(cotas: 7, vistas: 5, orto: 4, iso: 1, seccion: 0),
            Set(cotas: 46, vistas: 12, orto: 6, iso: 3, seccion: 2, detalles: 2, tablas: 4));
        var d4 = deposito.FirstOrDefault(d => d.Aspecto == DeltaAspect.Cotas);
        if (d4 == null || !d4.PideMecanismoNuevo ||
            !d4.DecisionQueLoExplica.Contains("VISTA GENERAL", StringComparison.Ordinal))
            throw new Exception("DELTA-4: el conjunto se acota en la vista general (D9), sin mecanismo hoy.");

        // DELTA-5: el montaje humano identifica con globos; el motor los separa del acotado.
        var soportacion = CriterionDeltaProducer.Produce(
            "11543-30-200",
            CorpusStratumBuilder.Build("Soportaciones", PlanoLevel.Montaje),
            Set(cotas: 9, vistas: 3, orto: 3, iso: 0, seccion: 0, globos: 0),
            Set(cotas: 10, vistas: 4, orto: 3, iso: 1, seccion: 0, globos: 18, tablas: 1));
        var d5 = soportacion.FirstOrDefault(d => d.Aspecto == DeltaAspect.Globos);
        if (d5 == null || d5.PideMecanismoNuevo)
            throw new Exception("DELTA-5: los globos del montaje tienen mecanismo declarado (Fase II).");

        // La prioridad es por RECORRIDO: nada con menos magnitud puede quedar por encima, y a
        // igualdad manda el que pide mecanismo nuevo (los que abren trabajo, no los que se
        // resuelven moviendo un número).
        if (soportacion[0].Magnitud < d5.Magnitud)
            throw new Exception("Un delta de menor magnitud no puede encabezar el informe.");
        if (!soportacion[0].PideMecanismoNuevo &&
            soportacion.Any(d => d.PideMecanismoNuevo && d.Magnitud >= soportacion[0].Magnitud))
            throw new Exception("A igualdad de magnitud, el que pide mecanismo nuevo va primero.");

        // Y el informe DECLARA cuánto no sabemos explicar — la métrica útil del artefacto.
        var informe = CriterionDeltaProducer.Informe(deltasP008);
        if (!informe.Contains("SIN explicar", StringComparison.Ordinal))
            throw new Exception("El informe debe declarar el % de diferencia sin mecanismo.");
    }

    // ── El productor no adivina: sin regla lo DECLARA, y un eje ciego en un lado no se compara ──
    private static void ProductorNoInventaNiComparaCiegos()
    {
        // Dos planos que deciden IGUAL no producen deltas (no hay diferencia que explicar).
        var iguales = Set(cotas: 9, vistas: 3, orto: 3, iso: 0, seccion: 0);
        if (CriterionDeltaProducer.Produce(
                "X", CorpusStratumBuilder.Build("Estructuras", PlanoLevel.Fabricacion),
                iguales, iguales).Count != 0)
            throw new Exception("Sin diferencia no hay delta: el productor no debe inventar ruido.");

        // Diferencia por debajo del umbral (dos porcentajes que se rozan) = redondeo, no criterio.
        var a = Set(cotas: 30, vistas: 3, orto: 3, iso: 0, seccion: 0, repetidasPct: 53.1);
        var b = Set(cotas: 30, vistas: 3, orto: 3, iso: 0, seccion: 0, repetidasPct: 53.4);
        if (CriterionDeltaProducer.Produce(
                "X", CorpusStratumBuilder.Build("Estructuras", PlanoLevel.Fabricacion), a, b)
            .Any(d => d.Aspecto == DeltaAspect.Agrupacion))
            throw new Exception("Por debajo del umbral de magnitud no se emite delta.");

        // GLOBOS con el lector viejo (null en un lado): null ≠ 0 — ese eje NO se compara.
        var sinLectura = Set(cotas: 10, vistas: 4, orto: 3, iso: 1, seccion: 0, globos: null);
        var conGlobos = Set(cotas: 10, vistas: 4, orto: 3, iso: 1, seccion: 0, globos: 18);
        if (CriterionDeltaProducer.Produce(
                "Y", CorpusStratumBuilder.Build("Soportaciones", PlanoLevel.Montaje),
                sinLectura, conGlobos).Any(d => d.Aspecto == DeltaAspect.Globos))
            throw new Exception("Un globo no leído (null) jamás se compara contra 0 (lección D7b).");

        // Sin firma de DOCUMENTO en un lado se pierden las vistas, pero las cotas se siguen midiendo.
        var soloFirma = new DraftingDecisionSet(Array.Empty<DraftingDecision>(), Firma(4, 0));
        var completo = Set(cotas: 17, vistas: 5, orto: 4, iso: 0, seccion: 1);
        var parcial = CriterionDeltaProducer.Produce(
            "Z", CorpusStratumBuilder.Build("14142-9077-301", PlanoLevel.Fabricacion),
            soloFirma, completo);
        if (parcial.Any(d => d.Aspecto is DeltaAspect.Vistas or DeltaAspect.Secciones))
            throw new Exception("Sin firma de documento en un lado no se comparan vistas ni secciones.");
        if (parcial.All(d => d.Aspecto != DeltaAspect.Cotas))
            throw new Exception("La firma de decisión existe siempre: las cotas sí se comparan.");

        // MISMOS números, otro NIVEL: la regla DELTA-1 es de fabricación y DELTA-4 de conjunto —
        // en montaje ninguna encaja, y eso se DECLARA en vez de estirar una regla ajena.
        var montaje = CriterionDeltaProducer.Produce(
            "W", CorpusStratumBuilder.Build("Estructuras", PlanoLevel.Montaje),
            Set(cotas: 4, vistas: 3, orto: 3, iso: 0, seccion: 0, globos: 2),
            Set(cotas: 17, vistas: 3, orto: 3, iso: 0, seccion: 0, globos: 2));
        var wCotas = montaje.First(d => d.Aspecto == DeltaAspect.Cotas);
        if (!wCotas.DecisionQueLoExplica.Contains("sin regla en el catálogo", StringComparison.Ordinal))
            throw new Exception("Sin regla para ese nivel, el productor lo DECLARA — no extrapola.");
        if (!wCotas.PideMecanismoNuevo)
            throw new Exception("Lo no explicado cuenta como «sin mecanismo»: es la métrica honesta.");
    }

    // ── Fábricas de los dos artefactos que el comparador ya empareja ─────────────────────────
    private static DecisionSignature Firma(int cotas, double repetidasPct) =>
        new(cotas, 80, 10, 10, 0, 40, 2, repetidasPct, 2, 50, 0, 0);

    private static DraftingDecisionSet Set(
        int cotas, int vistas, int orto, int iso, int seccion,
        int detalles = 0, int tablas = 0, int? globos = null, double repetidasPct = 50) =>
        new(Array.Empty<DraftingDecision>(),
            Firma(cotas, repetidasPct),
            new DocumentFingerprint(vistas, orto, detalles, iso, seccion, iso > 0,
                50, 30, 50, 50, 0.1, TableCount: tablas, BalloonCount: globos));
}
