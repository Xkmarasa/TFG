using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>
/// Pruebas de las reglas PROFESIONALES de acotación (plan "Reglas profesionales" v1.0):
/// jerarquía invertida, familias mezcladas, estilo de líneas, vistas desalineadas, colocación
/// de detalles, tolerancias y el tope de hallazgos por categoría.
/// </summary>
internal static class ProfessionalRulesTests
{
    public static void Run()
    {
        Jerarquia_invertida_detectada_y_correcta();
        Familias_mezcladas_en_fila();
        Estilo_de_lineas_auxiliares();
        Vistas_desalineadas();
        Detalle_mal_colocado();
        Tolerancias_dispersas_y_mezcladas();
        Tope_de_hallazgos_por_categoria();

        Console.WriteLine("Pruebas de reglas profesionales (plan PRO): OK");
    }

    private static ProDimensionInfo Linear(
        string label, double a1x, double a1y, double a2x, double a2y, double lineX, double lineY,
        LayoutBox? box = null, bool tolerance = false)
    {
        var dx = Math.Abs(a2x - a1x);
        var dy = Math.Abs(a2y - a1y);
        var horizontal = dx >= dy;
        var (dirX, dirY) = horizontal ? (1.0, 0.0) : (0.0, 1.0);
        return new ProDimensionInfo(label, box,
            new LinearShape(a1x, a1y, a2x, a2y, dirX, dirY, lineX, lineY),
            horizontal ? ProFamily.LinealHorizontal : ProFamily.LinealVertical, tolerance);
    }

    // PRO-01/02: la menor por fuera de la mayor (mismo lado, tramos solapados) se denuncia;
    // el orden correcto no.
    private static void Jerarquia_invertida_detectada_y_correcta()
    {
        var invertida = ProfessionalDimensionAnalyzer.FindInvertedHierarchy(new[]
        {
            Linear("40", 2, 10, 6, 10, 4, 12.0),  // tramo 4 (menor) a profundidad 2 — por FUERA
            Linear("80", 1, 10, 9, 10, 5, 11.0),  // tramo 8 (mayor) a profundidad 1
        });
        if (invertida.Count != 1 || invertida[0].Category != QualityProfessionalRules.JerarquiaInvertida)
            throw new Exception($"Debía detectarse 1 inversión de jerarquía, hay {invertida.Count}.");

        var correcta = ProfessionalDimensionAnalyzer.FindInvertedHierarchy(new[]
        {
            Linear("40", 2, 10, 6, 10, 4, 11.0),
            Linear("80", 1, 10, 9, 10, 5, 12.0),
        });
        if (correcta.Count != 0)
            throw new Exception("Con la jerarquía correcta no debía haber hallazgos.");
    }

    // PRO-03/04: una fila con una lineal y un radio mezclados se denuncia.
    private static void Familias_mezcladas_en_fila()
    {
        var dims = new[]
        {
            Linear("100", 0, 0, 4, 0, 2, 4, new LayoutBox(1, 3, 4.7, 5.3)),
            new ProDimensionInfo("R5", new LayoutBox(10, 12, 4.8, 5.4),
                new LeaderShape(9, 2, 11, 5.1), ProFamily.Radial, false),
        };

        var findings = ProfessionalDimensionAnalyzer.FindMixedFamilies(dims, toleranceCm: 0.5);
        if (findings.Count == 0 || findings[0].Category != QualityProfessionalRules.AgrupacionFamilias)
            throw new Exception("La fila lineal+radial debía denunciarse como familias mezcladas.");

        var separadas = ProfessionalDimensionAnalyzer.FindMixedFamilies(new[]
        {
            dims[0],
            dims[1] with { TextBox = new LayoutBox(10, 12, 14.8, 15.4) }, // otra fila y otra columna
        }, toleranceCm: 0.5);
        if (separadas.Count != 0)
            throw new Exception("Familias en filas/columnas distintas no debían denunciarse.");
    }

    // PRO-05/07: auxiliares kilométricas y cruces entre auxiliares de cotas distintas.
    private static void Estilo_de_lineas_auxiliares()
    {
        var larga = ProfessionalDimensionAnalyzer.FindLineStyleIssues(new[]
        {
            Linear("50", 2, 0, 6, 0, 4, 12.0), // auxiliares de 12 cm (> 10)
        });
        if (larga.Count != 2 || larga.Any(f => f.Category != QualityProfessionalRules.EstiloLineas))
            throw new Exception($"Las 2 auxiliares de 12 cm debían denunciarse; hay {larga.Count}.");

        var cruces = ProfessionalDimensionAnalyzer.FindLineStyleIssues(new[]
        {
            Linear("A", 0, 0, 4, 0, 2, 5.0),  // aux verticales en x=0 y x=4 (y 0→5)
            Linear("B", 1, 2, 1, 4, 6, 3.0),  // aux horizontales en y=2 e y=4 (x 1→6)
        });
        if (!cruces.Any(f => f.Message.Contains("se cruzan")))
            throw new Exception("Las auxiliares que se cruzan debían denunciarse (PRO-07).");
    }

    // PRO-09: misma fila visual con centros a 4 mm → desalineadas; alineadas exactas → nada.
    private static void Vistas_desalineadas()
    {
        var desalineadas = ProfessionalViewAnalyzer.FindMisalignedViews(new[]
        {
            ("Frontal", new LayoutBox(0, 10, 0, 10)),
            ("Lateral", new LayoutBox(12, 22, 0.4, 10.4)),
        });
        if (desalineadas.Count != 1)
            throw new Exception($"4 mm de desalineación debían denunciarse; hay {desalineadas.Count}.");

        var alineadas = ProfessionalViewAnalyzer.FindMisalignedViews(new[]
        {
            ("Frontal", new LayoutBox(0, 10, 0, 10)),
            ("Lateral", new LayoutBox(12, 22, 0, 10)),
        });
        if (alineadas.Count != 0)
            throw new Exception("Vistas perfectamente alineadas no debían denunciarse.");
    }

    // PRO-11: detalle pisando una vista y pisando la tabla.
    private static void Detalle_mal_colocado()
    {
        var findings = ProfessionalDetailAnalyzer.FindPlacementIssues(
            details: new[] { ("DETALLE A", new LayoutBox(8, 14, 8, 14)) },
            otherViews: new[] { ("Frontal", new LayoutBox(0, 10, 0, 10)) },
            tableBox: new LayoutBox(12, 30, 12, 16));

        if (findings.Count != 2)
            throw new Exception($"El detalle pisa vista Y tabla: se esperaban 2 hallazgos, hay {findings.Count}.");

        var limpio = ProfessionalDetailAnalyzer.FindPlacementIssues(
            details: new[] { ("DETALLE A", new LayoutBox(20, 26, 0, 6)) },
            otherViews: new[] { ("Frontal", new LayoutBox(0, 10, 0, 10)) },
            tableBox: new LayoutBox(12, 30, 12, 16));
        if (limpio.Count != 0)
            throw new Exception("Un detalle bien colocado no debía denunciarse.");
    }

    // PRO-14/16: toleradas dispersas por la hoja; tolerada mezclada en fila con no toleradas.
    private static void Tolerancias_dispersas_y_mezcladas()
    {
        var dispersas = ProfessionalToleranceAnalyzer.FindToleranceGrouping(new[]
        {
            Linear("20±0,1", 0, 0, 2, 0, 1, 1, new LayoutBox(0, 2, 0.7, 1.3), tolerance: true),
            Linear("30±0,1", 0, 0, 2, 0, 1, 1, new LayoutBox(28, 30, 18.7, 19.3), tolerance: true),
        }, rowToleranceCm: 0.5);
        if (!dispersas.Any(f => f.Message.Contains("dispersas")))
            throw new Exception("Dos toleradas a >15 cm sin compañía debían denunciarse como dispersas.");

        var mezcladas = ProfessionalToleranceAnalyzer.FindToleranceGrouping(new[]
        {
            Linear("20±0,1", 0, 0, 2, 0, 1, 1, new LayoutBox(0, 2, 0.7, 1.3), tolerance: true),
            Linear("50",     0, 0, 2, 0, 1, 1, new LayoutBox(4, 6, 0.8, 1.4)),
        }, rowToleranceCm: 0.5);
        if (!mezcladas.Any(f => f.Message.Contains("mezcladas")))
            throw new Exception("Una fila con tolerada + no tolerada debía denunciarse (PRO-16).");
    }

    // El tope por categoría evita ahogar el informe: 5 hallazgos → 3 + resumen «y 2 más».
    private static void Tope_de_hallazgos_por_categoria()
    {
        var many = Enumerable.Range(0, 5)
            .Select(i => new ProFinding(QualityProfessionalRules.EstiloLineas, $"caso {i}"))
            .ToList();

        var capped = QualityProfessionalRules.Cap(many);
        if (capped.Count != 4)
            throw new Exception($"5 hallazgos debían quedar en 3 + resumen; hay {capped.Count}.");
        if (!capped[3].Message.Contains("2 caso(s) más"))
            throw new Exception($"El resumen del exceso debía decir '2 caso(s) más': {capped[3].Message}");
    }
}
