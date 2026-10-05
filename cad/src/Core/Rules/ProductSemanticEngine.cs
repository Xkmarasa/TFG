using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Método(s) de fabricación de un componente (pla_sematica.md v3 §6, "Fabricación"). Deducido
/// ÚNICAMENTE de <see cref="ComponentType"/> — la única señal real hoy — nunca de geometría de
/// features (fresado vs torneado vs otro proceso de mecanizado no se distingue: no hay
/// reconocimiento de operaciones en este sistema, y no se fabrica esa distinción sin evidencia).
/// </summary>
[Flags]
public enum ManufacturingMethod
{
    Unknown = 0,
    Cutting = 1 << 0,    // corte (chapa a plegar, perfil a longitud).
    Bending = 1 << 1,    // plegado (chapa).
    Welding = 1 << 2,    // soldadura (weldment).
    Machining = 1 << 3,  // mecanizado genérico (no se distingue fresado/torneado salvo Shaft).
    Turning = 1 << 4,    // torneado (convención para piezas de revolución: Shaft).
    Purchased = 1 << 5,  // comprado — no se fabrica en este taller (Commercial/StandardPart).
}

/// <summary>
/// Resultado de la Semántica del Producto para UN componente (pla_sematica.md v3, Nivel 2):
/// solo cubre lo que <see cref="ComponentType"/> puede justificar (Tipología, vía
/// <c>ComponentClassifier</c>, y Fabricación). El resto de preguntas del plan — Función
/// (¿unión?, ¿soporte?, ¿guiado?...) y Zonas geométricas funcionales/de referencia a nivel de
/// PIEZA — no tienen señal disponible en este sistema (exigirían reconocimiento de features o
/// de intención de diseño) y NO se implementan: inventar una heurística sin evidencia
/// contradice la disciplina del proyecto ("el caso real precede a la regla").
/// </summary>
public sealed record ProductSemanticInfo(
    ComponentType Type,
    ManufacturingMethod ManufacturingMethod,
    string Reason);

public static class ProductSemanticEngine
{
    public static ProductSemanticInfo Describe(ComponentType type) => type switch
    {
        ComponentType.SheetMetal => new(type, ManufacturingMethod.Cutting | ManufacturingMethod.Bending,
            "chapa: se corta del desarrollo y se pliega."),
        ComponentType.Weldment => new(type, ManufacturingMethod.Welding,
            "weldment: piezas unidas por soldadura."),
        ComponentType.Shaft => new(type, ManufacturingMethod.Turning,
            "eje: pieza de revolución, convención de torneado."),
        ComponentType.Profile => new(type, ManufacturingMethod.Cutting,
            "perfil: se corta a longitud desde barra comercial."),
        ComponentType.MachinedPart => new(type, ManufacturingMethod.Machining,
            "pieza mecanizada: sin distinción de operación concreta (sin reconocimiento de features)."),
        ComponentType.Commercial or ComponentType.StandardPart => new(type, ManufacturingMethod.Purchased,
            "comprado: no se fabrica en este taller."),
        ComponentType.Assembly => new(type, ManufacturingMethod.Unknown,
            "conjunto: se monta, no se fabrica como pieza única."),
        _ => new(type, ManufacturingMethod.Unknown, "tipo sin método de fabricación conocido."),
    };
}
