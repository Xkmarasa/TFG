namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Medición agregada de un perfil de calibración sobre un conjunto (v2 Banco 7): el resultado ya
/// medido de correr ese perfil. GENERAR estas mediciones exige corridas en Inventor
/// (`--auto-calibrar`/`--banco`) — por eso el banco las recibe YA medidas: su responsabilidad es
/// COMPARAR perfiles de forma reproducible, no ejecutarlos.
/// </summary>
public sealed record CalibrationMeasurement(string Profile, double AverageScore, double AverageOverlaps);

/// <summary>Caso del banco de calibración: un perfil BASE (el vigente) y un CANDIDATO medidos
/// sobre el mismo conjunto. El candidato debe MANTENER O MEJORAR (misma disciplina que el banco
/// de regresión: nunca empeora).</summary>
public sealed record CalibrationCase(string Name, CalibrationMeasurement Baseline, CalibrationMeasurement Candidate);

/// <summary>
/// Banco 7 — Calibration Test Bank (v2 §10): evalúa si un perfil candidato mejora al vigente sobre
/// el mismo conjunto, sin empeorar. Dominio puro sobre mediciones ya obtenidas — la obtención de
/// esas mediciones (correr cada perfil) es el paso gateado a corrida.
/// </summary>
public sealed class CalibrationValidationBank : IValidationBank<CalibrationCase>
{
    public string Name => "Calibration";

    public ValidationBankReport Run(IReadOnlyList<CalibrationCase> cases)
    {
        var findings = new List<ValidationFinding>();
        foreach (var c in cases)
        {
            // Score: el candidato no debe puntuar por debajo del vigente (mantener-o-mejorar).
            findings.Add(c.Candidate.AverageScore >= c.Baseline.AverageScore
                ? new ValidationFinding(Name, c.Name, "AverageScore",
                    $"≥{c.Baseline.AverageScore:F1}", c.Candidate.AverageScore.ToString("F1"),
                    ValidationOutcome.Pass, "el candidato mantiene o mejora el score")
                : new ValidationFinding(Name, c.Name, "AverageScore",
                    $"≥{c.Baseline.AverageScore:F1}", c.Candidate.AverageScore.ToString("F1"),
                    ValidationOutcome.Fail, "el candidato empeora el score"));

            // Solapes: no debe aumentarlos.
            findings.Add(c.Candidate.AverageOverlaps <= c.Baseline.AverageOverlaps
                ? new ValidationFinding(Name, c.Name, "AverageOverlaps",
                    $"≤{c.Baseline.AverageOverlaps:F1}", c.Candidate.AverageOverlaps.ToString("F1"),
                    ValidationOutcome.Pass, "el candidato no aumenta los solapes")
                : new ValidationFinding(Name, c.Name, "AverageOverlaps",
                    $"≤{c.Baseline.AverageOverlaps:F1}", c.Candidate.AverageOverlaps.ToString("F1"),
                    ValidationOutcome.Fail, "el candidato aumenta los solapes"));
        }
        return new ValidationBankReport(Name, findings);
    }
}
