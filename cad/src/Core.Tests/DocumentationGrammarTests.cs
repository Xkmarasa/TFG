using InventorDrawingAutomation.Core.DocumentationGrammar;
using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la GRAMÁTICA DOCUMENTAL (grammar.md, 84ª): la estrategia documental por familia es
/// determinista, compone <see cref="ComponentFunctionEngine"/>, y las familias sin entrada caen a la
/// estrategia por defecto. Puro; no decide nada sobre el plano — describe el patrón.
/// </summary>
internal static class DocumentationGrammarTests
{
    public static void Run()
    {
        EstrategiaPorFamilia();
        MontajeLlevaSeccionYDetalle();
        SeguridadSinDetalleConNotas();
        ComponeConLaFuncionDelComponente();
        FamiliaDesconocidaCaeAlDefault();

        Console.WriteLine("Pruebas de la gramática documental (grammar.md): OK");
    }

    private static void EstrategiaPorFamilia()
    {
        var structural = DocumentationGrammarEngine.For(ComponentFunction.Estructura);
        if (!structural.DimensionPriority.Contains("Exterior") || !structural.Views.Contains("Frontal"))
            throw new Exception("La familia Estructura debía priorizar Exterior y llevar vista Frontal.");
        if (structural.Family != ComponentFunction.Estructura)
            throw new Exception("El patrón debía identificar su familia.");
    }

    private static void MontajeLlevaSeccionYDetalle()
    {
        var mounting = DocumentationGrammarEngine.For(ComponentFunction.InterfazMontaje);
        if (mounting.Sections.Count == 0 || mounting.Details.Count == 0)
            throw new Exception("La familia de montaje debía llevar sección Y detalle.");
        if (!mounting.DimensionPriority.Contains("Centros"))
            throw new Exception("El montaje debía priorizar Centros (agujeros/interfaces).");
    }

    private static void SeguridadSinDetalleConNotas()
    {
        var safety = DocumentationGrammarEngine.For(ComponentFunction.Seguridad);
        if (safety.Details.Count != 0 || safety.DimensionPriority.Count != 0)
            throw new Exception("Seguridad no debía requerir detalle ni acotación intensa.");
        if (safety.Notes.Count == 0)
            throw new Exception("Seguridad debía documentarse con notas/advertencias.");
    }

    private static void ComponeConLaFuncionDelComponente()
    {
        // Un componente con "soporte" en el nombre → InterfazMontaje → estrategia de montaje.
        var component = new InventorComponentInfo
        {
            FileName = "Soporte Motor 3.ipt",
            DisplayName = "Soporte Motor",
            Type = ComponentType.MachinedPart,
        };
        var pattern = DocumentationGrammarEngine.Describe(component);
        if (pattern.Family != ComponentFunction.InterfazMontaje)
            throw new Exception("'Soporte' debía resolverse a la familia de montaje vía ComponentFunctionEngine.");
        if (!pattern.Summary().Contains("Sección"))
            throw new Exception("La estrategia de montaje debía mencionar la sección en su resumen.");
    }

    private static void FamiliaDesconocidaCaeAlDefault()
    {
        var unknown = DocumentationGrammarEngine.For(ComponentFunction.Unknown);
        if (unknown.Views.Count == 0 || !unknown.DimensionPriority.Contains("Exterior"))
            throw new Exception("La familia desconocida debía caer a una estrategia por defecto conservadora.");
    }
}
