using InventorDrawingAutomation.Core.Knowledge;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.VirtualDrafter;

/// <summary>Override documental que la generación PODRÍA aplicar desde el conocimiento aprendido
/// (EVOLUCION_IDES_REMANENTE §5, I2). Cada campo null = «el conocimiento no dice nada» → la
/// generación mantiene su decisión por perfil (Principio 1).</summary>
public sealed record DocumentPolicyOverride(
    bool? PreferIsometric,
    IReadOnlyList<string> Notes)
{
    public string Summary() =>
        Notes.Count == 0
            ? "delineante virtual: sin recomendación"
            : "delineante virtual recomienda: " + string.Join("; ", Notes) +
              (PreferIsometric is bool iso ? $" → iso={(iso ? "sí" : "no")}" : "");
}

/// <summary>
/// CONSUMO DE POLÍTICAS (EVOLUCION_IDES_REMANENTE §5 / PENDIENTES I2): traduce la recomendación del
/// <see cref="VirtualDrafterEngine"/> en overrides CONCRETOS que la generación puede aplicar. Puro.
///
/// ⚠️ La APLICACIÓN de estos overrides CAMBIA la salida del generador calibrado → está tras el flag
/// <see cref="PolicyConsumptionGate.EnableConsumption"/> (OFF por defecto). Con el flag OFF la
/// generación solo LOGuea la recomendación (aditivo, salida idéntica); activarlo es una decisión de
/// CORRIDA de validación (mismo protocolo que F1a/baseline).
/// </summary>
public static class PolicyConsumption
{
    public static DocumentPolicyOverride FromRecommendation(DraftingPlanRecommendation rec)
    {
        bool? iso = null;
        var isoRec = rec.Document.FirstOrDefault(d => d.Aspect.Contains("uso-isometrica", StringComparison.OrdinalIgnoreCase));
        if (isoRec != null) iso = isoRec.Value.Contains("si", StringComparison.OrdinalIgnoreCase);

        var notes = rec.Document.Concat(rec.Drafting)
            .Select(d => $"{d.Aspect}={d.Value} ({d.Confidence:P0})").ToList();
        return new DocumentPolicyOverride(iso, notes);
    }
}

/// <summary>
/// Estado del consumo de políticas en la generación (I2). El repositorio se carga una vez (de
/// <c>politicas.json</c>) al arrancar la corrida; <see cref="EnableConsumption"/> gobierna si la
/// generación APLICA la recomendación (cambia la salida → corrida) o solo la LOGuea (aditivo).
/// </summary>
public static class PolicyConsumptionGate
{
    /// <summary>⭐I2 ADOPTADO (90ª, orden del usuario): el consumo va ON POR DEFECTO — medido
    /// INOCUO ×4 (delta 0 en el 14142 y --banco 24/24 intacto en las cuatro mediciones, la última
    /// con señal E7 en ambos lados). REVERT: false (o el verbo CLI <c>--sin-delineante</c>, que
    /// existe para las mediciones A/B con-vs-sin). <c>--con-delineante</c> queda redundante e
    /// inofensivo. Las políticas que hoy DISCREPAN del perfil viven en Depósitos/Tolvas
    /// (sección/iso, señal E7) — su efecto se mide en la nocturna de proyectos discrepantes.</summary>
    public static bool EnableConsumption = true;

    /// <summary>Conocimiento cargado (vacío = no hay políticas → la generación no recomienda nada).</summary>
    public static PolicyRepository Policies = PolicyRepository.Empty;

    /// <summary>
    /// 93ª-septies — OBSERVABILIDAD DEL CONSUMO. La lección más cara del día: **un flag ON no es un
    /// flag que actúa.** `EnableStratumPolicies` estuvo cableado y sin efecto porque nadie le pasaba
    /// el estrato, y el log no lo delataba: las `Notes` de la decisión no se logaban en ningún punto.
    /// Aquí queda la última decisión tomada (con su contexto: familia o estrato, confianza y estado
    /// de la política), para que la capa que sí puede logar la publique. Así, la prueba de que un
    /// mecanismo se ejecutó está en el log de la corrida — que es parte del A/B, no un extra.
    /// Core no loga: solo deja el dato.
    /// </summary>
    public static string? LastDecisionNotes;

    /// <summary>F25-c (89ª-sexies): corpus PURO de FABRICACIÓN (politicas-fabricacion.json). Si está
    /// poblado, el consumo de PIEZA lo usa EN VEZ del mezclado — la partición aplicada. Vacío =
    /// comportamiento previo (mezclado).</summary>
    public static PolicyRepository FabricacionPolicies = PolicyRepository.Empty;

    /// <summary>Familia del proyecto en curso (de la ruta del ensamblaje) para resolver las
    /// políticas por familia. La fija la generación al arrancar.</summary>
    public static string Family = "";

    // ── 93ª (petición del usuario): las vistas de los planos de FABRICACIÓN ──────────────────
    /// <summary>Recetas de vistas minadas por (familia × NIVEL) — `recetas-vistas-pke.json`.
    /// Vacío = no hay conocimiento de vistas → todo se comporta como hasta ahora.</summary>
    public static IReadOnlyList<Pke.ViewRecipePattern> ViewRecipes = Array.Empty<Pke.ViewRecipePattern>();

    /// <summary>
    /// Interruptor del CUARTO punto de aplicación: la receta de (familia × nivel) manda sobre la
    /// política de familia entera. ⚠️ OFF por defecto — cambia la salida del generador calibrado
    /// (y por primera vez también la del plano de PIEZA, que hasta hoy no consumía nada), así que
    /// exige corrida A/B + `--banco`. REVERT: false.
    /// ⚡ ADOPTADO en la A/B nocturna 93ª-quater (contexto_ausente.md ciclos 6-7): control 14142
    /// intacto (banco verde); Soportación 94,7→95,1 con TODAS las piezas al estilo del delineante
    /// (3 vistas sin iso, receta soporte 39); Tolva 95,7→95,4 con una regresión explicada
    /// (Fondo Campsa 81→74, cruces por perder la 5ª vista). Refinamiento PENDIENTE con su A/B:
    /// el recorte de FilterAllowed tira la iso primero aunque la forma modal minada sea
    /// `principal-mas-iso` (caso Tolvas, iso ambigua 59 %). REVERT: false.
    /// </summary>
    public static bool EnableViewRecipes = true;

    /// <summary>
    /// MINEROS-ESTRATO (93ª-septies) — que las POLÍTICAS de documento se resuelvan por el estrato del
    /// plano (familia × nivel × tipo × complejidad) y no por la familia entera, cogiendo la más
    /// específica y degradando sola. Es el mismo salto que las V-recetas dieron en la 93ª-sexies,
    /// aplicado ahora al minero que alimenta `politicas.json`.
    ///
    /// ⚠️ **OFF por defecto**: con el flag en false, `DocumentStrategyEngine.Decide` prueba SOLO el
    /// contexto de familia, que es exactamente lo que hacía antes → salida idéntica por construcción,
    /// aunque el dataset ya traiga estrato y `politicas.json` ya lleve las 40 políticas de estrato
    /// (conviven en un contexto propio `Estrato=…` que ningún consumidor previo mira).
    ///
    /// ⛔ **A/B HECHA (93ª-septies) — SIN EFECTO MEDIBLE, y la causa es estructural, no del flag.**
    /// Soportación con las 40 políticas de estrato en la raíz (control: las 68 de familia/global
    /// IDÉNTICAS, verificado política a política) y el flag ON: **0 de 20 planos cambian de
    /// composición** (vistas/iso/cotas) y el score medio es exactamente el mismo (96,05, mínimo 88).
    /// Al investigarlo aparecieron **dos razones, las dos instructivas**:
    ///
    /// 1. **En el camino de PIEZA las políticas de estrato son REDUNDANTES**: desde la 93ª-sexies el
    ///    plano de fabricación se compone por `EffectiveViewsForLevel`, que decide por **RECETA de
    ///    estrato** y no consulta políticas. La receta ya hace —por diseño adoptado— lo que este flag
    ///    pretendía. Las políticas de estrato solo pueden aportar donde NO hay receta.
    /// 2. **Y el puente pedía el nivel equivocado**: `EffectiveViews`/`EffectiveSections` son el camino
    ///    de CONJUNTO/ESTRUCTURA, y `EstratoActual()` fijaba `fabricacion` a secas. Corregido: ahora el
    ///    nivel se RECIBE del llamador y **sin nivel no hay estrato** (nunca se adivina).
    ///
    /// **Lo que falta para volver a medirlo** (1 línea por llamador + su corrida): que el camino de
    /// conjunto/estructura declare su nivel al llamar. Hasta entonces, OFF. REVERT: false.
    /// Evidencia: `output\20260730_124912` vs `20260730_102224`.
    /// </summary>
    public static bool EnableStratumPolicies = false;

    /// <summary>
    /// 93ª-septies — PRESUPUESTO DE COTAS GUIADO POR LA RECETA DEL ESTRATO. Hoy el techo es un número
    /// ÚNICO (`PartDimensionPipeline.DimensionBudgetLimit = 120`, adoptado por rendimiento) y por
    /// tanto ciego al criterio: el delineante pone **2** cotas en `Estructuras×fabricación×Chapa×
    /// simple`, **5** en `Tolvas×…×simple` y **23** en `Estructuras×…×Chapa×media`. Con este flag el
    /// presupuesto pasa a ser la **mediana MEDIDA del estrato** (`ViewRecipePattern.MedianDimensions`)
    /// — un número del corpus, no inventado (doctrina D7).
    ///
    /// ⛔ **A/B HECHA (93ª-septies) — VEREDICTO NEGATIVO, y la explicación estaba ya medida.**
    /// Soportación (familia Estructuras, la única con receta aplicable; el canario 14142 **no tiene
    /// receta** —6 planos de fabricación &lt; soporte 8— así que ahí la prueba sería nula):
    ///
    /// | Juez | A (OFF) | B (ON, techo 9) |
    /// |---|---|---|
    /// | Score medio / mínimo | 96,0 / 88 | 96,2 / 88 (neutro) |
    /// | **Behaviour** | **83 %** | **80 %** |
    /// | Document · Layout | 77 · 88 | **71 · 84** |
    ///
    /// Es decir: el techo por receta **ALEJA** al motor del delineante. Y es coherente con DELTA-1,
    /// que ya estaba medido: el motor **acota DE MENOS** que el humano (3,5 vs 8,3 de media), así que
    /// ponerle un techo a un generador que ya se queda corto solo actúa en la dirección equivocada.
    /// **La mediana del estrato es un OBJETIVO, no un TECHO** — para acercarse hay que GENERAR las
    /// cotas que faltan (cauce ALIGN A1/F24), no recortar las que hay.
    /// REVERT aplicado: false. Evidencia: `output\20260730_122449` (B) vs `20260730_102224` (A).
    /// </summary>
    public static bool EnableRecipeBudget = false;

    /// <summary>
    /// El presupuesto de cotas efectivo para la pieza en curso: la mediana del estrato si la receta
    /// la sostiene y el flag está ON; si no, el límite que venga (comportamiento previo EXACTO).
    /// </summary>
    public static int EffectiveDimensionBudget(int fallbackLimit, string level)
    {
        if (!EnableConsumption || !EnableRecipeBudget ||
            ViewRecipes.Count == 0 || string.IsNullOrEmpty(Family) || string.IsNullOrEmpty(level))
            return fallbackLimit;

        var receta = ViewRecipeStrategy.Find(ViewRecipes, Family, level, CurrentPartTipo, CurrentPartComplejidad);
        if (receta is not { MedianDimensions: > 0 }) return fallbackLimit;

        return (int)Math.Round(receta.MedianDimensions, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Vistas efectivas para un NIVEL concreto (`fabricacion` en un plano de pieza). Prioridad:
    /// receta del nivel (medida sobre planos de ESE nivel) → política de familia (mezclada) →
    /// perfil. Cada campo que la receta no sostenga cae al siguiente escalón, nunca se inventa.
    /// </summary>
    public static ProfileViewsConfig EffectiveViewsForLevel(ProfileViewsConfig profileDefault, string level)
    {
        if (!EnableConsumption || !EnableViewRecipes ||
            ViewRecipes.Count == 0 || string.IsNullOrEmpty(Family) || string.IsNullOrEmpty(level))
            return EffectiveViews(profileDefault);

        // CRIT-E (93ª-sexies): la receta se elige por el ESTRATO de esta pieza (tipo × complejidad),
        // no por la familia entera — el minado demostró que mezclarlas promedia criterios
        // distintos. Sin ficha, los ejes van null y `Find` degrada sola a la receta histórica.
        if (ViewRecipeStrategy.Decide(ViewRecipes, Family, level, CurrentPartTipo, CurrentPartComplejidad)
            is not { } decision)
        {
            LastDecisionNotes = $"receta [{Family}×{level}×{CurrentPartTipo ?? "*"}×{CurrentPartComplejidad ?? "*"}]: " +
                                "NINGUNA con soporte — manda el perfil";
            return EffectiveViews(profileDefault);   // sin receta para ese nivel: como siempre
        }

        // Observabilidad (93ª-septies): qué receta decidió y con qué estrato — así una A/B puede
        // PROBAR por log que el mecanismo actuó, en vez de deducirlo de que la salida no cambió.
        LastDecisionNotes =
            $"receta [{Family}×{level}×{CurrentPartTipo ?? "*"}×{CurrentPartComplejidad ?? "*"}]: " +
            string.Join("; ", decision.Notes);

        var result = profileDefault;
        if (decision.IncludeIsometric is bool iso) result = result with { IncludeIsometric = iso };
        if (decision.RecommendedViewCount is int n) result = result with { MaxViewCount = n };
        // 93ª-sexies: la COMPOSICIÓN (o+i+s), no solo el recuento — ver ViewIntentPlanner.FilterAllowed.
        if (decision.RecommendedOrthoCount is int o) result = result with { MaxOrthoCount = o };
        if (decision.RecommendedSectionCount is int s) result = result with { SectionCount = s };
        return result;
    }

    /// <summary>
    /// DELTA-3 (93ª-sexies) — señal de GEOMETRÍA INTERIOR de la pieza en curso (taladros ciegos
    /// y cajeras, leídos por P3b). Es lo que convierte «la receta pide sección» en «esta pieza
    /// ADEMÁS la necesita»: el delineante secciona la pieza con interior, no todas. null = sin
    /// ficha del modelo → no se prescribe sección (nunca se inventa un corte).
    /// </summary>
    public static bool? CurrentPartHasInteriorGeometry;

    /// <summary>Fichas del MODELO (P3b) cargadas para esta corrida — vacío = sin señal, como
    /// hasta hoy. Vive aquí, junto a las políticas y las recetas, porque es conocimiento de la
    /// misma naturaleza: leído una vez y consultado por componente.</summary>
    public static Calibration.ModelCardIndex? ModelCards;

    /// <summary>Fija la señal de interior para la pieza que se va a dibujar. Sin fichas o sin
    /// ficha de ESA pieza, deja null (y entonces no habrá sección).</summary>
    public static void SetCurrentPart(string? componentFileName)
    {
        CurrentPartCard = ModelCards?.Find(componentFileName);
        CurrentPartHasInteriorGeometry =
            CurrentPartCard?.InteriorFeatures is int n ? n > 0 : null;
    }

    /// <summary>Ficha del modelo de la pieza en curso (CRIT-E): de ella salen los ejes FINOS del
    /// estrato con los que se elige la receta. Null = sin ficha → la receta degrada sola.</summary>
    public static Calibration.ModelCard? CurrentPartCard;

    /// <summary>Eje «tipo de pieza» de la pieza en curso, o null si no hay ficha.</summary>
    public static string? CurrentPartTipo =>
        CurrentPartCard != null
            && Calibration.CalibrationFamilyResolver.FromModelCard(CurrentPartCard).Family is { } f
            ? f.ToString() : null;

    /// <summary>
    /// Eje «complejidad» de la pieza en curso. ⚠️ La banda del corpus se mide por nº de COTAS,
    /// y ese dato NO existe antes de dibujar (es el resultado, no la entrada). Aquí se usa el
    /// proxy que sí está a priori: los rasgos del modelo (agujeros + geometría interior), que
    /// es de lo que salen las cotas. Los cortes se calibran contra la banda real en
    /// <see cref="DecisionMining.ComplexityBands"/> — misma escala, distinta fuente.
    /// Null sin ficha: entonces la receta degrada al estrato (familia × nivel × tipo).
    /// </summary>
    public static string? CurrentPartComplejidad
    {
        get
        {
            if (CurrentPartCard is not { } card) return null;
            if (card.CircularFeatures is not int agujeros) return null;
            var rasgos = agujeros + (card.InteriorFeatures ?? 0);
            return DecisionMining.ComplexityBands.Of(rasgos);
        }
    }

    /// <summary>
    /// ¿Lleva SECCIÓN el plano de FABRICACIÓN de la pieza en curso? Exige que coincidan las dos
    /// señales, que son independientes y ambas medidas:
    ///   · la RECETA del delineante para (familia × fabricación) prescribe sección, y
    ///   · el MODELO de esta pieza tiene geometría interior que solo el corte enseña.
    /// Con cualquiera de las dos ausente devuelve false — la dirección es solo POSITIVA, igual
    /// que `EffectiveSections`: el conocimiento habilita, nunca apaga por omisión.
    /// </summary>
    public static bool PartSectionPrescribed()
    {
        if (!EnableConsumption || !EnableViewRecipes) return false;
        if (CurrentPartHasInteriorGeometry != true) return false;
        if (string.IsNullOrEmpty(Family) || ViewRecipes.Count == 0) return false;

        var decision = ViewRecipeStrategy.Decide(
            ViewRecipes, Family, Pke.PlanoLevel.Fabricacion, CurrentPartTipo, CurrentPartComplejidad);
        return decision?.RecommendedSectionCount is > 0 || decision?.IncludeSection == true;
    }

    /// <summary>
    /// APLICACIÓN de la estrategia documental (I2, E2): devuelve la config de vistas del perfil,
    /// con <c>IncludeIsometric</c> SOBRESCRITO por la decisión del <see cref="DocumentStrategyEngine"/>
    /// SOLO si el consumo está ACTIVO y hay política de iso para la familia. Con el consumo OFF (o
    /// sin política) devuelve el perfil TAL CUAL → salida IDÉNTICA. Es el único punto donde el
    /// conocimiento del delineante cambia la generación.
    /// </summary>
    /// <param name="level">Nivel del plano, si el llamador lo sabe (`conjunto`/`montaje`). Solo se usa
    /// para resolver políticas por ESTRATO (`EnableStratumPolicies`); null = resolución por familia,
    /// que es el comportamiento de siempre.</param>
    public static ProfileViewsConfig EffectiveViews(ProfileViewsConfig profileDefault, string? level = null)
    {
        // F25-c: las PIEZAS consumen el corpus de fabricación si existe (partición de Fase I).
        var repo = FabricacionPolicies.Policies.Count > 0 ? FabricacionPolicies : Policies;
        if (!EnableConsumption || repo.Policies.Count == 0 || string.IsNullOrEmpty(Family))
            return profileDefault;
        var decision = DocumentStrategyEngine.Decide(repo, Family, EstratoActual(level));
        LastDecisionNotes = decision.Notes.Count > 0
            ? $"vistas [{level ?? "sin nivel"}]: {string.Join("; ", decision.Notes)}" : null;
        var result = profileDefault;
        if (decision.IncludeIsometric is bool iso) result = result with { IncludeIsometric = iso };
        // E2-parcial (89ª-decies): SEGUNDO punto de aplicación — el nº de vistas aprendido (la
        // señal ROBUSTA, no depende de la detección de iso). null = el perfil manda.
        if (decision.RecommendedViewCount is int n) result = result with { MaxViewCount = n };
        return result;
    }

    /// <summary>
    /// TERCER punto de aplicación (90ª, cambio 3): SECCIONES desde la política `uso-seccion`
    /// (señal REAL desde C2/E7 — el delineante secciona el 100% de los Depósitos). Dirección
    /// SOLO POSITIVA a propósito: `sección=sí` HABILITA el planner de secciones si el perfil lo
    /// tenía apagado (manteniendo el requisito de OCLUSIÓN del perfil: la política abre la
    /// puerta, la señal de ocultos decide si procede); `sección=no` NO toca el perfil — apagar
    /// la A-A del conjunto profesional exige su propia medida (no se hace a ciegas).
    /// </summary>
    public static Rules.ProfileSectionConfig EffectiveSections(
        Rules.ProfileSectionConfig profileDefault, string? level = null)
    {
        var repo = FabricacionPolicies.Policies.Count > 0 ? FabricacionPolicies : Policies;
        if (!EnableConsumption || repo.Policies.Count == 0 || string.IsNullOrEmpty(Family))
            return profileDefault;
        var decision = DocumentStrategyEngine.Decide(repo, Family, EstratoActual(level));
        if (decision.IncludeSection == true && !profileDefault.EnableSections)
            return profileDefault with { EnableSections = true, MaxSections = Math.Max(1, profileDefault.MaxSections) };
        return profileDefault;
    }

    /// <summary>
    /// MINEROS-ESTRATO (93ª-septies) — el estrato de la PIEZA EN CURSO para que las políticas se
    /// resuelvan por él y no por la familia entera. ⚠️ Sin este puente el flag
    /// <see cref="EnableStratumPolicies"/> era inerte: el motor sabía resolver por estrato pero
    /// nadie le pasaba uno (se detectó en su primera A/B — la corrida no mostró ni una decisión de
    /// estrato). Null cuando no hay ficha del modelo: entonces la resolución es la de siempre.
    /// </summary>
    /// <param name="level">El nivel del plano que se está componiendo. **Sin nivel no hay estrato**:
    /// la primera versión de este puente fijaba `fabricacion` a secreas, y resulta que sus dos
    /// llamadores (`EffectiveViews`/`EffectiveSections`) son el camino de CONJUNTO/ESTRUCTURA — el de
    /// PIEZA va por `EffectiveViewsForLevel`, que decide por RECETA y no consulta políticas. Pedir el
    /// estrato de fabricación desde el camino del conjunto era, simplemente, preguntar por el grupo
    /// equivocado. Mientras el llamador no sepa declarar su nivel, se devuelve null (resolución de
    /// siempre) en vez de adivinarlo.</param>
    private static DecisionMining.CorpusStratum? EstratoActual(string? level)
    {
        if (!EnableStratumPolicies || CurrentPartCard == null ||
            string.IsNullOrEmpty(Family) || string.IsNullOrEmpty(level)) return null;
        // Los MISMOS dos ejes con los que se elige la receta (`CurrentPartTipo`/`CurrentPartComplejidad`),
        // para que política y receta hablen del mismo estrato. Nivel = fabricación: este punto de
        // consumo es el de PIEZA. ⚠️ La complejidad de generación es el PROXY (rasgos del modelo) y la
        // del minado es la banda real (nº de cotas): cuando no coincidan, la resolución degrada sola al
        // estrato `familia×nivel` — que es el comportamiento honesto, no un fallo (COMPLEJIDAD-proxy).
        return new DecisionMining.CorpusStratum(
            DecisionMining.CorpusStratumBuilder.FuenteInterna,
            Family!, level!,
            CurrentPartTipo, null, CurrentPartComplejidad);
    }
}
