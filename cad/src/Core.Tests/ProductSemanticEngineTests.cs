using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Pruebas de la Semántica del Producto (pla_sematica.md v3, Fase 1): el método de
/// fabricación se deduce SOLO de ComponentType, la única señal real disponible hoy.</summary>
internal static class ProductSemanticEngineTests
{
    public static void Run()
    {
        Chapa_es_corte_y_plegado();
        Weldment_es_soldadura();
        Eje_es_torneado();
        Perfil_es_corte();
        Comercial_y_estandar_son_comprados();
        Pieza_mecanizada_es_mecanizado_generico();

        Console.WriteLine("Pruebas de la Semántica del Producto (Fase 1): OK");
    }

    private static void Chapa_es_corte_y_plegado()
    {
        var info = ProductSemanticEngine.Describe(ComponentType.SheetMetal);
        if (!info.ManufacturingMethod.HasFlag(ManufacturingMethod.Cutting) ||
            !info.ManufacturingMethod.HasFlag(ManufacturingMethod.Bending))
            throw new Exception("La chapa debía combinar Cutting+Bending.");
    }

    private static void Weldment_es_soldadura()
    {
        var info = ProductSemanticEngine.Describe(ComponentType.Weldment);
        if (info.ManufacturingMethod != ManufacturingMethod.Welding)
            throw new Exception("Un weldment debía ser Welding.");
    }

    private static void Eje_es_torneado()
    {
        var info = ProductSemanticEngine.Describe(ComponentType.Shaft);
        if (info.ManufacturingMethod != ManufacturingMethod.Turning)
            throw new Exception("Un eje debía ser Turning.");
    }

    private static void Perfil_es_corte()
    {
        var info = ProductSemanticEngine.Describe(ComponentType.Profile);
        if (info.ManufacturingMethod != ManufacturingMethod.Cutting)
            throw new Exception("Un perfil debía ser Cutting.");
    }

    private static void Comercial_y_estandar_son_comprados()
    {
        if (ProductSemanticEngine.Describe(ComponentType.Commercial).ManufacturingMethod != ManufacturingMethod.Purchased)
            throw new Exception("Comercial debía ser Purchased.");
        if (ProductSemanticEngine.Describe(ComponentType.StandardPart).ManufacturingMethod != ManufacturingMethod.Purchased)
            throw new Exception("StandardPart debía ser Purchased.");
    }

    private static void Pieza_mecanizada_es_mecanizado_generico()
    {
        var info = ProductSemanticEngine.Describe(ComponentType.MachinedPart);
        if (info.ManufacturingMethod != ManufacturingMethod.Machining)
            throw new Exception("Una pieza mecanizada debía ser Machining genérico.");
    }
}
