using InventorDrawingAutomation.Core.Geometry3D;

namespace InventorDrawingAutomation.Core.Features;

/// <summary>Tipo de patrón geométrico (FeatureRecognition.md §3.4).</summary>
public enum PatternKind { Linear, Circular }

/// <summary>Patrón reconocido: tipo, referencia (dirección de la línea o centro del círculo),
/// paso (distancia entre instancias consecutivas o radio) y miembros (índices en la lista de
/// agujeros de entrada).</summary>
public sealed record PatternFeature(
    PatternKind Kind, Vec3 Reference, double PitchCm, IReadOnlyList<int> Members);

/// <summary>
/// Motor de PATRONES de taladros (FeatureRecognition.md §3.4, paso 5 del roadmap): agrupa
/// agujeros del MISMO diámetro y detecta si forman una línea (colineales con paso uniforme) o un
/// círculo (equidistantes de su centroide). Puro y determinista. Mínimo 3 instancias — dos
/// agujeros no son un patrón, son dos agujeros.
/// </summary>
public static class PatternRecognitionEngine
{
    public static IReadOnlyList<PatternFeature> Recognize(
        IReadOnlyList<HoleFeature> holes,
        double diameterToleranceCm = 0.01,
        double positionToleranceCm = 0.05)
    {
        var patterns = new List<PatternFeature>();

        // Grupos por diámetro (orden de primera aparición — determinista).
        var remaining = Enumerable.Range(0, holes.Count).ToList();
        while (remaining.Count >= 3)
        {
            var seed = remaining[0];
            var group = remaining
                .Where(i => Math.Abs(holes[i].DiameterCm - holes[seed].DiameterCm) <= diameterToleranceCm)
                .ToList();
            remaining = remaining.Except(group).ToList();
            if (group.Count < 3) continue;

            if (TryLinear(holes, group, positionToleranceCm) is PatternFeature linear)
                patterns.Add(linear);
            else if (TryCircular(holes, group, positionToleranceCm) is PatternFeature circular)
                patterns.Add(circular);
        }

        return patterns;
    }

    private static PatternFeature? TryLinear(
        IReadOnlyList<HoleFeature> holes, List<int> group, double tol)
    {
        var direction = (holes[group[1]].Position - holes[group[0]].Position).Normalized();
        if (direction == Vec3.Zero) return null;
        var origin = holes[group[0]].Position;

        if (group.Any(i => Vec3.DistanceToLine(holes[i].Position, origin, direction) > tol))
            return null;

        // Paso uniforme sobre la línea (proyección ordenada).
        var ordered = group.OrderBy(i => Vec3.Dot(holes[i].Position - origin, direction)).ToList();
        var steps = new List<double>();
        for (var k = 0; k < ordered.Count - 1; k++)
            steps.Add(Vec3.Dot(holes[ordered[k + 1]].Position - holes[ordered[k]].Position, direction));
        if (steps.Max() - steps.Min() > tol) return null;

        return new PatternFeature(PatternKind.Linear, direction, steps.Average(), ordered);
    }

    private static PatternFeature? TryCircular(
        IReadOnlyList<HoleFeature> holes, List<int> group, double tol)
    {
        var centroid = Vec3.Zero;
        foreach (var i in group) centroid += holes[i].Position;
        centroid *= 1.0 / group.Count;

        var radii = group.Select(i => (holes[i].Position - centroid).Length).ToList();
        if (radii.Max() - radii.Min() > tol || radii.Min() < tol) return null;

        return new PatternFeature(PatternKind.Circular, centroid, radii.Average(), group);
    }
}
