namespace InventorDrawingAutomation.Core.Validation;

/// <summary>Medición agregada de UNA evaluación de auto-calibración (una carpeta eval_NN):
/// score medio de sus planos y solapes de texto medios de sus vectores.</summary>
public sealed record CalibrationEvalMeasurement(
    string EvalName, double AverageScore, double AverageOverlaps, int PlanCount);

/// <summary>
/// ADAPTADOR del Banco 7 Calibration (D3, 90ª): convierte las evaluaciones YA MEDIDAS de una
/// corrida de auto-calibración (las carpetas eval_NN con sus .quality.txt y *.features.csv) en
/// los <see cref="CalibrationCase"/> que el banco compara. Semántica: la PRIMERA evaluación es
/// el punto VIGENTE (el optimizador siempre arranca desde los vigentes) y el CANDIDATO es la
/// MEJOR de las posteriores (mayor score medio; desempate: menos solapes, después el nombre) —
/// el punto que la calibración adoptaría. Un caso por corrida: el banco juzga LA ADOPCIÓN, no
/// las 70 evaluaciones intermedias. Puro y determinista; la LECTURA de los ficheros la hace la
/// capa App/Infrastructure (aquí solo agregados).
/// </summary>
public static class CalibrationRunAdapter
{
    public static IReadOnlyList<CalibrationCase> BuildCases(
        string runName, IReadOnlyList<CalibrationEvalMeasurement> evals)
    {
        // Orden estable por nombre (eval_01, eval_02… — el orden real de la búsqueda).
        var ordered = evals
            .Where(e => e.PlanCount > 0)
            .OrderBy(e => e.EvalName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (ordered.Count < 2) return Array.Empty<CalibrationCase>();

        var baseline = ordered[0];
        var candidate = ordered
            .Skip(1)
            .OrderByDescending(e => e.AverageScore)
            .ThenBy(e => e.AverageOverlaps)
            .ThenBy(e => e.EvalName, StringComparer.OrdinalIgnoreCase)
            .First();

        return new[]
        {
            new CalibrationCase(
                $"{runName}: {baseline.EvalName} (vigente) → {candidate.EvalName} (mejor candidato)",
                new CalibrationMeasurement(baseline.EvalName, baseline.AverageScore, baseline.AverageOverlaps),
                new CalibrationMeasurement(candidate.EvalName, candidate.AverageScore, candidate.AverageOverlaps)),
        };
    }
}
