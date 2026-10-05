using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Features;

/// <summary>Tipo de cara de transición (FeatureRecognition.md §3.3).</summary>
public enum TransitionKind { Chamfer, Fillet }

/// <summary>Chaflán o redondeo reconocido: índice de la cara, tipo y tamaño característico
/// (radio en cm para el redondeo, área en cm² para el chaflán) + razón.</summary>
public sealed record TransitionFeature(TransitionKind Kind, int FaceIndex, double SizeCm, string Reason);

/// <summary>
/// Motor de CHAFLANES y REDONDEOS (FeatureRecognition.md §3.3): las "caras pequeñas de transición"
/// entre caras principales. Con la señal del modelo neutral (sin adyacencia explícita) se detectan:
/// <list type="bullet">
/// <item><b>REDONDEO (fillet)</b>: cara CILÍNDRICA EXTERNA (no agujero — <c>IsInternal=false</c>) de
/// radio pequeño (≤ <see cref="FilletMaxRadiusCm"/>). El redondeo de una arista es un cilindro de
/// radio pequeño; un agujero es interno y un eje/barra es externo pero de radio grande — ambos
/// quedan fuera.</item>
/// <item><b>CHAFLÁN (chamfer)</b>: cara PLANA pequeña (área &lt; <see cref="ChamferAreaFraction"/> de
/// la mayor) y OBLICUA — su normal no es paralela ni perpendicular a NINGUNA de las caras dominantes
/// (las de mayor área): un bisel corta la arista en ángulo.</item>
/// </list>
/// Puro, determinista y HONESTO en sus límites: es un detector por TAMAÑO/ORIENTACIÓN (v1). Sin
/// adyacencia real no distingue un redondeo cóncavo de otras caras cilíndricas pequeñas ni un
/// chaflán de una cara pequeña legítimamente inclinada — por eso son CANDIDATOS y no decide nada
/// documental (eso es del planner, gated). El fillet CÓNCAVO (interno) lo captura hoy el
/// <see cref="HoleRecognitionEngine"/> como agujero — ampliación con más señal del lector.
/// </summary>
public static class ChamferAndFilletRecognitionEngine
{
    /// <summary>Radio máximo (cm) de una cara cilíndrica externa para contar como redondeo de arista.</summary>
    public const double FilletMaxRadiusCm = 1.0;

    /// <summary>Fracción del área de la cara plana MAYOR por debajo de la cual una cara plana es
    /// candidata a chaflán.</summary>
    public const double ChamferAreaFraction = 0.15;

    /// <summary>Fracción del área de la mayor a partir de la cual una cara plana cuenta como
    /// DOMINANTE (referencia de orientación para juzgar oblicuidad).</summary>
    public const double DominantAreaFraction = 0.5;

    public static IReadOnlyList<TransitionFeature> Recognize(
        Body3D body, double filletMaxRadiusCm = FilletMaxRadiusCm)
    {
        var results = new List<TransitionFeature>();
        var faces = body.Faces;

        // REDONDEOS: caras cilíndricas EXTERNAS de radio pequeño.
        for (var i = 0; i < faces.Count; i++)
        {
            var f = faces[i];
            if (f.Kind == FaceKind.Cylindrical && !f.IsInternal &&
                f.RadiusCm > 0 && f.RadiusCm <= filletMaxRadiusCm)
                results.Add(new TransitionFeature(TransitionKind.Fillet, i, f.RadiusCm,
                    $"cara cilíndrica externa de radio {f.RadiusCm:0.##} cm — redondeo de arista."));
        }

        // CHAFLANES: caras planas pequeñas y oblicuas respecto a las caras dominantes.
        var maxPlanarArea = body.PlanarFaces.Select(f => f.AreaCm2).DefaultIfEmpty(0).Max();
        if (maxPlanarArea > 0)
        {
            var dominantNormals = body.PlanarFaces
                .Where(f => f.AreaCm2 >= maxPlanarArea * DominantAreaFraction)
                .Select(f => f.Direction)
                .ToList();

            if (dominantNormals.Count > 0)
            {
                for (var i = 0; i < faces.Count; i++)
                {
                    var f = faces[i];
                    if (f.Kind != FaceKind.Planar || f.AreaCm2 <= 0 ||
                        f.AreaCm2 >= maxPlanarArea * ChamferAreaFraction)
                        continue;

                    var oblique = dominantNormals.All(n =>
                        !Vec3.AreParallel(f.Direction, n) && !Vec3.ArePerpendicular(f.Direction, n));
                    if (oblique)
                        results.Add(new TransitionFeature(TransitionKind.Chamfer, i, f.AreaCm2,
                            $"cara plana pequeña oblicua ({f.AreaCm2:0.#} cm²) — chaflán."));
                }
            }
        }

        return results;
    }
}
