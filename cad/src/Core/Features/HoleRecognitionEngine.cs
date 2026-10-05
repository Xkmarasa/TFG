using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Features;

/// <summary>Tipo de agujero (FeatureRecognition.md §3.1).</summary>
public enum HoleKind { Through, Blind, Threaded }

/// <summary>Agujero reconocido: diámetro, profundidad, tipo, posición (punto del eje) y eje.</summary>
public sealed record HoleFeature(
    double DiameterCm, double DepthCm, HoleKind Kind, Vec3 Position, Vec3 Axis);

/// <summary>
/// Motor de reconocimiento de AGUJEROS (FeatureRecognition.md §3.1, paso 2 del roadmap): una cara
/// CILÍNDRICA INTERNA (el material queda fuera) es un agujero. El tipo sale de la señal del
/// lector: etiqueta "rosca" → roscado; <c>IsThrough</c> → pasante; si no → ciego. Puro: no decide
/// nada documental, solo describe. Determinista (orden de aparición de las caras).
/// </summary>
public static class HoleRecognitionEngine
{
    public const string ThreadTag = "rosca";

    public static IReadOnlyList<HoleFeature> Recognize(Body3D body) =>
        body.CylindricalFaces
            .Where(f => f.IsInternal && f.RadiusCm > 0)
            .Select(f => new HoleFeature(
                DiameterCm: f.RadiusCm * 2,
                DepthCm: f.ExtentCm,
                Kind: f.Tags?.Contains(ThreadTag) == true ? HoleKind.Threaded
                    : f.IsThrough ? HoleKind.Through
                    : HoleKind.Blind,
                Position: f.Origin,
                Axis: f.Direction.Normalized()))
            .ToList();
}
