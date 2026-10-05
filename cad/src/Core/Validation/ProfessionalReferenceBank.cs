using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Caso del banco de referencia profesional (v2 Banco 5): el vector del plano GENERADO frente al
/// del plano del DELINEANTE del mismo caso, más el coste máximo tolerado. Un coste por debajo del
/// umbral = el sistema se parece lo suficiente al profesional.
/// </summary>
public sealed record ProfessionalCase(
    string Name,
    FeatureVector Generated,
    FeatureVector Reference,
    double MaxCost,
    SimilarityWeights? Weights = null);

/// <summary>
/// Banco 5 — Professional Reference Bank (v2 §8): compara el resultado del sistema con planos de
/// delineantes profesionales. La parte que HOY es real —comparar por VECTOR DE CARACTERÍSTICAS
/// vía <see cref="SimilarityEngine"/> sobre la biblioteca de 227— se valida aquí (dominio puro
/// una vez extraídos los vectores). La parte que el v2 pide de comparar DECISIONES por metadatos
/// (`expected.plan.json` del plano profesional) NO existe todavía: no hay esos metadatos, así que
/// esa comprobación se marcaría Skip. Extraer los vectores de los .idw profesionales SÍ exige
/// Inventor (`--features`), por eso este banco recibe los vectores ya extraídos, no los .idw.
/// </summary>
public sealed class ProfessionalReferenceBank : IValidationBank<ProfessionalCase>
{
    public string Name => "ProfessionalReference";

    public ValidationBankReport Run(IReadOnlyList<ProfessionalCase> cases)
    {
        var findings = new List<ValidationFinding>();
        foreach (var c in cases)
        {
            var result = SimilarityEngine.Compare(c.Reference, c.Generated, c.Weights);
            findings.Add(result.TotalCost <= c.MaxCost
                ? new ValidationFinding(Name, c.Name, "SimilarityCost", $"≤{c.MaxCost:F1}", result.TotalCost.ToString("F1"),
                    ValidationOutcome.Pass, "suficientemente parecido al plano profesional")
                : new ValidationFinding(Name, c.Name, "SimilarityCost", $"≤{c.MaxCost:F1}", result.TotalCost.ToString("F1"),
                    ValidationOutcome.Fail, "se aleja demasiado del estilo del delineante"));
        }
        return new ValidationBankReport(Name, findings);
    }
}
