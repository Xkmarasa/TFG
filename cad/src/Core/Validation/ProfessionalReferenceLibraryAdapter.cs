using InventorDrawingAutomation.Core.Calibration;

namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// CABLEADO del Banco 5 (<see cref="ProfessionalReferenceBank"/>) a la BIBLIOTECA del delineante
/// (67ª): convierte "vectores de una corrida generada + <c>calibracion-referencias.csv</c> (los
/// 227 planos acotados a mano)" en los <see cref="ProfessionalCase"/> que el banco consume.
/// Empareja con la MISMA política que la auto-calibración: nombre exacto primero y, si no,
/// similitud ESTRUCTURAL (<see cref="ReferenceLibrary.FindNearest"/>); un plano sin referencia
/// razonable se marca Skip — no debe puntuar contra una cualquiera. Dominio puro: los vectores
/// llegan ya extraídos (cada corrida emite sus <c>*.features.csv</c>; los de la biblioteca
/// salieron de <c>--referencias-crear</c>). No reimplementa nada: emparejar es de
/// <see cref="ReferenceLibrary"/>, puntuar es de <see cref="SimilarityEngine"/> vía el banco.
/// </summary>
public static class ProfessionalReferenceLibraryAdapter
{
    /// <summary>
    /// Umbral de coste por defecto — A2 RE-MEDIDO (87ª-terdecies, 2026-07-27) sobre la corrida
    /// `20260724_125403` contra la BIBLIOTECA REGENERADA (v20260724, con `adn_*`/`decision_*`
    /// puntuando): los 24 planos suben a 22,8-424,9 (peores: P006 424,9 · P021 360,4 · P015 355,9)
    /// — 440 = peor caso aceptado + margen (~3%, mismo criterio que el 320 histórico medido sobre
    /// `20260722_072308` con la biblioteca vieja, peor caso 311,0). El estado ACEPTADO pasa entero
    /// y una desviación de estilo mayor que la peor aceptada dispara Fail. Acercarlo a 0 es el
    /// trabajo de calibración (Nivel 4), no de este gate. Ajustable por corrida con `--umbral`.
    /// </summary>
    public static double DefaultMaxCost = 440.0;

    /// <summary>Mismo umbral de emparejamiento estructural que la auto-calibración
    /// (`AutoCalibrationMode.MaxContextDistance`): por encima, el plano queda Skip.</summary>
    public static double DefaultMaxContextDistance = 0.75;

    /// <summary>
    /// Ejecuta el banco 5 sobre una corrida: cada vector generado se empareja con su referencia
    /// (nombre exacto o la estructuralmente más cercana) y se puntúa contra
    /// <paramref name="maxCost"/>. Los planos sin referencia razonable aparecen como Skip en el
    /// mismo informe (deuda visible, nunca Pass falso). Determinista: casos en orden alfabético
    /// de plano generado.
    /// </summary>
    public static ValidationBankReport BuildReport(
        ReferenceLibrary library,
        IReadOnlyList<(string DrawingName, FeatureVector Vector)> generated,
        double? maxCost = null,
        SimilarityWeights? weights = null,
        double? maxContextDistance = null)
    {
        var cost = maxCost ?? DefaultMaxCost;
        var maxDistance = maxContextDistance ?? DefaultMaxContextDistance;
        var bank = new ProfessionalReferenceBank();
        var cases = new List<ProfessionalCase>();
        var skips = new List<ValidationFinding>();

        foreach (var (name, vector) in generated.OrderBy(g => g.DrawingName, StringComparer.OrdinalIgnoreCase))
        {
            var byName = library.TryGetByName(name);
            if (byName != null)
            {
                cases.Add(new ProfessionalCase($"{name} ↔ {byName.Name} (nombre)", vector, byName.Vector, cost, weights));
                continue;
            }

            var nearest = library.FindNearest(vector, maxDistance);
            if (nearest == null)
            {
                skips.Add(new ValidationFinding(bank.Name, name, "SimilarityCost",
                    FormattableString.Invariant($"≤{cost:F1}"), "(sin referencia)", ValidationOutcome.Skip,
                    FormattableString.Invariant(
                        $"ninguna referencia estructural a distancia ≤{maxDistance:0.##} — no puntúa contra una cualquiera")));
                continue;
            }

            cases.Add(new ProfessionalCase(
                FormattableString.Invariant($"{name} ↔ {nearest.Value.Entry.Name} (d={nearest.Value.Distance:0.00})"),
                vector, nearest.Value.Entry.Vector, cost, weights));
        }

        var report = bank.Run(cases);
        return skips.Count == 0
            ? report
            : new ValidationBankReport(bank.Name, report.Findings.Concat(skips).ToList());
    }
}
