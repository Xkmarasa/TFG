using InventorDrawingAutomation.Core.Validation;

namespace InventorDrawingAutomation.Core.Tests;

/// <summary>D3 (90ª): el adaptador que activa el Banco 7 Calibration sobre corridas eval_NN.</summary>
internal static class CalibrationRunAdapterTests
{
    public static void Run()
    {
        AdopcionQueMejora();
        AdopcionQueEmpeora();
        CasosDegenerados();
        Console.WriteLine("Pruebas del adaptador del Banco 7 Calibration (D3): OK");
    }

    private static CalibrationEvalMeasurement E(string name, double score, double overlaps, int planos = 24) =>
        new(name, score, overlaps, planos);

    private static void AdopcionQueMejora()
    {
        var cases = CalibrationRunAdapter.BuildCases("20260727_225300", new[]
        {
            E("eval_01", 94.0, 2.0),   // vigente
            E("eval_02", 93.0, 1.0),
            E("eval_03", 96.5, 1.5),   // mejor candidato
            E("eval_04", 96.5, 3.0),   // mismo score, más solapes → pierde el desempate
        });

        if (cases.Count != 1)
            throw new Exception("Debía salir UN caso por corrida (el banco juzga la adopción).");
        if (!cases[0].Name.Contains("eval_01") || !cases[0].Name.Contains("eval_03"))
            throw new Exception($"Vigente eval_01 y candidato eval_03 (desempate por solapes): {cases[0].Name}");

        var report = new CalibrationValidationBank().Run(cases);
        if (report.Findings.Any(f => f.Outcome == ValidationOutcome.Fail))
            throw new Exception("Candidato que mantiene-o-mejora no debía fallar el banco.");
    }

    private static void AdopcionQueEmpeora()
    {
        var cases = CalibrationRunAdapter.BuildCases("run", new[]
        {
            E("eval_01", 96.0, 1.0),
            E("eval_02", 92.0, 4.0), // única candidata, peor en todo
        });
        var report = new CalibrationValidationBank().Run(cases);
        if (!report.Findings.Any(f => f.Outcome == ValidationOutcome.Fail))
            throw new Exception("Candidato peor que el vigente debía fallar (mantener-o-mejorar).");
    }

    private static void CasosDegenerados()
    {
        if (CalibrationRunAdapter.BuildCases("run", new[] { E("eval_01", 95, 1) }).Count != 0)
            throw new Exception("Con una sola evaluación no hay pareja que juzgar.");
        if (CalibrationRunAdapter.BuildCases("run", new[]
            { E("eval_01", 95, 1), E("eval_02", 0, 0, planos: 0) }).Count != 0)
            throw new Exception("Una evaluación sin planos no es candidata (no se juzga contra vacío).");
    }
}
