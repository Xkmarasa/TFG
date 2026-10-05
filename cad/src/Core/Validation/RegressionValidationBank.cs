using InventorDrawingAutomation.Core.Quality;

namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Banco 1 — Regression Test Bank (v2 §4): el banco maduro que YA existe. Este adaptador NO
/// reimplementa nada — traduce una <see cref="BaselineComparison"/> (producida por
/// <see cref="QualityBaseline"/> / <c>QualityBaselineFile</c>, Nivel 3 de plan_preubas.md) al
/// vocabulario común del framework, para que el veredicto de regresión aparezca junto a los de
/// los demás bancos en un único <see cref="ValidationReport"/>. Regresión → Fail; mejora/igual →
/// Pass; plano del banco AUSENTE en la corrida → Fail (el banco debe generarse entero).
/// </summary>
public sealed class RegressionValidationBank
{
    public string Name => "Regression";

    public ValidationBankReport From(BaselineComparison comparison)
    {
        var findings = new List<ValidationFinding>();

        foreach (var r in comparison.Results)
        {
            var outcome = r.Verdict == BaselineVerdict.Regresion ? ValidationOutcome.Fail : ValidationOutcome.Pass;
            findings.Add(new ValidationFinding(Name, r.DrawingName, "Verdict",
                "Igual/Mejora", r.Verdict.ToString(), outcome,
                $"score {r.ActualScore}/{r.ExpectedScore}, errores {r.ActualErrors}/{r.MaxErrors}, warnings {r.ActualWarnings}/{r.MaxWarnings}"));
        }

        foreach (var missing in comparison.MissingDrawings)
            findings.Add(new ValidationFinding(Name, missing, "Presencia",
                "presente", "ausente", ValidationOutcome.Fail,
                "plano del banco no generado en la corrida"));

        return new ValidationBankReport(Name, findings);
    }
}
