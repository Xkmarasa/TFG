namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Categoría SEMÁNTICA de una cota (plan v4, Fase 1): el "para qué sirve" que un delineador
/// decide con criterio humano y que no está en la geometría. Amplía las categorías básicas con
/// <see cref="Structure"/> (tramos/uniones/ángulos de bastidor) y <see cref="DetailCandidate"/>
/// (zona densa que debería migrar a detalle).
/// </summary>
public enum DimensionSemanticCategory
{
    Manufacturing,   // Fabricación: longitudes, diámetros, espesores, radios, cortes.
    Assembly,        // Montaje: posiciones de placas, distancias entre perfiles, orientaciones.
    Inspection,      // Tolerancias y cotas críticas de control.
    Reference,       // Referencia (driven) o auxiliar: no aporta al plano salvo perfil que la pida.
    Structure,       // Unión/tramo/ángulo de estructura (contexto de plano de estructura).
    DetailCandidate, // Debería vivir en una vista de detalle (zona densa/geometría compleja).
    Overall,         // Dimensión GLOBAL del conjunto/pieza (envolvente) — plan de acotado §2.
    Functional,      // Define la FUNCIÓN del conjunto/pieza — plan de acotado §2.
}

/// <summary>
/// Etiquetas que ADJUNTA EL CREADOR de la cota (no derivables del texto): el generador sabe
/// qué cotas creó como envolvente (<c>StructurePositionPlanner.BuildChainTargets</c>,
/// <c>AddOverallContourDimensions</c>) o cuáles marcó funcionales el usuario/perfil. El
/// clasificador semántico las eleva a <see cref="DimensionSemanticCategory.Overall"/> /
/// <see cref="DimensionSemanticCategory.Functional"/>. Cablear estas etiquetas en los puntos
/// de creación es trabajo gateado a corrida (cambia metadatos, no geometría).
/// </summary>
public static class CreatorTags
{
    public const string Overall = "envolvente";
    public const string Functional = "funcional";
}

/// <summary>Prioridad de layout por categoría semántica (plan de acotado §7): posición de la
/// categoría en el <c>PriorityOrder</c> del perfil — menor índice = más prioritaria (resiste
/// más en el descenso del optimizador). Una categoría ausente del orden va al final.</summary>
public static class SemanticPriority
{
    /// <summary>Peso de desplazamiento MÍNIMO de una cota semánticamente CRÍTICA (tolerada,
    /// funcional, global): resiste en el optimizador tanto como una dimensión general de la
    /// banda de envolvente (<c>DimensionPriorityAnalyzer.GeneralWeight</c> = 3,0). Suelo, no
    /// techo: cadena/general pueden pesar igual o más por su propia regla.</summary>
    public const double CriticalWeightFloor = 3.0;

    public static int RankOf(DimensionSemanticCategory category, IReadOnlyList<DimensionSemanticCategory> order)
    {
        for (var i = 0; i < order.Count; i++)
            if (order[i] == category) return i;
        return order.Count;
    }
}

/// <summary>
/// FUNCIÓN que cumple la cota dentro del plano (pla_sematica.md §6, Fase 2): la categoría
/// responde "¿qué es?", el rol responde "¿qué función cumple?". Es información adicional para
/// que un futuro Planner/Layout decida SIN repetir el razonamiento del clasificador (p.ej.
/// "nunca ocultar" en vez de que cada consumidor vuelva a mirar la categoría) — hoy ningún
/// perfil ni el layout lo leen todavía (roadmap Fase 5/6); solo se calcula y expone.
/// <see cref="None"/> es el valor explícito para "sin rol asignado todavía" (nunca null — skill
/// coding-standards). <see cref="PatternMember"/>/<see cref="LocalFeature"/>/
/// <see cref="PrimaryReference"/> quedan sin asignar por ahora: exigen señales de patrón/
/// densidad/cadena que hoy solo calcula el layout (mismo motivo que <c>ShouldMigrateToDetail</c>
/// nunca se decide aquí).
/// </summary>
public enum SemanticRole
{
    None,
    PrimaryReference,   // Origen de cadenas principales.
    FunctionalInterface, // Debe permanecer visible; nunca se oculta.
    Envelope,            // Debe permanecer en la banda exterior; nunca comparte cadena.
    Positioning,         // Organiza cotas de posición (tramos, uniones, montaje).
    Machining,           // Información propia de fabricación.
    Inspection,          // Debe priorizarse sobre el resto.
    PatternMember,       // No debe acotarse individualmente (pendiente de detección de patrón).
    LocalFeature,        // Candidato a detalle (pendiente de señal de densidad).
    Derived,             // Puede eliminarse si el perfil lo permite (referencia/auxiliar).
}

/// <summary>Resultado semántico de una cota: categoría + los tres veredictos que el pipeline y
/// los perfiles consumen (crítica = nunca se sacrifica en layout; migrar a detalle; omitir), más
/// el <see cref="Role"/> (pla_sematica.md Fase 2). <c>Role</c> tiene valor por defecto
/// <see cref="SemanticRole.None"/> para no romper construcciones posicionales existentes.</summary>
public sealed record DimensionSemanticInfo(
    DimensionSemanticCategory Category,
    bool IsCritical,
    bool ShouldMigrateToDetail,
    bool ShouldBeOmitted,
    SemanticRole Role = SemanticRole.None);

/// <summary>Contexto del plano que se está generando — la semántica de una misma cota cambia
/// según el documento (una distancia entre perfiles es Structure en un plano de estructura y
/// Assembly en uno de conjunto).</summary>
public sealed record PlaneContext(PlaneDocumentKind DocumentKind);

/// <summary>
/// Clasificador semántico (plan v4 Fase 1). ELEVA sobre la clasificación básica + etiquetas del
/// <see cref="DimensionClassificationEngine"/> (una cota se clasifica UNA vez — skill
/// dimension-classification): no re-lee texto ni geometría, decide con lo ya decidido más el
/// contexto. Señales que exigen geometría que hoy no llega (caras de contacto → Assembly,
/// puntos de montaje) entran en la Fase 2 con el input real.
/// </summary>
public interface IDimensionSemanticClassifier
{
    DimensionSemanticInfo Classify(DimensionMetadata dimension, PlaneContext context);
}

public sealed class DimensionSemanticClassifier : IDimensionSemanticClassifier
{
    public static readonly DimensionSemanticClassifier Instance = new();

    public DimensionSemanticInfo Classify(DimensionMetadata dimension, PlaneContext context)
    {
        // 1) Referencia (driven, texto entre paréntesis — ya decidido por el motor básico):
        //    se omite salvo que el perfil la pida (AllowReferenceDimensions).
        if (dimension.Classification == DimensionClassification.Reference)
            return new(DimensionSemanticCategory.Reference,
                IsCritical: false, ShouldMigrateToDetail: false, ShouldBeOmitted: true,
                Role: SemanticRole.Derived);

        // 2) Auxiliar: como la referencia, no aporta al plano por defecto (equivalencia con el
        //    filtro previo, que nunca la mostraba).
        if (dimension.Classification == DimensionClassification.Auxiliary)
            return new(DimensionSemanticCategory.Reference,
                IsCritical: false, ShouldMigrateToDetail: false, ShouldBeOmitted: true,
                Role: SemanticRole.Derived);

        // 2b) Etiquetas del CREADOR (plan de acotado §2): la envolvente es la dimensión GLOBAL
        //     del plano y una funcional define la función — ambas críticas, nunca omitidas, y
        //     mandan sobre el contexto (la envolvente de una estructura es Overall, no un
        //     tramo más). Rol (pla_sematica.md §6): Overall → Envelope (banda exterior, nunca
        //     comparte cadena); Functional → FunctionalInterface (nunca se oculta).
        if (dimension.Tags?.Contains(CreatorTags.Overall) == true)
            return new(DimensionSemanticCategory.Overall,
                IsCritical: true, ShouldMigrateToDetail: false, ShouldBeOmitted: false,
                Role: SemanticRole.Envelope);
        if (dimension.Tags?.Contains(CreatorTags.Functional) == true)
            return new(DimensionSemanticCategory.Functional,
                IsCritical: true, ShouldMigrateToDetail: false, ShouldBeOmitted: false,
                Role: SemanticRole.FunctionalInterface);

        // 3) Contexto de ESTRUCTURA: sus cotas son de posición/tramo/ángulo entre piezas
        //    internas — semántica Structure y críticas (la cobertura de unión del QA las exige).
        //    Manda sobre la tolerancia: en un plano de estructura toda cota es de estructura
        //    (la tolerancia sigue disponible en Tags). Rol: Positioning (organiza tramos/uniones).
        if (context.DocumentKind == PlaneDocumentKind.Structure)
            return new(DimensionSemanticCategory.Structure,
                IsCritical: true, ShouldMigrateToDetail: false, ShouldBeOmitted: false,
                Role: SemanticRole.Positioning);

        // 4) Montaje (angular → Assembly, criterio heredado del motor básico). ANTES que la
        //    tolerancia: una angular tolerada sigue siendo de montaje — elevar Assembly a
        //    Inspection la mostraría en el plano de fabricación, que nunca la mostró
        //    (equivalencia de la Fase 1; revisitable con evidencia del delineante). Rol:
        //    Positioning (posición/orientación relativa entre piezas, igual que Structure).
        if (dimension.Classification == DimensionClassification.Assembly)
            return new(DimensionSemanticCategory.Assembly,
                IsCritical: dimension.Tags?.Contains("tolerancia") == true,
                ShouldMigrateToDetail: false, ShouldBeOmitted: false,
                Role: SemanticRole.Positioning);

        // 5) Tolerancia (etiqueta del motor) sobre una cota de fabricación → Inspection,
        //    CRÍTICA y nunca omitida: en el plano de fabricación se sigue mostrando (skill
        //    plane-profiles: Manufacturing muestra +Inspection si es necesaria) y el layout
        //    no debe sacrificarla.
        if (dimension.Tags?.Contains("tolerancia") == true)
            return new(DimensionSemanticCategory.Inspection,
                IsCritical: true, ShouldMigrateToDetail: false, ShouldBeOmitted: false,
                Role: SemanticRole.Inspection);

        // 6) Inspection básica (si alguna regla futura clasifica Inspection directamente).
        if (dimension.Classification == DimensionClassification.Inspection)
            return new(DimensionSemanticCategory.Inspection,
                IsCritical: true, ShouldMigrateToDetail: false, ShouldBeOmitted: false,
                Role: SemanticRole.Inspection);

        // 7) Fabricación por defecto. La candidatura a DETALLE no se decide aquí: es geometría
        //    de densidad y la resuelve DetailClusterPlanner en el layout; el perfil puede
        //    forzarla por categoría con ForceDetailFor. Rol: Machining.
        return new(DimensionSemanticCategory.Manufacturing,
            IsCritical: false, ShouldMigrateToDetail: false, ShouldBeOmitted: false,
            Role: SemanticRole.Machining);
    }
}
