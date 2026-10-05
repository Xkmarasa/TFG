using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>Fases 6-7 del plan de calibración: clasificador de familias + ProfileLearner +
/// FamilyParameterResolver (la aplicación de lo aprendido al generar, --con-calibracion).</summary>
internal static class CalibrationProfilesTests
{
    public static void Run()
    {
        RunFamilyRulesCase();
        RunLearnAdoptsAndKeepsBest();
        RunLearnAccumulatesEvaluations();
        RunProfilesCsvRoundTrip();
        RunProfilesCsvMalformedThrows();
        RunReferenceChangeResetsBar();
        RunResolverAppliesLearnedOverBaseline();
        RunResolverFallsBackToBaseline();
    }

    // 54ª: los costes solo son comparables DENTRO de la misma referencia. Un cambio de
    // referencia adopta aunque el coste sea numéricamente peor (escala distinta); con la misma
    // referencia, mantener-o-mejorar sigue mandando. El CSV histórico de 5 columnas se lee como
    // referencia vacía.
    private static void RunReferenceChangeResetsBar()
    {
        var learner = new ProfileLearner();
        learner.Learn(PartFamily.Chapa, Params(("a", 1)), cost: 27.4, evaluations: 18, "2026-07-15", "referencia-vieja");

        if (!learner.Learn(PartFamily.Chapa, Params(("a", 2)), cost: 127.2, evaluations: 12, "2026-07-20", "biblioteca.csv"))
            throw new Exception("Un cambio de referencia debía ADOPTAR aunque el coste numérico fuera mayor.");
        var profile = learner.GetOrNull(PartFamily.Chapa)!;
        if (profile.BestCost != 127.2 || profile.Reference != "biblioteca.csv" || profile.Evaluations != 30)
            throw new Exception($"La adopción por referencia nueva debía reiniciar el listón y acumular evaluaciones ({profile.BestCost}, '{profile.Reference}', {profile.Evaluations}).");

        if (learner.Learn(PartFamily.Chapa, Params(("a", 3)), cost: 150.0, evaluations: 6, "2026-07-20", "biblioteca.csv"))
            throw new Exception("Con la MISMA referencia, un coste peor no debía adoptarse.");

        var parsed = ProfileLearner.ParseCsv(learner.ToCsv());
        if (parsed.GetOrNull(PartFamily.Chapa)!.Reference != "biblioteca.csv")
            throw new Exception("El round-trip debía conservar la referencia.");

        var legacy = ProfileLearner.ParseCsv("Chapa;1.5;3;2026-07-15;a=1\n");
        if (legacy.GetOrNull(PartFamily.Chapa)!.Reference != "")
            throw new Exception("Una línea histórica de 5 columnas debía leerse con referencia vacía.");
    }

    private static ParameterSet Params(params (string Name, double Value)[] values) =>
        new(values.Select(v => new KeyValuePair<string, double>(v.Name, v.Value)));

    private static void RunFamilyRulesCase()
    {
        var cases = new (PartFacts Facts, PartFamily Expected)[]
        {
            (new PartFacts(IsAssembly: true, IsWeldment: true, IsSheetMetal: false, 1000, 500, 500), PartFamily.Estructura),
            (new PartFacts(IsAssembly: true, IsWeldment: false, IsSheetMetal: false, 1000, 500, 500), PartFamily.Conjunto),
            (new PartFacts(false, false, IsSheetMetal: true, 300, 200, 2), PartFamily.Chapa),
            // Esbelta con sección compacta: 800×50×40 → eje.
            (new PartFacts(false, false, false, 800, 50, 40), PartFamily.Eje),
            // Plana casi cuadrada con patrón de agujeros → brida.
            (new PartFacts(false, false, false, 200, 180, 10, CircularFeatures: 6), PartFamily.Brida),
            // Plana sin agujeros suficientes → placa.
            (new PartFacts(false, false, false, 400, 200, 10), PartFamily.Placa),
            // Prismática sin rasgo dominante → soporte.
            (new PartFacts(false, false, false, 120, 80, 60), PartFamily.Soporte),
            (new PartFacts(false, false, false, 0, 0, 0), PartFamily.Desconocida),
        };

        foreach (var (facts, expected) in cases)
        {
            var (family, reason) = PartFamilyClassifier.ClassifyWithReason(facts);
            if (family != expected)
                throw new Exception($"Esperaba {expected} y obtuve {family} ({reason}) para {facts}.");
            if (string.IsNullOrWhiteSpace(reason))
                throw new Exception($"La clasificación de {expected} debía llevar razón.");
        }
    }

    // Mantener-o-mejorar: un coste peor no sustituye la calibración vigente.
    private static void RunLearnAdoptsAndKeepsBest()
    {
        var learner = new ProfileLearner();

        if (!learner.Learn(PartFamily.Chapa, Params(("a", 1)), cost: 8.0, evaluations: 10, "2026-07-15"))
            throw new Exception("La primera calibración de una familia debía adoptarse.");
        if (learner.Learn(PartFamily.Chapa, Params(("a", 2)), cost: 9.5, evaluations: 5, "2026-07-15"))
            throw new Exception("Un coste peor (9,5 > 8) no debía sustituir la calibración.");
        if (learner.GetOrNull(PartFamily.Chapa)!.Parameters["a"] != 1)
            throw new Exception("Los parámetros vigentes debían seguir siendo los del mejor coste.");
        if (!learner.Learn(PartFamily.Chapa, Params(("a", 3)), cost: 6.0, evaluations: 4, "2026-07-15"))
            throw new Exception("Un coste mejor (6 < 8) debía adoptarse.");
        if (learner.GetOrNull(PartFamily.Chapa)!.BestCost != 6.0)
            throw new Exception("El coste registrado debía ser el nuevo mejor (6).");
        if (learner.GetOrNull(PartFamily.Eje) != null)
            throw new Exception("Una familia sin calibrar debía devolver null.");
    }

    // Las evaluaciones se acumulan SIEMPRE (también en intentos rechazados): miden la búsqueda
    // invertida en la familia, no solo la que tuvo éxito.
    private static void RunLearnAccumulatesEvaluations()
    {
        var learner = new ProfileLearner();
        learner.Learn(PartFamily.Eje, Params(("a", 1)), 5.0, 10, "2026-07-15");
        learner.Learn(PartFamily.Eje, Params(("a", 2)), 7.0, 6, "2026-07-15");  // rechazado
        learner.Learn(PartFamily.Eje, Params(("a", 3)), 4.0, 4, "2026-07-15");  // adoptado

        if (learner.GetOrNull(PartFamily.Eje)!.Evaluations != 20)
            throw new Exception($"Esperaba 20 evaluaciones acumuladas, obtuve {learner.GetOrNull(PartFamily.Eje)!.Evaluations}.");
    }

    private static void RunProfilesCsvRoundTrip()
    {
        var learner = new ProfileLearner();
        learner.Learn(PartFamily.Chapa, Params(("layout.pro_leader_high_cost", 700), ("layout.enable_comfort_depth", 1)), 3.25, 12, "2026-07-15");
        learner.Learn(PartFamily.Estructura, Params(("layout.pro_order_inversion_cost", 1500)), 1.5, 8, "2026-07-15");

        var parsed = ProfileLearner.ParseCsv(learner.ToCsv());
        var chapa = parsed.GetOrNull(PartFamily.Chapa)
            ?? throw new Exception("El round-trip perdió la familia Chapa.");
        if (chapa.BestCost != 3.25 || chapa.Evaluations != 12)
            throw new Exception($"Chapa esperaba (3,25, 12) y obtuve ({chapa.BestCost}, {chapa.Evaluations}).");
        if (chapa.Parameters["layout.pro_leader_high_cost"] != 700)
            throw new Exception("El round-trip perdió un parámetro de la calibración de Chapa.");
        if (parsed.GetOrNull(PartFamily.Estructura)!.Parameters["layout.pro_order_inversion_cost"] != 1500)
            throw new Exception("El round-trip perdió la calibración de Estructura.");
    }

    // La familia calibrada usa su mejor conjunto FUSIONADO sobre los vigentes: un perfil parcial
    // completa lo que no calibra con el baseline, nunca con lo que dejó la familia anterior.
    private static void RunResolverAppliesLearnedOverBaseline()
    {
        var learner = new ProfileLearner();
        learner.Learn(PartFamily.Chapa, Params(("a", 5)), cost: 2.0, evaluations: 6, "2026-07-20");

        var resolver = new FamilyParameterResolver(learner, Params(("a", 1), ("b", 2)));
        var resolved = resolver.Resolve(PartFamily.Chapa);

        if (!resolved.IsCalibrated)
            throw new Exception("Chapa estaba calibrada y el resolutor la trató como no calibrada.");
        if (resolved.Parameters["a"] != 5)
            throw new Exception($"El parámetro calibrado debía ganar (a=5), obtuve a={resolved.Parameters["a"]}.");
        if (resolved.Parameters["b"] != 2)
            throw new Exception($"El parámetro no calibrado debía conservar el vigente (b=2), obtuve b={resolved.Parameters["b"]}.");
        if (!resolved.Reason.Contains("Chapa") || !resolved.Reason.Contains("2026-07-20"))
            throw new Exception($"La razón debía identificar la familia y su calibración: '{resolved.Reason}'.");
    }

    // Una familia sin calibrar vuelve EXACTAMENTE a los vigentes capturados al arrancar.
    private static void RunResolverFallsBackToBaseline()
    {
        var learner = new ProfileLearner();
        learner.Learn(PartFamily.Chapa, Params(("a", 5), ("b", 9)), cost: 2.0, evaluations: 6, "2026-07-20");

        var baseline = Params(("a", 1), ("b", 2));
        var resolver = new FamilyParameterResolver(learner, baseline);
        var resolved = resolver.Resolve(PartFamily.Eje);

        if (resolved.IsCalibrated)
            throw new Exception("Eje no estaba calibrado y el resolutor lo trató como calibrado.");
        if (resolved.Parameters["a"] != 1 || resolved.Parameters["b"] != 2)
            throw new Exception("La familia sin calibrar debía recibir los parámetros vigentes intactos.");
        if (resolver.Baseline.CanonicalKey() != baseline.CanonicalKey())
            throw new Exception("El baseline expuesto para la restauración final debía ser el capturado.");
        if (!resolved.Reason.Contains("sin calibración"))
            throw new Exception($"La razón debía decir que la familia va sin calibración: '{resolved.Reason}'.");
    }

    private static void RunProfilesCsvMalformedThrows()
    {
        try
        {
            ProfileLearner.ParseCsv("Familia;Coste;Evaluaciones;Actualizado;Parametros\nChapa;caro;3;hoy;a=1\n");
            throw new Exception("Un coste no numérico debía lanzar FormatException.");
        }
        catch (FormatException) { /* esperado */ }

        try
        {
            ProfileLearner.ParseCsv("Chapa;1.5;3;hoy;sin_igual\n");
            throw new Exception("Un parámetro sin '=' debía lanzar FormatException.");
        }
        catch (FormatException) { /* esperado */ }
    }
}
