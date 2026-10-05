using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.Tests;

internal static class PatternAdvisorTests
{
    public static void Run()
    {
        RunDiscoversThresholdCase();
        RunInsufficientSupportCase();
        RunSingleClassCase();
        RunConstantDriverCase();
    }

    // Referencia sintética con la regla del plan incrustada: "más de 20 agujeros → detalle".
    private static FeatureVector Reference(double holes, double detailViews) =>
        new(new Dictionary<string, double>
        {
            ["circulos_completos"] = holes,
            ["vistas_detalle"] = detailViews,
            ["cotas_total"] = 10 + holes % 7, // ruido: métrica que NO explica el detalle
        });

    private static void RunDiscoversThresholdCase()
    {
        var library = new List<FeatureVector>
        {
            Reference(5, 0), Reference(8, 0), Reference(12, 0), Reference(18, 0),
            Reference(22, 1), Reference(25, 1), Reference(30, 2), Reference(40, 1),
        };

        var patterns = PatternAdvisor.Discover(library);
        var holes = patterns.FirstOrDefault(p =>
            p.Driver == "circulos_completos" && p.Outcome.Contains("detalle") && p.OutcomeWhenAbove);
        if (holes == null)
            throw new Exception("Debía descubrirse el patrón 'círculos por encima de umbral → detalle'.");
        if (holes.Threshold is <= 18 or >= 22)
            throw new Exception($"El umbral debía caer entre 18 y 22, obtuve {holes.Threshold:F1}.");
        if (holes.Confidence < 0.99)
            throw new Exception($"El patrón separa perfectamente: confianza esperada 100 %, obtuve {holes.Confidence:P0}.");
        if (holes.SupportBelow < 3 || holes.SupportAbove < 3)
            throw new Exception($"Soporte insuficiente reportado: {holes.SupportBelow}+{holes.SupportAbove}.");
    }

    // Con menos referencias que 2 × soporte mínimo no se especula: lista vacía.
    private static void RunInsufficientSupportCase()
    {
        var library = new List<FeatureVector> { Reference(5, 0), Reference(25, 1), Reference(30, 1) };
        if (PatternAdvisor.Discover(library).Count != 0)
            throw new Exception("Con 3 referencias no debía descubrirse ningún patrón.");
    }

    // Todas las referencias hacen lo mismo (siempre detalle): no hay clases que separar.
    private static void RunSingleClassCase()
    {
        var library = Enumerable.Range(1, 8).Select(i => Reference(i * 5, 1)).ToList();
        var patterns = PatternAdvisor.Discover(library);
        if (patterns.Any(p => p.Outcome.Contains("detalle")))
            throw new Exception("Sin ambas clases presentes no debía haber patrón de detalle.");
    }

    // Un driver constante no puede separar nada — no debe proponer umbral ni dividir por cero.
    private static void RunConstantDriverCase()
    {
        var library = new List<FeatureVector>();
        for (var i = 0; i < 8; i++)
            library.Add(new FeatureVector(new Dictionary<string, double>
            {
                ["driver_constante"] = 7,
                ["vistas_detalle"] = i < 4 ? 0 : 1,
            }));

        var patterns = PatternAdvisor.Discover(library);
        if (patterns.Any(p => p.Driver == "driver_constante"))
            throw new Exception("Un driver constante no debía generar patrón.");
    }
}
