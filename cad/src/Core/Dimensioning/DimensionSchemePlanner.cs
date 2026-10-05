using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>Esquema de acotación (siguientes.txt, motor 3 "Dimension Chain Planner"): cómo se
/// organizan las cotas de posición de un mismo eje.</summary>
public enum DimensionScheme
{
    /// <summary>Todas las cotas salen de la MISMA referencia (200/150/100/50): no acumula
    /// tolerancias — el esquema de mecanizado e inspección.</summary>
    Baseline,
    /// <summary>Cotas encadenadas (50/50/50): siguen la SECUENCIA del proceso — corte y
    /// plegado de chapa, posiciones consecutivas de estructura.</summary>
    Chain,
}

/// <summary>Decisión de esquema con su razón — el «depende del objetivo» del plan hecho regla.</summary>
public sealed record SchemeDecision(DimensionScheme Scheme, string Reason)
{
    public string Summary() =>
        $"{(Scheme == DimensionScheme.Baseline ? "desde referencia común" : "en cadena")} — {Reason}";
}

/// <summary>
/// Planificador del ESQUEMA de cotas (siguientes.txt, motor 3): «no 50/50/50/50 sino
/// 200/150/100/50, o al revés — eso depende del objetivo». La acotación se PLANIFICA antes de
/// dibujarla: este motor traduce la intención documental (<see cref="EngineeringIntent"/>) al
/// esquema que un delineante elegiría, con reglas de oficio defendibles:
/// <list type="bullet">
/// <item>Hay objetivo de INSPECCIÓN o cotas críticas → BASELINE: una cadena acumula tolerancias
/// y una cota tolerada nunca debe heredar el error de sus vecinas.</item>
/// <item>Chapa (corte/plegado) sin inspección → CHAIN: la cadena reproduce la secuencia de la
/// plegadora/punzonadora.</item>
/// <item>Objetivo de MONTAJE → BASELINE desde el datum de montaje (las posiciones se comprueban
/// contra la misma cara al montar).</item>
/// <item>Por defecto → BASELINE (referencia común, el esquema neutro de mecanizado).</item>
/// </list>
/// Puro y determinista. DESCRIBE el esquema (Estadística/log); que el generador CREE las cotas
/// según él sigue gated a corrida (cambia la salida).
/// </summary>
public static class DimensionSchemePlanner
{
    public static SchemeDecision Plan(EngineeringIntent intent)
    {
        if (intent.HasInspectionGoal || intent.CriticalDimensionCount > 0)
            return new SchemeDecision(DimensionScheme.Baseline,
                "hay cotas toleradas/críticas: acotar desde referencia común evita acumular tolerancias");

        var m = intent.ManufacturingGoal;
        if ((m & (ManufacturingMethod.Cutting | ManufacturingMethod.Bending)) != 0 &&
            (m & (ManufacturingMethod.Machining | ManufacturingMethod.Turning)) == 0)
            return new SchemeDecision(DimensionScheme.Chain,
                "corte/plegado: la cadena sigue la secuencia del proceso");

        if (intent.HasAssemblyGoal)
            return new SchemeDecision(DimensionScheme.Baseline,
                "posiciones de montaje: todas contra la misma referencia con la que se monta");

        return new SchemeDecision(DimensionScheme.Baseline,
            "esquema neutro de mecanizado: referencia común");
    }
}
