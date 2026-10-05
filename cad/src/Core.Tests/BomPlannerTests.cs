using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del motor de BOM (plan_evolucion4.md F8, 76ª): clasifica fabricación vs comercial por
/// tipo y ORDENA fabricación primero (por referencia) y comerciales agrupados al final. Puro y
/// determinista.
/// </summary>
internal static class BomPlannerTests
{
    private static InventorComponentInfo Comp(int reference, ComponentType type, string item, int qty = 1) =>
        new() { ReferenceNumber = reference, Type = type, PartNumber = item, Quantity = qty, Material = "S275" };

    public static void Run()
    {
        ClasificaYAgrupaComerciales();
        OrdenDeterminista();
        RecuentosCorrectos();

        Console.WriteLine("Pruebas del motor de BOM (plan_evolucion4 F8): OK");
    }

    private static void ClasificaYAgrupaComerciales()
    {
        var comps = new[]
        {
            Comp(1, ComponentType.MachinedPart, "PZA-01"),
            Comp(2, ComponentType.Commercial, "TORNILLO-M8"),
            Comp(3, ComponentType.SheetMetal, "CHAPA-01"),
            Comp(4, ComponentType.StandardPart, "TUERCA-M8"),
        };

        var plan = BomPlanner.Plan(comps);

        // Las dos primeras líneas deben ser de fabricación; las dos últimas comerciales/normalizadas.
        if (plan.Lines[0].Category != BomCategory.Fabricated || plan.Lines[1].Category != BomCategory.Fabricated)
            throw new Exception("Las cotas de fabricación debían ir primero.");
        if (plan.Lines[2].Category != BomCategory.Commercial || plan.Lines[3].Category != BomCategory.Commercial)
            throw new Exception("Los comerciales/normalizados debían agruparse al final.");
    }

    private static void OrdenDeterminista()
    {
        // Entrada desordenada por referencia; la fabricación debe salir por referencia ascendente.
        var comps = new[]
        {
            Comp(3, ComponentType.MachinedPart, "C"),
            Comp(1, ComponentType.MachinedPart, "A"),
            Comp(2, ComponentType.Weldment, "B"),
        };
        var plan = BomPlanner.Plan(comps);
        if (plan.Lines[0].Reference != 1 || plan.Lines[1].Reference != 2 || plan.Lines[2].Reference != 3)
            throw new Exception("La fabricación debía ordenarse por número de referencia.");
    }

    private static void RecuentosCorrectos()
    {
        var comps = new[]
        {
            Comp(1, ComponentType.MachinedPart, "A"),
            Comp(2, ComponentType.Commercial, "B", qty: 4),
            Comp(3, ComponentType.Profile, "C"),
        };
        var plan = BomPlanner.Plan(comps);
        if (plan.FabricatedCount != 2 || plan.CommercialCount != 1)
            throw new Exception($"Recuentos mal: {plan.Summary()}.");
        // La cantidad se conserva.
        if (plan.Lines.Single(l => l.Item == "B").Quantity != 4)
            throw new Exception("La cantidad del comercial debía conservarse.");
    }
}
