using InventorDrawingAutomation.Core.Calibration;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Validation;

/// <summary>
/// Umbrales pass/fail de calidad ESPACIAL de una hoja (v2 Banco 4). Solo restricciones que un
/// buen layout no debe violar nunca — no juzga decisiones documentales (eso es del Planner). Un
/// umbral <see cref="double.NaN"/> desactiva esa comprobación.
/// </summary>
public sealed record LayoutThresholds(
    double MaxTextOverlaps = 0,        // solapes_texto: idealmente 0
    double MaxLeaderCrossings = double.NaN,
    double MinSeparationMm = double.NaN,
    double MinBorderMarginMm = double.NaN)
{
    public static readonly LayoutThresholds Default = new();

    /// <summary>
    /// Umbrales del ESTADO ACEPTADO sobre hojas REALES (67ª), medidos sobre la corrida de
    /// referencia vigente (`20260722_072308`, IDENTICAS con `20260720_113107`): el peor plano
    /// aceptado tiene 3 solapes de texto — el gate honesto es "no peor que lo aceptado", y
    /// bajar de ahí es trabajo de calibración, no de este banco. El resto de métricas ya las
    /// gatea el banco de regresión por plano (aquí serían redundantes o aspiracionales).
    /// </summary>
    public static readonly LayoutThresholds AcceptedReference = new(MaxTextOverlaps: 3);
}

/// <summary>Caso del banco de layout: una hoja ya montada (snapshot) y los umbrales que debe
/// respetar. El snapshot puede ser real (de una corrida) o sintético (en tests): el banco es
/// dominio puro sobre <see cref="FeatureExtractor"/>, no toca Inventor.</summary>
public sealed record LayoutCase(string Name, SheetSnapshot Sheet, LayoutThresholds Thresholds);

/// <summary>
/// Banco 4 — Layout Test Bank (v2 §7): valida EXCLUSIVAMENTE la organización física del plano
/// (solapes, cruces, separación, márgenes) contra umbrales, sin cuestionar al Planner. Reutiliza
/// <see cref="FeatureExtractor"/> (mismas métricas que la calibración) — no reimplementa geometría.
/// </summary>
public sealed class LayoutValidationBank : IValidationBank<LayoutCase>
{
    public string Name => "Layout";

    public ValidationBankReport Run(IReadOnlyList<LayoutCase> cases)
    {
        var findings = new List<ValidationFinding>();
        foreach (var c in cases)
            Check(findings, c.Name, FeatureExtractor.Extract(c.Sheet), c.Thresholds);
        return new ValidationBankReport(Name, findings);
    }

    /// <summary>
    /// Variante sobre VECTORES ya extraídos (67ª): las mismas comprobaciones de umbral sobre los
    /// <c>*.features.csv</c> que cada corrida emite — el banco valida hojas REALES sin reabrir
    /// Inventor. Mismo extractor en origen (`DrawingFeatureExporter`), mismas métricas, mismo
    /// veredicto: solo cambia de dónde llega el vector.
    /// </summary>
    public ValidationBankReport RunOnVectors(
        IReadOnlyList<(string Name, FeatureVector Vector)> cases, LayoutThresholds thresholds)
    {
        var findings = new List<ValidationFinding>();
        foreach (var (name, vector) in cases)
            Check(findings, name, vector, thresholds);
        return new ValidationBankReport(Name, findings);
    }

    private void Check(List<ValidationFinding> findings, string name, FeatureVector vector, LayoutThresholds t)
    {
        AddMax(findings, name, vector, "solapes_texto", t.MaxTextOverlaps);
        AddMax(findings, name, vector, "cruces_leader_aprox", t.MaxLeaderCrossings);
        AddMin(findings, name, vector, "separacion_min_mm", t.MinSeparationMm);
        AddMin(findings, name, vector, "margen_borde_min_mm", t.MinBorderMarginMm);
    }

    private void AddMax(List<ValidationFinding> findings, string caseName, FeatureVector vector,
        string metric, double maxAllowed)
    {
        if (double.IsNaN(maxAllowed)) return;
        if (!vector.TryGet(metric, out var value))
        {
            findings.Add(new ValidationFinding(Name, caseName, metric, $"≤{maxAllowed}", "(sin dato)",
                ValidationOutcome.Skip, "la hoja no emite esta métrica"));
            return;
        }
        findings.Add(value <= maxAllowed
            ? new ValidationFinding(Name, caseName, metric, $"≤{maxAllowed}", value.ToString("F1"),
                ValidationOutcome.Pass, "dentro del umbral")
            : new ValidationFinding(Name, caseName, metric, $"≤{maxAllowed}", value.ToString("F1"),
                ValidationOutcome.Fail, "supera el umbral de layout"));
    }

    private void AddMin(List<ValidationFinding> findings, string caseName, FeatureVector vector,
        string metric, double minRequired)
    {
        if (double.IsNaN(minRequired)) return;
        if (!vector.TryGet(metric, out var value))
        {
            findings.Add(new ValidationFinding(Name, caseName, metric, $"≥{minRequired}", "(sin dato)",
                ValidationOutcome.Skip, "la hoja no emite esta métrica"));
            return;
        }
        findings.Add(value >= minRequired
            ? new ValidationFinding(Name, caseName, metric, $"≥{minRequired}", value.ToString("F1"),
                ValidationOutcome.Pass, "dentro del umbral")
            : new ValidationFinding(Name, caseName, metric, $"≥{minRequired}", value.ToString("F1"),
                ValidationOutcome.Fail, "por debajo del umbral de layout"));
    }
}
