namespace InventorDrawingAutomation.Core.Quality;

/// <summary>Eje de calidad al que pertenece una incidencia (PLAN_SCORES_JERARQUICOS, J1).</summary>
public enum QualityAxis { Normative, Manufacturing, Layout }

/// <summary>
/// Desglose jerárquico de UN informe de calidad: las incidencias repartidas por eje, la LISTA de
/// violaciones normativas (formato del plan: lista, no porcentaje) y el veredicto jerárquico.
/// INFORMATIVO puro (J1): el score oficial y el banco no se tocan — encender el filtro real es
/// J2, con su corrida.
/// </summary>
public sealed record HierarchicalQualityBreakdown(
    IReadOnlyList<QualityIssue> NormativeIssues,
    IReadOnlyList<QualityIssue> ManufacturingIssues,
    IReadOnlyList<QualityIssue> LayoutIssues,
    IReadOnlyList<string> NormativeViolations,
    string Verdict);

/// <summary>
/// MOTOR DEL DESGLOSE JERÁRQUICO (PLAN_SCORES_JERARQUICOS.md, fase J1 — 90ª): clasifica las
/// incidencias EXISTENTES del QA en los tres ejes que responden preguntas distintas —
/// Normativa («¿es correcto?»), Fabricación («¿se puede fabricar/inspeccionar?») y Layout
/// («¿se lee bien?») — y da el veredicto JERÁRQUICO (la normativa no compite: filtra). El
/// cuarto eje (similitud con el delineante) no sale de incidencias: vive en el coste de
/// similitud/Behaviour/CaseLibrary. Los SCORES por eje los calcula el llamador reutilizando el
/// Rescore OFICIAL sobre las incidencias de cada eje (misma tabla de penalizaciones — aquí no
/// se inventa ningún número, doctrina D6). Puro y determinista.
/// </summary>
public static class HierarchicalScoreEngine
{
    /// <summary>
    /// Clasificación v1 por categoría (las categorías reales del analizador, ARQUITECTURA §7.3):
    ///  · NORMATIVA = cumplimiento verificable sin estilo: duplicados, redundancia (cadena
    ///    cerrada ISO 129), consistencia geométrica, fuera-de-hoja, tabla fuera de sitio.
    ///  · FABRICACIÓN = información suficiente para fabricar/inspeccionar: cobertura
    ///    (agujeros/radios/envolvente), cobertura de unión, acotación general, reglas
    ///    funcionales (fun-*) y semánticas (sem-*: cota funcional omitida).
    ///  · LAYOUT = legibilidad/presentación: solapes, cruces, invasión de vista, reglas de
    ///    oficio pro-* y, por defecto, cualquier categoría nueva no clasificada (conservador:
    ///    lo desconocido jamás filtra).
    /// </summary>
    public static QualityAxis ClassifyCategory(string category)
    {
        if (string.IsNullOrEmpty(category)) return QualityAxis.Layout;

        if (category.StartsWith("fun-", StringComparison.OrdinalIgnoreCase) ||
            category.StartsWith("sem-", StringComparison.OrdinalIgnoreCase))
            return QualityAxis.Manufacturing;

        switch (category.ToLowerInvariant())
        {
            case "duplicados":
            case "redundancia":
            case "consistencia-geometrica":
            case "fuera-de-hoja":
            case "tabla-colocacion":
                return QualityAxis.Normative;

            case "cobertura":
            case "cobertura-union":
            case "acotacion-general":
                return QualityAxis.Manufacturing;

            default:
                return QualityAxis.Layout; // solape, invade-vista, cruce-linea, solape-tabla, pro-*…
        }
    }

    public static HierarchicalQualityBreakdown Build(QualityReport report)
    {
        var normative = new List<QualityIssue>();
        var manufacturing = new List<QualityIssue>();
        var layout = new List<QualityIssue>();

        foreach (var issue in report.Issues)
        {
            if (issue.Severity == QualitySeverity.Info) continue; // información, no incidencia
            switch (ClassifyCategory(issue.Category))
            {
                case QualityAxis.Normative: normative.Add(issue); break;
                case QualityAxis.Manufacturing: manufacturing.Add(issue); break;
                default: layout.Add(issue); break;
            }
        }

        var violations = normative
            .Select(i => $"[{i.Category}] {i.Message}")
            .ToList();

        // Jerarquía del plan: normativa filtra → fabricación penaliza mucho → válido (el eje
        // delineante elige ENTRE los válidos; el layout solo organiza).
        var verdict = violations.Count > 0
            ? $"DESCARTAR (normativa: {violations.Count} violación(es))"
            : manufacturing.Count > 0
                ? $"PENALIZAR (fabricación: {manufacturing.Count} incidencia(s))"
                : "VÁLIDO → comparar con el delineante";

        return new HierarchicalQualityBreakdown(normative, manufacturing, layout, violations, verdict);
    }
}
