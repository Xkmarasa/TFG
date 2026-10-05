namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Colección de casos de los bancos de DOMINIO PURO (los que corren sin Inventor). Cada lista es
/// opcional (null/vacía = ese banco no aporta casos en esta ejecución). Los bancos que exigen
/// corrida (Regression sobre una corrida real, Professional Reference con vectores extraídos de
/// .idw, Calibration ejecutando perfiles) se agregan aparte con <see cref="ValidationFramework.With"/>.
/// </summary>
public sealed record ValidationSuite(
    IReadOnlyList<SemanticCase>? Semantic = null,
    IReadOnlyList<PlanningCase>? Planning = null,
    IReadOnlyList<DecisionCase>? Decision = null,
    IReadOnlyList<LayoutCase>? Layout = null);

/// <summary>
/// Orquestador del Validation Framework v2 (plan_preubas.md §8): corre los bancos de dominio puro
/// de una <see cref="ValidationSuite"/> y agrega sus informes en un único
/// <see cref="ValidationReport"/> — el "ejecutar todos los bancos" del §13/§14 para la parte que
/// no necesita Inventor. Los informes de bancos gateados (regresión de una corrida real, etc.) se
/// añaden con <see cref="With"/>.
/// </summary>
public static class ValidationFramework
{
    public static ValidationReport RunPureDomain(ValidationSuite suite)
    {
        var banks = new List<ValidationBankReport>();

        if (suite.Semantic is { Count: > 0 })
            banks.Add(new SemanticValidationBank().Run(suite.Semantic));
        if (suite.Planning is { Count: > 0 })
            banks.Add(new PlanningValidationBank().Run(suite.Planning));
        if (suite.Decision is { Count: > 0 })
            banks.Add(new DecisionValidationBank().Run(suite.Decision));
        if (suite.Layout is { Count: > 0 })
            banks.Add(new LayoutValidationBank().Run(suite.Layout));

        return new ValidationReport(banks);
    }

    /// <summary>Añade el informe de un banco gateado (p.ej. el de regresión sobre una corrida real,
    /// producido por <see cref="RegressionValidationBank"/>) al informe global.</summary>
    public static ValidationReport With(this ValidationReport report, ValidationBankReport extraBank) =>
        new(report.Banks.Append(extraBank).ToList());
}
