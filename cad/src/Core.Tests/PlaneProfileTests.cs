using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de los perfiles-objeto (46ª tanda, Fase 5 punto 15): cada perfil debe reproducir
/// EXACTAMENTE el comportamiento que antes vivía hardcodeado (filtro Manufacturing en
/// PartDimensionPipeline, QualityChecks.ForPart/ForStructure en los builders) y el selector
/// debe cubrir sus reglas de la skill plane-profiles (IPT→Manufacturing, chapa→Manufacturing
/// de momento, estructura→Structure, forzable).
/// </summary>
internal static class PlaneProfileTests
{
    public static void Run()
    {
        Manufacturing_filtra_igual_que_el_filtro_existente_y_usa_qa_de_pieza();
        Structure_no_filtra_y_usa_qa_de_estructura();
        Selector_mapea_tipos_y_respeta_el_forzado();
        Configuracion_ampliada_reproduce_el_comportamiento_actual();

        Console.WriteLine("Pruebas de perfiles de plano (46ª/50ª): OK");
    }

    // Plan v3 punto 5: los defaults de la configuración ampliada REPRODUCEN el comportamiento
    // actual (migración de detalles activa con el umbral de AnnotationDensity, isométrica y
    // detalles permitidos, solo plano nativo, sin globos), la estructura no migra detalles y
    // el perfil de chapa delega en el comportamiento de fabricación.
    private static void Configuracion_ampliada_reproduce_el_comportamiento_actual()
    {
        var manufacturing = new ManufacturingProfile();
        IPlaneProfile m = manufacturing;
        if (!m.Details.MigrateDenseClusters ||
            Math.Abs(m.Details.DenseDensityThreshold - InventorDrawingAutomation.Core.Layout.AnnotationDensity.DenseThreshold) > 1e-12)
            throw new Exception("Manufacturing debía migrar detalles con el umbral de densidad actual.");
        if (!m.Views.IncludeIsometric || !m.Views.AllowDetailViews)
            throw new Exception("Manufacturing debía permitir isométrica y vistas de detalle (comportamiento actual).");
        if (!m.Export.NativeDrawing || m.Export.Pdf || m.Export.Dwg || m.Export.Dxf)
            throw new Exception("Manufacturing debía exportar solo el plano nativo (comportamiento actual).");
        if (m.Balloons.Balloons || m.Balloons.PartsList)
            throw new Exception("Un plano de pieza no lleva globos ni lista de piezas.");

        // v4 Fases 2-3: sin secciones y con estilo neutro por defecto (comportamiento actual).
        if (m.Sections.EnableSections || m.Style.TextHeightFactor != 1.0 || m.Style.SpacingFactor != 1.0)
            throw new Exception("Manufacturing no genera secciones y su estilo es el de siempre (factores 1,0).");

        IPlaneProfile s = new StructureProfile();
        if (s.Details.MigrateDenseClusters)
            throw new Exception("El perfil Structure no migra clústeres a detalles (acota por posición).");
        if (s.Sections.EnableSections)
            throw new Exception("El perfil Structure no genera secciones (comportamiento actual).");

        IPlaneProfile pro = new ProfessionalAssemblyProfile();
        if (!pro.Sections.EnableSections || pro.Sections.MaxSections != 1)
            throw new Exception("El conjunto profesional debía generar la sección A-A (máx. 1).");

        IPlaneProfile sm = new SheetMetalProfile();
        if (sm.Qa != QualityChecks.ForPart)
            throw new Exception("El perfil SheetMetal usa hoy el QA de pieza (delega en fabricación).");
        var kept = sm.FilterDimensions(Dims).ToList();
        var expected = new ManufacturingProfile().FilterDimensions(Dims).ToList();
        if (!kept.SequenceEqual(expected))
            throw new Exception("El perfil SheetMetal debía filtrar exactamente igual que Manufacturing (delegación).");
    }

    private static readonly DimensionMetadata[] Dims =
    {
        new("longitud", DimensionClassification.Manufacturing),
        new("control", DimensionClassification.Inspection),
        new("montaje", DimensionClassification.Assembly),
        new("(derivada)", DimensionClassification.Reference),
        new("auxiliar", DimensionClassification.Auxiliary),
    };

    private static void Manufacturing_filtra_igual_que_el_filtro_existente_y_usa_qa_de_pieza()
    {
        var profile = new ManufacturingProfile();

        if (profile.Qa != QualityChecks.ForPart)
            throw new Exception("El perfil Manufacturing debía aplicar QualityChecks.ForPart.");

        // Vía semántica (plan v4): igual que el filtro previo SALVO que Inspection también se
        // muestra en fabricación (skill plane-profiles: "+Inspection si es necesaria para
        // fabricar"). El motor básico hoy nunca clasifica Inspection directamente (solo la
        // semántica vía tag «tolerancia»), así que el comportamiento de las corridas no cambia.
        var kept = profile.FilterDimensions(Dims).ToList();
        if (kept.Count != 2 || kept[0].Name != "longitud" || kept[1].Name != "control")
            throw new Exception($"El perfil Manufacturing debía conservar 'longitud' y 'control' (fabricación+inspección), conservó [{string.Join(",", kept.Select(d => d.Name))}].");
        if (kept.Any(d => d.Name is "montaje" or "(derivada)" or "auxiliar"))
            throw new Exception("Montaje/referencia/auxiliar no pertenecen al plano de fabricación.");

        // El emparejado metadato→cota del pipeline es por IDENTIDAD de referencia: el filtro
        // debe devolver las MISMAS instancias, no copias equivalentes.
        if (!ReferenceEquals(kept[0], Dims[0]))
            throw new Exception("El filtro del perfil debía devolver las mismas instancias de metadato (identidad de referencia).");
    }

    private static void Structure_no_filtra_y_usa_qa_de_estructura()
    {
        var profile = new StructureProfile();

        if (profile.Qa != QualityChecks.ForStructure)
            throw new Exception("El perfil Structure debía aplicar QualityChecks.ForStructure.");

        var kept = profile.FilterDimensions(Dims).ToList();
        if (kept.Count != Dims.Length || !kept.SequenceEqual(Dims))
            throw new Exception("El perfil Structure no debía filtrar ninguna dimensión (acotado de posición, sin metadatos).");
    }

    private static void Selector_mapea_tipos_y_respeta_el_forzado()
    {
        if (PlaneProfileSelector.Select(PlaneDocumentKind.Part) is not ManufacturingProfile)
            throw new Exception("Pieza debía seleccionar el perfil Manufacturing.");
        if (PlaneProfileSelector.Select(PlaneDocumentKind.SheetMetal) is not SheetMetalProfile)
            throw new Exception("Chapa debía seleccionar el perfil SheetMetal (propio desde la 50ª; delega en fabricación).");
        if (PlaneProfileSelector.Select(PlaneDocumentKind.Structure) is not StructureProfile)
            throw new Exception("Estructura debía seleccionar el perfil Structure.");

        var forced = new StructureProfile();
        if (!ReferenceEquals(PlaneProfileSelector.Select(PlaneDocumentKind.Part, forced), forced))
            throw new Exception("El perfil forzado debía ganar a la selección automática.");
    }
}
