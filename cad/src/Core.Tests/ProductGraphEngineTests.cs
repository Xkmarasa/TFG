using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del Product Graph (plan_ev__automatic.md F1, 81ª): nodos = componentes con función;
/// aristas de REPETICIÓN (firma) y CONTACTO (cajas 3D). Puro y determinista; no inventa
/// relaciones geométricas sin señal.
/// </summary>
internal static class ProductGraphEngineTests
{
    private static InventorComponentInfo Box(int reference, string name, ComponentType type,
        double x0, double x1, double y0 = 0, double y1 = 10, double z0 = 0, double z1 = 10) =>
        new()
        {
            ReferenceNumber = reference, FileName = name, Type = type,
            MinXCm = x0, MaxXCm = x1, MinYCm = y0, MaxYCm = y1, MinZCm = z0, MaxZCm = z1,
            // PartSignature usa Length/Width/Height (mm), no el bbox → derivarlas del tamaño (cm→mm)
            // para que la firma física sea significativa (dos cajas del mismo tamaño = misma firma).
            LengthMm = (x1 - x0) * 10, WidthMm = (y1 - y0) * 10, HeightMm = (z1 - z0) * 10,
        };

    public static void Run()
    {
        NodosLlevanTipoYFuncion();
        AristaDeContactoEntreCajasQueSeTocan();
        AristaDeRepeticionEntreComponentesIguales();

        Console.WriteLine("Pruebas del Product Graph (plan_ev__automatic F1): OK");
    }

    private static void NodosLlevanTipoYFuncion()
    {
        var comps = new[] { Box(1, "Barandilla lateral", ComponentType.Weldment, 0, 10) };
        var graph = ProductGraphEngine.Build(comps);
        if (graph.Nodes.Count != 1)
            throw new Exception("Debía haber un nodo por componente.");
        if (graph.Nodes[0].Function != ComponentFunction.Seguridad)
            throw new Exception("El nodo debía llevar la función deducida (Barandilla → Seguridad).");
    }

    private static void AristaDeContactoEntreCajasQueSeTocan()
    {
        // Dos cajas adyacentes en X (se tocan en x=10) y una tercera lejos.
        var comps = new[]
        {
            Box(1, "A", ComponentType.Profile, 0, 10),
            Box(2, "B", ComponentType.Profile, 10, 20),
            Box(3, "C", ComponentType.Profile, 100, 110),
        };
        var graph = ProductGraphEngine.Build(comps, contactToleranceCm: 0.1);
        if (graph.ContactEdgeCount < 1)
            throw new Exception("Las dos cajas adyacentes debían generar una arista de contacto.");
        // C, lejos, no debe tocar a nadie → no todas las parejas son contacto.
        if (graph.ContactEdgeCount >= 3)
            throw new Exception("La caja lejana no debía estar en contacto con las demás.");
    }

    private static void AristaDeRepeticionEntreComponentesIguales()
    {
        // Dos piezas con la misma firma física (mismo tipo + mismas medidas) → repetición.
        var comps = new[]
        {
            Box(1, "PZA", ComponentType.MachinedPart, 0, 10, 0, 10, 0, 10),
            Box(2, "PZA", ComponentType.MachinedPart, 50, 60, 0, 10, 0, 10),
        };
        var graph = ProductGraphEngine.Build(comps);
        if (graph.RepeatedEdgeCount < 1)
            throw new Exception("Dos componentes con la misma firma debían generar una arista de repetición.");
    }
}
