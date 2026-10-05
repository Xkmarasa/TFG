using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del motor de función de componente (plan_evolucion4.md F2, 77ª): deduce la función por
/// palabra clave del nombre (vocabulario del plan) o por tipo comercial; sin señal → Unknown (no
/// inventa). Puro y determinista.
/// </summary>
internal static class ComponentFunctionEngineTests
{
    private static InventorComponentInfo Comp(string name, ComponentType type = ComponentType.MachinedPart) =>
        new() { DisplayName = name, FileName = name, Type = type };

    public static void Run()
    {
        FuncionPorNombreDelVocabularioDelPlan();
        ComercialPorTipoAunqueElNombreNoDiga();
        SinSenalEsUnknownNoSeInventa();
        FuncionPorGeometriaCuandoElNombreCalla();

        Console.WriteLine("Pruebas del motor de función de componente (plan_evolucion4 F2): OK");
    }

    private static void FuncionPorNombreDelVocabularioDelPlan()
    {
        if (ComponentFunctionEngine.Describe(Comp("Escalera acceso 01")).Function != ComponentFunction.Acceso)
            throw new Exception("'Escalera' debía ser Acceso.");
        if (ComponentFunctionEngine.Describe(Comp("Barandilla lateral")).Function != ComponentFunction.Seguridad)
            throw new Exception("'Barandilla' debía ser Seguridad.");
        if (ComponentFunctionEngine.Describe(Comp("Polipasto 500kg")).Function != ComponentFunction.Elevacion)
            throw new Exception("'Polipasto' debía ser Elevación.");
        if (ComponentFunctionEngine.Describe(Comp("Placa multimount")).Function != ComponentFunction.InterfazMontaje)
            throw new Exception("'Placa' debía ser Interfaz de montaje.");
    }

    private static void ComercialPorTipoAunqueElNombreNoDiga()
    {
        // El tipo comercial manda sobre el nombre (una tuerca no lleva palabra clave de función).
        var tuerca = ComponentFunctionEngine.Describe(Comp("ISO 4032 M8", ComponentType.StandardPart));
        if (tuerca.Function != ComponentFunction.Comercial)
            throw new Exception("Un StandardPart debía ser Comercial por tipo.");
    }

    private static void SinSenalEsUnknownNoSeInventa()
    {
        var desconocido = ComponentFunctionEngine.Describe(Comp("XZ-7742", ComponentType.MachinedPart));
        if (desconocido.Function != ComponentFunction.Unknown)
            throw new Exception("Sin palabra clave ni tipo con señal, la función debía ser Unknown (no inventar).");
    }

    private static void FuncionPorGeometriaCuandoElNombreCalla()
    {
        // F2c (85ª): con el nombre mudo, las caras de MONTAJE reconocidas dan la función; el
        // nombre sigue mandando cuando habla, y agujeros sueltos no bastan para inventar.
        var conMontaje = new FeatureSignal(4, 0, 1, MountingFaceCount: 2, "2 caras de montaje");
        var soloAgujeros = new FeatureSignal(4, 0, 0, MountingFaceCount: 0, "agujeros sueltos");

        if (ComponentFunctionEngine.Describe(Comp("XZ-7742"), conMontaje).Function != ComponentFunction.InterfazMontaje)
            throw new Exception("Nombre mudo + caras de montaje debía ser InterfazMontaje (geometría).");
        if (ComponentFunctionEngine.Describe(Comp("XZ-7742"), soloAgujeros).Function != ComponentFunction.Unknown)
            throw new Exception("Agujeros sin cara de montaje no debían inventar función.");
        if (ComponentFunctionEngine.Describe(Comp("Escalera 2"), conMontaje).Function != ComponentFunction.Acceso)
            throw new Exception("El nombre debía seguir mandando sobre la geometría.");
        if (ComponentFunctionEngine.Describe(Comp("XZ-7742"), null).Function != ComponentFunction.Unknown)
            throw new Exception("Sin señal 3D el comportamiento debía ser el previo (Unknown).");
    }
}
