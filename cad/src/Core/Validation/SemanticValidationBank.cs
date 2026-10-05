using InventorDrawingAutomation.Core.Models;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Caso del banco semántico (v2 Banco 2): un componente y lo que se espera que la Semántica del
/// Producto comprenda de él. Hoy solo el MÉTODO DE FABRICACIÓN es verificable (deducible de
/// <see cref="ComponentType"/>). Los campos "Function"/"ReferenceFace"/"PatternType" de los
/// ejemplos del v2 se dejan como <see cref="ExpectFunctionSupported"/> = false: el motor aún no
/// los calcula (no hay reconocimiento de features), así que su comprobación se marca Skip, no
/// Fail — no se suspende al sistema por lo que todavía no sabe hacer.
/// </summary>
public sealed record SemanticCase(
    ComponentType Input,
    ManufacturingMethod ExpectedMethod,
    bool ExpectFunctionSupported = false);

/// <summary>
/// Banco 2 — Semantic Test Bank (v2 §5): valida que el sistema COMPRENDE el producto, sin generar
/// planos ni tocar Inventor. Hoy cubre la parte con señal real (método de fabricación desde el
/// tipo); la comprensión de función/zonas/superficies queda Skip hasta que existan esos motores.
/// </summary>
public sealed class SemanticValidationBank : IValidationBank<SemanticCase>
{
    public string Name => "Semantic";

    public ValidationBankReport Run(IReadOnlyList<SemanticCase> cases)
    {
        var findings = new List<ValidationFinding>();
        foreach (var c in cases)
        {
            var info = ProductSemanticEngine.Describe(c.Input);
            var name = c.Input.ToString();

            findings.Add(info.ManufacturingMethod == c.ExpectedMethod
                ? new ValidationFinding(Name, name, "ManufacturingMethod",
                    c.ExpectedMethod.ToString(), info.ManufacturingMethod.ToString(),
                    ValidationOutcome.Pass, "método de fabricación correcto")
                : new ValidationFinding(Name, name, "ManufacturingMethod",
                    c.ExpectedMethod.ToString(), info.ManufacturingMethod.ToString(),
                    ValidationOutcome.Fail, "método de fabricación inesperado"));

            // Función/zonas: capacidad no implementada — Skip explícito (v2 §5, honesto).
            if (c.ExpectFunctionSupported)
                findings.Add(new ValidationFinding(Name, name, "Function", "(soportada)", "(no implementada)",
                    ValidationOutcome.Skip, "el motor aún no infiere función/zonas de pieza"));
        }
        return new ValidationBankReport(Name, findings);
    }
}
