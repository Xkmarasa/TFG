using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Rules;

namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Caso del banco de planificación (v2 Banco 3): un tipo de documento y las decisiones
/// documentales que se esperan del <see cref="DocumentPlanner"/> — sin Layout todavía, solo que
/// el planner decide bien. El perfil se selecciona con <see cref="PlaneProfileSelector"/>, igual
/// que en la generación real.
/// </summary>
public sealed record PlanningCase(
    PlaneDocumentKind Kind,
    bool ExpectMigrateDetails,
    bool ExpectReserveBom);

/// <summary>
/// Banco 3 — Planning Test Bank (v2 §6): valida que el Planner toma las decisiones documentales
/// correctas (qué migrar a detalle, si reserva BOM…) ANTES de cualquier Layout. Dominio puro.
/// </summary>
public sealed class PlanningValidationBank : IValidationBank<PlanningCase>
{
    public string Name => "Planning";

    public ValidationBankReport Run(IReadOnlyList<PlanningCase> cases)
    {
        var findings = new List<ValidationFinding>();
        foreach (var c in cases)
        {
            var profile = PlaneProfileSelector.Select(c.Kind);
            var plan = DocumentPlanner.Plan(c.Kind, profile, reserveInfoTable: true);
            var name = c.Kind.ToString();

            findings.Add(Check(name, "MigrateDenseClusters", c.ExpectMigrateDetails, plan.DetailConfig.MigrateDenseClusters));
            findings.Add(Check(name, "ReserveBom", c.ExpectReserveBom, plan.ReserveBom));
        }
        return new ValidationBankReport(Name, findings);
    }

    private ValidationFinding Check(string caseName, string property, bool expected, bool actual) =>
        expected == actual
            ? new ValidationFinding(Name, caseName, property, expected.ToString(), actual.ToString(),
                ValidationOutcome.Pass, "decisión documental correcta")
            : new ValidationFinding(Name, caseName, property, expected.ToString(), actual.ToString(),
                ValidationOutcome.Fail, "el planner decidió distinto de lo esperado");
}
