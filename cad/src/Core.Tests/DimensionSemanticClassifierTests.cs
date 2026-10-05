using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del clasificador SEMÁNTICO (plan v4 Fase 1): eleva sobre la clasificación básica +
/// tags sin re-clasificar, y sus veredictos (crítica/migrar/omitir) reproducen el criterio del
/// delineador. Incluye la prueba de EQUIVALENCIA: el filtro semántico de los perfiles de
/// fabricación conserva EXACTAMENTE las mismas cotas que el filtro previo
/// (DimensionProfileFilter/Manufacturing) — contrato del gate IDENTICAS.
/// </summary>
internal static class DimensionSemanticClassifierTests
{
    private static readonly PlaneContext Part = new(PlaneDocumentKind.Part);
    private static readonly PlaneContext Structure = new(PlaneDocumentKind.Structure);

    public static void Run()
    {
        Referencia_y_auxiliar_se_omiten();
        Tolerancia_es_inspeccion_critica_y_nunca_se_omite();
        Contexto_de_estructura_manda();
        Angular_es_montaje_y_taladro_es_fabricacion();
        Filtro_semantico_equivale_al_filtro_previo_de_fabricacion();
        Perfil_profesional_de_conjunto();
        Overall_y_funcional_por_etiqueta_de_creador();
        Prioridad_por_categoria_y_perfil_de_inspeccion();
        Suelo_semantico_en_los_pesos_del_optimizador();
        Rol_semantico_por_categoria();

        Console.WriteLine("Pruebas del clasificador semántico (v4 Fase 1 + plan de acotado): OK");
    }

    // pla_sematica.md Fase 2: cada rama del clasificador asigna el Role que ya se puede
    // justificar con la señal disponible hoy (sin inventar patrón/densidad, que exigen layout).
    private static void Rol_semantico_por_categoria()
    {
        var reference = Classify(new DimensionMetadata("(120,00)", DimensionClassification.Reference), Part);
        if (reference.Role != SemanticRole.Derived)
            throw new Exception("Una referencia omitida debía tener rol Derived.");

        var envolvente = Classify(
            new DimensionMetadata("6300", DimensionClassification.Manufacturing, new[] { CreatorTags.Overall }), Part);
        if (envolvente.Role != SemanticRole.Envelope)
            throw new Exception("La envolvente debía tener rol Envelope.");

        var funcional = Classify(
            new DimensionMetadata("450", DimensionClassification.Manufacturing, new[] { CreatorTags.Functional }), Part);
        if (funcional.Role != SemanticRole.FunctionalInterface)
            throw new Exception("Una cota funcional debía tener rol FunctionalInterface.");

        var tramo = Classify(new DimensionMetadata("1800", DimensionClassification.Manufacturing), Structure);
        if (tramo.Role != SemanticRole.Positioning)
            throw new Exception("Una cota de estructura debía tener rol Positioning.");

        var angular = Classify(new DimensionMetadata("45°", DimensionClassification.Assembly), Part);
        if (angular.Role != SemanticRole.Positioning)
            throw new Exception("Una cota de montaje debía tener rol Positioning.");

        var tolerada = Classify(
            new DimensionMetadata("40 ±0,1", DimensionClassification.Manufacturing, new[] { "tolerancia" }), Part);
        if (tolerada.Role != SemanticRole.Inspection)
            throw new Exception("Una cota tolerada debía tener rol Inspection.");

        var taladro = Classify(new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing), Part);
        if (taladro.Role != SemanticRole.Machining)
            throw new Exception("Una cota de fabricación por defecto debía tener rol Machining.");
    }

    // Plan de acotado §7 cableado: el suelo semántico SUBE el peso de una crítica pequeña
    // (que la banda de generales ignoraría) y nunca BAJA lo que cadena/banda ya decidieron.
    private static void Suelo_semantico_en_los_pesos_del_optimizador()
    {
        var values = new[] { 100.0, 10.0, 5.0 }; // la 1ª es general (banda 0,7); las otras no.
        var chains = Array.Empty<IReadOnlyList<int>>();

        var sinSemantica = InventorDrawingAutomation.Core.Layout.DimensionPriorityAnalyzer.ComputeWeights(values, chains);
        if (sinSemantica[0] != 3.0 || sinSemantica[1] != 1.0 || sinSemantica[2] != 1.0)
            throw new Exception("Sin semántica, solo la general debía pesar 3.");

        // La cota pequeña (índice 2) es una tolerada → suelo crítico 3,0.
        var floors = new[] { 1.0, 1.0, SemanticPriority.CriticalWeightFloor };
        var con = InventorDrawingAutomation.Core.Layout.DimensionPriorityAnalyzer.ComputeWeights(values, chains, floors);
        if (con[2] != SemanticPriority.CriticalWeightFloor)
            throw new Exception("El suelo semántico debía subir la crítica pequeña a 3.");
        if (con[0] != 3.0 || con[1] != 1.0)
            throw new Exception("El suelo semántico no debía tocar al resto.");
    }

    // Plan de acotado §2: la envolvente y las funcionales las marca el CREADOR con etiqueta;
    // el clasificador las eleva a Overall/Functional críticas, y mandan sobre el contexto.
    private static void Overall_y_funcional_por_etiqueta_de_creador()
    {
        var envolvente = Classify(
            new DimensionMetadata("6300", DimensionClassification.Manufacturing, new[] { CreatorTags.Overall }), Structure);
        if (envolvente.Category != DimensionSemanticCategory.Overall || !envolvente.IsCritical || envolvente.ShouldBeOmitted)
            throw new Exception("La envolvente debía ser Overall crítica incluso en contexto de estructura.");

        var funcional = Classify(
            new DimensionMetadata("450", DimensionClassification.Manufacturing, new[] { CreatorTags.Functional }), Part);
        if (funcional.Category != DimensionSemanticCategory.Functional || !funcional.IsCritical)
            throw new Exception("Una cota funcional debía ser Functional crítica.");

        // Los perfiles actuales las MUESTRAN (fabricación, estructura, conjunto, inspección).
        var dims = new[] { new DimensionMetadata("6300", DimensionClassification.Manufacturing, new[] { CreatorTags.Overall }) };
        foreach (IPlaneProfile p in new IPlaneProfile[] { new ManufacturingProfile(), new ProfessionalAssemblyProfile(), new InspectionProfile() })
            if (!p.FilterDimensions(dims).Any())
                throw new Exception($"El perfil {p.Name} debía mostrar la dimensión global.");
    }

    // Plan de acotado §7: PriorityOrder por defecto (crítica > funcional > global > estructura
    // > montaje > fabricación > detalle > referencia) y el ranking auxiliar; InspectionProfile.
    private static void Prioridad_por_categoria_y_perfil_de_inspeccion()
    {
        IPlaneProfile m = new ManufacturingProfile();
        var order = m.PriorityOrder;
        if (SemanticPriority.RankOf(DimensionSemanticCategory.Inspection, order) != 0 ||
            SemanticPriority.RankOf(DimensionSemanticCategory.Functional, order) != 1 ||
            SemanticPriority.RankOf(DimensionSemanticCategory.Overall, order) != 2 ||
            SemanticPriority.RankOf(DimensionSemanticCategory.Reference, order) != order.Count - 1)
            throw new Exception("El orden de prioridad por defecto no es el del criterio del delineante.");

        IPlaneProfile inspection = new InspectionProfile();
        if (!inspection.AllowCategory(DimensionSemanticCategory.Manufacturing) ||
            !inspection.AllowCategory(DimensionSemanticCategory.Inspection) ||
            inspection.AllowCategory(DimensionSemanticCategory.Assembly))
            throw new Exception("Inspection muestra fabricación+control, no montaje.");

        // El umbral de detalle configurable conserva el valor calibrado por defecto.
        if (ProfileDetailConfig.Default.MinDimsPerCluster != 3 || ProfileDetailConfig.Default.PreferredDetailScale != null)
            throw new Exception("Los defaults de detalle deben ser los calibrados (3 cotas, zooms estándar).");
        if (ProfileStyleConfig.Default.MinDimensionTextSpacingCm != null)
            throw new Exception("El espaciado de texto por defecto es la constante calibrada (null = 1,3 cm).");
    }

    private static void Referencia_y_auxiliar_se_omiten()
    {
        var reference = Classify(new DimensionMetadata("(120,00)", DimensionClassification.Reference), Part);
        if (reference.Category != DimensionSemanticCategory.Reference || !reference.ShouldBeOmitted || reference.IsCritical)
            throw new Exception("Una cota de referencia debía omitirse (no crítica).");

        var auxiliary = Classify(new DimensionMetadata("aux", DimensionClassification.Auxiliary), Part);
        if (auxiliary.Category != DimensionSemanticCategory.Reference || !auxiliary.ShouldBeOmitted)
            throw new Exception("Una cota auxiliar debía tratarse como referencia omitida.");
    }

    private static void Tolerancia_es_inspeccion_critica_y_nunca_se_omite()
    {
        var tolerada = Classify(
            new DimensionMetadata("40 ±0,1", DimensionClassification.Manufacturing, new[] { "tolerancia" }), Part);
        if (tolerada.Category != DimensionSemanticCategory.Inspection || !tolerada.IsCritical || tolerada.ShouldBeOmitted)
            throw new Exception("Una cota tolerada debía ser Inspection, crítica y nunca omitida.");

        // El contexto de estructura manda sobre la tolerancia (toda cota de un plano de
        // estructura es Structure; la tolerancia queda en Tags) — y una angular tolerada
        // sigue siendo Assembly pero CRÍTICA (no se muestra en fabricación: equivalencia).
        var toleradaEnEstructura = Classify(
            new DimensionMetadata("40 ±0,1", DimensionClassification.Manufacturing, new[] { "tolerancia" }), Structure);
        if (toleradaEnEstructura.Category != DimensionSemanticCategory.Structure)
            throw new Exception("El contexto de estructura debía mandar sobre la tolerancia.");

        var angularTolerada = Classify(
            new DimensionMetadata("45° ±0,5", DimensionClassification.Assembly, new[] { "tolerancia" }), Part);
        if (angularTolerada.Category != DimensionSemanticCategory.Assembly || !angularTolerada.IsCritical)
            throw new Exception("Una angular tolerada debía seguir siendo Assembly, pero crítica.");
    }

    private static void Contexto_de_estructura_manda()
    {
        var tramo = Classify(new DimensionMetadata("1800", DimensionClassification.Manufacturing), Structure);
        if (tramo.Category != DimensionSemanticCategory.Structure || !tramo.IsCritical)
            throw new Exception("Una cota de un plano de estructura debía ser Structure crítica.");

        var angulo = Classify(new DimensionMetadata("45°", DimensionClassification.Assembly), Structure);
        if (angulo.Category != DimensionSemanticCategory.Structure)
            throw new Exception("El ángulo de bastidor en contexto de estructura debía ser Structure.");
    }

    private static void Angular_es_montaje_y_taladro_es_fabricacion()
    {
        var angular = Classify(new DimensionMetadata("45°", DimensionClassification.Assembly), Part);
        if (angular.Category != DimensionSemanticCategory.Assembly)
            throw new Exception("Una angular en plano de pieza debía ser Assembly.");

        var taladro = Classify(new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing), Part);
        if (taladro.Category != DimensionSemanticCategory.Manufacturing || taladro.IsCritical || taladro.ShouldBeOmitted)
            throw new Exception("Un taladro debía ser Manufacturing normal.");
    }

    // EQUIVALENCIA (contrato del gate IDENTICAS): sobre lo que el motor básico PUEDE producir
    // hoy (Manufacturing/Assembly/Reference/Auxiliary + tags), el filtro semántico de
    // ManufacturingProfile conserva EXACTAMENTE las mismas cotas que el filtro previo. La
    // única diferencia deliberada es Inspection BÁSICA (hoy inalcanzable: solo existe la
    // semántica vía tag), que ahora también se muestra en fabricación (skill plane-profiles).
    private static void Filtro_semantico_equivale_al_filtro_previo_de_fabricacion()
    {
        var producible = new[]
        {
            DimensionClassification.Manufacturing, DimensionClassification.Assembly,
            DimensionClassification.Reference, DimensionClassification.Auxiliary,
        };
        var dims = new List<DimensionMetadata>();
        foreach (var classification in producible)
        {
            dims.Add(new DimensionMetadata($"{classification}", classification));
            dims.Add(new DimensionMetadata($"{classification} ±0,1", classification, new[] { "tolerancia" }));
            dims.Add(new DimensionMetadata($"M8 {classification}", classification, new[] { "rosca" }));
        }

        var previous = DimensionProfileFilter.ApplyProfile(dims, PlaneProfile.Manufacturing).ToList();
        var semantic = new ManufacturingProfile().FilterDimensions(dims).ToList();

        if (!semantic.SequenceEqual(previous))
            throw new Exception(
                $"El filtro semántico difiere del previo: antes {previous.Count} cotas " +
                $"[{string.Join("|", previous.Select(d => d.Name))}], ahora {semantic.Count} " +
                $"[{string.Join("|", semantic.Select(d => d.Name))}].");

        // Y la chapa delega en el mismo criterio.
        if (!new SheetMetalProfile().FilterDimensions(dims).SequenceEqual(previous))
            throw new Exception("El filtro semántico de SheetMetal debía equivaler al previo de fabricación.");

        // La divergencia deliberada, explícita: una Inspection básica se muestra ahora.
        var inspection = new DimensionMetadata("control", DimensionClassification.Inspection);
        if (!new ManufacturingProfile().FilterDimensions(new[] { inspection }).Any())
            throw new Exception("Una Inspection básica debía mostrarse en fabricación (skill: +Inspection si es necesaria).");
    }

    private static void Perfil_profesional_de_conjunto()
    {
        IPlaneProfile profile = new ProfessionalAssemblyProfile();

        if (PlaneProfileSelector.Select(PlaneDocumentKind.Assembly) is not ProfessionalAssemblyProfile)
            throw new Exception("El conjunto debía seleccionar el perfil ProfessionalAssembly.");
        if (!profile.Balloons.Balloons || !profile.Balloons.PartsList)
            throw new Exception("El plano de conjunto profesional lleva globos y lista de piezas.");
        if (!profile.ForceDetailFor(DimensionSemanticCategory.DetailCandidate) ||
            profile.ForceDetailFor(DimensionSemanticCategory.Structure))
            throw new Exception("El perfil profesional fuerza detalle SOLO para DetailCandidate.");

        var dims = new[]
        {
            new DimensionMetadata("tramo 1800", DimensionClassification.Manufacturing),          // → Structure (contexto Assembly NO es estructura… ver abajo)
            new DimensionMetadata("45°", DimensionClassification.Assembly),                      // montaje → se muestra
            new DimensionMetadata("40 ±0,1", DimensionClassification.Manufacturing, new[] { "tolerancia" }), // inspección → se muestra
            new DimensionMetadata("(120)", DimensionClassification.Reference),                   // referencia → fuera
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),               // fabricación de detalle → fuera del conjunto
        };
        var kept = profile.FilterDimensions(dims).Select(d => d.Name).ToList();

        if (kept.Contains("(120)"))
            throw new Exception("El conjunto profesional no muestra referencias.");
        if (kept.Contains("⌀9,00") || kept.Contains("tramo 1800"))
            throw new Exception("El conjunto profesional oculta la fabricación de detalle (vive en los planos de pieza).");
        if (!kept.Contains("45°") || !kept.Contains("40 ±0,1"))
            throw new Exception("El conjunto profesional debía conservar montaje e inspección.");
    }

    private static DimensionSemanticInfo Classify(DimensionMetadata dim, PlaneContext ctx) =>
        DimensionSemanticClassifier.Instance.Classify(dim, ctx);
}
