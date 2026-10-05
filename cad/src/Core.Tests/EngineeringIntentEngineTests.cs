using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del Engineering Intent Engine (plan_ev.md Fase 2, 70ª): AGREGA señal real existente
/// (método de fabricación por tipo + cotas críticas/inspección/montaje + grupos funcionales);
/// no fabrica señal que no hay (Función/HiddenInformation quedan fuera). Puro y determinista.
/// </summary>
internal static class EngineeringIntentEngineTests
{
    private static readonly PlaneContext PartCtx = new(PlaneDocumentKind.Part);

    public static void Run()
    {
        Objetivo_de_fabricacion_viene_del_tipo();
        Detecta_inspeccion_criticas_y_grupos_funcionales();
        Pieza_sin_señal_da_intencion_vacia();

        Console.WriteLine("Pruebas del Engineering Intent Engine (plan_ev Fase 2): OK");
    }

    // El objetivo de fabricación lo pone ProductSemanticEngine desde el ComponentType.
    private static void Objetivo_de_fabricacion_viene_del_tipo()
    {
        var chapa = EngineeringIntentEngine.Infer(ComponentType.SheetMetal,
            new[] { new DimensionMetadata("100", DimensionClassification.Manufacturing) }, PartCtx);
        if ((chapa.ManufacturingGoal & ManufacturingMethod.Cutting) == 0 ||
            (chapa.ManufacturingGoal & ManufacturingMethod.Bending) == 0)
            throw new Exception("Una chapa debía tener objetivo de fabricación Corte+Plegado.");

        var eje = EngineeringIntentEngine.Infer(ComponentType.Shaft,
            new[] { new DimensionMetadata("⌀20", DimensionClassification.Manufacturing) }, PartCtx);
        if ((eje.ManufacturingGoal & ManufacturingMethod.Turning) == 0)
            throw new Exception("Un eje debía tener objetivo de Torneado.");
    }

    // Cota tolerada → inspección + crítica; patrón repetido → grupo funcional.
    private static void Detecta_inspeccion_criticas_y_grupos_funcionales()
    {
        var dims = new[]
        {
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing),
            new DimensionMetadata("⌀9,00", DimensionClassification.Manufacturing), // repetida → grupo
            new DimensionMetadata("30 H7", DimensionClassification.Manufacturing,
                new[] { "tolerancia" }),                                            // tolerada → inspección/crítica
        };

        var intent = EngineeringIntentEngine.Infer(ComponentType.MachinedPart, dims, PartCtx);
        if (!intent.HasInspectionGoal)
            throw new Exception("La cota tolerada debía marcar objetivo de inspección.");
        if (intent.CriticalDimensionCount < 1)
            throw new Exception("La cota tolerada debía contar como crítica.");
        if (intent.FunctionalGroupCount != 1)
            throw new Exception("Las dos ⌀9,00 iguales debían formar un grupo funcional.");
        if (intent.Summary().Length == 0 || !intent.Summary().Contains("inspección"))
            throw new Exception("El resumen debía reflejar la intención de inspección.");
    }

    private static void Pieza_sin_señal_da_intencion_vacia()
    {
        // Componente comprado (Purchased sí es un objetivo) — usamos uno sin método conocido
        // y sin cotas para forzar la intención vacía.
        var intent = EngineeringIntentEngine.Infer(
            ComponentType.Assembly, Array.Empty<DimensionMetadata>(), PartCtx);
        if (intent.CriticalDimensionCount != 0 || intent.HasInspectionGoal || intent.HasAssemblyGoal ||
            intent.FunctionalGroupCount != 0)
            throw new Exception("Sin cotas no debía haber señal de intención.");
        if (intent.ManufacturingGoal != ManufacturingMethod.Unknown)
            throw new Exception("Un conjunto no tiene método de fabricación de pieza única.");
        if (intent.Summary() != "sin intención documental destacable")
            throw new Exception("Sin señal, el resumen debía ser el texto neutro.");
    }
}
