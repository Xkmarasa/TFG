namespace InventorDrawingAutomation.Core.Layout;

/// <summary>Tipo de una cota existente a efectos de cobertura de contorno (sin COM).</summary>
public enum ContourDimKind { Linear, Diameter, Other }

/// <summary>
/// Decisión PURA de las cotas de CONTORNO del blank (Fase C.4 del PLAN_REFACTOR, 34ª tanda) —
/// extraída de DrawingLayoutHelpers.IsOverallDimensioned + PartDrawingBuilder (MinOverallSpanCm,
/// HasDimensionSpanning) con la MISMA aritmética. El QA y el generador consumen ESTE planner
/// (anti-divergencia): decide si el tamaño total ya está acotado y qué ejes de contorno faltan;
/// el ejecutor solo busca los vértices extremos (COM) y crea las lineales.
/// </summary>
public static class ContourDimensionPlanner
{
    // Una cota "cubre" la envolvente si su valor cae en esta banda alrededor de la extensión.
    public const double EnvelopeCoverLowerFraction = 0.7;
    public const double EnvelopeCoverUpperFraction = 1.25;
    // Una pieza es "redonda" (disco) si sus dos extensiones son parecidas — solo entonces un ⌀
    // acota su tamaño total. Una tira/curvada (largo >> ancho) NO es un disco.
    public const double DiscAspectRatioMax = 1.3;

    // Contorno mínimo (en cm de modelo) para que merezca una cota de envolvente — evita acotar
    // ruido en piezas diminutas.
    public const double MinOverallSpanCm = 0.5;
    // Tolerancia para considerar que una cota existente YA mide un tramo (1 mm).
    public const double SpanMatchToleranceCm = 0.1;

    public static bool ValueNear(double valueCm, double referenceCm) =>
        referenceCm > 0
        && valueCm >= EnvelopeCoverLowerFraction * referenceCm
        && valueCm <= EnvelopeCoverUpperFraction * referenceCm;

    /// <summary>
    /// True si la pieza tiene acotado su TAMAÑO TOTAL (necesario para fabricar): una LINEAL del
    /// orden de la extensión mayor (el largo), O — solo si la pieza es REDONDA (disco) — un
    /// DIÁMETRO del orden de la extensión. Clave para chapa rodada/curvada: el ⌀ del cilindro
    /// rodado puede parecerse al desarrollado pero NO es su tamaño; como la pieza no es un
    /// disco, ese ⌀ no cuenta y hace falta la lineal de contorno (P012: solo ⌀1040 y quedaba
    /// sin el largo 901).
    /// </summary>
    public static bool IsOverallDimensioned(
        IEnumerable<(ContourDimKind Kind, double ValueCm)> dims, double extentMaxCm, double extentMinCm)
    {
        if (extentMaxCm <= 0) return true; // sin extensión legible no se puede juzgar
        var discLike = extentMinCm > 0 && extentMaxCm / extentMinCm <= DiscAspectRatioMax;

        foreach (var (kind, value) in dims)
        {
            if (kind == ContourDimKind.Linear && ValueNear(value, extentMaxCm)) return true;
            if (kind == ContourDimKind.Diameter && discLike && ValueNear(value, extentMaxCm)) return true;
        }

        return false;
    }

    /// <summary>Evita duplicar el contorno si ya hay una lineal O un diámetro con ese valor (un
    /// disco acotado por ⌀ no necesita una lineal redundante). Tolerancia 1 mm.</summary>
    public static bool HasDimensionSpanning(
        IEnumerable<(ContourDimKind Kind, double ValueCm)> dims, double spanCm)
    {
        foreach (var (kind, value) in dims)
        {
            if ((kind is ContourDimKind.Linear or ContourDimKind.Diameter) &&
                Math.Abs(value - spanCm) < SpanMatchToleranceCm)
                return true;
        }
        return false;
    }

    /// <summary>Un eje de contorno merece cota si su tramo supera el mínimo y ninguna cota
    /// existente ya lo mide.</summary>
    public static bool ShouldDimensionSpan(
        IEnumerable<(ContourDimKind Kind, double ValueCm)> dims, double spanCm) =>
        spanCm > MinOverallSpanCm && !HasDimensionSpanning(dims, spanCm);
}
