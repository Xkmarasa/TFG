using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Features;

/// <summary>Tramo de EJE reconocido: diámetro, longitud, punto del eje y dirección.</summary>
public sealed record ShaftFeature(double DiameterCm, double LengthCm, Vec3 Position, Vec3 Axis);

/// <summary>
/// Motor de reconocimiento de EJES/tramos cilíndricos de transmisión (evolucion.md §6 — la señal
/// que las aristas de TRANSMISIÓN del Product Graph necesitan): una cara cilíndrica EXTERNA y
/// LARGA (longitud ≥ <see cref="MinLengthToDiameter"/>·Ø) es un tramo de eje/barra. Complementa a
/// <see cref="ChamferAndFilletRecognitionEngine"/> (externo CORTO y pequeño = redondeo) y a
/// <see cref="PocketAndBossRecognitionEngine"/> (externo CORTO = resalte): aquí lo que cuenta es
/// la ESBELTEZ. Puro y determinista; candidatos descriptivos (no decide documentación).
/// </summary>
public static class ShaftRecognitionEngine
{
    /// <summary>Longitud mínima en múltiplos del Ø para contar como tramo de eje (esbeltez).</summary>
    public const double MinLengthToDiameter = 1.5;

    /// <summary>Radio mínimo (cm) — por debajo del radio de redondeo no hay eje que transmita.</summary>
    public const double MinRadiusCm = ChamferAndFilletRecognitionEngine.FilletMaxRadiusCm;

    public static IReadOnlyList<ShaftFeature> Recognize(Body3D body) =>
        body.CylindricalFaces
            .Where(f => !f.IsInternal && f.RadiusCm >= MinRadiusCm && f.ExtentCm > 0 &&
                        f.ExtentCm >= MinLengthToDiameter * 2 * f.RadiusCm)
            .Select(f => new ShaftFeature(
                DiameterCm: 2 * f.RadiusCm,
                LengthCm: f.ExtentCm,
                Position: f.Origin,
                Axis: f.Direction.Normalized()))
            .ToList();
}
