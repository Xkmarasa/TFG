namespace InventorDrawingAutomation.Core.Quality;

// ─────────────────────────────────────────────────────────────────────────────
//  CONTRATOS del sistema integral de métricas (plan de integración 2026-07-23,
//  86ª-quater, Fase 1). TODO es ADITIVO e Informational: el score oficial
//  (QualityReport.OverallScore), el banco y el umbral 320 NO cambian. Los pesos
//  nacen a 0 (doctrina D7: solo la medida los fija). Ninguna métrica ausente se
//  representa como 0 — para eso existe MetricStatus.NotAvailable.
// ─────────────────────────────────────────────────────────────────────────────

public enum MetricDirection { HigherIsBetter, LowerIsBetter, TargetRange }

public enum MetricScope
{
    Technical, Documentation, Adp, Dso, Dimensioning,
    Presentation, Professional, Runtime,
}

public enum MetricStatus { Available, NotAvailable, NotApplicable, Unreliable }

/// <summary><c>InformationalCandidateGate</c>: hallazgo de la tabla de hard gates del plan cuyo
/// DETECTOR aún no demostró fiabilidad (falsos positivos) — se observa, jamás bloquea.</summary>
public enum MetricPolicy { Informational, InformationalCandidateGate, Weighted, HardGate }

/// <summary>Contexto del plano evaluado (plan §3.3). <c>Purpose</c>: "comercial"/"montaje"/
/// "desconocido" (frontera proposito_montaje). Family vacía = sin clasificar (no "global").</summary>
public sealed record QualityContext(
    string Family,
    string Purpose,
    string DocumentKind,
    string SheetFormat,
    double SheetUsableWidthMm,
    double SheetUsableHeightMm,
    int ViewCount,
    int DimensionCount);

/// <summary>Resultado de UNA métrica. <c>RawValue</c>/<c>NormalizedValue</c> son null cuando
/// <c>Status</c> ≠ Available (nunca 0). <c>Confidence</c> ∈ [0,1]: contribución ponderada =
/// weight × distancia × confidence — confianza 0 no aporta coste ni puede decidir.</summary>
public sealed record QualityMetricResult
{
    public required string MetricId { get; init; }
    public required string SchemaVersion { get; init; }
    public double? RawValue { get; init; }
    public double? NormalizedValue { get; init; }
    public double Weight { get; init; }
    public double Confidence { get; init; } = 1.0;
    public MetricDirection Direction { get; init; }
    public MetricScope Scope { get; init; }
    public MetricStatus Status { get; init; } = MetricStatus.Available;
    public required string EvidenceRef { get; init; }

    /// <summary>Contribución al coste (plan §7.2): 0 si no hay valor, peso o confianza. La
    /// normalización de la distancia es responsabilidad del que compara (aquí se protege el
    /// invariante "ausente/no-aplicable/confianza-0 no puntúan").</summary>
    public double Contribution(double normalizedDistance) =>
        Status == MetricStatus.Available ? Weight * normalizedDistance * Confidence : 0.0;
}

/// <summary>Un hallazgo con nombre estable (hard gates candidatos, desviaciones del auditor…).</summary>
public sealed record QualityFinding(string Id, MetricPolicy Policy, string Message);

/// <summary>Referencia de evidencia: clave lógica → ruta RELATIVA o clave de Estadística.
/// Nunca objetos COM (regla §2.2).</summary>
public sealed record QualityEvidence(string Key, string Reference);

/// <summary>Versionado obligatorio (plan §4): cualquier cambio de definición/peso/referencia
/// incrementa SU versión — el comparador rechaza corridas incompatibles.</summary>
public sealed record QualityVersionStamp(
    string MetricSchemaVersion,
    string WeightSetVersion,
    string ReferenceLibraryVersion,
    string QualityRulesVersion,
    string AdpVersion,
    string DsoVersion,
    string DimensioningEngineVersion,
    string CalibrationProfileVersion,
    string GeneratorCommit)
{
    /// <summary>Versiones vigentes del primer incremento (86ª-quater). El commit lo aporta el
    /// llamador si lo conoce ("desconocido" no invalida la comparación).</summary>
    public static QualityVersionStamp Current(string generatorCommit = "desconocido") => new(
        MetricSchemaVersion: "1.0.0",
        WeightSetVersion: "0.0.0",            // TODOS los pesos nuevos a 0 (D7)
        ReferenceLibraryVersion: "227-proposito-v1",
        QualityRulesVersion: "86ter",
        AdpVersion: "v1",
        DsoVersion: "v1",
        DimensioningEngineVersion: "86a",
        CalibrationProfileVersion: "por-familia-v1",
        GeneratorCommit: generatorCommit);
}

/// <summary>
/// RESULTADO MULTINIVEL por plano (plan §3.2): envuelve — no sustituye — al QualityReport
/// oficial. Los cinco scores y el coste son INFORMATIVOS (pesos 0.0.0) hasta la calibración de
/// las Fases 6-8; la selección de candidatos sigue siendo lexicográfica (hard gates → regresiones
/// → propósito → familias → coste → claridad), nunca una media que compense fallos.
/// </summary>
public sealed record DrawingQualityResult
{
    public required string DrawingId { get; init; }
    public required QualityVersionStamp Versions { get; init; }
    public required QualityContext Context { get; init; }
    public bool HardGatePassed { get; init; } = true;
    public double TechnicalScore { get; init; }
    public double DocumentationScore { get; init; }
    public double DimensioningScore { get; init; }
    public double PresentationScore { get; init; }
    public double ProfessionalSimilarityScore { get; init; }
    public double CalibrationCost { get; init; }
    public required IReadOnlyList<QualityMetricResult> Metrics { get; init; }
    public required IReadOnlyList<QualityFinding> Findings { get; init; }
    public required IReadOnlyList<QualityEvidence> Evidence { get; init; }
}
