using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>plan_evolucion4 F1+F9 v1 (59ª): clasificación documental completa (perfiles de
/// Montaje/Instalación/Comercial/General/Inspección con kind propio) y motor de normas.</summary>
internal static class ExpertProfilesTests
{
    public static void Run()
    {
        RunSelectorCoversAllKinds();
        RunProfileSemanticsCases();
        RunDraftingStandardsCases();
        Console.WriteLine("Pruebas de perfiles documentales y normas (plan_evolucion4 F1/F9): OK");
    }

    private static void RunSelectorCoversAllKinds()
    {
        foreach (PlaneDocumentKind kind in Enum.GetValues<PlaneDocumentKind>())
        {
            var profile = PlaneProfileSelector.Select(kind);
            if (string.IsNullOrWhiteSpace(profile.Name))
                throw new Exception($"El kind {kind} debía tener perfil con nombre.");
        }

        if (PlaneProfileSelector.Select(PlaneDocumentKind.Mounting).Name != "Mounting" ||
            PlaneProfileSelector.Select(PlaneDocumentKind.Installation).Name != "Installation" ||
            PlaneProfileSelector.Select(PlaneDocumentKind.Commercial).Name != "Commercial" ||
            PlaneProfileSelector.Select(PlaneDocumentKind.General).Name != "General")
            throw new Exception("Los kinds nuevos debían mapear a sus perfiles homónimos.");
    }

    private static void RunProfileSemanticsCases()
    {
        var dims = new[]
        {
            new DimensionMetadata("longitud", DimensionClassification.Manufacturing),
            new DimensionMetadata("angulo-montaje", DimensionClassification.Assembly),
            new DimensionMetadata("(orientativa)", DimensionClassification.Reference),
        };

        // Comercial (redefinido 74ª): lleva las COTAS DE FABRICACIÓN (idéntico a Manufacturing).
        // La de fabricación sí; la de montaje (Assembly, no tolerada) no; la referencia no.
        var comercial = PlaneProfileSelector.Select(PlaneDocumentKind.Commercial)
            .FilterDimensions(dims).ToList();
        var manufacturing = new ManufacturingProfile().FilterDimensions(dims).ToList();
        if (comercial.Count != manufacturing.Count || comercial.Any(c => manufacturing.All(m => m.Name != c.Name)))
            throw new Exception($"El comercial debía mostrar las mismas cotas que fabricación (mostró {comercial.Count}).");
        if (!comercial.Any(d => d.Name == "longitud"))
            throw new Exception("El comercial debía conservar la cota de fabricación.");

        // Montaje (contexto Structure, 74ª): conserva las cotas de POSICIÓN/montaje (todas menos
        // referencia — bajo contexto de estructura toda cota no-referencia es de montaje).
        var montaje = PlaneProfileSelector.Select(PlaneDocumentKind.Mounting)
            .FilterDimensions(dims).ToList();
        if (montaje.Count != 2 || montaje.Any(d => d.Name == "(orientativa)"))
            throw new Exception($"Montaje debía conservar las cotas de posición y descartar la referencia (mostró {montaje.Count}).");

        // Instalación: montaje + REFERENCIA admitida.
        var instalacion = PlaneProfileSelector.Select(PlaneDocumentKind.Installation)
            .FilterDimensions(dims).ToList();
        if (instalacion.Count != 2 || !instalacion.Any(d => d.Name == "(orientativa)"))
            throw new Exception("Instalación debía admitir además la cota de referencia.");

        // General: fabricación + montaje (referencia fuera, como siempre).
        var general = PlaneProfileSelector.Select(PlaneDocumentKind.General)
            .FilterDimensions(dims).ToList();
        if (general.Count != 2 || !general.Any(d => d.Name == "longitud") || !general.Any(d => d.Name == "angulo-montaje"))
            throw new Exception("General debía conservar fabricación y montaje.");

        // Montaje/Instalación no fragmentan en detalles; ambos llevan globos+BOM.
        var mountingProfile = PlaneProfileSelector.Select(PlaneDocumentKind.Mounting);
        if (mountingProfile.Details.MigrateDenseClusters || !mountingProfile.Balloons.Balloons || !mountingProfile.Balloons.PartsList)
            throw new Exception("Montaje debía llevar globos+BOM y no migrar detalles.");
    }

    private static void RunDraftingStandardsCases()
    {
        if (!ReferenceEquals(DraftingStandards.Current, DraftingStandards.Une))
            throw new Exception("La norma activa por defecto debía ser la UNE del proyecto.");
        if (!DraftingStandards.Une.Name.Contains("UNE 1-039-94"))
            throw new Exception("La norma debía identificarse (UNE 1-039-94).");

        // El planner de detalles consume las escalas DEL MOTOR — mismos valores vigentes.
        if (!DetailFencePlanner.StandardScales.SequenceEqual(new[] { 5.0, 3.0, 2.0, 1.0 }))
            throw new Exception("Las escalas de detalle debían seguir siendo {5,3,2,1} (ISO 5455).");
        if (!ReferenceEquals(DetailFencePlanner.StandardScales, DraftingStandards.Current.DetailScales))
            throw new Exception("El planner debía leer las escalas del motor de normas.");
    }
}
