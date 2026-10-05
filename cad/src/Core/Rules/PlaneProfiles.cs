using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>Vistas que el perfil permite (plan v3 punto 5; ampliado en v4 Fase 2).
/// <paramref name="AllowedViewNames"/> restringe la rejilla a esas vistas por nombre
/// (null = todas — comportamiento actual). Defaults = planos de pieza de siempre.</summary>
public sealed record ProfileViewsConfig(
    bool IncludeIsometric = true, bool AllowDetailViews = true,
    IReadOnlyList<string>? AllowedViewNames = null,
    // E2-parcial (89ª-decies): TOPE de vistas aprendido del delineante (política numero-vistas).
    // null = sin tope (comportamiento previo). Lo aplica ViewIntentPlanner.FilterAllowed.
    int? MaxViewCount = null,
    // 93ª-sexies (receta v2 = COMPOSICIÓN): tope de ORTOGONALES y nº de SECCIONES prescritos por
    // la receta del delineante. Con MaxOrthoCount el recorte deja de ser «tira la iso primero»
    // y pasa a respetar el reparto medido (o2+i1+s1 ≠ o3). null = como antes.
    int? MaxOrthoCount = null,
    int? SectionCount = null)
{
    public static readonly ProfileViewsConfig Default = new();
}

/// <summary>Secciones del plano (plan v4 Fase 2): si el perfil genera secciones (A-A, B-B…),
/// cuántas como máximo y con qué factor de escala respecto a la vista de origen. Default =
/// SIN secciones (comportamiento actual: ningún flujo las genera).</summary>
/// <param name="RequireOcclusionSignal">Plan v5 Fase 1: la sección solo se crea si la vista de
/// origen tiene COMPONENTES OCULTOS (ocurrencias sin ninguna curva visible — señal validada
/// por miniproyecto, INVENTOR_BUGS §Oclusión). Es el criterio del delineante: una sección
/// A-A que no revela nada oculto es ruido. false = sección incondicional.</param>
public sealed record ProfileSectionConfig(
    bool EnableSections = false, int MaxSections = 0, double ScaleFactor = 1.0,
    bool RequireOcclusionSignal = true)
{
    public static readonly ProfileSectionConfig Default = new();
}

/// <summary>Estilo y presentación (plan v4 Fase 3): factores sobre la altura de texto de cota
/// y el paso de separación del layout. Defaults 1,0 = los valores de siempre (la altura por
/// tamaño de hoja y el paso escalado siguen decidiéndose donde siempre; el perfil solo los
/// modula).</summary>
public sealed record ProfileStyleConfig(
    double TextHeightFactor = 1.0, double SpacingFactor = 1.0,
    // Separación mínima entre textos de cota (plan de acotado §3.2). null = la constante
    // CALIBRADA del proyecto (1,3 cm, tabla §12 del historial — el 0,35 sugerido por el plan
    // es un cambio masivo que exige recalibración con corrida, no un default).
    double? MinDimensionTextSpacingCm = null,
    // "CARÁCTER" del delineante (plan "delineante pro"): multiplicadores sobre los costes del
    // optimizador que este perfil quiera endurecer o relajar. LeaderCostFactor >1 = leaders
    // cortos a toda costa (conservador); <1 = acepta leaders largos por aprovechar huecos
    // lejanos (agresivo). OrderStrictnessFactor multiplica el coste de invertir la jerarquía
    // de cotas anidadas. Defaults 1,0 = los costes vigentes tal cual (sin cambio).
    double LeaderCostFactor = 1.0,
    double OrderStrictnessFactor = 1.0)
{
    public static readonly ProfileStyleConfig Default = new();
}

/// <summary>Formatos de exportación del perfil. Hoy el generador solo guarda el plano nativo
/// (.dwg/.idw según instalación); los formatos adicionales quedan declarados para cuando exista
/// un exportador que los consuma.</summary>
public sealed record ProfileExportConfig(bool NativeDrawing = true, bool Pdf = false, bool Dwg = false, bool Dxf = false)
{
    public static readonly ProfileExportConfig Default = new();
}

/// <summary>Globos y lista de piezas del perfil. Los planos de pieza/estructura acotada no
/// llevan globos (los despieces y el plano de conjunto tienen su propio flujo, aún no
/// perfilado).</summary>
public sealed record ProfileBalloonConfig(bool Balloons = false, bool PartsList = false)
{
    public static readonly ProfileBalloonConfig Default = new();
}

/// <summary>Vistas de detalle y densidad (plan v3 punto 5): si el perfil migra clústeres densos
/// a detalles y con qué umbral de densidad se relaja el mínimo de cotas por clúster. Defaults =
/// comportamiento actual (migración activa, umbral de <see cref="AnnotationDensity"/>).</summary>
public sealed record ProfileDetailConfig(
    bool MigrateDenseClusters = true,
    double DenseDensityThreshold = AnnotationDensity.DenseThreshold,
    // Mínimo de cotas para justificar un detalle (plan de acotado §5.1; el valor vigente
    // calibrado es 3 — subirlo a 4 como sugiere el plan exige corrida de calibración).
    int MinDimsPerCluster = 3,
    // Escala preferida del detalle (plan §5.3, "1:10"); null = los zooms ISO estándar de
    // siempre (5:1>3:1>2:1 apuntando a ¼ de hoja). Cableado gateado a corrida.
    double? PreferredDetailScale = null,
    // ── Mandos de migración agresiva (petición 2026-07-14, plano P010) ──
    // Tope de vistas de detalle por hoja (vigente calibrado: 3 — P010 se quedaba sin migrar
    // clústeres nuevos por el tope, no por falta de candidatos).
    int MaxDetailViews = 3,
    // Qué radio dibujado cuenta como "cota LOCAL" candidata a detalle: fracción de la vista
    // (vigente 12 %). Subirlo captura radiales medianas; las globales (⌀305, R520) siguen
    // fuera por magnitud.
    double LocalNeighborhoodFraction = 0.12,
    // Migración AGRESIVA permanente: mínimo de cotas por clúster relajado y valla expandida
    // SIEMPRE (no solo con hoja saturada o en el reintento de chapa) — "todo lo de la zona
    // migra al detalle y la figura queda limpia". Default false = comportamiento vigente.
    bool AggressiveMigration = false)
{
    public static readonly ProfileDetailConfig Default = new();
}

/// <summary>
/// Perfil de plano (Fase 5, punto 15 del plan de evolución — 46ª tanda): objeto de configuración
/// que decide QUÉ información muestra un plano y qué chequeos de QA le aplican, según el
/// propósito del documento. Un perfil solo decide qué visualizar sobre dimensiones YA
/// clasificadas — nunca crea, clasifica ni modifica información (la clasificación la produce
/// <c>DimensionClassificationEngine</c> y no conoce perfiles; ver skill plane-profiles).
///
/// La interfaz arrancó mínima (46ª: nombre, filtro, QA) y la 50ª (plan v3 punto 5) añadió la
/// configuración completa como miembros con implementación POR DEFECTO: los defaults reproducen
/// el comportamiento actual, el pipeline consume <see cref="Details"/>, y Views/Export/Balloons
/// quedan declarados para los flujos aún no perfilados (conjunto/despiece/exportación).
/// </summary>
public interface IPlaneProfile
{
    string Name { get; }

    /// <summary>Chequeos de QA que aplican a este tipo de plano (antes hardcodes
    /// <c>QualityChecks.ForPart</c>/<c>ForStructure</c> en los builders).</summary>
    QualityChecks Qa { get; }

    /// <summary>Filtra las dimensiones clasificadas dejando solo las que este perfil muestra.
    /// No reordena ni transforma: el emparejado metadato→cota aguas abajo es por identidad de
    /// referencia (ver <c>PartDimensionPipeline.Produce</c>).</summary>
    IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions);

    // ── Ampliación del plan v3 punto 5: configuración completa del perfil ──
    // Miembros con implementación por defecto: los defaults reproducen el comportamiento
    // actual, así que un perfil solo declara lo que hace DISTINTO (OCP; los perfiles
    // existentes no cambian). El pipeline consume Details; Views/Export/Balloons quedan
    // declarados para los flujos que aún no están perfilados (conjunto/despiece/export).

    ProfileViewsConfig Views => ProfileViewsConfig.Default;
    ProfileExportConfig Export => ProfileExportConfig.Default;
    ProfileBalloonConfig Balloons => ProfileBalloonConfig.Default;
    ProfileDetailConfig Details => ProfileDetailConfig.Default;
    ProfileSectionConfig Sections => ProfileSectionConfig.Default;
    ProfileStyleConfig Style => ProfileStyleConfig.Default;

    // ── Semántica de cotado (plan v4, Fase 1) ──
    // El perfil decide QUÉ CATEGORÍAS SEMÁNTICAS muestra y cuáles fuerza a detalle. Los
    // defaults reproducen el comportamiento del filtro previo de pieza: fabricación +
    // inspección (una cota tolerada es Manufacturing con tag y siempre se mostró; la skill
    // plane-profiles lo exige: "Manufacturing muestra +Inspection si es necesaria").

    /// <summary>Contexto con el que este perfil clasifica semánticamente sus cotas.</summary>
    PlaneContext Context => new(PlaneDocumentKind.Part);

    bool AllowReferenceDimensions => false;

    bool AllowCategory(DimensionSemanticCategory category) =>
        category is DimensionSemanticCategory.Manufacturing or DimensionSemanticCategory.Inspection
                 or DimensionSemanticCategory.Overall or DimensionSemanticCategory.Functional;

    bool ForceDetailFor(DimensionSemanticCategory category) => false;

    /// <summary>Prioridad de layout por categoría (plan de acotado §7): las primeras resisten
    /// más en el optimizador. Orden por defecto del criterio del delineante: crítica de
    /// control > funcional > global > estructura > montaje > fabricación > detalle > referencia.
    /// (El cableado al peso de desplazamiento del optimizador está gateado a corrida.)</summary>
    IReadOnlyList<DimensionSemanticCategory> PriorityOrder => DefaultPriorityOrder;

    static IReadOnlyList<DimensionSemanticCategory> DefaultPriorityOrder { get; } = new[]
    {
        DimensionSemanticCategory.Inspection,
        DimensionSemanticCategory.Functional,
        DimensionSemanticCategory.Overall,
        DimensionSemanticCategory.Structure,
        DimensionSemanticCategory.Assembly,
        DimensionSemanticCategory.Manufacturing,
        DimensionSemanticCategory.DetailCandidate,
        DimensionSemanticCategory.Reference,
    };

    /// <summary>Filtro SEMÁNTICO compartido: conserva las cotas cuya categoría permite el
    /// perfil y que la semántica no manda omitir (las Reference sobreviven solo con
    /// <see cref="AllowReferenceDimensions"/>). Mantiene instancias y orden (el emparejado
    /// aguas abajo es por identidad de referencia).</summary>
    IEnumerable<DimensionMetadata> FilterBySemantics(IEnumerable<DimensionMetadata> dimensions)
    {
        foreach (var dim in dimensions)
        {
            var info = DimensionSemanticClassifier.Instance.Classify(dim, Context);
            if (info.Category == DimensionSemanticCategory.Reference)
            {
                if (AllowReferenceDimensions) yield return dim;
                continue;
            }
            if (info.ShouldBeOmitted) continue;
            if (AllowCategory(info.Category)) yield return dim;
        }
    }
}

/// <summary>
/// Perfil de FABRICACIÓN — el comportamiento actual de los planos de pieza (y de chapa, que hoy
/// comparte el flujo de pieza): muestra solo cotas Manufacturing (delegando en
/// <see cref="DimensionProfileFilter"/>, que ya funciona y tiene test) y aplica el QA completo
/// de pieza.
/// </summary>
public sealed class ManufacturingProfile : IPlaneProfile
{
    public string Name => "Manufacturing";

    public QualityChecks Qa => QualityChecks.ForPart;

    // Vía SEMÁNTICA (plan v4 Fase 1): equivalencia exacta con el filtro previo
    // (DimensionProfileFilter/Manufacturing) verificada por test — las toleradas (semántica
    // Inspection) siempre se mostraron porque su categoría básica es Manufacturing.
    public IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions)
        => ((IPlaneProfile)this).FilterBySemantics(dimensions);
}

/// <summary>
/// Perfil de ESTRUCTURA — el comportamiento actual de los planos de estructura. Las estructuras
/// se acotan por POSICIÓN entre piezas internas (no Retrieve de Model Dimensions), así que no
/// hay metadatos que filtrar: el perfil solo aporta la configuración de QA (<c>ForStructure</c>,
/// cuya cobertura la valora <c>UnionCoverage</c> desde el generador, no el analizador).
/// </summary>
public sealed class StructureProfile : IPlaneProfile
{
    public string Name => "Structure";

    public QualityChecks Qa => QualityChecks.ForStructure;

    public IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions)
        => dimensions;

    // Las estructuras acotan por posición: no pasan por el pipeline de Retrieve y nunca
    // migran clústeres a detalles.
    public ProfileDetailConfig Details { get; } = new(MigrateDenseClusters: false);

    public PlaneContext Context => new(PlaneDocumentKind.Structure);

    // Semántica de estructura: sus cotas de posición/ángulo son Structure (críticas para la
    // cobertura de unión); Assembly, Inspection y las globales/funcionales también pertenecen
    // a este plano (plan de acotado §3.1: tramos + envolvente + alturas clave).
    public bool AllowCategory(DimensionSemanticCategory category) =>
        category is DimensionSemanticCategory.Structure
                 or DimensionSemanticCategory.Assembly
                 or DimensionSemanticCategory.Inspection
                 or DimensionSemanticCategory.Overall
                 or DimensionSemanticCategory.Functional;
}

/// <summary>
/// Perfil de CHAPA (plan v3 punto 5, "perfil de chapa propio"): hoy DELEGA por completo en el
/// comportamiento de fabricación (mismo filtro y mismo QA — la chapa comparte el flujo de pieza
/// desde la 46ª), pero ya existe como punto de anclaje: cuando el flat pattern/K-Factor/tabla de
/// pliegues se perfilen, la variación vivirá aquí sin tocar Manufacturing. El selector ya lo
/// devuelve para <see cref="PlaneDocumentKind.SheetMetal"/>; falta que el flujo de pieza pase
/// ese kind cuando detecta chapa (hoy pasa Part — cableado pendiente de evidencia real).
/// </summary>
public sealed class SheetMetalProfile : IPlaneProfile
{
    public string Name => "SheetMetal";

    public QualityChecks Qa => QualityChecks.ForPart;

    public PlaneContext Context => new(PlaneDocumentKind.SheetMetal);

    public IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions)
        => ((IPlaneProfile)this).FilterBySemantics(dimensions);
}

/// <summary>
/// Perfil «PLANO DE CONJUNTO PROFESIONAL» (plan v4 Fase 1): la intención del delineador del PDF
/// de referencia. Prioriza la información de ESTRUCTURA y MONTAJE (tramos, uniones, ángulos,
/// posiciones), conserva las críticas de inspección, y OCULTA la fabricación de detalle y las
/// referencias — la fabricación vive en los planos de pieza, no en el conjunto. Lleva globos y
/// lista de piezas, y fuerza a vista de detalle las zonas candidatas. Lo consumirá el flujo de
/// conjunto en la Fase 2 (secciones A-A/detalles B-C-D deciden allí, con el Section Engine);
/// seleccionable ya vía <see cref="PlaneDocumentKind.Assembly"/> o forzándolo.
/// </summary>
public sealed class ProfessionalAssemblyProfile : IPlaneProfile
{
    public string Name => "ProfessionalAssembly";

    // El QA de conjunto valora cobertura de unión desde el generador (patrón UnionCoverage),
    // no los chequeos de papel de pieza — igual que las estructuras.
    public QualityChecks Qa => QualityChecks.ForStructure;

    public PlaneContext Context => new(PlaneDocumentKind.Assembly);

    public ProfileBalloonConfig Balloons { get; } = new(Balloons: true, PartsList: true);

    // El PDF de referencia lleva sección A-A: el planner la coloca en la celda de la Trasera
    // (la vista menos informativa del conjunto, espejo de la Frontal) cortando la Frontal por
    // su centro. Hasta 1 sección; los detalles B/C/D los cubre el flujo de clústeres.
    public ProfileSectionConfig Sections { get; } = new(EnableSections: true, MaxSections: 1);

    public bool AllowCategory(DimensionSemanticCategory category) =>
        category is DimensionSemanticCategory.Structure
                 or DimensionSemanticCategory.Assembly
                 or DimensionSemanticCategory.Inspection
                 or DimensionSemanticCategory.Overall
                 or DimensionSemanticCategory.Functional;

    public bool ForceDetailFor(DimensionSemanticCategory category) =>
        category == DimensionSemanticCategory.DetailCandidate;

    public IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions)
        => ((IPlaneProfile)this).FilterBySemantics(dimensions);
}

/// <summary>
/// Perfil de INSPECCIÓN (plan de acotado §7 / skill plane-profiles): muestra la fabricación Y
/// las críticas de control — tolerancias, funcionales, globales — para el plano de verificación.
/// Sin selección automática por tipo de documento (ningún flujo lo produce aún): se usa
/// FORZÁNDOLO en el selector.
/// </summary>
public sealed class InspectionProfile : IPlaneProfile
{
    public string Name => "Inspection";

    public QualityChecks Qa => QualityChecks.ForPart;

    public bool AllowCategory(DimensionSemanticCategory category) =>
        category is DimensionSemanticCategory.Manufacturing
                 or DimensionSemanticCategory.Inspection
                 or DimensionSemanticCategory.Functional
                 or DimensionSemanticCategory.Overall;

    public IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions)
        => ((IPlaneProfile)this).FilterBySemantics(dimensions);
}

/// <summary>Tipo de documento del que se genera el plano, ya decidido por el llamante
/// (<c>DrawingCreator</c> sabe si el job es pieza o estructura; la chapa la detecta
/// <c>PartDrawingBuilder</c> dentro del flujo de pieza).</summary>
public enum PlaneDocumentKind
{
    Part,
    SheetMetal,
    Structure,
    /// <summary>Plano de CONJUNTO (el .iam raíz) — perfil profesional del plan v4.</summary>
    Assembly,

    // ── Clasificación documental completa (plan_evolucion4 FASE 1, 59ª) — cada tipo de plano
    // con reglas propias. Los flujos aún no los PRODUCEN automáticamente (el clasificador
    // documental que decide "esto es un plano de montaje" es trabajo futuro); ya son
    // seleccionables por perfil forzado y quedan listos para ese clasificador.
    /// <summary>Plano de INSPECCIÓN/control (el perfil existía desde la 51ª; ahora con kind propio).</summary>
    Inspection,
    /// <summary>Plano de MONTAJE: uniones, posiciones entre componentes, globos+BOM.</summary>
    Mounting,
    /// <summary>Plano de INSTALACIÓN: implantación en obra — montaje + referencias admitidas.</summary>
    Installation,
    /// <summary>Plano COMERCIAL: presentación sin cotas.</summary>
    Commercial,
    /// <summary>Plano GENERAL: visión completa — todas las categorías relevantes.</summary>
    General,
}

/// <summary>
/// Perfil de MONTAJE (plan_evolucion4 F1, 59ª): el plano que enseña CÓMO SE UNE — posiciones
/// entre componentes, envolventes y funcionales, con globos y lista de materiales; sin cotas de
/// fabricación (esas viven en el plano de pieza) y sin fragmentar en detalles (el montador lee
/// el conjunto entero). QA de estructura (la cobertura fina la aporta el generador).
/// </summary>
public sealed class MountingProfile : IPlaneProfile
{
    public string Name => "Mounting";
    public QualityChecks Qa => QualityChecks.ForStructure;
    public IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions)
        => ((IPlaneProfile)this).FilterBySemantics(dimensions);
    // Contexto STRUCTURE (74ª): un plano de montaje acota por POSICIÓN entre componentes igual
    // que una estructura. Sin este contexto, las cotas de posición LINEALES se clasificarían
    // como Manufacturing (regla por defecto) y el filtro de abajo las descartaría → el plano de
    // montaje saldría casi vacío. Bajo contexto Structure, toda cota no-referencia es Structure
    // (cota de montaje) y sobrevive; las de referencia se siguen descartando.
    public PlaneContext Context => new(PlaneDocumentKind.Structure);
    public ProfileDetailConfig Details { get; } = new(MigrateDenseClusters: false);
    public ProfileBalloonConfig Balloons { get; } = new(Balloons: true, PartsList: true);
    public bool AllowCategory(DimensionSemanticCategory category) =>
        category is DimensionSemanticCategory.Assembly
                 or DimensionSemanticCategory.Structure
                 or DimensionSemanticCategory.Overall
                 or DimensionSemanticCategory.Functional;
}

/// <summary>
/// Perfil de INSTALACIÓN (plan_evolucion4 F1, 59ª): implantación en obra — como montaje pero
/// las cotas de REFERENCIA se admiten (distancias orientativas a paredes/equipos existentes son
/// el pan de cada día de un plano de instalación).
/// </summary>
public sealed class InstallationProfile : IPlaneProfile
{
    public string Name => "Installation";
    public QualityChecks Qa => QualityChecks.ForStructure;
    public IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions)
        => ((IPlaneProfile)this).FilterBySemantics(dimensions);
    public PlaneContext Context => new(PlaneDocumentKind.Installation);
    public ProfileDetailConfig Details { get; } = new(MigrateDenseClusters: false);
    public ProfileBalloonConfig Balloons { get; } = new(Balloons: true, PartsList: true);
    public bool AllowReferenceDimensions => true;
    public bool AllowCategory(DimensionSemanticCategory category) =>
        category is DimensionSemanticCategory.Assembly
                 or DimensionSemanticCategory.Structure
                 or DimensionSemanticCategory.Overall
                 or DimensionSemanticCategory.Functional;
}

/// <summary>
/// Perfil COMERCIAL. **Redefinido en la 74ª por decisión del usuario**: el plano comercial de
/// ESTE proyecto lleva las COTAS DE FABRICACIÓN (no la "presentación sin cotas" del comercial
/// legado). Es, por tanto, funcionalmente IDÉNTICO a <see cref="ManufacturingProfile"/> (mismo
/// QA de pieza, mismo filtro semántico de fabricación, mismo contexto Part y defaults) — cambia
/// solo el nombre/propósito. Consecuencia deliberada: con el Drawing Purpose Analyzer activo, un
/// <c>.ipt</c> tratado como comercial produce EXACTAMENTE la misma salida que el plano de pieza
/// de fabricación (sin regresión de las piezas frente a la referencia).
///
/// 93ª — el analizador dejó de mandar aquí TODOS los .ipt: ahora solo llegan las piezas que el
/// <see cref="ComponentClassifier"/> clasifica como COMPRADAS (Commercial/StandardPart) — que
/// hoy, además, no generan plano (<c>GenerateDrawing = false</c> aguas arriba). El perfil queda
/// como el punto de enganche correcto para el día que las compradas tengan hoja de
/// identificación propia; la equivalencia con Manufacturing (74ª) se mantiene intacta.
/// </summary>
public sealed class CommercialProfile : IPlaneProfile
{
    public string Name => "Commercial";
    public QualityChecks Qa => QualityChecks.ForPart;
    public IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions)
        => ((IPlaneProfile)this).FilterBySemantics(dimensions);
    // Context (Part), AllowCategory (fabricación: Manufacturing/Inspection/Overall/Functional),
    // Details (migra clústeres) y Balloons (ninguno) quedan en los DEFAULTS de IPlaneProfile —
    // los mismos que Manufacturing.
}

/// <summary>
/// Perfil GENERAL (plan_evolucion4 F1, 59ª): visión completa — todas las categorías relevantes
/// (fabricación + inspección + montaje + estructura + globales/funcionales) con el QA completo
/// de pieza. El "enséñamelo todo" para revisión interna.
/// </summary>
public sealed class GeneralProfile : IPlaneProfile
{
    public string Name => "General";
    public QualityChecks Qa => QualityChecks.ForPart;
    public IEnumerable<DimensionMetadata> FilterDimensions(IEnumerable<DimensionMetadata> dimensions)
        => ((IPlaneProfile)this).FilterBySemantics(dimensions);
    public PlaneContext Context => new(PlaneDocumentKind.General);
    public bool AllowCategory(DimensionSemanticCategory category) =>
        category is DimensionSemanticCategory.Manufacturing
                 or DimensionSemanticCategory.Inspection
                 or DimensionSemanticCategory.Assembly
                 or DimensionSemanticCategory.Structure
                 or DimensionSemanticCategory.Overall
                 or DimensionSemanticCategory.Functional;
}

/// <summary>
/// Selección automática de perfil (skill plane-profiles): pieza → Manufacturing, chapa →
/// Manufacturing (hoy comparte el flujo de pieza; será SheetMetal cuando exista un perfil real
/// de chapa), estructura → Structure. Desde la 59ª (plan_evolucion4 F1) TODOS los tipos
/// documentales tienen perfil asignado. Forzable pasando un perfil explícito, que gana siempre.
/// </summary>
public static class PlaneProfileSelector
{
    private static readonly ManufacturingProfile Manufacturing = new();
    private static readonly StructureProfile Structure = new();
    private static readonly SheetMetalProfile SheetMetal = new();
    private static readonly ProfessionalAssemblyProfile ProfessionalAssembly = new();
    private static readonly InspectionProfile Inspection = new();
    private static readonly MountingProfile Mounting = new();
    private static readonly InstallationProfile Installation = new();
    private static readonly CommercialProfile Commercial = new();
    private static readonly GeneralProfile General = new();

    public static IPlaneProfile Select(PlaneDocumentKind kind, IPlaneProfile? forced = null)
        => forced ?? kind switch
        {
            PlaneDocumentKind.Part => Manufacturing,
            PlaneDocumentKind.SheetMetal => SheetMetal,
            PlaneDocumentKind.Structure => Structure,
            PlaneDocumentKind.Assembly => ProfessionalAssembly,
            PlaneDocumentKind.Inspection => Inspection,
            PlaneDocumentKind.Mounting => Mounting,
            PlaneDocumentKind.Installation => Installation,
            PlaneDocumentKind.Commercial => Commercial,
            PlaneDocumentKind.General => General,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Tipo de documento sin perfil asignado."),
        };
}
