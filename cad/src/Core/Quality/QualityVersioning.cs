namespace InventorDrawingAutomation.Core.Quality;

/// <summary>Veredicto de comparabilidad entre dos corridas/resultados (plan §4).</summary>
public sealed record CompatibilityVerdict(bool Compatible, IReadOnlyList<string> Reasons)
{
    public static readonly CompatibilityVerdict Ok = new(true, Array.Empty<string>());
}

/// <summary>
/// Comparador de versionado (plan §4): dos resultados solo son comparables métrica a métrica si
/// comparten esquema, pesos y biblioteca de referencia. Un commit distinto NO invalida (es
/// informativo); el resto de campos sí. El consumidor debe RECHAZAR o marcar Incompatible —
/// nunca comparar en silencio.
/// </summary>
public static class QualityCompatibilityChecker
{
    public static CompatibilityVerdict Check(QualityVersionStamp a, QualityVersionStamp b)
    {
        var reasons = new List<string>();
        void Need(string field, string va, string vb)
        {
            if (!string.Equals(va, vb, StringComparison.Ordinal))
                reasons.Add($"{field}: '{va}' ≠ '{vb}'");
        }

        Need("MetricSchemaVersion", a.MetricSchemaVersion, b.MetricSchemaVersion);
        Need("WeightSetVersion", a.WeightSetVersion, b.WeightSetVersion);
        Need("ReferenceLibraryVersion", a.ReferenceLibraryVersion, b.ReferenceLibraryVersion);
        Need("QualityRulesVersion", a.QualityRulesVersion, b.QualityRulesVersion);

        return reasons.Count == 0 ? CompatibilityVerdict.Ok : new CompatibilityVerdict(false, reasons);
    }
}

/// <summary>
/// EVALUADOR DE HARD GATES (plan §5.1): estructura lista, SIN NINGÚN gate activo — todos los
/// detectores actuales son <see cref="MetricPolicy.InformationalCandidateGate"/> (su fiabilidad
/// frente a falsos positivos no está demostrada; promoción = Fase 8 con decisión registrada).
/// Cuando exista un gate ACTIVO y falle: HardGatePassed=false y coste = +∞ (no compensable,
/// candidato NO adoptable). Una métrica con confianza &lt; su mínima jamás activa un gate sola.
/// </summary>
public static class HardGateEvaluator
{
    public sealed record HardGateResult(bool Passed, double CostOverride, IReadOnlyList<QualityFinding> Findings);

    public static HardGateResult Evaluate(IReadOnlyList<QualityFinding> findings)
    {
        // Solo los hallazgos con política HardGate ACTIVA bloquean. Hoy no existe ninguno:
        // los candidatos (InformationalCandidateGate) se listan pero Passed sigue true.
        var active = findings.Where(f => f.Policy == MetricPolicy.HardGate).ToList();
        return active.Count == 0
            ? new HardGateResult(true, 0.0, findings)
            : new HardGateResult(false, double.PositiveInfinity, findings);
    }
}
