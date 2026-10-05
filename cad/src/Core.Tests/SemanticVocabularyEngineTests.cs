using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Semantics;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del MOTOR DE VOCABULARIO SEMÁNTICO (vocabulario.md, 84ª): categoría de la ontología por
/// vocabulario multi-fuente, confianza combinada (noisy-OR), preferencia por término más largo,
/// sinónimos, normalización sin acentos y diccionario ampliable. Puro y determinista.
/// </summary>
internal static class SemanticVocabularyEngineTests
{
    public static void Run()
    {
        DescripcionYNombreSumanConfianza();
        TerminoMasLargoManda();
        SinonimosMismaCategoria();
        SinTerminoEsUnknown();
        NormalizaAcentos();
        DiccionarioAmpliableSinRecompilar();
        OntologiaPerfilPorCategoria();
        FuentesMaterialYCarpeta();

        Console.WriteLine("Pruebas del vocabulario semántico (vocabulario.md): OK");
    }

    private static InventorComponentInfo Comp(string? display = null, string? description = null,
        string? fileName = null, string? partNumber = null) =>
        new()
        {
            DisplayName = display ?? "",
            Description = description ?? "",
            FileName = fileName ?? "",
            PartNumber = partNumber ?? "",
        };

    private static void FuentesMaterialYCarpeta()
    {
        // F2d parcial (85ª): el DTO ya transporta Material y FullPath — la CARPETA del proyecto
        // clasifica cuando nombre/descripción callan (el nombre de fichero es fuente aparte).
        var porCarpeta = SemanticVocabularyEngine.Classify(new InventorComponentInfo
        {
            FileName = "XZ-7742.ipt",
            FullPath = @"C:\proyectos\10-200 Barandilla lateral\XZ-7742.ipt",
        });
        if (porCarpeta.Category != OntologyCategory.Seguridad)
            throw new Exception("La carpeta 'Barandilla' debía clasificar como Seguridad.");
        if (!porCarpeta.MatchedTerms.Contains("barandilla"))
            throw new Exception("El término disparado debía ser 'barandilla' (desde la carpeta).");

        // La carpeta es señal DÉBIL (0,30): una descripción explícita debe pesar más si discrepan.
        var discrepan = SemanticVocabularyEngine.Classify(new InventorComponentInfo
        {
            Description = "Motor reductor",
            FullPath = @"C:\proyectos\10-200 Barandilla lateral\M1.ipt",
        });
        if (discrepan.Category != OntologyCategory.Funcional)
            throw new Exception("La descripción (0,90) debía mandar sobre la carpeta (0,30).");
    }

    private static void DescripcionYNombreSumanConfianza()
    {
        // Nombre "Cartela" (0,60) + Descripción "Refuerzo lateral" (0,90) → Estructural, noisy-OR ≈ 0,96.
        var tag = SemanticVocabularyEngine.Classify(Comp(display: "Cartela", description: "Refuerzo lateral"));
        if (tag.Category != OntologyCategory.Estructural)
            throw new Exception("Cartela + refuerzo debían clasificar como Estructural.");
        if (tag.Confidence < 0.90)
            throw new Exception($"Dos fuentes concordantes debían elevar la confianza (fue {tag.Confidence}).");
    }

    private static void TerminoMasLargoManda()
    {
        // "Soporte Motor" contiene "motor" (Funcional) y "soporte" (Montaje) y la frase entera → Montaje.
        var tag = SemanticVocabularyEngine.Classify(Comp(display: "Soporte Motor 03"));
        if (tag.Category != OntologyCategory.Montaje)
            throw new Exception("'Soporte Motor' debía ganar Montaje (término más largo) sobre Funcional.");
    }

    private static void SinonimosMismaCategoria()
    {
        foreach (var name in new[] { "Cartela", "Gusset", "Escuadra" })
            if (SemanticVocabularyEngine.Classify(Comp(display: name)).Category != OntologyCategory.Estructural)
                throw new Exception($"'{name}' debía ser sinónimo estructural.");
    }

    private static void SinTerminoEsUnknown()
    {
        var tag = SemanticVocabularyEngine.Classify(Comp(display: "Pieza 12345", fileName: "XZ-9.ipt"));
        if (tag.Category != OntologyCategory.Unknown || tag.Confidence != 0)
            throw new Exception("Sin término de vocabulario la etiqueta debía ser Unknown con confianza 0.");
    }

    private static void NormalizaAcentos()
    {
        var tag = SemanticVocabularyEngine.Classify(Comp(display: "Célula carga frontal"));
        if (tag.Category != OntologyCategory.Instrumentacion)
            throw new Exception("'Célula carga' (con acento) debía normalizarse y clasificar como Instrumentación.");
    }

    private static void DiccionarioAmpliableSinRecompilar()
    {
        var vocab = SemanticVocabulary.FromLines(new[] { "# comentario", "widget;Movimiento" });
        var tag = SemanticVocabularyEngine.Classify(Comp(display: "Widget lateral"), vocab);
        if (tag.Category != OntologyCategory.Movimiento)
            throw new Exception("El término añadido por fichero debía reconocerse (diccionario ampliable).");
        // Y el diccionario por defecto sigue vivo bajo el ampliado.
        if (SemanticVocabularyEngine.Classify(Comp(display: "Cartela"), vocab).Category != OntologyCategory.Estructural)
            throw new Exception("FromLines debía EXTENDER el diccionario por defecto, no reemplazarlo.");
    }

    private static void OntologiaPerfilPorCategoria()
    {
        var funcional = EngineeringOntology.Profile(OntologyCategory.Funcional);
        if (!funcional.CriticalInterface || funcional.DocumentationPriority != OntologyPriority.Alta)
            throw new Exception("La categoría Funcional debía ser interfaz crítica de prioridad Alta.");
        var seguridad = EngineeringOntology.Profile(OntologyCategory.Seguridad);
        if (seguridad.ManufacturingPriority != OntologyPriority.Baja)
            throw new Exception("Seguridad debía tener prioridad de fabricación Baja.");
    }
}
