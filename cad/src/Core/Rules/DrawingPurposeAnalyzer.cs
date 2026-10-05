using System.IO;
using InventorDrawingAutomation.Core.Models;

namespace InventorDrawingAutomation.Core.Rules;

/// <summary>
/// Drawing Purpose Analyzer (plan_ev.md Fase 3 / plan_evolucion4 F1): decide el PROPÓSITO
/// documental de un plano — qué tipo de documento es, y por tanto qué perfil lo gobierna.
///
/// HISTORIA de la regla (importa, porque cada vuelta fue una decisión del usuario):
/// <list type="bullet">
/// <item>73ª: regla por EXTENSIÓN — todo <c>.ipt</c> → Comercial, todo <c>.iam</c> → Montaje.</item>
/// <item>74ª: el perfil Comercial se hace idéntico a Manufacturing (el "plano comercial" de este
/// proyecto lleva las cotas de fabricación). Coherente con la 73ª: como TODOS los .ipt caían en
/// Comercial, cualquier otra cosa habría regresado todas las piezas a la vez.</item>
/// <item>93ª: el usuario corrige el ERROR DE CONCEPTO — «se debe distinguir bien la de
/// fabricación de la comercial». Un .ipt no es comercial por ser .ipt: lo es si el
/// <see cref="ComponentClassifier"/> lo clasificó como comprado
/// (<see cref="ComponentType.Commercial"/>/<see cref="ComponentType.StandardPart"/>). La pieza
/// FABRICADA (mecanizada, chapa, eje…) va al propósito del flujo (Part → Manufacturing).</item>
/// </list>
///
/// Neutro en salida hoy: los perfiles Commercial y Manufacturing son idénticos (74ª) y las piezas
/// compradas ni siquiera generan plano (<c>GenerateDrawing = false</c> aguas arriba) — lo que
/// cambia es que el log deja de mentir («perfil Commercial» en piezas mecanizadas) y que el día
/// que el perfil Comercial se diferencie, caerá sobre las piezas CORRECTAS.
///
/// Puro y determinista. REVERT: <see cref="Enabled"/> = false (vuelve al propósito por defecto
/// del flujo: piezas Manufacturing, estructuras Structure, conjunto Assembly).
/// </summary>
public static class DrawingPurposeAnalyzer
{
    /// <summary>Activado por decisión del usuario (73ª). REVERT: false.</summary>
    public static bool Enabled = true;

    /// <summary>
    /// Propósito documental de un plano por la EXTENSIÓN de su modelo y la CLASIFICACIÓN del
    /// componente. Si el analizador está apagado, o la extensión no está mapeada, devuelve
    /// <paramref name="fallback"/> (el propósito que decidía el flujo antes de esta regla).
    /// </summary>
    /// <param name="componentType">Clasificación del componente (<see cref="ComponentClassifier"/>).
    /// Solo las piezas COMPRADAS (Commercial/StandardPart) se documentan como comerciales; una
    /// clasificación desconocida se trata como fabricada (no inventar que algo es comprado).</param>
    public static PlaneDocumentKind Resolve(
        string filePath, ComponentType componentType, PlaneDocumentKind fallback)
    {
        if (!Enabled || string.IsNullOrEmpty(filePath)) return fallback;
        return Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".ipt" => componentType is ComponentType.Commercial or ComponentType.StandardPart
                ? PlaneDocumentKind.Commercial   // pieza COMPRADA: se identifica, no se fabrica
                : fallback,                      // pieza FABRICADA: el propósito del flujo (Part)
            ".iam" => PlaneDocumentKind.Mounting,
            _ => fallback,
        };
    }
}
