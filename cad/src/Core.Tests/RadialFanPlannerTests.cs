using InventorDrawingAutomation.Core.Layout;

namespace InventorDrawingAutomation.Core.Tests;

internal static class RadialFanPlannerTests
{
    public static void Run()
    {
        RunSingleMemberCase();
        RunSingleFamilyRegressionCase();
        RunFamilySeparationCase();
        RunMonotoneCase();
    }

    // La variante monótona asigna los slots en el MISMO orden angular que las anclas — el orden
    // circular se conserva y los leaders no pueden cruzarse.
    private static void RunMonotoneCase()
    {
        var angles = new[] { 0.4, 0.0, 0.2 }; // anclas desordenadas respecto a sus índices
        var dirs = RadialFanPlanner.PlanDirectionsMonotone(angles);

        var outAngles = dirs.Select(d => Math.Atan2(d.Y, d.X)).ToArray();

        // El miembro con menor ángulo natural (índice 1) debe salir por el slot más bajo, el
        // intermedio (índice 2) por el central y el mayor (índice 0) por el más alto.
        if (!(outAngles[1] < outAngles[2] && outAngles[2] < outAngles[0]))
            throw new Exception($"El abanico monótono debía conservar el orden angular de las anclas (obtenido {outAngles[1]:F2}, {outAngles[2]:F2}, {outAngles[0]:F2}).");

        // Separación constante entre slots contiguos = paso del abanico.
        if (Math.Abs((outAngles[2] - outAngles[1]) - RadialFanPlanner.FanStepRad) > 1e-6 ||
            Math.Abs((outAngles[0] - outAngles[2]) - RadialFanPlanner.FanStepRad) > 1e-6)
            throw new Exception("Los slots del abanico monótono debían quedar a paso constante.");
    }

    // Un solo radio conserva su rayo radial natural — sin abanico.
    private static void RunSingleMemberCase()
    {
        var dirs = RadialFanPlanner.PlanDirections(new[] { Math.PI / 4 }, new[] { 2.0 });
        AssertAngle(dirs[0], Math.PI / 4, "un solo radio debía salir por su rayo natural");
    }

    // Radios del mismo orden (ninguna pareja contigua supera FamilyRatio): el reparto debe ser
    // EXACTAMENTE el histórico — mayor a un extremo, paso FanStepRad, simétrico sobre la media.
    private static void RunSingleFamilyRegressionCase()
    {
        var radii = new[] { 5.0, 4.0, 3.0 };
        var dirs = RadialFanPlanner.PlanDirections(new[] { 0.0, 0.0, 0.0 }, radii);

        AssertAngle(dirs[0], -RadialFanPlanner.FanStepRad, "el radio mayor debía ir al extremo del abanico");
        AssertAngle(dirs[1], 0.0, "el radio medio debía quedar en la dirección media");
        AssertAngle(dirs[2], +RadialFanPlanner.FanStepRad, "el radio menor debía ir al otro extremo");
    }

    // Un salto de tamaño > FamilyRatio abre familia nueva con sector propio: entre el sector de
    // los grandes y el de los pequeños debe quedar al menos FamilySeparationRad de separación.
    private static void RunFamilySeparationCase()
    {
        var radii = new[] { 10.0, 1.0, 0.8 };
        var dirs = RadialFanPlanner.PlanDirections(new[] { 0.0, 0.0, 0.0 }, radii);

        var big    = Math.Atan2(dirs[0].Y, dirs[0].X);
        var small1 = Math.Atan2(dirs[1].Y, dirs[1].X);
        var small2 = Math.Atan2(dirs[2].Y, dirs[2].X);

        // La familia pequeña queda unida (paso normal) y separada de la grande por el hueco.
        if (Math.Abs(Math.Abs(small2 - small1) - RadialFanPlanner.FanStepRad) > 1e-6)
            throw new Exception("Los dos radios pequeños debían abanicarse con el paso normal dentro de su familia.");

        var gapToFamily = Math.Min(Math.Abs(big - small1), Math.Abs(big - small2));
        if (gapToFamily < RadialFanPlanner.FamilySeparationRad - 1e-6)
            throw new Exception($"El radio grande debía quedar a ≥{RadialFanPlanner.FamilySeparationRad} rad de la familia pequeña (quedó a {gapToFamily:F2}).");
    }

    private static void AssertAngle((double X, double Y) dir, double expected, string message)
    {
        var angle = Math.Atan2(dir.Y, dir.X);
        if (Math.Abs(angle - expected) > 1e-6)
            throw new Exception($"{message} (esperado {expected:F3} rad, obtenido {angle:F3}).");
    }
}
