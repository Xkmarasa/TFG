using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Rules;
using InventorDrawingAutomation.Core.Validation;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del Validation Framework v2 (plan_preubas.md §8): los bancos de dominio puro corren
/// sobre motores existentes, distinguen Pass/Fail/Skip, y el agregador une sus informes. Es la
/// prueba de que los bancos de prueba (los casos semilla) están en verde.
/// </summary>
internal static class ValidationFrameworkTests
{
    public static void Run()
    {
        SeedBanksEnVerde();
        SemanticDetectaFallo();
        DecisionMarcaSkipLoDelLayout();
        SkipNoCuentaComoFalloNiEnAccuracy();
        RegressionAdapterMapeaVeredictos();
        AgregadorUneBancos();
        ProfessionalAdapterEmparejaPorNombreYSimilitud();
        ProfessionalAdapterMarcaSkipSinReferencia();
        ProfessionalAdapterFallaPorEncimaDelUmbral();
        LayoutBancoCorreSobreVectoresReales();

        Console.WriteLine("Pruebas del Validation Framework (v2, bancos por capa): OK");
    }

    // El contenido semilla de TODOS los bancos de dominio puro debe pasar en cada build.
    private static void SeedBanksEnVerde()
    {
        var report = ValidationFramework.RunPureDomain(SeedValidationBanks.All);
        if (!report.Passed)
            throw new Exception($"Los bancos semilla debían pasar. {report.ToText()}");
        if (report.TotalFail != 0)
            throw new Exception("Ningún banco semilla debía tener un Fail.");
        if (report.Banks.Count != 4)
            throw new Exception("Debían correr los 4 bancos de dominio puro (Semantic/Planning/Decision/Layout).");
    }

    private static void SemanticDetectaFallo()
    {
        var bad = new[] { new SemanticCase(ComponentType.Weldment, ManufacturingMethod.Turning) };
        var report = new SemanticValidationBank().Run(bad);
        if (report.Passed)
            throw new Exception("Un método de fabricación equivocado debía producir Fail.");
        if (report.FailCount != 1)
            throw new Exception("Debía haber exactamente un Fail.");
    }

    private static void DecisionMarcaSkipLoDelLayout()
    {
        var report = new DecisionValidationBank().Run(SeedValidationBanks.Decision);
        if (report.SkipCount == 0)
            throw new Exception("La decisión 'Crear detalle' (aún del Layout) debía marcarse Skip.");
        if (!report.Passed)
            throw new Exception("Los Skip no deben tumbar el banco.");
    }

    private static void SkipNoCuentaComoFalloNiEnAccuracy()
    {
        // Un banco con solo un Pass y un Skip → accuracy 1,0 (el Skip no está en el denominador).
        var findings = new[]
        {
            new ValidationFinding("X", "c", "p", "e", "a", ValidationOutcome.Pass, ""),
            new ValidationFinding("X", "c", "q", "e", "a", ValidationOutcome.Skip, ""),
        };
        var report = new ValidationBankReport("X", findings);
        if (!report.Passed || report.Accuracy != 1.0)
            throw new Exception("Un Skip no debe penalizar accuracy ni tumbar el banco.");
    }

    private static void RegressionAdapterMapeaVeredictos()
    {
        var results = new[]
        {
            new BaselineDrawingResult("P010", BaselineVerdict.Igual, 90, 90, 0, 0, 2, 2),
            new BaselineDrawingResult("P011", BaselineVerdict.Regresion, 90, 80, 0, 1, 2, 2),
        };
        var comparison = new BaselineComparison(results, new[] { "P099" }, Array.Empty<string>());
        var report = new RegressionValidationBank().From(comparison);

        // P010 igual → Pass; P011 regresión → Fail; P099 ausente → Fail.
        if (report.PassCount != 1 || report.FailCount != 2)
            throw new Exception($"Adapter de regresión mal mapeado: {report.Summary()}");
        if (report.Passed)
            throw new Exception("Con una regresión y un ausente, el banco no puede pasar.");
    }

    // ── Cableado del Banco 5 a la biblioteca del delineante (67ª) ──────────────

    private static Core.Calibration.FeatureVector Vector(params (string Name, double Value)[] metrics) =>
        new(metrics.Select(m => new KeyValuePair<string, double>(m.Name, m.Value)));

    // Métricas de CONTEXTO (las que deciden el emparejamiento) + una de presentación con peso.
    private static Core.Calibration.FeatureVector ContextVector(double scale, double overlaps) =>
        Vector(("vistas_total", 4 * scale), ("cotas_total", 10 * scale), ("circulos_completos", 2 * scale),
               ("escala_principal", 1.0), ("area_util_cm2", 1000 * scale), ("solapes_texto", overlaps));

    private static void ProfessionalAdapterEmparejaPorNombreYSimilitud()
    {
        var library = new Core.Calibration.ReferenceLibrary(new[]
        {
            new Core.Calibration.ReferenceEntry("REF-IGUAL", ContextVector(1.05, 0)),
            new Core.Calibration.ReferenceEntry("GEN-NOMBRE.idw", ContextVector(1.0, 0)),
        });
        var generated = new (string, Core.Calibration.FeatureVector)[]
        {
            ("GEN-NOMBRE.idw", ContextVector(1.0, 0)),       // debe casar por NOMBRE
            ("GEN-PARECIDO.idw", ContextVector(1.05, 0)),    // debe casar por similitud → REF-IGUAL
        };

        var report = ProfessionalReferenceLibraryAdapter.BuildReport(library, generated, maxCost: 10.0);
        if (!report.Passed || report.PassCount != 2)
            throw new Exception($"Dos planos con referencia casi idéntica debían pasar: {report.Summary()}");
        if (!report.Findings[0].Case.Contains("(nombre)"))
            throw new Exception("El emparejamiento por nombre exacto debía tener prioridad y anotarse.");
        if (!report.Findings[1].Case.Contains("REF-IGUAL"))
            throw new Exception("El plano sin nombre coincidente debía emparejarse con la referencia más cercana.");
    }

    private static void ProfessionalAdapterMarcaSkipSinReferencia()
    {
        var library = new Core.Calibration.ReferenceLibrary(new[]
        {
            new Core.Calibration.ReferenceEntry("REF-PEQUENA", ContextVector(1.0, 0)),
        });
        // Contexto radicalmente distinto (todo ×30) → distancia >> 0,75 → Skip, nunca Fail.
        var generated = new (string, Core.Calibration.FeatureVector)[]
        {
            ("GEN-GIGANTE.idw", ContextVector(30.0, 0)),
        };

        var report = ProfessionalReferenceLibraryAdapter.BuildReport(library, generated, maxCost: 10.0);
        if (report.SkipCount != 1 || report.FailCount != 0)
            throw new Exception($"Un plano sin referencia razonable debía quedar Skip: {report.Summary()}");
        if (!report.Passed)
            throw new Exception("Los Skip del adaptador no deben tumbar el banco.");
    }

    private static void ProfessionalAdapterFallaPorEncimaDelUmbral()
    {
        var library = new Core.Calibration.ReferenceLibrary(new[]
        {
            new Core.Calibration.ReferenceEntry("REF-LIMPIA", ContextVector(1.0, overlaps: 0)),
        });
        // Mismo contexto (se empareja) pero 4 solapes de texto: coste 4×5 = 20 > umbral 10 → Fail.
        var generated = new (string, Core.Calibration.FeatureVector)[]
        {
            ("GEN-SUCIO.idw", ContextVector(1.0, overlaps: 4)),
        };

        var report = ProfessionalReferenceLibraryAdapter.BuildReport(library, generated, maxCost: 10.0);
        if (report.FailCount != 1 || report.Passed)
            throw new Exception($"Un coste por encima del umbral debía producir Fail: {report.Summary()}");
    }

    private static void LayoutBancoCorreSobreVectoresReales()
    {
        var vectors = new (string, Core.Calibration.FeatureVector)[]
        {
            ("plano_aceptable.idw", Vector(("solapes_texto", 3))),   // = peor caso aceptado
            ("plano_regresivo.idw", Vector(("solapes_texto", 4))),   // por encima → Fail
            ("plano_sin_dato.idw", Vector(("leader_media_mm", 40))), // sin la métrica → Skip
        };

        var report = new LayoutValidationBank()
            .RunOnVectors(vectors, LayoutThresholds.AcceptedReference);
        if (report.PassCount != 1 || report.FailCount != 1 || report.SkipCount != 1)
            throw new Exception($"Umbrales del estado aceptado mal aplicados sobre vectores: {report.Summary()}");
    }

    private static void AgregadorUneBancos()
    {
        var report = ValidationFramework.RunPureDomain(SeedValidationBanks.All);
        var withRegression = report.With(new RegressionValidationBank().From(
            new BaselineComparison(Array.Empty<BaselineDrawingResult>(), Array.Empty<string>(), Array.Empty<string>())));

        if (withRegression.Banks.Count != report.Banks.Count + 1)
            throw new Exception("With() debía añadir el banco de regresión al informe global.");
        if (!withRegression.Passed)
            throw new Exception("Con banco de regresión vacío (sin regresiones) el global debía seguir en verde.");
    }
}
