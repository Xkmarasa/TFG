namespace InventorDrawingAutomation.Core.Quality;

/// <summary>Incidencias de la misma categoría+gravedad agrupadas — la unidad de "causa" que el
/// diagnóstico explica (pla_sematica.md v3 §12, Fase 7: "explicar por qué, no solo detectarlo").</summary>
public sealed record QualityDiagnosis(string Category, QualitySeverity Severity, int Count, double TotalWeight);

/// <summary>
/// Motor de DIAGNÓSTICO (pla_sematica.md v3, Fase 7 nueva numeración: "Integrar Diagnóstico —
/// el sistema deberá explicar por qué un plano tiene baja calidad, no únicamente detectarlo").
/// Puro: agrega <see cref="QualityReport.Issues"/> ya calculadas por
/// <c>DrawingQualityAnalyzer</c> — no añade, quita ni pondera ninguna incidencia (nunca cambia
/// el score, solo lo EXPLICA). Listo para usarse en cuanto el llamador tenga el
/// <see cref="QualityReport"/> con TODAS sus incidencias ya registradas — llamarlo antes
/// produciría un diagnóstico incompleto, así que no se cablea automáticamente en un punto
/// intermedio de ningún builder sin verificar primero que el QA ya terminó ahí.
/// </summary>
public static class QualityDiagnosisEngine
{
    public static IReadOnlyList<QualityDiagnosis> Diagnose(QualityReport report) =>
        report.Issues
            .GroupBy(issue => (issue.Category, issue.Severity))
            .Select(group => new QualityDiagnosis(
                group.Key.Category, group.Key.Severity, group.Count(), group.Sum(issue => issue.Weight)))
            .OrderByDescending(diagnosis => diagnosis.Severity)
            .ThenByDescending(diagnosis => diagnosis.TotalWeight)
            .ToList();

    /// <summary>Una frase con la causa DOMINANTE (mayor gravedad, luego mayor peso) — lo que un
    /// revisor humano leería primero. Cadena vacía si el plano no tiene incidencias.</summary>
    public static string Summarize(QualityReport report)
    {
        var diagnoses = Diagnose(report);
        if (diagnoses.Count == 0) return "";

        var main = diagnoses[0];
        return $"Causa principal: '{main.Category}' ({main.Severity}) — {main.Count} incidencia(s), " +
               $"peso total {main.TotalWeight:F1}.";
    }

    /// <summary>
    /// Vuelca el diagnóstico en la sección «Estadísticas:» del informe (pla_sematica.md v3 Fase 7
    /// CABLEADA, 70ª): la causa dominante (`diagnostico_causa`) más las <paramref name="topCauses"/>
    /// causas por gravedad/peso (`diagnostico_causa_N`). MISMO contrato que
    /// <c>SemanticReportBridge</c>/<c>CalibrationReportBridge</c>: SOLO Estadísticas, nunca
    /// incidencias, no pisa claves existentes — el score NO cambia, solo se EXPLICA. Debe llamarse
    /// cuando el <see cref="QualityReport"/> ya tiene TODAS sus incidencias (tras el Rescore final
    /// del builder), o el diagnóstico saldría incompleto. Plano sin incidencias → no escribe nada.
    /// </summary>
    /// <summary>
    /// 🏛️ DIAGNÓSTICO CAUSAL v1 (98ª, 5ª entrega del usuario): a qué CAPA de decisión apunta cada
    /// categoría de incidencia — el primer paso de «score 90, 3 cruces» (qué salió mal) hacia
    /// «qué decisión anterior fue incorrecta». Atribución por el dueño NATURAL de la categoría;
    /// la atribución fina (p. ej. un cruce cuya causa raíz es un bloqueo de composición, como el
    /// medido en P010) exige el análisis de bloqueo de P2 y NO se pretende aquí.
    /// </summary>
    public static string LayerOf(string category)
    {
        if (category.StartsWith("cobertura") || category is "acotacion-general" or "duplicado"
            or "redundancia" or "consistencia-geometrica")
            return "seleccion(DimensionPlan)";
        if (category is "tabla-colocacion" or "solape-tabla" or "invade-vista"
            or "pro-detalle-colocacion" or "pro-vistas-desalineadas")
            return "composicion(View/SheetPlan)";
        if (category is "cruce-linea" or "fuera-de-hoja" or "solape-texto"
            or "pro-jerarquia-invertida" or "pro-estilo-lineas" or "pro-agrupacion-familias")
            return "colocacion(Layout)";
        return "sin-atribuir";
    }

    public static void ApplyTo(QualityReport report, int topCauses = 3)
    {
        var summary = Summarize(report);
        if (summary.Length == 0) return; // plano limpio: nada que explicar

        if (!report.Statistics.ContainsKey("diagnostico_causa"))
            report.Statistics["diagnostico_causa"] = summary;

        // La capa DOMINANTE por peso acumulado — dónde mirar primero, no una sentencia.
        if (!report.Statistics.ContainsKey("diagnostico_capa"))
        {
            var porCapa = report.Issues
                .GroupBy(i => LayerOf(i.Category))
                .Select(g => (Capa: g.Key, Peso: g.Sum(i => i.Weight), N: g.Count()))
                .OrderByDescending(x => x.Peso)
                .ToList();
            if (porCapa.Count > 0)
            {
                var total = porCapa.Sum(x => x.Peso);
                report.Statistics["diagnostico_capa"] = FormattableString.Invariant(
                    $"{porCapa[0].Capa} — peso {porCapa[0].Peso:F1} ({porCapa[0].N} incidencia(s)) de {total:F1} total");
            }
        }

        var diagnoses = Diagnose(report);
        for (var i = 0; i < diagnoses.Count && i < topCauses; i++)
        {
            var key = $"diagnostico_causa_{i + 1}";
            if (report.Statistics.ContainsKey(key)) continue;
            var d = diagnoses[i];
            report.Statistics[key] = FormattableString.Invariant(
                $"{d.Category} ({d.Severity}): {d.Count} incidencia(s), peso {d.TotalWeight:F1}");
        }
    }
}
