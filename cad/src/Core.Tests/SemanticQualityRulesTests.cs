using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de las reglas de QA semántico (pla_sematica.md Fase 7): motor puro, GATED (no
/// cableado en DrawingQualityAnalyzer todavía — ver comentario de la clase).
/// </summary>
internal static class SemanticQualityRulesTests
{
    public static void Run()
    {
        Sin_interfaces_ocultas_no_hay_incidencias();
        Interfaz_funcional_producida_por_el_clasificador_nunca_incumple_la_regla();
        Interfaz_funcional_ocultada_artificialmente_dispara_error();

        Console.WriteLine("Pruebas de reglas de QA semántico (Fase 7): OK");
    }

    private static void Sin_interfaces_ocultas_no_hay_incidencias()
    {
        var dims = new[]
        {
            (new DimensionMetadata("100", DimensionClassification.Manufacturing),
             new DimensionSemanticInfo(DimensionSemanticCategory.Manufacturing, false, false, false, SemanticRole.Machining)),
        };
        if (SemanticQualityRules.Validate(dims).Any())
            throw new Exception("Sin interfaces funcionales ocultas no debía haber incidencias.");
    }

    // Verifica la garantía documentada: el clasificador REAL nunca produce la combinación
    // FunctionalInterface + ShouldBeOmitted=true, así que sobre su salida la regla nunca dispara.
    private static void Interfaz_funcional_producida_por_el_clasificador_nunca_incumple_la_regla()
    {
        var funcional = DimensionSemanticClassifier.Instance.Classify(
            new DimensionMetadata("450", DimensionClassification.Manufacturing, new[] { CreatorTags.Functional }),
            new PlaneContext(PlaneDocumentKind.Part));

        var dims = new[] { (new DimensionMetadata("450", DimensionClassification.Manufacturing), funcional) };
        if (SemanticQualityRules.Validate(dims).Any())
            throw new Exception("El clasificador real nunca debía producir una interfaz funcional oculta.");
    }

    private static void Interfaz_funcional_ocultada_artificialmente_dispara_error()
    {
        // Construida a mano (nunca la produce el clasificador real) para probar la red de
        // seguridad de la regla si algún día cambia el clasificador.
        var oculta = new DimensionSemanticInfo(
            DimensionSemanticCategory.Functional, IsCritical: true, ShouldMigrateToDetail: false,
            ShouldBeOmitted: true, Role: SemanticRole.FunctionalInterface);
        var dims = new[] { (new DimensionMetadata("450", DimensionClassification.Manufacturing), oculta) };

        var issues = SemanticQualityRules.Validate(dims).ToList();
        if (issues.Count != 1 || issues[0].Severity != QualitySeverity.Error ||
            issues[0].Category != SemanticQualityRules.FunctionalHiddenCategory)
            throw new Exception("Una interfaz funcional oculta debía producir un Error de categoría SemanticFunctionalHidden.");
    }
}
