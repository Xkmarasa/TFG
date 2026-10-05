using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.GeometryRelations;

/// <summary>Tipo de relación geométrica entre dos caras (FeatureRecognition.md §4.1).</summary>
public enum GeometricRelationKind { Parallel, Perpendicular, Coaxial }

/// <summary>Relación entre dos caras del cuerpo, por ÍNDICE en <c>Body3D.Faces</c>.</summary>
public sealed record GeometricRelation(int FaceA, int FaceB, GeometricRelationKind Kind);

/// <summary>
/// Motor de RELACIONES GEOMÉTRICAS (FeatureRecognition.md §4.1, paso 3 del roadmap): entre caras
/// PLANAS, paralelismo/perpendicularidad por sus normales; entre caras CILÍNDRICAS, coaxialidad
/// (ejes paralelos Y sobre la misma recta). Puro y determinista (pares en orden de índice).
/// La SIMETRÍA y la CONCENTRICIDAD fina (mismo centro, radios distintos, misma cara de apoyo)
/// quedan para una ampliación con más señal del lector — no se aproximan con heurísticas flojas.
/// </summary>
public static class GeometricRelationEngine
{
    public static IReadOnlyList<GeometricRelation> Discover(
        Body3D body, double angleTolerance = 1e-3, double axisToleranceCm = 0.05)
    {
        var relations = new List<GeometricRelation>();
        var faces = body.Faces;

        for (var i = 0; i < faces.Count; i++)
        {
            for (var j = i + 1; j < faces.Count; j++)
            {
                var a = faces[i];
                var b = faces[j];

                if (a.Kind == FaceKind.Planar && b.Kind == FaceKind.Planar)
                {
                    if (Vec3.AreParallel(a.Direction, b.Direction, angleTolerance))
                        relations.Add(new GeometricRelation(i, j, GeometricRelationKind.Parallel));
                    else if (Vec3.ArePerpendicular(a.Direction, b.Direction, angleTolerance))
                        relations.Add(new GeometricRelation(i, j, GeometricRelationKind.Perpendicular));
                }
                else if (a.Kind == FaceKind.Cylindrical && b.Kind == FaceKind.Cylindrical)
                {
                    // Coaxial: ejes paralelos y el origen de B a distancia ~0 de la recta de A.
                    if (Vec3.AreParallel(a.Direction, b.Direction, angleTolerance) &&
                        Vec3.DistanceToLine(b.Origin, a.Origin, a.Direction) < axisToleranceCm)
                        relations.Add(new GeometricRelation(i, j, GeometricRelationKind.Coaxial));
                }
            }
        }

        return relations;
    }
}
