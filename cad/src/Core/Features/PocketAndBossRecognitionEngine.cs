using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Features;

/// <summary>Tipo de feature volumétrico (evolucion.md §4, Feature Recognition v2).</summary>
public enum VolumeFeatureKind { Pocket, Boss }

/// <summary>Cajera o resalte reconocido: cara origen, diámetro/profundidad y razón.</summary>
public sealed record VolumeFeature(
    VolumeFeatureKind Kind, int FaceIndex, double DiameterCm, double DepthCm, string Reason);

/// <summary>
/// Motor de CAJERAS y RESALTES cilíndricos (evolucion.md §4 — `PocketAndBossRecognitionEngine`,
/// la segunda ampliación que PENDIENTES §F.2a dejaba "no escrita"). Con la señal del modelo
/// neutral (caras sin adyacencia):
/// <list type="bullet">
/// <item><b>CAJERA (pocket)</b>: cara cilíndrica INTERNA, CIEGA, más ANCHA que honda
/// (Ø ≥ <see cref="PocketMinDiameterToDepth"/>·profundidad) y de Ø apreciable
/// (≥ <see cref="PocketMinDiameterCm"/>): un lamado/cajeado circular. Un taladro normal es más
/// hondo que ancho y queda fuera; un pasante nunca es cajera.</item>
/// <item><b>RESALTE (boss)</b>: cara cilíndrica EXTERNA, CORTA (longitud ≤
/// <see cref="BossMaxLengthToDiameter"/>·Ø), de radio entre el de un redondeo
/// (&gt; <see cref="ChamferAndFilletRecognitionEngine.FilletMaxRadiusCm"/>) y
/// <see cref="BossMaxRadiusCm"/>: un tetón/resalte de apoyo. Un eje es LARGO y queda fuera.</item>
/// </list>
/// v1 HONESTO: detector por proporciones — sin adyacencia no distingue el resalte del canto de un
/// disco delgado (brida) ni la cajera rectangular (exige lazos de aristas). Son CANDIDATOS
/// descriptivos: no deciden nada documental (eso es del planner, gated a corrida).
/// </summary>
public static class PocketAndBossRecognitionEngine
{
    /// <summary>Relación Ø/profundidad mínima para que un ciego cuente como cajera (más ancho que hondo).</summary>
    public const double PocketMinDiameterToDepth = 2.0;

    /// <summary>Ø mínimo (cm) de una cajera — por debajo es un taladro/avellanado normal.</summary>
    public const double PocketMinDiameterCm = 1.0;

    /// <summary>Longitud máxima de un resalte en múltiplos de su Ø — más largo es un eje/barra.</summary>
    public const double BossMaxLengthToDiameter = 1.0;

    /// <summary>Radio máximo (cm) de un resalte — por encima suele ser el canto de un cuerpo entero.</summary>
    public const double BossMaxRadiusCm = 5.0;

    public static IReadOnlyList<VolumeFeature> Recognize(Body3D body)
    {
        var results = new List<VolumeFeature>();
        var faces = body.Faces;

        for (var i = 0; i < faces.Count; i++)
        {
            var f = faces[i];
            if (f.Kind != FaceKind.Cylindrical || f.RadiusCm <= 0) continue;
            var diameter = 2 * f.RadiusCm;

            if (f.IsInternal && !f.IsThrough && f.ExtentCm > 0 &&
                diameter >= PocketMinDiameterCm &&
                diameter >= PocketMinDiameterToDepth * f.ExtentCm)
            {
                results.Add(new VolumeFeature(VolumeFeatureKind.Pocket, i, diameter, f.ExtentCm,
                    $"ciego Ø{diameter:0.##} cm más ancho que hondo ({f.ExtentCm:0.##} cm) — cajera/lamado."));
            }
            else if (!f.IsInternal && f.ExtentCm > 0 &&
                f.RadiusCm > ChamferAndFilletRecognitionEngine.FilletMaxRadiusCm &&
                f.RadiusCm <= BossMaxRadiusCm &&
                f.ExtentCm <= BossMaxLengthToDiameter * diameter)
            {
                results.Add(new VolumeFeature(VolumeFeatureKind.Boss, i, diameter, f.ExtentCm,
                    $"cilindro externo corto Ø{diameter:0.##}×{f.ExtentCm:0.##} cm — resalte/tetón."));
            }
        }

        return results;
    }
}
