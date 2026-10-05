namespace InventorDrawingAutomation.Core.Quality;

/// <summary>
/// Entrada del resumen agregado de una corrida: los datos clave de UN informe de calidad
/// (<c>*.quality.txt</c>) ya generado. Puro dominio — el escaneo de carpetas y la escritura del
/// informe viven en Infrastructure (<c>QualityRunSummaryWriter</c>). <paramref name="Statistics"/>
/// (45ª tanda) trae la sección «Estadísticas:» del informe tal cual (clave→valor en crudo, sin
/// convertir); null en informes antiguos o construcciones de test que no la aportan — la
/// extracción tipada vive en <c>BaselineMetrics.FromStatistics</c>.
/// </summary>
public sealed record QualitySummaryEntry(
    string RelativePath,
    string DrawingName,
    int Score,
    int ErrorCount,
    int WarningCount,
    IReadOnlyList<string> ErrorCategories,
    IReadOnlyList<string> WarningCategories,
    IReadOnlyDictionary<string, string>? Statistics = null,
    // Nº de warnings de reglas PROFESIONALES (categorías `pro-*`, plan "reglas profesionales"):
    // observaciones de oficio VISIBLES en el informe pero excluidas del gating del banco
    // ("warnings nuevos permitidos si son PRO"). Incluidos en WarningCount.
    int ProWarningCount = 0);

/// <summary>
/// Parser del formato de texto de <see cref="QualityReport.ToText"/> (mejora 36ª tanda). Es la
/// operación INVERSA de ToText y debe evolucionar con él: si el formato cambia, el test de
/// ida-y-vuelta de <c>QualityRunSummaryTests</c> lo detecta. Permite construir el resumen
/// agregado de una corrida (o de corridas HISTÓRICAS) sin re-analizar ningún plano en Inventor.
/// </summary>
public static class QualityReportText
{
    /// <summary>
    /// Parsea el texto de un quality report. Devuelve null si el texto no tiene la cabecera
    /// mínima (Plano/Score) — un fichero ajeno o corrupto no debe tumbar el resumen entero.
    /// </summary>
    public static QualitySummaryEntry? Parse(string relativePath, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        string? drawingName = null;
        int? score = null;
        var errorCount = 0;
        var warningCount = 0;
        var errorCategories = new List<string>();
        var warningCategories = new List<string>();
        var statistics = new Dictionary<string, string>();
        var proWarningCount = 0;

        // Secciones del formato: cabecera → "Errores: N" (+ líneas "- [cat] msg") →
        // "Warnings: N" (+ líneas) → "Estadísticas:".
        var section = "";
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimEnd('\r').Trim();
            if (line.Length == 0) continue;

            if (line.StartsWith("Plano: "))
            {
                drawingName = line["Plano: ".Length..].Trim();
            }
            else if (line.StartsWith("Score: "))
            {
                if (int.TryParse(line["Score: ".Length..].Trim(), out var s)) score = s;
            }
            else if (line.StartsWith("Errores: "))
            {
                section = "errores";
                _ = int.TryParse(line["Errores: ".Length..].Trim(), out errorCount);
            }
            else if (line.StartsWith("Warnings: "))
            {
                section = "warnings";
                _ = int.TryParse(line["Warnings: ".Length..].Trim(), out warningCount);
            }
            else if (line.StartsWith("Estadísticas:"))
            {
                section = "estadisticas";
            }
            else if (line.StartsWith("- [") && section is "errores" or "warnings")
            {
                var close = line.IndexOf(']');
                if (close > 3)
                {
                    var category = line[3..close];
                    if (section == "errores") errorCategories.Add(category);
                    else
                    {
                        warningCategories.Add(category);
                        // Avisos NO-GATING: reglas de oficio `pro-*` (plan "reglas profesionales"),
                        // QA SEMÁNTICO `sem-*` (pla_sematica Fase 6/7 + plan_ev Fase 8, 71ª) y QA
                        // FUNCIONAL `fun-*` (evolucion.md §12, 85ª-bis) — VISIBLES en el informe
                        // pero excluidos del gating del banco (observaciones, nunca convierten una
                        // corrida en regresión). El campo sigue llamándose ProWarningCount por
                        // retrocompatibilidad del banco.
                        if (category.StartsWith("pro-", StringComparison.Ordinal) ||
                            category.StartsWith("sem-", StringComparison.Ordinal) ||
                            category.StartsWith("fun-", StringComparison.Ordinal))
                            proWarningCount++;
                    }
                }
            }
            else if (line.StartsWith("- ") && section == "estadisticas")
            {
                // «- clave: valor» de la sección Estadísticas (45ª tanda): clave→valor en crudo.
                // El primer ": " separa (los valores pueden llevar ':'; las claves no).
                var sep = line.IndexOf(": ", StringComparison.Ordinal);
                if (sep > 2)
                    statistics[line[2..sep].Trim()] = line[(sep + 2)..].Trim();
            }
        }

        if (drawingName == null || score == null) return null;

        return new QualitySummaryEntry(
            relativePath, drawingName, score.Value, errorCount, warningCount,
            errorCategories.Distinct().ToList(),
            warningCategories.Distinct().ToList(),
            statistics,
            proWarningCount);
    }

    /// <summary>
    /// Orden de REVISIÓN para el delineante: peor score primero; a igual score, más errores
    /// primero, luego más warnings; el nombre desempata de forma estable.
    /// </summary>
    public static IReadOnlyList<QualitySummaryEntry> OrderForReview(IEnumerable<QualitySummaryEntry> entries) =>
        entries
            .OrderBy(e => e.Score)
            .ThenByDescending(e => e.ErrorCount)
            .ThenByDescending(e => e.WarningCount)
            .ThenBy(e => e.DrawingName, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
