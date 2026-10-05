using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del <see cref="ComponentClassifier"/> (PENDIENTES.md E3, 84ª): tenía las reglas de tipo de
/// componente sin bloque propio. Cubre cada rama y el ORDEN de prioridad (comercial por ruta manda
/// sobre todo; normalizado por nombre sobre weldment/chapa; etc.). Puro y determinista.
/// </summary>
internal static class ComponentClassifierTests
{
    private static readonly ComponentClassifier Classifier = new();

    public static void Run()
    {
        CadaRamaClasificaSuTipo();
        PrioridadComercialYNormalizado();

        Console.WriteLine("Pruebas del clasificador de componentes (E3): OK");
    }

    private static InventorComponentInfo Comp(
        string fileName = "pieza.ipt", string fullPath = "",
        bool weldment = false, bool assembly = false, bool sheetMetal = false) =>
        new()
        {
            FileName = fileName,
            FullPath = string.IsNullOrEmpty(fullPath) ? $@"C:\proyecto\{fileName}" : fullPath,
            IsWeldment = weldment,
            IsAssembly = assembly,
            IsSheetMetal = sheetMetal,
        };

    private static void Assert(InventorComponentInfo c, ComponentType expected, string msg)
    {
        var actual = Classifier.Classify(c);
        if (actual != expected)
            throw new Exception($"{msg}: esperado {expected}, obtenido {actual}.");
    }

    private static void CadaRamaClasificaSuTipo()
    {
        Assert(Comp(fullPath: @"C:\proyecto\03 Comerciales\valvula.ipt"), ComponentType.Commercial, "ruta comercial");
        Assert(Comp("tornillo M8.ipt"), ComponentType.StandardPart, "tornillo → normalizado");
        Assert(Comp("bastidor.iam", weldment: true), ComponentType.Weldment, "weldment");
        Assert(Comp("conjunto.iam", assembly: true), ComponentType.Assembly, "ensamblaje");
        Assert(Comp("chapa.ipt", sheetMetal: true), ComponentType.SheetMetal, "chapa");
        Assert(Comp("eje motor.ipt"), ComponentType.Shaft, "eje → shaft");
        Assert(Comp("perfil UPN.ipt"), ComponentType.Profile, "perfil → profile");
        Assert(Comp("mecanizada.ipt"), ComponentType.MachinedPart, "por defecto → mecanizada");
    }

    private static void PrioridadComercialYNormalizado()
    {
        // La ruta comercial manda incluso sobre una chapa/weldment.
        Assert(Comp("chapa.ipt", fullPath: @"C:\proyecto\Comercial\chapa.ipt", sheetMetal: true, weldment: true),
            ComponentType.Commercial, "ruta comercial tiene prioridad máxima");
        // El nombre normalizado manda sobre weldment/chapa (va antes en las reglas).
        Assert(Comp("tuerca.ipt", weldment: true, sheetMetal: true),
            ComponentType.StandardPart, "normalizado por nombre antes que weldment/chapa");
    }
}
