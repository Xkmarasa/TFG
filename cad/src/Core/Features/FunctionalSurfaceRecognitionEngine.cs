using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Features;

/// <summary>Tipo de cara funcional (FeatureRecognition.md §3.5).</summary>
public enum FunctionalSurfaceKind { SupportPlane, MountingFace }

/// <summary>Cara funcional reconocida (índice de la cara en <c>Body3D.Faces</c> + tipo + razón).</summary>
public sealed record FunctionalSurfaceFeature(int FaceIndex, FunctionalSurfaceKind Kind, string Reason);

/// <summary>
/// Motor de CARAS FUNCIONALES (FeatureRecognition.md §3.5): con la señal geométrica disponible,
/// dos deducciones defendibles — (1) PLANO DE APOYO: cara plana con área comparable a la mayor
/// del cuerpo (una pieza descansa/apoya por sus caras grandes); (2) CARA DE MONTAJE: plano de
/// apoyo ATRAVESADO por ≥2 agujeros con eje perpendicular a la cara (donde se atornilla). Las
/// "caras de sellado" del plan exigen conocer juntas/contactos entre cuerpos — sin esa señal, no
/// se fabrican. Puro y determinista.
/// </summary>
public static class FunctionalSurfaceRecognitionEngine
{
    /// <summary>Fracción del área de la cara plana MAYOR a partir de la cual una cara cuenta
    /// como plano de apoyo.</summary>
    public const double SupportAreaFraction = 0.5;

    public static IReadOnlyList<FunctionalSurfaceFeature> Recognize(
        Body3D body, IReadOnlyList<HoleFeature> holes, double planeToleranceCm = 0.1)
    {
        var results = new List<FunctionalSurfaceFeature>();
        var maxPlanarArea = body.PlanarFaces.Select(f => f.AreaCm2).DefaultIfEmpty(0).Max();
        if (maxPlanarArea <= 0) return results;

        for (var i = 0; i < body.Faces.Count; i++)
        {
            var face = body.Faces[i];
            if (face.Kind != FaceKind.Planar || face.AreaCm2 < maxPlanarArea * SupportAreaFraction)
                continue;

            // Agujeros que ATRAVIESAN esta cara: eje ∥ normal y posición sobre el plano.
            var piercing = holes.Count(h =>
                Vec3.AreParallel(h.Axis, face.Direction) &&
                Math.Abs(Vec3.Dot(h.Position - face.Origin, face.Direction.Normalized())) < planeToleranceCm);

            results.Add(piercing >= 2
                ? new FunctionalSurfaceFeature(i, FunctionalSurfaceKind.MountingFace,
                    $"plano grande ({face.AreaCm2:0.#} cm²) con {piercing} agujeros perpendiculares — cara de montaje.")
                : new FunctionalSurfaceFeature(i, FunctionalSurfaceKind.SupportPlane,
                    $"cara plana grande ({face.AreaCm2:0.#} cm²) — plano de apoyo."));
        }

        return results;
    }
}
