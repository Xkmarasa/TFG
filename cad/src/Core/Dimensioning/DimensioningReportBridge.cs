using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>
/// Puente ADN/redundancia → informe de calidad (siguientes.txt, hoja de ruta paso 4): vuelca en
/// las ESTADÍSTICAS del <c>.quality.txt</c> el ADN de acotación de la hoja terminada
/// (<c>adn_acotacion</c>) y los avisos del asesor de redundancia (<c>redundancia_avisos</c> +
/// <c>redundancia_N</c>). Mismo contrato que <c>SemanticReportBridge</c>/
/// <c>CalibrationReportBridge</c>: observaciones, NUNCA incidencias — el score no cambia y no se
/// pisan claves existentes. Puro.
/// </summary>
public static class DimensioningReportBridge
{
    /// <summary>Máximo de hallazgos de redundancia volcados con clave propia (el recuento total
    /// va siempre en <c>redundancia_avisos</c>).</summary>
    public const int MaxFindings = 3;

    public static void ApplyTo(QualityReport report, SheetSnapshot snapshot)
    {
        var dna = DimensioningDnaExtractor.Extract(snapshot);
        if (!report.Statistics.ContainsKey("adn_acotacion"))
            report.Statistics["adn_acotacion"] = dna.Summary();

        // Firma de decisión (PLAN_EVOLUCION_DELINEANTE_VIRTUAL F9): mismo contrato de observación.
        var firma = Draftsman.DecisionSignatureExtractor.Extract(snapshot);
        if (!report.Statistics.ContainsKey("firma_decision"))
            report.Statistics["firma_decision"] = firma.Summary();

        var findings = RedundancyAdvisor.Analyze(snapshot);
        if (!report.Statistics.ContainsKey("redundancia_avisos"))
            report.Statistics["redundancia_avisos"] = findings.Count.ToString();
        for (var i = 0; i < findings.Count && i < MaxFindings; i++)
        {
            var key = $"redundancia_{i + 1}";
            if (!report.Statistics.ContainsKey(key))
                report.Statistics[key] = $"[{findings[i].Rule}] {findings[i].Message}";
        }
    }
}
