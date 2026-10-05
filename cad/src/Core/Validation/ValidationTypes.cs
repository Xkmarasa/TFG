namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Veredicto de una comprobación de validación (Validation Framework v2, plan_preubas.md §8).
/// <see cref="Skip"/> NO es un fallo: marca una comprobación que hoy no se puede ejecutar porque
/// depende de una corrida en Inventor o de una capacidad aún no implementada — se cuenta aparte
/// para que un banco "verde" no esconda cobertura pendiente.
/// </summary>
public enum ValidationOutcome { Pass, Fail, Skip }

/// <summary>
/// Un hallazgo de validación: qué banco, qué caso, qué propiedad se comprobó, qué se esperaba y
/// qué salió. Inmutable. La granularidad es una PROPIEDAD de un caso (no un caso entero): un caso
/// puede producir varios hallazgos.
/// </summary>
public sealed record ValidationFinding(
    string Bank,
    string Case,
    string Property,
    string Expected,
    string Actual,
    ValidationOutcome Outcome,
    string Message);

/// <summary>
/// Informe de UN banco de validación: sus hallazgos + los recuentos derivados y las métricas por
/// capa que pide el v2 (§15). <see cref="Accuracy"/> = Pass / (Pass+Fail) — los Skip NO cuentan
/// en el denominador (no penalizan lo que aún no se puede probar). <see cref="Passed"/> es true
/// solo si no hay ningún Fail (los Skip no tumban el banco, pero se reportan).
/// </summary>
public sealed record ValidationBankReport(string Bank, IReadOnlyList<ValidationFinding> Findings)
{
    public int PassCount => Findings.Count(f => f.Outcome == ValidationOutcome.Pass);
    public int FailCount => Findings.Count(f => f.Outcome == ValidationOutcome.Fail);
    public int SkipCount => Findings.Count(f => f.Outcome == ValidationOutcome.Skip);

    public bool Passed => FailCount == 0;

    /// <summary>Aciertos sobre lo REALMENTE evaluado (Pass+Fail). 1,0 si no había nada evaluable
    /// (solo Skip) — un banco sin casos ejecutables no es un banco "suspendido", es uno pendiente.</summary>
    public double Accuracy
    {
        get
        {
            var evaluated = PassCount + FailCount;
            return evaluated == 0 ? 1.0 : (double)PassCount / evaluated;
        }
    }

    public string Summary() =>
        $"[{Bank}] {(Passed ? "OK" : "FALLO")} — {PassCount} pass, {FailCount} fail, {SkipCount} skip " +
        $"(accuracy {Accuracy:P0}).";
}

/// <summary>
/// Informe GLOBAL del framework (v2 §13/§16): agrega los informes de cada banco. El sistema pasa
/// solo si TODOS los bancos pasan; los Skip se suman aparte para visibilizar la deuda.
/// </summary>
public sealed record ValidationReport(IReadOnlyList<ValidationBankReport> Banks)
{
    public bool Passed => Banks.All(b => b.Passed);
    public int TotalPass => Banks.Sum(b => b.PassCount);
    public int TotalFail => Banks.Sum(b => b.FailCount);
    public int TotalSkip => Banks.Sum(b => b.SkipCount);

    public string ToText()
    {
        var lines = Banks.Select(b => "  " + b.Summary());
        return $"Validation Framework — {(Passed ? "TODO OK" : "HAY FALLOS")} " +
               $"({TotalPass} pass, {TotalFail} fail, {TotalSkip} skip)\n" +
               string.Join("\n", lines);
    }
}

/// <summary>
/// Contrato de un banco que valida a partir de casos ya cargados en memoria (dominio puro, sin
/// Inventor). Cada banco valida UNA responsabilidad (v2 §3). Los bancos que dependen de una
/// corrida en Inventor no implementan esto — exponen su propio harness gateado.
/// </summary>
/// <typeparam name="TCase">El tipo de caso que este banco consume.</typeparam>
public interface IValidationBank<in TCase>
{
    string Name { get; }
    ValidationBankReport Run(IReadOnlyList<TCase> cases);
}
