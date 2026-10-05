namespace InventorDrawingAutomation.Core.Geometry3D;

/// <summary>Vector/punto 3D inmutable (FeatureRecognition.md §2). Operaciones mínimas que los
/// motores de reconocimiento necesitan — sin dependencias, puro.</summary>
public readonly record struct Vec3(double X, double Y, double Z)
{
    public static readonly Vec3 Zero = new(0, 0, 0);

    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);

    public Vec3 Normalized()
    {
        var len = Length;
        return len < 1e-12 ? Zero : new Vec3(X / len, Y / len, Z / len);
    }

    public static Vec3 operator +(Vec3 a, Vec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vec3 operator -(Vec3 a, Vec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vec3 operator *(Vec3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);

    public static double Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

    public static Vec3 Cross(Vec3 a, Vec3 b) => new(
        a.Y * b.Z - a.Z * b.Y,
        a.Z * b.X - a.X * b.Z,
        a.X * b.Y - a.Y * b.X);

    /// <summary>¿Direcciones paralelas (mismo u opuesto sentido)? |cos| ≈ 1.</summary>
    public static bool AreParallel(Vec3 a, Vec3 b, double tolerance = 1e-3) =>
        Math.Abs(Math.Abs(Dot(a.Normalized(), b.Normalized())) - 1.0) < tolerance;

    /// <summary>¿Direcciones perpendiculares? cos ≈ 0.</summary>
    public static bool ArePerpendicular(Vec3 a, Vec3 b, double tolerance = 1e-3) =>
        Math.Abs(Dot(a.Normalized(), b.Normalized())) < tolerance;

    /// <summary>Distancia de un punto a la RECTA (origin, direction).</summary>
    public static double DistanceToLine(Vec3 point, Vec3 origin, Vec3 direction)
    {
        var d = direction.Normalized();
        var v = point - origin;
        return Cross(v, d).Length;
    }
}
