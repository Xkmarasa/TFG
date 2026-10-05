namespace InventorDrawingAutomation.Core.Calibration;

/// <summary>Familias de pieza con calibración propia (plan de calibración, Fase 6): no existe un
/// conjunto de parámetros válido para todos los planos — una chapa y un eje piden layouts
/// distintos. Los conjuntos proyecto-específicos del plan (big bags, polipastos…) entran como
/// <see cref="Conjunto"/> hasta que haya medida que justifique separarlos.</summary>
public enum PartFamily
{
    Desconocida,
    Placa,
    Eje,
    Brida,
    Soporte,
    Chapa,
    Estructura,
    Conjunto,
}

/// <summary>Hechos OBSERVABLES de un componente, sin COM: lo que el árbol del ensamblaje ya sabe
/// (tipo de documento, chapa, dimensiones de caja) más, si está disponible, el nº de features
/// circulares del snapshot (0 = no se conoce; solo afina Brida frente a Placa).</summary>
public sealed record PartFacts(
    bool IsAssembly,
    bool IsWeldment,
    bool IsSheetMetal,
    double LengthMm,
    double WidthMm,
    double HeightMm,
    int CircularFeatures = 0);

/// <summary>
/// Clasifica un componente en su <see cref="PartFamily"/> mediante reglas ordenadas de primera
/// coincidencia (Rule Engine, no condiciones dispersas): tipo de documento primero, geometría
/// después. Determinista, puro y con la razón de cada decisión — pensado para que la Fase 8
/// (aprendizaje desde planos reales) pueda sustituir umbrales manuales por descubiertos.
/// </summary>
public static class PartFamilyClassifier
{
    // Umbrales de las reglas geométricas — configuración nombrada, no números mágicos. Sobre la
    // caja ordenada a ≥ b ≥ c (mm).
    private const double SlenderRatio = 4.0;   // a/b ≥ 4 con sección compacta → esbelto (eje/perfil)
    private const double CompactSectionRatio = 2.0; // b/c ≤ 2 = sección aproximadamente cuadrada/redonda
    private const double ThinRatio = 8.0;      // c ≤ a/8 → plano (placa/brida)
    private const double SquarishRatio = 1.6;  // a/b ≤ 1,6 = planta casi cuadrada/redonda
    private const int    FlangeMinHoles = 4;   // brida = pieza plana casi cuadrada con patrón de agujeros

    public static PartFamily Classify(PartFacts facts) => ClassifyWithReason(facts).Family;

    public static (PartFamily Family, string Reason) ClassifyWithReason(PartFacts facts)
    {
        if (facts.IsAssembly && facts.IsWeldment)
            return (PartFamily.Estructura, "ensamblaje soldado (weldment)");
        if (facts.IsAssembly)
            return (PartFamily.Conjunto, "ensamblaje");
        if (facts.IsSheetMetal)
            return (PartFamily.Chapa, "documento de chapa");

        // Caja ordenada: a = mayor, c = menor. Sin dimensiones no hay regla geométrica que valga.
        var dims = new[] { facts.LengthMm, facts.WidthMm, facts.HeightMm }
            .OrderByDescending(v => v).ToArray();
        var (a, b, c) = (dims[0], dims[1], dims[2]);
        if (a <= 0 || c < 0)
            return (PartFamily.Desconocida, "sin dimensiones de caja");

        if (b > 0 && c > 0 && a / b >= SlenderRatio && b / c <= CompactSectionRatio)
            return (PartFamily.Eje, $"esbelta (relación {a / b:F1}:1 con sección compacta)");

        var thin = c > 0 && a / c >= ThinRatio;
        if (thin && b > 0 && a / b <= SquarishRatio && facts.CircularFeatures >= FlangeMinHoles)
            return (PartFamily.Brida, $"plana casi cuadrada con {facts.CircularFeatures} features circulares");
        if (thin)
            return (PartFamily.Placa, $"plana (espesor {c:F0} mm frente a {a:F0} mm)");

        return (PartFamily.Soporte, "prismática sin rasgo dominante");
    }
}
