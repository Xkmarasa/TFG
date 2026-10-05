using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de la búsqueda POR FAMILIA (ampliación nº6 del plan de calibración, 68ª): cada
/// familia encuentra SU óptimo (no el compromiso global), las generaciones se memoizan entre
/// búsquedas, y una familia que desaparece en un punto no rompe ni se adopta.
/// </summary>
internal static class FamilyParameterSearchTests
{
    private static readonly ParameterDefinition[] Defs =
    {
        new("x", Min: 0, Max: 10, InitialStep: 2, IsInteger: true),
    };

    private static ParameterSet Point(double x) =>
        new(new[] { new KeyValuePair<string, double>("x", x) });

    public static void Run()
    {
        CadaFamiliaEncuentraSuOptimoPropio();
        LasGeneracionesSeMemoizanEntreFamilias();
        FamiliaAusenteEnUnPuntoNoRompeNiSeAdopta();

        Console.WriteLine("Pruebas de búsqueda por familia (ampliación nº6): OK");
    }

    // El caso que motivó la ampliación (54ª): el óptimo de una familia daña a la otra. Con la
    // búsqueda separada, cada una debe llegar a SU mínimo — no al compromiso intermedio.
    private static void CadaFamiliaEncuentraSuOptimoPropio()
    {
        IReadOnlyDictionary<PartFamily, double> Measure(ParameterSet p) =>
            new Dictionary<PartFamily, double>
            {
                [PartFamily.Placa] = Math.Abs(p["x"] - 2),  // óptimo de Placa: x = 2
                [PartFamily.Chapa] = Math.Abs(p["x"] - 8),  // óptimo de Chapa: x = 8
            };

        var outcome = FamilyParameterSearch.Optimize(
            OptimizationAlgorithm.CoordinateDescent, Defs, Point(5), Measure);

        if (outcome.Families.Count != 2)
            throw new Exception($"Debían optimizarse las 2 familias del punto inicial (hay {outcome.Families.Count}).");

        var placa = outcome.Families.Single(r => r.Family == PartFamily.Placa);
        var chapa = outcome.Families.Single(r => r.Family == PartFamily.Chapa);
        if (placa.BestParameters["x"] != 2 || placa.BestCost != 0)
            throw new Exception($"Placa debía llegar a su óptimo x=2 (llegó a x={placa.BestParameters["x"]}, coste {placa.BestCost}).");
        if (chapa.BestParameters["x"] != 8 || chapa.BestCost != 0)
            throw new Exception($"Chapa debía llegar a su óptimo x=8 (llegó a x={chapa.BestParameters["x"]}, coste {chapa.BestCost}).");
    }

    // Una generación produce los costes de TODAS las familias: los puntos que dos búsquedas
    // pisan en común (el inicial, como mínimo) deben generarse UNA sola vez.
    private static void LasGeneracionesSeMemoizanEntreFamilias()
    {
        var measured = new HashSet<string>(StringComparer.Ordinal);
        var calls = 0;

        IReadOnlyDictionary<PartFamily, double> Measure(ParameterSet p)
        {
            calls++;
            if (!measured.Add(p.CanonicalKey()))
                throw new Exception($"El punto {p} se generó DOS veces — la memoización no funciona.");
            return new Dictionary<PartFamily, double>
            {
                [PartFamily.Placa] = Math.Abs(p["x"] - 2),
                [PartFamily.Chapa] = Math.Abs(p["x"] - 8),
            };
        }

        var outcome = FamilyParameterSearch.Optimize(
            OptimizationAlgorithm.CoordinateDescent, Defs, Point(5), Measure);

        if (outcome.Generations != calls)
            throw new Exception($"Generations ({outcome.Generations}) debía coincidir con las mediciones reales ({calls}).");
        var totalEvaluations = outcome.Families.Sum(r => r.Evaluations);
        if (outcome.Generations >= totalEvaluations)
            throw new Exception($"Con el punto inicial compartido, las generaciones ({outcome.Generations}) " +
                                $"debían ser menos que las evaluaciones totales ({totalEvaluations}).");
    }

    // Si una familia deja de puntuar en un punto explorado (sus planos ya no casan con
    // referencia), ese punto vale coste máximo: la búsqueda se aleja y NUNCA lo adopta.
    private static void FamiliaAusenteEnUnPuntoNoRompeNiSeAdopta()
    {
        IReadOnlyDictionary<PartFamily, double> Measure(ParameterSet p)
        {
            var costs = new Dictionary<PartFamily, double> { [PartFamily.Placa] = Math.Abs(p["x"] - 2) };
            if (p["x"] <= 6) costs[PartFamily.Chapa] = Math.Abs(p["x"] - 6); // Chapa desaparece con x > 6
            return costs;
        }

        var outcome = FamilyParameterSearch.Optimize(
            OptimizationAlgorithm.CoordinateDescent, Defs, Point(5), Measure);

        var chapa = outcome.Families.Single(r => r.Family == PartFamily.Chapa);
        if (chapa.BestParameters["x"] != 6 || chapa.BestCost != 0)
            throw new Exception($"Chapa debía converger a x=6 sin pisar la zona donde desaparece " +
                                $"(llegó a x={chapa.BestParameters["x"]}, coste {chapa.BestCost}).");
        if (double.IsPositiveInfinity(chapa.BestCost) || chapa.BestCost == double.MaxValue)
            throw new Exception("El punto donde la familia desaparece nunca puede ser el adoptado.");
    }
}
