using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Caso del banco de decisiones (v2 Banco 6): una SITUACIÓN (las cotas de un plano) y las
/// acciones que el sistema debería recomendar ante ella. Es el banco que el v2 destaca como el
/// que permite evolucionar el Motor Experto sin generar planos completos — y el que hoy se puede
/// construir de verdad, porque opera sobre motores que YA existen
/// (<see cref="SemanticRelationshipEngine"/> → <see cref="SemanticRecommendationEngine"/>).
///
/// <see cref="ExpectedActions"/> son las acciones esperadas (p.ej. "Agrupar patrón"). Las
/// decisiones que el v2 menciona pero que HOY decide el Layout, no la semántica (densidad→detalle,
/// oculto→sección), se declaran con <see cref="LayoutOwnedActions"/> y se marcan Skip: no son de
/// esta capa todavía.
/// </summary>
public sealed record DecisionCase(
    string Name,
    IReadOnlyList<DimensionMetadata> Dimensions,
    IReadOnlyList<string> ExpectedActions,
    IReadOnlyList<string>? LayoutOwnedActions = null);

/// <summary>
/// Banco 6 — Decision Test Bank (v2 §9): valida el razonamiento situación→decisión sobre la
/// semántica de cotas, sin Inventor. Dominio puro y determinista.
/// </summary>
public sealed class DecisionValidationBank : IValidationBank<DecisionCase>
{
    public string Name => "Decision";

    public ValidationBankReport Run(IReadOnlyList<DecisionCase> cases)
    {
        var findings = new List<ValidationFinding>();
        foreach (var c in cases)
        {
            var relationships = SemanticRelationshipEngine.Discover(c.Dimensions);
            var actions = SemanticRecommendationEngine.Recommend(relationships)
                .Select(r => r.Action).Distinct().ToHashSet();

            foreach (var expected in c.ExpectedActions)
                findings.Add(actions.Contains(expected)
                    ? new ValidationFinding(Name, c.Name, expected, expected, "presente",
                        ValidationOutcome.Pass, "decisión esperada tomada")
                    : new ValidationFinding(Name, c.Name, expected, expected, "ausente",
                        ValidationOutcome.Fail, "el sistema no recomendó la decisión esperada"));

            // Acciones que hoy pertenecen al Layout, no a la semántica — Skip explícito.
            foreach (var deferred in c.LayoutOwnedActions ?? Array.Empty<string>())
                findings.Add(new ValidationFinding(Name, c.Name, deferred, deferred, "(decide el Layout)",
                    ValidationOutcome.Skip, "decisión aún en el Layout, no en la semántica (v2 Fase 5)"));
        }
        return new ValidationBankReport(Name, findings);
    }
}
