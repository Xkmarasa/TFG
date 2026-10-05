using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>Estrategia de acotación completa de una pieza: la respuesta a «¿qué información
/// necesito transmitir y desde dónde?» ANTES de colocar ninguna cota.</summary>
public sealed record DimensioningStrategy(
    EngineeringIntent Intent,
    DatumPlan Datums,
    SchemeDecision Scheme)
{
    /// <summary>Una línea legible para Estadísticas/log: referencias + esquema.</summary>
    public string Summary() => $"{Datums.Summary()} | esquema {Scheme.Summary()}";
}

/// <summary>
/// PROFESSIONAL DIMENSIONING ENGINE (siguientes.txt, «lo que yo construiría»): compone el
/// pipeline del delineante — Dimension Intent → Datum Selection → Dimension Strategy — en un
/// solo objeto. La pregunta que responde no es «¿dónde pongo esta cota?» sino «¿qué información
/// necesito transmitir y desde qué referencias?». No calcula nada nuevo: compone
/// <see cref="EngineeringIntent"/> (motor 1, existente), <see cref="DatumSelectionEngine"/>
/// (motor 2) y <see cref="DimensionSchemePlanner"/> (motor 3); las cadenas reales y la
/// legibilidad (motores del layout) ya viven en <c>DimensionChainDetector</c> y
/// <c>DimensionLayoutOptimizer</c>. Puro y determinista; hoy DESCRIBE (Estadística/log) — que el
/// generador acote SEGÚN la estrategia es el consumo gated a corrida (PENDIENTES F1a).
/// </summary>
public static class ProfessionalDimensioningEngine
{
    public static DimensioningStrategy Compose(EngineeringIntent intent, DatumPlan datums) =>
        new(intent, datums, DimensionSchemePlanner.Plan(intent));
}
