using System.Text;

namespace InventorDrawingAutomation.Core.Quality;

/// <summary>
/// BASE DE CONOCIMIENTO gráfica (plan_evolucion3, FASE 1 v1 — con la autoevaluación de la
/// FASE 5 y la trazabilidad de la FASE 8 embebidas): cada corrida de generación APPENDEA una
/// fila por plano a <c>conocimiento.csv</c> (raíz del repo, versionable) con lo que el sistema
/// decidió y cómo salió — score, DEBILIDADES (categorías de error/warning reales, sin las
/// observaciones pro-*), ACCIONES sugeridas por el asesor y el PLAN DOCUMENTAL aplicado. Con
/// el uso, el fichero acumula los casos reales de los que las fases futuras (estrategias,
/// memoria de experiencias, aprendizaje continuo) podrán aprender sin tocar el núcleo.
/// Puro: la E/S vive en Infrastructure (<c>KnowledgeBaseFile</c>).
/// </summary>
public static class KnowledgeBase
{
    public const string CsvHeader = "Fecha;Corrida;Plano;Score;Errores;Warnings;ProAvisos;Debilidades;Acciones;PlanDocumental";

    /// <summary>Filas CSV (sin cabecera) de una corrida, en orden estable por ruta. Los campos
    /// de texto sanean el separador (';' → ',') — una debilidad jamás debe romper el CSV.</summary>
    public static string BuildRows(string fecha, string corrida, IEnumerable<QualitySummaryEntry> entries)
    {
        var sb = new StringBuilder();
        foreach (var e in entries.OrderBy(x => x.RelativePath, StringComparer.OrdinalIgnoreCase))
        {
            var debilidades = e.ErrorCategories
                .Concat(e.WarningCategories)
                .Where(c => !c.StartsWith(QualityProfessionalRules.Prefix, StringComparison.Ordinal))
                .Distinct()
                .ToList();

            var acciones = e.Statistics == null
                ? new List<string>()
                : e.Statistics
                    .Where(kv => kv.Key.StartsWith("accion_sugerida_", StringComparison.Ordinal))
                    .OrderBy(kv => kv.Key, StringComparer.Ordinal)
                    .Select(kv => kv.Value)
                    .ToList();

            var plan = e.Statistics != null && e.Statistics.TryGetValue("plan_documental", out var p) ? p : "";

            // Solo enteros y texto saneado: la interpolación normal es culture-safe aquí.
            sb.AppendLine(
                $"{Clean(fecha)};{Clean(corrida)};{Clean(e.DrawingName)};{e.Score};{e.ErrorCount};" +
                $"{e.WarningCount};{e.ProWarningCount};{Clean(string.Join("|", debilidades))};" +
                $"{Clean(string.Join("|", acciones))};{Clean(plan)}");
        }
        return sb.ToString();
    }

    private static string Clean(string value) =>
        value.Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ');
}
