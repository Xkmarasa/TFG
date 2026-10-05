namespace InventorDrawingAutomation.Core.Geometry3D;

/// <summary>Tipo de superficie de una cara (FeatureRecognition.md §2).</summary>
public enum FaceKind { Planar, Cylindrical, Conical, Other }

/// <summary>Tipo de curva de una arista.</summary>
public enum EdgeKind { Line, Arc, Spline, Other }

/// <summary>
/// Cara del modelo neutral (FeatureRecognition.md §2). El significado de los campos depende del
/// tipo: en una PLANA, <see cref="Origin"/> es un punto del plano y <see cref="Direction"/> su
/// NORMAL; en una CILÍNDRICA/CÓNICA, <see cref="Origin"/> es un punto del EJE,
/// <see cref="Direction"/> el eje y <see cref="RadiusCm"/> el radio. <see cref="IsInternal"/>
/// (cilíndricas): true si el material queda FUERA (la cara envuelve un hueco — candidata a
/// agujero); lo decide el LECTOR desde la topología real, nunca el motor. <see cref="ExtentCm"/>:
/// longitud de la cara a lo largo del eje (cilíndricas) — la "profundidad" del hueco.
/// <see cref="IsThrough"/> (cilíndricas internas): true si el hueco atraviesa el cuerpo (lo sabe
/// el lector por las caras de tapa). <see cref="Tags"/>: etiquetas del lector (p.ej. "rosca").
/// </summary>
public sealed record Face3D(
    FaceKind Kind,
    Vec3 Origin,
    Vec3 Direction,
    double AreaCm2,
    double RadiusCm = 0,
    double ExtentCm = 0,
    bool IsInternal = false,
    bool IsThrough = false,
    IReadOnlyList<string>? Tags = null);

/// <summary>Arista del modelo neutral.</summary>
public sealed record Edge3D(EdgeKind Kind, Vec3 Start, Vec3 End, double LengthCm);

/// <summary>
/// Cuerpo geométrico NEUTRAL (FeatureRecognition.md §2): la entrada única de todos los motores de
/// reconocimiento. Lo produce un adaptador (p.ej. `InventorFeatureReader`, capa Inventor, desde
/// SurfaceBody en una pasada) o se construye sintético en tests. Inmutable, puro, en cm.
/// </summary>
public sealed record Body3D(IReadOnlyList<Face3D> Faces, IReadOnlyList<Edge3D> Edges)
{
    public static Body3D FromFaces(params Face3D[] faces) => new(faces, Array.Empty<Edge3D>());

    public IEnumerable<Face3D> PlanarFaces => Faces.Where(f => f.Kind == FaceKind.Planar);
    public IEnumerable<Face3D> CylindricalFaces => Faces.Where(f => f.Kind == FaceKind.Cylindrical);
}
