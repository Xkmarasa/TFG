using InventorDrawingAutomation.Core.Layout;
using InventorDrawingAutomation.Core.Quality;
using InventorDrawingAutomation.Core.Snapshot;

namespace InventorDrawingAutomation.Core.Dimensioning;

/// <summary>Resultado de auditar el plano DIBUJADO contra lo planificado: hallazgos legibles
/// (vacío = el plano cumple el plan) + resumen de cumplimiento.</summary>
public sealed record DrawnPlanAudit(IReadOnlyList<string> Findings, string Summary)
{
    public bool Compliant => Findings.Count == 0;
}

/// <summary>
/// AUDITOR POST-DIBUJO (F1d, 86ª-ter): la «comprobación posterior sobre el plano realmente
/// dibujado» — cierra el bucle plan → ejecución → verificación. Compara el
/// <see cref="DocumentPlan"/> (con su <see cref="DimensioningStrategy"/> si la lleva) contra el
/// SNAPSHOT de la hoja terminada:
/// <list type="bullet">
/// <item>Presupuesto de DETALLES respetado (vistas de detalle dibujadas ≤ MaxDetailViews; 0 si
/// el plan no migra).</item>
/// <item>ESQUEMA ejecutado: con esquema Baseline planificado, las lineales del plano deben
/// mostrar grupos desde referencia común; con Chain, cadenas.</item>
/// <item>REDUNDANCIA resuelta: tras la poda no debe quedar ninguna cadena cerrada
/// (<see cref="RedundancyAdvisor"/> sobre la hoja final).</item>
/// </list>
/// Solo OBSERVA (Estadísticas/log, score intacto): los hallazgos son la señal para re-planificar
/// (Documentation Critic pleno, gated a volumen §F3c). Puro y determinista.
/// </summary>
public static class DrawnPlanAuditor
{
    public static DrawnPlanAudit Audit(DocumentPlan plan, SheetSnapshot snapshot, int prunedCount = 0)
    {
        var findings = new List<string>();

        // ── Detalles: lo dibujado contra el presupuesto del plan ────────────────
        var detailViews = snapshot.Views.Count(v => v.Kind == ViewKind.Detail);
        var budget = plan.MigrateDenseClusters ? plan.MaxDetailViews : 0;
        if (detailViews > budget)
            findings.Add($"detalles: dibujados {detailViews} > presupuesto {budget} del plan");

        // ── Esquema: la organización real de las lineales ───────────────────────
        var analysis = SnapshotDimensionChains.Analyze(snapshot);
        if (plan.Strategy is { } strategy)
        {
            var linearCount = snapshot.Dimensions.Count(d => d.Kind == DimensionKind.Linear);
            // Solo es juzgable con suficientes lineales: 2 cotas no organizan nada.
            if (linearCount >= 3)
            {
                if (strategy.Scheme.Scheme == DimensionScheme.Baseline &&
                    analysis.BaselineGroups.Count == 0 && analysis.Chains.Count > 0)
                    findings.Add(
                        $"esquema: planificado BASELINE pero el plano muestra {analysis.Chains.Count} " +
                        "cadena(s) y ningún grupo desde referencia común");
                if (strategy.Scheme.Scheme == DimensionScheme.Chain &&
                    analysis.Chains.Count == 0 && analysis.BaselineGroups.Count > 0)
                    findings.Add(
                        "esquema: planificado CADENA pero el plano solo muestra grupos baseline");
            }
        }

        // ── Redundancia: ninguna cadena cerrada debe sobrevivir a la poda ───────
        var residual = RedundancyAdvisor.Analyze(snapshot).Count(f => f.Rule == "cadena-cerrada");
        if (residual > 0)
            findings.Add($"redundancia: {residual} cadena(s) cerrada(s) residual(es) tras la poda");

        var summary =
            $"detalles {detailViews}/{budget}; cadenas {analysis.Chains.Count}, grupos baseline " +
            $"{analysis.BaselineGroups.Count}; redundantes podadas {prunedCount}, residuales {residual}" +
            (findings.Count == 0 ? " — CUMPLE el plan" : $" — {findings.Count} desviación(es)");

        return new DrawnPlanAudit(findings, summary);
    }

    /// <summary>Vuelca la auditoría en las Estadísticas del informe (contrato de los bridges:
    /// no pisa claves, score intacto).</summary>
    public static void ApplyTo(QualityReport report, DrawnPlanAudit audit)
    {
        if (!report.Statistics.ContainsKey("auditoria_plan"))
            report.Statistics["auditoria_plan"] = audit.Summary;
        for (var i = 0; i < audit.Findings.Count && i < 3; i++)
        {
            var key = $"auditoria_plan_{i + 1}";
            if (!report.Statistics.ContainsKey(key))
                report.Statistics[key] = audit.Findings[i];
        }
    }
}
