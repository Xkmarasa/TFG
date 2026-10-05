using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas del consenso multi-experto (plan_evolucion3.md Fase 9, 75ª): agrega el coste de
/// similitud contra varias bibliotecas de delineante y resume el acuerdo. Con un solo experto el
/// consenso es su coste (spread 0); sin experto comparable, consenso vacío.
/// </summary>
internal static class MultiReferenceConsensusTests
{
    private static FeatureVector Vector(params (string Name, double Value)[] metrics) =>
        new(metrics.Select(m => new KeyValuePair<string, double>(m.Name, m.Value)));

    // Vector con las métricas de CONTEXTO que usa FindNearest + una de presentación que puntúa.
    private static FeatureVector Plano(double scale, double leaderMm) =>
        Vector(("vistas_total", 4), ("cotas_total", 10 * scale), ("circulos_completos", 2),
               ("escala_principal", 1.0), ("area_util_cm2", 1000), ("leader_media_mm", leaderMm));

    public static void Run()
    {
        UnSoloExpertoDaSuCosteConSpreadCero();
        VariosExpertosDanMediaYDispersion();
        SinExpertoComparableConsensoVacio();

        Console.WriteLine("Pruebas del consenso multi-experto (Fase 9): OK");
    }

    private static void UnSoloExpertoDaSuCosteConSpreadCero()
    {
        var experto = new ReferenceLibrary(new[] { new ReferenceEntry("A", Plano(1.0, 40)) });
        var generado = Plano(1.0, 60); // mismo contexto, leader distinto → coste > 0

        var c = MultiReferenceConsensus.Evaluate(generado, new[] { experto });
        if (!c.HasConsensus || c.ReferenceCount != 1)
            throw new Exception("Con un experto comparable debía haber consenso de 1 referencia.");
        if (c.Spread != 0 || c.AverageCost != c.BestCost || c.BestCost != c.WorstCost)
            throw new Exception("Con un solo experto, media=mejor=peor y spread 0.");
        if (c.AverageCost <= 0)
            throw new Exception("Leaders distintos debían dar coste positivo.");
    }

    private static void VariosExpertosDanMediaYDispersion()
    {
        // Dos delineantes con estilos de leader distintos: uno cerca del generado, otro lejos.
        var expertoCerca = new ReferenceLibrary(new[] { new ReferenceEntry("cerca", Plano(1.0, 58)) });
        var expertoLejos = new ReferenceLibrary(new[] { new ReferenceEntry("lejos", Plano(1.0, 20)) });
        var generado = Plano(1.0, 60);

        var c = MultiReferenceConsensus.Evaluate(generado, new[] { expertoCerca, expertoLejos });
        if (c.ReferenceCount != 2)
            throw new Exception("Debían puntuar los dos expertos.");
        if (!(c.BestCost < c.WorstCost) || c.Spread <= 0)
            throw new Exception("Con estilos dispares debía haber dispersión (spread > 0).");
        if (!(c.AverageCost > c.BestCost && c.AverageCost < c.WorstCost + 1e-9))
            throw new Exception("La media debía quedar entre el mejor y el peor coste.");
    }

    private static void SinExpertoComparableConsensoVacio()
    {
        // Experto con contexto radicalmente distinto (todo ×40) → fuera del umbral → no puntúa.
        var experto = new ReferenceLibrary(new[]
        {
            new ReferenceEntry("gigante", Vector(("vistas_total", 160), ("cotas_total", 400),
                ("circulos_completos", 80), ("escala_principal", 40), ("area_util_cm2", 40000))),
        });
        var generado = Plano(1.0, 60);

        var c = MultiReferenceConsensus.Evaluate(generado, new[] { experto });
        if (c.HasConsensus || c.ReferenceCount != 0)
            throw new Exception("Sin experto comparable, el consenso debía ser vacío.");
    }
}
